using System;
using System.Text.RegularExpressions;
using NCalc;

namespace PizvmPR
{
    public static class IntegrationSolver
    {
        public class Result
        {
            public bool Success { get; set; }
            public double Value { get; set; }
            public string Message { get; set; }
        }

        // НОРМАЛИЗАЦИЯ ВЫРАЖЕНИЯ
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
            expr = Regex.Replace(expr, @"(\w+)\s*\^\s*(\d+)", "Pow($1,$2)");
            expr = Regex.Replace(expr, @"(\d+)\s*\^\s*(\w+)", "Pow($1,$2)");
            return expr;
        }

        // ВЫЧИСЛЕНИЕ f(x)
        private static double Eval(string expr, double x)
        {
            var e = new Expression(expr);
            e.Parameters["x"] = x;
            return Convert.ToDouble(e.Evaluate());
        }

        // ПРЯМОУГОЛЬНИКИ (середины)
        public static Result Rectangle(string func, double a, double b, int n)
        {
            if (n <= 0) return Fail("n должно быть > 0");
            if (a >= b) return Fail("Требуется a < b");

            try
            {
                func = Normalize(func);
                double h = (b - a) / n;
                double sum = 0.0;

                for (int i = 0; i < n; i++)
                {
                    double xi = a + (i + 0.5) * h;
                    sum += Eval(func, xi);
                }

                double result = h * sum;
                return new Result { Success = true, Value = result, Message = $"Прямоугольники, n={n}" };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе прямоугольников: {ex.Message}");
            }
        }

        // ТРАПЕЦИИ
        public static Result Trapezoid(string func, double a, double b, int n)
        {
            if (n <= 0) return Fail("n должно быть > 0");
            if (a >= b) return Fail("Требуется a < b");

            try
            {
                func = Normalize(func);
                double h = (b - a) / n;
                double sum = Eval(func, a) + Eval(func, b);

                for (int i = 1; i < n; i++)
                {
                    double xi = a + i * h;
                    sum += 2 * Eval(func, xi);
                }

                double result = h * sum / 2.0;
                return new Result { Success = true, Value = result, Message = $"Трапеции, n={n}" };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе трапеций: {ex.Message}");
            }
        }

        // СИМПСОН
        public static Result Simpson(string func, double a, double b, int n)
        {
            if (n <= 0) return Fail("n должно быть > 0");
            if (n % 2 != 0) return Fail("n должно быть чётным");
            if (a >= b) return Fail("Требуется a < b");

            try
            {
                func = Normalize(func);
                double h = (b - a) / n;
                double sum = Eval(func, a) + Eval(func, b);

                for (int i = 1; i < n; i++)
                {
                    double xi = a + i * h;
                    sum += (i % 2 == 1) ? 4 * Eval(func, xi) : 2 * Eval(func, xi);
                }

                double result = h * sum / 3.0;
                return new Result { Success = true, Value = result, Message = $"Симпсон, n={n}" };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе Симпсона: {ex.Message}");
            }
        }

        private static Result Fail(string msg) => new() { Success = false, Message = msg };
    }
}
