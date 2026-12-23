using System;
using System.Collections.Generic;
using System.Linq;

namespace SteelDesignChecks
{
    internal sealed class Utilization
    {
        public string Name, Capacity;
        public double Ratio;
    }

    // One source for the on-screen checks, warnings and the calculation note.
    internal sealed partial class Assessment
    {
        public string Title, Subtitle, Standard, Tag, Summary, Notes = "", Scope = "", Reference = "";
        public bool Blocked, Alert;
        public readonly List<string[]> Inputs = new List<string[]>();
        public readonly List<string[]> Steps = new List<string[]>();
        public readonly List<Utilization> Checks = new List<Utilization>();
        private static string T(string ro,string de) { return L.T(ro,de); }
        private static string F(double x) { return L.F(x,"0.####"); }
        private static string Pair(double y, double z) { return F(y)+" / "+F(z); }
        private void Input(string label, string val) { Inputs.Add(new[] { label, val }); }
        private void Step(string label, string formula, string val) { Steps.Add(new[] { label, formula, val }); }
        private void Check(string label, double load, double capacity, string unit)
        {
            if (!(capacity > 0) || Double.IsInfinity(capacity) || Double.IsNaN(load)) throw new InvalidOperationException("Rd");
            Checks.Add(new Utilization { Name = label, Ratio = load/capacity, Capacity = F(capacity)+" "+unit });
        }
        private void Stop(string note)
        {
            Checks.Clear();
            Alert = Blocked = true;
            Summary = T("Calcul oprit","Berechnung gestoppt");
            Notes = note;
        }

        public static Assessment For(Project p)
        {
            p.Validate();
            var a = new Assessment { Title = p.Title, Standard = p.Code };
            if (p.Stiffener) a.TransverseStiffener(p);
            else if (p.Joint)
            {
                if (p.Extra.Weld) a.Weld(p); else a.Bolt(p);
            }
            else a.Member(p);
            if (!a.Blocked)
            {
                var governing=a.Checks.OrderByDescending(r=>r.Ratio).First();
                double ratio = governing.Ratio;
                if (ratio > 1) { a.Alert = true; a.Summary = T("Rezistență depășită","Widerstand überschritten"); }
                if (a.Summary == null) a.Summary = ratio == 0 ? T("Efort nul","Keine Beanspruchung") :
                    T("Maxim ","Maximal ")+L.Percent(ratio);
                if (p.Stiffener)
                {
                    a.Summary = T("Parțial · ","Teilnachweis · ")+L.Percent(ratio);
                    if(a.PairResult.Load==0) a.Summary=T("Efort nul","Keine Beanspruchung");
                    if(ratio>1) a.Summary=T("Depășire · ","Überschritten · ")+L.Percent(ratio);
                }
                if(!p.Stiffener && !p.Joint && p.Extra.Mode==4 && ratio>0)
                    a.Notes=T("Utilizare maximă la ","Grösste Ausnutzung bei ")+governing.Name+"   ·   "+L.Percent(ratio,true)+"\n"+a.Notes;
            }
            return a;
        }

