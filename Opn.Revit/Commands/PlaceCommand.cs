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
using System.Collections.Generic;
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

            int placed = 0;

            try
            {
                if (!LinkProvider.AnyLoaded(doc))
                {
                    throw new OpnException("Нет загруженных линков.");
                }

                var window = new SettingsWindow();
                new WindowInteropHelper(window).Owner = commandData.Application.MainWindowHandle;
                if (window.ShowDialog() != true) { return Result.Cancelled; }

                // Настройки общие на весь цикл. Каждое отверстие ставится своей транзакцией.
                while (true)
                {
                    try
                    {
                        Reference mepRef = PickService.PickLinked(
                            uidoc,
                            "Выберите трубу, воздуховод, лоток или короб (Esc: завершить)",
                            e => e is Pipe || e is Duct || e is CableTray || e is Conduit);
                        if (mepRef == null)
                        {
                            break;
                        }

                        RevitLinkInstance mepLink = LinkProvider.Get(doc, mepRef);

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
                            isFloor ? "Выберите перекрытие (Esc: завершить)" : "Выберите стену (Esc: завершить)",
                            e => isFloor ? e is Floor : e is Wall);
                        if (hostRef == null)
                        {
                            break;
                        }

                        RevitLinkInstance hostLink = LinkProvider.Get(doc, hostRef);

                        CrossingResult crossing;
                        double hostWidthMm;
                        bool partial = false;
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
                            HostLayer picked = WallReader.Read(hostLink, hostRef, axis);
                            List<HostLayer> neighbours = WallReader.ReadNeighbors(doc, hostLink, hostRef, axis);
                            HostLayer stack = HostStack.Merge(picked, neighbours);

                            Vec3 extension = (axis.End - axis.Start).Normalized() * HostStack.AxisExtensionMm;
                            crossing = HostCrossing.Calculate(
                                axis.Start - extension, axis.End + extension,
                                stack.PointA, stack.NormalA,
                                stack.PointB, stack.NormalB);

                            // Сравнение толщины с типом имеет смысл только для одиночной стены:
                            // в пакете могут быть зазоры и наложения.
                            hostWidthMm = stack.Count == 1 ? picked.WidthMm : double.NaN;

                            if (crossing.Ok)
                            {
                                bool entered;
                                bool fully;
                                HostStack.CheckPassage(
                                    axis.Start, axis.End,
                                    crossing.Center, crossing.Normal, crossing.Thickness,
                                    out entered, out fully);
                                if (!entered)
                                { throw new OpnException("Труба не доходит до стены."); }
                                partial = !fully || stack.Partial;
                            }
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
                        placed++;

                        if (partial)
                        {
                            TaskDialog.Show(
                                "ОТВ",
                                "Отверстие поставлено на всю толщину, но элемент проходит не все слои полностью. Проверьте отверстие.");
                        }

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
                    }
                    catch (OpnException ex)
                    {
                        // Неподходящая пара: сообщаем и переходим к следующей.
                        TaskDialog.Show("ОТВ", ex.Message);
                    }
                    catch (Exception ex)
                    {
                        // Непредвиденная ошибка: выходим, чтобы не зациклиться.
                        TaskDialog.Show("ОТВ", ex.Message);
                        break;
                    }
                }

                // При Cancelled Revit откатил бы и уже поставленные отверстия.
                return placed > 0 ? Result.Succeeded : Result.Cancelled;

            }
            catch (Exception ex)
            {
                TaskDialog.Show("ОТВ", ex.Message);
                return Result.Cancelled;
            }
        }
    }

}
