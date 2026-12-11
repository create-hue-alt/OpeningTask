using Autodesk.Revit.DB;
using Opn.Revit.UI;
using System.Collections.Generic;

namespace Opn.Revit.Adapter
{
    internal class LinkProvider
    {
        ///<summary>Загруженные линки модели ОТВ</summary>
        public static List<LinkItem> GetLoaded(Document doc)
        {
            var result = new List<LinkItem>();
            foreach (RevitLinkInstance instance in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance)))
            {
                if (instance.GetLinkDocument() != null) 
                {
                    result.Add(new LinkItem(instance.Id.IntegerValue, instance.Name));
                }
            }

            return result;
        }

        public static RevitLinkInstance Get(Document doc, int id)
        {
            var instance = doc.GetElement(new ElementId(id)) as RevitLinkInstance;
            if (instance == null || instance.GetLinkDocument() == null)
            {
                throw new OpnException("Линк не найден или не загружен.");
            }
            
            return instance;
        }
    }
}