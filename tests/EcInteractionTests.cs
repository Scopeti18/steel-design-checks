using System;

namespace SteelDesignChecks
{
    internal static class EcInteractionTests
    {
        private static int checks;

        private static void Near(double actual, double expected, string label, double tolerance = 1e-10)
        {
            if (!(Math.Abs(actual - expected) <= tolerance))
                throw new Exception(String.Format("EC3 {0}: {1:R}, expected {2:R}", label, actual, expected));
            checks++;
        }

        private static void Reject(Action call, string name)
        {
            try { call(); }
            catch (ArgumentOutOfRangeException) { checks++; return; }
            throw new Exception("EcInteraction accepted " + name);
        }

        public static void Run()
        {
            checks = 0;
            PublishedExamples();
            Biaxial();
            Limits();
            InvalidInputs();
            Console.WriteLine("EcInteractionTests: {0} checks passed.", checks);
        }

        private static void PublishedExamples()
        {
            // JRC workshop, Simões (2014), Example 3, HEB 320 in S355, steps 4 and 5.
            // https://eurocodes.jrc.ec.europa.eu/sites/default/files/2022-06/05_Eurocodes_Steel_Workshop_SIMOES.pdf
            // Use the rounded factors in the worked example, including Cm = 0.43.
            Near(EcInteraction.LinearCm(-24.8, 10.6), 0.43, "JRC Cm", 0.005);
            var i = EcInteraction.Calculate(1704 / (0.92 * 5726.2), 1704 / (0.69 * 5726.2),
                24.8 / 762.9, 0, 0.41, 0.75, 0.43, 1, 0.43, true, false);
            Near(i.Kyy, 0.46, "JRC kyy", 0.005);
            Near(i.Kzy, 0.82, "JRC kzy", 0.005);
            Near(i.EtaY, 0.34, "JRC 6.61", 0.005);
            Near(i.EtaZ, 0.46, "JRC 6.62", 0.005);

            // SCI P374, Example 6, square hollow section, sheets 7–8.
            // https://steelconstruction.info/images/6/6b/SCI_P374.pdf#page=60
            // SCI rounds kzy to 0.67 before (6.62); retaining full precision gives 0.66453.
            var rhs = EcInteraction.Calculate(525 / (0.8 * 1019), 525 / (0.95 * 1019),
                10.1 / 55, 0, 0.8, 0.4, 0.8, 1, 1, false, false);
            Near(rhs.Kyy, 1.11, "SCI kyy", 0.005);
            Near(rhs.Kzy, 0.67, "SCI kzy", 0.005);
            Near(rhs.EtaY, 0.85, "SCI 6.61", 0.005);
            Near(rhs.EtaZ, 0.67, "SCI 6.62", 0.006);
            Near(rhs.EtaZ, 0.6645329439219424, "SCI 6.62 unrounded");
        }

        private static void Biaxial()
        {
            // Different non-dimensional y and z loads, both slenderness caps active.
            var plastic = EcInteraction.Calculate(.25, .5, .3, .2, 1.4, 1.2, .8, .6, .5, true, false);
            Near(plastic.Kyy, .96, "B.2 plastic kyy");
            Near(plastic.Kyz, .612, "B.2 plastic kyz");
            Near(plastic.Kzy, .8, "B.2 plastic kzy");
            Near(plastic.Kzz, 1.02, "B.2 plastic kzz");
            Near(plastic.EtaY, .6604, "I/H 6.61");
            Near(plastic.EtaZ, .944, "I/H 6.62");

            var restrained = EcInteraction.Calculate(.25, .5, .3, .2, 1.4, 1.2, .8, .6, 1, false, false, true);
            Near(restrained.Kzy, .576, "B.1 restrained I/H kzy");
            Near(restrained.Kzz, 1.02, "B.1 restrained I/H kzz");
            Near(restrained.EtaZ, .8768, "B.1 restrained I/H 6.62");

            var rhs = EcInteraction.Calculate(.25, .5, .3, .2, 1.4, 1.2, .8, .6, 1, false, false);
            Near(rhs.Kzz, .84, "B.1 RHS kzz");
            Near(rhs.Kyz, .504, "B.1 RHS kyz");
            Near(rhs.EtaY, .6388, "RHS 6.61");
            Near(rhs.EtaZ, .8408, "RHS 6.62");

            var elastic = EcInteraction.Calculate(.25, .5, .3, .2, 1.4, 1.2, .8, .6, .5, true, true);
            Near(elastic.Kyy, .92, "B.2 elastic kyy");
            Near(elastic.Kyz, .78, "B.2 elastic kyz");
            Near(elastic.Kzy, .9, "B.2 elastic kzy");
            Near(elastic.Kzz, .78, "B.2 elastic kzz");
            Near(elastic.EtaY, .682, "elastic I/H 6.61");
            Near(elastic.EtaZ, .926, "elastic I/H 6.62");
            var elasticRhs = EcInteraction.Calculate(.25, .5, .3, .2, 1.4, 1.2, .8, .6, 1, false, true);
            Near(elasticRhs.Kzy, .736, "B.1 elastic kzy");
        }

