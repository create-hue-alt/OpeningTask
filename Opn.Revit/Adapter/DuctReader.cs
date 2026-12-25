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

            Connector end = FindEndConnector(duct);
            if (end == null
                || (end.Shape != ConnectorProfileType.Round && end.Shape != ConnectorProfileType.Rectangular))
            {
                throw new OpnException("Поддерживаются только круглые и прямоугольные воздуховоды.");
            }

            var location = duct.Location as LocationCurve;
            var line = location == null ? null : location.Curve as Line;
            if (line == null)
            {
                throw new OpnException("Ось воздуховода не является прямой линией");
            }            

            Transform transform = link.GetTotalTransform();
            XYZ linkStart = line.GetEndPoint(0);
            XYZ linkEnd = line.GetEndPoint(1);

            var data = new AxisData
            {
                Start = Units.ToVec(transform.OfPoint(linkStart)),
                End = Units.ToVec(transform.OfPoint(linkEnd)),
                isRound = end.Shape == ConnectorProfileType.Round,
                LinkTransform = transform,
                LinkStart = linkStart,
                LinkEnd = linkEnd
            };

            if (data.isRound)
            {
                data.DiameterMm = ReadSize(duct, BuiltInParameter.RBS_CURVE_DIAMETER_PARAM);
            }
            else
            {
                data.WidthMm = ReadSize(duct, BuiltInParameter.RBS_CURVE_WIDTH_PARAM);
                data.HeightMm = ReadSize(duct, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM);
                // BasisX коннектора направлен вдоль ширины сечения.
                data.WidthDirection = Units.ToVec(transform.OfVector(end.CoordinateSystem.BasisX));
            }

            return data;
        }

        private static double ReadSize(Duct duct, BuiltInParameter id)
        {
            Parameter parameter = duct.get_Parameter(id);
            if (parameter == null || !parameter.HasValue || parameter.AsDouble() <= 0)
            {
                throw new OpnException("У воздуховода не заданы размеры сечения.");
            }

            return Units.FeetToMm(parameter.AsDouble());
        }


        /// <summary>
        /// Сечение берем с торцевого коннектора. Врезки (боковые коннекторы) не учитываем.
        /// </summary>
        private static Connector FindEndConnector(Duct duct)
        {
            foreach (Connector connector in duct.ConnectorManager.Connectors)
            {
                if (connector.ConnectorType == ConnectorType.End)
                {
                    return connector;
                }
            }

            return null;
        }
    }
}
