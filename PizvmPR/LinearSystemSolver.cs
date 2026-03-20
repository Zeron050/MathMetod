using System;
using System.Text;

namespace PizvmPR
{
    public static class LinearSystemSolver
    {
        public class SolveResult
        {
            public bool Success { get; set; }
            public double[] Solution { get; set; }
            public int Iterations { get; set; }
            public string Message { get; set; }
            public StringBuilder Log { get; } = new StringBuilder();
        }

        // ВСПОМОГАТЕЛЬНЫЙ КЛАСС ДЛЯ ПЕРЕДАЧИ СИСТЕМЫ
        public class SystemData
        {
            public double[,] A;
            public double[] B;
            public int N => B?.Length ?? 0;

            public SystemData(double[,] A, double[] B)
            {
                if (A == null || B == null)
                    throw new ArgumentNullException();
                if (A.GetLength(0) != B.Length || A.GetLength(1) != B.Length)
                    throw new ArgumentException("A должно быть n×n, B — длины n");
                this.A = (double[,])A.Clone();
                this.B = (double[])B.Clone();
            }
        }

        // ИЗВЛЕЧЕНИЕ СИСТЕМЫ ИЗ РАСШИРЕННОЙ МАТРИЦЫ
        public static (bool success, SystemData system, string error) ExtractSystem(double[,] augmented)
        {
            if (augmented == null)
                return (false, null, "Матрица не задана");

            int n = augmented.GetLength(0);
            int cols = augmented.GetLength(1);

            if (n <= 0)
                return (false, null, "Число строк должно быть > 0");
            if (cols != n + 1)
                return (false, null, $"Для {n} уравнений требуется {n}+1 = {n + 1} столбцов. Получено: {cols}.");

            try
            {
                var A = new double[n, n];
                var B = new double[n];
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                        A[i, j] = augmented[i, j];
                    B[i] = augmented[i, n];
                }
                return (true, new SystemData(A, B), null);
            }
            catch (Exception ex)
            {
                return (false, null, $"Ошибка извлечения системы: {ex.Message}");
            }
        }

