using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;

namespace WpfApp1209afvd
{
    public partial class Lab7Window : Window
    {
        private DataTable matrixTable;
        private readonly Random random = new Random();

        private const double Epsilon = 1e-12;

        public Lab7Window()
        {
            InitializeComponent();
        }

        private bool TryGetSize(out int n)
        {
            n = 0;

            if (!int.TryParse(SizeBox.Text, out n) || n < 2 || n > 50)
            {
                MessageBox.Show(
                    "Введите размер матрицы от 2 до 50.",
                    "Некорректный размер",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            return true;
        }

        private void CreateTables(int n)
        {
            matrixTable = new DataTable();

            MatrixGrid.Columns.Clear();
            MatrixGrid.ItemsSource = null;

            for (int j = 0; j < n; j++)
            {
                string columnName = "C" + j;
                matrixTable.Columns.Add(columnName, typeof(string));

                DataGridTextColumn column = new DataGridTextColumn
                {
                    Header = "x" + (j + 1),
                    Binding = new Binding("[" + columnName + "]")
                    {
                        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                    },
                    Width = new DataGridLength(75),
                    MinWidth = 55
                };

                MatrixGrid.Columns.Add(column);
            }

            for (int i = 0; i < n; i++)
            {
                DataRow row = matrixTable.NewRow();

                for (int j = 0; j < n; j++)
                    row[j] = "";

                matrixTable.Rows.Add(row);
            }

            MatrixGrid.ItemsSource = matrixTable.DefaultView;
        }

        private void CreateMatrix_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetSize(out int n))
                return;

            CreateTables(n);

            ManualRadio.IsChecked = true;
            ResultsBox.Clear();
        }

        private void RandomMatrix_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetSize(out int n))
                return;

