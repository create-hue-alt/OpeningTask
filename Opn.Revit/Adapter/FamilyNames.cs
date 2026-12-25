using Opn.Core;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Единственное место с именами семейств, типов и параметров.
    /// </summary>
    internal static class FamilyNames
    {
        public const string WallFamily = "LAN_Задание_Отверстие в стене_(Spr)";

        public const string FloorFamily = "LAN_Задание_Отверстие в перекрытии_(Spr)";

        //параметры экземпляра стены, в которые пишем (все свободны, не формулы)
        public const string Round = "Круглое";
        public const string Diameter = "_диаметр";
        public const string Depth = "_глубина";

        // Буквы A и B латинские. Имена одинаковы для стены и перекрытия.
        public const string LengthA = "_длина_A";
        public const string LengthB = "_длина_B";

        public static string FamilyFor(HostKind hostKind)
        {
            return hostKind == HostKind.Floor ? FloorFamily : WallFamily;
        }

        public static readonly string[] Sections = { "ОВ", 
            "ДУ", 
            "ОТ", 
            "ТС", 
            "ХС", 
            "ВК", 
            "АПТ", 
            "ВПВ", 
            "ГПТ", 
            "СС", 
            "ЭОМ", 
            "ТХ" };

        public static string TypeForSection(string section)
        {
            switch(section)
            {
                case "ОВ": return "Тип1.1_ОВ";
                case "ДУ": return "Тип1.2_ДУ";
                case "ОТ": return "Тип1.3_ОТ";
                case "ТС": return "Тип1.4_ТС";
                case "ХС": return "Тип1.5_ХС";
                case "ВК": return "Тип2.1_ВК";
                case "АПТ": return "Тип2.2_АПТ";
                case "ВПВ": return "Тип2.3_ВПВ";
                case "ГПТ": return "Тип2.4_ГПТ";
                case "СС": return "Тип3.1_СС";
                case "ЭОМ": return "Тип4.1_ЭОМ";
                case "ТХ": return "Тип5_ТХ";
                default:
                    throw new OpnException("Неизвестный раздел: " +  section);
            }
        }
        
    }
}
