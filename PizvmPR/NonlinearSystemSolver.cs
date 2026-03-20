using System;
using System.Text;
using System.Text.RegularExpressions;
using NCalc;

namespace PizvmPR
{
    public static class NonlinearSystemSolver
    {
        public class Result
        {
            public bool Success { get; set; }
            public double X { get; set; }
            public double Y { get; set; }
            public int Iterations { get; set; }
            public string Message { get; set; }
        }

        private static string Normalize(string expr)
        {
            expr = Regex.Replace(expr, @"\bsin\b", "Sin", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bcos\b", "Cos", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\btan\b", "Tan", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bexp\b", "Exp", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\blog10\b", "Log10", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\blog\b|\bln\b", "Log", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bsqrt\b", "Sqrt", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\babs\b", "Abs", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"(\w+)\s*\^\s*(\d+)", "Pow($1,$2)"); // x^2 → Pow(x,2)
            expr = Regex.Replace(expr, @"(\d+)\s*\^\s*(\w+)", "Pow($1,$2)"); // 2^x → Pow(2,x)
            return expr;
        }

        // ВЫЧИСЛЕНИЕ f(x, y)
        private static double Eval(string expr, double x, double y)
        {
            var e = new Expression(expr);
            e.Parameters["x"] = x;
            e.Parameters["y"] = y;
            return Convert.ToDouble(e.Evaluate());
        }

        // ЧИСЛЕННЫЙ ЯКОБИАН (центральные разности)
        private static double[,] NumericalJacobian(string f1, string f2, double x, double y, double h = 1e-6)
        {
            return new double[,]
            {
                {
                    (Eval(f1, x + h, y) - Eval(f1, x - h, y)) / (2 * h), // df1/dx
                    (Eval(f1, x, y + h) - Eval(f1, x, y - h)) / (2 * h)  // df1/dy
                },
                {
                    (Eval(f2, x + h, y) - Eval(f2, x - h, y)) / (2 * h), // df2/dx
                    (Eval(f2, x, y + h) - Eval(f2, x, y - h)) / (2 * h)  // df2/dy
                }
            };
        }

        // РЕШЕНИЕ 2×2
        private static bool Solve2x2(double[,] A, double[] b, out double dx, out double dy)
        {
            double det = A[0, 0] * A[1, 1] - A[0, 1] * A[1, 0];
            if (Math.Abs(det) < 1e-14) { dx = dy = 0; return false; }
            dx = (b[0] * A[1, 1] - b[1] * A[0, 1]) / det;
            dy = (A[0, 0] * b[1] - A[1, 0] * b[0]) / det;
            return true;
        }

        // МЕТОД НЬЮТОНА
        public static Result Newton(string f1, string f2, double x0, double y0,
                                   double tol = 1e-8, int maxIter = 30)
        {
            f1 = Normalize(f1); f2 = Normalize(f2);
            double x = x0, y = y0;

            for (int k = 0; k < maxIter; k++)
            {
                double f1v = Eval(f1, x, y);
                double f2v = Eval(f2, x, y);
                double norm = Math.Sqrt(f1v * f1v + f2v * f2v);

                if (norm < tol)
                    return new Result { Success = true, X = x, Y = y, Iterations = k, Message = $"Сходится за {k} итераций" };

                var J = NumericalJacobian(f1, f2, x, y);
                if (!Solve2x2(J, new double[] { -f1v, -f2v }, out double dx, out double dy))
                    return new Result { Success = false, X = x, Y = y, Iterations = k, Message = "Якобиан вырожден" };

                x += dx;
                y += dy;
            }

            return new Result { Success = false, X = x, Y = y, Iterations = maxIter, Message = $"Не сошлось за {maxIter} итераций" };
        }

        // МЕТОД ПРОСТЫХ ИТЕРАЦИЙ
        // Требует приведения системы к виду: x = φ₁(x, y), y = φ₂(x, y)
        // Но сделаем его универсальным через перенос:
        //   f1(x,y)=0  →  x = x + λ·f1(x,y)   (релаксация)
        //   f2(x,y)=0  →  y = y + λ·f2(x,y)
        // Это метод последовательных приближений с параметром λ
        public static Result SimpleIterationCanonical(
    string phi1,   // x = phi1(y)   - выражение для x
    string phi2,   // y = phi2(x)   - выражение для y
    double x0, double y0,
    double tol = 1e-8, int maxIter = 100)
        {
            phi1 = Normalize(phi1);
            phi2 = Normalize(phi2);

            double x = x0, y = y0;

            for (int k = 0; k < maxIter; k++)
            {
                double xNew, yNew;
                try
                {
                    // x_{k+1} = φ₁(y_k)
                    xNew = Eval(phi1, 0, y);   // x не используется в phi1 (только y)
                                               // y_{k+1} = φ₂(x_{k+1}) — ЗЕЙДЕЛЕВСКИЙ ВАРИАНТ (лучше сходится)
                    yNew = Eval(phi2, xNew, 0); // y не используется в phi2 (только x)
                }
                catch (Exception ex)
                {
                    return new Result { Success = false, Message = $"Ошибка вычисления φ: {ex.Message}" };
                }

                double dx = Math.Abs(xNew - x);
                double dy = Math.Abs(yNew - y);
                double norm = Math.Sqrt(dx * dx + dy * dy);

                if (norm < tol)
                    return new Result { Success = true, X = xNew, Y = yNew, Iterations = k + 1, Message = $"Сходится за {k + 1} итераций" };

                x = xNew;
                y = yNew;
            }

            return new Result { Success = false, X = x, Y = y, Iterations = maxIter, Message = $"Не сошлось за {maxIter} итераций" };
        }
    }
}