            if (!TryParseNumber(MinRandomBox.Text, out double min) ||
                !TryParseNumber(MaxRandomBox.Text, out double max))
            {
                MessageBox.Show(
                    "Введите корректные границы диапазона.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (min >= max)
            {
                MessageBox.Show(
                    "Минимальное значение должно быть меньше максимального.",
                    "Ошибка диапазона",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            CreateTables(n);

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    double value = min + random.NextDouble() * (max - min);
                    matrixTable.Rows[i][j] = FormatNumber(value);
                }
            }

            RandomRadio.IsChecked = true;
            ResultsBox.Clear();
        }

        private void LoadFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Загрузка квадратной матрицы",
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string content = File.ReadAllText(dialog.FileName);

                string[] tokens = content.Split(
                    (char[])null,
                    StringSplitOptions.RemoveEmptyEntries);

                if (tokens.Length == 0 ||
                    !int.TryParse(tokens[0], out int n) ||
                    n < 2 || n > 50)
                {
                    throw new Exception(
                        "В файле указан некорректный размер матрицы.");
                }

                int requiredCount = 1 + n * n;

                if (tokens.Length != requiredCount)
                {
                    throw new Exception(
                        "В файле должно быть указано n*n чисел после размера матрицы.");
                }

                double[,] values = new double[n, n];

                int index = 1;

                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        if (!TryParseNumber(tokens[index], out values[i, j]))
                        {
                            throw new Exception(
                                "В файле обнаружено некорректное числовое значение.");
                        }

                        index++;
                    }
                }

                CreateTables(n);
                SizeBox.Text = n.ToString();

                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        matrixTable.Rows[i][j] =
                            FormatNumber(values[i, j]);
                    }
                }

                FileRadio.IsChecked = true;
                ResultsBox.Clear();

                MessageBox.Show(
                    "Матрица успешно загружена.",
                    "Загрузка файла",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            MatrixGrid.ItemsSource = null;
            MatrixGrid.Columns.Clear();

            matrixTable = null;

            SizeBox.Clear();
            MinRandomBox.Clear();
            MaxRandomBox.Clear();
            ResultsBox.Clear();

            ManualRadio.IsChecked = false;
            RandomRadio.IsChecked = false;
            FileRadio.IsChecked = false;

            GaussCheck.IsChecked = false;
            JordanCheck.IsChecked = false;
            CramerCheck.IsChecked = false;
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private bool TryParseNumber(string text, out double value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            bool parsed = double.TryParse(
                text.Trim(),
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out value);

            if (!parsed)
            {
                parsed = double.TryParse(
                    text.Trim().Replace(',', '.'),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out value);
            }

            return parsed &&
                   !double.IsNaN(value) &&
                   !double.IsInfinity(value);
        }

        private string FormatNumber(double value)
        {
            return value.ToString("G10", CultureInfo.InvariantCulture);
        }

        private double[,] ReadMatrix()
        {
            if (matrixTable == null)
            {
                throw new Exception(
                    "Сначала создайте матрицу или загрузите её из файла.");
            }

            MatrixGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            MatrixGrid.CommitEdit(DataGridEditingUnit.Row, true);

            int n = matrixTable.Rows.Count;

            if (n < 2 || matrixTable.Columns.Count != n)
                throw new Exception("Некорректная структура квадратной матрицы.");

            double[,] a = new double[n, n];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    string text = Convert.ToString(matrixTable.Rows[i][j]);

                    if (!TryParseNumber(text, out a[i, j]))
                    {
                        throw new Exception(
                            "Проверьте значение в строке " + (i + 1) +
                            ", столбце " + (j + 1) + ".");
                    }
                }
            }

            return a;
        }

        private double[] CreateRightPart(int n)
        {
            double[] b = new double[n];

            for (int i = 0; i < n; i++)
                b[i] = 1.0;

            return b;
        }

        private double[,] CopyMatrix(double[,] source)
        {
            return (double[,])source.Clone();
        }

        private double GetMatrixScale(double[,] a)
        {
            double scale = 0;

            for (int i = 0; i < a.GetLength(0); i++)
            {
                for (int j = 0; j < a.GetLength(1); j++)
                    scale = Math.Max(scale, Math.Abs(a[i, j]));
            }

            return scale;
        }

        private bool IsZeroPivot(double pivot, double scale)
        {
            return Math.Abs(pivot) <= Epsilon * Math.Max(1.0, scale);
        }

        private void SwapRows(
            double[,] a,
            double[] b,
            int row1,
            int row2)
        {
            if (row1 == row2)
                return;

            int n = a.GetLength(1);

            for (int j = 0; j < n; j++)
            {
                double temp = a[row1, j];
                a[row1, j] = a[row2, j];
                a[row2, j] = temp;
            }

            double tempB = b[row1];
            b[row1] = b[row2];
            b[row2] = tempB;
        }

        private int FindPivotRow(double[,] a, int column, int startRow)
        {
            int n = a.GetLength(0);
            int pivotRow = startRow;

            for (int i = startRow + 1; i < n; i++)
            {
                if (Math.Abs(a[i, column]) > Math.Abs(a[pivotRow, column]))
                    pivotRow = i;
            }

            return pivotRow;
        }

        private double[] SolveGauss(double[,] source, double[] sourceB)
        {
            double[,] a = CopyMatrix(source);
            double[] b = (double[])sourceB.Clone();

            int n = b.Length;
            double scale = GetMatrixScale(a);

            for (int k = 0; k < n; k++)
            {
                int pivotRow = FindPivotRow(a, k, k);

                if (IsZeroPivot(a[pivotRow, k], scale))
                    throw new Exception("Матрица вырождена: единственного решения нет.");

                SwapRows(a, b, k, pivotRow);

                for (int i = k + 1; i < n; i++)
                {
                    double factor = a[i, k] / a[k, k];
                    a[i, k] = 0;

                    for (int j = k + 1; j < n; j++)
                        a[i, j] -= factor * a[k, j];

                    b[i] -= factor * b[k];
                }
            }

            double[] x = new double[n];

            for (int i = n - 1; i >= 0; i--)
            {
                double sum = b[i];

                for (int j = i + 1; j < n; j++)
                    sum -= a[i, j] * x[j];

                if (IsZeroPivot(a[i, i], scale))
                    throw new Exception("Матрица вырождена: единственного решения нет.");

                x[i] = sum / a[i, i];

                if (double.IsNaN(x[i]) || double.IsInfinity(x[i]))
                    throw new Exception("Получено некорректное числовое значение.");
            }

            return x;
        }

        private double[] SolveGaussJordan(double[,] source, double[] sourceB)
        {
            double[,] a = CopyMatrix(source);
            double[] b = (double[])sourceB.Clone();

            int n = b.Length;
            double scale = GetMatrixScale(a);

            for (int k = 0; k < n; k++)
            {
                int pivotRow = FindPivotRow(a, k, k);

                if (IsZeroPivot(a[pivotRow, k], scale))
                    throw new Exception("Матрица вырождена: единственного решения нет.");

                SwapRows(a, b, k, pivotRow);

                double pivot = a[k, k];

                for (int j = 0; j < n; j++)
                    a[k, j] /= pivot;

                b[k] /= pivot;

                for (int i = 0; i < n; i++)
                {
                    if (i == k)
                        continue;

                    double factor = a[i, k];

                    for (int j = 0; j < n; j++)
                        a[i, j] -= factor * a[k, j];

                    b[i] -= factor * b[k];
                }
            }

            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(b[i]) || double.IsInfinity(b[i]))
                    throw new Exception("Получено некорректное числовое значение.");
            }

            return b;
        }

        private double[] SolveCramer(double[,] a, double[] b)
        {
            int n = b.Length;

            double determinantA = Determinant(a);

            if (determinantA == 0 ||
                double.IsNaN(determinantA) ||
                double.IsInfinity(determinantA))
            {
                throw new Exception(
                    "Определитель матрицы равен нулю или слишком мал. " +
                    "Метод Крамера не может найти единственное решение.");
            }

            double[] result = new double[n];

            for (int column = 0; column < n; column++)
            {
                double[,] replaced = CopyMatrix(a);

                for (int row = 0; row < n; row++)
                    replaced[row, column] = b[row];

                double determinantReplaced = Determinant(replaced);
                result[column] = determinantReplaced / determinantA;

                if (double.IsNaN(result[column]) ||
                    double.IsInfinity(result[column]))
                {
                    throw new Exception(
                        "При вычислении методом Крамера получено некорректное значение.");
                }
            }

            return result;
        }

        private double Determinant(double[,] source)
        {
            double[,] a = CopyMatrix(source);

            int n = a.GetLength(0);
            double scale = GetMatrixScale(a);

            if (scale == 0)
                return 0;

            double determinant = 1;

            for (int k = 0; k < n; k++)
            {
                int pivotRow = FindPivotRow(a, k, k);

                if (IsZeroPivot(a[pivotRow, k], scale))
                    return 0;

                if (pivotRow != k)
                {
                    for (int j = 0; j < n; j++)
                    {
                        double temp = a[k, j];
                        a[k, j] = a[pivotRow, j];
                        a[pivotRow, j] = temp;
                    }

                    determinant = -determinant;
                }

                double pivot = a[k, k];
                determinant *= pivot;

                for (int i = k + 1; i < n; i++)
                {
                    double factor = a[i, k] / pivot;

                    for (int j = k + 1; j < n; j++)
                        a[i, j] -= factor * a[k, j];

                    a[i, k] = 0;
                }
            }

            return determinant;
        }

        private void VerifySolution(double[,] a, double[] b, double[] x)
        {
            int n = b.Length;
            double matrixScale = Math.Max(1.0, GetMatrixScale(a));

            for (int i = 0; i < n; i++)
            {
                double sum = 0;

                for (int j = 0; j < n; j++)
                    sum += a[i, j] * x[j];

                double error = Math.Abs(sum - b[i]);
                double tolerance = 1e-8 * matrixScale *
                                   Math.Max(1.0, Math.Abs(sum));

                if (error > tolerance)
                {
                    throw new Exception(
                        "Не удалось получить достаточно точное решение. " +
                        "Матрица может быть плохо обусловлена.");
                }
            }
        }

        private string FormatSolution(double[] solution)
        {
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < solution.Length; i++)
            {
                result.AppendLine(
                    "x" + (i + 1) + " = " +
                    solution[i].ToString("G10", CultureInfo.CurrentCulture));
            }

            return result.ToString();
        }

        private void RunMethod(
            StringBuilder output,
            string methodName,
            Func<double[]> calculation,
            double[,] a,
            double[] b)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            output.AppendLine("Метод: " + methodName);

            try
            {
                double[] solution = calculation();

                VerifySolution(a, b, solution);

                stopwatch.Stop();

                output.AppendLine(FormatSolution(solution));
                output.AppendLine("Проверка: выполнена успешно.");
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                output.AppendLine("Результат: " + ex.Message);
            }

            output.AppendLine(
                "Время выполнения: " +
                stopwatch.Elapsed.TotalMilliseconds.ToString("F3") + " мс");

            output.AppendLine(new string('-', 45));
        }

        private void Solve_Click(object sender, RoutedEventArgs e)
        {
            bool useGauss = GaussCheck.IsChecked == true;
            bool useJordan = JordanCheck.IsChecked == true;
            bool useCramer = CramerCheck.IsChecked == true;

            if (!useGauss && !useJordan && !useCramer)
            {
                MessageBox.Show(
                    "Выберите хотя бы один метод решения.",
                    "Методы не выбраны",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                double[,] a = ReadMatrix();
                double[] b = CreateRightPart(a.GetLength(0));

                StringBuilder output = new StringBuilder();

                if (useGauss)
                {
                    RunMethod(
                        output,
                        "Метод Гаусса",
                        () => SolveGauss(a, b),
                        a,
                        b);
                }

                if (useJordan)
                {
                    RunMethod(
                        output,
                        "Метод Гаусса — Жордана",
                        () => SolveGaussJordan(a, b),
                        a,
                        b);
                }

                if (useCramer)
                {
                    RunMethod(
                        output,
                        "Метод Крамера",
                        () => SolveCramer(a, b),
                        a,
                        b);
                }

                ResultsBox.Text = output.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка вычислений",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
    }
}