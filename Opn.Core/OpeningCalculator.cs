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
        ///<summary>Диаметр отверстия =  диаметр элемента + отступ с каждой стороны.</summary>
        public static double HoleDiameter(double elementDiameter, double offset)
        { return elementDiameter + 2.0 * offset; }

        /// <summary>
        /// Точка вставки в перекрытие: в плане центр отверстия, по высоте верхняя грань.
        /// Начало координат семейства на верхней грани, глубина идет вниз.
        /// </summary>
        public static Vec3 FloorInsertion(Vec3 center, double thickness)
        { return new Vec3(center.X, center.Y, center.Z + thickness / 2.0); }
                
        /// <summary>
        /// Угол поворота вокруг вертикальной оси (против часовой стрелки, если смотреть сверху),
        /// при котором локальная ось Y семейства (глубина) совпадает с горизонтальной нормалью стены.
        /// Знак нормали не важен, тело симметрично по глубине.
        /// </summary>
        public static double WallRotation(Vec3 wallNormal)
        { return Math.Atan2(-wallNormal.X, wallNormal.Y); }

        /// <summary>
        /// Угол поворота в перекрытии, при котором локальная ось X семейства (длина А)
        /// совпадает с горизонтальной проекцией направления ширины сечения.
        /// </summary>
        public static double FloorRotation(Vec3 widthDirection)
        { return Math.Atan2(widthDirection.Y, widthDirection.X); }

        /// <summary>
        /// Отклонение, начиная с которого проход считается косым, градусы.
        /// </summary>
        public const double ObliqueWarningDegrees = 5.0;

        public static double DeviationFromNormal(Vec3 axis, Vec3 normal)
        {
            double cos = Math.Abs(axis.Normalized().Dot(normal.Normalized()));
            return Math.Acos(Math.Min(1.0, cos)) * 180.0 / Math.PI;
        }
    }
}
