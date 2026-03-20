using NCalc;
using System.Text;
using System.Text.RegularExpressions;

namespace PizvmPR
{
    public class NU
    {
        public static string NormalizeExpression(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return expr;
            expr = Regex.Replace(expr, @"\bsin\b", "Sin", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bcos\b", "Cos", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\btan\b", "Tan", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bexp\b", "Exp", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\blog10\b", "Log10", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\blog\b", "Log", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bln\b", "Log", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bsqrt\b", "Sqrt", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\babs\b", "Abs", RegexOptions.IgnoreCase);
            expr = Regex.Replace(expr, @"\bpow\b", "Pow", RegexOptions.IgnoreCase);
            return expr;
        }

        // ВЫЧИСЛЕНИЕ ФУНКЦИИ f(x)
        public static double Evaluate(string expr, double x)
        {
            try
            {
                var e = new Expression(expr);
                e.Parameters["x"] = x;
                var result = e.Evaluate();
                return Convert.ToDouble(result);
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Ошибка вычисления f(x) при x = {x}: {ex.Message}", ex);
            }
        }

        // ПРОИЗВОДНЫЕ (численно)
        public static double Derivative(string expr, double x, double h = 1e-8)
        {
            return (Evaluate(expr, x + h) - Evaluate(expr, x - h)) / (2 * h);
        }

        public static double SecondDerivative(string expr, double x, double h = 1e-5)
        {
            return (Evaluate(expr, x + h) - 2 * Evaluate(expr, x) + Evaluate(expr, x - h)) / (h * h);
        }

        // РЕЗУЛЬТАТ ВЫЧИСЛЕНИЯ
        public class Result
        {
            public bool Success { get; set; }
            public double Root { get; set; }
            public int Iterations { get; set; }
            public string Message { get; set; }
            public StringBuilder Log { get; set; } = new StringBuilder();

            public override string ToString() => Message;
        }

        // МЕТОД БИСЕКЦИЙ
        public static Result Bisection(string funcExpr, double a, double b,
                                       double tolerance = 1e-6, int maxIterations = 100)
        {
            var result = new Result();
            var log = result.Log;

            if (a >= b)
                return Fail(result, $"Некорректный интервал: a ({a}) ≥ b ({b})");

            string expr = NormalizeExpression(funcExpr);

            double fa, fb;
            try
            {
                fa = Evaluate(expr, a);
                fb = Evaluate(expr, b);
            }
            catch (Exception ex)
            {
                return Fail(result, $"Ошибка вычисления f(a) или f(b): {ex.Message}");
            }

            log.AppendLine($"Функция: f(x) = {funcExpr}");
            log.AppendLine($"Интервал: [{a}, {b}]");
            log.AppendLine($"Точность = {tolerance}");
            log.AppendLine($"Макс. итераций = {maxIterations}");


            if (fa * fb > 0)
                return Fail(result, $"Знаки одинаковые: f(a) = {fa:F6}, f(b) = {fb:F6}. Корень не гарантирован.");

            double xLeft = a, xRight = b;
            double root = 0;

            for (int i = 0; i < maxIterations; i++)
            {
                root = (xLeft + xRight) / 2;
                double fRoot;
                try
                {
                    fRoot = Evaluate(expr, root);
                }
                catch (Exception ex)
                {
                    return Fail(result, $"Ошибка вычисления f(x) на итерации {i + 1}: {ex.Message}");
                }

                double intervalWidth = (xRight - xLeft) / 2;

                if (Math.Abs(fRoot) < tolerance || intervalWidth < tolerance)
                {
                    result.Success = true;
                    result.Root = root;
                    result.Iterations = i + 1;
                    result.Message = $"Корень найден: x = {root:F8} (итераций: {i + 1})";
                    log.AppendLine(result.Message);
                    return result;
                }

                double fLeft = Evaluate(expr, xLeft);
                if (fLeft * fRoot < 0)
                    xRight = root;
                else
                    xLeft = root;
            }

            root = (xLeft + xRight) / 2;
            return Fail(result,
                $"Достигнуто макс. число итераций ({maxIterations}). Приближение: x = {root:F8}",
                root, maxIterations);
        }

