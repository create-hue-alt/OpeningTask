using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;

namespace Opn.Revit.Adapter
{
    internal static class ConduitReader
    {
        public static AxisData Read(RevitLinkInstance link, Reference reference)
        {
            Document linkDoc = link.GetLinkDocument();
            var conduit = linkDoc.GetElement(reference.LinkedElementId) as Conduit;
            if (conduit == null)
            {
                throw new OpnException("Выбранный элемент не является коробом.");
            }

            AxisData data = AxisReader.ReadAxis(link, conduit, "Ось короба не является прямой линией.");
            data.isRound = true;
            data.DiameterMm = AxisReader.ReadSize(
                conduit,
                BuiltInParameter.RBS_CONDUIT_OUTER_DIAM_PARAM,
                "У короба не задан наружный диаметр");

            return data;
        }
    }
}
