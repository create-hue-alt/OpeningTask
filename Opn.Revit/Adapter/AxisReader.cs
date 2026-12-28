using Autodesk.Revit.DB;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Общая часть читателей инженерных элементов: ось, размеры, торцевой коннектор.
    /// </summary>
    internal static class AxisReader
    {
        /// <summary>
        /// Прямая ось элемента в системе модели ОТВ и в системе линка.
        /// Размеры сечения заполняет читатель конкретного типа.
        /// </summary>
        public static AxisData ReadAxis(RevitLinkInstance link, MEPCurve element, string notStraightMessage)
        {
            var location = element.Location as LocationCurve;
            var line = location == null ? null : location.Curve as Line;
            if (line == null)
            {
                throw new OpnException(notStraightMessage);
            }

            Transform transform = link.GetTotalTransform();
            XYZ linkStart = line.GetEndPoint(0);
            XYZ linkEnd = line.GetEndPoint(1);

            return new AxisData
            {
                Start = Units.ToVec(transform.OfPoint(linkStart)),
                End = Units.ToVec(transform.OfPoint(linkEnd)),
                LinkTransform = transform,
                LinkStart = linkStart,
                LinkEnd = linkEnd
            };
        }

        /// <summary>Положительный размер из параметра элемента, мм.</summary>
        public static double ReadSize(Element element, BuiltInParameter id, string missingMessage)
        {
            Parameter parameter = element.get_Parameter(id);
            if (parameter == null || !parameter.HasValue || parameter.AsDouble() <= 0)
            {
                throw new OpnException(missingMessage);
            }

            return Units.FeetToMm(parameter.AsDouble());
        }

        /// <summary>
        /// Сечение берем с торцевого коннектора, Врезки (боковые коннекторы) не учитываем.
        /// </summary>
        public static Connector FindEndConnector(MEPCurve element)
        {
            foreach (Connector connector in element.ConnectorManager.Connectors)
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
