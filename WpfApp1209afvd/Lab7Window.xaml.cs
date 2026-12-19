using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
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
                MessageBox.Show("Введите размер матрицы от 2 до 50.", "Некорректный размер", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void ClearResults()
        {
            GaussResultBox.Clear();
            JordanResultBox.Clear();
            CramerResultBox.Clear();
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
                MatrixGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = "x" + (j + 1),
                    Binding = new Binding("[" + columnName + "]") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged },
                    Width = new DataGridLength(75),
                    MinWidth = 55
                });
            }

            matrixTable.Columns.Add("B", typeof(string));
            MatrixGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "b",
                Binding = new Binding("[B]") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged },
                Width = new DataGridLength(75),
                MinWidth = 55
            });

            for (int i = 0; i < n; i++)
            {
                DataRow row = matrixTable.NewRow();
                for (int j = 0; j < n; j++) row[j] = "";
                row["B"] = "";
                matrixTable.Rows.Add(row);
            }
            MatrixGrid.ItemsSource = matrixTable.DefaultView;
        }

        private void CreateMatrix_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetSize(out int n)) return;
            CreateTables(n);
            ManualRadio.IsChecked = true;
            ClearResults();
        }

        private void RandomMatrix_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetSize(out int n)) return;
            if (!TryParseNumber(MinRandomBox.Text, out double min) || !TryParseNumber(MaxRandomBox.Text, out double max))
            {
                MessageBox.Show("Введите корректные границы диапазона.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (min >= max)
            {
                MessageBox.Show("Минимальное значение должно быть меньше максимального.", "Ошибка диапазона", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            CreateTables(n);
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    matrixTable.Rows[i][j] = FormatNumber(min + random.NextDouble() * (max - min));
                matrixTable.Rows[i]["B"] = FormatNumber(min + random.NextDouble() * (max - min));
            }
            RandomRadio.IsChecked = true;
            ClearResults();
        }

        private void LoadFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "Файлы Excel (*.xlsx)|*.xlsx",
                Title = "Выберите Excel-файл"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var workbook = new ClosedXML.Excel.XLWorkbook(dialog.FileName))
                {
                    var worksheet = workbook.Worksheet(1);

                    int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
                    int lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;

                    if (lastRow < 2)
                        throw new Exception(
                            "В Excel-файле должно быть не менее двух строк.");

                    if (lastRow > 50)
                        throw new Exception(
                            "Размер матрицы не должен превышать 50.");

                    int n = lastRow;

                    if (lastColumn != n + 1)
                    {
                        throw new Exception(
                            $"Для матрицы {n}x{n} необходимо ровно {n + 1} столбцов. " +
                            $"Найдено столбцов: {lastColumn}.");
                    }

                    double[,] values = new double[n, n];
                    double[] rightPart = new double[n];

                    for (int i = 0; i < n; i++)
                    {
                        for (int j = 0; j < n; j++)
                        {
                            var cell = worksheet.Cell(i + 1, j + 1);

                            if (cell.IsEmpty() ||
                                !cell.TryGetValue<double>(out double value) ||
                                double.IsNaN(value) ||
                                double.IsInfinity(value))
                            {
                                throw new Exception(
                                    $"Некорректное значение в ячейке {cell.Address}.");
                            }

                            values[i, j] = value;
                        }
                    }

                    for (int i = 0; i < n; i++)
                    {
                        var bCell = worksheet.Cell(i + 1, n + 1);

                        if (bCell.IsEmpty() ||
                            !bCell.TryGetValue<double>(out double bValue) ||
                            double.IsNaN(bValue) ||
                            double.IsInfinity(bValue))
                        {
                            throw new Exception(
                                $"Некорректное значение столбца b " +
                                $"в ячейке {bCell.Address}.");
                        }

                        rightPart[i] = bValue;
                    }

                    CreateTables(n);

                    for (int i = 0; i < n; i++)
                    {
                        for (int j = 0; j < n; j++)
                        {
                            matrixTable.Rows[i][$"C{j}"] =
                                FormatNumber(values[i, j]);
                        }

                        matrixTable.Rows[i]["B"] =
                            FormatNumber(rightPart[i]);
                    }

                    SizeBox.Text = n.ToString();
                    FileRadio.IsChecked = true;

                    ClearResults();
                }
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
            ClearResults();
            ManualRadio.IsChecked = false;
            RandomRadio.IsChecked = false;
            FileRadio.IsChecked = false;
            GaussCheck.IsChecked = false;
            JordanCheck.IsChecked = false;
            CramerCheck.IsChecked = false;
        }

        private void Exit_Click(object sender, RoutedEventArgs e) { Close(); }

        private bool TryParseNumber(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            bool parsed = double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out value);
            if (!parsed)
                parsed = double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            return parsed && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private string FormatNumber(double value)
        {
            double truncatedValue = Math.Truncate(value * 1000) / 1000;

            return truncatedValue.ToString(
                "F3",
                CultureInfo.InvariantCulture);
        }

        private double[,] ReadMatrix()
        {
            if (matrixTable == null) throw new Exception("Сначала создайте матрицу или загрузите её из файла.");
            MatrixGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            MatrixGrid.CommitEdit(DataGridEditingUnit.Row, true);
            int n = matrixTable.Rows.Count;
            if (n < 2 || matrixTable.Columns.Count != n + 1)
                throw new Exception("Некорректная структура матрицы и вектора b.");

            double[,] a = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    string text = Convert.ToString(matrixTable.Rows[i][j]);
                    if (!TryParseNumber(text, out a[i, j]))
                        throw new Exception("Проверьте значение матрицы в строке " + (i + 1) + ", столбце " + (j + 1) + ".");
                }
            return a;
        }

        private double[] CreateRightPart(int n)
        {
            double[] b = new double[n];
            for (int i = 0; i < n; i++)
            {
                string text = Convert.ToString(matrixTable.Rows[i]["B"]);
                if (!TryParseNumber(text, out b[i]))
                    throw new Exception("Введите корректное значение вектора b в строке " + (i + 1) + ".");
            }
            return b;
        }

        private double[,] CopyMatrix(double[,] source) { return (double[,])source.Clone(); }

        private double GetMatrixScale(double[,] a)
        {
            double scale = 0;
            for (int i = 0; i < a.GetLength(0); i++)
                for (int j = 0; j < a.GetLength(1); j++) scale = Math.Max(scale, Math.Abs(a[i, j]));
            return scale;
        }

        private bool IsZeroPivot(double pivot, double scale) { return Math.Abs(pivot) <= Epsilon * Math.Max(1.0, scale); }

        private void SwapRows(double[,] a, double[] b, int row1, int row2)
        {
            if (row1 == row2) return;
            int n = a.GetLength(1);
            for (int j = 0; j < n; j++)
            {
                double temp = a[row1, j]; a[row1, j] = a[row2, j]; a[row2, j] = temp;
            }
            double tempB = b[row1]; b[row1] = b[row2]; b[row2] = tempB;
        }

        private int FindPivotRow(double[,] a, int column, int startRow)
        {
            int n = a.GetLength(0), pivotRow = startRow;
            for (int i = startRow + 1; i < n; i++)
                if (Math.Abs(a[i, column]) > Math.Abs(a[pivotRow, column])) pivotRow = i;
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
                if (IsZeroPivot(a[pivotRow, k], scale)) throw new Exception("Матрица вырождена: единственного решения нет.");
                SwapRows(a, b, k, pivotRow);
                for (int i = k + 1; i < n; i++)
                {
                    double factor = a[i, k] / a[k, k];
                    a[i, k] = 0;
                    for (int j = k + 1; j < n; j++) a[i, j] -= factor * a[k, j];
                    b[i] -= factor * b[k];
                }
            }
            double[] x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = b[i];
                for (int j = i + 1; j < n; j++) sum -= a[i, j] * x[j];
                if (IsZeroPivot(a[i, i], scale)) throw new Exception("Матрица вырождена: единственного решения нет.");
                x[i] = sum / a[i, i];
                if (double.IsNaN(x[i]) || double.IsInfinity(x[i])) throw new Exception("Получено некорректное числовое значение.");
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
                if (IsZeroPivot(a[pivotRow, k], scale)) throw new Exception("Матрица вырождена: единственного решения нет.");
                SwapRows(a, b, k, pivotRow);
                double pivot = a[k, k];
                for (int j = 0; j < n; j++) a[k, j] /= pivot;
                b[k] /= pivot;
                for (int i = 0; i < n; i++)
                {
                    if (i == k) continue;
                    double factor = a[i, k];
                    for (int j = 0; j < n; j++) a[i, j] -= factor * a[k, j];
                    b[i] -= factor * b[k];
                }
            }
            for (int i = 0; i < n; i++)
                if (double.IsNaN(b[i]) || double.IsInfinity(b[i])) throw new Exception("Получено некорректное числовое значение.");
            return b;
        }

        private double[] SolveCramer(double[,] a, double[] b)
        {
            int n = b.Length;
            double determinantA = Determinant(a);
            if (determinantA == 0 || double.IsNaN(determinantA) || double.IsInfinity(determinantA))
                throw new Exception("Определитель матрицы равен нулю или слишком мал. Метод Крамера не может найти единственное решение.");
            double[] result = new double[n];
            for (int column = 0; column < n; column++)
            {
                double[,] replaced = CopyMatrix(a);
                for (int row = 0; row < n; row++) replaced[row, column] = b[row];
                result[column] = Determinant(replaced) / determinantA;
                if (double.IsNaN(result[column]) || double.IsInfinity(result[column]))
                    throw new Exception("При вычислении методом Крамера получено некорректное значение.");
            }
            return result;
        }

        private double Determinant(double[,] source)
        {
            int n = source.GetLength(0);

            if (n != source.GetLength(1))
                throw new ArgumentException("Матрица для вычисления определителя должна быть квадратной.");

            if (n == 1)
                return source[0, 0];

            if (n == 2)
                return source[0, 0] * source[1, 1]
                     - source[0, 1] * source[1, 0];

            double determinant = 0;


            for (int j = 0; j < n; j++)
            {
                if (source[0, j] == 0)
                    continue;

                double[,] minor = GetMinor(source, 0, j);
                double sign = (j % 2 == 0) ? 1 : -1;

                determinant += sign * source[0, j] * Determinant(minor);
            }

            return determinant;
        }

        private double[,] GetMinor(double[,] source, int excludedRow, int excludedColumn)
        {
            int n = source.GetLength(0);
            double[,] minor = new double[n - 1, n - 1];
            int minorRow = 0;

            for (int i = 0; i < n; i++)
            {
                if (i == excludedRow)
                    continue;

                int minorColumn = 0;

                for (int j = 0; j < n; j++)
                {
                    if (j == excludedColumn)
                        continue;

                    minor[minorRow, minorColumn] = source[i, j];
                    minorColumn++;
                }

                minorRow++;
            }

            return minor;
        }

        private void VerifySolution(double[,] a, double[] b, double[] x)
        {
            int n = b.Length;
            double matrixScale = Math.Max(1.0, GetMatrixScale(a));
            for (int i = 0; i < n; i++)
            {
                double sum = 0;
                for (int j = 0; j < n; j++) sum += a[i, j] * x[j];
                double error = Math.Abs(sum - b[i]);
                double tolerance = 1e-8 * matrixScale * Math.Max(1.0, Math.Abs(sum));
                if (error > tolerance) throw new Exception("Не удалось получить достаточно точное решение. Матрица может быть плохо обусловлена.");
            }
        }

        private string FormatSolution(double[] solution)
        {
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < solution.Length; i++)
            {
                double truncatedValue = Math.Truncate(solution[i] * 1000) / 1000;

                result.AppendLine(
                    "x" + (i + 1) + " = " +
                    truncatedValue.ToString("F3", CultureInfo.CurrentCulture));
            }

            return result.ToString();
        }

        private void RunMethod(StringBuilder output, string methodName, Func<double[]> calculation, double[,] a, double[] b)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            output.AppendLine("Метод: " + methodName);
            try
            {
                double[] solution = calculation();
                VerifySolution(a, b, solution);
                stopwatch.Stop();
                output.AppendLine(FormatSolution(solution));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                output.AppendLine("Результат: " + ex.Message);
            }
            output.AppendLine("Время выполнения: " + stopwatch.Elapsed.TotalMilliseconds.ToString("F3") + " мс");
        }

        private async void Solve_Click(object sender, RoutedEventArgs e)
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

            Button solveButton = sender as Button;

            try
            {
                double[,] a = ReadMatrix();
                double[] b = CreateRightPart(a.GetLength(0));

                ClearResults();

                if (solveButton != null)
                    solveButton.IsEnabled = false;

                if (useGauss)
                    GaussResultBox.Text = "Вычисление методом Гаусса...";

                if (useJordan)
                    JordanResultBox.Text = "Вычисление методом Гаусса — Жордана...";

                if (useCramer)
                    CramerResultBox.Text = "Выполняется классический метод Крамера. Это может занять продолжительное время...";

                try
                {
                    Task gaussTask = Task.Run(() =>
                    {
                        if (!useGauss) return;

                        StringBuilder output = new StringBuilder();

                        RunMethod(
                            output,
                            "Метод Гаусса",
                            () => SolveGauss(a, b),
                            a,
                            b);

                        Dispatcher.Invoke(() =>
                        {
                            GaussResultBox.Text = output.ToString();
                        });
                    });

                    Task jordanTask = Task.Run(() =>
                    {
                        if (!useJordan) return;

                        StringBuilder output = new StringBuilder();

                        RunMethod(
                            output,
                            "Метод Гаусса — Жордана",
                            () => SolveGaussJordan(a, b),
                            a,
                            b);

                        Dispatcher.Invoke(() =>
                        {
                            JordanResultBox.Text = output.ToString();
                        });
                    });

                    Task cramerTask = Task.Run(() =>
                    {
                        if (!useCramer) return;

                        StringBuilder output = new StringBuilder();

                        RunMethod(
                            output,
                            "Метод Крамера",
                            () => SolveCramer(a, b),
                            a,
                            b);

                        Dispatcher.Invoke(() =>
                        {
                            CramerResultBox.Text = output.ToString();
                        });
                    });

                    await Task.WhenAll(gaussTask, jordanTask, cramerTask);
                }
                finally
                {
                    if (solveButton != null)
                        solveButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка вычислений",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                if (solveButton != null)
                    solveButton.IsEnabled = true;
            }
        }
    }
}