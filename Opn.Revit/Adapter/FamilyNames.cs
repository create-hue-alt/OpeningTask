using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Opn.Revit.Adapter
{
    /// <summary>
    /// Единственное место с именами семейств, типов и параметров.
    /// </summary>
    internal static class FamilyNames
    {
        public const string WallFamily = "LAN_Задание_Отверстие в стене_(Spr)";

        //параметры экземпляра стены, в которые пишем (все свободны, не формулы)
        public const string WallRound = "Круглое";
        public const string WallDiametr = "_димаетр";
        public const string WallDepth = "_глубина";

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
