using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SteelDesignChecks
{
    internal static partial class Drawings
    {
        private static readonly Brush Ink = Paint(0x15, 0x33, 0x4c);
        private static readonly Brush Teal = Paint(0x08, 0x7f, 0x80);
        private static readonly Brush Slate = Paint(0x52, 0x6d, 0x82);
        private static readonly Brush Steel = Paint(0xa4, 0xc1, 0xd5);
        private static readonly Brush Plate = Paint(0xde, 0xea, 0xf3);

        private static Brush Paint(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Canvas Sheet()
        {
            return new Canvas { Width = 400, Height = 224 };
        }

        private static Viewbox Fit(Canvas sheet)
        {
            return new Viewbox { Stretch = Stretch.Uniform, Child = sheet };
        }

        private static void LineTo(Canvas sheet, double x1, double y1, double x2, double y2,
                                   Brush color, double width = 1, bool axis = false)
        {
            var line = new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = color, StrokeThickness = width
            };
            if (axis)
                line.StrokeDashArray = new DoubleCollection { 7, 3, 1, 3 };
            sheet.Children.Add(line);
        }

        private static void Label(Canvas sheet, string value, double x, double y, Brush color,
                                  double size = 14, bool vertical = false)
        {
            var label = new TextBlock
            {
                Text = value, Foreground = color, FontFamily = new FontFamily("Segoe UI"),
                FontWeight = FontWeights.SemiBold, FontSize = size
            };
            if (vertical)
            {
                label.RenderTransformOrigin = new Point(.5, .5);
                label.RenderTransform = new RotateTransform(-90);
            }
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, x - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, y - label.DesiredSize.Height / 2);
            sheet.Children.Add(label);
        }

        private static string Mm(double value)
        {
            return L.F(value,"0.####") + " mm";
        }

        private static void Leader(Canvas sheet, string text, double x, double y, double endX, double endY)
        {
            Label(sheet, text, x, y - 12, Slate);
            LineTo(sheet, x - 41, y, x + 41, y, Slate);
            LineTo(sheet, x + 41, y, endX, endY, Slate);
            var dot = new Ellipse { Width = 4, Height = 4, Fill = Ink };
            Canvas.SetLeft(dot, endX - 2);
            Canvas.SetTop(dot, endY - 2);
            sheet.Children.Add(dot);
        }

        public static FrameworkElement Profile(double h, double b, double tw, double tf, double r)
        {
            var sheet = Sheet();
            const double cx = 213, cy = 117;
            double scale = Math.Min(156 / h, 178 / b);
            double left = cx - b * scale / 2, right = cx + b * scale / 2;
            double top = cy - h * scale / 2, bottom = cy + h * scale / 2;
            double wl = cx - tw * scale / 2, wr = cx + tw * scale / 2;
            double upper = top + tf * scale, lower = bottom - tf * scale;
            double rad = r * scale;
            var radius = new Size(rad, rad);
            var contour = new StreamGeometry();
            using (var g = contour.Open())
            {
                g.BeginFigure(new Point(left, top), true, true);
                g.LineTo(new Point(right, top), true, false);
                g.LineTo(new Point(right, upper), true, false);
                g.LineTo(new Point(wr + rad, upper), true, false);
                g.ArcTo(new Point(wr, upper + rad), radius, 0, false, SweepDirection.Counterclockwise, true, true);
                g.LineTo(new Point(wr, lower - rad), true, false);
                g.ArcTo(new Point(wr + rad, lower), radius, 0, false, SweepDirection.Counterclockwise, true, true);
                g.LineTo(new Point(right, lower), true, false);
                g.LineTo(new Point(right, bottom), true, false);
                g.LineTo(new Point(left, bottom), true, false);
                g.LineTo(new Point(left, lower), true, false);
                g.LineTo(new Point(wl - rad, lower), true, false);
                g.ArcTo(new Point(wl, lower - rad), radius, 0, false, SweepDirection.Counterclockwise, true, true);
                g.LineTo(new Point(wl, upper + rad), true, false);
                g.ArcTo(new Point(wl - rad, upper), radius, 0, false, SweepDirection.Counterclockwise, true, true);
                g.LineTo(new Point(left, upper), true, false);
            }
            contour.Freeze();
            sheet.Children.Add(new Path { Data = contour, Fill = Steel, Stroke = Ink, StrokeThickness = 1.6 });

            LineTo(sheet, left - 22, cy, right + 15, cy, Teal, 1.25, true);
            LineTo(sheet, cx, top - 9, cx, bottom + 18, Teal, 1.25, true);
            Label(sheet, "y", left - 32, cy - 2, Teal, 16);
            Label(sheet, "z", cx + 12, bottom + 12, Teal, 16);

            // Horizontal flange width and vertical section depth, with oblique end ticks.
            LineTo(sheet, left - 4, 24, right + 4, 24, Slate);
            foreach (double x in new[] { left, right })
            {
                LineTo(sheet, x, 18, x, top - 3, Slate);
                LineTo(sheet, x - 3, 27, x + 3, 21, Ink, 1.5);
            }
            Label(sheet, "b = " + Mm(b), cx, 11, Ink);
            double dim = right + 30;
            LineTo(sheet, dim, top - 4, dim, bottom + 4, Slate);
            foreach (double y in new[] { top, bottom })
            {
                LineTo(sheet, right + 3, y, dim + 5, y, Slate);
                LineTo(sheet, dim - 3, y + 3, dim + 3, y - 3, Ink, 1.5);
            }
            Label(sheet, "h = " + Mm(h), dim + 15, cy, Ink, 14, true);
            Leader(sheet, "tf = " + Mm(tf), 60, 72, left + 10, (top + upper) / 2);
            Leader(sheet, "tw = " + Mm(tw), 60, 167, wl, cy + 22);
            return Fit(sheet);
        }

        private static void Force(Canvas sheet, int sign)
        {
            int tip = 200 + sign * 183;
            int tail = 200 + sign * 140;
            LineTo(sheet, tail, 98, tip - sign * 7, 98, Teal, 3);
            sheet.Children.Add(new Polygon
            {
                Fill = Teal,
                Points = new PointCollection
                {
                    new Point(tip, 98), new Point(tip - sign * 12, 92),
                    new Point(tip - sign * 12, 104)
                }
            });
            Label(sheet, "V", (tail + tip) / 2.0, 80, Teal, 16);
        }

        private static void BoltHead(Canvas sheet, double x, double y, double radius)
        {
            var ring = new Ellipse
            {
                Width = 2 * radius, Height = 2 * radius, Fill = Brushes.White,
                Stroke = Slate, StrokeThickness = 1.3
            };
            Canvas.SetLeft(ring, x - radius);
            Canvas.SetTop(ring, y - radius);
            sheet.Children.Add(ring);
            var head = new Polygon { Fill = Steel, Stroke = Ink, StrokeThickness = 1.6 };
            for (int i = 0; i < 6; ++i)
            {
                double angle = i * Math.PI / 3;
                head.Points.Add(new Point(x + radius * .77 * Math.Cos(angle), y + radius * .77 * Math.Sin(angle)));
            }
            sheet.Children.Add(head);
            LineTo(sheet, x - 4, y, x + 4, y, Slate);
            LineTo(sheet, x, y - 4, x, y + 4, Slate);
        }

        public static FrameworkElement Bolts(int diameter, int count, bool threaded, int planes)
        {
            var sheet = Sheet();
            var plate = new Rectangle
            {
                Width = 256, Height = 130, RadiusX = 2, RadiusY = 2,
                Fill = Plate, Stroke = Ink, StrokeThickness = 1.6
            };
            Canvas.SetLeft(plate, 72);
            Canvas.SetTop(plate, 33);
            sheet.Children.Add(plate);
            LineTo(sheet, 52, 98, 348, 98, Teal, 1.1, true);
            LineTo(sheet, 200, 20, 200, 176, Teal, 1.1, true);
            Force(sheet, -1);
            Force(sheet, 1);

            // The group is schematic. Pitch, edge distances and plate size are not design inputs.
            int rows = count >= 4 ? 2 : 1;
            int cols = count / rows;
            for (int row = 0; row < rows; ++row)
                for (int col = 0; col < cols; ++col)
                    BoltHead(sheet, 200 + (col - (cols - 1) / 2.0) * 58,
                             98 + (row - (rows - 1) / 2.0) * 60, 10 + diameter * .33);
            string section = threaded ? L.T("filet","Gewinde") : L.T("tijă netedă","Schaft");
            string shear = planes == 1 ? L.T("1 plan de forfecare","1 Scherfuge") : L.T("2 plane de forfecare","2 Scherfugen");
            Label(sheet, "M" + diameter + "   ·   " + shear + "   ·   " + section, 200, 199, Ink, 15);
            return Fit(sheet);
        }
    }
}
