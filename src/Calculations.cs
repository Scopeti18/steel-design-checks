using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace SteelDesignChecks
{
    internal sealed class Section
    {
        public string Name;
        // All engine lengths are mm. Area is mm² and inertias are mm⁴.
        public double H, B, Tw, Tf, R, Area, Iy, Iz, Mass, IMin;
        public string Family { get { return Name.Split(' ')[0]; } }
        public bool Flat { get { return Family == "PL"; } }
        public bool Welded { get { return Family == "WELD"; } }
        public bool Tube { get { return Family == "RRW" || Family == "ROR"; } }
        public bool OpenAsymmetric { get { return Family == "UPN" || Family == "LNP"; } }
        public bool IShape { get { return !Flat && !Tube && !OpenAsymmetric; } }
        public string Display { get { return Flat ? "PL " + L.F(B,"0.######") + " × " + L.F(H,"0.######") :
            Welded ? L.Family(Family) + " " + L.F(H) + " × " + L.F(B) : Name; } }

        public static Section Plate(double b, double t)
        {
            if (!(b >= t && t >= 1 && t <= 40 && b <= 3000)) throw new ArgumentException(L.T("Geometrie invalidă.", "Ungültige Geometrie."));
            return new Section { Name = "PL", B = b, H = t, Tf = t, Tw = t, Area = b*t,
                Iy = b*t*t*t/12, Iz = t*b*b*b/12, Mass = b*t*0.00785 };
        }

        public static Section Fabricated(double h, double b, double tw, double tf)
        {
            if (!(h > 2*tf && h <= 3000 && b > tw && b <= 1500 && tw >= 3 && tf >= 3 && tw <= 40 && tf <= 40))
                throw new ArgumentException(L.T("Geometrie invalidă.", "Ungültige Geometrie."));
            double hw = h-2*tf, area = 2*b*tf+hw*tw;
            return new Section { Name = "WELD", H = h, B = b, Tf = tf, Tw = tw, Area = area,
                Iy = (b*h*h*h-(b-tw)*hw*hw*hw)/12, Iz = (2*tf*b*b*b+hw*tw*tw*tw)/12, Mass = area*0.00785 };
        }

        public static readonly Dictionary<string, Section> Catalog = Load();

        private static Dictionary<string, Section> Load()
        {
            var catalog = new Dictionary<string, Section>();
            foreach (string source in new[] { "profiles.csv", "extra.csv" })
            using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(source)))
            {
                if (reader.ReadLine() != "name;h;b;tw;tf;r;A;Iy;Iz;mass" + (source=="extra.csv" ? ";iMin" : ""))
                    throw new InvalidDataException("Antet incorect în catalog.");
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (String.IsNullOrWhiteSpace(line)) continue;
                    string[] tokens = line.Split(';');
                    var v = tokens.Skip(1).Select(x => Double.Parse(x, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)).ToArray();
                    if (v.Length != (source=="extra.csv" ? 10 : 9) || v.Any(x => x < 0) || v.Take(9).Where((x,i) => i!=4).Any(x => x == 0)) throw new InvalidDataException("Profil incomplet.");
                    catalog.Add(tokens[0], new Section {
                        Name = tokens[0], H = v[0], B = v[1], Tw = v[2], Tf = v[3], R = v[4],
                        Area = v[5] * 100, Iy = v[6] * 10000, Iz = v[7] * 10000, Mass = v[8], IMin = v.Length > 9 ? v[9] : 0
                    });
                }
            }
            return catalog;
        }
    }

    internal sealed class Axis
    {
        public double Radius, Slenderness, CriticalKN, Lambda, Alpha, Phi, Chi, ResistanceKN;
        public string Curve;
    }

    internal sealed class CompressionResult
    {
        public int WebClass, FlangeClass;
        public int SectionClass { get { return Math.Max(FlangeClass, WebClass); } }
        public string LocalRule, LocalSummary;
        public bool Effective;
        public double DesignArea, Rho=1, LambdaP;
        public double WebRatio, FlangeRatio, Epsilon, GammaSection, GammaBuckling, GrossKN;
        public Axis Y, Z;
    }

    internal sealed class BoltResult
    {
        public double Fub, Area, Alpha, PerPlaneKN, PerBoltKN, ForcePerBoltKN;
    }

    internal static class Engine
    {
        public const double E = 210000.0;
        public const double GammaBolt = 1.25;
        public const double SiaLambdaLimit = 200; // main member, no fatigue
        public static readonly int[] Steels = { 235, 275, 355 };
        public static readonly int[] Counts = { 1, 2, 4, 6, 8 };
        // ISO metric coarse thread stress area in mm²
        public static readonly Dictionary<int, double> Threads = new Dictionary<int, double> {
            {12, 84.3}, {16, 157}, {20, 245}, {22, 303}, {24, 353}, {27, 459}, {30, 561}
        };

        internal static int Classify(double ratio, double epsilon, bool web)
        {
            if (ratio <= epsilon * (web ? 33 : 9)) return 1;
            if (ratio <= epsilon * (web ? 38 : 10)) return 2;
            if (ratio <= epsilon * (web ? 42 : 14)) return 3;
            return 4;
        }

        internal static Axis Buckling(double area, double inertia, double fy, double lengthM, string curve, double gamma, double designArea)
        {
            var a = new Axis();
            double length = 1000 * lengthM;
            a.Curve = curve;
            a.Alpha = curve == "a" ? 0.21 : curve == "b" ? 0.34 : curve == "c" ? 0.49 : 0.76;
            a.Radius = Math.Sqrt(inertia / area);
            a.Slenderness = length / a.Radius;
            a.CriticalKN = Math.PI * Math.PI * E * inertia / (length * length) / 1000;
            a.Lambda = Math.Sqrt(designArea * fy / (a.CriticalKN * 1000));
            double sq = a.Lambda * a.Lambda;
            a.Phi = 0.5 * (1 + a.Alpha * (a.Lambda - 0.2) + sq);
            a.Chi = Math.Min(1, 1 / (a.Phi + Math.Sqrt(a.Phi * a.Phi - sq)));
            a.ResistanceKN = a.Chi * designArea * fy / gamma / 1000;
            return a;
        }

        public static CompressionResult Compression(Section s, int fy, double ly, double lz, bool sia)
        {
            if (!Steels.Contains(fy) || !(ly > 0 && ly <= 1000 && lz > 0 && lz <= 1000)
                || s.Tf > 40 || s.Tw > 40) throw new ArgumentException(L.T("Date în afara domeniului.", "Daten ausserhalb des Anwendungsbereichs."));
            var c = new CompressionResult();
            c.Epsilon = Math.Sqrt(235.0 / fy);
            double e = c.Epsilon;
            c.GammaSection = c.GammaBuckling = sia ? 1.05 : 1.00;
            c.GrossKN = Double.NaN;
            double iy = s.Iy, iz = s.Iz;
            string y = "c", z = "c";
            if (s.Flat)
            {
                c.LocalRule = L.T("Secțiune masivă, fără pereți subțiri", "Vollquerschnitt ohne dünnwandige Teile");
                c.LocalSummary = L.T("Platbandă liberă pe ambele margini longitudinale.", "Flachstahl mit zwei freien Längsrändern.");
            }
            else if (s.Family == "ROR")
            {
                c.WebRatio = s.H/s.Tw;
                c.WebClass = c.WebRatio <= 50*e*e ? 1 : c.WebRatio <= 70*e*e ? 2 : c.WebRatio <= 90*e*e ? 3 : 4;
                c.LocalRule = "D/t = "+L.F(c.WebRatio)+"    [50 / 70 / 90] × ε²";
                c.LocalSummary = "D/t = "+L.F(c.WebRatio);
                y = z = "a"; // hot-finished product only
            }
            else if (s.Family == "LNP")
            {
                if (s.IMin <= 0 || s.B != s.H) throw new ArgumentException("LNP: i min");
                iz = s.Area*s.IMin*s.IMin;
                iy = s.Iy+s.Iz-iz;
                // Equal isolated angles. Use full leg width as a conservative screen.
                c.FlangeRatio = s.B/s.Tw;
                c.FlangeClass = sia ? Classify(c.FlangeRatio,e,false) : (c.FlangeRatio <= 11.5*e ? 3 : 4);
                c.LocalRule = "b = h     b/t = "+L.F(c.FlangeRatio)+(sia ? "    [9 / 10 / 14] × ε" : "    ["+L.F(11.5)+" × ε]");
                c.LocalSummary = L.T("Cornier izolat, axe principale u/v.", "Einzelwinkel, Hauptachsen u/v.");
                y = z = sia ? "c" : "b";
            }
            else
            {
                bool box = s.Family == "RRW", channel = s.Family == "UPN";
                c.WebRatio = box ? (s.H - (sia ? 3 : 4)*s.Tw)/s.Tw : (s.H-2*(s.Tf+s.R))/s.Tw;
                c.FlangeRatio = box ? (s.B - (sia ? 3 : 4)*s.Tw)/s.Tw :
                    ((s.B-s.Tw)/(channel ? 1 : 2)-s.R)/s.Tf;
                c.WebClass = Classify(c.WebRatio,e,true);
                c.FlangeClass = Classify(c.FlangeRatio,e,box);
                c.LocalRule = "c/t = "+L.F(c.WebRatio)+" / "+L.F(c.FlangeRatio)+"    [33/38/42] "+(box?"":"[9/10/14] ")+"× ε";
                c.LocalSummary = (box ? L.T("Clase pereți h / b","Wandklassen h / b") : L.T("Inimă / talpă","Steg / Flansch"))+"   "+c.WebClass+" / "+c.FlangeClass;
                if (box) y = z = "a";
                else if (s.Welded) { y = "b"; z = "c"; }
                else if (!channel)
                {
                    bool narrow = (sia ? s.H-s.Tf : s.H)/s.B > 1.2;
                    y = narrow ? "a" : "b";
                    z = narrow ? "b" : "c";
                }
            }
            c.DesignArea = s.Area;
            if (c.SectionClass == 4)
            {
                // EN 1993-1-5 §4.4: only the internal web in uniform compression.
                // Equal effective zones keep the centroid. Elastic critical forces use gross I.
                if (sia || !s.IShape || c.FlangeClass == 4 || s.Welded) return c;
                c.LambdaP = c.WebRatio/(28.4*e*2);
                c.Rho = Math.Min(1,(c.LambdaP-0.22)/(c.LambdaP*c.LambdaP));
                c.DesignArea -= (1-c.Rho)*c.WebRatio*s.Tw*s.Tw;
                c.Effective = true;
            }
            c.GrossKN = c.DesignArea * fy / c.GammaSection / 1000;
            c.Y = Buckling(s.Area, iy, fy, ly, y, c.GammaBuckling, c.DesignArea);
            c.Z = Buckling(s.Area, iz, fy, lz, z, c.GammaBuckling, c.DesignArea);
            return c;
        }

        // EN 1993-1-8 Tab. 3.4 and SIA 263 Tab. 16 have the same model in this limited case.
        // No group resistance is inferred from this individual-bolt check.
        public static BoltResult Shear(int diameter, string grade, int count, int planes, bool threaded, double forceKN)
        {
            if (!Threads.ContainsKey(diameter) || (grade != "8.8" && grade != "10.9") ||
                !Counts.Contains(count) || (planes != 1 && planes != 2) || !(forceKN >= 0 && forceKN <= 1000000))
                throw new ArgumentException("Date în afara domeniului pentru forfecare.");
            var b = new BoltResult();
            b.Fub = grade == "8.8" ? 800 : 1000;
            b.Area = threaded ? Threads[diameter] : Math.PI * diameter * diameter / 4;
            b.Alpha = threaded && grade == "10.9" ? 0.5 : 0.6;
            b.PerPlaneKN = b.Alpha * b.Fub * b.Area / GammaBolt / 1000;
            b.PerBoltKN = planes * b.PerPlaneKN;
            b.ForcePerBoltKN = forceKN / count;
            return b;
        }
    }
}
