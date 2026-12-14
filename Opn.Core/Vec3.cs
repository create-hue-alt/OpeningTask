using System;

namespace Opn.Core
{
    /// <summary>
    /// Точка или вектор в миллиметрах.
    /// </summary>
    public struct Vec3
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public Vec3(double x, double y, double z)
        {
            X = x; Y = y; Z = z;
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, Vec3 b) => new Vec3(a.X * b.X, a.Y * b.Y, a.Z * b.Z);

        public double Dot(Vec3 other) => X * other.X + Y * other.Y + Z * other.Z;

        public double Lenght => Math.Sqrt(Dot(this));

        public Vec3 Normalized()
        {
            double length = Lenght;
            return new Vec3(X /  length, Y / length, Z / length);
        }
    }
}
