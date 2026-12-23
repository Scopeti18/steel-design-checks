using System;

namespace SteelDesignChecks
{
    internal sealed partial class Assessment
    {
        public double VzRd, MvRd, ShearReduction;
        private void SectionActions(Project p,Section s,CompressionResult c,double gamma)
        {
            var x=p.Extra;
            double n=p.N/c.GrossKN, vy=p.Beam.Vy, vz=x.Vz, hw=s.H-2*s.Tf;
            double tauY=(p.Sia?(p.Fy==235?135:p.Fy==275?160:205):p.Fy/Math.Sqrt(3))/gamma;
            bool plastic=s.IShape && c.SectionClass<=2;
            Topic(T("Secțiune și forfecare","Querschnitt und Schub"));
            Reference+=p.Sia?" · § 5.1.4–5.1.8":" · § 6.2.1, 6.2.5–6, 6.2.8–10";
            // SIA 263 (42) and EN 1993-1-5 unstiffened web screen (eta=1.2).
            if(vy>0 || vz>0)
            {
                double limit=p.Sia?Math.Sqrt(4*Engine.E/p.Fy):72*c.Epsilon/1.2;
                double ratio=s.IShape?(p.Sia?s.H-s.Tf:hw)/s.Tw:Math.Max(s.H,s.B)/s.Tw;
                Step(T("Voalare","Schubbeulen"),(s.IShape?(p.Sia?"(h - tf) / tw":"hw / tw"):"max(h,b) / t")+(p.Sia?" ≤ √(4 E / fy)":" ≤ 72 ε / 1.2"),F(ratio)+" ≤ "+F(limit));
                if(ratio>limit)
                {
                    Steps[Steps.Count-1][2]=F(ratio)+" > "+F(limit);
                    Stop(T("Este necesară o verificare la voalare prin forfecare. Rezistența secțiunii nu a fost validată.",
                        "Schubbeulnachweis erforderlich. Querschnittswiderstand nicht bestätigt."));
                    return;
                }
            }
            if(!s.IShape)
            {
                ElasticEnvelope(p,s,gamma,tauY,false);
                return;
            }
            // EN 1993-1-1 6.2.6(3), eta=1.0 for resistance. SIA 263 (41), (42a).
            double av=s.Welded?hw*s.Tw:Math.Max(hw*s.Tw,s.Area-2*s.B*s.Tf+(s.Tw+2*s.R)*s.Tf);
            VzRd=av*tauY/1000;
            double v=vz/VzRd;
            Step("Av,z",s.Welded?"hw tw   ·   hw = h - 2 tf":"A - 2 b tf + (tw + 2 r) tf",F(av)+" mm²");
            Step("Vz,Rd",p.Sia?"Av,z τy / γM1    ·    τy = "+F(tauY*gamma)+" MPa":"Av,z fy / (√3 γM0)",F(VzRd)+" kN");
            Step("v","Vz / Vz,Rd",F(v)+(v>0.5?" > 0.5":" ≤ 0.5"));
            Check("Vz",vz,VzRd,"kN");
            if(v>1)
            {
                if(vy>0) ElasticEnvelope(p,s,gamma,tauY,true);
                Notes+="\n"+T("Vz depășește rezistența la forfecare. Interacțiunea secțiunii cu V este în afara domeniului.",
                    "Vz überschreitet den Schubwiderstand. Die Querschnittsinteraktion mit V liegt ausserhalb des Gültigkeitsbereichs.");
                return;
            }
            if(!plastic)
            {
                ElasticEnvelope(p,s,gamma,tauY,true);
                return;
            }

            MvRd=MyRd;
            if(v>0.5)
            {
                ShearReduction=p.Sia?v*v:Math.Pow(2*v-1,2);
                if(p.Sia)
                {
                    double flange=s.B*s.Tf*(s.H-s.Tf)*p.Fy/gamma/1e6;
                    double web=s.Tw*hw*hw*p.Fy/gamma/4e6;
                    Step("Mf,Rd / Mw,Rd","b tf (h - tf) fy / γM1   ·   tw hw² fy / (4 γM1)",Pair(flange,web)+" kNm");
                    MvRd=Math.Min(MyRd,flange+web*(1-v*v));
                    Step("My,V,Rd","Mf,Rd + (1 - v²) Mw,Rd   ·   (43)",F(MvRd)+" kNm");
                }
                else
                {
                    Step("ρ","(2 v - 1)²",F(ShearReduction));
                    MvRd=MyRd-ShearReduction*hw*hw*s.Tw*p.Fy/gamma/4e6;
                    Step("My,V,Rd","(Wpl,y - ρ hw² tw / 4) fy / γM0   ·   (6.30)",F(MvRd)+" kNm");
                }
            }
            else Step("My,V,Rd","v ≤ 0.5   ·   My,V,Rd = My,Rd",F(MvRd)+" kNm");
            Check("My + Vz",x.My,MvRd,"kNm");
            if(p.Sia)
            {
                double eta=n+x.My/MvRd+x.Mz/MzRd;
                Step("ηN,M,V","N / NRd + My / My,V,Rd + Mz / Mz,Rd",F(eta));
                Ratio("N + My + Mz + Vz",eta);
                Scope+=T(" Interacțiune liniară pe secțiune."," Lineare Querschnittsinteraktion.");
            }
            else if(v>0.5)
            {
                // Conservative linear sum under 6.2.1(7) after shear reduction.
                // Retain the flanges and reduce the entire web including fillets.
                // Also deduct rho*Av,z from the axial area (Av,z >= A - 2 b tf).
                double rho=ShearReduction;
                double nr=(s.Area-rho*av)*p.Fy/gamma/1000;
                double yr=Math.Min(MvRd,(1-rho)*MyRd+rho*s.B*s.Tf*(s.H-s.Tf)*p.Fy/gamma/1e6);
                double zr=Math.Min(MzRd,(1-rho)*MzRd+rho*s.Tf*s.B*s.B*p.Fy/gamma/2e6);
                Step("NV,Rd","(A - ρ Av,z) fy / γM0",F(nr)+" kN");
                Step("My*,Rd / Mz*,Rd","W* = (1 - ρ) Wpl + ρ Wpl,f",Pair(yr,zr)+" kNm");
                if(p.N>0 || x.Mz>0)
                {
                    double eta=p.N/nr+x.My/yr+x.Mz/zr;
                    Step("ηN,M,V","N / NV,Rd + My / My*,Rd + Mz / Mz*,Rd",F(eta));
                    Ratio("N + My + Mz + Vz",eta);
                    Scope+=T(" Sumă liniară conservatoare. Pentru W* se reduce inima cu racordări, păstrând cele două tălpi.",
                        " Konservative lineare Summe. Für W* wird der Steg mit Ausrundungen reduziert, beide Flansche bleiben erhalten.");
                }
            }
            else if(n<1)
            {
                double a=Math.Min(0.5,(s.Area-2*s.B*s.Tf)/s.Area);
                double mny=MyRd*Math.Min(1,(1-n)/(1-0.5*a));
                double mnz=MzRd*(n<=a?1:1-Math.Pow((n-a)/(1-a),2));
                double beta=Math.Max(1,5*n);
                Step("n / a","N / Npl,Rd   ·   min(0.5, 1 - 2 b tf / A)",Pair(n,a));
                Step("MN,y,Rd","My,Rd min(1, (1 - n) / (1 - 0.5 a))",F(mny)+" kNm");
                Step("MN,z,Rd","Mz,Rd [1 - (max(0, n - a) / (1 - a))²]",F(mnz)+" kNm");
                Check("N + My",x.My,mny,"kNm");
                Check("N + Mz",x.Mz,mnz,"kNm");
                double eta=Math.Pow(x.My/mny,2)+Math.Pow(x.Mz/mnz,beta);
                Step("ηN,M   ·   β = "+F(beta),"(My / MN,y,Rd)² + (Mz / MN,z,Rd)^β",F(eta));
                Ratio("N + My + Mz",eta);
            }
            else
            {
                double eta=n+x.My/MyRd+x.Mz/MzRd;
                Step("ηN,M","N / Npl,Rd + My / My,Rd + Mz / Mz,Rd",F(eta));
                Ratio("N + My + Mz",eta);
            }
            // Do not extrapolate the uniaxial plastic shear interaction to Vy.
            if(vy>0 || (p.Sia && vz>0 && (x.Mz>0 || s.Welded))) ElasticEnvelope(p,s,gamma,tauY,true);
        }

