using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WpfApp1209afvd
{
    public partial class Lab6Window : Window
    {
        private readonly ObservableCollection<PointData> _points =
            new ObservableCollection<PointData>();

        private readonly Random _random = new Random();

        private FitResult _linearResult;
        private FitResult _quadraticResult;
        private double _predictionX = double.NaN;

        public Lab6Window()
        {
            InitializeComponent();

            PointsGrid.ItemsSource = _points;

            UpdateInputMode();
        }

        public class PointData
        {
            public string X { get; set; } = "";
            public string Y { get; set; } = "";
        }

        private class FitResult
        {
            public double A { get; set; }
            public double B { get; set; }
            public double C { get; set; }
            public bool IsQuadratic { get; set; }

            public double Calculate(double x)
            {
                if (IsQuadratic)
                    return A * x * x + B * x + C;

                return A * x + B;
            }
        }

        private void InputMode_Checked(object sender, RoutedEventArgs e)
        {
            UpdateInputMode();
        }

        private void UpdateInputMode()
        {
            if (MinValueBox == null ||
                MaxValueBox == null ||
                CountBox == null ||
                RandomRadio == null)
                return;

            bool randomMode = RandomRadio.IsChecked == true;

            MinValueBox.IsEnabled = randomMode;
            MaxValueBox.IsEnabled = randomMode;
            CountBox.IsEnabled = randomMode;
        }

        private bool TryParseNumber(string text, out double value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            text = text.Trim();

            int lastComma = text.LastIndexOf(',');
            int lastDot = text.LastIndexOf('.');

            if (lastComma >= 0 && lastDot >= 0)
            {
                if (lastComma > lastDot)
                {
                    text = text.Replace(".", "");
                    text = text.Replace(',', '.');
                }
                else
                {
                    text = text.Replace(",", "");
                }
            }
            else
            {
                text = text.Replace(',', '.');
            }

            return double.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value);
        }

        private void PointsGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;

            DataGrid grid = (DataGrid)sender;

            grid.CommitEdit(DataGridEditingUnit.Cell, true);
            grid.CommitEdit(DataGridEditingUnit.Row, true);

            PointData currentPoint = grid.CurrentItem as PointData;

            if (currentPoint == null || grid.CurrentColumn == null)
                return;

            int columnIndex = grid.Columns.IndexOf(grid.CurrentColumn);

            PointData targetPoint;
            int targetColumn;

            if (columnIndex == 0)
            {
                targetPoint = currentPoint;
                targetColumn = 1;
            }
            else
            {
                int currentIndex = _points.IndexOf(currentPoint);

                if (currentIndex < 0)
                    return;

                if (currentIndex == _points.Count - 1)
                {
                    targetPoint = new PointData();
                    _points.Add(targetPoint);
                }
                else
                {
                    targetPoint = _points[currentIndex + 1];
                }

                targetColumn = 0;
            }

            grid.SelectedItem = targetPoint;
            grid.CurrentCell = new DataGridCellInfo(
                targetPoint,
                grid.Columns[targetColumn]);

            grid.ScrollIntoView(targetPoint);

            Dispatcher.BeginInvoke(new Action(() =>
            {
                grid.Focus();
                grid.BeginEdit();
            }), DispatcherPriority.Background);
        }

        private void ButtonGenerate_Click(object sender, RoutedEventArgs e)
        {
            if (RandomRadio.IsChecked != true)
            {
                MessageBox.Show(
                    "Для генерации точек выберите «Случайная генерация».",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            if (!TryParseNumber(MinValueBox.Text, out double min))
            {
                MessageBox.Show(
                    "Введите корректное минимальное значение.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                MinValueBox.Focus();
                return;
            }

            if (!TryParseNumber(MaxValueBox.Text, out double max))
            {
                MessageBox.Show(
                    "Введите корректное максимальное значение.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                MaxValueBox.Focus();
                return;
            }

            if (max <= min)
            {
                MessageBox.Show(
                    "Максимальное значение должно быть больше минимального.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!int.TryParse(CountBox.Text, out int count) ||
                count < 2 || count > 500)
            {
                MessageBox.Show(
                    "Количество точек должно быть от 2 до 500.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                CountBox.Focus();
                return;
            }

            _points.Clear();

            for (int i = 0; i < count; i++)
            {
                double x = min + _random.NextDouble() * (max - min);
                double y = min + _random.NextDouble() * (max - min);

                _points.Add(new PointData
                {
                    X = Math.Round(x, 3).ToString(CultureInfo.InvariantCulture),
                    Y = Math.Round(y, 3).ToString(CultureInfo.InvariantCulture)
                });
            }

            _linearResult = null;
            _quadraticResult = null;
            _predictionX = double.NaN;

            ClearResultsAndGraph();
        }

        private void ButtonPlot_Click(object sender, RoutedEventArgs e)
        {
            PointsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            PointsGrid.CommitEdit(DataGridEditingUnit.Row, true);

            var data = new System.Collections.Generic.List<System.Windows.Point>();

            foreach (var p in _points)
            {
                bool emptyX = string.IsNullOrWhiteSpace(p.X);
                bool emptyY = string.IsNullOrWhiteSpace(p.Y);

                if (emptyX && emptyY)
                    continue;

                if (emptyX || emptyY ||
                    !TryParseNumber(p.X, out double x) ||
                    !TryParseNumber(p.Y, out double y))
                {
                    MessageBox.Show(
                        "Проверьте значения X и Y. Используйте числа, например 2,5 или 2.5.",
                        "Ошибка ввода",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                if (double.IsNaN(x) || double.IsInfinity(x) ||
                    double.IsNaN(y) || double.IsInfinity(y))
                {
                    MessageBox.Show(
                        "Значения X и Y должны быть конечными числами.",
                        "Ошибка ввода",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                data.Add(new System.Windows.Point(x, y));
            }

            if (data.Count < 2)
            {
                MessageBox.Show(
                    "Для вычислений необходимо минимум две корректные точки.",
                    "Недостаточно данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (LinearCheck.IsChecked != true &&
                QuadraticCheck.IsChecked != true)
            {
                MessageBox.Show(
                    "Выберите хотя бы один вид.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            _linearResult = null;
            _quadraticResult = null;

            string linearText = "";
            string quadraticText = "";

            var orderedX = data
                .Select(p => p.X)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            _predictionX = double.NaN;

            if (orderedX.Count >= 2)
            {
                double maxX = orderedX[orderedX.Count - 1];
                double previousX = orderedX[orderedX.Count - 2];
                _predictionX = maxX + (maxX - previousX);
            }

            double predictionX = _predictionX;

            if (LinearCheck.IsChecked == true)
            {
                _linearResult = CalculateLinear(data);

                if (_linearResult != null)
                {
                    double predictedY = _linearResult.Calculate(predictionX);

                    linearText += "y = " +
                        _linearResult.A.ToString("F4") + "x " +
                        (_linearResult.B >= 0 ? "+ " : "- ") +
                        Math.Abs(_linearResult.B).ToString("F4") + "\n";

                    linearText += "Точка прогноза:\n(" +
                        predictionX.ToString("F4") + "; " +
                        predictedY.ToString("F4") + ")";
                }
            }

            if (QuadraticCheck.IsChecked == true && data.Count >= 3)
            {
                _quadraticResult = CalculateQuadratic(data);

                if (_quadraticResult != null)
                {
                    double predictedY = _quadraticResult.Calculate(predictionX);

                    quadraticText += "y = " +
                        _quadraticResult.A.ToString("F4") + "x² " +
                        (_quadraticResult.B >= 0 ? "+ " : "- ") +
                        Math.Abs(_quadraticResult.B).ToString("F4") + "x " +
                        (_quadraticResult.C >= 0 ? "+ " : "- ") +
                        Math.Abs(_quadraticResult.C).ToString("F4") + "\n";

                    quadraticText += "Точка прогноза:\n(" +
                        predictionX.ToString("F4") + "; " +
                        predictedY.ToString("F4") + ")";
                }
            }

            LinearResultBox.Text = linearText.Trim();
            QuadraticResultBox.Text = quadraticText.Trim();

            DrawGraph(data);
        }

        private FitResult CalculateLinear(
            System.Collections.Generic.List<System.Windows.Point> data)
        {
            int n = data.Count;

            double sumX = 0;
            double sumY = 0;
            double sumXY = 0;
            double sumX2 = 0;

            foreach (var p in data)
            {
                sumX += p.X;
                sumY += p.Y;
                sumXY += p.X * p.Y;
                sumX2 += p.X * p.X;
            }

            double denominator = n * sumX2 - sumX * sumX;

            if (Math.Abs(denominator) < 1e-12)
                return null;

            double a = (n * sumXY - sumX * sumY) / denominator;
            double b = (sumY - a * sumX) / n;

            return new FitResult
            {
                A = a,
                B = b,
                IsQuadratic = false
            };
        }

        private FitResult CalculateQuadratic(
            System.Collections.Generic.List<System.Windows.Point> data)
        {
            double sumX = 0;
            double sumX2 = 0;
            double sumX3 = 0;
            double sumX4 = 0;

            double sumY = 0;
            double sumXY = 0;
            double sumX2Y = 0;

            foreach (var p in data)
            {
                double x = p.X;
                double y = p.Y;

                double x2 = x * x;
                double x3 = x2 * x;
                double x4 = x3 * x;

                sumX += x;
                sumX2 += x2;
                sumX3 += x3;
                sumX4 += x4;

                sumY += y;
                sumXY += x * y;
                sumX2Y += x2 * y;
            }

            double[,] matrix =
            {
                { data.Count, sumX, sumX2, sumY },
                { sumX, sumX2, sumX3, sumXY },
                { sumX2, sumX3, sumX4, sumX2Y }
            };

            double[] solution = SolveSystem(matrix);

            if (solution == null)
                return null;

            return new FitResult
            {
                C = solution[0],
                B = solution[1],
                A = solution[2],
                IsQuadratic = true
            };
        }

        private double[] SolveSystem(double[,] matrix)
        {
            int n = 3;

            for (int i = 0; i < n; i++)
            {
                int maxRow = i;

                for (int j = i + 1; j < n; j++)
                {
                    if (Math.Abs(matrix[j, i]) >
                        Math.Abs(matrix[maxRow, i]))
                    {
                        maxRow = j;
                    }
                }

                if (Math.Abs(matrix[maxRow, i]) < 1e-12)
                    return null;

                if (maxRow != i)
                {
                    for (int k = i; k <= n; k++)
                    {
                        double temp = matrix[i, k];
                        matrix[i, k] = matrix[maxRow, k];
                        matrix[maxRow, k] = temp;
                    }
                }

                double divisor = matrix[i, i];

                for (int k = i; k <= n; k++)
                    matrix[i, k] /= divisor;

                for (int j = 0; j < n; j++)
                {
                    if (j == i)
                        continue;

                    double factor = matrix[j, i];

                    for (int k = i; k <= n; k++)
                        matrix[j, k] -= factor * matrix[i, k];
                }
            }

            return new[]
            {
                matrix[0, n],
                matrix[1, n],
                matrix[2, n]
            };
        }

        private void DrawGraph(
            System.Collections.Generic.List<System.Windows.Point> data)
        {
            PlotCanvas.Children.Clear();

            double width = PlotCanvas.ActualWidth;
            double height = PlotCanvas.ActualHeight;

            if (width < 100 || height < 100)
                return;

            double paddingLeft = 50;
            double paddingRight = 20;
            double paddingTop = 20;
            double paddingBottom = 40;

            double graphWidth = width - paddingLeft - paddingRight;
            double graphHeight = height - paddingTop - paddingBottom;

            if (graphWidth <= 0 || graphHeight <= 0)
                return;

            double minX = data.Min(p => p.X);
            double maxX = data.Max(p => p.X);
            double minY = data.Min(p => p.Y);
            double maxY = data.Max(p => p.Y);

            if (!double.IsNaN(_predictionX) &&
                !double.IsInfinity(_predictionX))
            {
                maxX = Math.Max(maxX, _predictionX);
            }

            if (_linearResult != null)
            {
                minY = Math.Min(minY, _linearResult.Calculate(minX));
                minY = Math.Min(minY, _linearResult.Calculate(maxX));
                maxY = Math.Max(maxY, _linearResult.Calculate(minX));
                maxY = Math.Max(maxY, _linearResult.Calculate(maxX));
            }

            if (_quadraticResult != null)
            {
                for (int i = 0; i <= 100; i++)
                {
                    double x = minX + (maxX - minX) * i / 100.0;
                    double y = _quadraticResult.Calculate(x);

                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }

            if (!double.IsNaN(_predictionX) &&
                !double.IsInfinity(_predictionX))
            {
                if (_linearResult != null)
                {
                    double predictedY = _linearResult.Calculate(_predictionX);
                    if (!double.IsNaN(predictedY) && !double.IsInfinity(predictedY))
                    {
                        minY = Math.Min(minY, predictedY);
                        maxY = Math.Max(maxY, predictedY);
                    }
                }

                if (_quadraticResult != null)
                {
                    double predictedY = _quadraticResult.Calculate(_predictionX);
                    if (!double.IsNaN(predictedY) && !double.IsInfinity(predictedY))
                    {
                        minY = Math.Min(minY, predictedY);
                        maxY = Math.Max(maxY, predictedY);
                    }
                }
            }

            if (Math.Abs(maxX - minX) < 1e-12)
            {
                minX -= 1;
                maxX += 1;
            }

            if (Math.Abs(maxY - minY) < 1e-12)
            {
                minY -= 1;
                maxY += 1;
            }

            double xPadding = (maxX - minX) * 0.1;
            double yPadding = (maxY - minY) * 0.1;

            minX -= xPadding;
            maxX += xPadding;
            minY -= yPadding;
            maxY += yPadding;

            Func<double, double> mapX = x =>
                paddingLeft + (x - minX) / (maxX - minX) * graphWidth;

            Func<double, double> mapY = y =>
                paddingTop + graphHeight -
                (y - minY) / (maxY - minY) * graphHeight;

            DrawGrid(
                paddingLeft,
                paddingTop,
                graphWidth,
                graphHeight,
                minX,
                maxX,
                minY,
                maxY,
                mapX,
                mapY);

            DrawAxes(
                paddingLeft,
                paddingTop,
                graphWidth,
                graphHeight);

            if (_linearResult != null)
            {
                DrawFunction(
                    _linearResult,
                    minX,
                    maxX,
                    mapX,
                    mapY,
                    Colors.DarkBlue,
                    2.5);
            }

            if (_quadraticResult != null)
            {
                DrawFunction(
                    _quadraticResult,
                    minX,
                    maxX,
                    mapX,
                    mapY,
                    Colors.DarkGreen,
                    2.5);
            }

            foreach (var p in data)
            {
                Ellipse point = new Ellipse
                {
                    Width = 9,
                    Height = 9,
                    Fill = new SolidColorBrush(Color.FromRgb(169, 61, 112)),
                    Stroke = Brushes.Black,
                    StrokeThickness = 1
                };

                Canvas.SetLeft(point, mapX(p.X) - 4.5);
                Canvas.SetTop(point, mapY(p.Y) - 4.5);

                PlotCanvas.Children.Add(point);
            }

            if (_linearResult != null && !double.IsNaN(_predictionX))
            {
                double predictedY = _linearResult.Calculate(_predictionX);
                if (!double.IsNaN(predictedY) && !double.IsInfinity(predictedY))
                {
                    DrawPredictionPoint(
                        _predictionX, predictedY, mapX, mapY,
                        Colors.DarkBlue);
                }
            }

            if (_quadraticResult != null && !double.IsNaN(_predictionX))
            {
                double predictedY = _quadraticResult.Calculate(_predictionX);
                if (!double.IsNaN(predictedY) && !double.IsInfinity(predictedY))
                {
                    DrawPredictionPoint(
                        _predictionX, predictedY, mapX, mapY,
                        Colors.DarkGreen);
                }
            }
        }

        private void DrawPredictionPoint(
            double x,
            double y,
            Func<double, double> mapX,
            Func<double, double> mapY,
            Color color)
        {
            Ellipse point = new Ellipse
            {
                Width = 13,
                Height = 13,
                Fill = new SolidColorBrush(color),
                Stroke = Brushes.Black,
                StrokeThickness = 1.5
            };

            Canvas.SetLeft(point, mapX(x) - point.Width / 2);
            Canvas.SetTop(point, mapY(y) - point.Height / 2);

            PlotCanvas.Children.Add(point);
        }

        private void DrawGrid(
            double left,
            double top,
            double graphWidth,
            double graphHeight,
            double minX,
            double maxX,
            double minY,
            double maxY,
            Func<double, double> mapX,
            Func<double, double> mapY)
        {
            for (int i = 0; i <= 5; i++)
            {
                double x = minX + (maxX - minX) * i / 5.0;
                double px = mapX(x);

                Line vertical = new Line
                {
                    X1 = px,
                    Y1 = top,
                    X2 = px,
                    Y2 = top + graphHeight,
                    Stroke = new SolidColorBrush(Color.FromRgb(220, 170, 190)),
                    StrokeThickness = 0.8
                };

                PlotCanvas.Children.Add(vertical);

                TextBlock xLabel = new TextBlock
                {
                    Text = x.ToString("F2"),
                    Foreground = Brushes.Black,
                    FontSize = 10
                };

                Canvas.SetLeft(xLabel, px - 15);
                Canvas.SetTop(xLabel, top + graphHeight + 7);
                PlotCanvas.Children.Add(xLabel);

                double y = minY + (maxY - minY) * i / 5.0;
                double py = mapY(y);

                Line horizontal = new Line
                {
                    X1 = left,
                    Y1 = py,
                    X2 = left + graphWidth,
                    Y2 = py,
                    Stroke = new SolidColorBrush(Color.FromRgb(220, 170, 190)),
                    StrokeThickness = 0.8
                };

                PlotCanvas.Children.Add(horizontal);

                TextBlock yLabel = new TextBlock
                {
                    Text = y.ToString("F2"),
                    Foreground = Brushes.Black,
                    FontSize = 10
                };

                Canvas.SetLeft(yLabel, 2);
                Canvas.SetTop(yLabel, py - 7);
                PlotCanvas.Children.Add(yLabel);
            }
        }

        private void DrawAxes(
            double left,
            double top,
            double graphWidth,
            double graphHeight)
        {
            Line xAxis = new Line
            {
                X1 = left,
                Y1 = top + graphHeight,
                X2 = left + graphWidth,
                Y2 = top + graphHeight,
                Stroke = Brushes.Black,
                StrokeThickness = 1.5
            };

            Line yAxis = new Line
            {
                X1 = left,
                Y1 = top,
                X2 = left,
                Y2 = top + graphHeight,
                Stroke = Brushes.Black,
                StrokeThickness = 1.5
            };

            PlotCanvas.Children.Add(xAxis);
            PlotCanvas.Children.Add(yAxis);

            TextBlock xTitle = new TextBlock
            {
                Text = "X",
                Foreground = Brushes.Black,
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(xTitle, left + graphWidth - 5);
            Canvas.SetTop(xTitle, top + graphHeight + 20);
            PlotCanvas.Children.Add(xTitle);

            TextBlock yTitle = new TextBlock
            {
                Text = "Y",
                Foreground = Brushes.Black,
                FontWeight = FontWeights.Bold
            };

            Canvas.SetLeft(yTitle, 25);
            Canvas.SetTop(yTitle, top - 5);
            PlotCanvas.Children.Add(yTitle);
        }

        private void DrawFunction(
            FitResult result,
            double minX,
            double maxX,
            Func<double, double> mapX,
            Func<double, double> mapY,
            Color color,
            double thickness)
        {
            Polyline line = new Polyline
            {
                Stroke = new SolidColorBrush(color),
                StrokeThickness = thickness
            };

            for (int i = 0; i <= 150; i++)
            {
                double x = minX + (maxX - minX) * i / 150.0;
                double y = result.Calculate(x);

                if (double.IsNaN(y) || double.IsInfinity(y))
                    continue;

                line.Points.Add(new System.Windows.Point(
                    mapX(x),
                    mapY(y)));
            }

            PlotCanvas.Children.Add(line);
        }

        private void PlotCanvas_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            if (_points.Count >= 2 &&
                (LinearCheck.IsChecked == true ||
                 QuadraticCheck.IsChecked == true))
            {
                ButtonPlot_Click(this, new RoutedEventArgs());
            }
        }

        private void ButtonClear_Click(object sender, RoutedEventArgs e)
        {
            _points.Clear();

            _linearResult = null;
            _quadraticResult = null;

            ClearResultsAndGraph();
        }

        private void ClearResultsAndGraph()
        {
            if (LinearResultBox != null)
                LinearResultBox.Clear();

            if (QuadraticResultBox != null)
                QuadraticResultBox.Clear();

            if (PlotCanvas != null)
                PlotCanvas.Children.Clear();
        }

        private void ButtonExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}