using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;

namespace Opn.Revit.Adapter
{
    internal static class DuctReader
    {
        public static AxisData Read(RevitLinkInstance link, Reference reference)
        {
            Document linkDoc = link.GetLinkDocument();
            var duct = linkDoc.GetElement(reference.LinkedElementId) as Duct;
            if (duct == null)
            {
                throw new OpnException("Выбранный элемент не является воздуховодом");
            }

            Connector end = AxisReader.FindEndConnector(duct);
            if (end == null
                || (end.Shape != ConnectorProfileType.Round && end.Shape != ConnectorProfileType.Rectangular))
            {
                throw new OpnException("Поддерживаются только круглые и прямоугольные воздуховоды.");
            }

            AxisData data = AxisReader.ReadAxis(
                link, duct,
                "Ось воздуховода не является прямой линией");
            data.isRound = end.Shape == ConnectorProfileType.Round;

            const string noSize = "У воздуховода не заданы размеры сечения.";
            if (data.isRound)
            {
                data.DiameterMm = AxisReader.ReadSize(duct, BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, noSize);
            }
            else
            {
                data.WidthMm = AxisReader.ReadSize(duct, BuiltInParameter.RBS_CURVE_WIDTH_PARAM, noSize);
                data.HeightMm = AxisReader.ReadSize(duct, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM, noSize);
                // BasisX коннектора направлен вдоль ширины сечения.
                data.WidthDirection = Units.ToVec(data.LinkTransform.OfVector(end.CoordinateSystem.BasisX));
            }

            return data;               
        }
    }
}
