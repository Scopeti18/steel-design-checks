using System;

namespace SteelDesignChecks
{
    internal sealed partial class Assessment
    {
        // SIA 263:2013 §§4.6.2–4.6.3. Single transverse compressive force.
        // Estimate for the web alone before adding a stiffener. Return kN.
        private double WebSia(Project p, Section s)
        {
            const double gamma = 1.05;
            var r = p.Rib;
            double fy = p.Fy, tf = s.Tf, tw = s.Tw, h0 = s.H-tf;
            Scope += T(" Inimă fără rigidizare. Forță pe o singură talpă, cu deplasarea laterală și rotirea locală împiedicate. Confirmă (15) în normă. Verifică separat piesa de contact și sudurile.",
                " Unversteifter Steg. Last an einem Flansch, seitliche Verschiebung und örtliche Verdrehung verhindert. (15) in der Norm prüfen. Anschlussteil und Schweissnähte separat nachweisen.");

            // A longitudinal compressive stress above the design yield strength
            // cannot be justified by a positive value of beta4 alone.
            if (!(r.Stress >= 0 && r.Stress <= fy/gamma))
            {
                Step("σx,Ed","0 ≤ σx,Ed ≤ fy / γM1",T("În afara domeniului","Ausserhalb des Bereichs"));
                return 0;
            }

            double nominal = r.Bearing+10*tf;
            Step(T("Difuzia forței","Lastausbreitung"),"l0 = ss + 10 tf",F(nominal)+" mm");
            // Geometric cap on (14) at the free edge, independent of the
            // end reduction in §4.6.3.2 for the instability check (15).
            double length = r.Support ? Math.Min(nominal,nominal/2+r.Edge) : nominal;
            if (length < nominal)
                Step(T("Limită geometrică","Geometrische Grenze"),"l = min(l0, ss / 2 + 5 tf + d)",F(length)+" mm");
            double f14 = length*tw*fy/gamma/1000;
            Step(T("Plastificare (14)","Fliessen (14)"),
                "F14 = "+(length < nominal ? "l" : "l0")+" tw fy / γM1",F(f14)+" kN");

            double beta1 = Math.Min(1.25,Math.Pow(s.B/(10*tf),.25));
            double beta2 = Math.Max(1,Math.Sqrt(60*tw/h0));
            double beta3 = Math.Min(1.5,1+r.Bearing/h0);
            double beta4 = Math.Min(1,1.5-r.Stress*gamma/fy);
            double k = r.Support ? Math.Min(1,.5+r.Edge/s.H) : 1;
            Step("β1 / β2","min(1.25, (b / (10 tf))^0.25)   ·   max(1, √(60 tw / (h - tf)))",Pair(beta1,beta2));
            Step("β3 / β4","min(1.5, 1 + ss / (h - tf))   ·   min(1, 1.5 - σx,Ed γM1 / fy)",Pair(beta3,beta4));
            Step("k  ·  § 4.6.3.2",r.Support ? "min(1, 0.5 + d / h)" : "d ≥ h / 2",F(k));
            double f0 = .5*tw*tw*fy/gamma*Math.Sqrt(Engine.E*tf/(fy*tw))/1000;
            double f15 = k*f0*beta1*beta2*beta3*beta4;
            Step("F0","0.5 tw² fy √(E tf / (fy tw)) / γM1",F(f0)+" kN");
            Step(T("Stabilitate (15)","Stabilität (15)"),"F15 = k F0 β1 β2 β3 β4",F(f15)+" kN");
            double resistance = Math.Min(f14,f15);
            Step(T("Inimă nerigidizată","Unversteifter Steg"),"FRd = min(F14, F15)",F(resistance)+" kN");
            return resistance;
        }
    }
}
