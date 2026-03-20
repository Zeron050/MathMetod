using System.Text;

namespace PizvmPR
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
            SetupDataGridView();
            SetupDataGridViewIter();
            InitDefaults();
            SetupUI();
            PopulateTestData();
            SetupDataGridViews();
            InitDefaultsODY();
        }
        private void btnCalculateBis_Click(object sender, EventArgs e)
        {
            txtResultBis.Clear();
            try
            {
                var res = NU.Bisection(
                    txtFunctionBis.Text,
                    double.Parse(txtABis.Text),
                    double.Parse(txtBBis.Text)
                );
                txtResultBis.Text = res.Log.ToString();
            }
            catch (Exception ex)
            {
                txtResultBis.Text = $"❌ Ошибка ввода: {ex.Message}";
            }
        }
        private void btnNewton_Click(object sender, EventArgs e)
        {
            txtResultNew.Clear();
            try
            {
                var res = NU.Newton(
                    txtFunctionNew.Text,
                    double.Parse(txtANew.Text),
                    double.Parse(txtBNew.Text)
                );
                txtResultNew.Text = res.Log.ToString();
            }
            catch (Exception ex)
            {
                txtResultNew.Text = $"❌ Ошибка ввода: {ex.Message}";
            }
        }

        private void btnCalculateHor_Click(object sender, EventArgs e)
        {
            txtResultHor.Clear();
            try
            {
                var res = NU.Chord(
                    txtFunctionHor.Text,
                    double.Parse(txtAHor.Text),
                    double.Parse(txtBHor.Text)
                );
                txtResultHor.Text = res.Log.ToString();
            }
            catch (Exception ex)
            {
                txtResultHor.Text = $"❌ Ошибка ввода: {ex.Message}";
            }
        }

        private void SetupDataGridView()
        {
            dgvSystem.AllowUserToAddRows = false;
            dgvSystem.RowHeadersVisible = true;
            dgvSystem.ColumnHeadersVisible = true;
            dgvSystem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvSystem.DefaultCellStyle.Format = "G5";
        }

        private void btnSetSize_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtSize.Text, out int n) || n < 1 || n > 20)
            {
                MessageBox.Show("Введите размер n (1 ≤ n ≤ 20)", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // n уравнений - n строк, n+1 столбцов (A + b)
            dgvSystem.Columns.Clear();
            dgvSystem.Rows.Clear();

            // Столбцы: x1, x2, ..., xn, b
            for (int j = 0; j < n; j++)
                dgvSystem.Columns.Add($"col{j}", $"x{j + 1}");
            dgvSystem.Columns.Add("colB", "b");

            foreach (DataGridViewColumn col in dgvSystem.Columns)
                col.Width = 60;

            dgvSystem.Rows.Add(n);

            for (int i = 0; i < n; i++)
                dgvSystem.Rows[i].HeaderCell.Value = $"Ур.{i + 1}";
        }

        private double[,] ReadAugmentedMatrix()
        {
            int rows = dgvSystem.Rows.Count;
            int cols = dgvSystem.Columns.Count;
            var mat = new double[rows, cols];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    var val = dgvSystem[j, i].Value?.ToString();
                    mat[i, j] = string.IsNullOrEmpty(val) ? 0.0 : double.Parse(val);
                }
            }
            return mat;
        }

        private void btnGauss_Click(object sender, EventArgs e)
        {
            SolveAndShow(
                sys => LinearSystemSolver.Gauss(sys),
                txtResultGau
            );
        }

        private void btnIter_Click(object sender, EventArgs e)
        {
            SolveAndShow(
                sys => LinearSystemSolver.Iteration(sys),
                txtResultIte
            );
        }

        private void btnZeidel_Click(object sender, EventArgs e)
        {
            SolveAndShow(
                sys => LinearSystemSolver.Zeidel(sys),
                txtResultZei
            );
        }

        private void SolveAndShow(
    Func<LinearSystemSolver.SystemData, LinearSystemSolver.SolveResult> solver,
    TextBox targetBox)
        {
            targetBox.Text = ""; // очищаем целевой текстбокс

            try
            {
                var aug = ReadAugmentedMatrix();
                var (success, sys, error) = LinearSystemSolver.ExtractSystem(aug);

                if (!success)
                {
                    targetBox.Text = $"❌ Ошибка: {error}";
                    return;
                }

                var res = solver(sys);

                var sb = new StringBuilder();
                sb.AppendLine($"Статус: {(res.Success ? "✅ Успех" : "❌ Не сошлось")}");
                sb.AppendLine($"Сообщение: {res.Message}");

                if (res.Solution != null)
                {
                    sb.AppendLine("\nРешение:");
                    for (int i = 0; i < res.Solution.Length; i++)
                    {
                        sb.AppendLine($"x{i + 1} = {res.Solution[i]:F8}");
                    }
                }

                if (res.Iterations > 0)
                {
                    sb.AppendLine($"\nИтераций: {res.Iterations}");
                }

                targetBox.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                targetBox.Text = $"❌ Ошибка выполнения:\n{ex.Message}";
            }
        }

        // --- МЕТОД ПРОСТЫХ ИТЕРАЦИЙ ---
        private void btnIter2D_Click(object sender, EventArgs e)
        {
            txtResultIter2D.Text = "";
            try
            {
                string phi1 = txtF1Iter.Text.Trim().Replace("x =", "").Replace("=", "").Trim();
                string phi2 = txtF2Iter.Text.Trim().Replace("y =", "").Replace("=", "").Trim();

                if (string.IsNullOrWhiteSpace(phi1) || string.IsNullOrWhiteSpace(phi2))
                    throw new ArgumentException("Введите оба выражения: x = ..., y = ...");

                if (!double.TryParse(txtX0Iter.Text, out double x0)) throw new ArgumentException("x₀");
                if (!double.TryParse(txtY0Iter.Text, out double y0)) throw new ArgumentException("y₀");

                var res = NonlinearSystemSolver.SimpleIterationCanonical(phi1, phi2, x0, y0);

                txtResultIter2D.Text =
                    $"Статус: {(res.Success ? "Успех" : "Не сошлось")}" + Environment.NewLine +
                    $"Сообщение: {res.Message}" + Environment.NewLine +
                    $"Решение:\nx = {res.X:F10} y = {res.Y:F10}" + Environment.NewLine +
                    $"Итераций: {res.Iterations}";
            }
            catch (Exception ex)
            {
                txtResultIter2D.Text = $"Ошибка:\n{ex.Message}";
            }
        }

        // МЕТОД НЬЮТОНА
        private void btnNewton2D_Click(object sender, EventArgs e)
        {
            SolveAndShow(
                (f1, f2, x0, y0) => NonlinearSystemSolver.Newton(f1, f2, x0, y0),
                txtResultNewton2D
            );
        }

        private void SolveAndShow(
        Func<string, string, double, double, NonlinearSystemSolver.Result> solver,
        TextBox target)
        {
            target.Text = "";
            try
            {
                string f1 = txtF1New.Text.Trim();
                string f2 = txtF2New.Text.Trim();
                if (string.IsNullOrWhiteSpace(f1) || string.IsNullOrWhiteSpace(f2))
                    throw new ArgumentException("Введите обе функции");

                if (!double.TryParse(txtX0New.Text, out double x0))
                    throw new ArgumentException("Некорректное x₀");
                if (!double.TryParse(txtY0New.Text, out double y0))
                    throw new ArgumentException("Некорректное y₀");

                var res = solver(f1, f2, x0, y0);

                target.Text =
                    $"Статус: {(res.Success ? "✅ Успех" : "❌ Не сошлось")}" + Environment.NewLine +
                    $"Сообщение: {res.Message}" + Environment.NewLine +
                    $"Решение:" + Environment.NewLine +
                    $"x = {res.X:F10}" + Environment.NewLine +
                    $"y = {res.Y:F10}" + Environment.NewLine +
                    $"Итераций: {res.Iterations}";
            }
            catch (Exception ex)
            {
                target.Text = $"❌ Ошибка:\n{ex.Message}";
            }
        }

        private void SetupDataGridViewIter()
        {
            dgvPoints.Columns.Clear();
            dgvPoints.Columns.Add("x", "x");   // Name = "x", HeaderText = "x"
            dgvPoints.Columns.Add("y", "y");   // Name = "y", HeaderText = "y"
            dgvPoints.Columns[0].Width = 80;
            dgvPoints.Columns[1].Width = 80;
            dgvPoints.Rows.Add(3); // начальные 3 точки

            // Значения по умолчанию (как в вашем примере)
            dgvPoints[0, 0].Value = 2; dgvPoints[1, 0].Value = 1;
            dgvPoints[0, 1].Value = 3; dgvPoints[1, 1].Value = 4;
            dgvPoints[0, 2].Value = 4; dgvPoints[1, 2].Value = 7;

            txtTargetX.Text = "3.5";
        }     

        private void btnLagrange_Click(object sender, EventArgs e) =>
     SolveMethod(InterpolationSolver.Lagrange, txtResultLagrange);

        private void btnNewtonInter_Click(object sender, EventArgs e) =>
            SolveMethod(InterpolationSolver.Newton, txtResultNewton);

        private void btnSpline_Click(object sender, EventArgs e) =>
            SolveMethod(InterpolationSolver.CubicSplineIter, txtResultSpline);

        private (double[] x, double[] y) GetXYFromDataGridView()
        {
            var xList = new List<double>();
            var yList = new List<double>();

            foreach (DataGridViewRow row in dgvPoints.Rows)
            {
                if (row.IsNewRow) continue; // пропускаем пустую строку для добавления

                if (row.Cells["x"].Value == null || row.Cells["y"].Value == null)
                    continue;

                if (double.TryParse(row.Cells["x"].Value.ToString(), out double xi) &&
                    double.TryParse(row.Cells["y"].Value.ToString(), out double yi))
                {
                    xList.Add(xi);
                    yList.Add(yi);
                }
            }

            if (xList.Count < 1)
                throw new InvalidOperationException("Нет данных в таблице или данные некорректны.");

            return (xList.ToArray(), yList.ToArray());
        }

        private void SolveMethod(
    Func<double[], double[], double, InterpolationSolver.Result> method,
    TextBox outputBox)
        {
            try
            {
                // Получаем x и y из DataGridView
                var (x, y) = GetXYFromDataGridView();

                // Получаем точку интерполяции
                if (!double.TryParse(txtTargetX.Text.Trim(), out double target))
                    throw new FormatException("Точка интерполяции должна быть числом.");

                // Вызываем метод
                var res = method(x, y, target);

                // Формируем вывод
                var sb = new StringBuilder();

                if (res.Success)
                {
                    sb.AppendLine($"✅ {res.Message}");
                    sb.AppendLine($"Значение f({target:F4}) = {res.Value:F6}");
                    sb.AppendLine();
                    if (!string.IsNullOrWhiteSpace(res.Details))
                    {
                        sb.AppendLine("--- Детали ---");
                        sb.AppendLine(res.Details);
                    }
                }
                else
                {
                    sb.AppendLine($"❌ {res.Message}");
                }

                outputBox.Text = sb.ToString().Trim();
                outputBox.SelectionStart = 0;
                outputBox.ScrollToCaret(); // скроллим в начало
            }
            catch (Exception ex)
            {
                outputBox.Text = $"❌ Ошибка:\n{ex.Message}";
            }
        }

        private void textBox13_TextChanged(object sender, EventArgs e)
        {

        }

        private void InitDefaults()
        {
            // Прямоугольники
            txtFuncRect.Text = "cos(x^3)";
            txtARect.Text = "1";
            txtBRect.Text = "4";
            txtNRect.Text = "8";

            // Трапеции
            txtFuncTrap.Text = "cos(x^3)";
            txtATrap.Text = "1";
            txtBTrap.Text = "4";
            txtNTrap.Text = "8";

            // Симпсон
            txtFuncSimpson.Text = "1/(x+3)";
            txtASimpson.Text = "1";
            txtBSimpson.Text = "2";
            txtNSimpson.Text = "8";
        }

        private void btnRect_Click(object sender, EventArgs e)
        {
            SolveIntegration(
                txtFuncRect, txtARect, txtBRect, txtNRect,
                IntegrationSolver.Rectangle,
                txtResultRect
            );
        }

        // ТРАПЕЦИИ
        private void btnTrap_Click(object sender, EventArgs e)
        {
            SolveIntegration(
                txtFuncTrap, txtATrap, txtBTrap, txtNTrap,
                IntegrationSolver.Trapezoid,
                txtResultTrap
            );
        }

        // СИМПСОН
        private void btnSimpson_Click(object sender, EventArgs e)
        {
            SolveIntegration(
                txtFuncSimpson, txtASimpson, txtBSimpson, txtNSimpson,
                IntegrationSolver.Simpson,
                txtResultSimpson
            );
        }

        // УНИВЕРСАЛЬНЫЙ ВЫЧИСЛИТЕЛЬ
        private void SolveIntegration(
            TextBox txtFunc, TextBox txtA, TextBox txtB, TextBox txtN,
            Func<string, double, double, int, IntegrationSolver.Result> solver,
            TextBox target)
        {
            target.Text = "";
            try
            {
                string func = txtFunc.Text.Trim();
                if (string.IsNullOrWhiteSpace(func))
                    throw new ArgumentException("Введите функцию f(x)");

                if (!double.TryParse(txtA.Text, out double a))
                    throw new ArgumentException("Некорректное значение a");
                if (!double.TryParse(txtB.Text, out double b))
                    throw new ArgumentException("Некорректное значение b");
                if (!int.TryParse(txtN.Text, out int n) || n <= 0)
                    throw new ArgumentException("n должно быть натуральным числом");

                var res = solver(func, a, b, n);

                target.Text =
                    $"Статус: {(res.Success ? "✅ Успех" : "❌ Ошибка")}" + Environment.NewLine +
                    $"Значение: {res.Value:E8}" + Environment.NewLine +
                    $"Описание: {res.Message}";
            }
            catch (Exception ex)
            {
                target.Text = $"❌ Ошибка:\n{ex.Message}";
            }
        }

        private void btnCompute_Click(object sender, EventArgs e)
        {
            txtResult.Clear();
            try
            {
                var (x, y) = ReadPointsD();

                if (!double.TryParse(txtPoint.Text, out double x0))
                    throw new ArgumentException("Введите корректную точку x (число)");
                if (!int.TryParse(txtOrder.Text, out int k) || k < 0)
                    throw new ArgumentException("Порядок производной k должен быть целым ≥ 0");

                // Используем упрощённый метод из DifferentiationSolver
                var res = DifferentiationSolver.ComputeDerivativeSimple(x, y, x0, k);

                txtResult.Text =
                    $"✅ Результат:" + Environment.NewLine +
                    $"P⁽{k}⁾({x0}) = {res.Derivative:F10}" + Environment.NewLine +
                    $"Коэффициенты полинома Ньютона (разделённые разности):" + Environment.NewLine +
                    $"  a₀ = {res.Coefficients[0]:F6}" + Environment.NewLine +
                    $"  a₁ = {res.Coefficients[1]:F6}" + Environment.NewLine +
                    (res.Coefficients.Length > 2 ? $"  a₂ = {res.Coefficients[2]:F6}" : "") + Environment.NewLine +
                    (res.Coefficients.Length > 3 ? $"  a₃ = {res.Coefficients[3]:F6}" : "") + Environment.NewLine +
                    $"\nПримечание: Для линейной функции y = 3x−5: P'(x) ≡ 3, P''(x) ≡ 0.";
            }
            catch (Exception ex)
            {
                txtResult.Text = $"❌ Ошибка:\n{ex.Message}";
            }
        }

        private void SetupUI()
        {
            // Таблица точек
            dgvPointsD.Columns.Clear();
            dgvPointsD.Columns.Add("colX", "x");
            dgvPointsD.Columns.Add("colY", "y");
            dgvPointsD.Columns[0].Width = 80;
            dgvPointsD.Columns[1].Width = 80;
            dgvPointsD.AllowUserToAddRows = true;
            dgvPointsD.RowHeadersVisible = false;

            // Точка и порядок
            txtPoint.Text = "3";
            txtOrder.Text = "1";

            // Стили текстбоксов
            txtResult.Multiline = true;
            txtResult.ScrollBars = ScrollBars.Vertical;
            txtResult.ReadOnly = true;
            txtResult.Font = new System.Drawing.Font("Consolas", 9.75F);
        }

        // ЗАПОЛНЕНИЕ ТЕСТОВЫМИ ДАННЫМИ
        private void PopulateTestData()
        {
            dgvPointsD.Rows.Clear();

            // Добавляем 3 строки (можно больше)
            dgvPointsD.Rows.Add("2", "1");
            dgvPointsD.Rows.Add("3", "4");
            dgvPointsD.Rows.Add("4", "7");

            // Опционально: добавить ещё строку для квадратичной функции
            // dgvPoints.Rows.Add("5", "12");
        }

        // ЧТЕНИЕ ТОЧЕК ИЗ DATAGRIDVIEW
        private (double[] x, double[] y) ReadPointsD()
        {
            var listX = new System.Collections.Generic.List<double>();
            var listY = new System.Collections.Generic.List<double>();

            for (int i = 0; i < dgvPointsD.Rows.Count; i++)
            {
                var row = dgvPointsD.Rows[i];
                if (row.IsNewRow) continue;

                string xStr = row.Cells["colX"]?.Value?.ToString()?.Trim();
                string yStr = row.Cells["colY"]?.Value?.ToString()?.Trim();

                if (string.IsNullOrWhiteSpace(xStr) && string.IsNullOrWhiteSpace(yStr))
                    continue; // пропускаем пустые строки

                if (string.IsNullOrWhiteSpace(xStr) || string.IsNullOrWhiteSpace(yStr))
                    throw new ArgumentException($"Строка {i + 1}: обе ячейки должны быть заполнены");

                if (!double.TryParse(xStr, out double x) || !double.TryParse(yStr, out double y))
                    throw new ArgumentException($"Строка {i + 1}: введите числа");

                listX.Add(x);
                listY.Add(y);
            }

            if (listX.Count < 2)
                throw new ArgumentException("Введите минимум 2 точки");

            return (listX.ToArray(), listY.ToArray());
        }

        private void groupBox16_Enter(object sender, EventArgs e)
        {

        }

        private void SetupDataGridViews()
        {
            SetupDgv(dgvEuler);
            SetupDgv(dgvRK);
        }

        private void SetupDgv(DataGridView dgv)
        {
            dgv.Columns.Clear();
            dgv.Columns.Add("x", "x");
            dgv.Columns.Add("y", "y");
            dgv.Columns[0].Width = 80;
            dgv.Columns[1].Width = 80;
            dgv.AllowUserToAddRows = false;
            dgv.ReadOnly = true;
        }

        private void InitDefaultsODY()
        {
            // Эйлер
            txtFEuler.Text = "x - 5*y";
            txtX0Euler.Text = "0";
            txtY0Euler.Text = "1";
            txtHEuler.Text = "0,1";
            txtXEndEuler.Text = "3,5";

            // Рунге-Кутта
            txtFRK.Text = "x - 5*y";
            txtX0RK.Text = "0";
            txtY0RK.Text = "1";
            txtHRK.Text = "0,1";
            txtXEndRK.Text = "3,5";
        }

        // ЭЙЛЕР
        private void btnEuler_Click(object sender, EventArgs e)
        {
            SolveOde(
                txtFEuler, txtX0Euler, txtY0Euler, txtHEuler, txtXEndEuler,
                OdeSolver.Euler,
                dgvEuler
            );
        }

        // РУНГЕ-КУТТА
        private void btnRK_Click(object sender, EventArgs e)
        {
            SolveOde(
                txtFRK, txtX0RK, txtY0RK, txtHRK, txtXEndRK,
                OdeSolver.RungeKutta4,
                dgvRK
            );
        }
        private void SolveOde(
        TextBox txtF, TextBox txtX0, TextBox txtY0, TextBox txtH, TextBox txtXEnd,
        Func<string, double, double, double, double, OdeSolver.Result> solver,
        DataGridView dgv)
        {
            dgv.Rows.Clear();
            try
            {
                string f = txtF.Text.Trim();
                if (string.IsNullOrWhiteSpace(f))
                    throw new ArgumentException("Введите f(x, y)");

                if (!double.TryParse(txtX0.Text, out double x0))
                    throw new ArgumentException("x₀ должно быть числом");
                if (!double.TryParse(txtY0.Text, out double y0))
                    throw new ArgumentException("y₀ должно быть числом");
                if (!double.TryParse(txtH.Text, out double h) || h <= 0)
                    throw new ArgumentException("h > 0");
                if (!double.TryParse(txtXEnd.Text, out double xEnd) || xEnd < x0)
                    throw new ArgumentException("x_end ≥ x₀");

                var res = solver(f, x0, y0, h, xEnd);

                if (!res.Success)
                {
                    MessageBox.Show(res.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                foreach (var (x, y) in res.Points)
                {
                    dgv.Rows.Add($"{x:F4}", $"{y:F6}");
                }

                // Автопрокрутка вниз
                if (dgv.Rows.Count > 0)
                    dgv.FirstDisplayedScrollingRowIndex = dgv.Rows.Count - 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка:\n{ex.Message}", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
