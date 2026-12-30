using Autodesk.Revit.DB;
using Opn.Core;
using System;
using System.Collections.Generic;

namespace Opn.Revit.Adapter
{
    internal static class FloorReader
    {
        /// <summary>
        /// Выбранное перекрытие: слой пакета с верхней (A) и нижней (B) гранью.
        /// Ось должна пересекать обе грани.
        /// </summary>
        public static HostLayer Read(RevitLinkInstance link, Reference reference, AxisData axis)
        {
            Document linkDoc = link.GetLinkDocument();
            var floor = linkDoc.GetElement(reference.LinkedElementId) as Floor;
            if (floor == null)
            {
                throw new OpnException("Выбранный элемент не является перекрытием.");
            }

            if (GetFace(floor, HostObjectUtils.GetTopFaces(floor)) == null ||
                GetFace(floor, HostObjectUtils.GetBottomFaces(floor)) == null)
            {
                throw new OpnException("Поддерживаются только плоские горизонтальные перекрытия.");
            }

            HostLayer layer = ReadLayer(link, floor, WallReader.ToLinkAxis(link, axis));
            if (layer == null || layer.Partial)
            {
                throw new OpnException("Ось элемента не пересекает грань перекрытия (элемент не проходит через это перекрытие).");
            }

            return layer;
        }

        /// <summary>
        /// Остальные плоские горизонтальные перекрытия всех загруженных линков,
        /// хотя бы одну грань которых пересекает ось. Близость проверяет ядро.
        /// </summary>
        public static List<HostLayer> ReadNeighbors(
            Document doc, RevitLinkInstance pickedLink,
            Reference reference, AxisData axis)
        {
            var layers = new List<HostLayer>();
            foreach (RevitLinkInstance link in LinkProvider.GetLoaded(doc))
            {
                Line axisInFloor = WallReader.ToLinkAxis(link, axis);

                foreach (Floor floor in WallReader.FindNearby<Floor>(link.GetLinkDocument(), axisInFloor))
                {
                    // Id элементов уникальны только внутри своего документа.
                    if (link.Id == pickedLink.Id && floor.Id == reference.LinkedElementId)
                    { continue; }

                    HostLayer layer = ReadLayer(link, floor, axisInFloor);
                    if (layer != null)
                    { layers.Add(layer); }
                }
            }

            return layers;
        }

        /// <summary>
        /// Слой пакета или null, если перекрытие не плоское горизонтальное
        /// или ось не попала ни в одну грань.
        /// </summary>
        private static HostLayer ReadLayer(RevitLinkInstance link, Floor floor, Line axis)
        {
            PlanarFace top = GetFace(floor, HostObjectUtils.GetTopFaces(floor));
            PlanarFace bottom = GetFace(floor, HostObjectUtils.GetBottomFaces(floor));
            if (top == null || bottom == null)
            { return null; }

            bool hitTop = Hits(top, axis);
            bool hitBottom = Hits(bottom, axis);
            if (!hitTop && !hitBottom)
            { return null; }

            Transform transform = link.GetTotalTransform();
            Parameter thickness = floor.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM);

            return new HostLayer
            {
                PointA = Units.ToVec(transform.OfPoint(top.Origin)),
                NormalA = Units.ToVec(transform.OfVector(top.FaceNormal)),
                PointB = Units.ToVec(transform.OfPoint(bottom.Origin)),
                NormalB = Units.ToVec(transform.OfVector(bottom.FaceNormal)),
                // NaN: толщина неизвестна, контрольное сравнение пропускается.
                WidthMm = thickness == null ? double.NaN : Units.FeetToMm(thickness.AsDouble()),
                Partial = !hitTop || !hitBottom
            };
        }

        /// <summary>Единственная плоская горизонтальная грань или null.</summary>
        private static PlanarFace GetFace(Floor floor, IList<Reference> faces)
        {
            var face = faces.Count == 1
                ? floor.GetGeometryObjectFromReference(faces[0]) as PlanarFace
                : null;

            return face == null || Math.Abs(face.FaceNormal.Z) < 1.0 - 1e-6 ? null : face;
        }

        private static bool Hits(PlanarFace face, Line axis)
        {
            IntersectionResultArray hits;
            return face.Intersect(axis, out hits) == SetComparisonResult.Overlap
                && hits != null
                && hits.Size > 0;
        }
    }
}
