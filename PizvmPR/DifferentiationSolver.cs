using System;
using System.Collections.Generic;

namespace PizvmPR
{
    public static class DifferentiationSolver
    {
        public class Result
        {
            public bool Success { get; set; }
            public double Derivative { get; set; }
            public double[] Coefficients { get; set; } // разделённые разности: a0, a1, a2, ...
            public string Polynomial { get; set; }    // человекочитаемая форма
            public string Message { get; set; }
        }

        // ПОЛИНОМ НЬЮТОНА (разделённые разности)

        public static Result ComputeDerivativeSimple(double[] x, double[] y, double point, int k)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length < 2)
                return Fail("x и y должны быть одинаковой длины ≥ 2");
            if (k < 0) return Fail("k ≥ 0");
            if (k >= x.Length) return new Result { Success = true, Derivative = 0.0, Message = "k ≥ n → 0" };

            int n = x.Length;
            var dd = new double[n, n];
            for (int i = 0; i < n; i++) dd[i, 0] = y[i];//нулевые разности
            for (int j = 1; j < n; j++)
                for (int i = 0; i < n - j; i++)
                    dd[i, j] = (dd[i + 1, j - 1] - dd[i, j - 1]) / (x[i + j] - x[i]);//разделенная разность j-го порядка

            double derivative = 0.0;

            // Для k=1: P'(x) = a1 + a2·[(x-x1)+(x-x0)] + a3·[(x-x1)(x-x2) + ...] + ...
            if (k == 1)
            {
                derivative = dd[0, 1]; // a1
                if (n > 2)
                {
                    derivative += dd[0, 2] * (2 * point - x[0] - x[1]); // a2 * ω₂'(x)
                }
                if (n > 3)
                {
                    // ω₃(x) = (x-x0)(x-x1)(x-x2)
                    // ω₃'(x) = (x-x1)(x-x2) + (x-x0)(x-x2) + (x-x0)(x-x1)
                    double w3p = (point - x[1]) * (point - x[2]) +
                                 (point - x[0]) * (point - x[2]) +
                                 (point - x[0]) * (point - x[1]);
                    derivative += dd[0, 3] * w3p;
                }
                // и т.д. — но для n=3 хватит первых двух
            }
            //P''(x) = a₂·ω₂''(x) + a₃·ω₃''(x) + a₄·ω₄''(x) + ... 
            else if (k == 2)
            {
                derivative = 0.0;
                if (n > 2)
                {
                    derivative += 2 * dd[0, 2]; // a2 * ω₂''(x) = 2a2
                }
                if (n > 3)
                {
                    // ω₃''(x) = 2[(x-x0) + (x-x1) + (x-x2)]
                    double w3pp = 2 * (3 * point - x[0] - x[1] - x[2]);
                    derivative += dd[0, 3] * w3pp;
                }
            }

            var coeffs = new double[n];
            for (int i = 0; i < n; i++) coeffs[i] = dd[0, i];

            return new Result
            {
                Success = true,
                Derivative = derivative,
                Coefficients = coeffs,
                Message = $"P⁽{k}⁾({point}) = {derivative:F8} (упрощённый метод)"
            };
        }
        private static Result Fail(string msg) => new() { Success = false, Message = msg };
    }
}