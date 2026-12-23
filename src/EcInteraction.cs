using System;

namespace SteelDesignChecks
{
    internal sealed class InteractionResult
    {
        public double Kyy, Kyz, Kzy, Kzz, EtaY, EtaZ;
    }

    // EN 1993-1-1:2005, 6.3.3(4), Table 6.7 and Annex B, Method 2.
    // Uniform doubly symmetric I/H and rectangular hollow sections, classes 1 to 3.
    // Table B.1 of this edition does not identify a CHS row.
    internal static class EcInteraction
    {
        private static void Range(double x, double min, double max, string parameter)
        {
            if (!(x >= min && x <= max)) throw new ArgumentOutOfRangeException(parameter);
        }

        // Table B.3, linear internal moment diagram only. Use the appropriate stretch
        // between restraints separately for each factor. Sway is handled by the caller.
        public static double LinearCm(double psi)
        {
            Range(psi, -1, 1, "psi");
            return Math.Max(0.4, 0.6 + 0.4 * psi);
        }

        public static double LinearCm(double firstMoment, double secondMoment)
        {
            Range(firstMoment, -Double.MaxValue, Double.MaxValue, "firstMoment");
            Range(secondMoment, -Double.MaxValue, Double.MaxValue, "secondMoment");
            if (firstMoment == 0 && secondMoment == 0) return 1; // No moment contribution.
            return LinearCm(Math.Abs(firstMoment) >= Math.Abs(secondMoment)
                ? secondMoment / firstMoment : firstMoment / secondMoment);
        }

        // Convenience for an unrestrained I/H (torsional) or a non-susceptible RHS.
        public static InteractionResult Calculate(double nRatioY, double nRatioZ, double myRatio, double mzRatio,
            double lambdaY, double lambdaZ, double cmy, double cmz, double cmLT, bool torsional, bool elastic)
        {
            return Calculate(nRatioY, nRatioZ, myRatio, mzRatio, lambdaY, lambdaZ,
                cmy, cmz, cmLT, torsional, elastic, torsional);
        }

        // Shape and torsional susceptibility are independent. In particular a restrained
        // I/H still uses the I-section branch of kzz. Lambda values are non-dimensional.
        // n_i = NEd / (chi_i NRk / gamma_M1), m_y = |My,Ed|max / (chi_LT My,Rk / gamma_M1),
        // m_z = |Mz,Ed|max / (Mz,Rk / gamma_M1). The caller checks 6.2 separately.
        public static InteractionResult Calculate(double nRatioY, double nRatioZ, double myRatio, double mzRatio,
            double lambdaY, double lambdaZ, double cmy, double cmz, double cmLT, bool torsional, bool elastic,
            bool iSection)
        {
            // A failed axial check is reported separately. Do not extrapolate k factors
            // into the range where a negative contribution could hide that failure.
            Range(nRatioY, 0, 1, "nRatioY");
            Range(nRatioZ, 0, 1, "nRatioZ");
            Range(myRatio, 0, Double.MaxValue, "myRatio");
            Range(mzRatio, 0, Double.MaxValue, "mzRatio");
            Range(lambdaY, 0, Double.MaxValue, "lambdaY");
            Range(lambdaZ, 0, Double.MaxValue, "lambdaZ");
            Range(cmy, 0.4, 1, "cmy");
            Range(cmz, 0.4, 1, "cmz");
            Range(cmLT, 0.4, 1, "cmLT");

            // All limits in B.1 and the lower bound in B.2 are reached at lambda = 1.
            double ly = Math.Min(lambdaY, 1);
            double lz = Math.Min(lambdaZ, 1);
            var r = new InteractionResult();
            double slopeY = elastic ? 0.6 * ly : ly - 0.2;
            double slopeZ = elastic ? 0.6 * lz : iSection ? 2 * lz - 0.6 : lz - 0.2;
            r.Kyy = cmy * (1 + slopeY * nRatioY);
            r.Kzz = cmz * (1 + slopeZ * nRatioZ);
            r.Kyz = (elastic ? 1.0 : 0.6) * r.Kzz;
            if (torsional)
            {
                r.Kzy = 1 - (elastic ? 0.05 : 0.1) * lz * nRatioZ / (cmLT - 0.25);
                if (!elastic && lz < 0.4) r.Kzy = Math.Min(0.6 + lz, r.Kzy);
            }
            else
            {
                // Retain the general B.1 expression even in uniaxial bending.
                r.Kzy = (elastic ? 0.8 : 0.6) * r.Kyy;
            }

            r.EtaY = nRatioY + r.Kyy * myRatio + r.Kyz * mzRatio; // (6.61)
            r.EtaZ = nRatioZ + r.Kzy * myRatio + r.Kzz * mzRatio; // (6.62)
            Range(r.EtaY, 0, Double.MaxValue, "etaY");
            Range(r.EtaZ, 0, Double.MaxValue, "etaZ");
            return r;
        }
    }
}
