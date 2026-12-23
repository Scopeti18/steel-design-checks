using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SteelDesignChecks
{
    // All coordinates are in the gallery's 700 x 340 drawing space.
    internal static partial class JointDiagrams
    {
        private static readonly Brush Ink = Colour(0x23, 0x4E, 0x69);
        private static readonly Brush Steel = Colour(0xA1, 0xC3, 0xD5);
        private static readonly Brush Light = Colour(0xD5, 0xE5, 0xEE);
        private static readonly Brush Metal = Colour(0xEE, 0xF5, 0xF9);
        private static readonly Brush Teal = Colour(0x08, 0x7C, 0x78);
        private static readonly Brush Force = Colour(0xC3, 0x56, 0x23);
        private static readonly Brush Ghost = Colour(0x75, 0x8C, 0xA4);
        private static readonly Brush Hatch = Colour(0x80, 0xA8, 0xBE);
        private static readonly Brush SeamMark = Colour(0xB3, 0xE1, 0xDB);
        private static readonly Pen Outline = Stroke(Ink, 1.8);
        private static readonly Pen Detail = Stroke(Ink, 1.15);
        private static readonly Pen Reference = Stroke(Ghost, 1.55, 4, 3);
        private static readonly Pen Shear = Stroke(Teal, 2.2, 7, 2, 1, 2);
        private static readonly Pen WeldLine = Stroke(SeamMark, 1.6);
        private static readonly Pen SectionLine = Stroke(Hatch, 0.9);
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private static Brush Colour(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Pen Stroke(Brush brush, double width, params double[] pattern)
        {
            var pen = new Pen(brush, width) { LineJoin = PenLineJoin.Round };
            if (pattern.Length != 0) pen.DashStyle = new DashStyle(pattern, 0);
            pen.Freeze();
            return pen;
        }

        private static void Line(DrawingContext d, Pen pen, double x, double y, double x2, double y2)
        {
            d.DrawLine(pen, new Point(x, y), new Point(x2, y2));
        }

        private static void Polygon(DrawingContext d, Brush fill, Pen pen, params double[] xy)
        {
            var shape = new StreamGeometry();
            using (var p = shape.Open())
            {
                p.BeginFigure(new Point(xy[0], xy[1]), true, true);
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(new Point(xy[i], xy[i+1]), true, false);
            }
            shape.Freeze();
            d.DrawGeometry(fill, pen, shape);
        }

        private static void Text(DrawingContext d, string value, double x, double y, Brush brush, double size = 15)
        {
            var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Face, size, brush, 1.0);
            d.DrawText(text, new Point(x - text.Width / 2, y - text.Height / 2));
        }

        private static void Arrow(DrawingContext d, Brush brush, double x, double y, double end, double width)
        {
            double length = Math.Abs(end - x);
            if (length < 3) return;
            double head = Math.Min(width * 3.8, length * 0.45);
            double back = end - Math.Sign(end - x) * head;
            Line(d, Stroke(brush, width), x, y, back, y);
            Polygon(d, brush, null, end, y, back, y-head/2, back, y+head/2);
        }

        private static void Plate(DrawingContext d, Rect r, Brush fill, int hatch)
        {
            d.DrawRectangle(fill, null, r);
            if (hatch != 0)
            {
                d.PushClip(new RectangleGeometry(r));
                for (double x = r.Left-r.Height; x < r.Right+r.Height; x += 13)
                    Line(d, SectionLine, x, r.Top, x+hatch*r.Height, r.Bottom);
                d.Pop();
            }
            d.DrawRectangle(null, Outline, r);
        }

        // Draw a sheared but continuous shank. Its centreline is tangent to
        // the vertical at both washers and has matched tangents at the joint.
        private static void ShankSide(StreamGeometryContext g, double x, double delta, int direction)
        {
            double shift = direction * delta;
            g.BezierTo(new Point(x-shift, 170-30*direction), new Point(x-shift*0.75, 170-17*direction),
                new Point(x, 170), true, true);
            g.BezierTo(new Point(x+shift*0.75, 170+17*direction), new Point(x+shift, 170+30*direction),
                new Point(x+shift, 170+60*direction), true, true);
        }

        private static void Shank(DrawingContext d, double delta)
        {
            var body = new StreamGeometry();
            using (var g = body.Open())
            {
                g.BeginFigure(new Point(324-delta, 110), true, true);
                ShankSide(g, 324, delta, 1);
                g.LineTo(new Point(376+delta, 230), true, false);
                ShankSide(g, 376, delta, -1);
            }
            d.DrawGeometry(Metal, Outline, body);
            var axis = new StreamGeometry();
            using (var g = axis.Open())
            {
                g.BeginFigure(new Point(350-delta, 110), false, false);
                ShankSide(g, 350, delta, 1);
            }
            d.DrawGeometry(null, Stroke(Teal, 3), axis);
        }

        // Side elevation of a hexagonal head or nut, with a plain washer.
        private static void Hex(DrawingContext d, double x, double y, int side, bool ghost)
        {
            double baseY = y + side*10, top = y + side*43, bevel = top - side*7;
            d.DrawRectangle(ghost ? null : Light, ghost ? Reference : Outline,
                new Rect(x-57, Math.Min(y,baseY), 114, 10));
            Polygon(d, ghost ? null : Steel, ghost ? Reference : Outline,
                x-45,baseY, x-45,bevel, x-35,top, x+35,top, x+45,bevel, x+45,baseY);
            if (ghost) return;
            Polygon(d, Light, Detail, x-23,baseY, x-23,bevel, x-16,top, x+16,top, x+23,bevel, x+23,baseY);
            Line(d, Detail, x-45, bevel, x+45, bevel);
        }

        private static void Bolt(DrawingContext d, double a, bool original)
        {
            double u = 15*a;
            var top = new Rect(124-u, 110, 363, 60);
            var bottom = new Rect(213+u, 170, 363, 60);
            Plate(d, top, Steel, -1);
            Plate(d, bottom, Light, 1);
            Shank(d, u);
            Hex(d, 350-u, 110, -1, false);
            Hex(d, 350+u, 230, 1, false);
            Polygon(d, Light, Outline, 324+u,273, 376+u,273, 376+u,284,
                371+u,289, 329+u,289, 324+u,284);
            for (int i = 0; i < 3; i++) Line(d, Detail, 325+u, 277+4*i, 375+u, 274+4*i);

            if (original && u > 0.01)
            {
                d.DrawRectangle(null, Reference, new Rect(124,110,363,60));
                d.DrawRectangle(null, Reference, new Rect(213,170,363,60));
                Hex(d, 350, 110, -1, true);
                Hex(d, 350, 230, 1, true);
                foreach (double x in new[] { 324.0, 350.0, 376.0 })
                    Line(d, Reference, x, 110, x, 230);
                Polygon(d, null, Reference, 324,273, 376,273, 376,284, 371,289, 329,289, 324,284);
            }

            // One shear plane at the interface of the two overlapped plates.
            Line(d, Shear, bottom.Left-14, 170, top.Right+14, 170);
            Line(d, Detail, 405, 170, 518, 75);
            Line(d, Detail, 518, 75, 656, 75);
            d.DrawEllipse(Teal, null, new Point(405,170), 3.8, 3.8);
            Text(d, L.T("Plan de forfecare","Scherfuge"), 587, 61, Ink);
            Line(d, Detail, 350+u*0.86, 199, 201, 272);
            Line(d, Detail, 201, 272, 73, 272);
            d.DrawEllipse(Teal, null, new Point(350+u*0.86,199), 3.8, 3.8);
            Text(d, L.T("Tija șurubului","Schraubenschaft"), 137, 258, Ink);

            Arrow(d, Force, top.Left, 140, 24, 4);
            Arrow(d, Force, bottom.Right, 200, 676, 4);
            Text(d, "V", 65, 118, Force, 19);
            Text(d, "V", 635, 178, Force, 19);
            if (a > 0.1)
            {
                Arrow(d, Teal, 216, 86, 216-54*a, 2.8);
                Arrow(d, Teal, 484, 254, 484+54*a, 2.8);
                Text(d, "u₁", 216+17, 85, Teal, 17);
                Text(d, "u₂", 484-17, 253, Teal, 17);
            }
        }

        // The outer plates travel together. Use mirrored transitions through
        // the two interfaces, keeping the shaft continuous at mid-depth.
        private static void DoubleSide(StreamGeometryContext path, double x, double u, int direction)
        {
            path.LineTo(new Point(x-u,170-60*direction), true, false);
            path.BezierTo(new Point(x-u,170-35*direction), new Point(x+u,170-25*direction),
                new Point(x+u,170), true, true);
            path.BezierTo(new Point(x+u,170+25*direction), new Point(x-u,170+35*direction),
                new Point(x-u,170+60*direction), true, true);
            path.LineTo(new Point(x-u,170+81*direction), true, false);
        }

        private static void DoubleBolt(DrawingContext d, double a, bool original)
        {
            double u = 12*a;
            foreach (double y in new[] {89.0,200.0})
                Plate(d,new Rect(120-u,y,354,51),Steel,-1);
            Plate(d,new Rect(226+u,140,354,60),Light,1);

            var shaft = new StreamGeometry();
            using (var g = shaft.Open())
            {
                g.BeginFigure(new Point(324-u,89),true,true);
                DoubleSide(g,324,u,1);
                g.LineTo(new Point(376-u,251),true,false);
                DoubleSide(g,376,u,-1);
            }
            d.DrawGeometry(Metal,Outline,shaft);
            var axis = new StreamGeometry();
            using (var g = axis.Open())
            {
                g.BeginFigure(new Point(350-u,89),false,false);
                DoubleSide(g,350,u,1);
            }
            d.DrawGeometry(null,Stroke(Teal,3),axis);
            Hex(d,350-u,89,-1,false);
            Hex(d,350-u,251,1,false);
            Polygon(d,Light,Outline,324-u,294,376-u,294,376-u,305,371-u,310,329-u,310,324-u,305);
            for (int i=0;i<3;i++) Line(d,Detail,325-u,298+4*i,375-u,295+4*i);

            if (original && u>.01)
            {
                foreach (double y in new[] {89.0,200.0})
                    d.DrawRectangle(null,Reference,new Rect(120,y,354,51));
                d.DrawRectangle(null,Reference,new Rect(226,140,354,60));
                Hex(d,350,89,-1,true);
                Hex(d,350,251,1,true);
                foreach (double x in new[] {324.0,350.0,376.0}) Line(d,Reference,x,89,x,251);
                Polygon(d,null,Reference,324,294,376,294,376,305,371,310,329,310,324,305);
            }

            foreach (int side in new[] {-1,1})
            {
                double y = 170+side*30, outer = 170+side*55.5, label = 170+side*111;
                Line(d,Shear,212+u,y,488-u,y);
                Line(d,Detail,405,y,510,label);
                Line(d,Detail,510,label,660,label);
                d.DrawEllipse(Teal,null,new Point(405,y),3.8,3.8);
                Text(d,side<0 ? L.T("Plan superior","Obere Scherfuge") : L.T("Plan inferior","Untere Scherfuge"),
                    585,label-14,Ink);
                Arrow(d,Force,120-u,outer,24,3.3);
                Text(d,"V/2",64,outer+side*20,Force,17);
                if (a>.1) Arrow(d,Teal,218,170+side*106,218-50*a,2.8);
            }
            Arrow(d,Force,580+u,170,676,4.2);
            Text(d,"V",635,148,Force,19);
            if (a>.1) Arrow(d,Teal,455,170,455+50*a,2.8);
        }

        private static void Weld(DrawingContext d, double a, bool original)
        {
            // A longitudinal displacement is normal to the cross-section,
            // so only the plan view shows a change in shape.
            Text(d, L.T("Secțiune","Querschnitt"), 116, 37, Ink);
            Text(d, L.T("Vedere de sus","Draufsicht"), 457, 37, Ink);
            Line(d, Stroke(Light, 1.5), 222, 27, 222, 313);
            Plate(d, new Rect(25,212,182,34), Light, 1);
            Plate(d, new Rect(98,91,36,121), Steel, -1);
            foreach (int side in new[] { -1, 1 })
            {
                double x = 116 + side*18;
                Polygon(d, Teal, Outline, x,212, x,172, x+40*side,212);
                Line(d, Stroke(Brushes.White, 2), x,212, x+20*side,192);
            }
            Line(d, Detail, 154,192,186,160);
            Line(d, Detail, 149,187,154,182);
            Line(d, Detail, 154,182,159,187);
            Text(d, "a", 192,150,Teal,19);

            // Equal and opposite displacements of the plates. The two weld
            // faces share the same shear, mirrored across the upright plate.
            double u = 12*a;
            var basePlate = new Rect(303-u, 73, 294, 194);
            var blade = new Rect(328+u, 152, 288, 36);
            Plate(d, basePlate, Light, 0);
            Plate(d, blade, Steel, 0);
            foreach (int side in new[] { -1, 1 })
            {
                double root = 170+18*side, toe = root+40*side;
                Polygon(d, Teal, Outline, 344+u,root, 566+u,root, 566-u,toe, 344-u,toe);
                for (int i = 1; i < 15; i++)
                {
                    double x = 344+14.8*i;
                    Line(d, WeldLine, x+0.875*u,root+side*2.5, x-0.875*u,toe-side*2.5);
                }
            }
            if (original && u > 0.01)
            {
                d.DrawRectangle(null, Reference, new Rect(303,73,294,194));
                d.DrawRectangle(null, Reference, new Rect(328,152,288,36));
                foreach (double y in new[] { 112.0, 188.0 })
                    d.DrawRectangle(null, Reference, new Rect(344,y,222,40));
            }
            Arrow(d, Force, basePlate.Left, 170, 233, 3.5);
            Arrow(d, Force, blade.Right, 170, 683, 3.5);
            Text(d, "F", 260, 149, Force, 19);
            Text(d, "F", 656, 149, Force, 19);
            // Effective length of one seam, between its two toes on the base.
            double left = 344-u, right = 566-u;
            foreach (double x in new[] { left, right })
            {
                Line(d, Detail, x,233, x,308);
                Line(d, Outline, x-5,307, x+5,297);
            }
            Line(d, Detail, left-8,302, right+8,302);
            Text(d, "ℓ", 447-u, 284, Ink, 17);
            Text(d, "eff", 461-u, 289, Ink, 12);
        }

        internal static void Draw(DrawingContext dc, bool weld, double amplitude, bool original, bool doubleShear = false)
        {
            double a = Math.Max(0, Math.Min(1, amplitude));
            if (weld) Weld(dc, a, original);
            else if (doubleShear) DoubleBolt(dc, a, original);
            else Bolt(dc, a, original);
        }
    }
}
