using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;

namespace Opn.Revit.Adapter
{
    internal static class PickService
    {
        ///<summary>
        /// Выбор элемента в указанном линке. Возвращает null, если пользователь нажал Esc.
        /// Фильтр пропускает только элементы этого линка, для которых accept вернул true.
        /// </summary>
        public static Autodesk.Revit.DB.Reference PickLinked(
            UIDocument uidoc,
            string prompt, 
            Func<Element, bool> accept)
        {
            try
            {
                return uidoc.Selection.PickObject(ObjectType.LinkedElement, new LinkedFilter(uidoc.Document, accept), prompt);
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            { return null; }
        }

        private sealed class LinkedFilter : ISelectionFilter
        {
            private readonly Document _doc;
            private readonly Func<Element, bool> _accept;

            public LinkedFilter(Document doc, Func<Element, bool> accept)
            {
                _doc = doc;
                _accept = accept;
            }

            public bool AllowElement(Element elem)
            {
                return elem is RevitLinkInstance;
            }

            public bool AllowReference(Autodesk.Revit.DB.Reference reference, XYZ position)
            {
                if (reference == null ||
                    reference.LinkedElementId == ElementId.InvalidElementId)
                { return false; }

                var link = _doc.GetElement(reference.ElementId) as RevitLinkInstance;
                Document linkDoc = link == null ? null : link.GetLinkDocument();
                Element linked = linkDoc == null ? null : linkDoc.GetElement(reference.LinkedElementId);
                return linked != null && _accept(linked);
            }
        }
    }
}