        private void ElasticEnvelope(Project p,Section s,double gamma,double tauLimit,bool checkedVz)
        {
            var x=p.Extra;
            double sig=p.N*1000/s.Area+x.My*1e6*s.H/(2*s.Iy)+x.Mz*1e6*s.B/(2*s.Iz);
            double az,ay;
            if(s.IShape)
            {
                var d=CriticalMoment.Properties(s);
                az=2*s.Iy*Math.Min(s.Tw,2*s.Tf)/d.WplY;
                ay=4*s.Tf*s.Iz/d.WplZ;
                Step("Av,el z / y","2 Iy min(tw, 2tf) / Wpl,y   ·   4 tf Iz / Wpl,z",Pair(az,ay)+" mm²");
            }
            else
            {
                az=8*s.Iy*s.Tw/(s.Area*s.H);
                ay=8*s.Iz*s.Tw/(s.Area*s.B);
                Step("Av,el z / y","8 Iy t / (A h)   ·   8 Iz t / (A b)",Pair(az,ay)+" mm²");
            }
            double tz=x.Vz*1000/az, ty=p.Beam.Vy*1000/ay;
            double eq=Math.Sqrt(sig*sig+3*(ty+tz)*(ty+tz));
            Step("σmax","N / A + My / Wel,y + Mz / Wel,z",F(sig)+" MPa");
            Step("τz / τy","Vz / Av,el,z   ·   Vy / Av,el,y",Pair(tz,ty)+" MPa");
            Step("σeq","√[σmax² + 3 (τz + τy)²]",F(eq)+" MPa");
            if(!checkedVz) Check("Vz",x.Vz,az*tauLimit/1000,"kN");
            if(p.Beam.Vy>0) Check("Vy",p.Beam.Vy,ay*tauLimit/1000,"kN");
            Check(T("Forfecare elastică","Elastischer Schub"),ty+tz,tauLimit,"MPa");
            Check("My + Vz · σeq",Math.Sqrt(Math.Pow(x.My*1e6*s.H/(2*s.Iy),2)+3*tz*tz),p.Fy/gamma,"MPa");
            if(p.Beam.Vy>0) Check("Mz + Vy · σeq",Math.Sqrt(Math.Pow(x.Mz*1e6*s.B/(2*s.Iz),2)+3*ty*ty),p.Fy/gamma,"MPa");
            Check("N + My + Mz + V · σeq",eq,p.Fy/gamma,"MPa");
            Reference+=p.Sia?" · (6)":" · (6.1), (6.19–20)";
            Notes+="\n"+T("Anvelopă elastică pentru eforturile combinate. Se însumează maximele.","Elastische Hüllkurve für kombinierte Schnittgrössen. Maxima werden addiert.");
            Scope+=T(" Fără tensiuni transversale locale. Estimare elastică acoperitoare, fără redistribuire plastică.",
                " Ohne lokale Querspannungen. Konservative elastische Abschätzung ohne plastische Umlagerung.");
        }
    }
}
