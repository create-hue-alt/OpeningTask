using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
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
    /// Кнопка 1, шаги 1–4: отверстие на пересечении трубы, воздуховода, лотка или короба и стены или перекрытия.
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
                    "Выберите трубу, воздуховод, лоток или короб в линке инженерной модели",
                    e => e is Pipe || e is Duct || e is CableTray || e is Conduit);
                if (mepRef == null)
                {
                    return Result.Cancelled;
                }

                // Читаем сразу, чтобы о неподходящем элементе сообщить до выбора основы.
                Element mepElement = mepLink.GetLinkDocument().GetElement(mepRef.LinkedElementId);
                AxisData axis;
                if (mepElement is Duct)
                { axis = DuctReader.Read(mepLink, mepRef); }
                else if (mepElement is CableTray)
                { axis = CableTrayReader.Read(mepLink, mepRef); }
                else if (mepElement is Conduit)
                { axis = ConduitReader.Read(mepLink, mepRef); }
                else
                { axis = PipeReader.Read(mepLink, mepRef); }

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

                Vec3 insertion = isFloor
                    ? OpeningCalculator.FloorInsertion(crossing.Center, crossing.Thickness)
                    : crossing.Center;
                double rotation = isFloor ? 0.0 : OpeningCalculator.WallRotation(crossing.Normal);
                
                double diameter = 0;
                double lengthA = 0;
                double lengthB = 0;
                
                if (window.IsRoundHole)
                {
                    double size = axis.isRound
                        ? axis.DiameterMm
                        : RectSection.Diagonal(axis.WidthMm, axis.HeightMm);
                    diameter = OpeningCalculator.HoleDiameter(size, window.OffsetMm);
                }
                else if (axis.isRound)
                {
                    lengthA = OpeningCalculator.HoleDiameter(axis.DiameterMm, window.OffsetMm);
                    lengthB = lengthA;
                }
                else if (isFloor)
                {
                    RectSection.ForFloor(
                        axis.WidthMm, axis.HeightMm, window.OffsetMm,
                        out lengthA, out lengthB);
                    rotation = OpeningCalculator.FloorRotation(axis.WidthDirection);
                }
                else
                {
                    RectSection.ForWall(
                        axis.End - axis.Start, axis.WidthDirection,
                        axis.WidthMm, axis.HeightMm, window.OffsetMm,
                        out lengthA, out lengthB);
                }

                OpeningPlacer.Place(doc,
                    window.HostKind,
                    window.Section,
                    insertion,
                    rotation,
                    window.IsRoundHole,
                    diameter,
                    lengthA,
                    lengthB,
                    crossing.Thickness);

                if (Math.Abs(crossing.Thickness - hostWidthMm) > 1.0)
                {
                    TaskDialog.Show(
                        "OPN",
                        $"Отверстие поставлено, но толщина по граням {crossing.Thickness:0.#} отличается от толщины по типу {hostWidthMm:0.#}");
                }

                double deviation = OpeningCalculator.DeviationFromNormal(axis.End - axis.Start, crossing.Normal);
                if (deviation > OpeningCalculator.ObliqueWarningDegrees)
                {
                    TaskDialog.Show(
                        "OPN",
                        $"Отверстие поставлено, но элемент проходит под углом {deviation:0.#}° к перпендикуляру. " +
                        $"Размер рассчитан без учета наклона, проверьте, что элемент помещается в отверстие.");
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
