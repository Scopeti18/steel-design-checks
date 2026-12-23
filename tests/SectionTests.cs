using System;

namespace SteelDesignChecks
{
    internal static class SectionTests
    {
        private static int checks;

        private static void Check(bool ok, string id)
        {
            if (!ok) throw new Exception("SectionTests: " + id);
            ++checks;
        }

        private static void Near(double result, double expected, string id, double tolerance = 1e-6)
        {
            Check(Math.Abs(result - expected) <= tolerance,
                String.Format("{0} got {1:R}, expected {2:R} +/- {3:R}", id, result, expected, tolerance));
        }

        private static void Reject(Action action, string id)
        {
            try { action(); }
            catch (ArgumentException) { ++checks; return; }
            throw new Exception("SectionTests: accepted " + id);
        }

        private static void NoResistance(CompressionResult c, string id)
        {
            Check(c.SectionClass == 4 && !c.Effective && double.IsNaN(c.GrossKN) &&
                  c.Y == null && c.Z == null, id);
        }

        public static void Run()
        {
            checks = 0;
            FlatAndWelded();
            PlateLoads();
            HollowSections();
            RolledSections();
            Console.WriteLine("SectionTests: {0} checks passed.", checks);
        }

        // Reference values use lambda = (L/i) / (pi sqrt(E/fy)), and the
        // smaller root of lambda^2 chi^2 - 2 phi chi + 1 = 0 above the plateau.
        private static void FlatAndWelded()
        {
            var p = Section.Plate(80, 8);
            Near(p.Area, 640, "PL area");
            Near(p.Mass, 5.024, "PL kg/m");
            Near(p.Iy, 3413.33333333, "PL weak y");
            Near(p.Iz, 341333.33333333, "PL strong z");
            var c = Engine.Compression(p, 235, 0.2, 2, false);
            Check(c.Y.Curve == "c" && c.Z.Curve == "c", "PL c/c");
            Near(c.GrossKN, 150.4, "PL gross");
            Near(c.Y.Slenderness, 86.60254038, "PL slenderness y");
            Near(c.Y.Lambda, 0.92215737, "PL reduced slenderness y");
            Near(c.Y.Lambda, c.Z.Lambda, "PL equal slenderness at 1:10 length");
            Near(c.Z.ResistanceKN, 88.17619871, "PL EC3 z kN");
            Near(Engine.Compression(p, 235, 0.2, 2, true).Y.ResistanceKN, 83.9773321, "PL SIA y kN");

            // Two 120 x 12 flanges at +144 and -144 mm plus an 8 x 276 web.
            var w = Section.Fabricated(300, 120, 8, 12);
            Near(w.Area, 5088, "WELD area");
            Near(w.Iy, 73770624, "WELD Iy by parallel axes");
            Near(w.Iz, 3467776, "WELD Iz");
            foreach (bool sia in new[] { false, true })
            {
                var a = Engine.Compression(w, 235, 3, 1.5, sia);
                Check(a.WebClass == 2 && a.FlangeClass == 1, "WELD web governs");
                Check(a.Y.Curve == "b" && a.Z.Curve == "c", "WELD b/c independent of h/b");
                Near(a.WebRatio, 34.5, "WELD clear web");
                Near(a.Y.ResistanceKN, sia ? 1112.22877230 : 1167.84021092, "WELD y kN");
                Near(a.Z.ResistanceKN, sia ? 886.35754409 : 930.67542129, "WELD z kN");
                NoResistance(Engine.Compression(Section.Fabricated(300, 240, 10, 6),
                    235, 3, 3, sia), "WELD class 4 flange");
            }
            Reject(() => Section.Plate(60, 0), "PL zero thickness");
            Reject(() => Section.Plate(60, 41), "PL thickness above scope");
            Reject(() => Section.Plate(double.NaN, 8), "PL NaN width");
            Reject(() => Section.Fabricated(40, 100, 8, 20), "WELD zero web height");
            Reject(() => Section.Fabricated(135, 8, 8, 12), "WELD zero flange outstand");
            Reject(() => Section.Fabricated(300, 120, 8, double.PositiveInfinity), "WELD infinite thickness");
        }

        private static void PlateLoads()
        {
            // 100 x 12: A = 1200 mm2, Wel,y = 2400 mm3, Wel,z = 20000 mm3.
            // Each individual load below produces a peak elastic stress of 100 MPa.
            foreach (bool sia in new[] { false, true })
            {
                var p = new Project { Profile = "PL", N = 120, Fy = 235,
                    Standard = sia ? "SIA263-2013" : "EC3-2005" };
                p.Extra.Width = 100;
                p.Extra.Thickness = 12;
                p.Extra.Mode = 1;
                double gamma = sia ? 1.05 : 1;
                double ratio = 100 * gamma / 235;
                Near(Assessment.For(p).Checks[0].Ratio, ratio, "PL tension");
                p.Extra.Mode = 2;
                p.N = 0;
                p.Extra.My = .24;
                Near(Assessment.For(p).Checks.Find(x => x.Name == "My").Ratio, ratio, "PL My");
                p.Extra.My = 0;
                p.Extra.Mz = 2;
                Near(Assessment.For(p).Checks.Find(x => x.Name == "Mz").Ratio, ratio, "PL Mz");
                p.Extra.Mz = 0;
                p.Extra.Vz = 80;
                double shear = sia ? 100 * gamma / 135 : Math.Sqrt(3) * ratio;
                Near(Assessment.For(p).Checks.Find(x => x.Name == "Vz").Ratio, shear, "PL Vz");
                p.Extra.Mode = 3;
                p.Extra.Mcr = 10;
                Check(Assessment.For(p).Blocked, "PL outside I-section lateral buckling model");
            }
        }