        private void Member(Project p)
        {
            var s = p.Shape();
            Extra x = p.Extra;
            double gamma = p.Sia ? 1.05 : 1.0;
            bool angle = s.Family == "LNP";
            string axes = angle ? "u/v" : "y/z";
            Subtitle = s.Display+"  ·  S"+p.Fy;
            Tag = s.Flat ? T("Secțiune masivă","Vollquerschnitt") :
                s.Tube ? T("Finisat la cald","Warmgefertigt") : T("Secțiune brută","Bruttoquerschnitt");
            Scope = T("Element prismatic fără găuri. Calcul static, fără incendiu, oboseală sau analiză structurală.",
                "Prismatischer Stab ohne Löcher. Statisch, ohne Brand, Ermüdung oder Tragwerksanalyse.");
            if (s.Flat) Scope += T(" Bară cu margini longitudinale libere. Nu acoperă plăci rezemate pe contur.",
                " Längsränder frei. Keine randgestützten Platten.");
            if (s.Welded) Scope += T(" Secțiune idealizată din trei table. Verifică separat sudurile.", " Idealisiert aus drei Blechen. Nähte separat nachweisen.");
            if (s.Tube) Scope += T(" Profil finisat la cald. Confirmă produsul și oțelul.", " Warmgefertigt. Produkt und Stahlgüte prüfen.");
            Input(s.Flat ? "b / t" : "h / b", (s.Flat ? Pair(s.B,s.H) : Pair(s.H,s.B))+" mm");
            if (!s.Flat) Input("tw / tf / r", Pair(s.Tw,s.Tf)+" / "+F(s.R)+" mm");
            Input("A", F(s.Area)+" mm²");
            Input("Iy / Iz", Pair(s.Iy/10000,s.Iz/10000)+" cm⁴");
            Input("fy / E",p.Fy+" / 210000 MPa");
            Input(p.Sia ? "γM1" : "γM0 / γM1", p.Sia ? F(gamma) : "1 / 1");
            if (s.Flat)
            {
                Step(T("Arie","Fläche"),"A = b × t",F(s.Area)+" mm²");
                Step(T("Inerții","Trägheitsmomente"),"Iy = b t³ / 12     Iz = t b³ / 12",Pair(s.Iy/10000,s.Iz/10000)+" cm⁴");
            }
            if (x.Mode != 3) Input("NEd",Project.Number(p.N)+" kN");
            if (x.Mode == 1)
            {
                Reference = p.Sia ? "§ 5.1.2" : "§ 6.2.3";
                double capacity = s.Area*p.Fy/gamma/1000;
                Step(T("Curgere","Fliessen"),"Npl,Rd = A fy / γM",F(capacity)+" kN");
                Check(T("Întindere brută","Zug brutto"),p.N,capacity,"kN");
                Notes = T("Întindere axială pe secțiunea brută. Verifică separat găurile, secțiunea netă și prinderile.",
                    "Zentrischer Zug am Bruttoquerschnitt. Löcher, Nettoquerschnitt und Anschlüsse separat prüfen.");
                return;
            }
            if (x.Mode == 0 || x.Mode == 4) Input("Lcr "+axes,Project.Number(p.Ly)+" / "+Project.Number(p.Lz)+" m");
            if (x.Mode == 2) Input("My / Mz / Vz",Pair(x.My,x.Mz)+" kNm / "+F(x.Vz)+" kN");
            if (x.Mode == 3) Input("My",F(x.My)+" kNm");
            if (x.Mode == 4)
            {
                Input("My / Mz", Pair(x.My,x.Mz)+" kNm");
                Input("Vy / Vz", Pair(p.Beam.Vy,x.Vz)+" kN");
            }
            var c = Engine.Compression(s,p.Fy,p.Ly,p.Lz,p.Sia);
            Reference = p.Sia ? "§ 4.5.1 · Tab. 5a, 5b, 8" : "§ 6.2.4 · § 6.3.1 · Tab. 5.2, 6.2";
            if (s.Flat)
                Reference = p.Sia ? "§ 4.5.1 · Fig. 7 · Tab. 8" : "§ 6.2.4 · § 6.3.1 · Tab. 6.2";
            else
            {
                Tag = T("Clasa ","Klasse ")+c.SectionClass;
                if (angle && !p.Sia && c.SectionClass==3)
                    Tag=T("Calcul în clasa 3","Ansatz Klasse 3");
                Step(T("Compresiune uniformă","Gleichmässiger Druck"),"ε = √(235 / fy)",F(c.Epsilon));
                if (s.Family=="RRW")
                    Step(T("Pereți plați","Ebene Wandteile"),p.Sia?"c = h - 3t   /   b - 3t":"ri = t     c = h - 4t   /   b - 4t",Pair(c.WebRatio*s.Tw,c.FlangeRatio*s.Tw)+" mm");
                if (s.IShape || s.Family=="UPN")
                    Step(T("Inimă / talpă","Steg / Flansch"),s.IShape?"h - 2(tf + r)    /    (b - tw)/2 - r":"h - 2(tf + r)    /    b - tw - r",Pair(c.WebRatio*s.Tw,c.FlangeRatio*s.Tf)+" mm");
                Step(T("Clasificare","Klassierung"),c.LocalRule,Tag);
            }
            if (x.Mode == 2) { Elastic(p,s,c,gamma); return; }
            if (x.Mode == 3) { Lateral(p,s,c,gamma); return; }
            if (c.Y == null)
            {
                Stop(T("Clasa 4. Este necesară secțiunea eficace. Calculul acesteia nu este disponibil pentru această combinație.",
                    "Klasse 4. Der wirksame Querschnitt für diese Kombination ist noch nicht verfügbar."));
                return;
            }
            if (c.Effective)
            {
                Reference += " · EN 1993-1-5 § 4.4";
                Step("λp / ρ","λp = (c/t) / (56.8 ε)    ρ = (λp - 0.22) / λp²",Pair(c.LambdaP,c.Rho));
                Step(T("Arie eficace","Wirksame Fläche"),"Aeff = A - (1 - ρ) c tw", F(c.DesignArea)+" mm²");
            }
            var y = c.Y; var z = c.Z;
            string a = angle ? "u" : "y", b = angle ? "v" : "z";
            if (angle) Step("Iu / Iv", "Iv = A iv²     Iu = Iy + Iz - Iv",Pair(y.Radius*y.Radius*s.Area/10000,z.Radius*z.Radius*s.Area/10000)+" cm⁴");
            string ar = c.Effective ? "Aeff" : "A";
            Step(T("Secțiune","Querschnitt"), "Nc,Rd = "+ar+" fy / "+(p.Sia?"γM1":"γM0"),F(c.GrossKN)+" kN");
            Step("i  "+axes,"i = √(I / A)",Pair(y.Radius,z.Radius)+" mm");
            Step("λ  "+axes,"λ = Lcr / i",Pair(y.Slenderness,z.Slenderness));
            Step("Ncr  "+axes, "Ncr = π² E I / Lcr²",Pair(y.CriticalKN,z.CriticalKN)+" kN");
            Step("λ̄  "+axes, "λ̄ = √("+ar+" fy / Ncr)", Pair(y.Lambda,z.Lambda));
            Step("α  "+axes,T("Curbe ","Knicklinien ")+y.Curve+" / "+z.Curve,Pair(y.Alpha,z.Alpha));
            Step("Φ  "+axes,"Φ = [1 + α (λ̄ - "+F(0.2)+") + λ̄²] / 2",Pair(y.Phi,z.Phi));
            Step("χ  "+axes,"χ = min(1, 1 / [Φ + √(Φ² - λ̄²)])",Pair(y.Chi,z.Chi));
            Step("Nb,Rd  "+axes,"Nb,Rd = χ "+ar+" fy / γM1",Pair(y.ResistanceKN,z.ResistanceKN)+" kN");
            Check(c.Effective ? T("Secțiune eficace","Wirksamer Querschnitt") : T("Secțiune brută","Bruttoquerschnitt"),p.N,c.GrossKN,"kN");
            Check(T("Flambaj ","Knicken ")+a+"  ·  "+T("curba ","Linie ")+y.Curve,p.N,y.ResistanceKN,"kN");
            Check(T("Flambaj ","Knicken ")+b+"  ·  "+T("curba ","Linie ")+z.Curve,p.N,z.ResistanceKN,"kN");
            Notes = c.LocalSummary + (c.Effective ? "   Aeff = "+F(c.DesignArea)+" mm²" : "")+
                "\nχ ("+axes+") = "+Pair(y.Chi,z.Chi)+"     λ ("+axes+") = "+Pair(y.Slenderness,z.Slenderness);
            if (p.Sia && (x.Mode!=4 || p.N>0))
            {
                double max = Math.Max(y.Slenderness,z.Slenderness);
                Step(T("Element principal","Haupttragglied"),"max λ ≤ 200",F(max));
                if (max>200)
                {
                    Alert = true;
                    Summary = T("Zveltețe depășită","Schlankheit überschritten");
                    Notes += "\n"+T("Zveltețea maximă depășește 200.","Maximale Schlankheit über 200.");
                }
                if (s.Family=="IPE") Notes += "\n"+T("Confirmă curbele în figura 7 din SIA 263.","Knicklinien gemäss Figur 7 der SIA 263 prüfen.");
            }
            if (x.Mode==4) { Combined(p,s,c,gamma); return; }
            Scope += T(" Numai flambaj prin încovoiere, fără răsucire sau excentricități.",
                " Nur Biegeknicken, ohne Torsion oder Exzentrizität.");
            if (s.OpenAsymmetric)
                Notes += "\n"+T("Rezultat parțial. Verifică flambajul prin încovoiere-răsucire și excentricitatea prinderii.",
                    "Teilnachweis. Biegedrillknicken und Anschluss-Exzentrizität gesondert prüfen.");
        }
    }
}
