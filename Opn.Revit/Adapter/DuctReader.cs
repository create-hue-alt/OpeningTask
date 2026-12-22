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

            if (!IsRound(duct))
            {
                throw new OpnException("Пока поддерживаются только круглые воздуховоды");
            }

            var location = duct.Location as LocationCurve;
            var line = location == null ? null : location.Curve as Line;
            if (line == null)
            {
                throw new OpnException("Ось воздуховода не является прямой линией");
            }

            Parameter diameter = duct.get_Parameter(BuiltInParameter.RBS_CURVE_DIAMETER_PARAM);

            Transform transform = link.GetTotalTransform();
            XYZ linkStart = line.GetEndPoint(0);
            XYZ linkEnd = line.GetEndPoint(1);

            return new AxisData
            {
                Start = Units.ToVec(transform.OfPoint(linkStart)),
                End = Units.ToVec(transform.OfPoint(linkEnd)),
                DiameterMm = Units.FeetToMm(diameter.AsDouble()),
                LinkTransform = transform,
                LinkStart = linkStart,
                LinkEnd = linkEnd
            };
        }

        /// <summary>
        /// Форму сечения берем с торцевого коннектора. Врезки (Боковые коннекторы) не учитываем.
        /// </summary>
        /// <param name="duct"></param>
        /// <returns></returns>
        private static bool IsRound(Duct duct)
        {
            foreach (Connector connector in duct.ConnectorManager.Connectors)
            {
                if (connector.ConnectorType == ConnectorType.End)
                {
                    return connector.Shape == ConnectorProfileType.Round;
                }
            }

            return false;
        }
    }
}
