using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Plumbing;
using Autodesk.Revit.UI;
using Opn.Core;
using Opn.Revit.Adapter;
using Opn.Revit.UI;
using System;
using System.Windows.Interop;
using static Opn.Core.CrossingResult;

namespace Opn.Revit.Commands
{
    /// <summary>
    /// Кнопка 1, шаги 1а и 1б: круглое отверстие на пересечении трубы или круглого воздуховода и стены или перекрытия.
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

                var window = new SettingsWindow(links);
                new WindowInteropHelper(window).Owner = commandData.Application.MainWindowHandle;
                if (window.ShowDialog() != true) { return Result.Cancelled; }

                RevitLinkInstance mepLink = LinkProvider.Get(doc, window.MepLinkId);
                RevitLinkInstance hostLink = LinkProvider.Get(doc, window.HostLinkId);

                Reference mepRef = PickService.PickLinked(
                    uidoc,
                    mepLink,
                    "Выберите трубу или воздуховод в линке инженерной модели",
                    e => e is Pipe || e is Duct);
                if (mepRef == null)
                {
                    return Result.Cancelled;
                }

                // Читаем сразу, чтобы о неподходящем элементе сообщить до выбора основы.
                Element mepElement = mepLink.GetLinkDocument().GetElement(mepRef.LinkedElementId);
                AxisData axis = mepElement is Duct
                    ? DuctReader.Read(mepLink, mepRef)
                    : PipeReader.Read(mepLink, mepRef);

                bool isFloor = window.HostKind == HostKind.Floor;

                Reference hostRef = PickService.PickLinked(
                    uidoc,
                    hostLink,
                    isFloor ? "Выберите перекрытие" : "Выберите стену",
                    e => isFloor ? e is Floor : e is Wall);
                if (hostRef == null)
                {
                    return Result.Cancelled;
                }

                CrossingResult crossing;
                double hostWidthMm;
                if (isFloor)
                {
                    FloorData floor = FloorReader.Read(hostLink, hostRef, axis);
                    crossing = HostCrossing.Calculate(
                        axis.Start, axis.End,
                        floor.PointA, floor.NormalA,
                        floor.PointB, floor.NormalB);
                    hostWidthMm = floor.WidthMm;
                }

                else
                {
                    WallData wall = WallReader.Read(hostLink,hostRef, axis);
                    crossing = HostCrossing.Calculate(
                        axis.Start, axis.End,
                        wall.PointA, wall.NormalA,
                        wall.PointB, wall.NormalB);
                    hostWidthMm = wall.WidthMm;
                }
                
                if (!crossing.Ok)
                { throw new OpnException(crossing.Error); }

                if (!isFloor && Math.Abs(crossing.Normal.Z) > 1e-3)
                { throw new OpnException("Стена не вертикальна, такие стены не поддерживаются."); }

                double diameter = OpeningCalculator.HoleDiameter(axis.DiameterMm, window.OffsetMm);
                Vec3 insertion = isFloor
                    ? OpeningCalculator.FloorInsertion(crossing.Center, crossing.Thickness)
                    : crossing.Center;
                double rotation = isFloor ? 0.0 : OpeningCalculator.WallRotation(crossing.Normal);

                OpeningPlacer.PlaceRound(doc,
                    window.HostKind,
                    window.Section,
                    insertion,
                    rotation,
                    diameter,
                    crossing.Thickness);

                if (Math.Abs(crossing.Thickness - hostWidthMm) > 1.0)
                {
                    TaskDialog.Show(
                        "OPN",
                        $"Отверстие поставлено, но толщина по граням {crossing.Thickness:0.#} отличается от толщины по типу {hostWidthMm:0.#}");
                }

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
