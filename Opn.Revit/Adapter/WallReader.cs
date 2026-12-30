using Autodesk.Revit.DB;
using Opn.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Opn.Revit.Adapter
{
    internal static class WallReader
    {
        // Запас коробки поиска вокруг оси, мм.
        private const double SearchMarginMm = 300.0;

        // Синус угла, при котором стены еще считаются параллельными.
        private const double ParallelTolerance = 1e-3;

        /// <summary>
        /// Выбранная стена. Ось должна пересекать обе ее грани.
        /// </summary>
        public static HostLayer Read(RevitLinkInstance link, Reference reference, AxisData axis)
        {
            Document linkDoc = link.GetLinkDocument();
            var wall = linkDoc.GetElement(reference.LinkedElementId) as Wall;
            if (wall == null)
            {
                throw new OpnException("Выбранный элемент не является стеной");
            }

            if (wall.WallType.Kind != WallKind.Basic)
            {
                throw new OpnException("Поддерживаются только простые стены (не витражи и не составные).");
            }

            if (GetDirection(wall) == null)
            {
                throw new OpnException("Изогнутые стены не поддерживаются.");
            }

            HostLayer layer = ReadLayer(link, wall, ToLinkAxis(link, axis));
            if (layer == null || layer.Partial)
            {
                throw new OpnException("Ось элемента не пересекает грань стены (элемент не проходит через эту стену)");
            }

            return layer;
        }

        /// <summary>
        /// Остальные прямые простые стены всех загруженных линков, параллельные выбранной,
        /// хотя бы одну грань которых пересекает ось. Близость проверяет ядро.
        /// </summary>
        public static List<HostLayer> ReadNeighbors(
            Document doc, RevitLinkInstance pickedLink, 
            Reference reference, AxisData axis)
        {
            var picked = (Wall)pickedLink.GetLinkDocument().GetElement(reference.LinkedElementId);

            // Стены разных линков сравниваются в системе модели ОТВ.
            XYZ pickedDirection = pickedLink.GetTotalTransform().OfVector(GetDirection(picked));

            var layers = new List<HostLayer>();
            foreach (RevitLinkInstance link in LinkProvider.GetLoaded(doc))
            {
                Line axisInWall = ToLinkAxis(link, axis);

                foreach (Wall wall in FindNearby<Wall>(link.GetLinkDocument(), axisInWall))
                {
                    // Id элементов уникальны только внутри своего документа.
                    bool isPicked = link.Id == pickedLink.Id && wall.Id == picked.Id;
                    if (isPicked || wall.WallType.Kind != WallKind.Basic)
                    { continue; }

                    XYZ direction = GetDirection(wall);
                    if (direction == null ||
                        link.GetTotalTransform().OfVector(direction)
                            .CrossProduct(pickedDirection).GetLength() > ParallelTolerance)
                    { continue; }

                    HostLayer layer = ReadLayer(link, wall, axisInWall);
                    if (layer != null)
                    { layers.Add(layer); }
                }
            }

            return layers;
        }

        /// <summary>Элементы линка заданного класса, задевающие коробку вокруг оси.</summary>
        internal static IEnumerable<T> FindNearby<T>(Document linkDoc, Line axisInLink) where T : Element
        {
            XYZ a = axisInLink.GetEndPoint(0);
            XYZ b = axisInLink.GetEndPoint(1);
            double margin = Units.MmToFeet(SearchMarginMm);
            var outline = new Outline(
                new XYZ(Math.Min(a.X, b.X) - margin, Math.Min(a.Y, b.Y) - margin, Math.Min(a.Z, b.Z) - margin),
                new XYZ(Math.Max(a.X, b.X) + margin, Math.Max(a.Y, b.Y) + margin, Math.Max(a.Z, b.Z) + margin));

            return new FilteredElementCollector(linkDoc)
                .OfClass(typeof(T))
                .WherePasses(new BoundingBoxIntersectsFilter(outline))
                .Cast<T>();
        }

        ///<summary>Направление прямой стены или null, если стена не прямая</summary>
        private static XYZ GetDirection(Wall wall)
        {
            var location = wall.Location as LocationCurve;
            var line = location == null ? null : location.Curve as Line;
            return line == null ? null : line.Direction;
        }

        /// <summary>
        /// Продленная ось элемента в системе линка стены: линк элемента, затем модель ОТВ, затем линк стены.
        /// </summary>
        internal static Line ToLinkAxis(RevitLinkInstance link, AxisData axis)
        {
            Transform axisToWall = link.GetTotalTransform().Inverse.Multiply(axis.LinkTransform);
            XYZ start = axisToWall.OfPoint(axis.LinkStart);
            XYZ end = axisToWall.OfPoint(axis.LinkEnd);
            XYZ extension = (end - start).Normalize() * Units.MmToFeet(HostStack.AxisExtensionMm);
            return Line.CreateBound(start - extension, end + extension);
        }

        /// <summary>
        /// Слой пакета или null, если ось не попала ни в одну боковую грань.
        /// </summary>
        private static HostLayer ReadLayer(RevitLinkInstance link, Wall wall, Line axis)
        {
            bool hitA;
            bool hitB;
            PlanarFace faceA = FindFace(wall, ShellLayerType.Exterior, axis, out hitA);
            PlanarFace faceB = FindFace(wall, ShellLayerType.Interior, axis, out hitB);

            if (faceA == null || faceB == null || (!hitA && !hitB)) 
            { return null; }

            Transform transform = link.GetTotalTransform();

            return new HostLayer
            {
                PointA = Units.ToVec(transform.OfPoint(faceA.Origin)),
                NormalA = Units.ToVec(transform.OfVector(faceA.FaceNormal)),
                PointB = Units.ToVec(transform.OfPoint(faceB.Origin)),
                NormalB = Units.ToVec(transform.OfVector(faceB.FaceNormal)),
                WidthMm = Units.FeetToMm(wall.Width),
                Partial = !hitA || !hitB
            };        
        }

        /// <summary>
        /// Плоская боковая грань стены, которую пересекает ось (hit = true).
        /// Если такой нет, любая плоская грань этой стороны (hit = false).
        /// </summary>
        private static PlanarFace FindFace(Wall wall, ShellLayerType side, Line axis, out bool hit)
        {
            PlanarFace any = null;
            foreach (Reference faceReference in HostObjectUtils.GetSideFaces(wall, side))
            {
                var face = wall.GetGeometryObjectFromReference(faceReference) as PlanarFace;
                if (face == null)
                { continue; }

                IntersectionResultArray hits;
                if (face.Intersect(axis, out hits) == SetComparisonResult.Overlap && hits != null && hits.Size > 0)
                {
                    hit = true;
                    return face;
                }
                any = face;
            }
            
            hit = false;
            return any;
        }
    }
}
