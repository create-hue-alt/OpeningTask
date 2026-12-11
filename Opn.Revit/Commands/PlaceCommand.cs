using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Opn.Revit.Adapter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Opn.Revit.Cammands
{
    /// <summary>
    /// Кнопка 1, шаг 1а: круглое отверстие на пересечение труб и стены.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    internal class PlaceCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            try
            {
                var links = LinkProvider.GetLoaded(doc);
                if (links.Count < 2)
                {
                    throw new OpnException("Нужно два загруженных линка: инженерная модель и модель АР/КР.");
                }

                var window = 

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("ОТВ", ex.Message);
                return Result.Cancelled;
            }
        }
    }
}
