using Autodesk.Revit.DB;
using Opn.Core;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Круглый инженерный элемент из линка: ось в системе модели ОТВ (мм)
    /// и в системе линка (футы), диаметр сечения (мм).
    /// </summary>
    internal sealed class AxisData
    {
        public Vec3 Start;
        public Vec3 End;
        public double DiameterMm;

        public Transform LinkTransform;
        public XYZ LinkStart;
        public XYZ LinkEnd;

    }
}
