using System;

namespace SteelDesignChecks
{
    // Two aligned, full-depth flat plates, bearing against the loaded flange.
    // Engineering units here are mm, MPa, kN. The reference web is assessed
    // separately and provides no deduction from the force in the stiffeners.
    internal sealed class StiffenerPair
    {
        internal readonly double Hw,Length,Strip,Area,Inertia,Contact,LocalLimit,TorsionLimit;
        internal readonly double WeldLength,EffectiveLength,LongFactor,WeldStrength,WeldResistance,InterfaceResistance;
        internal readonly double Fu,Beta,Load,Gamma;
        internal readonly Axis Buckling;

        internal StiffenerPair(Project p,Section s,double ts)
        {
            var r=p.Rib;
            double fy=p.Fy, tw=s.Tw, bs=r.Width, eps=Math.Sqrt(235/fy);
            Hw=s.H-2*s.Tf;
            Length=r.K*(p.Sia?s.H-s.Tf:Hw);
            Gamma=p.Sia?1.05:1;
            Load=r.Force+r.Additional;
            LocalLimit=14*eps;
            TorsionLimit=Math.Sqrt(Engine.E/(5.3*fy));
            // Isolated rib. Use only a symmetric web strip available on both sides
            // of its centreline. No contribution from welds, radii or flanges.
            Strip=p.Sia?(r.Support?12:25)*tw:30*eps*tw;
            if(r.Support) Strip=Math.Min(Strip,2*r.Edge);
            Area=2*bs*ts+Strip*tw;
            Inertia=ts*(Math.Pow(tw+2*bs,3)-Math.Pow(tw,3))/12+Strip*Math.Pow(tw,3)/12;
            Buckling=Engine.Buckling(Area,Inertia,fy,Length/1000,"c",Gamma,Area);
            Contact=2*(bs-r.Cut)*ts*fy/Gamma/1000;
            WeldLength=Hw-2*r.Cut;
            EffectiveLength=WeldLength-2*r.Throat;
            LongFactor=p.Sia?1:Math.Max(.6,Math.Min(1,1.1-WeldLength/17000));
            Fu=fy==235?360:fy==275?430:510;
            Beta=fy==235?.80:fy==275?.85:.90;
            WeldStrength=p.Sia?.6*r.Filler/Engine.GammaBolt:Fu/(Math.Sqrt(3)*Beta*Engine.GammaBolt);
            WeldResistance=4*r.Throat*EffectiveLength*LongFactor*WeldStrength/1000;
            InterfaceResistance=4*Math.Sqrt(2)*r.Throat*EffectiveLength*.8*fy/Engine.GammaBolt/1000;
        }
        internal static int Minimum(Project p,Section s)
        {
            var r=p.Rib;
            if(r.Force+r.Additional<=0) return 0;
            for(int t=3;t<=40 && t<=r.Width;t++)
            {
                if(t<r.Throat || (r.Support && t>2*r.Edge)) continue;
                var trial=new StiffenerPair(p,s,t);
                if(r.Width/t>trial.LocalLimit || (!p.Sia && r.Width/t>trial.TorsionLimit)) continue;
                if(trial.Load>Math.Min(trial.Contact,Math.Min(trial.Buckling.ResistanceKN,trial.WeldResistance))) continue;
                if(p.Sia && (trial.Load>trial.InterfaceResistance || trial.Buckling.Slenderness>Engine.SiaLambdaLimit)) continue;
                return t;
            }
            return 0;
        }
    }

    internal sealed partial class Assessment
    {
        internal StiffenerPair PairResult;
        internal double BareWeb;
        internal int SuggestedThickness;

