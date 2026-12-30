using System;
using System.Collections.Generic;

namespace Opn.Core
{
    /// <summary>
    /// Один слой пакета: две боковые грани стены в системе модели ОТВ, мм.
    /// </summary>
    public sealed class HostLayer
    {
        public Vec3 PointA;
        public Vec3 NormalA;
        public Vec3 PointB;
        public Vec3 NormalB;

        ///<summary>Толщина по типу стены.</summary>
        public double WidthMm;

        ///<summary>Ось попала только в одну из двух граней</summary>
        public bool Partial;

        /// <summary>Сколько слоев вошло в пакет.</summary>
        public int Count = 1; 
    }

    /// <summary>
    /// Пакет параллельных слоев, стоящих рядом.
    /// </summary>
    
    public static class HostStack
    {
        /// <summary>Наибольший зазор в свету между солями одного пакета.</summary>
        public const double MaxGapMm = 50.0;

        ///<summary>На сколько продлевается ось за концы элемента при поиске слоев.</summary>
        public const double AxisExtensionMm = 2000.0;

        // Погрешность координат, мм.
        private const double Epsilon = 0.01;

        // На сколько грань может выйти за конец элемента без предупреждения, мм.
        private const double EndTolerance = 1.0;

        /// <summary>
        /// Собираем пакет вокруг выбранного слоя и возвращает две его крайние грани.
        /// Partial = true, если хотя бы один слой пакета пройден не полностью.
        /// </summary>
        public static HostLayer Merge(HostLayer picked, IList<HostLayer> neighbours)
        {
            Vec3 n = picked.NormalA.Normalized();

            var result = new HostLayer { Partial = picked.Partial};
            double min = double.MaxValue;
            double max = double.MinValue;

            Include(result, picked, n, ref min, ref max);
            int count = 1;

            var rest = new List<HostLayer>(neighbours);
            bool added = true;

            // Проверяем, пока пакет растет: порядок слоев в списке произвольный.
            while (added)
            {
                added = false;
                for (int i = rest.Count - 1; i >= 0; i--)
                {
                    double a = rest[i].PointA.Dot(n);
                    double b = rest[i].PointB.Dot(n);

                    if (Math.Min(a, b) <= max + MaxGapMm + Epsilon &&
                        Math.Max(a, b) >= min - MaxGapMm - Epsilon)
                    {
                        Include(result, rest[i], n, ref min, ref max);
                        count++;
                        rest.RemoveAt(i);
                        added = true;
                    }
                }
            }

            result.WidthMm = max - min;
            result.Count = count;
            return result;
        }

        /// <summary>Добавляет слой в пакет при необходимости заменяет крайние грани.</summary>
        private static void Include(HostLayer stack, HostLayer layer, Vec3 n, ref double min, ref double max)
        {
            Take(stack, layer.PointA, layer.NormalA, n, ref min, ref max);
            Take(stack, layer.PointB, layer.NormalB, n, ref min, ref max);
            stack.Partial |= layer.Partial;
        }

        private static void Take(HostLayer stack, Vec3 point, Vec3 normal, Vec3 n, ref double min, ref double max)
        {
            double position = point.Dot(n);
            // Грань A смотрит туда же, куда грань A выбранного слоя: от нее зависит поворот отверстия.
            if (position > max) { max = position; stack.PointA = point; stack.NormalA = normal; }
            if (position < min) { min = position; stack.PointB = point; stack.NormalB = normal; }
        }

        /// <summary>
        /// Как настоящий элемент (без продления) проходит через пакет.
        /// entered: элемент заходит внутрь пакета; fully: проходит его насквозь.
        /// </summary>
        public static void CheckPassage(
            Vec3 axisStart,
            Vec3 axisEnd,
            Vec3 center,
            Vec3 normal,
            double thickness,
            out bool entered,
            out bool fully)
        {
            Vec3 axis = axisEnd - axisStart;
            double length = axis.Length;
            Vec3 direction = axis * (1.0 / length);

            double middle = (center - axisStart).Dot(direction);
            double half = thickness / 2.0 / Math.Abs(direction.Dot(normal));

            entered = middle + half > EndTolerance && middle - half < length - EndTolerance;
            fully = middle - half >= -EndTolerance && middle + half <= length + EndTolerance;
        }
    }
}