        // ПРОВЕРКА ДИАГОНАЛЬНОГО ПРЕОБЛАДАНИЯ
        public static bool IsDiagonallyDominant(double[,] A)
        {
            int n = A.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                double diag = Math.Abs(A[i, i]);
                double sum = 0;
                for (int j = 0; j < n; j++)
                    if (j != i) sum += Math.Abs(A[i, j]);
                if (diag < sum - 1e-12)
                    return false;
            }
            return true;
        }

        // ПЕРЕСТАНОВКА СТРОК ДЛЯ ДИАГОНАЛЬНОГО ПРЕОБЛАДАНИЯ
        public static bool MakeDiagonallyDominant(ref double[,] A, ref double[] b)
        {
            int n = A.GetLength(0);
            bool[] used = new bool[n];
            var newA = new double[n, n];
            var newB = new double[n];

            for (int i = 0; i < n; i++)
            {
                int bestRow = -1;
                double bestMargin = -1e9;

                for (int k = 0; k < n; k++)
                {
                    if (used[k]) continue;
                    double diag = Math.Abs(A[k, i]);
                    double sum = 0;
                    for (int j = 0; j < n; j++)
                        if (j != i) sum += Math.Abs(A[k, j]);
                    double margin = diag - sum;
                    if (margin > bestMargin)
                    {
                        bestMargin = margin;
                        bestRow = k;
                    }
                }

                if (bestRow == -1 || bestMargin < -1e-12)
                    return false;

                used[bestRow] = true;
                for (int j = 0; j < n; j++)
                    newA[i, j] = A[bestRow, j];
                newB[i] = b[bestRow];
            }

            A = newA;
            b = newB;
            return true;
        }

        // МЕТОД ГАУССА
        public static SolveResult Gauss(SystemData sys)
        {
            var res = new SolveResult();
            int n = sys.N;
            var A = (double[,])sys.A.Clone();
            var b = (double[])sys.B.Clone();

            res.Log.AppendLine($"МЕТОД ГАУССА");
            res.Log.AppendLine(new string('-', 50));
            res.Log.AppendLine($"Размер: {n} × {n}");

            // Расширенная матрица
            var aug = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    aug[i, j] = A[i, j];
                aug[i, n] = b[i];
            }

            // Прямой ход
            for (int i = 0; i < n; i++)
            {
                int maxRow = i;
                for (int k = i + 1; k < n; k++)
                    if (Math.Abs(aug[k, i]) > Math.Abs(aug[maxRow, i]))
                        maxRow = k;

                if (Math.Abs(aug[maxRow, i]) < 1e-12)
                {
                    res.Message = $"Вырожденная матрица: столбец {i + 1} — все элементы ≈ 0";
                    return res;
                }

                if (maxRow != i)
                {
                    for (int j = i; j <= n; j++)
                        (aug[i, j], aug[maxRow, j]) = (aug[maxRow, j], aug[i, j]);
                }

                for (int k = i + 1; k < n; k++)
                {
                    double factor = aug[k, i] / aug[i, i];
                    for (int j = i; j <= n; j++)
                        aug[k, j] -= factor * aug[i, j];
                }
            }

            // Обратный ход
            var x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = aug[i, n];
                for (int j = i + 1; j < n; j++)
                    sum -= aug[i, j] * x[j];
                x[i] = sum / aug[i, i];
            }

            res.Success = true;
            res.Solution = x;
            res.Message = "Решение найдено методом Гаусса";
            res.Log.AppendLine($"✅ Решение:");
            for (int i = 0; i < n; i++)
                res.Log.AppendLine($"  x{i + 1} = {x[i]:F8}");

            return res;
        }

        // МЕТОД ПРОСТЫХ ИТЕРАЦИЙ
        public static SolveResult Iteration(SystemData sys, double eps = 1e-6, int maxIter = 100)
        {
            var res = new SolveResult();
            var A = (double[,])sys.A.Clone();
            var b = (double[])sys.B.Clone();
            int n = sys.N;

            res.Log.AppendLine($"МЕТОД ПРОСТЫХ ИТЕРАЦИЙ");
            res.Log.AppendLine(new string('-', 50));
            res.Log.AppendLine($"ε = {eps}, макс. итераций = {maxIter}");

            if (!IsDiagonallyDominant(A))
            {
                res.Log.AppendLine("⚠ Матрица не имеет диагонального преобладания.");
                if (MakeDiagonallyDominant(ref A, ref b))
                    res.Log.AppendLine("✅ Строки переставлены — теперь преобладание есть.");
                else
                {
                    res.Message = "❌ Невозможно обеспечить диагональное преобладание. Метод может не сходиться.";
                    return res;
                }
            }

            var x = new double[n];
            var xPrev = new double[n];

            for (int iter = 1; iter <= maxIter; iter++)
            {
                Array.Copy(x, xPrev, n);
                for (int i = 0; i < n; i++)
                {
                    double sum = 0;
                    for (int j = 0; j < n; j++)
                        if (j != i) sum += A[i, j] * xPrev[j];
                    x[i] = (b[i] - sum) / A[i, i];
                }

                double maxDiff = 0;
                for (int i = 0; i < n; i++)
                    maxDiff = Math.Max(maxDiff, Math.Abs(x[i] - xPrev[i]));

                res.Log.AppendLine($"Итерация {iter,3}: max|Δx| = {maxDiff:E3}");

                if (maxDiff < eps)
                {
                    res.Success = true;
                    res.Solution = x;
                    res.Iterations = iter;
                    res.Message = $"Сходимость за {iter} итераций";
                    break;
                }
            }

            if (!res.Success)
            {
                res.Solution = x;
                res.Message = $"❌ Не сошлось за {maxIter} итераций";
            }

            if (res.Solution != null)
            {
                res.Log.AppendLine($"Решение:");
                for (int i = 0; i < n; i++)
                    res.Log.AppendLine($"  x{i + 1} = {res.Solution[i]:F8}");
            }

            return res;
        }

        // МЕТОД ЗЕЙДЕЛЯ
        public static SolveResult Zeidel(SystemData sys, double eps = 1e-6, int maxIter = 100)
        {
            var res = new SolveResult();
            var A = (double[,])sys.A.Clone();
            var b = (double[])sys.B.Clone();
            int n = sys.N;

            res.Log.AppendLine($"МЕТОД ЗЕЙДЕЛЯ");
            res.Log.AppendLine(new string('-', 50));
            res.Log.AppendLine($"ε = {eps}, макс. итераций = {maxIter}");

            if (!IsDiagonallyDominant(A))
            {
                res.Log.AppendLine("⚠ Матрица не имеет диагонального преобладания.");
                if (MakeDiagonallyDominant(ref A, ref b))
                    res.Log.AppendLine("✅ Строки переставлены — теперь преобладание есть.");
                else
                    res.Log.AppendLine("⚠ Идём без гарантий сходимости.");
            }

            var x = new double[n];

            for (int iter = 1; iter <= maxIter; iter++)
            {
                var xPrev = (double[])x.Clone();
                for (int i = 0; i < n; i++)
                {
                    double sum = 0;
                    for (int j = 0; j < n; j++)
                    {
                        if (j < i) sum += A[i, j] * x[j];      // свежие x[j]
                        else if (j > i) sum += A[i, j] * xPrev[j]; // старые
                    }
                    x[i] = (b[i] - sum) / A[i, i];
                }

                double maxDiff = 0;
                for (int i = 0; i < n; i++)
                    maxDiff = Math.Max(maxDiff, Math.Abs(x[i] - xPrev[i]));

                res.Log.AppendLine($"Итерация {iter,3}: max|Δx| = {maxDiff:E3}");

                if (maxDiff < eps)
                {
                    res.Success = true;
                    res.Solution = x;
                    res.Iterations = iter;
                    res.Message = $"Сходимость за {iter} итераций";
                    break;
                }
            }

            if (!res.Success)
            {
                res.Solution = x;
                res.Message = $"❌ Не сошлось за {maxIter} итераций";
            }

            if (res.Solution != null)
            {
                res.Log.AppendLine($"Решение:");
                for (int i = 0; i < n; i++)
                    res.Log.AppendLine($"  x{i + 1} = {res.Solution[i]:F8}");
            }

            return res;
        }
    }
}