        private void TransverseStiffener(Project p)
        {
            var r=p.Rib;
            var s=p.Shape();
            Subtitle=s.Display+"  ·  S"+p.Fy;
            Tag=r.Both?T("Două plăci","Steifenpaar"):T("O placă","Einseitig");
            Reference=p.Sia?"SIA 263:2013 § 4.5, 4.6.2–5, 6.3.2.2.":"EN 1993-1-5:2006 + A1:2017 § 6, 9.1, 9.2.1(8), 9.4. EN 1993-1-1:2005 § 6.3.1. EN 1993-1-8:2005 § 4.5, 4.11.";
            Scope=T("Model static parțial. Plăci simetrice izolate pe toată înălțimea, același oțel, contact ajustat pe talpa încărcată, capete menținute lateral. Verifică separat reazemul, tălpile, sudurile la tălpi, panoul la forfecare, eforturile excentrice, interacțiunile și oboseala.",
                "Statischer Teilnachweis. Einzelnes symmetrisches Steifenpaar über die volle Höhe, gleicher Stahl, passgenauer Kontakt am belasteten Flansch, seitlich gehaltene Enden. Auflager, Flansche, Flanschnähte, Schubfeld, Exzentrizität, Interaktionen und Ermüdung gesondert prüfen.");
            string issue=r.GeometryIssue(s);
            if(issue!=null) { Stop(issue); return; }
            double hw=s.H-2*s.Tf;
            if(r.Bearing<=0 || (!p.Sia && r.Bearing>hw))
            {
                Stop(p.Sia?T("Introdu lungimea de aplicare ss > 0.","Lasteinleitungslänge ss > 0 eingeben."):
                    T("Pentru comparația EC3 alege 0 < ss ≤ hw = ","Für den EC3-Vergleich gilt 0 < ss ≤ hw = ")+F(hw)+" mm.");
                return;
            }
            if(r.Support && 2*r.Edge<Math.Max(r.Bearing,r.Thickness))
            { Stop(T("Distanța d de la axa forței la capăt trebuie să fie ≥ max(ss, ts) / 2.","Randabstand d ab Lastachse muss ≥ max(ss, ts) / 2 sein.")); return; }
            if(r.K<.75)
            { Stop(T("Alege k ≥ 0.75. Confirmă blocajele laterale.","k ≥ 0.75 eingeben. Seitliche Halterungen prüfen.")); return; }
            if(p.Sia && (r.Filler<300 || r.Filler>1000 || r.Stress>p.Fy/1.05))
            { Stop(T("Pentru SIA alege 300 ≤ fuE ≤ 1000 MPa și σx,Ed ≤ fy / 1.05.","Für SIA gilt 300 ≤ fuE ≤ 1000 MPa und σx,Ed ≤ fy / 1.05.")); return; }

            Input("h / b",Pair(s.H,s.B)+" mm");
            Input("tw / tf / r",Pair(s.Tw,s.Tf)+" / "+F(s.R)+" mm");
            Input("FEd / ΔNEd",Pair(r.Force,r.Additional)+" kN");
            Input(r.Support?"ss / d":"ss",(r.Support?Pair(r.Bearing,r.Edge):F(r.Bearing))+" mm");
            Input("bs / ts / c",Pair(r.Width,r.Thickness)+" / "+F(r.Cut)+" mm");
            Input("a / k",F(r.Throat)+" mm / "+F(r.K));
            Input("fy / E",p.Fy+" / 210000 MPa");
            Input("γM1 / γM2",p.Sia?"1.05 / 1.25":"1.00 / 1.25");
            if(p.Sia) Input("σx,Ed / fuE",Pair(r.Stress,r.Filler)+" MPa");
            else Input("γM0","1.00");
            Topic(T("Inimă fără rigidizare","Unversteifter Steg"));
            BareWeb=p.Sia?WebSia(p,s):WebEC3(p,s);
            if(!(BareWeb>0)) { Stop(T("Comparația cu inima nerigidizată este în afara domeniului.","Vergleich mit dem unversteiften Steg ausserhalb des Anwendungsbereichs.")); return; }
            Step(T("Comparație separată","Separater Vergleich"),"FEd / FRd",L.Percent(r.Force/BareWeb,true));
            if(!r.Both)
            {
                Stop(T("O singură placă introduce excentricitate. Este necesară interacțiunea N–M. Se afișează numai geometria și comparația fără placă. Pentru calculul centric alege două plăci simetrice.",
                    "Eine einseitige Steife wirkt exzentrisch. N–M-Interaktion erforderlich. Nur Geometrie und Vergleich ohne Steife. Für zentrischen Druck ein symmetrisches Paar wählen."));
                return;
            }
            var m=PairResult=new StiffenerPair(p,s,r.Thickness);
            var axis=m.Buckling;
            Topic(T("Pereche de rigidizări","Steifenpaar"));
            Step("NEd","FEd + ΔNEd",F(m.Load)+" kN");
            Step("hw / Lcr",p.Sia?"h - 2 tf   /   k (h - tf)":"h - 2 tf   /   k hw",Pair(hw,m.Length)+" mm");
            Step("ε / bs/ts","√(235 / fy)   /   bs / ts",Pair(Math.Sqrt(235.0/p.Fy),r.Width/r.Thickness));
            Step("bw",p.Sia?(r.Support?"min(12 tw, 2 d)":"25 tw"):(r.Support?"min(30 ε tw, 2 d)":"30 ε tw"),F(m.Strip)+" mm");
            Step("A","2 bs ts + bw tw",F(m.Area)+" mm²");
            Step(T("Limita plăcii","Grenze der Steife"),"bs / ts ≤ 14 ε",F(m.LocalLimit));
            Step("I","[ts ((2 bs + tw)³ - tw³) + bw tw³] / 12",F(m.Inertia/1e4)+" cm⁴");
            Step("i / λ","√(I / A)   ·   Lcr / i",F(axis.Radius)+" mm / "+F(axis.Slenderness));
            Step("Ncr","π² E I / Lcr²",F(axis.CriticalKN)+" kN");
            Step("λrel / φ","√(A fy / Ncr)   ·   0.5 [1 + 0.49 (λrel - 0.2) + λrel²]",Pair(axis.Lambda,axis.Phi));
            Step("χ / Nb,Rd","min(1, 1 / (φ + √(φ² - λrel²)))   ·   χ A fy / γM1",Pair(axis.Chi,axis.ResistanceKN)+" kN");
            Step(T("Contact net","Nettokontakt"),"2 (bs - c) ts fy / "+(p.Sia?"γM1":"γM0"),F(m.Contact)+" kN");
            if(!p.Sia) Step(T("Limită la răsucire","Drillknickgrenze"),"bs / ts ≤ √(E / (5.3 fy))",F(m.TorsionLimit));
            Topic(T("Suduri la inimă","Stegnähte"));
            Step("L / leff","hw - 2 c   /   L - 2 a",Pair(m.WeldLength,m.EffectiveLength)+" mm");
            if(!p.Sia)
            {
                Step("fu / βw","EN 1993-1-8 · Tab. 4.1",F(m.Fu)+" MPa / "+F(m.Beta));
                Step("βLw,2","max(0.6, min(1, 1.1 - L / 17000))",F(m.LongFactor));
            }
            Step("fw,Rd",p.Sia?"0.6 fuE / γM2":"fu / (√3 βw γM2)",F(m.WeldStrength)+" MPa");
            Step("Fw,Rd",p.Sia?"4 a leff fw,Rd":"4 a leff fw,Rd βLw,2",F(m.WeldResistance)+" kN");
            if(p.Sia) Step("Fs,Rd","4 √2 a leff × 0.8 fy / γM2",F(m.InterfaceResistance)+" kN");
            Check(T("Placă · bs/ts","Steife · bs/ts"),r.Width/r.Thickness,m.LocalLimit,"");
            if(!p.Sia) Check(T("Răsucire · bs/ts","Drillknicken · bs/ts"),r.Width/r.Thickness,m.TorsionLimit,"");
            else Check(T("Zveltețe · Lcr/i","Schlankheit · Lcr/i"),axis.Slenderness,Engine.SiaLambdaLimit,"");
            Check(T("Contact pe talpă","Flanschkontakt"),m.Load,m.Contact,"kN");
            Check(T("Flambaj · curba c","Knicken · Kurve c"),m.Load,axis.ResistanceKN,"kN");
            Check(T("Suduri la inimă","Stegnähte"),m.Load,m.WeldResistance,"kN");
            if(p.Sia) Check(T("Contact suduri","Nahtkontakt"),m.Load,m.InterfaceResistance,"kN");
            SuggestedThickness=StiffenerPair.Minimum(p,s);
            Notes=T("Forță centrică integrală plus ΔNEd din forfecare, repartizată uniform pe patru cordoane. Confirmă lungimea de flambaj și contactul.",
                "Volle zentrische Last plus ΔNEd aus Schub, gleichmässig auf vier Nähte verteilt. Knicklänge und Kontakt prüfen.");
            if(m.Load==0) Notes=T("Introdu o forță de calcul. Sunt relevante doar limitele geometrice.","Bemessungskraft eingeben. Nur geometrische Grenzen sind massgebend.");
            else Step(T("Grosime orientativă","Dickenwahl"),T("Prima grosime întreagă admisă, 3–40 mm, cu a fix","Erste passende ganze Dicke, 3–40 mm, a fest"),
                SuggestedThickness>0?SuggestedThickness+" mm":T("Nicio soluție","Keine Lösung"));
            Notes+=T(" Verifică separat tălpile, sudurile la tălpi și panoul la forfecare.",
                " Flansche, Flanschnähte und Schubfeld separat prüfen.");
            if(p.Sia) Notes+=T(" Curba c este o ipoteză. Estimarea fără plăci folosește relația (15), de confirmat în SIA 263:2013.",
                " Knickkurve c angenommen. Gleichung (15) für den unversteiften Steg in SIA 263:2013 bestätigen.");
            if(r.Width/r.Thickness>m.LocalLimit) Notes+=T(" Placa este zveltă. Rezistențele pe aria brută nu sunt utilizabile.",
                " Schlanke Steife. Widerstände mit Bruttofläche nicht anwendbar.");
            Scope+=T(" Limita bs/ts este 14ε. Banda de inimă este limitată simetric la capăt. Verifică distanța până la rigidizările vecine.",
                " Grenze bs/ts = 14ε. Symmetrische Begrenzung des Stegstreifens am Ende. Abstand zu benachbarten Steifen prüfen.");
        }
    }
}
