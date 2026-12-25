using Autodesk.Revit.DB;
using Opn.Core;
using System;
using System.Linq;

namespace Opn.Revit.Adapter
{
    internal static class OpeningPlacer
    {
        /// <summary>
        /// Ставит отверстие в стене или перекрытии одной транзакцией.
        /// Пишутся только Круглое, глубина и диаметр (круглое) или длины A и B (прямоугольное).
        /// </summary>
        public static void Place(
            Document doc,
            HostKind hostKind,
            string section,
            Vec3 insertion,
            double rotationRadians,
            bool isRound,
            double diameterMm,
            double lengthAMm,
            double lengthBMm,
            double depthMm)
        {
            FamilySymbol symbol = FindSymbol(doc,
                FamilyNames.FamilyFor(hostKind),
                FamilyNames.TypeForSection(section));

            XYZ point = Units.ToXyz(insertion);
            Level level = hostKind == HostKind.Floor
                ? FindNearestLevel(doc, point.Z)
                : FindLevel(doc, point.Z);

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

                instance
                    .get_Parameter(BuiltInParameter.INSTANCE_ELEVATION_PARAM)
                    .Set(point.Z - level.Elevation);

                SetYesNo(instance, FamilyNames.Round, isRound);
                if (isRound)
                {
                    SetLength(instance, FamilyNames.Diameter, diameterMm);
                }
                else
                {
                    SetLength(instance, FamilyNames.LengthA, lengthAMm);
                    SetLength(instance, FamilyNames.LengthB, lengthBMm);
                }
                SetLength(instance, FamilyNames.Depth, depthMm);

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
            FamilySymbol symbol = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault(s => s.FamilyName == familyName && s.Name == typeName);

            if (symbol == null)
            {
                throw new OpnException(
                    $"В модели не загружено семейство {familyName} с типом {typeName}.");
            }

            return symbol;
        }

        /// <summary>
        /// Ближайший уровень на отметке точки вставки или ниже;
        /// если таких нет, самый нижний.
        /// </summary>
        private static Level FindLevel(Document doc, double elevationFeet)
        {
            var levels = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(l => l.Elevation)
                .ToList();
            if (levels.Count == 0)
            {
                throw new OpnException("В модели нет уровней.");
            }

            Level below = levels.LastOrDefault(l => l.Elevation <= elevationFeet + 1e-6);
            return below ?? levels[0];
        }

        /// <summary>
        /// Уровень ближайший к отметке. Для перекрытия это отметка верхней грани:
        /// плита может лежать чуть ниже своего уровня.
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="elevationFeet"></param>
        /// <returns></returns>
        /// <exception cref="OpnException"></exception>
        private static Level FindNearestLevel(Document doc, double elevationFeet)
        {
            Level nearest = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(l => Math.Abs(l.Elevation - elevationFeet))
                .FirstOrDefault();
            if (nearest == null)
            {
                throw new OpnException("В модели нет уровней.");
            }
            return nearest;
        }

        private static Parameter Require(FamilyInstance instance, string name)
        {
            Parameter parameter = instance.LookupParameter(name);
            if (parameter == null || parameter.IsReadOnly)
            {
                throw new OpnException($"В семействе нет параметра {name} или он доступен только для чтения.");
            }

            return parameter;
        }

        private static void SetYesNo(FamilyInstance instance, string name, bool value)
        {
            Parameter parameter = Require(instance, name);
            if (parameter.StorageType != StorageType.Integer)
            {
                throw new OpnException($"Параметр {name} должен быть типа Да/Нет.");
            }

            parameter.Set(value ? 1 : 0);
        }

        private static void SetLength(FamilyInstance instance, string name, double milllimetrs)
        {
            Parameter parameter = Require(instance, name);
            if (parameter.StorageType != StorageType.Double)
            {
                throw new OpnException($"Параметр {name} должен быть числовым.");
            }

            parameter.Set(Units.MmToFeet(milllimetrs));
        }
    }
}
