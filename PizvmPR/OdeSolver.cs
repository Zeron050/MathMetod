using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using NCalc;

namespace PizvmPR
{
    public static class OdeSolver
    {
        public class Result
        {
            public bool Success { get; set; }
            public List<(double x, double y)> Points { get; set; }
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
            expr = expr.Replace("^", "Pow");
            return expr;
        }

        private static double Eval(string expr, double x, double y)
        {
            var e = new Expression(expr);
            e.Parameters["x"] = x;
            e.Parameters["y"] = y;
            return Convert.ToDouble(e.Evaluate());
        }

        // МЕТОД ЭЙЛЕРА
        public static Result Euler(string fExpr, double x0, double y0, double h, double xEnd)
        {
            if (h <= 0) return Fail("Шаг h должен быть > 0");
            if (xEnd < x0) return Fail("xEnd должно быть ≥ x0");

            try
            {
                fExpr = Normalize(fExpr);
                var points = new List<(double x, double y)>();
                double x = x0, y = y0;
                points.Add((x, y));

                int maxSteps = 10000;
                int step = 0;
                while (x < xEnd && step < maxSteps)
                {
                    double k1 = Eval(fExpr, x, y);//  Вычисление наклона к точке 
                    y += h * k1;
                    x += h;
                    if (x > xEnd) x = xEnd; // последний шаг — точно до xEnd
                    points.Add((x, y));
                    step++;
                }

                return new Result
                {
                    Success = true,
                    Points = points,
                    Message = $"Эйлер: {points.Count} точек, h={h}"
                };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе Эйлера: {ex.Message}");
            }
        }

        // МЕТОД РУНГЕ-КУТТА 4-ГО ПОРЯДКА
        public static Result RungeKutta4(string fExpr, double x0, double y0, double h, double xEnd)
        {
            if (h <= 0) return Fail("Шаг h должен быть > 0");
            if (xEnd < x0) return Fail("xEnd должно быть ≥ x0");

            try
            {
                fExpr = Normalize(fExpr);
                var points = new List<(double x, double y)>();
                double x = x0, y = y0;
                points.Add((x, y));

                int maxSteps = 10000;
                int step = 0;
                while (x < xEnd && step < maxSteps)
                {
                    //вычисление наклонов к точке 
                    double k1 = Eval(fExpr, x, y);//начальная 
                    double k2 = Eval(fExpr, x + h / 2, y + h * k1 / 2);// средняя
                    double k3 = Eval(fExpr, x + h / 2, y + h * k2 / 2);// средняя более точная 
                    double k4 = Eval(fExpr, x + h, y + h * k3);// конечная 

                    y += h / 6.0 * (k1 + 2 * k2 + 2 * k3 + k4);
                    x += h;
                    if (x > xEnd) x = xEnd;
                    points.Add((x, y));
                    step++;
                }

                return new Result
                {
                    Success = true,
                    Points = points,
                    Message = $"Рунге-Кутта 4: {points.Count} точек, h={h}"
                };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе Рунге-Кутта: {ex.Message}");
            }
        }

        private static Result Fail(string msg) => new() { Success = false, Message = msg };
    }
}