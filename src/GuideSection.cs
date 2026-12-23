using System;
using System.Collections.Generic;
using System.Windows;

namespace SteelDesignChecks
{
    // Cross-section in illustration units. Keep proportions where possible, but
    // exaggerate very thin plates for clarity. Never modify the engineering data.
    internal sealed class GuideSection
    {
        internal readonly Section Source;
        internal readonly double Left,Right,Top,Bottom,Tw,Tf,Web,Radius;
        internal readonly Point[][] Loops;
        internal readonly List<Point[]> Faces=new List<Point[]>();
        internal readonly bool Angle,Channel,Round,Box,IShape;
        internal double Width {get{return Right-Left;}}
        internal double Height {get{return Bottom-Top;}}
        internal double Inner {get{return Bottom-Tf;}}
        internal static double Clamp(double x,double min,double max) { return Math.Max(min,Math.Min(max,x)); }

        internal GuideSection(Section s)
        {
            Source=s;
            Angle=s.Family=="LNP"; Channel=s.Family=="UPN"; Round=s.Family=="ROR"; Box=s.Family=="RRW"; IShape=s.IShape;
            double unit=(s.Flat?126:106)/Math.Max(s.B,s.H);
            double w=Math.Max(s.Flat?16:31,s.B*unit),h=Math.Max(s.Flat?10:35,s.H*unit);
            Tw=Clamp(s.Tw*unit,4.2,w*0.40);
            Tf=Clamp(s.Tf*unit,4.8,h*0.37);
            Left=-w/2; Right=w/2; Top=-h/2; Bottom=h/2;
            if(s.Flat)
            {
                Loops=new[]{Rect(Left,Top,Right,Bottom)};
                Faces.Add(Loops[0]);
                return;
            }
            if(s.Tube)
            {
                double t=Clamp(s.Tw*unit,5,Math.Min(h,w)*.22);
                Tw=Tf=t;
                Radius=Round?w/2:Math.Min(w*.35,Math.Max(1.5*t,s.R*unit));
                Point[] outer=Ring(w/2,h/2,Radius);
                Point[] inner=Ring(w/2-t,h/2-t,Round?Radius-t:Math.Max(1,Radius-t));
                Loops=new[]{outer,inner};
                for(int i=0;i<outer.Length;i++)
                {
                    int next=(i+1)%outer.Length;
                    Faces.Add(new[]{outer[i],outer[next],inner[next],inner[i]});
                }
                return;
            }
            if(Angle)
            {
                // Equal leg angle. Locate the axes at the centroid of the two
                // non-overlapping rectangles used in this idealisation.
                double t=Tf=Tw=Math.Max(5,s.Tw*unit);
                double c=(w*w+(h-t)*t)/(2*(h+w-t));
                Left=-c; Right=w-c; Top=c-h; Bottom=c;
                Web=Left+t/2;
                Loops=new[]{new[]{new Point(Left,Top),new Point(Left+t,Top),new Point(Left+t,Bottom-t),
                    new Point(Right,Bottom-t),new Point(Right,Bottom),new Point(Left,Bottom)}};
                Faces.Add(Rect(Left,Top,Left+t,Bottom-t));
                Faces.Add(Rect(Left,Bottom-t,Right,Bottom));
                return;
            }
            if(Channel)
            {
                double taper=Math.Min(.42*Tf,(s.H<=300?.08:.05)*(w-Tw)/2);
                double root=Tf+taper,toe=Tf-taper;
                double af=(w-Tw)*Tf;
                double cf=Tw+(w-Tw)*(root+2*toe)/(3*(root+toe));
                double c=(h*Tw*Tw/2+2*af*cf)/(h*Tw+2*af);
                Left=-c; Right=w-c; Web=Left+Tw/2;
                Loops=new[]{new[]{new Point(Left,Top),new Point(Right,Top),new Point(Right,Top+toe),
                    new Point(Left+Tw,Top+root),new Point(Left+Tw,Bottom-root),new Point(Right,Bottom-toe),
                    new Point(Right,Bottom),new Point(Left,Bottom)}};
                Faces.Add(Rect(Left,Top,Left+Tw,Bottom));
                Faces.Add(new[]{new Point(Left+Tw,Top),Loops[0][1],Loops[0][2],Loops[0][3]});
                Faces.Add(new[]{Loops[0][4],Loops[0][5],Loops[0][6],new Point(Left+Tw,Bottom)});
                Tf=root;
                return;
            }
            Loops=new[]{new[]{new Point(Left,Top),new Point(Right,Top),new Point(Right,Top+Tf),new Point(Tw/2,Top+Tf),
                new Point(Tw/2,Bottom-Tf),new Point(Right,Bottom-Tf),new Point(Right,Bottom),new Point(Left,Bottom),
                new Point(Left,Bottom-Tf),new Point(-Tw/2,Bottom-Tf),new Point(-Tw/2,Top+Tf),new Point(Left,Top+Tf)}};
            Faces.Add(Rect(Left,Top,Right,Top+Tf)); Faces.Add(Rect(-Tw/2,Top+Tf,Tw/2,Bottom-Tf));
            Faces.Add(Rect(Left,Bottom-Tf,Right,Bottom));
        }
        private static Point[] Rect(double a,double b,double c,double d)
        {
            return new[]{new Point(a,b),new Point(c,b),new Point(c,d),new Point(a,d)};
        }
        private Point[] Ring(double w,double h,double r)
        {
            var path=new List<Point>();
            int steps=Round?14:4;
            for(int i=0;i<4;i++)
            {
                double cy=i<2?w-r:r-w,cz=i==0||i==3?r-h:h-r;
                for(int j=0;j<(Round?steps:steps+1);j++)
                {
                    double a=(i-1+j/(double)steps)*Math.PI/2;
                    path.Add(new Point(cy+r*Math.Cos(a),cz+r*Math.Sin(a)));
                }
            }
            return path.ToArray();
        }
        internal Point Edge(int loop,int edge,double u)
        {
            Point[] points=Loops[loop];
            var a=points[edge]; var b=points[(edge+1)%points.Length];
            return a+u*(b-a);
        }
    }
}
