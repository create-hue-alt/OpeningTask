using Autodesk.Revit.DB;
using System.Collections.Generic;
using System.Linq;

namespace Opn.Revit.Adapter
{
    internal static class LinkProvider
    {
        ///<summary>Есть ли в модели ОТВ хотя бы один загруженный линк.</summary>
        public static bool AnyLoaded(Document doc)
        {
            return GetLoaded(doc).Any();
        }


        /// <summary>Все загруженные линки модели ОТВ.</summary>
        public static IEnumerable<RevitLinkInstance> GetLoaded(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(RevitLinkInstance))
                .Cast<RevitLinkInstance>()
                .Where(link => link.GetLinkDocument() != null);
        }

        /// <summary>
        /// Линк, в котором пользователь выбрал элемент.
        /// </summary>
        public static RevitLinkInstance Get(Document doc, Reference reference)
        {
            var instance = doc.GetElement(reference.ElementId) as RevitLinkInstance;
            if (instance == null || instance.GetLinkDocument() == null)
            {
                throw new OpnException("Линк не найден или не загружен.");
            }
            
            return instance;
        }
    }
}