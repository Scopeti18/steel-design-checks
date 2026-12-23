using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace SteelDesignChecks
{
    // The 3D member and its projected annotations share a fixed 700 x 340 sheet.
    internal sealed class GuideScene : FrameworkElement
    {
        private readonly Viewport3D viewport;
        private readonly ModelVisual3D model=new ModelVisual3D();
        private Phenomenon kind;
        private double value;
        private bool original;
        private BeamModel beam,zero;
        private static readonly Brush Ink=Colour(0x15,0x33,0x4C),Teal=Colour(0x08,0x7C,0x78),
            Force=Colour(0xC3,0x56,0x23),Muted=Colour(0x52,0x6D,0x82),Slate=Colour(0x75,0x8C,0xA4);
        private static readonly Pen Ghost=new Pen(Slate,1.65){DashStyle=new DashStyle(new double[]{3.4,2.6},0)};
        private static Brush Colour(byte r,byte g,byte b)
        {
            var brush=new SolidColorBrush(Color.FromRgb(r,g,b)); brush.Freeze();return brush;
        }
        private readonly bool doubleShear;
        internal GuideScene(Grid sheet,bool doubleShear)
        {
            this.doubleShear=doubleShear;
            var graph=new DrawingGroup();
            using(var dc=graph.Open())
            {
                var pen=new Pen(Colour(226,236,243),0.8);
                for(int i=10;i<700;i+=20) dc.DrawLine(pen,new Point(i,0),new Point(i,340));
                for(int j=10;j<340;j+=20) dc.DrawLine(pen,new Point(0,j),new Point(700,j));
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,700,340));
            }
            graph.Freeze();
            sheet.Background=new DrawingBrush(graph);
            var cam=new OrthographicCamera((Point3D)(BeamModel.Eye*900),-BeamModel.Eye,new Vector3D(0,1,0),BeamModel.W);
            viewport=new Viewport3D { Width=BeamModel.W,Height=BeamModel.H,HorizontalAlignment=HorizontalAlignment.Left,
                VerticalAlignment=VerticalAlignment.Top,Camera=cam,IsHitTestVisible=false };
            var light=new Model3DGroup();
            light.Children.Add(new AmbientLight(Color.FromRgb(122,134,143)));
            light.Children.Add(new DirectionalLight(Color.FromRgb(144,148,151),new Vector3D(0.45,-1,-0.44)));
            light.Children.Add(new DirectionalLight(Color.FromRgb(52,51,51),new Vector3D(-0.4,0.3,-1)));
            light.Freeze();
            viewport.Children.Add(new ModelVisual3D{Content=light});
            viewport.Children.Add(model);
            sheet.Children.Add(viewport);
            IsHitTestVisible=false;
            sheet.Children.Add(this);
        }
        private Section selected;
        private GuideSection shape;
        private double zoom;
        private Point origin;
        internal void Update(Phenomenon topic,double amplitude,bool withReference,Section profile)
        {
            bool reset=shape==null || kind!=topic || selected!=profile;
            kind=topic;
            selected=profile;
            value=amplitude;
            original=withReference;
            bool member=kind<=Phenomenon.Shell;
            viewport.Visibility=member?Visibility.Visible:Visibility.Collapsed;
            if(reset && (member || kind==Phenomenon.ShearZ || kind==Phenomenon.ShearY))
                shape=new GuideSection(profile);
            if(member && reset)
            {
                zero=new BeamModel(kind,0,shape);
                FitInset();
            }
            beam=member?new BeamModel(kind,amplitude,shape):null;
            model.Content=member?beam.Surface():null;
            InvalidateVisual();
        }
        private void FitInset()
        {
            // Hold the view still while the slider moves. Include the entire
            // path (including rotated extrema) and both contours of hollow shapes.
            var bounds=Rect.Empty;
            for(int frame=0;frame<=8;frame++)
            {
                var step=new BeamModel(kind,frame/8.0,shape);
                foreach(var loop in shape.Loops)
                for(int i=0;i<loop.Length;i++)
                for(int j=0;j<6;j++)
                {
                    Point p=loop[i]+j/6.0*(loop[(i+1)%loop.Length]-loop[i]);
                    bounds.Union(step.Inset(p.X,p.Y));
                }
            }
            zoom=Math.Min(1.38,Math.Min(150/bounds.Width,181/bounds.Height));
            origin=new Point(592-zoom*(bounds.Left+bounds.Right)/2,161-zoom*(bounds.Top+bounds.Bottom)/2);
        }
        private static void Label(DrawingContext dc,string text,double x,double y,Brush colour,double size=15)
        {
            var formatted=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),size,colour,1.0);
            if(colour==Force)
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(234,246,250,252)),null,
                    new Rect(x-formatted.Width/2-3,y-formatted.Height/2,formatted.Width+6,formatted.Height),3,3);
            dc.DrawText(formatted,new Point(x-formatted.Width/2,y-formatted.Height/2));
        }
        private static void Arrow(DrawingContext dc,Point from,Point to,Brush brush,double thickness=3.2)
        {
            Vector a=to-from;
            if(a.Length<5) return;
            a.Normalize();
            Vector u=new Vector(-a.Y,a.X);
            double n=thickness*3.4;
            dc.DrawLine(new Pen(brush,thickness),from,to-a*n*0.75);
            var head=new StreamGeometry();
            using(var g=head.Open())
            {
                g.BeginFigure(to,true,true);
                g.LineTo(to-a*n+u*(n*.46),true,false);
                g.LineTo(to-a*n-u*(n*.46),true,false);
            }
            dc.DrawGeometry(brush,null,head);
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(kind>=Phenomenon.Punching)
                JointDiagrams.Failure(dc,kind-Phenomenon.Punching,value,original);
            else if(kind>=Phenomenon.Plastic && kind<=Phenomenon.Sway)
                PlasticDiagrams.Draw(dc,kind-Phenomenon.Plastic,value,original,selected);
            else if(kind==Phenomenon.Distortion || kind==Phenomenon.Patch)
                LocalDiagrams.Draw(dc,kind-Phenomenon.Distortion,value,original,selected);
            else if(kind==Phenomenon.Bolts || kind==Phenomenon.Weld)
                JointDiagrams.Draw(dc,kind==Phenomenon.Weld,value,original,doubleShear);
            else if(kind==Phenomenon.ShearZ || kind==Phenomenon.ShearY)
                ShearDiagrams.Draw(dc,kind==Phenomenon.ShearY,value,original,shape);
            else if(beam!=null)
            {
                if(original) Reference(dc);
                Loads(dc);
                Axes(dc);
                dc.DrawRoundedRectangle(Brushes.White,new Pen(Colour(207,224,234),1),new Rect(497,13,190,314),8,8);
                if(beam.IsAxial) LengthDetail(dc);
                else SectionDetail(dc);
            }
        }
        private void Reference(DrawingContext dc)
        {
            dc.PushOpacity(.86);
            int count=shape.Loops[0].Length;
            int[] indices=shape.Round?new[]{0,count/4,count/2}:shape.Box?new[]{0,4,10}:
                shape.Source.Flat?new[]{0,1,2}:shape.Angle?new[]{0,1,4}:new[]{0,1,6};
            foreach(int edge in indices)
            {
                Point p=shape.Edge(0,edge,0);
                dc.DrawLine(Ghost,zero.Screen(0,p.X,p.Y),zero.Screen(1,p.X,p.Y));
            }
            if(beam.IsAxial || beam.Torque)
            {
                foreach(double t in new[]{0.0,1.0})
                {
                    var edge=new StreamGeometry();
                    using(var g=edge.Open())
                    {
                        foreach(Point[] loop in shape.Loops)
                        for(int i=0;i<loop.Length;i++)
                        {
                            Point p=zero.Screen(t,loop[i].X,loop[i].Y);
                            if(i==0) g.BeginFigure(p,false,true);
                            else g.LineTo(p,true,true);
                        }
                    }
                    dc.DrawGeometry(null,Ghost,edge);
                }
            }
            if(kind==Phenomenon.Web || kind==Phenomenon.WebShear)
                dc.DrawLine(Ghost,zero.Screen(0,shape.Web+shape.Tw/2,0),zero.Screen(1,shape.Web+shape.Tw/2,0));
            dc.Pop();
        }
        private void TorqueLoads(DrawingContext dc)
        {
            // The orange end couples act in opposite senses. For restrained
            // warping the second couple is replaced by the fixed support.
            for(int end=0;end<2;end++)
            {
                Point p=beam.Screen(end,0,0);
                if(end==1 && kind==Phenomenon.Warping)
                {
                    Point a=p+new Vector(17,-89),b=p+new Vector(17,84);
                    dc.DrawLine(new Pen(Muted,3),a,b);
                    for(int j=0;j<15;j++)
                        dc.DrawLine(new Pen(Muted,1.6),a+new Vector(0,12*j),a+new Vector(13,12*j-9));
                    Label(dc,L.T("Încastrare","Einspannung"),a.X-5,a.Y-23,Ink,14);
                    continue;
                }
                Point c=p+new Vector(end==0?-46:52,end==0?12:-14);
                Func<double,Point> arc=f=>{
                    double a=(end==0?1:-1)*(f*1.6-.80)*Math.PI;
                    return c+new Vector(21*Math.Cos(a),18*Math.Cos(a)+52*Math.Sin(a));
                };
                for(int j=0;j<45;j++) dc.DrawLine(new Pen(Force,3),arc(j/50.0),arc((j+1)/50.0));
                Arrow(dc,arc(.90),arc(1),Force,3);
                Label(dc,"T",c.X-12,c.Y-67,Force,17);
            }
        }
        private void Axes(DrawingContext dc)
        {
            Point start=new Point(51,44);
            foreach(var d in new[]{new Vector3D(1,0,0),new Vector3D(0,0,1),new Vector3D(0,-1,0)})
            {
                Vector v=BeamModel.Project((Point3D)d)-BeamModel.Project(new Point3D());
                v.Normalize();
                Arrow(dc,start,start+v*29,Muted,1.9);
                Point end=start+v*40;
                Label(dc,d.X!=0?"x":d.Z!=0?"y":"z",end.X,end.Y,Muted,14);
            }
        }
        private void Loads(DrawingContext dc)
        {
            if(beam.Torque) { TorqueLoads(dc); return; }
            Vector axis=new Vector(1,-0.286);
            if(beam.IsAxial || kind==Phenomenon.Strip || kind==Phenomenon.Shell || kind==Phenomenon.BoxLocal || kind==Phenomenon.FlexTorsion || kind==Phenomenon.Combined || kind==Phenomenon.BuckleY || kind==Phenomenon.BuckleZ ||
                kind==Phenomenon.Twist || kind==Phenomenon.Web)
            {
                for(int i=0;i<2;i++)
                {
                    Vector side=(i==0?-1:1)*axis;
                    Point end=beam.Screen(i,0,0)+side*(i==0?5:23);
                    Point tail=end+side*45;
                    if(kind==Phenomenon.Tension) Arrow(dc,end,tail,Force);
                    else Arrow(dc,tail,end,Force);
                    Label(dc,"N",(end.X+tail.X)/2+(i==0?-14:12),(end.Y+tail.Y)/2-17,Force,17);
                }
            }
            if(kind==Phenomenon.WebShear)
            {
                Point left=beam.Screen(0,0,0)+new Vector(-47,0);
                Point right=beam.Screen(1,0,0)+new Vector(48,0);
                Arrow(dc,left+new Vector(0,-38),left+new Vector(0,38),Force);
                Arrow(dc,right+new Vector(0,38),right+new Vector(0,-38),Force);
                Label(dc,"Vz",left.X,left.Y-54,Force);
                Label(dc,"Vz",right.X,right.Y+53,Force);
                Point top=beam.Screen(.5,shape.Web,shape.Top)+new Vector(0,-40);
                Point bottom=beam.Screen(.5,shape.Web,shape.Bottom)+new Vector(0,40);
                Arrow(dc,top-axis*54,top+axis*54,Force);
                Arrow(dc,bottom+axis*54,bottom-axis*54,Force);
            }
            if(kind==Phenomenon.BendY || kind==Phenomenon.Lateral || kind==Phenomenon.Combined || kind==Phenomenon.Flange)
            {
                Point head=beam.Screen(.5,0,shape.Top)+new Vector(0,-5);
                Arrow(dc,head+new Vector(0,-63),head,Force,3.7);
                Label(dc,"Fz",head.X-20,head.Y-57,Force,16);
                if(kind!=Phenomenon.Combined)
                    for(int i=0;i<=1;i++)
                    {
                        Point p=beam.Screen(i,0,shape.Bottom);
                        Arrow(dc,p+new Vector(0,49),p+new Vector(0,4),Force,2.8);
                    }
            }
            if(kind==Phenomenon.BendZ || kind==Phenomenon.Combined)
            {
                Vector v=new Vector(1,0.75);
                Point p=beam.Screen(.5,0,0)-v*3;
                Arrow(dc,p-v*65,p,Force,3.5);
                Label(dc,"Fy",p.X-78,p.Y-52,Force,16);
                if(kind==Phenomenon.BendZ)
                    for(int i=0;i<=1;i++)
                    {
                        Point q=beam.Screen(i,0,0);
                        Arrow(dc,q+v*69,q+v*19,Force,2.8);
                    }
            }
        }
        private void LengthDetail(DrawingContext dc)
        {
            Label(dc,L.T("Vedere laterală","Seitenansicht"),592,43,Ink,15);
            double start=kind==Phenomenon.Tension?51:75;
            double length=start+(kind==Phenomenon.Tension?1:-1)*24*value;
            dc.DrawRectangle(Colour(201,237,231),new Pen(Teal,2),new Rect(592-length,137,2*length,44));
            if(selected.IShape || shape.Channel || shape.Angle)
            {
                double t=44*shape.Tf/shape.Height;
                if(!shape.Angle) dc.DrawLine(new Pen(Teal,1.6),new Point(592-length,137+t),new Point(592+length,137+t));
                dc.DrawLine(new Pen(Teal,1.6),new Point(592-length,181-t),new Point(592+length,181-t));
            }
            if(original)
            {
                dc.DrawRectangle(null,Ghost,new Rect(592-start,137,start*2,44));
                foreach(int side in new[]{-1,1})
                {
                    double x=592+side*start,x2=592+side*length;
                    dc.DrawLine(Ghost,new Point(x,182),new Point(x,230));
                    dc.DrawLine(new Pen(Teal,1.5),new Point(x2,182),new Point(x2,230));
                    Arrow(dc,new Point(x,218),new Point(x2,218),Teal,2);
                }
            }
            dc.DrawLine(new Pen(Muted,1),new Point(592,118),new Point(592,198));
            Label(dc,kind==Phenomenon.Tension?L.T("Alungire","Verlängerung"):L.T("Scurtare","Verkürzung"),592,286,Teal);
        }
        private StreamGeometry Cross(BeamModel model)
        {
            var area=new StreamGeometry {FillRule=FillRule.EvenOdd};
            using(var g=area.Open())
            for(int loop=0;loop<shape.Loops.Length;loop++)
            {
                int steps=shape.Round?1:16;
                for(int i=0;i<shape.Loops[loop].Length;i++)
                for(int step=0;step<steps;step++)
                {
                    Point p=shape.Edge(loop,i,step/(double)steps);
                    Point q=origin+zoom*(Vector)model.Inset(p.X,p.Y);
                    if(i==0 && step==0) g.BeginFigure(q,true,true);
                    else g.LineTo(q,true,true);
                }
            }
            return area;
        }
        private void SectionDetail(DrawingContext dc)
        {
            Label(dc,beam.Torque?L.T("Secțiune la capăt","Endquerschnitt"):L.T("Secțiune la mijloc","Schnitt in Feldmitte"),592,39,Ink,15);
            Pen axis=new Pen(Colour(183,203,216),1.2);
            bool uv=shape.Angle && (kind==Phenomenon.BuckleY || kind==Phenomenon.BuckleZ);
            if(uv)
            {
                foreach(int sign in new[]{-1,1})
                {
                    double y=sign==1?Math.Min(675-origin.X,258-origin.Y):Math.Min(675-origin.X,origin.Y-61);
                    double x=sign==1?Math.Min(origin.X-508,origin.Y-61):Math.Min(origin.X-508,258-origin.Y);
                    dc.DrawLine(axis,origin-new Vector(x,sign*x),origin+new Vector(y,sign*y));
                    Label(dc,sign==1?"v":"u",origin.X+y+3,origin.Y+sign*(y+8),Muted,14);
                }
            }
            else
            {
                dc.DrawLine(axis,new Point(508,origin.Y),new Point(677,origin.Y));
                dc.DrawLine(axis,new Point(origin.X,62),new Point(origin.X,263));
            }
            dc.DrawGeometry(Colour(178,228,220),new Pen(Teal,2.1){LineJoin=PenLineJoin.Round},Cross(beam));
            if(original) dc.DrawGeometry(null,Ghost,Cross(zero));
            if(beam.Torque)
            {
                if(original) dc.DrawLine(Ghost,origin,origin+new Vector(0,-68));
                double a=beam.Rotation(0);
                Arrow(dc,origin,origin+new Vector(Math.Sin(a),-Math.Cos(a))*68,Teal,2.7);
            }
            if(!beam.Local)
            {
                Point centre=origin+zoom*(Vector)beam.Inset(0,0);
                if(original)
                {
                    dc.DrawEllipse(Slate,null,origin,3.2,3.2);
                    if((centre-origin).Length>18) Arrow(dc,origin,centre,Teal,2.5);
                }
                dc.DrawEllipse(Ink,new Pen(Brushes.White,1),centre,4.4,4.4);
            }
            if(!uv)
            {
                Label(dc,"y",677,origin.Y-12,Muted,13);
                Label(dc,"z",origin.X+9,266,Muted,13);
            }
            string caption=beam.Torque || kind==Phenomenon.Twist?L.T("Rotire","Verdrehung"):
                kind==Phenomenon.Lateral || kind==Phenomenon.FlexTorsion?L.T("Translație și rotire","Verschiebung + Drehung"):
                kind==Phenomenon.Flange?L.T("Talpă ondulată","Verformter Flansch"):
                kind==Phenomenon.BoxLocal?L.T("Perete ondulat","Wandbeule"):
                kind==Phenomenon.Shell?L.T("Deformare în lobi","Schalenbeulen"):
                beam.Local?L.T("Inimă ondulată","Verformter Steg"):
                kind==Phenomenon.Combined?L.T("Deplasare pe y și z","Versatz in y und z"):
                L.T("Deplasare pe ","Versatz in ")+(uv?(kind==Phenomenon.BuckleY?"v":"u"):
                kind==Phenomenon.BendZ || kind==Phenomenon.BuckleZ?"y":"z");
            Label(dc,caption,592,293,Teal,13.5);
        }
    }
}
