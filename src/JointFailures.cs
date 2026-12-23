using System;
using System.Windows;
using System.Windows.Media;

namespace SteelDesignChecks
{
    internal static partial class JointDiagrams
    {
        private static readonly Brush Critical = Colour(0xBA, 0x3B, 0x28);
        private static readonly Brush Block = Colour(0xA9, 0xD9, 0xD5);
        private static readonly Pen Rupture = Stroke(Critical, 3.6);
        private static readonly Pen MovingEdge = Stroke(Teal, 2.8);
        private static readonly Pen AxisMark = Stroke(Ink, 1, 8, 3, 1, 3);

        internal static void Failure(DrawingContext dc, int index, double amplitude, bool original)
        {
            double a = Math.Max(0, Math.Min(1, amplitude));
            bool ghost = original && a > .001;
            switch (index)
            {
                case 0: Punching(dc, a, ghost); break;
                case 1: Bearing(dc, a, ghost); break;
                case 2: NetSection(dc, a, ghost); break;
                case 3: BlockTearing(dc, a, ghost); break;
                case 4: Prying(dc, a, ghost); break;
                default: throw new ArgumentOutOfRangeException("index");
            }
        }

        private static void VForce(DrawingContext d, double x, double from, double to, string name,
            double offset, double verticalOffset = 0)
        {
            double y = to - Math.Sign(to-from)*13;
            Line(d, Stroke(Force,3.6), x, from, x, y);
            Polygon(d, Force, null, x,to, x-6.5,y, x+6.5,y);
            Text(d, name, x+offset, (from+to)/2+verticalOffset, Force, 18);
        }

        private static void Callout(DrawingContext d, string label, double x, double y, double elbow,
            double end, double level, Brush colour)
        {
            Line(d, Detail, x,y, elbow,level);
            Line(d, Detail, elbow,level, end,level);
            d.DrawEllipse(colour, null, new Point(x,y), 3.2,3.2);
            Text(d,label,(elbow+end)/2,level-14,Ink);
        }

        // Side view, no washer. The annulus below the head follows the bolt.
        // The two cut edges in section are one cylindrical perimeter in plan.
        private static void Punching(DrawingContext d, double a, bool ghost)
        {
            const double top = 131, thickness = 40;
            double y = top + 48*a;
            Text(d, L.T("Secțiune","Schnitt"),216,32,Ink);
            Text(d, L.T("Vedere de sus","Draufsicht"),564,32,Ink);
            Line(d, Stroke(Light,1.5),435,24,435,316);
            Plate(d, new Rect(36,top,128,thickness), Steel, -1);
            Plate(d, new Rect(268,top,128,thickness), Steel, -1);
            Plate(d, new Rect(164,y,28,thickness), Block, -1);
            Plate(d, new Rect(240,y,28,thickness), Block, -1);
            d.DrawRectangle(Metal, Outline, new Rect(193,y,46,79));
            Polygon(d, Steel, Outline, 164,y, 164,y-30, 174,y-39, 258,y-39, 268,y-30, 268,y);
            Polygon(d, Light, Detail, 191,y, 191,y-30, 199,y-39, 233,y-39, 241,y-30, 241,y);
            Line(d,Detail,164,y-30,268,y-30);
            Line(d,AxisMark,216,y-49,216,y+78);
            if (ghost)
            {
                Polygon(d,null,Reference,164,top,164,top-30,174,top-39,258,top-39,268,top-30,268,top);
                d.DrawRectangle(null,Reference,new Rect(193,top,46,79));
                Line(d,Reference,164,top+thickness,268,top+thickness);
            }
            foreach (double x in new[] {164.0,268.0})
            {
                Line(d,MovingEdge,x,y,x,y+thickness);
                Line(d,Rupture,x,top,x,top+thickness);
            }
            VForce(d,73,top,65,"R",18);
            VForce(d,359,top,65,"R",-18);
            VForce(d,216,y+79,316,"F",18);
            Callout(d,L.T("Străpungere","Durchstanzen"),164,152,122,22,242,Critical);

            Plate(d,new Rect(463,66,202,202),Light,0);
            var centre = new Point(564,167);
            d.DrawEllipse(null,Rupture,centre,67,67);
            Polygon(d,Steel,Outline,504,167,534,115,594,115,624,167,594,219,534,219);
            d.DrawEllipse(Metal,Detail,centre,45,45);
            Line(d,AxisMark,485,167,643,167);
            Line(d,AxisMark,564,88,564,246);
            Callout(d,L.T("Perimetru critic","Durchstanzumfang"),520,217.5,485,645,308,Critical);
        }

