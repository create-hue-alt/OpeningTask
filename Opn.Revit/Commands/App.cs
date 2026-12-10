//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using Autodesk.Revit.UI;

//namespace Opn.Revit.Commands
//{
//    /// <summary>
//    /// Вкладка "ОТВ" на ленте и кнопка "Разместить отверстие на пересечение"
//    /// </summary>
//    public class App : IExternalApplication
//    {
//        private const string TabName = "ОТВ";

//        public Result OnStartup(UIControlledApplication application)
//        {
//            try
//            {
//                application.CreateRibbonTab(TabName);
//            }
//            catch (ArgumentException)
//            {
//                // Вкладка уже существует.
//            }

//            RibbonPanel panel = application.CreateRibbonPanel(TabName, "Отверстия");
//        }
//        public Result OnShutdown(UIControlledApplication application)
//        {
//            throw new NotImplementedException();
//        }
//    }
//}
