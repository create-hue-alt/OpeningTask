using System;

namespace Opn.Core
{
    /// <summary>
    /// Результат расчета пересечения оси с двумя гранями хоста.
    /// </summary>
    public sealed class CrossingResult
    {
        public bool Ok;
        public string Error;

        ///<summary>Центр тела отверстия: ось элемента на средней плоскости хоста.</summary>
        public Vec3 Center;

        ///<summary>Единичная нормаль граней хоста.</summary>
        public Vec3 Normal;

        ///<summary>Расстояние между гранями, мм.</summary>
        public double Thickness;

        public static CrossingResult Fail(string error)
        {
            return new CrossingResult { Ok = false, Error = error };
        }

        /// <summary>
        /// Пересечение прямой оси инженерного элемента с двумя параллельными плоскостями граней хоста.
        /// Все величины в миллиметрах в одной системе координат. 
        /// </summary>
        public static class HostCrossing
        {
            // Косинус угла между осью и нормалью грани.
            // Меньше порога: ось считаем параллельной грани (около 0,06 градуса)
            private const double ParallelTolerance = 1e-3;

            // Допуск на параллельность граней: 1 - |nA·nB|.
            private const double PlanesTolerance = 1e-6;

            //Допуск по длине оси, мм.
            private const double RangeTolerance = 1e-6;

            public static CrossingResult Calculate(
                Vec3 axisStart,
                Vec3 axisEnd,
                Vec3 planeAPoint,
                Vec3 planeANormal,
                Vec3 planeBPoint,
                Vec3 planeBNormal)
            {
                Vec3 axis = axisEnd - axisStart;
                double length = axis.Length;

                if (length < 1e-6)
                { return CrossingResult.Fail("Ось элемента имеет нулевую длину."); }

                Vec3 direction = axis * (1.0 / length);
                Vec3 normalA = planeANormal.Normalized();
                Vec3 normalB = planeBNormal.Normalized();

                if(1.0 - Math.Abs(normalA.Dot(normalB)) > PlanesTolerance)
                { return CrossingResult.Fail("Грани стены не параллельны."); }

                double denominatorA = direction.Dot(normalA);
                double denominatorB = direction.Dot(normalB);
                
                if (Math.Abs(denominatorA) < ParallelTolerance || Math.Abs(denominatorB)< ParallelTolerance)
                { return CrossingResult.Fail("Ось элемента параллельна стене."); }

                double tA = (planeAPoint - axisStart).Dot(normalA) / denominatorA;
                double tB = (planeBPoint - axisStart).Dot(normalB) / denominatorB;

                if (tA < -RangeTolerance || tA > length + RangeTolerance ||
                    tB < -RangeTolerance || tB >  length + RangeTolerance )
                { return CrossingResult.Fail("Элемент не пересекает обе грани основы (ось не доходит до основы или заканчивается внутри нее)."); }

                return new CrossingResult
                {
                    Ok = true,
                    Center = axisStart + direction * ((tA + tB) / 2.0),
                    Normal = normalA,
                    Thickness = Math.Abs((planeBPoint - planeAPoint).Dot(normalA))
                };
            }
        }
    }
}
