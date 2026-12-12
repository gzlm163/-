using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using NCalc;

namespace WpfApp1209afvd
{
    public partial class Lab5Window : Window
    {
        private Func<double, double> function;
        private double a;
        private double b;
        private int n;
        private int decimalPlaces;
        private int optimalN;
        private double lastResult;
        private bool hasResult;
        private bool isCalculating;
        private bool optimalFound;
        private bool lastPlotWasCalculation;

        private bool useRectangles;
        private bool useTrapezoids;
        private bool useLeft;
        private bool useRight;
        private bool useSimpson;

        private const int MaxDrawingDivisions = 600;

        private readonly Brush optimalBrush =
            new SolidColorBrush(Color.FromRgb(123, 31, 162));

        private class CalculationOutcome
        {
            public bool FunctionIsValid;
            public double Integral;
            public int OptimalN;
            public bool OptimalFound;
        }

        public Lab5Window()
        {
            InitializeComponent();
        }

        private bool TryParseDouble(string text, out double value)
        {
            text = text.Trim().Replace(',', '.');

            return double.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value);
        }

        private bool TryParseFunction(
            string formula,
            out Func<double, double> result)
        {
            result = null;

            try
            {
                string prepared = formula.Trim().Replace("^", "**");

                prepared = Regex.Replace(prepared, @"\bsin\b", "Sin", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\bcos\b", "Cos", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\btan\b", "Tan", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\basin\b", "Asin", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\bacos\b", "Acos", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\batan\b", "Atan", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\bsqrt\b", "Sqrt", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\babs\b", "Abs", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\bexp\b", "Exp", RegexOptions.IgnoreCase);
                prepared = Regex.Replace(prepared, @"\bln\b", "Log", RegexOptions.IgnoreCase);

                var expression = new global::NCalc.Expression(prepared);

                result = x =>
                {
                    expression.Parameters["x"] = x;

                    object value = expression.Evaluate();

                    return Convert.ToDouble(
                        value,
                        CultureInfo.InvariantCulture);
                };

                return true;
            }
            catch
            {
                result = null;
                return false;
            }
        }

