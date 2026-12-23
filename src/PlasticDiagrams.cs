using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SteelDesignChecks
{
    // Reuse the drawing primitives for toe radii, tapered UPN flanges and rolled roots.
    internal static partial class Drawings
    {
        internal static Geometry PlasticContour(Section s, Rect box, double scale)
        {
            if (s.Flat) return new RectangleGeometry(box);
            if (s.OpenAsymmetric) return OpenProfile(s, box, scale);
            double tw = s.Tw * scale, r = s.R * scale;
            if (s.Tube)
            {
                var inner = Rect.Inflate(box, -tw, -tw);
                var path = new GeometryGroup { FillRule = FillRule.EvenOdd };
                if (s.Family == "ROR")
                {
                    path.Children.Add(new EllipseGeometry(box));
                    path.Children.Add(new EllipseGeometry(inner));
                }
                else
                {
                    path.Children.Add(new RectangleGeometry(box, r, r));
                    path.Children.Add(new RectangleGeometry(inner, tw, tw));
                }
                return path;
            }

            double tf = s.Tf * scale;
            // Keep extremely slender custom welded sections legible in a small view.
            if (s.Welded)
            {
                tw = Math.Min(box.Width - 4, Math.Max(box.Width * s.Tw / s.B, 4));
                tf = Math.Min((box.Height - 4) / 2, Math.Max(box.Height * s.Tf / s.H, 4));
            }
            double left = box.Left, right = box.Right, x = (left + right) / 2;
            double a = x - tw / 2, b = x + tw / 2;
            double y = box.Top + tf, z = box.Bottom - tf;
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(box.TopLeft, true, true);
                g.LineTo(box.TopRight, true, false);
                g.LineTo(new Point(right, y), true, false);
                Corner(g, new Point(right, y), new Point(b, y), new Point(b, z), r);
                Corner(g, new Point(b, y), new Point(b, z), new Point(right, z), r);
                g.LineTo(new Point(right, z), true, false);
                g.LineTo(box.BottomRight, true, false);
                g.LineTo(box.BottomLeft, true, false);
                g.LineTo(new Point(left, z), true, false);
                Corner(g, new Point(left, z), new Point(a, z), new Point(a, y), r);
                Corner(g, new Point(a, z), new Point(a, y), new Point(left, y), r);
                g.LineTo(new Point(left, y), true, false);
            }
            return shape;
        }
    }

    internal static class PlasticDiagrams
    {
        private static readonly Brush Ink = Paint(0x15, 0x33, 0x4C);
        private static readonly Brush Teal = Paint(0x08, 0x7C, 0x78);
        private static readonly Brush Force = Paint(0xC3, 0x56, 0x23);
        private static readonly Brush Yield = Paint(0xBA, 0x3B, 0x28);
        private static readonly Brush Steel = Paint(0xA1, 0xC3, 0xD5);
        private static readonly Brush ElasticFill = Paint(0xC9, 0xED, 0xE7);
        private static readonly Brush PlasticFill = Paint(0xF6, 0xD2, 0xCB);
        private static readonly Brush Slate = Paint(0x75, 0x8C, 0xA4);
        private static readonly Brush Muted = Paint(0x52, 0x6D, 0x82);
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private static Brush Paint(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Pen Dash(double thickness = 1.5)
        {
            return new Pen(Slate, thickness) { DashStyle = new DashStyle(new[] { 4.0, 3.0 }, 0) };
        }

        private static void Label(DrawingContext dc, double x, double y, string text, Brush color, double size = 15)
        {
            var label = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Face, size, color, 1.0);
            dc.DrawText(label, new Point(x - label.Width / 2, y - label.Height / 2));
        }

        private static void Line(DrawingContext dc, double x1, double y1, double x2, double y2, Brush color, double width = 1.4)
        {
            dc.DrawLine(new Pen(color, width), new Point(x1, y1), new Point(x2, y2));
        }

        private static void Triangle(DrawingContext dc, Brush fill, Point a, Point b, Point c)
        {
            var area = new StreamGeometry();
            using (var g = area.Open())
            {
                g.BeginFigure(a, true, true);
                g.LineTo(b, true, false);
                g.LineTo(c, true, false);
            }
            dc.DrawGeometry(fill, null, area);
        }

        private static void Arrow(DrawingContext dc, double x1, double y1, double x2, double y2, Brush color, double width = 3)
        {
            Point a = new Point(x1, y1), b = new Point(x2, y2);
            Vector d = b - a;
            if (d.Length < 1) return;
            d.Normalize();
            Point neck = b - d * (width * 4);
            Vector side = new Vector(-d.Y, d.X) * (width * 1.7);
            dc.DrawLine(new Pen(color, width), a, neck + d);
            Triangle(dc, color, b, neck - side, neck + side);
        }

        internal static void Draw(DrawingContext dc, int index, double amplitude, bool original, Section s)
        {
            double a = Math.Max(0, Math.Min(1, amplitude));
            if (index == 0) SectionStress(dc, s, a, original);
            else if (index == 1) Hinge(dc, a, original);
            else if (index == 2) Sway(dc, a, original);
        }

        // Plane sections, ideal elastic-perfectly plastic steel, pure bending. The slider
        // runs through first yield, a shrinking elastic core and the limiting stress block.
        private static void SectionStress(DrawingContext dc, Section s, double a, bool original)
        {
            if (s == null) s = Section.Catalog["IPE 200"];
            const double x = 168, y = 170, axis = 488, half = 103, limit = 99;
            bool angle = s.Family == "LNP";
            double scale = angle ? Math.Sqrt(2) * half / s.H : Math.Min(2 * half / s.H, 214 / s.B);
            double w = s.B * scale, h = s.H * scale;
            bool enlarged = (s.Flat && h < 46) || (s.Welded && (h < 46 || w < 28 ||
                Math.Min(s.Tf, s.Tw) * scale < 4 || (s.B - s.Tw) * scale < 4 || (s.H - 2 * s.Tf) * scale < 4));
            if (enlarged) { h = Math.Max(46, h); w = Math.Max(28, w); }
            var box = new Rect(x - w / 2, y - h / 2, w, h);
            if (angle) box = new Rect(0, -h, w, h);
            var shape = Drawings.PlasticContour(s, box, scale);
            // The equal angle has no horizontal principal axis in its usual orientation.
            // Align the bisector u with the neutral axis, preserving equal stress resultants.
            if (angle)
            {
                var m = Matrix.Identity;
                m.Rotate(45);
                m.Translate(x - half * (1 + s.Tw / s.H) / 2, y);
                shape.Transform = new MatrixTransform(m);
            }
            Rect bounds = shape.Bounds;
            double depth = bounds.Height / 2;
            double peak = Math.Min(1, a / .32);
            double core = Math.Max(0, Math.Min(1, (.96 - a) / .56));
            dc.DrawGeometry(Steel, null, shape);
            if (core < 1)
            {
                dc.PushClip(shape);
                for (int side = -1; side <= 1; side += 2)
                {
                    double edge = y + side * depth, front = y + side * core * depth;
                    dc.DrawRectangle(Yield, null, new Rect(new Point(bounds.Left, edge), new Point(bounds.Right, front)));
                }
                dc.Pop();
            }
            dc.DrawGeometry(null, new Pen(Ink, 1.5) { LineJoin = PenLineJoin.Round }, shape);
            string u = angle ? "u" : "y";
            dc.DrawLine(new Pen(Ink, 1.3) { DashStyle = DashStyles.DashDot },
                new Point(bounds.Left - 19, y), new Point(bounds.Right + 19, y));
            Label(dc, bounds.Left - 31, y - 2, u, Ink, 17);
            Label(dc, bounds.Right + 31, y - 2, u, Ink, 17);
            Label(dc, x, 31, s.Display, Ink, 16);
            if (enlarged) Label(dc, x, depth > 85 ? 51 : y + depth + 22, L.T("Schemă fără scară", "Nicht massstäblich"), Muted, 13);

            // Coordinate σx is negative in compression (top) and positive in tension.
            Point zero = new Point(axis, y);
            foreach (int k in new[] { -1, 1 })
            {
                double edge = y + k * half, front = y + k * half * core;
                double sx = axis + k * limit * peak;
                Line(dc, bounds.Right + 5, y + k * depth, axis - limit - 12, edge, Slate, 1);
                Line(dc, axis - limit - 12, edge, axis + limit + 12, edge, Slate, 1);
                if (peak > 0)
                {
                    Triangle(dc, ElasticFill, zero, new Point(axis, front), new Point(sx, front));
                    if (core < 1)
                    {
                        dc.DrawRectangle(PlasticFill, null, new Rect(new Point(axis, front), new Point(sx, edge)));
                        Line(dc, sx, front, sx, edge, Yield, 3.2);
                        Line(dc, axis, front, sx, front, Yield, 1);
                    }
                    Line(dc, axis, edge, sx, edge, core < 1 ? Yield : Teal, 2);
                    if (core > 0) Line(dc, axis, y, sx, front, Teal, 2.8);
                }
                Line(dc, axis + k * limit, y - 4, axis + k * limit, y + 4, Ink);
                Label(dc, axis + k * limit, y - k * 18, k < 0 ? "−fᵧ" : "+fᵧ", Ink, 16);
            }
            if (original)
                dc.DrawLine(Dash(1.75), new Point(axis - limit, y - half), new Point(axis + limit, y + half));
            Line(dc, axis, y - half - 8, axis, y + half + 8, Ink, 1.5);
            Arrow(dc, axis - limit - 20, y, 641, y, Ink, 1.7);
            Label(dc, 662, y - 1, "σₓ", Ink, 18);
            Label(dc, axis - limit / 2, 35, L.T("Compresiune", "Druck"), Ink);
            Label(dc, axis + limit / 2, 304, L.T("Întindere", "Zug"), Ink);
            string stage = a == 0 ? "M = 0" : peak < 1 ? L.T("Elastic", "Elastisch") :
                core == 1 ? L.T("Prima curgere", "Fliessbeginn") :
                core > 0 ? L.T("Elastoplastic", "Elastoplastisch") : L.T("Plastic · M = Mₚₗ", "Vollplastisch · M = Mₚₗ");
            Label(dc, x, 306, stage, core < 1 ? Yield : Teal, 16);
        }

        private static void Foot(DrawingContext dc, double x, double y, double half)
        {
            Line(dc, x - half, y, x + half, y, Ink, 2.3);
            for (double dx = -half + 7; dx <= half; dx += 8)
                Line(dc, x + dx, y + 1, x + dx - 7, y + 8, Muted, 1.25);
        }

        private static void Support(DrawingContext dc, double x, double y, bool roller)
        {
            var top = new Point(x, y);
            Triangle(dc, Ink, top, new Point(x - 15, y + 22), new Point(x + 15, y + 22));
            Triangle(dc, Brushes.White, new Point(x, y + 3), new Point(x - 11, y + 20), new Point(x + 11, y + 20));
            dc.DrawEllipse(Brushes.White, new Pen(Ink, 2), top, 3.5, 3.5);
            if (roller)
                foreach (int side in new[] { -1, 1 })
                    dc.DrawEllipse(Brushes.White, new Pen(Ink, 1.5), new Point(x + side * 7, y + 26), 3.3, 3.3);
            Foot(dc, x, y + (roller ? 30 : 22), 23);
        }

        private static void Member(DrawingContext dc, Geometry path)
        {
            dc.DrawGeometry(null, new Pen(Teal, 16) { LineJoin = PenLineJoin.Round }, path);
            dc.DrawGeometry(null, new Pen(Steel, 12) { LineJoin = PenLineJoin.Round }, path);
        }

        // Centre-loaded simply supported beam. Superpose a mechanism displacement
        // on the elastic deflection once FL/4 = Mpl. Further rotation leaves M fixed.
        private static void Hinge(DrawingContext dc, double a, bool original)
        {
            const double l = 92, r = 608, x = 350, y = 101, baseY = 226;
            double force = Math.Min(1, a / .55), drop = 57 * Math.Max(0, (a - .55) / .45);
            double elastic = 27 * force, middle = y + elastic + drop;
            var beam = new StreamGeometry();
            using (var g = beam.Open())
            {
                g.BeginFigure(new Point(l, y), false, false);
                g.BezierTo(new Point(178, y + elastic / 2 + drop / 3),
                    new Point(264, middle - drop / 3), new Point(x, middle), true, false);
                g.BezierTo(new Point(436, middle - drop / 3),
                    new Point(522, y + elastic / 2 + drop / 3), new Point(r, y), true, false);
            }
            if (original) dc.DrawRectangle(null, Dash(), new Rect(l, y - 8, r - l, 16));
            Member(dc, beam);
            Support(dc, l, y + 8, false);
            Support(dc, r, y + 8, true);
            if (force > 0)
            {
                double tail = middle - 38 - 41 * force;
                Arrow(dc, x, tail, x, middle - 13, Force, 3.4);
                Label(dc, x + 18, tail + 9, "F", Force, 18);
            }
            else Label(dc, x, middle - 40, "F = 0", Force, 17);
            if (force == 1)
            {
                dc.DrawEllipse(Yield, new Pen(Brushes.White, 2), new Point(x, middle), 11, 11);
                Line(dc, 216, 54, x - 8, middle - 10, Yield);
                Line(dc, 86, 54, 216, 54, Yield);
                Label(dc, 151, 39, L.T("Articulație plastică", "Fliessgelenk"), Yield);
                if (drop > 2)
                {
                    double dy = drop / (x - l);
                    double h = 89 * dy, px = x + 89;
                    // The angle between the extrapolated left and right tangents.
                    Line(dc, x + 10, middle + 10 * dy, px + 5, middle + 94 * dy, Muted);
                    Line(dc, x + 10, middle - 10 * dy, px + 5, middle - 94 * dy, Muted);
                    var arc = new StreamGeometry();
                    using (var g = arc.Open())
                    {
                        double radius = Math.Sqrt(89 * 89 + h * h);
                        g.BeginFigure(new Point(px, middle - h), false, false);
                        g.ArcTo(new Point(px, middle + h), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
                    }
                    dc.DrawGeometry(null, new Pen(Yield, 2.2), arc);
                    Label(dc, 471, middle + 12, "θₚₗ", Yield, 18);
                }
            }
            double peak = baseY + 56 * force;
            Triangle(dc, ElasticFill, new Point(l, baseY), new Point(x, peak), new Point(r, baseY));
            Line(dc, l, baseY, x, peak, Teal, 2.6);
            Line(dc, x, peak, r, baseY, Teal, 2.6);
            Line(dc, l, baseY, r, baseY, Ink, 1.5);
            Label(dc, 65, baseY, "M", Ink, 18);
            if (force == 1) dc.DrawEllipse(Yield, null, new Point(x, peak), 4.2, 4.2);
            Label(dc, x, 308, force == 1 ? "Mₘₐₓ = F · L / 4 = Mₚₗ" : "Mₘₐₓ = F · L / 4", force == 1 ? Yield : Ink, 17);
        }

        private static void Tick(DrawingContext dc, double x, double y)
        {
            Line(dc, x - 3.5, y + 3.5, x + 3.5, y - 3.5, Ink);
        }

        // One storey under H and two gravity loads P/2. The additional overturning
        // moment refers to the whole storey, not to either individual column base.
        private static void Sway(DrawingContext dc, double a, bool original)
        {
            const double l = 136, r = 352, top = 103, ground = 286;
            double delta = 85 * a;
            var frame = new StreamGeometry();
            using (var g = frame.Open())
            {
                g.BeginFigure(new Point(l, ground), false, false);
                g.BezierTo(new Point(l, 225), new Point(l + delta, 164), new Point(l + delta, top), true, false);
                g.LineTo(new Point(r + delta, top), true, false);
                g.BezierTo(new Point(r + delta, 164), new Point(r, 225), new Point(r, ground), true, false);
            }
            if (original)
            {
                dc.DrawLine(Dash(), new Point(l, ground), new Point(l, top));
                dc.DrawLine(Dash(), new Point(l, top), new Point(r, top));
                dc.DrawLine(Dash(), new Point(r, top), new Point(r, ground));
            }
            Member(dc, frame);
            foreach (double x in new[] { l, r })
            {
                Foot(dc, x, ground, 29);
                Arrow(dc, x + delta, 28, x + delta, top - 11, Force, 3.3);
                Label(dc, x + delta + 25, 39, "P/2", Force, 16);
            }
            Arrow(dc, l + delta - 74, top, l + delta - 12, top, Force, 3.3);
            Label(dc, l + delta - 62, top - 18, "H", Force, 17);
            Line(dc, 44, top - 5, 44, ground + 5, Muted);
            Line(dc, 39, top, 54, top, Slate);
            Line(dc, 39, ground, l - 36, ground, Slate);
            Tick(dc, 44, top);
            Tick(dc, 44, ground);
            Label(dc, 27, (top + ground) / 2, "h", Ink, 17);
            if (delta > 0)
            {
                Line(dc, r, 45, r, top - 12, Muted);
                Line(dc, r - 7, 60, r + delta + 7, 60, Ink);
                Tick(dc, r, 60);
                Tick(dc, r + delta, 60);
                Label(dc, delta < 26 ? r - 14 : r + delta / 2, 40, "Δ", Ink, 17);
            }
            else Label(dc, r - 40, 43, "Δ = 0", Ink, 16);

            // Clockwise moment of the displaced vertical resultant about its datum.
            const double cx = 568;
            if (delta > 0)
            {
                double radius = 12 + 22 * a;
                var arc = new StreamGeometry();
                using (var g = arc.Open())
                {
                    g.BeginFigure(new Point(cx - radius, 91), false, false);
                    g.ArcTo(new Point(cx + radius, 91), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, new Pen(Teal, 3), arc);
                Triangle(dc, Teal, new Point(cx + radius - 1, 102), new Point(cx + radius - 6, 89), new Point(cx + radius + 6, 90));
            }
            Label(dc, cx, 130, L.T("Moment suplimentar", "Zusatzmoment"), Ink, 15);
            Label(dc, cx, 164, delta == 0 ? "ΔM = 0" : "ΔM = P · Δ", Teal, 21);
            Line(dc, cx - 87, 196, cx + 87, 196, Slate, 1);
            Label(dc, cx, 225, L.T("Moment total la bază", "Gesamtes Kippmoment"), Ink, 15);
            Label(dc, cx, 255, "M = H · h + P · Δ", Ink, 18);
        }
    }
}