        // In-plane bearing: the left half of the hole stays put. The loaded
        // right edge and the shank advance together, maintaining contact.
        private static void Bearing(DrawingContext d, double a, bool ghost)
        {
            const double x = 315, y = 170, radius = 57;
            double centre = x+54*a;
            Plate(d,new Rect(130,74,440,192),Steel,0);
            var slot = new Rect(x-radius,y-radius,2*radius+54*a,2*radius);
            d.DrawRoundedRectangle(Brushes.White,Outline,slot,radius,radius);
            d.DrawEllipse(Metal,Outline,new Point(centre+3,y),54,54);
            Line(d,AxisMark,centre+3,103,centre+3,237);
            Line(d,AxisMark,centre-63,y,centre+65,y);
            if (ghost) d.DrawEllipse(null,Reference,new Point(x,y),radius,radius);

            // Pressure marks are normal to the contact arc, not a force scale.
            for (int i=-5;i<=5;i++)
            {
                double angle = i*Math.PI/15, u = Math.Cos(angle), v = Math.Sin(angle);
                double r = radius + (12+27*a)*u;
                Line(d, Stroke(Critical,2),centre+radius*u,y+radius*v,centre+r*u,y+r*v);
            }
            var contact = new StreamGeometry();
            using (var g = contact.Open())
            {
                double h = radius*Math.Sqrt(3)/2;
                g.BeginFigure(new Point(centre+radius/2,y-h),false,false);
                g.ArcTo(new Point(centre+radius/2,y+h),new Size(radius,radius),0,false,
                    SweepDirection.Clockwise,true,true);
            }
            d.DrawGeometry(null,Rupture,contact);
            Arrow(d,Force,130,y,31,4);
            Arrow(d,Force,centre-27,y,centre+35,3.8);
            Text(d,"V",77,148,Force,18);
            Text(d,"V",centre+17,149,Force,18);
            Callout(d,L.T("Presiune pe gaură","Lochleibung"),centre+radius/2,120.64,451,610,47,Critical);
            Callout(d,L.T("Tija șurubului","Schraubenschaft"),centre-18,197,275,133,310,Ink);
            if (a > .08) Arrow(d,Teal,x+66,249,centre+66,2.6);
        }

        private static void Pull(DrawingContext d, double left, double right, string symbol)
        {
            Arrow(d,Force,left,170,24,3.9);
            Arrow(d,Force,right,170,676,3.9);
            Text(d,symbol,64,148,Force,18);
            Text(d,symbol,636,148,Force,18);
        }

        // Two halves of each hole travel with their own side of the fracture.
        // Red marks only the three tensile ligaments, never the empty holes.
        private static void NetSection(DrawingContext d, double a, bool ghost)
        {
            const double r = 24;
            double shift = a*19;
            foreach (int side in new[] {-1,1})
            {
                double x = 350+side*shift;
                var part = new StreamGeometry();
                using (var g = part.Open())
                {
                    g.BeginFigure(new Point(x+side*220,67),true,true);
                    g.LineTo(new Point(x,67),true,false);
                    foreach (double cy in new[] {120.0,220.0})
                    {
                        g.LineTo(new Point(x,cy-r),true,false);
                        g.ArcTo(new Point(x,cy+r),new Size(r,r),0,false,
                            side==1 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,true,true);
                    }
                    g.LineTo(new Point(x,273),true,false);
                    g.LineTo(new Point(x+side*220,273),true,false);
                }
                d.DrawGeometry(Steel,Outline,part);
                Line(d,Rupture,x,67,x,96);
                Line(d,Rupture,x,144,x,196);
                Line(d,Rupture,x,244,x,273);
            }
            if (ghost)
            {
                d.DrawRectangle(null,Reference,new Rect(130,67,440,206));
                foreach (double cy in new[] {120.0,220.0})
                    d.DrawEllipse(null,Reference,new Point(350,cy),r,r);
            }
            Pull(d,130-shift,570+shift,"N");
            Callout(d,L.T("Secțiune netă","Nettoquerschnitt"),350+shift,80,414,559,42,Critical);
            foreach (double cy in new[] {120.0,220.0})
            {
                double x = 237-shift;
                Line(d,Detail,x,cy-r-5,x,cy+r+5);
                foreach (double v in new[]{cy-r,cy+r})
                {
                    Line(d,Detail,x-6,v,350-shift-4,v);
                    Line(d,Outline,x-4,v+4,x+4,v-4);
                }
                Text(d,"d₀",x-17,cy,Ink,16);
            }
            if (a > .08)
            {
                Arrow(d,Teal,338,304,338-48*a,2.8);
                Arrow(d,Teal,362,304,362+48*a,2.8);
            }
        }

