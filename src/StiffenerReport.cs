using System;

namespace SteelDesignChecks
{
    internal static partial class Report
    {
        private sealed partial class Layout
        {
            private void Centre(double x,double y,string label,string color=Ink,double pt=8)
            {
                pdf.Text(x-pdf.Measure(label,pt,true)/2,y,label,pt,color,true);
            }
            private void Dimension(double left,double right,double y,string label)
            {
                pdf.Rect(left,y,right-left,.65,Muted);
                foreach(var x in new[]{left,right}) pdf.Rect(x-.3,y-3,.65,6,Muted);
                Centre((left+right)/2,y-12,label,Ink,7.8);
            }
            private void VerticalForce(double x,double y,bool support)
            {
                const string force="#BF541D";
                double dy=support?1:-1;
                pdf.Rect(x-1.1,support?y+6:y-25,2.2,19,force);
                pdf.Polygon(force,x,y,x-4,y+dy*8,x+4,y+dy*8);
                pdf.Text(x+7,y+dy*19-5,"FEd",8.5,force,true);
            }
            private Group StiffenerDetail()
            {
                var s=project.Shape();
                var r=project.Rib;
                var m=a.PairResult;
                var group=Table(L.T("Detaliu schematic   /   mm","Schematisches Detail   /   mm"));
                group.Rows.Add(new Block(167,delegate(double top)
                {
                    const string pale="#F4F8FB", rib="#55BCB2", steel="#62859C";
                    pdf.Rect(Left,top,Width,166,pale);
                    pdf.Rect(Left+185,top+11,.65,142,Rule);
                    pdf.Rect(Left+368,top+11,.65,142,Rule);
                    double x=Left+93, mid=top+82;
                    // Cross-section. The minimum thicknesses keep small details legible.
                    double f=Math.Min(100/s.H,124/s.B);
                    double b=Math.Max(34,s.B*f), h=Math.Max(55,s.H*f);
                    double tf=Math.Min(h*.22,Math.Max(3,s.Tf*f)), tw=Math.Min(b*.3,Math.Max(3,s.Tw*f));
                    double bs=Math.Min((b-tw)/2,Math.Max(8,r.Width*f));
                    double c=Math.Min(Math.Min(bs*.85,(h-2*tf)*.42),r.Cut*f);
                    double y0=mid-h/2+tf,y1=mid+h/2-tf;
                    pdf.Rect(x-b/2,y0-tf,b,tf,steel);
                    pdf.Rect(x-b/2,y1,b,tf,steel);
                    pdf.Rect(x-tw/2,y0,tw,y1-y0,steel);
                    foreach(int side in new[]{1,-1})
                    {
                        double root=x+side*tw/2,tip=root+side*bs;
                        pdf.Polygon(rib,root,y0+c,root+side*c,y0,tip,y0,tip,y1,root+side*c,y1,root,y1-c);
                        pdf.Rect(root-(side<0?1:0),y0+c,1,y1-y0-2*c,Teal);
                    }
                    Dimension(x+tw/2,x+tw/2+bs,mid-h/2-8,"bs = "+L.F(r.Width));
                    Centre(x,top+147,L.T("Secțiune transversală","Querschnitt"),Teal,8.5);
                    // Elevation, with a symbolic span and distance to the free edge.
                    double start=Left+201,end=Left+352;
                    x=Left+(r.Support?254:276);
                    double centre=mid+(r.Support?-5:12),half=30;
                    double spread=r.Support?Math.Max(10,50*r.Bearing/(2*r.Edge)):33;
                    double t=Math.Min(10,Math.Max(3,r.Thickness*f));
                    pdf.Rect(start,centre-half,end-start,2*half,"#D4E2EA");
                    pdf.Rect(start,centre-half-4,end-start,4,steel);
                    pdf.Rect(start,centre+half,end-start,4,steel);
                    pdf.Rect(x-t/2,centre-half,t,2*half,Teal);
                    pdf.Rect(x-spread,centre+(r.Support?34:-38),2*spread,4,Ink);
                    VerticalForce(x,centre+(r.Support?39:-39),r.Support);
                    if(r.Support) Dimension(start,x,centre-half-11,"d = "+L.F(r.Edge));
                    Centre(Left+276,top+147,L.T("Aplicarea forței","Lasteinleitung")+"   ·   ss = "+L.F(r.Bearing),Teal,8.5);
                    x=Left+381;
                    pdf.Text(x,top+16,L.T("Două plăci simetrice","Zwei symmetrische Steifen"),9,Ink,true);
                    pdf.Text(x,top+33,"hw × bs × ts",8,Muted);
                    pdf.Text(x,top+44,L.F(m.Hw)+" × "+L.F(r.Width)+" × "+L.F(r.Thickness),9,Ink,true);
                    pdf.Text(x,top+63,L.T("Decupaje la 45°","Ausschnitte 45°"),8,Muted);
                    pdf.Text(x,top+74,"c = "+L.F(r.Cut)+" mm",9,Ink,true);
                    pdf.Text(x,top+93,L.T("Patru cordoane pe inimă","Vier Stegnähte"),8,Muted);
                    pdf.Text(x,top+104,"a = "+L.F(r.Throat)+"    L = "+L.F(m.WeldLength),9,Ink,true);
                    pdf.Text(x,top+123,L.T("Masă totală plăci","Masse beider Steifen"),8,Muted);
                    pdf.Text(x,top+134,L.F(r.PlateMass(s))+" kg",9,Ink,true);
                }));
                return group;
            }
        }
    }
}