        private static void Limits()
        {
            Near(EcInteraction.LinearCm(1), 1, "uniform");
            Near(EcInteraction.LinearCm(0), .6, "triangular");
            Near(EcInteraction.LinearCm(-.5), .4, "Cm lower bound");
            Near(EcInteraction.LinearCm(-1), .4, "reverse curvature");
            Near(EcInteraction.LinearCm(-25, -50), .8, "same sign");
            Near(EcInteraction.LinearCm(50, -20), .44, "change of sign");
            Near(EcInteraction.LinearCm(0, 0), 1, "zero moments");
            Near(EcInteraction.Calculate(.2, .6, .3, .1, .5, .2, 1, 1, .4, true, false).Kzy,
                .8, "short member, 0.6 + lambda_z controls");
            Near(EcInteraction.Calculate(.2, .9, .3, .1, .5, .35, 1, 1, .4, true, false).Kzy,
                .79, "short member, general kzy controls");
            Near(EcInteraction.Calculate(.2, .9, .3, .1, .5, .4, 1, 1, .4, true, false).Kzy,
                .76, "lambda_z = 0.4");
            Near(EcInteraction.Calculate(.2, .6, .3, .1, .5, .2, 1, 1, .4, true, true).Kzy,
                .96, "short member with elastic properties");
            var shortI = EcInteraction.Calculate(1, 1, .5, .2, .1, .1, 1, 1, 1, true, false);
            Near(shortI.Kyy, .9, "short I kyy");
            Near(shortI.Kzz, .6, "short I kzz");
            Near(shortI.EtaY, 1.522, "overload y");
            Near(shortI.EtaZ, 1.47, "overload z");
        }

        private static void InvalidInputs()
        {
            Reject(() => EcInteraction.LinearCm(1.01), "psi > 1");
            Reject(() => EcInteraction.LinearCm(-1.01), "psi < -1");
            Reject(() => EcInteraction.LinearCm(5, Double.NaN), "nonfinite end moment");
            Reject(() => EcInteraction.Calculate(-.1, .2, .3, .4, .5, .6, 1, 1, 1, true, true), "tension");
            Reject(() => EcInteraction.Calculate(.1, 1.01, .3, .4, .5, .6, 1, 1, 1, true, true), "axial overload");
            Reject(() => EcInteraction.Calculate(.1, .2, -.3, .4, .5, .6, 1, 1, 1, true, true), "negative moment ratio");
            Reject(() => EcInteraction.Calculate(.1, .2, .3, .4, .5, -.6, 1, 1, 1, true, true), "negative slenderness");
            Reject(() => EcInteraction.Calculate(.1, .2, .3, .4, .5, .6, 1, 1, .25, true, true), "CmLT denominator");
            Reject(() => EcInteraction.Calculate(.1, .2, .3, .4, .5, .6, 1, 1.01, 1, false, false), "Cmz > 1");
            Reject(() => EcInteraction.Calculate(.1, .2, .3, .4, .5, Double.PositiveInfinity, 1, 1, 1, false, false), "infinite lambda_z");
            Reject(() => EcInteraction.Calculate(.1, .2, .3, Double.NaN, .5, .6, 1, 1, 1, false, false), "NaN");
        }
    }
}
