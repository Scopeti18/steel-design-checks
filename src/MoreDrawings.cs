using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SteelDesignChecks
{
    internal static partial class Drawings
    {
        private static void SteelPart(Canvas sheet, Geometry section, Brush fill)
        {
            section.Freeze();
            sheet.Children.Add(new Path {
                Data = section, Fill = fill, Stroke = Ink, StrokeThickness = 1.5,
                StrokeLineJoin = PenLineJoin.Round
            });
        }

        private static void WidthDimension(Canvas sheet, string label, double left, double right,
                                           double y, double edge)
        {
            LineTo(sheet, left - 4, y, right + 4, y, Slate);
            foreach (double x in new[] { left, right })
            {
                LineTo(sheet, x, y - 6, x, edge - 3, Slate);
                LineTo(sheet, x - 3, y + 3, x + 3, y - 3, Ink, 1.5);
            }
            Label(sheet, label, (left + right) / 2, y - 13, Ink);
        }

        private static void HeightDimension(Canvas sheet, double h, double right, double top, double bottom, bool flat)
        {
            double dim = right + 30;
            LineTo(sheet, dim, top - 5, dim, bottom + 5, Slate);
            foreach (double y in new[] { top, bottom })
            {
                LineTo(sheet, right + 3, y, dim + 5, y, Slate);
                LineTo(sheet, dim - 3, y + 3, dim + 3, y - 3, Ink, 1.5);
            }
            Label(sheet, (flat ? "t = " : "h = ") + Mm(h), dim + 15, (top + bottom) / 2, Ink, 14, true);
        }

        // Draw the arc tangent to both edges, also for the sloped UPN flanges.
        private static void Corner(StreamGeometryContext g, Point before, Point corner, Point after, double r)
        {
            Vector a = before - corner, b = after - corner;
            a.Normalize();
            b.Normalize();
            double d = r * Math.Sqrt((1 + a * b) / (1 - a * b));
            g.LineTo(corner + a * d, true, false);
            if (r > 0)
                g.ArcTo(corner + b * d, new Size(r, r), 0, false,
                        Vector.CrossProduct(a, b) < 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                        true, true);
        }

        // Horizontal centroid of a single closed contour. Only used to place drawing axes.
        private static double CenterX(Geometry shape)
        {
            PathFigure fig = shape.GetFlattenedPathGeometry(.04, ToleranceType.Absolute).Figures[0];
            Point p = fig.StartPoint;
            double sum = 0, moment = 0;
            Action<Point> edge = delegate(Point q) {
                double cross = p.X * q.Y - q.X * p.Y;
                sum += cross;
                moment += cross * (p.X + q.X);
                p = q;
            };
            foreach (PathSegment segment in fig.Segments)
            {
                var poly = segment as PolyLineSegment;
                if (poly != null) foreach (Point q in poly.Points) edge(q);
                else edge(((LineSegment)segment).Point);
            }
            edge(fig.StartPoint);
            return moment / (3 * sum);
        }

        private static Geometry OpenProfile(Section s, Rect box, double scale)
        {
            double t = s.Tw * scale, r = s.R * scale;
            double x = box.Left + t, l = box.Left, h = box.Top, b = box.Bottom, w = box.Right;
            var path = new StreamGeometry();
            using (var g = path.Open())
            {
                g.BeginFigure(box.TopLeft, true, true);
                if (s.Family == "LNP")
                {
                    var root = new Point(x, b - t);
                    var tip1 = new Point(x, h);
                    var tip2 = new Point(w, b - t);
                    double toe = Math.Min(r / 2, t);
                    Corner(g, box.TopLeft, tip1, root, toe);
                    Corner(g, tip1, root, tip2, r);
                    Corner(g, root, tip2, box.BottomRight, toe);
                }
                else
                {
                    double slope = s.H <= 300 ? .08 : .05;
                    double toe = (s.H <= 300 ? Math.Ceiling(s.R) : s.R) / 2 * scale;
                    double outside = s.Tf * scale - slope * (box.Width - (s.H <= 300 ? 0 : t)) / 2;
                    double inside = outside + slope * (w - x);
                    var p1 = new Point(w, h + outside);
                    var p2 = new Point(x, h + inside);
                    var p3 = new Point(x, b - inside);
                    var p4 = new Point(w, b - outside);
                    g.LineTo(box.TopRight, true, false);
                    Corner(g, box.TopRight, p1, p2, toe);
                    Corner(g, p1, p2, p3, r);
                    Corner(g, p2, p3, p4, r);
                    Corner(g, p3, p4, box.BottomRight, toe);
                }
                g.LineTo(box.BottomRight, true, false);
                g.LineTo(new Point(l, b), true, false);
            }
            return path;
        }

        public static FrameworkElement Shape(Section s)
        {
            string family = s.Family;
            if (family != "PL" && family != "RRW" && family != "ROR" && family != "UPN" && family != "LNP")
                return Profile(s.H, s.B, s.Tw, s.Tf, s.R);

            var sheet = Sheet();
            const double cx = 211, cy = 117;
            bool round = family == "ROR", flat = family == "PL";
            double width = round ? s.H : s.B;
            double scale = Math.Min(156 / s.H, (flat ? 252 : 180) / width);
            var box = new Rect(cx - width * scale / 2, cy - s.H * scale / 2, width * scale, s.H * scale);
            double left = box.Left, right = box.Right, top = box.Top, bottom = box.Bottom;
            double t = s.Tw * scale;
            double axis = cx;
            Geometry outline;
            if (flat)
                outline = new RectangleGeometry(box);
            else if (round || family == "RRW")
            {
                var inner = Rect.Inflate(box, -t, -t);
                var hollow = new GeometryGroup { FillRule = FillRule.EvenOdd };
                if (round)
                {
                    hollow.Children.Add(new EllipseGeometry(box));
                    hollow.Children.Add(new EllipseGeometry(inner));
                }
                else
                {
                    double r = s.R * scale;
                    hollow.Children.Add(new RectangleGeometry(box, r, r));
                    hollow.Children.Add(new RectangleGeometry(inner, t, t));
                }
                outline = hollow;
            }
            else
            {
                outline = OpenProfile(s, box, scale);
                axis = CenterX(outline);
            }
            SteelPart(sheet, outline, Steel);
            if (family == "LNP")
            {
                // u is the symmetry axis. v is normal to it at the centroid.
                double d = 2 * (axis - left);
                LineTo(sheet, left - 12, bottom + 12, right - 8, top + 8, Teal, 1.25, true);
                LineTo(sheet, left - 15, bottom - d - 15, left + d + 15, bottom + 15, Teal, 1.25, true);
                Label(sheet, "u", right - 26, top + 9, Teal, 16);
                Label(sheet, "v", left + d + 27, bottom + 13, Teal, 16);
            }
            else
            {
                LineTo(sheet, left - 22, cy, right + 15, cy, Teal, 1.25, true);
                LineTo(sheet, axis, top - 9, axis, bottom + 18, Teal, 1.25, true);
                Label(sheet, "y", left - 32, cy - 2, Teal, 16);
                Label(sheet, "z", axis + 12, bottom + 12, Teal, 16);
            }

            WidthDimension(sheet, (round ? "Ø " : "b = ") + Mm(width), left, right,
                           flat ? Math.Max(24, top - 32) : 24, round ? cy : top);
            if (!round) HeightDimension(sheet, s.H, right, top, bottom, flat);
            if (family == "UPN")
            {
                Leader(sheet, "tf = " + Mm(s.Tf), 60, 72, cx, top + s.Tf * scale / 2);
                Leader(sheet, "tw = " + Mm(s.Tw), 60, 167, left + t / 2, cy + 22);
            }
            else if (round)
            {
                double d = (box.Width - t) / (2 * Math.Sqrt(2));
                Leader(sheet, "t = " + Mm(s.Tw), 60, 74, cx - d, cy - d);
            }
            else if (!flat)
                Leader(sheet, "t = " + Mm(s.Tw), 60, 74, left + t / 2, cy - 30);
            return Fit(sheet);
        }

        public static FrameworkElement Fillet(double a, double length)
        {
            var sheet = Sheet();
            // Section at left. The throat runs from the root normal to the weld face.
            SteelPart(sheet, new RectangleGeometry(new Rect(15, 151, 154, 25)), Plate);
            SteelPart(sheet, new RectangleGeometry(new Rect(79, 43, 26, 108)), Steel);
            foreach (int side in new[] { -1, 1 })
            {
                double x = 92 + 13 * side;
                sheet.Children.Add(new Polygon {
                    Points = new PointCollection { new Point(x, 151), new Point(x, 111), new Point(x + 40 * side, 151) },
                    Stroke = Ink, Fill = Teal, StrokeThickness = 1.5
                });
                LineTo(sheet, x, 151, x + 20 * side, 131, Brushes.White, 1.6);
            }
            LineTo(sheet, 125, 131, 156, 100, Ink, 1.3);
            LineTo(sheet, 119, 125, 125, 119, Ink, 1.3);
            LineTo(sheet, 125, 119, 131, 125, Ink, 1.3);
            Label(sheet, "a", 162, 93, Teal, 17);
            Label(sheet, "a = " + Mm(a), 92, 198, Ink, 15);

            // Plan at right. The dimension is the length of one of the two equal beads.
            LineTo(sheet, 193, 25, 193, 204, Slate, .6, true);
            SteelPart(sheet, new RectangleGeometry(new Rect(215, 59, 172, 117)), Plate);
            SteelPart(sheet, new RectangleGeometry(new Rect(231, 106, 140, 23)), Steel);
            foreach (double y in new[] { 93.0, 129.0 })
            {
                SteelPart(sheet, new RectangleGeometry(new Rect(231, y, 140, 13)), Teal);
                for (int i = 0; i < 13; ++i)
                    LineTo(sheet, 235 + 10 * i, y + 11, 242 + 10 * i, y + 2, Plate);
            }
            WidthDimension(sheet, "L = " + Mm(length), 231, 371, 38, 93);
            Label(sheet, "2 × L", 301, 198, Ink, 15);
            return Fit(sheet);
        }
    }
}
