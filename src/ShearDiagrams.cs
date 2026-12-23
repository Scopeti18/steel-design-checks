using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SteelDesignChecks
{
    internal static class ShearDiagrams
    {
        private static readonly Brush Ink = Solid(0x15, 0x33, 0x4C);
        private static readonly Brush Teal = Solid(0x08, 0x7C, 0x78);
        private static readonly Brush Load = Solid(0xC3, 0x56, 0x23);
        private static readonly Brush Steel = Solid(0xA1, 0xC3, 0xD5);
        private static readonly Brush Reference = Solid(0x75, 0x8C, 0xA4);
        private static readonly Brush Mesh = Solid(0xCD, 0xE1, 0xEB);
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private static Brush Solid(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static void Label(DrawingContext dc, double x, double y, string text, double size, Brush color)
        {
            var label = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face,
                size, color, 1.0);
            dc.DrawText(label, new Point(x - label.Width / 2, y - label.Height / 2));
        }

        private static void Symbol(DrawingContext dc, double x, double y, string symbol, string index, Brush color)
        {
            Label(dc, x - 6, y, symbol, 21, color);
            Label(dc, x + 6, y + 6, index, 13, color);
        }

        private static void Arrow(DrawingContext dc, Point start, Point end, Brush brush, double width)
        {
            Vector direction = end - start;
            direction.Normalize();
            Vector side = new Vector(-direction.Y, direction.X) * (1.8 * width);
            Point neck = end - direction * (4.4 * width);
            dc.DrawLine(new Pen(brush, width), start, neck + direction * .5);
            var head = new StreamGeometry();
            using (var g = head.Open())
            {
                g.BeginFigure(end, true, true);
                g.LineTo(neck + side, true, false);
                g.LineTo(neck - side, true, false);
            }
            dc.DrawGeometry(brush, null, head);
        }

        private static Point Polar(Point origin, double radius, double angle)
        {
            return origin + new Vector(radius * Math.Cos(angle), -radius * Math.Sin(angle));
        }

        private static void Arc(DrawingContext dc, Point origin, double r, double from, double to, Pen pen)
        {
            var curve = new StreamGeometry();
            using (var g = curve.Open())
            {
                g.BeginFigure(Polar(origin, r, from), false, false);
                g.ArcTo(Polar(origin, r, to), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, false);
            }
            dc.DrawGeometry(null, pen, curve);
        }

        // The inset gives the transverse direction of the resultant. The
        // material element is a separate close-up, not a shear stress map.
        private static void CrossSection(DrawingContext dc, bool alongY, GuideSection section)
        {
            dc.DrawRoundedRectangle(Brushes.White,new Pen(Mesh,1),new Rect(506,13,181,186),8,8);
            Label(dc,596,34,L.T("Secțiune","Querschnitt"),15,Ink);
            double scale=93/Math.Max(section.Width,section.Height);
            var centre=new Point(596-scale*(section.Left+section.Right)/2,115-scale*(section.Top+section.Bottom)/2);
            var outline=new StreamGeometry { FillRule=FillRule.EvenOdd };
            using(var g=outline.Open())
                foreach(var loop in section.Loops)
                    for(int i=0;i<loop.Length;i++)
                    {
                        var p=centre+new Vector(scale*loop[i].X,scale*loop[i].Y);
                        if(i==0) g.BeginFigure(p,true,true);
                        else g.LineTo(p,true,false);
                    }
            dc.DrawGeometry(Steel,new Pen(Ink,1.5),outline);
            Point tip=alongY?new Point(670,centre.Y):new Point(centre.X,185);
            Arrow(dc,centre,tip,Load,3);
            dc.DrawEllipse(Load,null,centre,3.1,3.1);
            Symbol(dc,alongY?659:centre.X+25,alongY?centre.Y-20:177,"V",alongY?"y":"z",Load);
        }

        internal static void Draw(DrawingContext dc, bool alongY, double amplitude, bool original, GuideSection section)
        {
            CrossSection(dc,alongY,section);
            const double x = 247, top = 95, length = 174, right = x + length, bottom = top + length;
            string q = alongY ? "y" : "z";
            double delta = 54 * Math.Max(0, Math.Min(1, amplitude));
            double slope = delta / length;
            double angle = Math.Atan(slope);
            var corner = new Point(x, bottom);
            var hair = new Pen(Reference, 1.25);
            var fine = new Pen(Ink, 1.45);
            var accent = new Pen(Teal, 2);

            // Local simple shear u_q = x tan(gamma). Each material line stays straight,
            // the left edge is the displacement datum, and the area is unchanged.
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(corner, true, true);
                g.LineTo(new Point(x, top), true, false);
                g.LineTo(new Point(right, top - delta), true, false);
                g.LineTo(new Point(right, bottom - delta), true, false);
            }
            dc.DrawGeometry(Steel, null, shape);
            var mesh = new Pen(Mesh, 1);
            for (int i = 1; i < 4; i++)
            {
                double a = length * i / 4;
                dc.DrawLine(mesh, new Point(x, top + a), new Point(right, top + a - delta));
                dc.DrawLine(mesh, new Point(x + a, top - a * slope), new Point(x + a, bottom - a * slope));
            }
            if (original)
            {
                var outline = new Pen(Reference, 1.6) { DashStyle = new DashStyle(new[] { 4.0, 3.0 }, 0) };
                dc.DrawRectangle(null, outline, new Rect(x, top, length, length));
            }
            dc.DrawGeometry(null, new Pen(Teal, 2.6), shape);

            // Positive complementary shear: on the +x face towards +q, on the +q
            // face towards +x. The four equal arrows are in equilibrium at zero strain.
            double mid = (top + bottom) / 2;
            Arrow(dc, new Point(x - 21, mid - 45), new Point(x - 21, mid + 45), Load, 3);
            Arrow(dc, new Point(right + 21, mid - delta + 45), new Point(right + 21, mid - delta - 45), Load, 3);
            Symbol(dc, x - 48, mid, "τ", "x" + q, Load);
            Symbol(dc, right + 48, mid - delta, "τ", "x" + q, Load);
            double above = top - 23 - 42 * slope;
            double below = bottom + 16 + 102 * slope;
            Arrow(dc, new Point(x + 42, above), new Point(x + 132, above - 90 * slope), Load, 3);
            Arrow(dc, new Point(x + 132, below - 90 * slope), new Point(x + 42, below), Load, 3);
            Symbol(dc, x + 17, above - 2, "τ", q + "x", Load);
            Symbol(dc, x + 157, below - 90 * slope - 1, "τ", q + "x", Load);

            Arc(dc, corner, 38, angle, Math.PI / 2, fine);
            Point label = Polar(corner, 77, (angle + Math.PI / 2) / 2);
            dc.DrawRoundedRectangle(Steel, null, new Rect(label.X - 28, label.Y - 10, 56, 20), 4, 4);
            Label(dc, label.X, label.Y, delta > .01 ? "90° − γ" : "90°", 15, Ink);
            if (delta > .01)
            {
                if (!original) dc.DrawLine(hair, corner, new Point(x + 84, bottom));
                Arc(dc, corner, 73, 0, angle, accent);
                Point target = Polar(corner, 73, angle / 2);
                dc.DrawLine(new Pen(Teal, 1.3), target, new Point(x + 31, bottom + 16));
                Label(dc, x + 23, bottom + 20, "γ", 20, Teal);
            }

            // Relative displacement of the +x face, measured from its original level.
            double guide = right + 76;
            foreach (double y in new[] { bottom, bottom - delta })
            {
                dc.DrawLine(hair, new Point(right + 6, y), new Point(guide + 8, y));
                dc.DrawLine(fine, new Point(guide - 3, y + 3), new Point(guide + 3, y - 3));
            }
            dc.DrawLine(fine, new Point(guide, bottom + 5), new Point(guide, bottom - delta - 5));
            double center = bottom - delta / 2;
            Symbol(dc, guide + 28, center - 1, "Δ", q, Ink);
            Label(dc, guide + 82, center + 22, L.T("Deplasare relativă", "Relativverschiebung"), 14, Ink);

            // Local right-handed drawing plane, positive transverse direction up.
            Arrow(dc, new Point(73, 260), new Point(137, 260), Ink, 2);
            Arrow(dc, new Point(73, 260), new Point(73, 196), Ink, 2);
            Label(dc, 149, 258, "x", 17, Ink);
            Label(dc, 73, 182, q, 17, Ink);
        }
    }
}
