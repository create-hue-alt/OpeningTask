using System;

namespace Opn.Core
{
    /// <summary>
    /// Размеры A (вдоль локальной X семейства) и B прямоугольного отверстия, мм.
    /// </summary>
    public static class RectSection
    {
        /// <summary>
        /// Стена: A по горизонтали, B по высоте. Крен считается вокруг оси элемента,
        /// при крене берется охватывающий прямоугольник. Наклон оси размер не меняет.
        /// </summary>
        public static void ForWall(
            Vec3 axis,
            Vec3 widthDirection,
            double width,
            double height,
            double offset,
            out double a,
            out double b)
        {
            Vec3 d = axis.Normalized();
            // Горизонталь и "верх" в плоскости сечения элемента.
            // Вертикальная ось сюда не попадает: она параллельна стене.
            Vec3 side = new Vec3(-d.Y, d.X, 0).Normalized();
            Vec3 up = d.Cross(side);

            Vec3 u = widthDirection.Normalized();
            Vec3 v = d.Cross(u);

            a = width * Math.Abs(u.Dot(side)) + height * Math.Abs(v.Dot(side)) + 2.0 * offset;
            b = width * Math.Abs(u.Dot(up)) + height * Math.Abs (v.Dot(up)) + 2.0 * offset; 
        }
        /// <summary>
        /// Диагональ сечения: наименьший диаметр круга, в который впишется прямоугольник.
        /// </summary>
        public static double Diagonal(double width, double height)
        { return Math.Sqrt(width * width + height * height); }

        /// <summary>
        /// Перекрытие: отверстие поворачивается вместе с сечением, А по ширине, В по высоте сечения.
        /// </summary>
        public static void ForFloor(double width, double height, double offset, out double a, out double b)
        {
            a = width + 2.0 * offset;
            b = height + 2.0 * offset;
        }
    }
}
