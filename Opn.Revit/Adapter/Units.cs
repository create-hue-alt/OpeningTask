using Autodesk.Revit.DB;
using Opn.Core;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Перевод единиц. Внутри Revit футы, в ядре миллиметры.
    /// Без DisplayUnitType и UnitTypeId.
    /// В версиях 2021–2023 их сигнатуры меняются: старые используют DisplayUnitType, новые ForgeTypeId (UnitTypeId).
    /// Плагин собирается под 2021 и проверяется на 2023, поэтому прямые вызовы UnitUtils в разных местах кода сломаются при смене версии.
    /// </summary>
    internal static class Units
    {
        private const double MmPerFoot = 304.8;

        public static double MmToFeet(double mm) { return mm / MmPerFoot; }

        public static double FeetToMm(double feet) { return feet * MmPerFoot; }

        public static Vec3 ToVec(XYZ p)
        {
            return new Vec3(FeetToMm(p.X), FeetToMm(p.Y), FeetToMm(p.Z));
        }

        public static XYZ Toxyz(Vec3 v)
        {
            return new XYZ(MmToFeet(v.X), MmToFeet(v.Y), MmToFeet(v.Z));
        }
    }
}
