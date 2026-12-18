using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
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

                var window = new SettingsWindow(links);
                new WindowInteropHelper(window).Owner = commandData.Application.MainWindowHandle;
                if (window.ShowDialog() != true) { return Result.Cancelled; }

                RevitLinkInstance pipeLink = LinkProvider.Get(doc, window.PipeLinkId);
                RevitLinkInstance hostLink = LinkProvider.Get(doc, window.HostLinkId);

                Reference pipeRef = PickService.PickLinked(
                    uidoc,
                    pipeLink,
                    "Выберите трубу в линке инженерной модели",
                    e => e is Autodesk.Revit.DB.Plumbing.Pipe);
                if (pipeRef == null)
                {
                    return Result.Cancelled;
                }

                Reference wallRef = PickService.PickLinked(
                    uidoc, hostLink, "Выберите стену", e => e is Wall);
                if (wallRef == null)
                {
                    return Result.Cancelled;
                }

                PipeData pipe = PipeReader.Read(pipeLink, pipeRef);
                WallData wall = WallReader.Read(hostLink, wallRef, pipe);

                CrossingResult crossing = HostCrossing.Calculate(
                    pipe.Start, pipe.End, wall.PointA, wall.NormalA, wall.PointB, wall.NormalB);
                if (!crossing.Ok)
                { throw new OpnException(crossing.Error); }

                if (Math.Abs(crossing.Normal.Z) > 1e-3)
                { throw new OpnException("Стена не вертикальна, такие стены не поддерживаются."); }

                double diameter = OpeningCalculator.HoleDiameter(pipe.OuterDiameterMm, window.OffsetMm);
                Vec3 insertion = OpeningCalculator.WallInsertionPoint(crossing.Center, diameter);
                double rotation = OpeningCalculator.WallRotation(crossing.Normal);

                OpeningPlacer.PlaceRoundInWall(doc,
                    window.Section,
                    insertion,
                    rotation,
                    diameter,
                    crossing.Thickness);

                if (Math.Abs(crossing.Thickness - wall.WidthMm) > 1.0)
                {
                    TaskDialog.Show(
                        "OPN",
                        $"Отверстие поставлено, но толщина по граням {crossing.Thickness:0.#} отличается от толщины стены {wall.WidthMm:0.#}");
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
