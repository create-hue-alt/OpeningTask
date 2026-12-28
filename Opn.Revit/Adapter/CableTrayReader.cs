using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;

namespace Opn.Revit.Adapter
{
    internal static class CableTrayReader
    {
        public static AxisData Read(RevitLinkInstance link, Reference reference)
        {
            Document linkDoc = link.GetLinkDocument();
            var tray = linkDoc.GetElement(reference.LinkedElementId) as CableTray;
            if (tray == null)
            {
                throw new OpnException("Выбранный элемент не является кабельным лотком.");
            }

            AxisData data = AxisReader.ReadAxis(link, tray, "Ось лотка не является прямой линией.");

            Connector end = AxisReader.FindEndConnector(tray);
            if (end == null)
            {
                throw new OpnException("У лотка не найден торцевой коннектор.");
            }

            const string noSize = "У лотка не заданы размеры сечения.";
            data.isRound = false;
            data.WidthMm = AxisReader.ReadSize(tray, BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM, noSize);
            data.HeightMm = AxisReader.ReadSize(tray, BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM, noSize);
            // BasisX коннектора направлен вдоль ширины сечения.
            data.WidthDirection = Units.ToVec(data.LinkTransform.OfVector(end.CoordinateSystem.BasisX));

            return data;
        }
    }
}
