using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace SteelDesignChecks
{
    // Local x along the member, y to the right and z down in the section.
    // The analytic fields below illustrate modes, not a stiffness solution.
    internal sealed class BeamModel
    {
        internal readonly Phenomenon Kind;
        internal readonly GuideSection Shape;
        private readonly double scale;
        internal const double W=490,H=340;
        internal static readonly Vector3D Eye=new Vector3D(-.74,.54,1);
        private static readonly Vector3D Horizontal=Unit(Vector3D.CrossProduct(-Eye,new Vector3D(0,1,0)));
        private static readonly Vector3D Down=Unit(Vector3D.CrossProduct(-Eye,Horizontal));
        internal bool IsAxial { get { return Kind==Phenomenon.Tension || Kind==Phenomenon.Compression; } }
        internal bool Torque { get { return Kind==Phenomenon.Uniform || Kind==Phenomenon.Warping; } }
        internal bool Local { get { return Kind==Phenomenon.Web || Kind==Phenomenon.Flange ||
            Kind==Phenomenon.WebShear || Kind==Phenomenon.BoxLocal || Kind==Phenomenon.Shell; } }
        private double Length { get { return IsAxial?324:368; } }
        private double Extension { get { return IsAxial?(Kind==Phenomenon.Tension?60:-60)*scale:0; } }
        internal BeamModel(Phenomenon kind,double amplitude,GuideSection shape)
        {
            Kind=kind; scale=amplitude; Shape=shape;
        }
        private static Vector3D Unit(Vector3D p) { p.Normalize(); return p; }
        internal static Point Project(Point3D p)
        {
            return new Point(W/2+Vector3D.DotProduct((Vector3D)p,Horizontal),
                             H/2+Vector3D.DotProduct((Vector3D)p,Down));
        }
        private static double Sag(double t)
        {
            t=Math.Min(t,1-t);
            return t*(3-4*t*t);
        }
        private Point3D Centre(double t)
        {
            double x=(Length+Extension)*(t-.5),y=0,z=0;
            double wave=scale*Math.Sin(Math.PI*t);
            switch(Kind)
            {
                case Phenomenon.Strip: z=76*wave; break;
                case Phenomenon.BuckleY:
                    if(Shape.Angle) y=z=46*wave;
                    else z=64*wave;
                    break;
                case Phenomenon.BuckleZ:
                    if(Shape.Angle) { y=48*wave; z=-48*wave; }
                    else y=78*wave;
                    break;
                case Phenomenon.BendY: z=54*scale*Sag(t); break;
                case Phenomenon.BendZ: y=70*scale*Sag(t); break;
                case Phenomenon.Combined: y=54*wave; z=40*wave; break;
                case Phenomenon.Lateral: y=39*wave; z=10*scale*Sag(t); break;
                case Phenomenon.FlexTorsion:
                    z=48*wave;
                    if(Shape.Angle) y=48*wave;
                    break;
            }
            return new Point3D(x,-z,y);
        }
        private double station=double.NaN;
        private Point3D centre;
        private Vector3D xAxis,yAxis,zAxis;
        internal Point3D At(double t,double y,double z)
        {
            if(station!=t)
            {
                station=t; centre=Centre(t);
                xAxis=Unit(Centre(t+.00001)-Centre(t-.00001));
                yAxis=Unit(Vector3D.CrossProduct(new Vector3D(0,-1,0),xAxis));
                zAxis=Vector3D.CrossProduct(xAxis,yAxis);
            }
            Point p=Position(t,y,z);
            double warp=0;
            if(Torque && (Shape.IShape || Shape.Channel))
            {
                // Opposite longitudinal displacement of the flange tips. For a
                // restrained end the twist rate vanishes at the right support.
                double arm=Shape.Channel?Shape.Web-.36*Shape.Width:0;
                double rate=Kind==Phenomenon.Uniform?1:1-t*t;
                warp=scale*rate*(2*Shape.Web-arm-y)*z*15/(Shape.Width*Shape.Height*.25);
            }
            return centre+p.X*yAxis+p.Y*zAxis+warp*xAxis;
        }
        internal double Rotation(double t)
        {
            if(Kind==Phenomenon.Uniform) return scale*1.12*(.70-t);
            if(Kind==Phenomenon.Warping) return scale*.92*(1-t)*(1-t)*(1+.5*t);
            if(Kind==Phenomenon.Twist || Kind==Phenomenon.Lateral || Kind==Phenomenon.FlexTorsion)
                return scale*Math.Sin(Math.PI*t)*(Kind==Phenomenon.Twist?.74:.59);
            return 0;
        }
        private Point Position(double t,double y,double z)
        {
            double s=scale*Math.Sin(Math.PI*t);
            double theta=Rotation(t);
            if(theta!=0)
                return new Point(y*Math.Cos(theta)-z*Math.Sin(theta),y*Math.Sin(theta)+z*Math.Cos(theta));
            double clear=Shape.Inner;
            if((Kind==Phenomenon.Web || Kind==Phenomenon.WebShear) && Math.Abs(z)<clear)
            {
                double wave=Kind==Phenomenon.Web?scale*Math.Sin(3*Math.PI*t):s*Math.Cos(4*Math.PI*t+Math.PI*z/(2*clear));
                y+=Math.Min(31,clear*.79)*wave*Math.Cos(Math.PI*z/(2*clear));
            }
            if(Kind==Phenomenon.Flange && z<=-clear+.00001)
            {
                double span=Shape.Right-Shape.Web-Shape.Tw/2;
                double a=Math.Max(0,Math.Abs(y-Shape.Web)-Shape.Tw/2)/span;
                z+=scale*Math.Min(22,.68*span)*Math.Sin(3*Math.PI*t)*a;
            }
            if(Kind==Phenomenon.BoxLocal)
            {
                double edge=Shape.Bottom-Shape.Radius;
                if(Math.Abs(z)<edge && y>0)
                    y+=Math.Min(20,.43*Shape.Width)*scale*Math.Sin(3*Math.PI*t)*Math.Cos(Math.PI*z/(2*edge));
            }
            if(Kind==Phenomenon.Shell)
            {
                double a=Math.Atan2(z,y);
                double r=Math.Sqrt(y*y+z*z)+12*s*Math.Sin(3*Math.PI*t)*Math.Cos(4*a);
                y=r*Math.Cos(a); z=r*Math.Sin(a);
            }
            return new Point(y,z);
        }
        internal Point Inset(double y,double z)
        {
            double t=Torque?0:.5;
            Point3D middle=Centre(t);
            Point p=Position(t,y,z);
            return new Point(p.X+middle.Z,p.Y-middle.Y);
        }
        internal Point Screen(double t,double y,double z) { return Project(At(t,y,z)); }

        private sealed class Mesh
        {
            private readonly MeshGeometry3D data=new MeshGeometry3D();
            internal int Count { get { return data.Positions.Count; } }
            internal void Add(Point3D p) { data.Positions.Add(p); }
            internal void Face(int a,int b,int c,int d)
            {
                var f=data.TriangleIndices;
                f.Add(a); f.Add(b); f.Add(c); f.Add(a); f.Add(c); f.Add(d);
            }
            internal void Finish(Model3DGroup group,byte r,byte g,byte b,bool solid=false)
            {
                if(Count==0) return;
                var brush=new SolidColorBrush(Color.FromRgb(r,g,b));
                Material mat=solid?(Material)new EmissiveMaterial(brush):new DiffuseMaterial(brush);
                if(solid)
                {
                    var palette=new MaterialGroup();
                    palette.Children.Add(new DiffuseMaterial(Brushes.Black));
                    palette.Children.Add(mat);
                    mat=palette;
                }
                data.Freeze();
                mat.Freeze();
                group.Children.Add(new GeometryModel3D(data,mat){BackMaterial=mat});
            }
            // Geometric outlines are depth-tested with the steel surfaces.
            internal void Rod(Point3D[] path,double radius)
            {
                const int sides=5;
                int first=Count;
                for(int j=0;j<path.Length;j++)
                {
                    Vector3D dir=Unit(path[Math.Min(j+1,path.Length-1)]-path[Math.Max(j-1,0)]);
                    Vector3D a=Unit(Vector3D.CrossProduct(dir,Eye)),b=Vector3D.CrossProduct(a,dir);
                    for(int k=0;k<sides;k++)
                    {
                        double angle=Math.PI*2*k/sides;
                        Add(path[j]+radius*(a*Math.Cos(angle)+b*Math.Sin(angle)));
                    }
                    if(j==0) continue;
                    int row=first+j*sides;
                    for(int k=0;k<sides;k++)
                    {
                        int n=(k+1)%sides;
                        Face(row+k-sides,row+n-sides,row+n,row+k);
                    }
                }
            }
        }
        private void Patch(Mesh mesh,int loop,int edge,int nx,int nu)
        {
            int first=mesh.Count;
            for(int i=0;i<=nx;i++)
            for(int j=0;j<=nu;j++)
            {
                Point p=Shape.Edge(loop,edge,(double)j/nu);
                mesh.Add(At((double)i/nx,p.X,p.Y));
                if(i==0 || j==0) continue;
                int b=first+i*(nu+1)+j;
                if(loop==0) mesh.Face(b-nu-2,b-nu-1,b,b-1);
                else mesh.Face(b-1,b,b-nu-1,b-nu-2);
            }
        }
        private Point3D[] Rail(double y,double z,int n)
        {
            var pts=new Point3D[n+1];
            for(int i=0;i<=n;i++) pts[i]=At((double)i/n,y,z);
            return pts;
        }
        private Point3D[] Cut(double t,int loop,int edge,int n)
        {
            var pts=new Point3D[n+1];
            for(int i=0;i<=n;i++)
            {
                Point p=Shape.Edge(loop,edge,(double)i/n);
                pts[i]=At(t,p.X,p.Y);
            }
            return pts;
        }
        internal Model3DGroup Surface()
        {
            var group=new Model3DGroup();
            var flange=new Mesh(); var web=new Mesh(); var tint=new Mesh(); var inner=new Mesh();
            var accent=new Mesh(); var ink=new Mesh(); var grid=new Mesh();
            int n=Local?56:IsAxial?4:32;
            var s=Shape;
            for(int loop=0;loop<s.Loops.Length;loop++)
            {
                Point[] points=s.Loops[loop];
                for(int k=0;k<points.Length;k++)
                {
                    Point a=points[k],b=points[(k+1)%points.Length];
                    bool vertical=Math.Abs(a.Y-b.Y)>s.Height*.36;
                    bool top=a.Y<=-s.Inner+.01 && b.Y<=-s.Inner+.01;
                    bool region=Kind==Phenomenon.Flange?top:Kind==Phenomenon.BoxLocal?(vertical && a.X>0):
                        Kind==Phenomenon.Shell || (Local && vertical);
                    int sub=region && !s.Round?18:Kind==Phenomenon.Flange && k==0?14:1;
                    Patch(loop!=0?inner:region?tint:vertical?web:flange,loop,k,n,sub);
                    if(loop==0)
                    {
                        bool outline=s.Round?k%14==0:!s.Box||k%5==0||k%5==4;
                        if(outline)
                        {
                            bool mark=s.Round?k==0||k==14:s.Box?k==4||k==10:s.Angle?k==1||k==4:k==1||k==points.Length-2;
                            (mark?accent:ink).Rod(Rail(a.X,a.Y,n),mark?1.27:.8);
                        }
                        if(!IsAxial) accent.Rod(Cut(Torque?0:.5,loop,k,sub),1.28);
                        if(region && (vertical || Kind==Phenomenon.Flange && k==0))
                        {
                            for(int j=1;j<9;j++)
                            {
                                Point p=s.Edge(0,k,j/9.0);
                                grid.Rod(Rail(p.X,p.Y,n),.5);
                            }
                            for(int j=1;j<28;j++) grid.Rod(Cut(j/28.0,0,k,sub),.53);
                        }
                        if(s.Round && Local)
                        {
                            if(k%3==0) grid.Rod(Rail(a.X,a.Y,n),.58);
                            for(int j=1;j<20;j++) grid.Rod(Cut(j/20.0,0,k,1),.51);
                        }
                    }
                    if(!Torque || loop>0) ink.Rod(Cut(0,loop,k,1),.98);
                    ink.Rod(Cut(1,loop,k,1),.81);
                }
            }
            if(s.Source.Flat) accent.Rod(Rail(0,s.Top,n),1.15);
            foreach(double t in new[]{0.0,1.0})
            foreach(Point[] face in s.Faces)
            {
                int f=web.Count;
                foreach(Point p in face) web.Add(At(t,p.X,p.Y));
                if(t==0) web.Face(f,f+3,f+2,f+1);
                else web.Face(f,f+1,f+2,f+3);
            }
            flange.Finish(group,174,205,221);
            web.Finish(group,137,181,203);
            inner.Finish(group,55,91,112);
            tint.Finish(group,99,202,188);
            grid.Finish(group,43,126,130,true);
            ink.Finish(group,36,78,104,true);
            accent.Finish(group,0,123,119,true);
            group.Freeze();
            return group;
        }
    }
}
