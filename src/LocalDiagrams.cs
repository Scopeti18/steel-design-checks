using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SteelDesignChecks
{
    // Exaggerated kinematics for the guide. Neither sketch predicts a resistance.
    internal static class LocalDiagrams
    {
        private static readonly Brush Ink = Solid(35,78,105), Steel = Solid(161,195,213),
            Light = Solid(213,229,238), Teal = Solid(8,124,120), Load = Solid(195,86,35),
            Lip = Solid(127,165,186), Mist = Solid(200,235,229);
        private static readonly Pen Edge = Stroke(Ink,1.7), Fine = Stroke(Ink,1.1),
            Accent = Stroke(Teal,2.8), Ghost = Stroke(Solid(117,140,164),1.65,3.4,2.6);
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private static Brush Solid(byte r, byte g, byte b)
        {
            var bsh = new SolidColorBrush(Color.FromRgb(r,g,b));
            bsh.Freeze();
            return bsh;
        }

        private static Pen Stroke(Brush color, double width, params double[] pattern)
        {
            var pen = new Pen(color,width) { LineJoin = PenLineJoin.Round };
            if (pattern.Length > 0) pen.DashStyle = new DashStyle(pattern,0);
            pen.Freeze();
            return pen;
        }

        private static void Label(DrawingContext dc, string value, double x, double y, Brush color, double size = 15)
        {
            var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Face,size,color,1.0);
            dc.DrawText(text,new Point(x-text.Width/2,y-text.Height/2));
        }

        private static void DetailBox(DrawingContext dc, string title, string caption)
        {
            dc.DrawRoundedRectangle(Brushes.White,Stroke(Solid(207,224,234),1),new Rect(497,13,190,314),8,8);
            Label(dc,title,592,39,Ink);
            Label(dc,caption,592,293,Teal,13.5);
        }

        private static void Arrow(DrawingContext dc, Point from, Point to, Brush color, double width)
        {
            Vector v = to-from;
            if (v.Length < 6) return;
            double head = Math.Min(.45*v.Length,3.8*width);
            v.Normalize();
            Vector side = new Vector(-v.Y,v.X)*(.45*head);
            Point p = to-v*head;
            dc.DrawLine(Stroke(color,width),from,p+v*.5);
            var tip = new StreamGeometry();
            using (var g = tip.Open())
            {
                g.BeginFigure(to,true,true);
                g.LineTo(p+side,true,false);
                g.LineTo(p-side,true,false);
            }
            dc.DrawGeometry(color,null,tip);
        }

        // Sample corresponding stations along two boundaries to form a continuous plate.
        private static Geometry Path(Func<double,Point> front, int steps, Func<double,Point> back = null)
        {
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(front(0),back!=null,back!=null);
                for (int i=1; i<=steps; i++) g.LineTo(front((double)i/steps),true,false);
                if (back!=null)
                    for (int i=steps; i>=0; i--) g.LineTo(back((double)i/steps),true,false);
            }
            return shape;
        }

        // A separate cold-formed lipped C, independent of the project's hot-rolled catalog.
        // Walk the mid-line from the upper lip tip to the lower one, one unit per wall.
        // The web is a circular arc of fixed length. Each flange and lip rotates as one
        // about the web corner, preserving the angles between adjacent walls.
        private static Point Channel(double u, double angle)
        {
            const double half = 71, width = 69, lip = 20;
            double r = angle < .000001 ? 0 : half/angle;
            if (u >= 2 && u <= 3)
            {
                double slope = 2*u-5;
                if (r == 0) return new Point(0,half*slope);
                return new Point(r*(Math.Cos(angle)-Math.Cos(angle*slope)),r*Math.Sin(angle*slope));
            }
            double side = u<2 ? -1 : 1;
            double k = u<2 ? 2-u : u-3;
            double y = width*Math.Min(k,1), z = lip*Math.Max(0,k-1);
            double c = Math.Cos(angle), s = Math.Sin(angle);
            return new Point(y*c-z*s,side*((r==0 ? half : r*s)-y*s-z*c));
        }

        private static Point Member(double x, double u, double a)
        {
            Point p = Channel(u,.47*a*Math.Sin(Math.PI*x));
            return new Point(80+295*x+.86*p.X,205-76*x+.44*p.X+p.Y);
        }

        private static Point Cut(double u, double a)
        {
            Point p = Channel(u,.47*a);
            return new Point(558+1.22*p.X,166+1.22*p.Y);
        }

        private static void Distortion(DrawingContext dc, double a, bool original)
        {
            // The near lips occlude parts of the web and lower flange.
            foreach (int i in new[] { 3,2,1,4,0 })
            {
                var strip = Path(x=>Member(x,i,a),56,x=>Member(x,i+1,a));
                dc.DrawGeometry(i==2 ? Steel : i==0 || i==4 ? Lip : Light,Edge,strip);
                if (i==2)
                    foreach (double u in new[] { 2.33,2.67 })
                        dc.DrawGeometry(null,Stroke(Light,1),Path(x=>Member(x,u,a),56));
            }
            foreach (int i in new[] { 1,4 })
            {
                if (original && a>.01) dc.DrawLine(Ghost,Member(0,i,0),Member(1,i,0));
                dc.DrawGeometry(null,Accent,Path(x=>Member(x,i,a),56));
            }
            dc.DrawGeometry(null,Stroke(Ink,3.6),Path(u=>Member(0,5*u,a),5));
            Point fold = Member(.5,1,a);
            dc.DrawLine(Fine,new Point(34,55),new Point(166,55));
            dc.DrawLine(Fine,new Point(166,55),fold);
            dc.DrawEllipse(Teal,Stroke(Brushes.White,1.4),fold,4.6,4.6);
            Label(dc,L.T("Muchie talpă–buză","Kante Flansch–Lippe"),100,40,Ink,14);

            Vector axis = new Vector(1,-76.0/295);
            Arrow(dc,new Point(96,213)-axis*70,new Point(96,213)-axis*19,Load,3.5);
            Arrow(dc,new Point(391,137)+axis*80,new Point(391,137)+axis*37,Load,3.5);
            Label(dc,"N",48,204,Load,17);
            Label(dc,"N",452,103,Load,17);

            DetailBox(dc,L.T("La mijlocul barei","In Stabmitte"),L.T("Rotirea tălpilor","Flanschdrehung"));
            var shape = Path(u=>Cut(5*u,a),100);
            dc.DrawGeometry(null,Stroke(Ink,8),shape);
            dc.DrawGeometry(null,Stroke(Mist,4.5),shape);
            if (original && a>.01) dc.DrawGeometry(null,Ghost,Path(u=>Cut(5*u,0),5));
            foreach (int i in new[] { 1,4 })
            {
                Point p = Cut(i,a);
                if (original && a>.25)
                {
                    Vector v = p-Cut(i,0);
                    v.Normalize();
                    Arrow(dc,Cut(i,0),p-v*5,Teal,2.3);
                }
                dc.DrawEllipse(Teal,Stroke(Brushes.White,1.3),p,5,5);
            }
        }

        // A finite contact length with a horizontal bearing surface and smooth
        // transitions on either side. The web bulge peaks one third down the web.
        private static double Dent(double t)
        {
            double u = Math.Max(0,Math.Min(1,(Math.Abs(t-.5)-.10)/.20));
            return .5+.5*Math.Cos(Math.PI*u);
        }

        private static double Bulge(double u)
        {
            double f = u*(1-u)*(1-u);
            return 729.0/16*f*f;
        }

        // Oblique projection. Both the web bulge and the transverse edges of
        // the flanges project along Depth, out of the plane of the web.
        private static readonly Vector Depth = new Vector(.40,.20);

        private static void Plate(DrawingContext dc, Func<double,Point> surface,
            double far, double near, double thickness, Brush color)
        {
            Vector down = new Vector(0,thickness);
            Func<double,Point> front = t=>surface(t)+Depth*near;
            Func<double,Point> back = t=>surface(t)+Depth*far;
            dc.DrawGeometry(Light,Edge,Path(back,80,front));
            dc.DrawGeometry(Lip,Edge,Path(t=>back(0)+down*t,1,t=>front(0)+down*t));
            dc.DrawGeometry(color,Edge,Path(front,80,t=>front(t)+down));
        }

        private static void Patch(DrawingContext dc, double a, bool original, Section s)
        {
            // Section proportions are bounded to keep the detail legible.
            bool channel = s.Family=="UPN";
            double width = Math.Min(138,Math.Max(72,168*s.B/s.H));
            double tw = Math.Min(15,Math.Max(7,168*s.Tw/s.H));
            double tf = Math.Min(21,Math.Max(10,168*s.Tf/s.H));
            double far = channel ? -tw*.5 : -width*.5, near = far+width;
            const double left = 86, length = 320, top = 94, bottom = 262;
            double padY = top+18*a-15;
            Func<double,double,Point> surface = (t,u) => {
                double local = a*Dent(t);
                double offset = local*Bulge(u)*Math.Pow(Math.Sin(Math.PI*t),6);
                return new Point(left+t*length,top+tf+(168-2*tf)*u+18*local*(1-u))+Depth*(tw*.5+35*offset);
            };
            Plate(dc,t=>new Point(left+t*length,bottom-tf),far,near,tf,Steel);
            dc.DrawGeometry(Lip,Edge,Path(u=>surface(0,u)-Depth*tw,1,u=>surface(0,u)));
            dc.DrawGeometry(Steel,Edge,Path(t=>surface(t,0),80,t=>surface(t,1)));
            var fineMesh = Stroke(Light,1);
            for (int i=1; i<16; i++)
                dc.DrawGeometry(null,fineMesh,Path(u=>surface(i/16.0,u),32));
            for (int i=1; i<7; i++)
                dc.DrawGeometry(null,fineMesh,Path(t=>surface(t,i/7.0),80));
            dc.DrawGeometry(null,Accent,Path(u=>surface(.5,u),40));
            Func<double,Point> face = t=>new Point(left+t*length,top+18*a*Dent(t));
            Plate(dc,face,far,near,tf,Steel);
            if (original && a>.01)
            {
                dc.DrawLine(Ghost,new Point(left+64,top)+Depth*near,new Point(left+length-64,top)+Depth*near);
                dc.DrawLine(Ghost,new Point(246+tw*.2,top+tf+near*.2),surface(.5,1));
            }
            Plate(dc,t=>new Point(214+t*64,padY),far*.8,near*.8,15,Lip);
            Arrow(dc,new Point(246,16),new Point(246,padY-1),Load,3.8);
            Label(dc,"F",266,38,Load,18);
            Label(dc,L.T("Placă de repartizare","Lastverteilplatte"),109,42,Ink,14);
            dc.DrawLine(Fine,new Point(40,57),new Point(178,57));
            dc.DrawLine(Fine,new Point(178,57),new Point(214,padY+7)+Depth*(far*.6+near*.2));
            foreach (double x in new[] { 36.0,456.0 })
            {
                Arrow(dc,new Point(x,212),new Point(x,150),Load,3.2);
                Label(dc,x<246 ? "V₁" : "V₂",x,134,Load,17);
            }
            Label(dc,L.T("Vedere oblică","Schrägansicht"),246,303,Ink);

            // Cross-section under the plate. Retain the web position of the selected
            // shape, with exaggerated thicknesses for legibility at gallery scale.
            DetailBox(dc,L.T("Sub sarcină","Unter der Last"),L.T("Voalare locală","Örtliches Beulen"));
            double x0 = 592-width*.5, web = channel ? x0+tw*.5 : 592;
            double start = top+18*a;
            Func<double,Point> axis = u=>new Point(web+35*a*Bulge(u),start+tf+u*(bottom-start-2*tf));
            var webLine = Path(axis,50);
            dc.DrawGeometry(null,Stroke(Ink,tw+2),webLine);
            dc.DrawGeometry(null,Stroke(Mist,tw-1),webLine);
            dc.DrawGeometry(null,Accent,webLine);
            dc.DrawRectangle(Steel,Edge,new Rect(x0,start,width,tf));
            dc.DrawRectangle(Steel,Edge,new Rect(x0,bottom-tf,width,tf));
            if (original && a>.01)
            {
                dc.DrawRectangle(null,Ghost,new Rect(x0,top,width,tf));
                dc.DrawLine(Ghost,new Point(web,top+tf),new Point(web,bottom-tf));
                if (a>.3) Arrow(dc,new Point(web,axis(1.0/3).Y),axis(1.0/3),Teal,2);
            }
            Arrow(dc,new Point(web,57),new Point(web,start-1),Load,3);
            Label(dc,"F",web+16,67,Load,16);
        }

        internal static void Draw(DrawingContext dc, int index, double amplitude, bool original, Section s)
        {
            double a = Math.Max(0,Math.Min(1,amplitude));
            if (index==0) Distortion(dc,a,original);
            else Patch(dc,a,original,s);
        }
    }
}