        private static void HollowSections()
        {
            var pipe = Section.Catalog["ROR 88.9x4"];
            Near(pipe.Area, Math.PI * 4 * (88.9 - 4), "ROR annulus area", .05);
            Near(pipe.Iy, Math.PI * (Math.Pow(88.9, 4) - Math.Pow(80.9, 4)) / 64, "ROR annulus Iy", 6);
            var r = Engine.Compression(pipe, 355, 2, 2, true);
            Check(r.WebClass == 1 && r.Y.Curve == "a" && r.Z.Curve == "a", "ROR hot finished");
            Near(r.Y.ResistanceKN, 271.50801496, "ROR SIA y kN");
            Near(r.Y.ResistanceKN, r.Z.ResistanceKN, "ROR symmetric");
            // Synthetic diameters straddle each D/t boundary at epsilon = 1.
            foreach (bool sia in new[] { false, true })
            {
                for (int i = 0; i < 3; ++i)
                {
                    double d = 200 + i * 80;
                    foreach (int step in new[] { 0, 1 })
                    {
                        double x = d + step * .01;
                        double I = Math.PI * (Math.Pow(x, 4) - Math.Pow(x - 8, 4)) / 64;
                        var s = new Section { Name = "ROR", H = x, B = x, Tw = 4, Tf = 4,
                            Area = Math.PI * (x - 4) * 4, Iy = I, Iz = I };
                        Check(Engine.Compression(s, 235, 2, 2, sia).SectionClass == i + 1 + step,
                            "ROR class boundary D = " + x);
                    }
                }
                Check(Engine.Compression(Section.Catalog["ROR 168.3x5"], 355, 2, 2, sia).SectionClass == 2,
                      "ROR S355 epsilon squared");
                NoResistance(Engine.Compression(Section.Catalog["ROR 508x6.3"], 355, 2, 2, sia), "ROR slender");
                var box = Section.Catalog["RRW 200x100x5"];
                var c = Engine.Compression(box, 235, 3, 2, sia);
                Check(c.WebClass == 2 && c.FlangeClass == 1, "RRW walls");
                Check(c.Y.Curve == "a" && c.Z.Curve == "a", "RRW hot finished");
                Near(c.WebRatio, sia ? 37 : 36, "RRW web c/t");
                Near(c.FlangeRatio, sia ? 17 : 16, "RRW flange c/t");
                Near(c.Y.ResistanceKN, sia ? 605.18817517 : 635.44758393, "RRW y kN");
                Near(c.Z.ResistanceKN, sia ? 592.77716871 : 622.41602714, "RRW z kN");
                NoResistance(Engine.Compression(box, 355, 3, 2, sia), "RRW slender web");
            }
        }

        private static void RolledSections()
        {
            var h = Engine.Compression(Section.Catalog["HEM 200"], 355, 6, 4.5, false);
            Check(h.SectionClass == 1 && h.Y.Curve == "b" && h.Z.Curve == "c", "HEM classification");
            Near(h.Y.ResistanceKN, 3164.64927094, "HEM y kN");
            Near(h.Z.ResistanceKN, 2215.73277158, "HEM z kN");
            var u = Engine.Compression(Section.Catalog["UPN 300"], 355, 2, 2, false);
            Check(u.SectionClass == 1 && u.Y.Curve == "c" && u.Z.Curve == "c", "UPN flexural mode");
            Near(u.Y.Radius, 117, "UPN y radius, rounded manufacturer value", .5);
            Near(u.Z.Radius, 29, "UPN z radius, rounded manufacturer value", .05);

            // Equal legs: the sum of principal moments is rotation invariant.
            var angle = Section.Catalog["LNP 80x80x8"];
            var ec = Engine.Compression(angle, 235, 1, 1, false);
            var ch = Engine.Compression(angle, 235, 1, 1, true);
            Check(ec.Y.Curve == "b" && ec.Z.Curve == "b" && ec.SectionClass == 3, "LNP EC3");
            Check(ch.Y.Curve == "c" && ch.Z.Curve == "c", "LNP SIA");
            Near(ec.Y.Radius, 30.50612627, "LNP u");
            Near(ec.Z.Radius, 15.6, "LNP v");
            Near(ec.Z.ResistanceKN, 229.34942259, "LNP v, flexural mode only");
            NoResistance(Engine.Compression(Section.Catalog["LNP 60x60x5"], 235, 1, 1, false), "LNP EC3 h/t = 12");
            Reject(() => Engine.Compression(new Section { Name="LNP", H=50, B=50, Tf=5, Tw=5 },
                235, 1, 1, false), "LNP without principal radius");
        }
    }
}
