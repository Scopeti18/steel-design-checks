using System;

namespace SteelDesignChecks
{
    // SIA 263:2013, 5.1.10.1 (50), as amended by SIA 263-C3:2022, p. 3.
    // Uniform members. The caller checks the cross-section separately.
    internal sealed class SiaInteraction
    {
        public double EtaY, EtaZ, WyY, WyZ, Wz;

        private static void Magnitude(double value, string name)
        {
            if (!(value >= 0 && value <= Double.MaxValue))
                throw new ArgumentOutOfRangeException(name);
        }

        // Forces in kN, compression positive. The bending ratios use the maximum
        // absolute first-order moment about each axis divided by MD,Rd and Mz,Rd.
        public static SiaInteraction Calculate(double n, double nBy, double nBz,
            double ncrY, double ncrZ, double myRatio, double mzRatio,
            double omegaY, double omegaZ, bool reducedLT)
        {
            Magnitude(n, "n");
            Magnitude(myRatio, "myRatio");
            Magnitude(mzRatio, "mzRatio");
            if (!(nBy > 0 && nBy <= Double.MaxValue)) throw new ArgumentOutOfRangeException("nBy");
            if (!(nBz > 0 && nBz <= Double.MaxValue)) throw new ArgumentOutOfRangeException("nBz");
            if (!(ncrY > n && ncrY <= Double.MaxValue)) throw new ArgumentOutOfRangeException("ncrY");
            if (!(ncrZ > n && ncrZ <= Double.MaxValue)) throw new ArgumentOutOfRangeException("ncrZ");
            if (!(omegaY >= 0.4 && omegaY <= 1)) throw new ArgumentOutOfRangeException("omegaY");
            if (!(omegaZ >= 0.4 && omegaZ <= 1)) throw new ArgumentOutOfRangeException("omegaZ");

            var result = new SiaInteraction();
            result.WyY = omegaY;
            // For MD,Rd < My,Rd, only the NKz,Rd case loses the y-axis gradient benefit.
            result.WyZ = reducedLT ? 1 : omegaY;
            result.Wz = omegaZ;
            double my = myRatio / ((ncrY - n) / ncrY);
            double mz = mzRatio / ((ncrZ - n) / ncrZ);
            result.EtaY = n / nBy + result.WyY * my + result.Wz * mz;
            result.EtaZ = n / nBz + result.WyZ * my + result.Wz * mz;
            Magnitude(result.EtaY, "etaY");
            Magnitude(result.EtaZ, "etaZ");
            return result;
        }
    }
}
