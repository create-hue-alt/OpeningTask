using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Opn.Core
{
    /// <summary>
    /// Расчет размеров и положения круглого отверстия в стене. Все величины в миллиметрах 
    /// </summary>
    public static class OpeningCalculator
    {
        ///<summary>Диаметр отверстия = наружный диаметр трубы + отступ с каждой стороны.</summary>
        public static double HoleDiameter(double pipeOuterDiameter, double offset)
        { return pipeOuterDiameter + 2.0 * offset; }

        /// <summary>
        /// Точка вставки в перекрытие: в плане центр отверстия, по высоте верхняя грань.
        /// Начало координат семейства на верхней грани, глубина идет вниз.
        /// </summary>
        /// <param name="center"></param>
        /// <param name="thickness"></param>
        /// <returns></returns>
        public static Vec3 FloorInsertion(Vec3 center, double thickness)
        { return new Vec3(center.X, center.Y, center.Z + thickness / 2.0); }
                
        /// <summary>
        /// Угол поворота вокруг вертикальной оси (против часовой стрелки, если смотреть сверху),
        /// при котором локальная ось Y семейства (глубина) совпадает с горизонтальной нормалью стены.
        /// Знак нормали не важен, тело симметрично по глубине.
        /// </summary>
        public static double WallRotation(Vec3 wallNormal)
        { return Math.Atan2(-wallNormal.X, wallNormal.Y); }
    }
}
