using System;

namespace SteelDesignChecks
{
    internal sealed partial class Assessment
    {
        // Comparison only, before fitting the bearing stiffeners. Units mm, MPa, kN.
        private double WebEC3(Project p, Section s)
        {
            const double gammaM1 = 1.0;
            var r = p.Rib;
            bool end = r.Support;
            double fy = p.Fy, tf = s.Tf, tw = s.Tw, hw = s.H - 2 * tf;
            double ss = r.Bearing, c = end ? r.Edge - ss / 2 : 0;
            if (p.Sia || !s.IShape || !(ss > 0 && ss <= hw && c >= 0) || double.IsInfinity(c))
            {
                Step(T("Inimă nerigidizată", "Unversteifter Steg"),
                    "EC3 · I/H · 0 < ss ≤ hw" + (end ? " · d ≥ ss / 2" : ""),
                    T("În afara domeniului", "Ausserhalb des Bereichs"));
                return 0;
            }

            Scope += T(" Comparație după EN 1993-1-5:2006 + A1:2017 §6. O singură forță pe o talpă, contact paralel pe ss. Talpa comprimată este stabilizată lateral. Fără rigidizări longitudinale. Interacțiunile cu M, N și V se verifică separat.",
                       " Vergleich nach EN 1993-1-5:2006 + A1:2017 §6. Eine Einzellast auf einem Flansch, paralleler Kontakt über ss. Druckflansch seitlich gehalten. Keine Längssteifen. Interaktion mit M, N und V separat prüfen.");

            // Fig. 6.1, types (a) and (c). For a remote load the panel length a
            // is unknown. Use the lower bound of 6 + 2(hw/a)², assuming a >= ly.
            double kF = end ? Math.Min(6, 2 + 6 * (ss + c) / hw) : 6;
            double fcr = .9 * kF * Engine.E * tw * tw * tw / hw;
            double le = end ? Math.Min(ss + c, kF * Engine.E * tw * tw / (2 * fy * hw)) : 0;
            double m1 = s.B / tw;
            // EN 1993-1-5:2006 + A1:2017, 6.5. Same steel in web and flanges.
            // A1 requires all three candidate lengths at a free end, including (6.10).
            Func<double,double> l1 = m => ss + 2 * tf * (1 + Math.Sqrt(m1 + m));
            Func<double,double> l2 = m => le + tf * Math.Sqrt(m1 / 2 + (le / tf) * (le / tf) + m);
            Func<double,double> l3 = m => le + tf * Math.Sqrt(m1 + m);
            Func<double,double> length = m => end ? Math.Min(l1(m), Math.Min(l2(m), l3(m))) : l1(m);
            double ly0 = length(0);
            double lambda0 = Math.Sqrt(ly0 * tw * fy / fcr);
            // Start on the lower branch. If lambda0 > 0.5, the added m2 can only
            // increase ly and lambda, so a single recomputation satisfies (6.9).
            double m2 = lambda0 > .5 ? .02 * (hw / tf) * (hw / tf) : 0;
            double ly = length(m2);
            double lambda = Math.Sqrt(ly * tw * fy / fcr);
            double chi = Math.Min(1, .5 / lambda);
            double effective = chi * ly;

            if (end)
            {
                Step(T("Capăt · tip c", "Trägerende · Typ c"), "hw = h - 2 tf   ·   cF = d - ss / 2", Pair(hw, c) + " mm");
                Step("kF · Fig. 6.1", "min(6, 2 + 6 (ss + cF) / hw)", F(kF));
                Step("le · (6.13)", "min(ss + cF, kF E tw² / (2 fy hw))", F(le) + " mm");
            }
            else
            {
                Scope += T(" Tip a departe de capete, cu distanța dintre rigidizările transversale aF ≥ ly.",
                           " Typ a fern der Trägerenden, Quersteifenabstand aF ≥ ly.");
                Step(T("În câmp · tip a", "Im Feld · Typ a"), "hw = h - 2 tf   ·   kF = 6 ≤ 6 + 2 (hw / aF)²", F(hw) + " mm");
            }
            Step("Fcr · (6.5)", "0.9 kF E tw³ / hw", F(fcr / 1000) + " kN");
            Step("ly,0 / λF,0", "ly(m2 = 0)   ·   √(ly,0 tw fy / Fcr)", F(ly0) + " mm / " + F(lambda0));
            Step("m1 / m2 · (6.8–9)", "b / tw   ·   " +
                (m2 > 0 ? "0.02 (hw / tf)²   ·   λF,0 > 0.5" : "0   ·   λF,0 ≤ 0.5"), Pair(m1, m2));
            Step("l1 · (6.10)", "ss + 2 tf (1 + √(m1 + m2))", F(l1(m2)) + " mm");
            if (end)
            {
                Step("l2 · (6.11)", "le + tf √(m1 / 2 + (le / tf)² + m2)", F(l2(m2)) + " mm");
                Step("l3 · (6.12)", "le + tf √(m1 + m2)", F(l3(m2)) + " mm");
            }
            Step("ly / Leff", (end ? "ly = min(l1, l2, l3)" : "ly = l1") + "   ·   Leff = χF ly", Pair(ly, effective) + " mm");
            Step("λF / χF", "√(ly tw fy / Fcr)   ·   min(1, 0.5 / λF)", Pair(lambda, chi));

            // At a finite panel length kF can increase enough to switch (6.9)
            // back to m2 = 0. In that branch chi = 1, so ly0 bounds Leff.
            // On the other branch Leff increases with Fcr at fixed ly.
            bool cap = !end && effective > ly0;
            if (cap) Scope += T(" Pentru aF necunoscut, FRd este limitată conservator și la rezistența cu m2 = 0 și χF = 1.",
                               " Bei unbekanntem aF begrenzt zusätzlich der Widerstand mit m2 = 0 und χF = 1 den Vergleichswert.");
            double resistance = (cap ? ly0 : effective) * tw * fy / gammaM1 / 1000;
            Step(T("Inimă nerigidizată", "Unversteifter Steg"),
                "FRd = " + (cap ? "min(Leff, ly,0)" : "Leff") + " tw fy / γM1    ·    γM1 = 1", F(resistance) + " kN");
            return resistance;
        }
    }
}
