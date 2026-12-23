using System;

namespace SteelDesignChecks
{
    internal static class CriticalTests
    {
        private static void Near(double value, double expected, double tolerance, string label)
        {
            if (!(Math.Abs(value - expected) <= tolerance))
                throw new Exception(String.Format("{0}: {1:R} vs {2:R}", label, value, expected));
        }

        private static void Reject(Action action, string label)
        {
            try { action(); }
            catch (ArgumentException) { return; }
            throw new Exception("CriticalMoment accepted " + label);
        }

        public static void Run()
        {
            int count = 0;
            foreach (var s in Section.Catalog.Values)
            {
                if (!s.IShape) continue;
                count++;
                var d = CriticalMoment.Properties(s);
                // Cross-check rounded plastic moduli by integrating both flanges,
                // the web and the four root fillets around each centroidal axis.
                double hw = s.H - 2*s.Tf;
                double a = (1 - Math.PI/4)*s.R*s.R;
                double q = s.R*s.R*s.R/6;
                double wy = s.B*s.Tf*(s.H-s.Tf) + s.Tw*hw*hw/4 + 4*((hw/2-s.R)*a + q);
                double wz = s.Tf*s.B*s.B/2 + hw*s.Tw*s.Tw/4 + 4*((s.Tw/2+s.R)*a - q);
                Near(d.WplY, wy, .0011*wy, s.Name + " Wpl,y");
                Near(d.WplZ, wz, .0011*wz, s.Name + " Wpl,z");
                double iw = s.Iz*Math.Pow(s.H-s.Tf, 2)/4;
                Near(d.Iw, iw, .006*iw, s.Name + " Iw");
                if (!(d.It > 0 && CriticalMoment.Calculate(s, 4, 1) > CriticalMoment.Calculate(s, 8, 1)))
                    throw new Exception("CriticalMoment: " + s.Name);
            }
            if (count < 37) throw new Exception("Missing rolled beam profiles");

            Near(CriticalMoment.Factor(0, 1), 1, 1e-12, "uniform moment");
            Near(CriticalMoment.Factor(0, 0), 1.77, 1e-12, "one end unloaded");
            Near(CriticalMoment.Factor(0, -1), 2.55, 1e-12, "opposite ends");
            Near(CriticalMoment.Factor(0, -0.75), 2.57, 1e-12, "peak C1");
            Near(CriticalMoment.Factor(0, -0.875), 2.56, 1e-12, "reverse curvature interpolation");
            Near(CriticalMoment.Factor(0, 0.125), 1.645, 1e-12, "single curvature interpolation");

            var ipe = Section.Catalog["IPE 200"];
            var p = CriticalMoment.Properties(ipe);
            Near(p.It, 69150, 1e-6, "It mm4");
            Near(p.Iw, 12980000000, .001, "Iw mm6");
            Near(p.WplY, 220600, 1e-6, "Wpl,y mm3");
            Near(p.WplZ, 44610, 1e-6, "Wpl,z mm3");
            // Independent reference arithmetic in data/BEAM.md, moments in kNm.
            Near(CriticalMoment.Calculate(ipe, 4, 1), 36.63903518, 1e-7, "IPE uniform moment");
            Near(CriticalMoment.Calculate(ipe, 4, CriticalMoment.Factor(1, 0)), 41.29219264, 1e-7, "IPE UDL");
            Near(CriticalMoment.Calculate(ipe, 4, CriticalMoment.Factor(2, 0)), 49.38941942, 1e-7, "IPE point");
            Near(CriticalMoment.Calculate(ipe, 4, CriticalMoment.Factor(0, 0)), 64.85109226, 1e-7, "IPE triangle");
            Near(CriticalMoment.Calculate(Section.Catalog["HEA 200"], 6, 1), 133.707602, 1e-6, "HEA");
            Near(CriticalMoment.Calculate(Section.Catalog["HEB 200"], 4, 1), 427.759221, 1e-6, "HEB");
            Near(CriticalMoment.Calculate(Section.Catalog["HEM 200"], 7, 1), 587.127818, 1e-6, "HEM");

            var welded = Section.Fabricated(300, 160, 8, 12);
            var w = CriticalMoment.Properties(welded);
            Near(w.It, 231424, 1e-6, "welded It");
            Near(w.Iw, 170113499136, .001, "welded Iw");
            Near(w.WplY, 705312, 1e-6, "welded Wpl,y");
            Near(w.WplZ, 158016, 1e-6, "welded Wpl,z");
            Near(CriticalMoment.Calculate(welded, 6, 1), 116.10110122, 1e-7, "welded Mcr");

            Reject(() => CriticalMoment.Factor(0, -1.01), "psi below range");
            Reject(() => CriticalMoment.Factor(0, 1.01), "psi above range");
            Reject(() => CriticalMoment.Factor(0, Double.NaN), "non-finite psi");
            Reject(() => CriticalMoment.Factor(3, 0), "unknown diagram");
            Reject(() => CriticalMoment.Calculate(ipe, 0, 1), "zero length");
            Reject(() => CriticalMoment.Calculate(ipe, Double.NaN, 1), "non-finite length");
            Reject(() => CriticalMoment.Calculate(ipe, 2, 0), "zero C1");
            Reject(() => CriticalMoment.Calculate(ipe, 2, Double.PositiveInfinity), "non-finite C1");
            Reject(() => CriticalMoment.Calculate(Section.Catalog["UPN 200"], 4, 1), "UPN");
            Reject(() => CriticalMoment.Properties(Section.Plate(100, 8)), "flat bar");
            Console.WriteLine("CriticalTests: {0} rolled profiles and welded I passed.", count);
        }
    }
}