        // Exclude circular holes from the intact plate AND from the moving
        // block. Both shear planes run out to the free edge at the right.
        private static void BlockTearing(DrawingContext d, double a, bool ghost)
        {
            double shift = 40*a;
            var group = new RectangleGeometry(new Rect(344,111,211,118));
            var sheet = new RectangleGeometry(new Rect(119,58,436,224));
            var holes = new GeometryGroup();
            foreach (double x in new[] {344.0,453.0})
                foreach (double y in new[] {111.0,229.0})
                    holes.Children.Add(new EllipseGeometry(new Point(x,y),19,19));
            var rest = new CombinedGeometry(GeometryCombineMode.Exclude,sheet,group);
            var moving = new CombinedGeometry(GeometryCombineMode.Exclude,group,holes);
            d.DrawGeometry(Steel,Outline,new CombinedGeometry(GeometryCombineMode.Exclude,rest,holes));
            d.PushTransform(new TranslateTransform(shift,0));
            d.DrawGeometry(Block,Outline,moving);
            Line(d,MovingEdge,344,130,344,210);
            foreach (double y in new[] {111.0,229.0})
            {
                Line(d,MovingEdge,363,y,434,y);
                Line(d,MovingEdge,472,y,555,y);
            }
            d.Pop();
            if (ghost) d.DrawGeometry(null,Reference,moving);
            Line(d,Rupture,344,130,344,210);
            foreach (double y in new[] {111.0,229.0})
            {
                Line(d,Rupture,363,y,434,y);
                Line(d,Rupture,472,y,555,y);
            }
            Pull(d,119,555+shift,"F");
            Callout(d,L.T("Întindere","Zug"),344,170,272,166,170,Critical);
            Callout(d,L.T("Forfecare","Schub"),404,111,460,572,40,Critical);
            Callout(d,L.T("Forfecare","Schub"),511,229,559,661,315,Critical);
            Arrow(d,Teal,419+shift,170,419+shift+75*a,3);
        }

        // Free body of the T-flange. B acts down on the flange, F and the
        // reactions Q act up. The two outer toes stay on the support.
        private static void Prying(DrawingContext d, double a, bool ghost)
        {
            double lift = 43*a, boltLift = 10*a;
            const double top = 194, bottom = 224;
            Plate(d,new Rect(72,bottom,556,39),Light,1);
            var flange = new StreamGeometry();
            using (var g = flange.Open())
            {
                g.BeginFigure(new Point(110,top),true,true);
                g.LineTo(new Point(210,top-boltLift),true,false);
                g.BezierTo(new Point(253,top-boltLift-5*a),new Point(290,top-lift),
                    new Point(330,top-lift),true,true);
                g.LineTo(new Point(330,102-lift),true,false);
                g.LineTo(new Point(370,102-lift),true,false);
                g.LineTo(new Point(370,top-lift),true,false);
                g.BezierTo(new Point(410,top-lift),new Point(447,top-boltLift-5*a),
                    new Point(490,top-boltLift),true,true);
                g.LineTo(new Point(590,top),true,false);
                g.LineTo(new Point(590,bottom),true,false);
                g.LineTo(new Point(490,bottom-boltLift),true,false);
                g.BezierTo(new Point(447,bottom-boltLift-5*a),new Point(410,bottom-lift),
                    new Point(370,bottom-lift),true,true);
                g.LineTo(new Point(330,bottom-lift),true,false);
                g.BezierTo(new Point(290,bottom-lift),new Point(253,bottom-boltLift-5*a),
                    new Point(210,bottom-boltLift),true,true);
                g.LineTo(new Point(110,bottom),true,false);
            }
            d.DrawGeometry(Steel,Outline,flange);
            foreach (int side in new[] {-1,1})
            {
                double x = 350+140*side, toe = 350+240*side, y = top-boltLift;
                d.DrawRectangle(Metal,Outline,new Rect(x-13,y,26,268-y));
                d.DrawRectangle(Light,Outline,new Rect(x-33,y-7,66,7));
                Polygon(d,Light,Outline,x-26,y-7,x-26,y-23,x-19,y-29,x+19,y-29,x+26,y-23,x+26,y-7);
                Line(d,Detail,x-26,y-23,x+26,y-23);
                d.DrawRectangle(Steel,Outline,new Rect(x-26,263,52,21));
                Line(d,Detail,x-13,263,x-13,284);
                Line(d,Detail,x+13,263,x+13,284);
                VForce(d,x,y-98,y-31,"B",19*side);
                VForce(d,toe,310,bottom,"Q",21*side,18);
                Line(d,Rupture,toe-9,bottom,toe+9,bottom);
                // Highlight the flange at the web fillet, without opening a crack.
                Line(d,Rupture,350+20*side,top-lift-12,350+20*side,top-lift);
                Line(d,Rupture,350+20*side,top-lift,350+33*side,top-lift+1.1*a);
            }
            if (ghost) Polygon(d,null,Reference,110,194,330,194,330,102,370,102,370,194,590,194,590,224,110,224);
            Line(d,MovingEdge,330,bottom-lift,370,bottom-lift);
            VForce(d,350,102-lift,19,"F",19);
            if (a > .2) ArrowVerticalLift(d,bottom-2,bottom-lift+3);
        }

        private static void ArrowVerticalLift(DrawingContext d, double from, double to)
        {
            double h = Math.Min(9,(from-to)/2);
            Line(d,Stroke(Teal,2.5),350,from,350,to+h);
            Polygon(d,Teal,null,350,to,350-h/2,to+h,350+h/2,to+h);
        }
    }
}
