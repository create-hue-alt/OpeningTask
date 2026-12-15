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
        /// Точка вставки семейства отверстия в стене. По глубине начало в середине тела,
        /// по высоте внизу тела, поэтому точка лежит на D/2 ниже центра отверстия.
        /// </summary>
        public static Vec3 WallInsertionPoint(Vec3 center, double holeDiameter)
        { return new Vec3(center.X, center.Y, center.Z - holeDiameter / 2.0); }

        /// <summary>
        /// Угол поворота вокруг вертикальной оси (против часовой стрелки, если смотреть сверху),
        /// при котором локальная ось Y семейства (глубина) совпадает с горизонтальной нормалью стены.
        /// Знак нормали не важен, тело симметрично по глубине.
        /// </summary>
        public static double WallRotation(Vec3 wallNormal)
        { return Math.Atan2(-wallNormal.X, wallNormal.Y); }
    }
}
