using System;

namespace SteelDesignChecks
{
    internal static class EngineTests
    {
        private static int checks;

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("EngineTests: " + message);
            checks++;
        }

        // Absolute tolerances use the units of the quantity being tested.
        private static void Near(double value, double expected, double tolerance, string label)
        {
            Check(Math.Abs(value - expected) <= tolerance,
                String.Format("{0}: {1:R}, expected {2:R} +/- {3:R}", label, value, expected, tolerance));
        }

        private static void Reject(Action operation, string label)
        {
            try { operation(); }
            catch (ArgumentException) { checks++; return; }
            throw new Exception("EngineTests: accepted " + label);
        }

        public static void Run()
        {
            checks = 0;
            EurocodeExample();
            SiaExample();
            Classification();
            BucklingLimits();
            Bolts();
            InvalidInputs();
            Console.WriteLine("EngineTests: {0} checks passed.", checks);
        }

        private static void EurocodeExample()
        {
            // JRC, Mueller, workshop 2008, slides 66-68.
            // https://eurocodes.jrc.ec.europa.eu/sites/default/files/2022-06/EN1993_6_Mueller.pdf#page=68
            // Catalogue Iz = 3667 cm4 instead of 3668 cm4 in the example.
            var s = Section.Catalog["HEA 260"];
            Near(s.Area, 8680, 1e-6, "HEA 260 A mm2");
            Near(s.Iy, 104500000, 1e-6, "HEA 260 Iy mm4");
            Near(s.Iz, 36670000, 1e-6, "HEA 260 Iz mm4");
            var c = Engine.Compression(s, 235, 10.5, 3.5, false);
            Check(c.SectionClass == 1, "HEA 260 S235 section class");
            Check(c.Y.Curve == "b" && c.Z.Curve == "c", "HEA 260 curves");
            Near(c.GrossKN, 2039.8, 1e-6, "EC3 gross");
            Near(c.Y.CriticalKN, 1964.52, 0.01, "Euler y");
            Near(c.Z.CriticalKN, 6204.32, 0.01, "Euler z");
            Near(c.Y.Lambda, 1.019, 0.0005, "EC3 y relative slenderness");
            Near(c.Z.Lambda, 0.573, 0.0005, "EC3 z relative slenderness");
            Near(c.Y.Phi, 1.158, 0.0005, "EC3 y phi");
            Near(c.Z.Phi, 0.756, 0.0005, "EC3 z phi");
            Near(c.Y.Chi, 0.58502456, 1e-8, "EC3 y chi");
            Near(c.Z.Chi, 0.801, 0.0005, "EC3 z chi");
            Near(c.Y.ResistanceKN, 1193.33, 0.005, "EC3 y kN");
            Near(c.Z.ResistanceKN, 1634, 0.05, "EC3 z kN");
        }

        private static void SiaExample()
        {
            // https://structuralengineeringtools.com/en/buildings/design/steel/compression/rolled/
            // The worked example uses geometry including root fillets. Preserve the
            // published inputs separately from the rounded values in the catalogue.
            var reference = new Section {
                Name = "HEA 180", H = 171, B = 180, Tw = 6, Tf = 9.5, R = 15,
                Area = 4525, Iy = 25101340, Iz = 9244525, Mass = 35.5
            };
            var c = Engine.Compression(reference, 235, 6, 1.5, true);
            Check(c.SectionClass == 1, "HEA 180 S235 section class");
            Check(c.Y.Curve == "b" && c.Z.Curve == "c", "SIA HEA 180 curves");
            Near(c.WebRatio, 20.33, 0.005, "SIA web c/t");
            Near(c.FlangeRatio, 7.58, 0.005, "SIA flange c/t");
            Near(c.Y.Radius, 74.5, 0.05, "SIA y radius mm");
            Near(c.Z.Radius, 45.2, 0.05, "SIA z radius mm");
            Near(c.Y.Slenderness, 80.6, 0.05, "SIA y slenderness");
            Near(c.Z.Slenderness, 33.2, 0.05, "SIA z slenderness");
            Near(c.Y.Chi, 0.6882, 0.00005, "SIA y chi");
            Near(c.Z.Chi, 0.9217, 0.00005, "SIA z chi");
            Near(c.Y.ResistanceKN, 697.0, 0.05, "SIA example y kN");
            Near(c.Z.ResistanceKN, 933.5, 0.05, "SIA example z kN");

            var rounded = Engine.Compression(Section.Catalog["HEA 180"], 235, 6, 1.5, true);
            Near(rounded.GrossKN, 1013.85714, 0.00001, "SIA catalogue gross kN");
            Near(rounded.Y.ResistanceKN, 697.405, 0.001, "SIA catalogue y kN");
            Near(rounded.Z.ResistanceKN, 934.405, 0.001, "SIA catalogue z kN");
        }