        private bool CheckFunctionOnInterval(Func<double, double> currentFunction)
        {
            try
            {
                const int checks = 1000;

                for (int i = 0; i <= checks; i++)
                {
                    double x = a + (b - a) * i / checks;
                    double y = currentFunction(x);

                    if (double.IsNaN(y) || double.IsInfinity(y))
                        return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(TextBoxFunction.Text))
            {
                MessageBox.Show("Введите функцию f(x).");
                return false;
            }

            if (!TryParseDouble(TextBoxA.Text, out a))
            {
                MessageBox.Show("Неверно задано начало отрезка a.");
                return false;
            }

            if (!TryParseDouble(TextBoxB.Text, out b))
            {
                MessageBox.Show("Неверно задан конец отрезка b.");
                return false;
            }

            if (a >= b)
            {
                MessageBox.Show("Значение a должно быть меньше b.");
                return false;
            }

            if (!int.TryParse(TextBoxN.Text, out n))
            {
                MessageBox.Show("Количество разбиений n должно быть целым числом.");
                return false;
            }

            if (n <= 0)
            {
                MessageBox.Show("Количество разбиений должно быть положительным.");
                return false;
            }

            if (RadioSimpson.IsChecked == true && n == 1)
            {
                MessageBox.Show("Количество разбиений не может быть равно 1.");
                return false;
            }

            if (RadioSimpson.IsChecked == true && n % 2 != 0)
            {
                MessageBox.Show("Для метода Симпсона количество разбиений должно быть чётным.");
                return false;
            }

            if (!int.TryParse(TextBoxE.Text, out decimalPlaces) ||
                decimalPlaces < 0 || decimalPlaces > 15)
            {
                MessageBox.Show("Количество знаков после запятой должно быть от 0 до 15.");
                return false;
            }

            if (!TryParseFunction(TextBoxFunction.Text, out function))
            {
                MessageBox.Show("Неверно задана функция.");
                return false;
            }

            useRectangles = RadioRectangles.IsChecked == true;
            useTrapezoids = RadioTrapezoids.IsChecked == true;
            useLeft = RadioLeft.IsChecked == true;
            useRight = RadioRight.IsChecked == true;
            useSimpson = RadioSimpson.IsChecked == true;

            return true;
        }

        private double RectangleMethod(
            int divisions,
            Func<double, double> currentFunction,
            bool left,
            bool right)
        {
            double h = (b - a) / divisions;
            double sum = 0;

            for (int i = 0; i < divisions; i++)
            {
                double x;

                if (left)
                    x = a + i * h;
                else if (right)
                    x = a + (i + 1) * h;
                else
                    x = a + (i + 0.5) * h;

                sum += currentFunction(x);
            }

            return sum * h;
        }

        private double TrapezoidMethod(
            int divisions,
            Func<double, double> currentFunction)
        {
            double h = (b - a) / divisions;
            double sum = (currentFunction(a) + currentFunction(b)) / 2.0;

            for (int i = 1; i < divisions; i++)
            {
                sum += currentFunction(a + i * h);
            }

            return sum * h;
        }

        private double SimpsonMethod(
            int divisions,
            Func<double, double> currentFunction)
        {
            double h = (b - a) / divisions;
            double sum = currentFunction(a) + currentFunction(b);

            for (int i = 1; i < divisions; i++)
            {
                double y = currentFunction(a + i * h);

                if (i % 2 == 0)
                    sum += 2 * y;
                else
                    sum += 4 * y;
            }

            return sum * h / 3.0;
        }

        private double CalculateIntegral(
            int divisions,
            Func<double, double> currentFunction,
            bool rectangles,
            bool trapezoids,
            bool left,
            bool right)
        {
            if (rectangles)
                return RectangleMethod(divisions, currentFunction, left, right);

            if (trapezoids)
                return TrapezoidMethod(divisions, currentFunction);

            return SimpsonMethod(divisions, currentFunction);
        }

        private int FindOptimalN(
            Func<double, double> currentFunction,
            bool rectangles,
            bool trapezoids,
            bool left,
            bool right,
            bool simpson,
            out bool found)
        {
            found = false;

            const int referenceN = 32768;
            const int searchLimit = 4096;

            double referenceResult = CalculateIntegral(
                referenceN,
                currentFunction,
                rectangles,
                trapezoids,
                left,
                right);

            if (double.IsNaN(referenceResult) || double.IsInfinity(referenceResult))
                return 0;

            double roundedReference = Math.Round(
                referenceResult,
                decimalPlaces,
                MidpointRounding.AwayFromZero);

            int startN = simpson ? 2 : 1;
            int increment = simpson ? 2 : 1;
            int bestN = startN;
            double bestDifference = double.MaxValue;

            for (int candidateN = startN; candidateN <= searchLimit; candidateN += increment)
            {
                double candidateResult = CalculateIntegral(
                    candidateN,
                    currentFunction,
                    rectangles,
                    trapezoids,
                    left,
                    right);

                if (double.IsNaN(candidateResult) || double.IsInfinity(candidateResult))
                    continue;

                double roundedCandidate = Math.Round(
                    candidateResult,
                    decimalPlaces,
                    MidpointRounding.AwayFromZero);

                if (roundedCandidate == roundedReference)
                {
                    found = true;
                    return candidateN;
                }

                double difference = Math.Abs(candidateResult - referenceResult);

                if (difference < bestDifference)
                {
                    bestDifference = difference;
                    bestN = candidateN;
                }
            }

            return bestN;
        }

        private void ButtonCalculate_Click(object sender, RoutedEventArgs e)
        {
            CalculateAndDraw();
        }

        private void ButtonPlot_Click(object sender, RoutedEventArgs e)
        {
            if (isCalculating)
                return;

            if (string.IsNullOrWhiteSpace(TextBoxFunction.Text))
            {
                MessageBox.Show("Введите функцию f(x).");
                return;
            }

            if (!TryParseDouble(TextBoxA.Text, out a))
            {
                MessageBox.Show("Неверно задано начало отрезка a.");
                return;
            }

            if (!TryParseDouble(TextBoxB.Text, out b))
            {
                MessageBox.Show("Неверно задан конец отрезка b.");
                return;
            }

            if (a >= b)
            {
                MessageBox.Show("Значение a должно быть меньше b.");
                return;
            }

            if (!TryParseFunction(TextBoxFunction.Text, out function))
            {
                MessageBox.Show("Неверно задана функция.");
                return;
            }

            if (!CheckFunctionOnInterval(function))
            {
                MessageBox.Show("Функция не может быть вычислена на заданном отрезке. Проверьте область определения функции.");
                return;
            }

            lastPlotWasCalculation = false;
            DrawPlot(false);
        }

        private async void CalculateAndDraw()
        {
            if (isCalculating)
                return;

            if (!ValidateInputs())
                return;

            isCalculating = true;

            string formula = TextBoxFunction.Text;
            int requestedN = n;
            int requestedDecimalPlaces = decimalPlaces;

            bool rectangles = useRectangles;
            bool trapezoids = useTrapezoids;
            bool left = useLeft;
            bool right = useRight;
            bool simpson = useSimpson;

            try
            {
                CalculationOutcome outcome = await Task.Run(() =>
                {
                    CalculationOutcome result = new CalculationOutcome();

                    if (!TryParseFunction(formula, out Func<double, double> workerFunction))
                    {
                        result.FunctionIsValid = false;
                        return result;
                    }

                    result.FunctionIsValid = CheckFunctionOnInterval(workerFunction);

                    if (!result.FunctionIsValid)
                        return result;

                    result.Integral = CalculateIntegral(
                        requestedN,
                        workerFunction,
                        rectangles,
                        trapezoids,
                        left,
                        right);

                    if (double.IsNaN(result.Integral) ||
                        double.IsInfinity(result.Integral))
                        throw new Exception("Не удалось вычислить интеграл.");

                    result.OptimalN = FindOptimalN(
                        workerFunction,
                        rectangles,
                        trapezoids,
                        left,
                        right,
                        simpson,
                        out bool found);

                    result.OptimalFound = found;

                    return result;
                });

                if (!outcome.FunctionIsValid)
                {
                    MessageBox.Show(
                        "Функция не может быть вычислена на заданном отрезке. Проверьте область определения функции.");
                    return;
                }

                lastPlotWasCalculation = true;
                lastResult = outcome.Integral;
                optimalN = outcome.OptimalN;
                optimalFound = outcome.OptimalFound;
                hasResult = true;

                double factor = Math.Pow(10, requestedDecimalPlaces);
                double truncatedResult = Math.Truncate(lastResult * factor) / factor;

                string integralText = truncatedResult.ToString(
                    "F" + requestedDecimalPlaces,
                    CultureInfo.CurrentCulture);

                TextBoxResult.Text = "Интеграл: " + integralText +
                    Environment.NewLine +
                    (optimalFound
                        ? "Оптимальное n: " + optimalN
                        : "Оптимальное n (ближайшее): " + optimalN);

                DrawPlot(true);
            }
            catch (Exception ex)
            {
                hasResult = false;
                MessageBox.Show("Ошибка вычисления: " + ex.Message);
            }
            finally
            {
                isCalculating = false;
            }
        }

        private void DrawPlot(bool includeCalculationOverlay = true)
        {
            if (PlotCanvas == null || function == null)
                return;

            PlotCanvas.Children.Clear();

            double width = PlotCanvas.ActualWidth;
            double height = PlotCanvas.ActualHeight;

            if (width < 50 || height < 50)
                return;

            const double margin = 45;
            const int pointsCount = 500;

            double plotWidth = width - 2 * margin;
            double plotHeight = height - 2 * margin;

            double[] values = new double[pointsCount + 1];

            double minY = double.MaxValue;
            double maxY = double.MinValue;

            for (int i = 0; i <= pointsCount; i++)
            {
                double x = a + (b - a) * i / pointsCount;
                double y = function(x);

                if (double.IsNaN(y) || double.IsInfinity(y))
                    return;

                values[i] = y;
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }

            if (Math.Abs(maxY - minY) < 0.000001)
            {
                maxY += 1;
                minY -= 1;
            }

            double padding = (maxY - minY) * 0.1;
            minY -= padding;
            maxY += padding;

            Func<double, double> mapX = x =>
                margin + (x - a) / (b - a) * plotWidth;

            Func<double, double> mapY = y =>
                margin + (maxY - y) / (maxY - minY) * plotHeight;

            double zeroY = 0;

            if (zeroY < minY || zeroY > maxY)
                zeroY = minY;

            double zeroX = 0;

            if (zeroX < a || zeroX > b)
                zeroX = a;

            double axisY = mapY(zeroY);
            double axisX = mapX(zeroX);

            AddLine(margin, axisY, width - margin, axisY, Brushes.Gray, 1);
            AddLine(axisX, margin, axisX, height - margin, Brushes.Gray, 1);

            AddText("x", width - margin + 8, axisY - 18);
            AddText("y", axisX + 7, margin - 22);

            double tickSize = 5;

            AddLine(mapX(a), axisY - tickSize, mapX(a), axisY + tickSize, Brushes.Gray, 1);
            AddLine(mapX(b), axisY - tickSize, mapX(b), axisY + tickSize, Brushes.Gray, 1);

            AddText("a = " + a.ToString("G5", CultureInfo.CurrentCulture),
                mapX(a) - 10, height - margin + 10);

            AddText("b = " + b.ToString("G5", CultureInfo.CurrentCulture),
                mapX(b) - 45, height - margin + 10);

            AddLine(axisX - tickSize, mapY(maxY), axisX + tickSize, mapY(maxY), Brushes.Gray, 1);
            AddLine(axisX - tickSize, mapY(minY), axisX + tickSize, mapY(minY), Brushes.Gray, 1);

            AddText(maxY.ToString("G5", CultureInfo.CurrentCulture),
                margin - 42, mapY(maxY) - 8);

            AddText(minY.ToString("G5", CultureInfo.CurrentCulture),
                margin - 42, mapY(minY) - 8);

            Polyline graph = new Polyline
            {
                Stroke = Brushes.DarkBlue,
                StrokeThickness = 1.5
            };

            for (int i = 0; i <= pointsCount; i++)
            {
                double x = a + (b - a) * i / pointsCount;
                graph.Points.Add(new Point(mapX(x), mapY(values[i])));
            }

            PlotCanvas.Children.Add(graph);

            if (includeCalculationOverlay)
            {
                if (n <= MaxDrawingDivisions)
                {
                    if (useRectangles)
                        DrawRectangles(mapX, mapY, zeroY);

                    if (useTrapezoids)
                        DrawTrapezoids(mapX, mapY, zeroY);

                    if (useSimpson)
                        DrawSimpsonCurves(mapX, mapY, zeroY);
                }
                else
                {
                    AddText(
                        "Разбиение слишком большое для полной отрисовки",
                        55,
                        height - 25);
                }

                DrawOptimalPartitions(mapX, axisY);
            }
        }

        private void DrawOptimalPartitions(
            Func<double, double> mapX,
            double axisY)
        {
            if (optimalN <= 0)
                return;

            const int maxMarks = 40;
            int markCount = Math.Min(optimalN + 1, maxMarks);

            for (int mark = 0; mark < markCount; mark++)
            {
                int divisionIndex = markCount == 1
                    ? 0
                    : (int)Math.Round(mark * optimalN / (double)(markCount - 1));

                double x = a + (b - a) * divisionIndex / optimalN;
                double screenX = mapX(x);

                AddLine(
                    screenX,
                    axisY - 5,
                    screenX,
                    axisY + 5,
                    optimalBrush,
                    1.5);
            }
        }

        private void DrawRectangles(
            Func<double, double> mapX,
            Func<double, double> mapY,
            double zeroY)
        {
            if (n <= 0)
                return;

            double h = (b - a) / n;
            double screenZero = mapY(zeroY);
            Brush fillBrush = new SolidColorBrush(Color.FromArgb(65, 150, 80, 190));
            Brush strokeBrush = Brushes.MediumPurple;

            for (int i = 0; i < n; i++)
            {
                double x1 = a + i * h;
                double x2 = a + (i + 1) * h;
                double sampleX;

                if (useLeft)
                    sampleX = x1;
                else if (useRight)
                    sampleX = x2;
                else
                    sampleX = (x1 + x2) / 2.0;

                double y = function(sampleX);
                double screenY = mapY(y);

                Polygon rectangle = new Polygon
                {
                    Fill = fillBrush,
                    Stroke = strokeBrush,
                    StrokeThickness = 1.2
                };

                rectangle.Points.Add(new Point(mapX(x1), screenZero));
                rectangle.Points.Add(new Point(mapX(x1), screenY));
                rectangle.Points.Add(new Point(mapX(x2), screenY));
                rectangle.Points.Add(new Point(mapX(x2), screenZero));

                PlotCanvas.Children.Add(rectangle);
            }
        }

        private void DrawTrapezoids(
            Func<double, double> mapX,
            Func<double, double> mapY,
            double zeroY)
        {
            double h = (b - a) / n;

            for (int i = 0; i < n; i++)
            {
                double x1 = a + i * h;
                double x2 = a + (i + 1) * h;
                double y1 = function(x1);
                double y2 = function(x2);

                Polygon polygon = new Polygon
                {
                    Fill = new SolidColorBrush(Color.FromArgb(40, 150, 80, 190)),
                    Stroke = new SolidColorBrush(Color.FromRgb(106, 27, 154)),
                    StrokeThickness = 1.6
                };

                polygon.Points.Add(new Point(mapX(x1), mapY(zeroY)));
                polygon.Points.Add(new Point(mapX(x1), mapY(y1)));
                polygon.Points.Add(new Point(mapX(x2), mapY(y2)));
                polygon.Points.Add(new Point(mapX(x2), mapY(zeroY)));

                PlotCanvas.Children.Add(polygon);
            }
        }

        private void DrawSimpsonCurves(
            Func<double, double> mapX,
            Func<double, double> mapY,
            double zeroY)
        {
            double h = (b - a) / n;
            Brush simpsonBrush = new SolidColorBrush(Color.FromRgb(106, 27, 154));
            Brush nodeBrush = new SolidColorBrush(Color.FromRgb(106, 27, 154));
            Brush fillBrush = new SolidColorBrush(Color.FromArgb(65, 150, 80, 190));

            for (int i = 0; i < n; i += 2)
            {
                double x0 = a + i * h;
                double x1 = a + (i + 1) * h;
                double x2 = a + (i + 2) * h;

                double y0 = function(x0);
                double y1 = function(x1);
                double y2 = function(x2);

                Polygon area = new Polygon
                {
                    Fill = fillBrush,
                    Stroke = null
                };

                area.Points.Add(new Point(mapX(x0), mapY(zeroY)));

                Polyline curve = new Polyline
                {
                    Stroke = simpsonBrush,
                    StrokeThickness = 3
                };

                for (int j = 0; j <= 100; j++)
                {
                    double t = j / 100.0;

                    double y =
                        y0 * 2 * (t - 0.5) * (t - 1)
                        - y1 * 4 * t * (t - 1)
                        + y2 * 2 * t * (t - 0.5);

                    double x = x0 + t * (x2 - x0);
                    Point point = new Point(mapX(x), mapY(y));
                    area.Points.Add(point);
                    curve.Points.Add(point);
                }

                area.Points.Add(new Point(mapX(x2), mapY(zeroY)));
                PlotCanvas.Children.Add(area);
                PlotCanvas.Children.Add(curve);

                double[] nodeX = { x0, x1, x2 };
                double[] nodeY = { y0, y1, y2 };

                for (int k = 0; k < 3; k++)
                {
                    Ellipse marker = new Ellipse
                    {
                        Width = 7,
                        Height = 7,
                        Fill = nodeBrush,
                        Stroke = Brushes.White,
                        StrokeThickness = 1
                    };

                    Canvas.SetLeft(marker, mapX(nodeX[k]) - marker.Width / 2);
                    Canvas.SetTop(marker, mapY(nodeY[k]) - marker.Height / 2);
                    PlotCanvas.Children.Add(marker);
                }
            }
        }

        private void AddLine(
            double x1,
            double y1,
            double x2,
            double y2,
            Brush color,
            double thickness)
        {
            Line line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = color,
                StrokeThickness = thickness
            };

            PlotCanvas.Children.Add(line);
        }

        private void AddText(string text, double x, double y)
        {
            TextBlock label = new TextBlock
            {
                Text = text,
                Foreground = Brushes.Black,
                FontSize = 12
            };

            Canvas.SetLeft(label, x);
            Canvas.SetTop(label, y);

            PlotCanvas.Children.Add(label);
        }

        private void PlotCanvas_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            if (function != null && !isCalculating)
                DrawPlot(lastPlotWasCalculation);
        }

        private void ButtonClear_Click(object sender, RoutedEventArgs e)
        {
            if (isCalculating)
                return;

            TextBoxA.Clear();
            TextBoxB.Clear();
            TextBoxFunction.Clear();
            TextBoxN.Clear();
            TextBoxE.Clear();
            TextBoxResult.Clear();

            PlotCanvas.Children.Clear();

            RadioRectangles.IsChecked = true;
            RadioLeft.IsChecked = true;

            function = null;
            lastPlotWasCalculation = false;
            hasResult = false;
            optimalN = 0;
            optimalFound = false;
            lastResult = 0;
        }

        private void ButtonExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
