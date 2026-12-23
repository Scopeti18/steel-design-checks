using System;

namespace SteelDesignChecks
{
    internal static class SiaInteractionTests
    {
        private static void Near(double value, double expected, string id)
        {
            if (!(Math.Abs(value - expected) <= 1e-12))
                throw new Exception(String.Format("SiaInteraction {0}: {1:R}, expected {2:R}", id, value, expected));
        }

        private static void Invalid(double n = 100, double by = 400, double bz = 500, double cy = 1000,
            double cz = 600, double my = .54, double mz = .25, double wy = .6, double wz = .8)
        {
            try { SiaInteraction.Calculate(n, by, bz, cy, cz, my, mz, wy, wz, true); }
            catch (ArgumentOutOfRangeException) { return; }
            throw new Exception("SiaInteraction accepted inadmissible input.");
        }

        public static void Run()
        {
            // Amplified bending terms before applying omega are 0.60 and 0.30.
            // C3 changes the governing direction even though NKy,Rd < NKz,Rd.
            var lt = SiaInteraction.Calculate(100, 400, 500, 1000, 600, .54, .25, .6, .8, true);
            Near(lt.WyY, .6, "WyY");
            Near(lt.WyZ, 1, "C3 WyZ");
            Near(lt.Wz, .8, "Wz");
            Near(lt.EtaY, .85, "C3 y");
            Near(lt.EtaZ, 1.04, "C3 z governs");
            var full = SiaInteraction.Calculate(100, 400, 500, 1000, 600, .54, .25, .6, .8, false);
            Near(full.WyZ, .6, "WyZ at MD,Rd = My,Rd");
            Near(full.EtaY, .85, "y governs");
            Near(full.EtaZ, .80, "z");

            var equal = SiaInteraction.Calculate(120, 480, 480, 4800, 600, .39, .28, 1, 1, true);
            Near(equal.EtaY, 1, "uniform moment y");
            Near(equal.EtaZ, 1, "uniform moment z");
            var axial = SiaInteraction.Calculate(100, 400, 80, 1000, 600, 0, 0, .4, .4, false);
            Near(axial.EtaY, .25, "axial y");
            Near(axial.EtaZ, 1.25, "axial z above unity");
            var noAxial = SiaInteraction.Calculate(0, 400, 500, 1000, 600, .5, .25, .4, .4, false);
            Near(noAxial.EtaY, .30, "zero axial");
            var nearCritical = SiaInteraction.Calculate(999, 1000, 1000, 1000, 2000, .001, 0, 1, 1, false);
            Near(nearCritical.EtaY, 1.999, "near Euler force");

            Invalid(n: -1);
            Invalid(n: Double.NaN);
            Invalid(by: 0);
            Invalid(bz: Double.PositiveInfinity);
            Invalid(cy: 100);
            Invalid(cz: 99);
            Invalid(cz: Double.PositiveInfinity);
            Invalid(my: -0.01);
            Invalid(mz: Double.NaN);
            Invalid(wy: .399);
            Invalid(wz: 1.01);
            Invalid(my: Double.MaxValue);
            Console.WriteLine("SiaInteractionTests passed.");
        }
    }
}