        private static void Classification()
        {
            foreach (bool web in new[] { true, false })
            {
                int[] bounds = web ? new[] { 33, 38, 42 } : new[] { 9, 10, 14 };
                for (int i = 0; i < bounds.Length; i++)
                {
                    double boundary = bounds[i] * 0.8;
                    string label = (web ? "web " : "flange ") + bounds[i];
                    Check(Engine.Classify(boundary, 0.8, web) == i + 1, label + " at limit");
                    Check(Engine.Classify(boundary + 1e-6, 0.8, web) == i + 2, label + " above limit");
                }
            }
            foreach (bool sia in new[] { true, false })
            {
                var c = Engine.Compression(Section.Catalog["IPE 200"], 355, 3, 3, sia);
                Check(c.SectionClass == 2 && c.WebClass == 2 && c.FlangeClass == 1, "IPE 200 S355 web");
                Check(c.Y.Curve == "a" && c.Z.Curve == "b", "IPE 200 curves");
                var h = Engine.Compression(Section.Catalog["HEA 260"], 355, 3, 3, sia);
                Check(h.SectionClass == 3 && h.WebClass == 1 && h.FlangeClass == 3, "HEA 260 S355 flange");
                var slender = Engine.Compression(Section.Catalog["IPE 300"], 355, 3, 3, sia);
                Check(slender.SectionClass == 4, "slender web");
                if (sia) Check(Double.IsNaN(slender.GrossKN) && slender.Y == null && slender.Z == null, "no gross resistance for SIA class 4");
                else
                {
                    Check(slender.Effective && slender.DesignArea < 5380 && slender.DesignArea > 5000, "EC3 web reduction");
                    Near(slender.GrossKN,slender.DesignArea*0.355,0.00001,"effective web resistance");
                }
            }
        }

        private static void BucklingLimits()
        {
            var s = Section.Catalog["HEB 200"];
            var shortBar = Engine.Compression(s, 275, 0.1, 0.1, true);
            Check(shortBar.Y.Chi == 1 && shortBar.Z.Chi == 1, "chi bounded by one");
            Near(shortBar.Z.ResistanceKN, shortBar.GrossKN, 1e-8, "short bar reaches gross resistance");
            var longBar = Engine.Compression(s, 275, 0.1, 12, true);
            Near(longBar.Y.ResistanceKN, shortBar.Y.ResistanceKN, 1e-8, "independent buckling lengths");
            Check(longBar.Z.ResistanceKN < shortBar.Z.ResistanceKN, "longer bar reduces z resistance");
            Check(Engine.SiaLambdaLimit == 200 && longBar.Z.Slenderness > Engine.SiaLambdaLimit,
                  "SIA main member slenderness limit");
        }

        private static void Bolts()
        {
            var threaded = Engine.Shear(20, "8.8", 4, 2, true, 360);
            Near(threaded.Area, 245, 0, "M20 stress area mm2");
            Near(threaded.PerPlaneKN, 94.08, 1e-8, "M20 8.8 shear through thread kN");
            Near(threaded.PerBoltKN, 188.16, 1e-8, "M20 8.8 two planes kN");
            Near(threaded.ForcePerBoltKN, 90, 1e-8, "equal load share per bolt kN");
            var single = Engine.Shear(20, "10.9", 1, 1, true, 98);
            Near(single.PerPlaneKN, 98, 1e-8, "M20 10.9 shear through thread kN");
            Near(single.PerBoltKN, single.ForcePerBoltKN, 1e-8, "exactly at resistance");
            Near(Engine.Shear(20, "10.9", 2, 1, false, 0).PerPlaneKN, 150.79645, 1e-5, "M20 10.9 shank kN");
            Near(Engine.Shear(20, "8.8", 2, 1, false, 0).PerPlaneKN, 120.63716, 1e-5, "M20 8.8 shank kN");
            Near(Engine.Shear(12, "8.8", 8, 1, true, 0).PerPlaneKN, 32.3712, 1e-8, "M12 8.8 kN");
        }

        private static void InvalidInputs()
        {
            var s = Section.Catalog["IPE 200"];
            Reject(() => Engine.Compression(s, 460, 3, 3, false), "unsupported steel grade");
            Reject(() => Engine.Compression(s, 235, 0, 3, false), "zero y length");
            Reject(() => Engine.Compression(s, 235, 3, -1, true), "negative z length");
            Reject(() => Engine.Compression(s, 235, Double.NaN, 3, true), "NaN length");
            Reject(() => Engine.Compression(s, 235, 3, Double.PositiveInfinity, false), "infinite length");
            Reject(() => Engine.Shear(18, "8.8", 4, 1, true, 20), "unsupported diameter");
            Reject(() => Engine.Shear(20, "5.6", 4, 1, true, 20), "unsupported bolt grade");
            Reject(() => Engine.Shear(20, "8.8", 0, 1, true, 20), "zero bolts");
            Reject(() => Engine.Shear(20, "8.8", 4, 3, true, 20), "unsupported plane count");
            Reject(() => Engine.Shear(20, "8.8", 4, 1, true, -1), "negative force");
            Reject(() => Engine.Shear(20, "8.8", 4, 1, true, Double.NaN), "NaN force");
        }
    }
}
