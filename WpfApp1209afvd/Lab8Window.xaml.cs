
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace WpfApp1209afvd
{
    public partial class Lab8Window : Window
    {
        private Func<double, double, double> function;

        private const double GraphMin = -5;
        private const double GraphMax = 5;
        private const int GraphSteps = 60;

        private double minimumX = double.NaN;
        private double minimumY = double.NaN;
        private double minimumZ = double.NaN;

        public Lab8Window()
        {
            InitializeComponent();

            GraphViewport.Camera = new PerspectiveCamera(
                new Point3D(14, -18, 14),
                new Vector3D(-14, 18, -10),
                new Vector3D(0, 0, 1),
                45);
        }

        private void CalculateMenu_Click(object sender, RoutedEventArgs e)
        {
            CalculateMinimum();
        }

        private void DrawMenu_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                function = ExpressionParser.Compile(FunctionBox.Text);
                DrawGraph();
                StatusText.Text = "График построен.";
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ClearMenu_Click(object sender, RoutedEventArgs e)
        {
            FunctionBox.Clear();
            X0Box.Clear();
            Y0Box.Clear();
            StepBox.Clear();
            ToleranceBox.Clear();
            IterationsBox.Clear();

            ResultText.Text = "Результат пока не рассчитан.";
            StatusText.Text = "";

            minimumX = double.NaN;
            minimumY = double.NaN;
            minimumZ = double.NaN;

            function = null;

            GraphViewport.Children.Clear();
            GraphViewport.Children.Add(new DefaultLights());
        }

        private void ExitMenu_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        private void CalculateMinimum()
        {
            try
            {
                function = ExpressionParser.Compile(FunctionBox.Text);

                double x = ParseNumber(X0Box.Text);
                double y = ParseNumber(Y0Box.Text);
                double step = ParseNumber(StepBox.Text);
                double tolerance = ParseNumber(ToleranceBox.Text);

                int maxIterations;

                if (!int.TryParse(IterationsBox.Text, out maxIterations))
                    throw new Exception("Введите правильное число итераций.");

                if (step <= 0 || tolerance <= 0 || maxIterations <= 0)
                    throw new Exception(
                        "Шаг, точность и число итераций должны быть больше нуля.");

                double currentValue = SafeEvaluate(x, y);

                if (double.IsInfinity(currentValue))
                    throw new Exception("Функция не определена в начальной точке.");

                int iteration = 0;

                while (step > tolerance && iteration < maxIterations)
                {
                    iteration++;
                    bool improved = false;

                    double leftX = SafeEvaluate(x - step, y);
                    double rightX = SafeEvaluate(x + step, y);

                    if (leftX < currentValue)
                    {
                        x -= step;
                        currentValue = leftX;
                        improved = true;
                    }

                    if (rightX < currentValue)
                    {
                        x += step;
                        currentValue = rightX;
                        improved = true;
                    }

                    double leftY = SafeEvaluate(x, y - step);
                    double rightY = SafeEvaluate(x, y + step);

                    if (leftY < currentValue)
                    {
                        y -= step;
                        currentValue = leftY;
                        improved = true;
                    }

                    if (rightY < currentValue)
                    {
                        y += step;
                        currentValue = rightY;
                        improved = true;
                    }

                    if (!improved)
                    {
                        step /= 2.0;
                    }
                }

                minimumX = x;
                minimumY = y;
                minimumZ = SafeEvaluate(x, y);

                ResultText.Text =
                    "Найденный минимум:\n\n" +
                    "X = " + x.ToString("F6") + "\n" +
                    "Y = " + y.ToString("F6") + "\n" +
                    "Z = " + minimumZ.ToString("F6") + "\n\n" +
                    "Итераций: " + iteration + "\n" +
                    "Итоговый шаг: " + step.ToString("G6");

                StatusText.Text = step <= tolerance
                    ? "Расчёт завершён."
                    : "Достигнут лимит итераций.";

                DrawGraph();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private double ParseNumber(string text)
        {
            double value;

            text = text.Trim().Replace(',', '.');

            if (!double.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value))
            {
                throw new Exception("Проверь правильность введённых чисел.");
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new Exception("Число должно быть конечным.");

            return value;
        }

        private double SafeEvaluate(double x, double y)
        {
            double value = function(x, y);

            if (double.IsNaN(value) || double.IsInfinity(value))
                return double.PositiveInfinity;

            return value;
        }

        private void DrawGraph()
        {
            if (function == null)
                throw new Exception("Введите функцию.");

            GraphViewport.Children.Clear();
            GraphViewport.Children.Add(new DefaultLights());

            int count = GraphSteps + 1;

            Point3D[,] points = new Point3D[count, count];
            bool[,] valid = new bool[count, count];

            double zMin = double.PositiveInfinity;
            double zMax = double.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                double x = GraphMin +
                    (GraphMax - GraphMin) * i / GraphSteps;

                for (int j = 0; j < count; j++)
                {
                    double y = GraphMin +
                        (GraphMax - GraphMin) * j / GraphSteps;

                    double z = SafeEvaluate(x, y);

                    if (double.IsInfinity(z) || double.IsNaN(z))
                        continue;

                    points[i, j] = new Point3D(x, y, z);
                    valid[i, j] = true;

                    zMin = Math.Min(zMin, z);
                    zMax = Math.Max(zMax, z);
                }
            }

            if (double.IsInfinity(zMin))
                throw new Exception("Не удалось построить график функции.");

            double zRange = zMax - zMin;
            double zCenter = (zMax + zMin) / 2.0;

            double zScale = zRange > 0.000001
                ? 10.0 / zRange
                : 1.0;

            MeshGeometry3D mesh = new MeshGeometry3D();

            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (valid[i, j])
                    {
                        Point3D p = points[i, j];

                        mesh.Positions.Add(new Point3D(
                            p.X,
                            p.Y,
                            (p.Z - zCenter) * zScale));
                    }
                    else
                    {
                        mesh.Positions.Add(new Point3D(0, 0, 0));
                    }
                }
            }

            for (int i = 0; i < GraphSteps; i++)
            {
                for (int j = 0; j < GraphSteps; j++)
                {
                    int a = i * count + j;
                    int b = (i + 1) * count + j;
                    int c = i * count + j + 1;
                    int d = (i + 1) * count + j + 1;

                    if (valid[i, j] && valid[i + 1, j] &&
                        valid[i, j + 1])
                    {
                        mesh.TriangleIndices.Add(a);
                        mesh.TriangleIndices.Add(b);
                        mesh.TriangleIndices.Add(c);
                    }

                    if (valid[i + 1, j] && valid[i, j + 1] &&
                        valid[i + 1, j + 1])
                    {
                        mesh.TriangleIndices.Add(b);
                        mesh.TriangleIndices.Add(d);
                        mesh.TriangleIndices.Add(c);
                    }
                }
            }

            if (mesh.TriangleIndices.Count == 0)
                throw new Exception("Не удалось построить поверхность.");

            Vector3D[] normals = new Vector3D[mesh.Positions.Count];

            for (int i = 0; i < mesh.TriangleIndices.Count; i += 3)
            {
                int a = mesh.TriangleIndices[i];
                int b = mesh.TriangleIndices[i + 1];
                int c = mesh.TriangleIndices[i + 2];

                Vector3D normal = Vector3D.CrossProduct(
                    mesh.Positions[b] - mesh.Positions[a],
                    mesh.Positions[c] - mesh.Positions[a]);

                normals[a] += normal;
                normals[b] += normal;
                normals[c] += normal;
            }

            mesh.Normals = new Vector3DCollection();

            foreach (Vector3D normal in normals)
            {
                Vector3D n = normal;

                if (n.Length > 0)
                    n.Normalize();

                mesh.Normals.Add(n);
            }

            GeometryModel3D surface = new GeometryModel3D
            {
                Geometry = mesh,
                Material = new DiffuseMaterial(
                    new SolidColorBrush(Color.FromRgb(235, 109, 123))),
                BackMaterial = new DiffuseMaterial(
                    new SolidColorBrush(Color.FromRgb(235, 109, 123)))
            };

            GraphViewport.Children.Add(
                new ModelVisual3D { Content = surface });

            double bottomZ = (zMin - zCenter) * zScale - 1;
            double topZ = (zMax - zCenter) * zScale + 1;

            AddAxis(
                new Point3D(GraphMin, GraphMin, bottomZ),
                new Point3D(GraphMax, GraphMin, bottomZ),
                Colors.Red,
                "X");

            AddAxis(
                new Point3D(GraphMin, GraphMin, bottomZ),
                new Point3D(GraphMin, GraphMax, bottomZ),
                Colors.Green,
                "Y");

            AddAxis(
                new Point3D(GraphMin, GraphMin, bottomZ),
                new Point3D(GraphMin, GraphMin, topZ),
                Colors.Blue,
                "Z");

            if (!double.IsNaN(minimumZ) &&
                !double.IsInfinity(minimumZ))
            {
                SphereVisual3D marker = new SphereVisual3D
                {
                    Center = new Point3D(
                        minimumX,
                        minimumY,
                        (minimumZ - zCenter) * zScale),
                    Radius = 0.16,
                    Fill = Brushes.DarkRed,
                    ThetaDiv = 20,
                    PhiDiv = 20
                };

                GraphViewport.Children.Add(marker);
            }

            GraphViewport.ZoomExtents();
        }

        private void AddAxis(
            Point3D start,
            Point3D end,
            Color color,
            string label)
        {
            LinesVisual3D axis = new LinesVisual3D
            {
                Points = new Point3DCollection { start, end },
                Color = color,
                Thickness = 3
            };

            GraphViewport.Children.Add(axis);

            TextVisual3D text = new TextVisual3D
            {
                Text = label,
                Position = end,
                Height = 0.5,
                Foreground = new SolidColorBrush(color)
            };

            GraphViewport.Children.Add(text);
        }
    }

    public class ExpressionParser
    {
        private string expression;
        private int position;
        private double xValue;
        private double yValue;

        private ExpressionParser(string expression)
        {
            this.expression = expression
                .Replace(',', '.')
                .Replace(" ", "")
                .ToLowerInvariant();
        }

        public static Func<double, double, double> Compile(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new Exception("Введите функцию.");

            return (x, y) =>
            {
                ExpressionParser parser =
                    new ExpressionParser(expression);

                parser.xValue = x;
                parser.yValue = y;

                double result = parser.ParseExpression();

                if (parser.position != parser.expression.Length)
                    throw new Exception("Ошибка в выражении функции.");

                return result;
            };
        }

        private double ParseExpression()
        {
            double value = ParseTerm();

            while (true)
            {
                if (Match('+'))
                    value += ParseTerm();
                else if (Match('-'))
                    value -= ParseTerm();
                else
                    break;
            }

            return value;
        }

        private double ParseTerm()
        {
            double value = ParsePower();

            while (true)
            {
                if (Match('*'))
                    value *= ParsePower();
                else if (Match('/'))
                    value /= ParsePower();
                else
                    break;
            }

            return value;
        }

        private double ParsePower()
        {
            double value = ParseUnary();

            if (Match('^'))
                value = Math.Pow(value, ParsePower());

            return value;
        }

        private double ParseUnary()
        {
            if (Match('+'))
                return ParseUnary();

            if (Match('-'))
                return -ParseUnary();

            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            if (Match('('))
            {
                double value = ParseExpression();

                if (!Match(')'))
                    throw new Exception("Не хватает закрывающей скобки.");

                return value;
            }

            if (position < expression.Length &&
                (char.IsDigit(expression[position]) ||
                 expression[position] == '.'))
            {
                return ParseNumber();
            }

            string name = ParseName();

            if (name == "x") return xValue;
            if (name == "y") return yValue;
            if (name == "pi") return Math.PI;
            if (name == "e") return Math.E;

            if (!Match('('))
                throw new Exception("Неизвестная переменная или функция: " + name);

            double argument = ParseExpression();

            if (!Match(')'))
                throw new Exception("Не хватает закрывающей скобки.");

            switch (name)
            {
                case "sin": return Math.Sin(argument);
                case "cos": return Math.Cos(argument);
                case "tan": return Math.Tan(argument);
                case "sqrt": return Math.Sqrt(argument);
                case "abs": return Math.Abs(argument);
                case "exp": return Math.Exp(argument);
                case "ln": return Math.Log(argument);
                case "log": return Math.Log10(argument);
                default:
                    throw new Exception("Неизвестная функция: " + name);
            }
        }

        private double ParseNumber()
        {
            int start = position;

            while (position < expression.Length &&
                   (char.IsDigit(expression[position]) ||
                    expression[position] == '.'))
            {
                position++;
            }

            double value;

            if (!double.TryParse(
                expression.Substring(start, position - start),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value))
            {
                throw new Exception("Ошибка числа.");
            }

            return value;
        }

        private string ParseName()
        {
            int start = position;

            while (position < expression.Length &&
                   char.IsLetter(expression[position]))
            {
                position++;
            }

            if (start == position)
                throw new Exception("Ошибка в математическом выражении.");

            return expression.Substring(start, position - start);
        }

        private bool Match(char symbol)
        {
            if (position < expression.Length &&
                expression[position] == symbol)
            {
                position++;
                return true;
            }

            return false;
        }
    }
}
