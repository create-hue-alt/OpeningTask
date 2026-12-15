using Autodesk.Revit.DB;
using Opn.Core;
using System;
using System.ComponentModel;

namespace Opn.Revit.Adapter
{
    internal static class OpeningPlacer
    {
        /// <summary>
        /// Ставит отверстие в стене одной транзакцией.
        /// Пишутся только Круглое, диаметр и глубина.
        /// </summary>
        public static void PlaceRoundInWall(
            Document doc,
            string section,
            Vec3 insertion,
            double rotationRadians,
            double diameterMm,
            double depthMm)
        {
            FamilySymbol symbol = FindSymbol(doc, FamilyNames.WallFamily, FamilyNames.TypeForSection(section));
            XYZ point = Units.ToXyz(insertion);
            Level level = FindLevel(doc, point.Z);

            using (var t = new Transaction(doc, "OPN: Разместить отверстие на пересечении"))
            {
                t.Start();

                if (!symbol.IsActive)
                {
                    symbol.Activate();
                    doc.Regenerate();
                }

                FamilyInstance instance = doc.Create.NewFamilyInstance(
                    point, 
                    symbol, 
                    level, 
                    Autodesk.Revit.DB.Structure.StructuralType.NonStructural);

                SetYesNo(instance, FamilyNames.WallRound, true);
                SetLength(instance, FamilyNames.WallDiameter, diameterMm);
                SetLength(instance, FamilyNames.WallDepth, depthMm);

                if (Math.Abs(rotationRadians) > 1e-9)
                {
                    Line axis = Line.CreateBound(point, point + XYZ.BasisZ);
                    ElementTransformUtils.RotateElement(doc, instance.Id, axis, rotationRadians);
                }

                t.Commit();
            }
        }

        private static FamilySymbol FindSymbol(Document doc, string familyName, string typeName)
        {
            throw new Exception("");
        }

        /// <summary>
        /// Ближайший уровень на отметке точки вставки или ниже;
        /// если таких нет, самый нижний.
        /// </summary>
        private static Level FindLevel(Document doc, double elevationFeet)
        {
            throw new Exception();
        }

        private static Parameter Require(FamilyInstance instance, string name)
        {
            throw new Exception();
        }

        private static void SetYesNo(FamilyInstance instance, string name, bool value)
        {
            throw new Exception();
        }

        private static void SetLength(FamilyInstance instance, string name, double milllimetrs)
        {
            throw new Exception();
        }
    }
}
