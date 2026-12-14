using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using Opn.Core;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Труба из линка: ось в системы модели ОТВ (мм) и в системе линка (футы), наружный диаметр.
    /// </summary>
    internal sealed class PipeData
    {
        public Vec3 Start;
        public Vec3 End;
        public double OuterDiameterMm;

        public Transform LinkTransform;
        public XYZ LinkStart;
        public XYZ LinkEnd;
    }

    internal static class PipeReader
    {
        public static PipeData Read(RevitLinkInstance link, Reference reference)
        {
            Document linkDoc = link.GetLinkDocument();
            var pipe = linkDoc.GetElement(reference.LinkedElementId) as Pipe;
            if (pipe == null)
            {
                throw new OpnException("Выбранный элемент не является трубой.");
            }

            var location = pipe.Location as LocationCurve;
            var line = location == null ? null : location.Curve as Line;
            if (line == null)
            {
                throw new OpnException("Ось трубы не является прямой линией.");
            }

            Parameter outer = pipe.get_Parameter(BuiltInParameter.RBS_PIPE_OUTER_DIAMETER);
            if (outer == null || !outer.HasValue || outer.AsDouble() <= 0)
            {
                throw new OpnException("У трубы не задан наружный диаметр.");
            }

            Transform transform = link.GetTotalTransform();
            XYZ linkStart = line.GetEndPoint(0);
            XYZ linkEnd = line.GetEndPoint(1);

            return new PipeData
            {
                Start = Units.ToVec(transform.OfPoint(linkStart)),
                End = Units.ToVec(-transform.OfPoint(linkEnd)),
                OuterDiameterMm = Units.FeetToMm(outer.AsDouble()),
                LinkTransform = transform,
                LinkStart = linkStart,
                LinkEnd = linkEnd
            };

        }
    }
}
