using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PizvmPR
{
    public static class InterpolationSolver
    {
        public class Result
        {
            public bool Success { get; set; }
            public double Value { get; set; } 
            public string Message { get; set; }
            public string Details { get; set; } // доп. информация: полином, коэффициенты и т.п.
        }

        private static Result Fail(string msg) => new() { Success = false, Message = msg };

        // ЛАГРАНЖ
        public static Result Lagrange(double[] x, double[] y, double target)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length < 1)
                return Fail("Некорректные данные: x и y должны быть одинаковой длины ≥ 1");
            if (double.IsNaN(target) || double.IsInfinity(target))
                return Fail("Некорректная точка интерполяции");

            try
            {
                int n = x.Length;
                double result = 0.0;
                var basisValues = new double[n]; // для оценки обусловленности
                var terms = new List<string>();

                for (int i = 0; i < n; i++)
                {
                    double term = y[i];
                    var factors = new List<string>();
                    for (int j = 0; j < n; j++)
                    {
                        if (j == i) continue;
                        double denom = x[i] - x[j];
                        if (Math.Abs(denom) < 1e-14)
                            return Fail($"Узлы x[{i}] и x[{j}] совпадают — деление на 0");
                        term *= (target - x[j]) / denom;

                        factors.Add($"(x - {x[j]:G4}) / ({x[i]:G4} - {x[j]:G4})");
                    }
                    basisValues[i] = term / y[i];  // базисный полином Li(target)
                    result += term;

                    terms.Add($"{y[i]:G4} · [{string.Join(" · ", factors)}]");
                }

                // Оценка обусловленности: max |Li(target)| — если >>1 
                double condEstimate = basisValues.Max(Math.Abs);
                string condInfo = condEstimate > 10 ? $"⚠️ Плохая обусловленность: max|Lᵢ| = {condEstimate:F2}" : $"✅ Хорошая обусловленность: max|Lᵢ| = {condEstimate:F2}";

                string poly = string.Join(" + ", terms);
                string details = $"Полином Лагранжа:\nf(x) = {poly}\n\nОценка: {condInfo}";

                return new Result
                {
                    Success = true,
                    Value = result,
                    Message = "Успешно (Лагранж)",
                    Details = details
                };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе Лагранжа: {ex.Message}");
            }
        }

        // НЬЮТОН
        public static Result Newton(double[] x, double[] y, double target)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length < 1)
                return Fail("Некорректные данные: x и y должны быть одинаковой длины ≥ 1");

            try
            {
                int n = x.Length;
                var dd = new double[n, n];
                for (int i = 0; i < n; i++) dd[i, 0] = y[i];

                // Таблица разделённых разностей
                var sb = new StringBuilder("Таблица разделённых разностей:\n");
                sb.AppendLine("i\tx_i\tf[x_i]\t\tf[x_i,x_{i+1}]\t...");
                for (int j = 1; j < n; j++)
                {
                    for (int i = 0; i < n - j; i++)
                    {
                        double denom = x[i + j] - x[i];
                        if (Math.Abs(denom) < 1e-14)
                            return Fail($"Узлы x[{i}] и x[{i + j}] совпадают — деление на 0");
                        dd[i, j] = (dd[i + 1, j - 1] - dd[i, j - 1]) / denom;
                    }
                }

                // Вывод таблицы (до 4 порядка включительно для читаемости)
                for (int i = 0; i < n; i++)
                {
                    var row = new List<string> { i.ToString(), x[i].ToString("G4"), dd[i, 0].ToString("G4") };
                    for (int j = 1; j <= Math.Min(3, n - 1 - i); j++)
                    {
                        row.Add(dd[i, j].ToString("G4"));
                    }
                    sb.AppendLine(string.Join("\t", row));
                }

                // Сбор полинома: P(x) = f[x0] + f[x0,x1](x-x0) + f[x0,x1,x2](x-x0)(x-x1) + ...
                var terms = new List<string>();
                double result = dd[0, 0];
                double product = 1.0;
                terms.Add(dd[0, 0].ToString("G4"));

                for (int i = 1; i < n; i++)
                {
                    product *= (target - x[i - 1]);
                    double coeff = dd[0, i];
                    result += coeff * product;

                    // Строка терма для деталей
                    var factors = Enumerable.Range(0, i).Select(k => $"(x - {x[k]:G4})").ToArray();
                    terms.Add($"{coeff:G4}·{string.Join("·", factors)}");
                }

                string poly = string.Join(" + ", terms);
                sb.AppendLine($"\nПолином Ньютона:\nP(x) = {poly}");

                return new Result
                {
                    Success = true,
                    Value = result,
                    Message = "Успешно (Ньютон)",
                    Details = sb.ToString()
                };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в методе Ньютона: {ex.Message}");
            }
        }

        // КУБИЧЕСКИЙ СПЛАЙН
        public class CubicSpline
        {
            public double[] X { get; }
            public double[] Y { get; }
            public double[] M { get; } // 2-я производная в узлах (S''(x_i) = M_i)
            public (double a, double b, double c, double d)[] Coeffs { get; } // на каждом интервале [x_i, x_{i+1})

            public CubicSpline(double[] x, double[] y)
            {
                if (x == null || y == null || x.Length != y.Length || x.Length < 2)
                    throw new ArgumentException("x и y должны быть длины ≥ 2");

                int n = x.Length;
                X = (double[])x.Clone();
                Y = (double[])y.Clone();
                M = new double[n];

                Array.Sort(X, Y); // гарантируем возрастание

                if (n == 2)
                {
                    M[0] = M[1] = 0;
                    Coeffs = new[] { ComputeCoeffs(0) };
                    return;
                }

                // Шаги h_i = x_{i+1} - x_i
                var h = new double[n - 1];
                for (int i = 0; i < n - 1; i++)
                    h[i] = X[i + 1] - X[i];

                // Правые части α_i
                var alpha = new double[n - 2];
                for (int i = 1; i <= n - 2; i++)
                {
                    double dy1 = (Y[i + 1] - Y[i]) / h[i];
                    double dy0 = (Y[i] - Y[i - 1]) / h[i - 1];
                    alpha[i - 1] = 6 * (dy1 - dy0);
                }

                // Трёхдиагональная система
                var a = new double[n - 2];
                var b = new double[n - 2];
                var c = new double[n - 2];

                for (int i = 1; i <= n - 2; i++)
                {
                    if (i > 1) a[i - 1] = h[i - 1];
                    b[i - 1] = 2 * (h[i - 1] + h[i]);
                    if (i < n - 2) c[i - 1] = h[i];
                }

                // Прогонка
                var beta = new double[n - 2];
                var gamma = new double[n - 2];

                beta[0] = b[0];
                gamma[0] = alpha[0] / beta[0];

                for (int i = 1; i < n - 2; i++)
                {
                    beta[i] = b[i] - a[i] * c[i - 1] / beta[i - 1];
                    gamma[i] = (alpha[i] - a[i] * gamma[i - 1]) / beta[i];
                }

                M[n - 2] = gamma[n - 3];
                for (int i = n - 3; i >= 1; i--)
                    M[i] = gamma[i - 1] - c[i - 1] * M[i + 1] / beta[i - 1];

                M[0] = 0;
                M[n - 1] = 0;

                // Вычисляем коэффициенты для каждого сегмента
                Coeffs = new (double a, double b, double c, double d)[n - 1];
                for (int i = 0; i < n - 1; i++)
                    Coeffs[i] = ComputeCoeffs(i);
            }

            private (double a, double b, double c, double d) ComputeCoeffs(int i)
            {
                double hi = X[i + 1] - X[i];
                double yi = Y[i], yi1 = Y[i + 1];
                double Mi = M[i], Mi1 = M[i + 1];

                double a = yi;
                double b = (yi1 - yi) / hi - hi * (Mi1 + 2 * Mi) / 6;
                double c = Mi / 2;
                double d = (Mi1 - Mi) / (6 * hi);

                return (a, b, c, d);
            }

            public double Evaluate(double x)
            {
                if (x < X[0] || x > X[^1])
                    throw new ArgumentOutOfRangeException(nameof(x), $"x должно быть в [{X[0]}, {X[^1]}]");

                int lo = 0, hi = X.Length - 2;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    if (X[mid] <= x) lo = mid;
                    else hi = mid - 1;
                }
                int i = lo;

                double xi = X[i];
                var (a, b, c, d) = Coeffs[i];
                double dx = x - xi;
                return a + b * dx + c * dx * dx + d * dx * dx * dx;
            }

            public string GetCoefficientsString()
            {
                var sb = new StringBuilder("Коэффициенты кубического сплайна на интервалах:\n");
                for (int i = 0; i < Coeffs.Length; i++)
                {
                    var (a, b, c, d) = Coeffs[i];
                    sb.AppendLine($"[{X[i]:G4}, {X[i + 1]:G4}]: " +
                                  $"a={a:G6}, b={b:G6}, c={c:G6}, d={d:G6}");
                }
                return sb.ToString();
            }
        }

        public static Result CubicSplineIter(double[] x, double[] y, double target)
        {
            try
            {
                var spline = new CubicSpline(x, y);
                double val = spline.Evaluate(target);
                string details = spline.GetCoefficientsString();

                return new Result
                {
                    Success = true,
                    Value = val,
                    Message = $"Успешно (Сплайн). M = [{string.Join(", ", Array.ConvertAll(spline.M, v => v.ToString("F4")))}]",
                    Details = details
                };
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка в сплайне: {ex.Message}");
            }
        }
    }
}