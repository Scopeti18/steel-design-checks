using System;

namespace SteelDesignChecks
{
    internal sealed partial class Assessment
    {
        private void Elastic(Project p, Section s, CompressionResult c, double gamma)
        {
            Reference = p.Sia ? "§ 5.2 · Tab. 1" : "§ 6.2.1 · § 6.2.6";
            if (s.OpenAsymmetric || c.SectionClass==4)
            {
                Stop(T("Estimarea elastică este disponibilă la platbande și secțiuni dublu simetrice din clasele 1–3.",
                    "Die elastische Abschätzung ist für Flachstahl und doppelsymmetrische Querschnitte der Klassen 1 bis 3 verfügbar."));
                return;
            }
            var x = p.Extra;
            double wy=2*s.Iy/s.H, wz=2*s.Iz/s.B;
            double sig=p.N*1000/s.Area+x.My*1e6/wy+x.Mz*1e6/wz;
            // Bound |Q| by (A/2)*(h/2) and use the web width at the neutral axis.
            // The plate value is the exact elementary rectangular shear factor.
            double width = s.Tube ? 2*s.Tw : s.Tw;
            double av = s.Flat ? 2*s.Area/3 : 4*s.Iy*width/(s.Area*s.H);
            double tau = x.Vz*1000/av;
            double normalLimit = p.Fy/gamma;
            double shearLimit = p.Sia ? (p.Fy==235 ? 135 : p.Fy==275 ? 160 : 205)/gamma : normalLimit/Math.Sqrt(3);
            double vm = Math.Sqrt(sig*sig+3*tau*tau);
            Step("Wel,y / Wel,z","2 Iy / h   ·   2 Iz / b",Pair(wy/1000,wz/1000)+" cm³");
            Step("σ","N/A + My/Wel,y + Mz/Wel,z", F(sig)+" MPa");
            Step("Av,el",s.Flat ? "2 A / 3" : "4 Iy "+(s.Tube?"(2t)":"tw")+" / (A h)    ·    Q ≤ A h / 4", F(av)+" mm²");
            Step("τ","Vz / Av,el", F(tau)+" MPa");
            Step("σv","√(σ² + 3 τ²)",F(vm)+" MPa");
            Step(T("Limite σ / τ","Grenzwerte σ / τ"),p.Sia ? "fy / γM1    ·    τy / γM1" : "fy / γM0    ·    fy / (√3 γM0)",Pair(normalLimit,shearLimit)+" MPa");
            Check("N",p.N,s.Area*normalLimit/1000,"kN");
            Check("My",x.My,wy*normalLimit/1e6,"kNm");
            Check("Mz",x.Mz,wz*normalLimit/1e6,"kNm");
            Check("Vz",x.Vz,av*shearLimit/1000,"kN");
            Check(T("Tensiune von Mises","Vergleichsspannung"),vm,normalLimit,"MPa");
            Notes = "σ ≤ "+F(sig)+" MPa    ·    τ ≤ "+F(tau)+" MPa    ·    σv ≤ "+F(vm)+" MPa\n"+
                T("Estimare elastică pe secțiune. Maximele se cumulează conservator. Pentru compresiune, alege „Stabilitate” pentru calculul barei.",
                    "Elastische Abschätzung mit überlagerten Höchstwerten. Bei Druck den Modus «Stabilität» wählen.");
            Scope += T(" Eforturi în modul, Vz prin centrul de forfecare. Fără voalare la forfecare, torsiune sau interacțiuni de stabilitate.",
                " Beträge, Vz im Schubmittelpunkt. Ohne Schubbeulen, Torsion oder Stabilitätsinteraktion.");
        }

