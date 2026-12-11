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
        public static Autodesk.Revit.DB.Reference PickLinked(UIDocument uidoc,
            RevitLinkInstance link, 
            string prompt, 
            Func<Element, bool> accept)
        {
            try
            {
                return uidoc.Selection.PickObject(ObjectType.LinkedElement, new LinkedFilter(link, accept), prompt);
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            { return null; }
        }

        private sealed class LinkedFilter : ISelectionFilter
        {
            private readonly RevitLinkInstance _link;
            private readonly Func<Element, bool> _accept;

            public LinkedFilter(RevitLinkInstance link, Func<Element, bool> accept)
            {
                _link = link;
                _accept = accept;
            }

            public bool AllowElement(Element elem)
            {
                return elem != null && elem.Id.IntegerValue == _link.Id.IntegerValue;
            }

            public bool AllowReference(Autodesk.Revit.DB.Reference reference, XYZ position)
            {
                if (reference == null ||
                    reference.ElementId.IntegerValue != _link.Id.IntegerValue ||
                    reference.LinkedElementId == ElementId.InvalidElementId)
                { return false; }

                Document linkDoc = _link.GetLinkDocument();
                Element linked = linkDoc == null ? null : linkDoc.GetElement(reference.LinkedElementId);
                return linked != null && _accept(linked);
            }
        }
    }
}
