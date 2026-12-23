using System;
using System.Collections.Generic;

namespace SteelDesignChecks
{
    internal sealed partial class Assessment
    {
        public double Mcr, Mby, MyRd, MzRd;
        public readonly Dictionary<int,string> Topics = new Dictionary<int,string>();
        private void Topic(string title) { Topics[Steps.Count]=title; }
        private void Ratio(string label,double value)
        {
            if (!(value>=0 && value<=Double.MaxValue)) throw new InvalidOperationException("η");
            Checks.Add(new Utilization {Name=label,Ratio=value,Capacity="η ≤ 1"});
        }

        private bool Bending(Project p,Section s,CompressionResult c,double gamma)
        {
            var d=s.IShape ? CriticalMoment.Properties(s) : null;
            var b=p.Beam;
            bool single=p.Extra.Mode==3;
            bool torque=!single && !p.Sia && s.IShape && p.N>0 && !b.Braced;
            bool lateral=(single || p.Extra.My>0) && (s.IShape || s.Family=="RRW" && s.H!=s.B);
            if(s.IShape && (s.Iy<s.Iz || s.H<=2*s.Tf || (s.Welded && (s.Tw>s.B/2 || s.Tf>s.B/2))))
            {
                Stop(T("Geometrie I în afara metodei. Axa y trebuie să fie axa tare și tălpile trebuie să fie distincte.",
                    "I-Geometrie ausserhalb des Verfahrens. Die starke Achse muss y sein, mit getrennten Flanschen."));
                return false;
            }
            if (!single) Topic(T("Încovoiere","Biegung"));
            double welY=2*s.Iy/s.H, welZ=2*s.Iz/s.B;
            bool plastic=s.IShape && c.SectionClass<=2;
            double wy=plastic?d.WplY:welY, wz=plastic?d.WplZ:welZ;
            Step("Wel,y / Wel,z","2 Iy / h   ·   2 Iz / b",Pair(welY/1000,welZ/1000)+" cm³");
            if(plastic) Step("Wpl,y / Wpl,z",s.Welded?T("Trei table dreptunghiulare","Drei Rechteckbleche"):T("Catalog de profile","Profiltabelle"),Pair(wy/1000,wz/1000)+" cm³");
            MyRd=wy*p.Fy/1e6/gamma; MzRd=wz*p.Fy/1e6/gamma; Mby=MyRd;
            Step("My,Rd / Mz,Rd", (plastic?"Wpl":"Wel")+" fy / "+(p.Sia?"γM1":"γM0"),Pair(MyRd,MzRd)+" kNm");
            Check("My",p.Extra.My,MyRd,"kNm");
            if(!single) Check("Mz",p.Extra.Mz,MzRd,"kNm");
            if(lateral || torque || s.IShape && b.Braced && !single) Input(T("Rezemare / Mcr","Lagerung / Mcr"),L.Methods[b.Method]);
            if((s.IShape || lateral) && b.Braced)
            {
                Step("χLT",T("Blocaj lateral și torsional continuu","Durchgehende Seiten- und Drehhalterung"),"1");
                Scope+=T(" Blocaj continuu la deplasare laterală și răsucire, de justificat separat."," Durchgehende Seiten- und Drehhalterung separat belegen.");
                return true;
            }
            if(lateral && !s.IShape && (b.Automatic || p.Sia))
            {
                Stop(T("RRW dreptunghiular cu My. Pentru EC3 introdu Mcr separat sau justifică blocajul continuu. Pentru SIA este necesar blocaj continuu.",
                    "Rechteckiges RRW mit My. Für EC3 Mcr separat eingeben oder durchgehende Halterung belegen. Bei SIA ist die durchgehende Halterung erforderlich."));
                return false;
            }
            if(torque || lateral && b.Automatic)
            {
                if(b.Lb<=0)
                {
                    Stop(b.Automatic?T("Introdu Lb între furci, în metri.","Lb zwischen Gabellagern in Metern eingeben."):
                        T("Introdu LT pentru flambajul prin răsucire, în metri.","Wirksame Drillknicklänge LT in Metern eingeben."));
                    return false;
                }
                if(s.Welded && (s.Tf>s.B/5 || s.Tw>(s.H-2*s.Tf)/5))
                {
                    Stop(T("Aproximația It pentru I sudat cere pereți subțiri. Verifică separat secțiunea masivă.",
                        "Die It-Näherung für geschweisste I-Profile setzt dünne Bleche voraus. Dickwandige Querschnitte separat prüfen."));
                    return false;
                }
                Input(b.Automatic?(torque?"Lb = LT":"Lb"):"LT",Project.Number(b.Lb)+" m");
                Step("It / Iw",s.Welded?"It ≈ Σ b t³ / 3   ·   Iw ≈ Iz (h - tf)² / 4":T("Catalog de profile","Profiltabelle"),Pair(d.It/1e4,d.Iw/1e6)+" cm⁴ / cm⁶");
                Step("G",T("Modul de elasticitate transversal","Schubmodul"),"81000 MPa");
                if(s.Welded) Scope+=T(" It și Iw aproximative pentru pereți subțiri."," It und Iw näherungsweise für dünnwandige Bleche.");
                if(torque)
                {
                    double i02=(s.Iy+s.Iz)/s.Area, length=b.Lb*1000;
                    double ncr=(CriticalMoment.G*d.It+Math.PI*Math.PI*Engine.E*d.Iw/(length*length))/i02/1000;
                    double lambdaT=Math.Sqrt(s.Area*p.Fy/(1000*ncr));
                    double phiT=(1+c.Z.Alpha*(lambdaT-0.2)+lambdaT*lambdaT)/2;
                    double chiT=Math.Min(1,1/(phiT+Math.Sqrt(phiT*phiT-lambdaT*lambdaT)));
                    if(!lateral && b.Automatic)
                        Scope+=T(" LT = Lb între reazeme tip furcă, deplanare liberă."," LT = Lb zwischen Gabellagern, freie Verwölbung.");
                    Step("Ncr,T","(G It + π² E Iw / LT²) / (iy² + iz²)",F(ncr)+" kN");
                    Step("λ̄T / χT","λ̄T = √(A fy / Ncr,T)    ·    αT = αz",Pair(lambdaT,chiT));
                    Step("Nb,T,Rd","χT A fy / γM1",F(chiT*c.GrossKN)+" kN");
                    Check(T("Flambaj prin răsucire","Drillknicken"),p.N,chiT*c.GrossKN,"kN");
                    Reference+=" · § 6.3.1.4";
                }
            }
            if(!lateral)
            {
                if(p.Extra.My>0) Step("χLT",T("Tub circular sau pătrat","Rund- oder Quadratrohr"),"1");
                return true;
            }
            if(b.Automatic)
            {
                double psi=b.Method==2?b.Psi:1;
                double c1=CriticalMoment.Factor(Math.Max(0,b.Method-2),psi);
                if(b.Method==2) Input("ψ",Project.Number(psi));
                Step("C1",b.Method<=2?"SN003b  ·  Tab. 3.1    ψ = "+F(psi):"SN003b  ·  Tab. 3.2",F(c1));
                Mcr=CriticalMoment.Calculate(s,b.Lb,c1);
                Step("Pz","π² E Iz / Lb²",F(Math.PI*Math.PI*Engine.E*s.Iz/(1e9*b.Lb*b.Lb))+" kN");
                Step("Mcr","C1 Pz √(Iw / Iz + G It / Pz)",F(Mcr)+" kNm");
                Scope+=T(" Furci la capete, deplanare liberă. k = kw = 1. Sarcină prin centrul de forfecare, zg = 0.",
                    " Gabellager mit freier Verwölbung. k = kw = 1. Last im Schubmittelpunkt, zg = 0.");
                if(b.Method>=3) Scope+=T(" Grindă simplu rezemată, momente nule la capete."," Einfach gelagerter Träger ohne Endmomente.");
                if(b.Method==2) Scope+=T(" C1 interpolat liniar între valorile tabelate."," C1 zwischen Tabellenwerten linear interpoliert.");
                Reference+=" · NCCI SN003b (3)";
            }
            else
            {
                Mcr=p.Extra.Mcr;
                if(Mcr<=0)
                {
                    Stop(T("Introdu Mcr pozitiv sau selectează o schemă automată compatibilă cu rezemările și sarcinile.",
                        "Positives Mcr eingeben oder ein passendes automatisches Last- und Lagerungsmodell wählen."));
                    return false;
                }
                Input("Mcr",Project.Number(Mcr)+" kNm");
                Scope+=T(" Mcr furnizat extern. Confirmă rezemările, diagrama și înălțimea aplicării sarcinii.",
                    " Externes Mcr. Lagerung, Momentenverlauf und Lastangriffshöhe prüfen.");
            }
            double alpha=p.Sia ? (s.Welded?0.49:0.21) : !s.IShape ? 0.76 :
                s.Welded ? (s.H/s.B<=2?0.49:0.76) : (s.H/s.B<=2?0.21:0.34);
            double start=p.Sia?0.4:0.2;
            double lambda=Math.Sqrt(wy*p.Fy/1e6/Mcr);
            double phi=(1+alpha*(lambda-start)+lambda*lambda)/2;
            double chi=Math.Min(1,1/(phi+Math.Sqrt(phi*phi-lambda*lambda)));
            Mby=chi*MyRd;
            string code=p.Sia?"D":"LT";
            Step("λ̄"+code+" / α"+code,"√(Wy fy / Mcr)   ·   α"+code,Pair(lambda,alpha));
            Step("Φ"+code+" / χ"+code,"[1 + α (λ̄ - "+F(start)+") + λ̄²] / 2   ·   min(1, 1 / [Φ + √(Φ² - λ̄²)])",Pair(phi,chi));
            Step(p.Sia?"MD,Rd":"Mb,Rd","χ"+code+" Wy fy / γM1",F(Mby)+" kNm");
            Check(T("Deversare","Biegedrillknicken"),p.Extra.My,Mby,"kNm");
            Notes+=(Notes==""?"":"\n")+"Mcr = "+F(Mcr)+" kNm    ·    χ"+code+" = "+F(chi);
            Reference+=p.Sia?" · § 4.5.2":" · § 6.3.2.2";
            return true;
        }

        private void Lateral(Project p,Section s,CompressionResult c,double gamma)
        {
            if(!s.IShape || c.SectionClass==4)
            {
                Stop(T("Deversarea separată cere un profil I/H dublu simetric din clasele 1–3.",
                    "Separater Kippnachweis nur für doppelsymmetrische I/H-Profile der Klassen 1 bis 3."));
                return;
            }
            if(Bending(p,s,c,gamma)) Scope+=T(" Numai My."," Nur My.");
        }
    }
}