        private void Bolt(Project p)
        {
            Subtitle = p.Count+" × M"+p.Diameter+"   ·   "+p.Grade;
            Tag = T("Șuruburi","Schrauben");
            Reference = p.Sia ? "§ 6.2 · Tab. 16" : "§ 3.6.1 · Tab. 3.4";
            Scope = T("Grup scurt, fără adaosuri. Forță centrică, împărțită egal. Doar forfecarea șurubului. Verifică plăcile, găurile, distanțele, ruperea în bloc, excentricitatea, tracțiunea și alunecarea.",
                "Kurze Verbindung, ohne Futterbleche. Zentrische Gleichverteilung. Nur Abscheren. Bleche, Lochleibung, Abstände, Blockversagen, Exzentrizität, Zug und Gleiten separat prüfen.");
            Input("VEd",Project.Number(p.V)+" kN");
            Input("n / m",p.Count+" / "+p.Planes);
            Input(T("Secțiune","Scherfuge"),p.Threaded ? T("Filet","Gewinde") : T("Tijă netedă","Schaft"));
            Input("γM2",F(Engine.GammaBolt));
            if (p.Unsupported)
            {
                Stop(T("SIA 263, clasa 10.9 pe filet. Coeficientul trebuie confirmat în tabelul 16.",
                    "SIA 263, Klasse 10.9 im Gewinde. Beiwert in Tabelle 16 prüfen."));
                return;
            }
            var b=Engine.Shear(p.Diameter,p.Grade,p.Count,p.Planes,p.Threaded,p.V);
            Input("fub / αv",F(b.Fub)+" MPa / "+F(b.Alpha));
            Step(T("Arie","Fläche"),p.Threaded ? "As · ISO 898-1" : "A = π d² / 4",F(b.Area)+" mm²");
            Step(T("Efort pe șurub","Kraft pro Schraube"),"Fv,Ed = VEd / n",F(b.ForcePerBoltKN)+" kN");
            Step(T("Rezistență pe plan","Pro Scherfuge"),"Fv,Rd,1 = αv fub A / γM2",F(b.PerPlaneKN)+" kN");
            Step(T("Rezistență pe șurub","Pro Schraube"),"Fv,Rd = m Fv,Rd,1",F(b.PerBoltKN)+" kN");
            Check(T("Forfecare pe șurub","Abscheren je Schraube"),b.ForcePerBoltKN,b.PerBoltKN,"kN");
            Notes = "αv = "+F(b.Alpha)+"    ·    fub = "+b.Fub+" MPa    ·    "+T("Găuri normale, fără pretensionare.","Normale Löcher, nicht vorgespannt.");
        }

        private void Weld(Project p)
        {
            var x=p.Extra;
            double area=2*x.Throat*x.Length;
            double fu=x.WeldFy==235?360:x.WeldFy==275?430:510;
            double beta=x.WeldFy==235?0.8:x.WeldFy==275?0.85:0.90;
            double throat=p.Sia?0.6*x.Filler/1.25:fu/(Math.Sqrt(3)*beta*1.25);
            Tag = "90°";
            Subtitle = "2 × a"+F(x.Throat)+" × "+F(x.Length)+" mm  ·  S"+x.WeldFy;
            Reference = p.Sia ? "§ 6.3.2.2 · (87), (88)" : "§ 4.5.3.3 · Tab. 4.1";
            Input("FEd",Project.Number(x.WeldForce)+" kN");
            Input("a / leff",Pair(x.Throat,x.Length)+" mm");
            Input("fy / γM2",x.WeldFy+" MPa / "+F(Engine.GammaBolt));
            if (p.Sia) Input("fuE",F(x.Filler)+" MPa");
            else Input("fu / βw",F(fu)+" MPa / "+F(beta));
            Step("Aw","2 a leff",F(area)+" mm²");
            Step("fw,Rd",p.Sia ? F(0.6)+" fuE / γM2" : "fu / (√3 βw γM2)",F(throat)+" MPa");
            Step("Fw,Rd","Aw fw,Rd",F(area*throat/1000)+" kN");
            Check(T("Gâtul sudurii","Nahtquerschnitt"),x.WeldForce,area*throat/1000,"kN");
            if (p.Sia)
            {
                double contact=Math.Sqrt(2)*x.Throat;
                double result=2*contact*x.Length*0.8*x.WeldFy/1.25/1000;
                Step("smin","√2 a",F(contact)+" mm");
                Step("Fs,Rd","2 smin leff × "+F(0.8)+" fy / γM2",F(result)+" kN");
                Check(T("Contact","Kontaktfläche"),x.WeldForce,result,"kN");
            }
            Notes = T("Două cordoane egale la 90°, catete egale. Forță centrică paralelă cu sudurile. Introdu lungimea eficace a unui singur cordon.",
                "Zwei gleiche, gleichschenklige Kehlnähte bei 90°. Zentrische Kraft parallel zu den Nähten. Wirksame Länge pro Naht.");
            Scope = T("Doar sudurile. Fără excentricitate, rost lung sau oboseală. Confirmă materialele, inclusiv adaosul, contactul, geometria și rezistența pieselor conectate.",
                "Nur Nähte. Ohne Exzentrizität, lange Überlappung oder Ermüdung. Grundwerkstoff, Zusatzwerkstoff, Kontakt, Geometrie und Bauteile separat prüfen.");
        }
    }
}
