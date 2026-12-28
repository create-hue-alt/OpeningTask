using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;

namespace Opn.Revit.Adapter
{
    internal static class PipeReader
    {
        public static AxisData Read(RevitLinkInstance link, Reference reference)
        {
            Document linkDoc = link.GetLinkDocument();
            var pipe = linkDoc.GetElement(reference.LinkedElementId) as Pipe;
            if (pipe == null)
            {
                throw new OpnException("Выбранный элемент не является трубой.");
            }

            AxisData data = AxisReader.ReadAxis(
                link, pipe,
                "Ось трубы не является прямой линией.");
            data.isRound = true;
            data.DiameterMm = AxisReader.ReadSize(
                pipe,
                BuiltInParameter.RBS_PIPE_OUTER_DIAMETER,
                "У трубы не задан наружный диаметр.");

            return data;
        }
    }
}
