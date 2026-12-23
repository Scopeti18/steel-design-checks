using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace SteelDesignChecks
{
    internal sealed class BeamData
    {
        // It [mm^4], Iw [mm^6], WplY and WplZ [mm^3].
        public double It, Iw, WplY, WplZ;
    }

    internal static class CriticalMoment
    {
        public const double G = 81000.0; // N/mm², rounded value
        private static readonly Dictionary<string, BeamData> Rolled = Load();

        private static double Positive(string value)
        {
            double result;
            if (!Double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result)
                || !(result > 0) || Double.IsInfinity(result))
                throw new InvalidDataException("beam.csv: " + value);
            return result;
        }

        private static Dictionary<string, BeamData> Load()
        {
            var data = new Dictionary<string, BeamData>(StringComparer.Ordinal);
            using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("beam.csv"))
            {
                if (input == null) throw new InvalidDataException("beam.csv");
                using (var reader = new StreamReader(input))
                {
                    if (reader.ReadLine() != "name;It_cm4;Iw_1000cm6;WplY_cm3;WplZ_cm3")
                        throw new InvalidDataException("beam.csv");
                    string row;
                    while ((row = reader.ReadLine()) != null)
                    {
                        if (String.IsNullOrWhiteSpace(row)) continue;
                        var f = row.Split(';');
                        if (f.Length != 5 || String.IsNullOrWhiteSpace(f[0]) || data.ContainsKey(f[0]))
                            throw new InvalidDataException("beam.csv: " + row);
                        data.Add(f[0], new BeamData {
                            It = Positive(f[1]) * 1e4,
                            Iw = Positive(f[2]) * 1e9,
                            WplY = Positive(f[3]) * 1e3,
                            WplZ = Positive(f[4]) * 1e3
                        });
                    }
                }
            }
            return data;
        }

        public static BeamData Properties(Section s)
        {
            if (s == null) throw new ArgumentNullException("s");
            if (String.IsNullOrEmpty(s.Name) || !(s.Iz > 0) || Double.IsInfinity(s.Iz))
                throw new ArgumentException("I/H", "s");
            if (s.Welded)
            {
                // Three rectangular plates. Ignore weld metal. Thin-wall Saint-Venant
                // approximation for It and NCCI SN003b eq. (4) for Iw.
                double b = s.B, tw = s.Tw, tf = s.Tf, hw = s.H - 2 * tf;
                if (!(hw > 0 && b > tw && tw > 0 && tf > 0))
                    throw new ArgumentException("I/H", "s");
                return new BeamData {
                    It = (2*b*tf*tf*tf + hw*tw*tw*tw)/3.0,
                    Iw = s.Iz*(s.H - tf)*(s.H - tf)/4.0,
                    WplY = b*tf*(s.H - tf) + tw*hw*hw/4.0,
                    WplZ = tf*b*b/2.0 + hw*tw*tw/4.0
                };
            }
            BeamData d;
            if (!Rolled.TryGetValue(s.Name, out d)) throw new ArgumentException("I/H", "s");
            // Never expose a mutable entry from the embedded catalogue.
            return new BeamData { It = d.It, Iw = d.Iw, WplY = d.WplY, WplZ = d.WplZ };
        }

        // NCCI SN003b-EN-EU tables 3.1 and 3.2. The linear diagram uses the
        // signed ratio of the smaller to the larger end moment (in magnitude).
        private static readonly double[] Linear = { 2.55, 2.57, 2.33, 2.05, 1.77, 1.52, 1.31, 1.14, 1.00 };

        public static double Factor(int diagram, double psi)
        {
            if (diagram == 1) return 1.127; // full-span UDL, zero end moments
            if (diagram == 2) return 1.348; // one midspan point load, zero end moments
            if (diagram != 0) throw new ArgumentOutOfRangeException("diagram");
            if (!(psi >= -1 && psi <= 1)) throw new ArgumentOutOfRangeException("psi");
            double index = 4 * (psi + 1);
            int i = Math.Min((int)index, Linear.Length - 2);
            return Linear[i] + (index - i) * (Linear[i + 1] - Linear[i]);
        }

        // SN003b eq. (3). Prismatic doubly symmetric I/H, fork supports,
        // free warping, k = kw = 1, load through the shear centre (zg = 0).
        public static double Calculate(Section s, double lengthM, double c1)
        {
            if (!(lengthM > 0 && lengthM <= 1000)) throw new ArgumentOutOfRangeException("lengthM");
            if (!(c1 > 0) || Double.IsInfinity(c1)) throw new ArgumentOutOfRangeException("c1");
            BeamData d = Properties(s);
            double length = lengthM * 1000.0;
            double eulerZ = Math.PI * Math.PI * Engine.E * s.Iz / (length * length);
            double result = c1 * eulerZ * Math.Sqrt(d.Iw / s.Iz + G * d.It / eulerZ) / 1e6;
            if (!(result > 0) || Double.IsInfinity(result)) throw new ArithmeticException("Mcr");
            return result;
        }
    }
}