        // МЕТОД НЬЮТОНА
        public static Result Newton(string funcExpr, double a, double b,
                                    double tolerance = 1e-6, int maxIterations = 100)
        {
            var result = new Result();
            var log = result.Log;

            if (a >= b)
                return Fail(result, $"Некорректный интервал: a ({a}) ≥ b ({b})");

            string expr = NormalizeExpression(funcExpr);

            double fa, fb;
            try
            {
                fa = Evaluate(expr, a);
                fb = Evaluate(expr, b);
            }
            catch (Exception ex)
            {
                return Fail(result, $"Ошибка вычисления f(a) или f(b): {ex.Message}");
            }

            log.AppendLine($"Функция: f(x) = {funcExpr}");
            log.AppendLine($"Интервал: [{a}, {b}]");
            log.AppendLine($"Точность = {tolerance}");
            log.AppendLine($"Макс. итераций = {maxIterations}");

            if (fa * fb > 0)
                log.AppendLine($"Внимание: f(a)·f(b) > 0. Корень не гарантирован.");

            // Выбор x0: f(x0)·f''(x0) > 0
            double x0;
            try
            {
                double f2a = SecondDerivative(expr, a);
                double f2b = SecondDerivative(expr, b);

                if (fa * f2a > 0)
                {
                    x0 = a;
                    log.AppendLine($"Выбрано x₀ = a = {a:F6} (f(a)·f''(a) > 0)");
                }
                else if (fb * f2b > 0)
                {
                    x0 = b;
                    log.AppendLine($"Выбрано x₀ = b = {b:F6} (f(b)·f''(b) > 0)");
                }
                else
                {
                    x0 = (a + b) / 2;
                    log.AppendLine($"Используем середину: x₀ = {x0:F6}");
                }
            }
            catch (Exception ex)
            {
                return Fail(result, $"Ошибка вычисления второй производной: {ex.Message}");
            }

            double x = x0;

            for (int i = 1; i <= maxIterations; i++)
            {
                double fx, fpx;
                try
                {
                    fx = Evaluate(expr, x);
                    fpx = Derivative(expr, x);
                }
                catch (Exception ex)
                {
                    return Fail(result, $"Ошибка вычисления f(x) или f'(x) на итерации {i}: {ex.Message}");
                }

                if (Math.Abs(fpx) < 1e-12)
                    return Fail(result, $"f'(x) ≈ 0 при x = {x:F8}. Деление на ноль.");

                double xNew = x - fx / fpx;
                double deltaX = Math.Abs(xNew - x);

                if (Math.Abs(fx) < tolerance || deltaX < tolerance)
                {
                    result.Success = true;
                    result.Root = xNew;
                    result.Iterations = i;
                    result.Message = $"Корень найден: x = {xNew:F8} (итераций: {i})";
                    log.AppendLine(result.Message);
                    return result;
                }

                x = xNew;
            }

            return Fail(result,
                $"Достигнуто макс. число итераций ({maxIterations}). Приближение: x = {x:F8}",
                x, maxIterations);
        }

        // МЕТОД ХОРД (СЕКУЩИХ)
        public static Result Chord(string funcExpr, double x0, double x1,
                                   double tolerance = 1e-6, int maxIterations = 100)
        {
            var result = new Result();
            var log = result.Log;

            if (x0 == x1)
                return Fail(result, "x₀ и x₁ должны быть различны");

            string expr = NormalizeExpression(funcExpr);

            double f0, f1;
            try
            {
                f0 = Evaluate(expr, x0);
                f1 = Evaluate(expr, x1);
            }
            catch (Exception ex)
            {
                return Fail(result, $"Ошибка вычисления f(x₀) или f(x₁): {ex.Message}");
            }

            log.AppendLine($"Функция: f(x) = {funcExpr}");
            log.AppendLine($"Интервал: [{x0}, {x1}]");
            log.AppendLine($"Точность = {tolerance}");
            log.AppendLine($"Макс. итераций = {maxIterations}");

            if (Math.Abs(f1 - f0) < 1e-14)
                return Fail(result, $"f(x₀) ≈ f(x₁) = {f0:E2}. Знаменатель ≈ 0 — деление невозможно.");

            if (f0 * f1 > 0)
                log.AppendLine($"Внимание: f(x₀)·f(x₁) > 0. Корень не гарантирован.");

            double xPrev = x0, xCurr = x1;
            double fPrev = f0, fCurr = f1;

            for (int i = 0; i < maxIterations; i++)
            {
                double denom = fCurr - fPrev;
                if (Math.Abs(denom) < 1e-14)
                    return Fail(result, $"Итерация {i + 1}: знаменатель ≈ 0.");

                double xNext = xCurr - fCurr * (xCurr - xPrev) / denom;
                double fNext;
                try
                {
                    fNext = Evaluate(expr, xNext);
                }
                catch (Exception ex)
                {
                    return Fail(result, $"Ошибка вычисления f(x) на итерации {i + 1}: {ex.Message}");
                }

                double deltaX = Math.Abs(xNext - xCurr);

                if (Math.Abs(fNext) < tolerance || deltaX < tolerance)
                {
                    result.Success = true;
                    result.Root = xNext;
                    result.Iterations = i + 1;
                    result.Message = $"Корень найден: x = {xNext:F8} (итераций: {i + 1})";
                    log.AppendLine(result.Message);
                    return result;
                }

                // Сдвиг
                xPrev = xCurr; fPrev = fCurr;
                xCurr = xNext; fCurr = fNext;
            }

            return Fail(result,
                $"Достигнуто макс. число итераций ({maxIterations}). Приближение: x = {xCurr:F8}",
                xCurr, maxIterations);
        }

        // Вспомогательные
        private static Result Fail(Result res, string message, double root = double.NaN, int iter = -1)
        {
            res.Success = false;
            res.Message = message;
            res.Root = root;
            res.Iterations = iter;
            res.Log.AppendLine($"❌ {message}");
            return res;
        }
    }
}
