using Autodesk.Revit.DB;
using Opn.Core;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Инженерный элемент из линка: ось в системе модели ОТВ (мм)
    /// и в системе линка (футы), размеры сечения (мм).
    /// </summary>
    internal sealed class AxisData
    {
        public Vec3 Start;
        public Vec3 End;
        public bool isRound;

        /// <summary>Только для круглого сечения</summary>
        public double DiameterMm;

        // только для прямоугольного сечения. Направление ширины в системе ОТВ.
        public double WidthMm;
        public double HeightMm;
        public Vec3 WidthDirection;

        public Transform LinkTransform;
        public XYZ LinkStart;
        public XYZ LinkEnd;

    }
}
