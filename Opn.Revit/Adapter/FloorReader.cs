using Autodesk.Revit.DB;
using Opn.Core;
using System;
using System.Collections.Generic;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Верхняя и нижняя грань перекрытия в системе модели ОТВ и толщина перекрытия.
    /// </summary>

    internal sealed class FloorData
    {
        public Vec3 PointA;
        public Vec3 NormalA;
        public Vec3 PointB;
        public Vec3 NormalB;
        public double WidthMm;
    }
    internal static class FloorReader
    {
        public static FloorData Read(RevitLinkInstance link, Reference reference, AxisData axis)
        {
            Document linkDoc = link.GetLinkDocument();
            var floor = linkDoc.GetElement(reference.LinkedElementId) as Floor;
            if (floor == null)
            {
                throw new OpnException("Выбранный элемент не является перекрытием.");
            }

            Transform floorTransform = link.GetTotalTransform();

            // Ось элемента переводим в систему линка перекрытия: линк элемента, затем модель ОТВ,
            // затем линк перекрытия.
            Transform axisToFloor = floorTransform.Inverse.Multiply(axis.LinkTransform);
            Line axisInFloor = Line.CreateBound(
                axisToFloor.OfPoint(axis.LinkStart),
                axisToFloor.OfPoint(axis.LinkEnd));

            PlanarFace top = GetFace(floor, HostObjectUtils.GetTopFaces(floor), axisInFloor);
            PlanarFace bottom = GetFace(floor, HostObjectUtils.GetBottomFaces(floor), axisInFloor);

            Parameter thickness = floor.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM);

            return new FloorData
            {
                PointA = Units.ToVec(floorTransform.OfPoint(top.Origin)),
                NormalA = Units.ToVec(floorTransform.OfVector(top.FaceNormal)),
                PointB = Units.ToVec(floorTransform.OfPoint(bottom.Origin)),
                NormalB = Units.ToVec(floorTransform.OfVector(bottom.FaceNormal)),
                // Nan: толщина неизвестна, контрольное сравнение пропускается.
                WidthMm = thickness == null ? double.NaN : Units.FeetToMm(thickness.AsDouble())
            };
        }

        /// <summary>
        /// Единственная плоская горизонтальная грань, которую пересекает ось элемента (в границах грани).
        /// </summary>
        /// <param name="floor"></param>
        /// <param name="faces"></param>
        /// <param name="axis"></param>
        /// <returns></returns>
        private static PlanarFace GetFace(Floor floor, IList<Reference> faces, Line axis)
        {
            var face = faces.Count == 1
            ? floor.GetGeometryObjectFromReference(faces[0]) as PlanarFace
            : null;

            if (face == null || Math.Abs(face.FaceNormal.Z) < 1.0 - 1e-6)
            {
                throw new OpnException("Поддерживаются только плоские горизонтальные перекрытия.");
            }

            IntersectionResultArray hits;
            if (face.Intersect(axis, out hits) != SetComparisonResult.Overlap
                || hits == null
                || hits.Size == 0)
            {
                throw new OpnException("Ось элемента не пересекает грань перекрытия (труба не проходит через это перекрытие).");
            }

            return face;
        }

    }
}
