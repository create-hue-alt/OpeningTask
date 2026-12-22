using Autodesk.Revit.DB;
using Opn.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Две боковые грани стены в системе модели ОТВ и ширина стены.
    /// </summary>
    /// 

    internal sealed class WallData
    {
        public Vec3 PointA;
        public Vec3 NormalA;
        public Vec3 PointB;
        public Vec3 NormalB;
        public double WidthMm;
    }

    internal static class WallReader
    {
        public static WallData Read(RevitLinkInstance link, Reference reference, AxisData axis)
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

            var location = wall.Location as LocationCurve;
            if (location == null || !(location.Curve is Line))
            {
                throw new OpnException("Изогнутые стены не поддерживаются.");
            }

            Transform wallTransform = link.GetTotalTransform();

            // Ось элемента переводим в систему линка стены: линк трубы, затем модель ОТВ, затем линк стены.
            Transform axisToWall = wallTransform.Inverse.Multiply(axis.LinkTransform);
            Line axisInWall = Line.CreateBound(axisToWall.OfPoint(axis.LinkStart), axisToWall.OfPoint(axis.LinkEnd));

            PlanarFace faceA = FindHitFace(linkDoc, wall, ShellLayerType.Exterior, axisInWall);
            PlanarFace faceB = FindHitFace(linkDoc, wall, ShellLayerType.Interior, axisInWall);

            return new WallData
            {
                PointA = Units.ToVec(wallTransform.OfPoint(faceA.Origin)),
                NormalA = Units.ToVec(wallTransform.OfVector(faceA.FaceNormal)),
                PointB = Units.ToVec(wallTransform.OfPoint(faceB.Origin)),
                NormalB = Units.ToVec(wallTransform.OfVector(faceB.FaceNormal)),
                WidthMm = Units.FeetToMm(wall.Width)
            };
        }

        /// <summary>
        /// Плоская боковая грань стены, которую реально пересекает ось элемента (в границах грани)
        /// </summary>
        private static PlanarFace FindHitFace(
            Document linkDoc,
            Wall wall,
            ShellLayerType side,
            Line axis)
        {
            foreach (Reference faceRefetence in HostObjectUtils.GetSideFaces(wall, side))
            {
                var face = linkDoc.GetElement(faceRefetence).GetGeometryObjectFromReference(faceRefetence) as PlanarFace;
                if (face == null)
                { continue; }

                IntersectionResultArray hits;
                if (face.Intersect(axis, out hits) == SetComparisonResult.Overlap && hits != null && hits.Size > 0)
                { return face; }
            }

            throw new OpnException("Ось трубы не пересекает грань стены (труба не проходит через эту стену).");
        }
    }
}
