using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SteelDesignChecks
{
    internal static class StiffenerDrawing
    {
        internal static FrameworkElement Draw(Project p)
        {
            Section s = p.Shape();
            var r = p.Rib;
            if (s == null || !s.IShape || r == null || !(s.H > 2*s.Tf && s.B > s.Tw &&
                s.Tw > 0 && s.Tf > 0 && r.Width > r.Cut && r.Cut >= 0 &&
                2*r.Cut < s.H-2*s.Tf && r.Thickness > 0 && r.Throat >= 0) ||
                Double.IsInfinity(s.H+s.B+r.Width+r.Thickness+r.Throat))
                return new TextBlock {
                    Text = L.T("Verifică profilul și dimensiunile rigidizării.",
                        "Profil und Abmessungen der Steife prüfen."),
                    TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center, Foreground = Ink
                };
            var view = new Sheet(s,p);
            return new Viewbox { Stretch = Stretch.Uniform, Child = view };
        }

        private static SolidColorBrush Paint(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r,g,b));
            brush.Freeze();
            return brush;
        }

        private static readonly Brush Ink = Paint(0x23,0x4E,0x69);
        private static readonly Brush Steel = Paint(0xA1,0xC3,0xD5);
        private static readonly Brush Surface = Paint(0xD7,0xE7,0xF1);
        private static readonly Brush Shadow = Paint(0x7D,0xA6,0xBC);
        private static readonly Brush Teal = Paint(0x08,0x7C,0x78);
        private static readonly Brush RibFace = Paint(0x66,0xC9,0xBC);
        private static readonly Brush RibSide = Paint(0x27,0xA0,0x96);
        private static readonly Brush Force = Paint(0xC3,0x56,0x23);
        private static readonly Pen Edge = new Pen(Ink,1.25) { LineJoin = PenLineJoin.Round };
        private static readonly Pen Fine = new Pen(Ink,.9);
        private static readonly Pen RibEdge = new Pen(Teal,1.25) { LineJoin = PenLineJoin.Round };
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"),
            FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);

        private static void Text(DrawingContext d,string label,Brush colour,double x,double y,
            double size=14,double max=180)
        {
            var t = new FormattedText(label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,Face,size,colour,1);
            if (t.Width > max) t.SetFontSize(size*max/t.Width);
            d.DrawText(t,new Point(x-t.Width/2,y-t.Height/2));
        }

        private static void Panel(DrawingContext d,Brush colour,Pen pen,params Point[] points)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(points[0],true,true);
                for (int i=1;i<points.Length;i++) c.LineTo(points[i],true,false);
            }
            d.DrawGeometry(colour,pen,g);
        }

        // Orthographic cutaway. Local x follows the beam, y spans the flange,
        // and z increases from the loaded flange to the opposite flange.
        private sealed class Sheet : FrameworkElement
        {
            private readonly Section s;
            private readonly double width, thick, cut, throat, leg, force, run, initialYaw;
            private readonly bool both, support;
            private double yaw, tilt=17, oldYaw, oldTilt, cos, sin, scale, depth, vertical;
            private int mirror;
            private Point start;

            internal Sheet(Section section,Project project)
            {
                s=section;
                var r=project.Rib;
                width=r.Width; thick=r.Thickness; cut=r.Cut; throat=r.Throat; leg=throat*Math.Sqrt(2);
                both=r.Both; support=r.Support; force=r.Force;
                run=Math.Max(1.22*s.H,Math.Max(s.B,thick+2*leg+20));
                initialYaw=yaw=both?67:51;
                Width=400; Height=224; ClipToBounds=true;
                ToolTip=L.T("Trage pentru rotire. Dublu clic pentru vederea inițială.",
                    "Zum Drehen ziehen. Doppelklick für die Ausgangsansicht.");
                AutomationProperties.SetName(this,s.Display+" · "+
                    (both?L.T("Două rigidizări","Zwei Steifen"):L.T("O rigidizare","Eine Steife"))+
                    " · "+L.F(width)+" × "+L.F(thick)+" mm");
            }

            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
            {
                start=e.GetPosition(this);
                if (start.X>207) return;
                e.Handled=true;
                if (e.ClickCount==2) { yaw=initialYaw; tilt=17; InvalidateVisual(); return; }
                oldYaw=yaw; oldTilt=tilt;
                CaptureMouse();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                var p=e.GetPosition(this);
                Cursor=IsMouseCaptured ? Cursors.SizeAll : p.X<=207 ? Cursors.Hand : null;
                if (!IsMouseCaptured) return;
                yaw=Math.Max(12,Math.Min(168,oldYaw+(p.X-start.X)*.85));
                tilt=Math.Max(3,Math.Min(44,oldTilt+(support?-1:1)*(p.Y-start.Y)*.42));
                InvalidateVisual();
            }

            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
            {
                if (IsMouseCaptured) { ReleaseMouseCapture(); Cursor=Cursors.Hand; e.Handled=true; }
            }

            private Point P(double x,double y,double z)
            {
                return new Point(103+mirror*scale*(x*cos+y*sin),
                    112+(support?-1:1)*scale*(z*vertical+depth*(y*cos-x*sin)));
            }

            private void BeamPart(DrawingContext d,double half,double z1,double z2)
            {
                double x=run/2;
                Panel(d,Shadow,Edge,P(-x,half,z1),P(x,half,z1),P(x,half,z2),P(-x,half,z2));
                Panel(d,Surface,Edge,P(-x,-half,z1),P(x,-half,z1),P(x,half,z1),P(-x,half,z1));
                Panel(d,Steel,Edge,P(-x,-half,z1),P(-x,half,z1),P(-x,half,z2),P(-x,-half,z2));
            }

            private void Rib(DrawingContext d,int side)
            {
                double y=side*s.Tw/2, tip=y+side*width, inner=y+side*cut;
                double z=s.H/2-s.Tf, x=thick/2;
                // Far and near triangular fillets run along the web, between the snips.
                if (leg>0)
                    Panel(d,Teal,null,P(x+leg,y,-z+cut),P(x,y+side*leg,-z+cut),
                        P(x,y+side*leg,z-cut),P(x+leg,y,z-cut));
                if (side>0)
                    Panel(d,RibSide,RibEdge,P(-x,tip,-z),P(x,tip,-z),P(x,tip,z),P(-x,tip,z));
                Panel(d,RibFace,RibEdge,P(-x,y,-z+cut),P(-x,inner,-z),P(-x,tip,-z),
                    P(-x,tip,z),P(-x,inner,z),P(-x,y,z-cut));
                if (leg>0)
                    Panel(d,Teal,null,P(-x-leg,y,-z+cut),P(-x,y+side*leg,-z+cut),
                        P(-x,y+side*leg,z-cut),P(-x-leg,y,z-cut));
            }

            private void Model(DrawingContext d)
            {
                double t=Math.PI*tilt/180, angle=Math.PI*yaw/180;
                mirror=yaw<=90 ? 1 : -1;
                cos=Math.Abs(Math.Cos(angle)); sin=Math.Sin(angle);
                depth=Math.Sin(t); vertical=Math.Cos(t);
                double envelope=Math.Max(s.B,s.Tw+2*width);
                scale=Math.Min(187/(run*cos+envelope*sin),
                    143/(s.H*vertical+(run*sin+envelope*cos)*depth));
                double z=s.H/2, web=z-s.Tf;
                BeamPart(d,s.B/2,web,z);
                if (both || mirror<0) Rib(d,-1);
                BeamPart(d,s.Tw/2,-web,web);
                if (both || mirror>0) Rib(d,1);
                BeamPart(d,s.B/2,-z,-web);

                Point tip=P(0,0,-z);
                int sy=support?-1:1;
                var from=new Point(103,support?198:26);
                var back=new Point(tip.X,tip.Y-sy*10);
                if (force>0)
                {
                    d.DrawLine(new Pen(Force,3.1),from,back);
                    Panel(d,Force,null,tip,new Point(back.X-5,back.Y),new Point(back.X+5,back.Y));
                }
                Text(d,(support?"R":"F")+" = "+L.F(force)+" kN",Force,103,support?211:13);
                Text(d,L.T("↔  Rotire","↔  Drehen"),Ink,103,support?13:211,13);
            }

            private void CrossSection(DrawingContext d)
            {
                const double x=307, y=112;
                double k=Math.Min(132/s.H,125/Math.Max(s.B,s.Tw+2*width));
                double h=s.H*k/2, b=s.B*k/2, w=s.Tw*k/2, r=s.R*k, tf=s.Tf*k;
                double left=x-b, right=x+b, top=y-h, low=y+h, z1=top+tf, z2=low-tf;
                var shape=new StreamGeometry();
                using (var c=shape.Open())
                {
                    c.BeginFigure(new Point(left,top),true,true);
                    c.LineTo(new Point(right,top),true,false);
                    c.LineTo(new Point(right,z1),true,false);
                    c.LineTo(new Point(x+w+r,z1),true,false);
                    if (r>0) c.ArcTo(new Point(x+w,z1+r),new Size(r,r),0,false,SweepDirection.Counterclockwise,true,true);
                    c.LineTo(new Point(x+w,z2-r),true,false);
                    if (r>0) c.ArcTo(new Point(x+w+r,z2),new Size(r,r),0,false,SweepDirection.Counterclockwise,true,true);
                    c.LineTo(new Point(right,z2),true,false);
                    c.LineTo(new Point(right,low),true,false);
                    c.LineTo(new Point(left,low),true,false);
                    c.LineTo(new Point(left,z2),true,false);
                    c.LineTo(new Point(x-w-r,z2),true,false);
                    if (r>0) c.ArcTo(new Point(x-w,z2-r),new Size(r,r),0,false,SweepDirection.Counterclockwise,true,true);
                    c.LineTo(new Point(x-w,z1+r),true,false);
                    if (r>0) c.ArcTo(new Point(x-w-r,z1),new Size(r,r),0,false,SweepDirection.Counterclockwise,true,true);
                    c.LineTo(new Point(left,z1),true,false);
                }
                d.DrawGeometry(Steel,Edge,shape);
                double snip=cut*k;
                foreach(int side in new[]{-1,1})
                {
                    if (side<0 && !both) continue;
                    double web=x+side*w, edge=web+side*width*k, inner=web+side*snip;
                    Panel(d,RibFace,RibEdge,new Point(web,z1+snip),new Point(inner,z1),
                        new Point(edge,z1),new Point(edge,z2),new Point(inner,z2),new Point(web,z2-snip));
                    if (leg>0)
                        Panel(d,Teal,null,new Point(web,z1+snip),new Point(web+side*leg*k,z1+snip),
                            new Point(web+side*leg*k,z2-snip),new Point(web,z2-snip));
                }

                double start=x+w, end=start+width*k;
                foreach (double e in new[]{start,end})
                {
                    d.DrawLine(Fine,new Point(e,25),new Point(e,top-1));
                    d.DrawLine(Edge,new Point(e-3,34),new Point(e+3,28));
                }
                d.DrawLine(Fine,new Point(start-5,31),new Point(end+5,31));
                Text(d,"bₛ = "+L.F(width)+" mm",Teal,Math.Min(342,(start+end)/2),13,14,110);
                foreach (double z in new[]{z1,z2})
                {
                    d.DrawLine(Fine,new Point(220,z),new Point(left-2,z));
                    d.DrawLine(Edge,new Point(223,z+3),new Point(229,z-3));
                }
                d.DrawLine(Fine,new Point(226,z1-5),new Point(226,z2+5));
                d.PushTransform(new RotateTransform(-90,216,112));
                Text(d,"hₛ = "+L.F(s.H-2*s.Tf)+" mm",Ink,216,112);
                d.Pop();
                Text(d,"tₛ = "+L.F(thick)+"    c = "+L.F(cut)+"    a = "+L.F(throat)+" mm",
                    Ink,301,207,13.5,178);
            }

            protected override void OnRender(DrawingContext d)
            {
                d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,400,224));
                d.DrawLine(new Pen(Steel,.8),new Point(201,10),new Point(201,214));
                Model(d);
                CrossSection(d);
            }
        }
    }
}
