using System;
using System.Globalization;

namespace SteelDesignChecks
{
    internal static class L
    {
        public static bool German;
        public static string T(string ro, string ch) { return German ? ch : ro; }
        public static string F(double n, string format = "0.##")
        {
            if (Math.Abs(n) > 0 && (Math.Abs(n) < 0.005 || Math.Abs(n) >= 1e8)) format = "0.####E+0";
            return n.ToString(format, CultureInfo.InvariantCulture);
        }

        public static string Percent(double ratio, bool exact = false)
        {
            double threshold = exact ? 0.01 : 0.1;
            if (ratio > 0 && ratio * 100 < threshold) return "< " + F(threshold) + " %";
            if (ratio != 1 && Math.Round(ratio * 100, exact ? 2 : 1) == 100)
                return ratio > 1 ? "> 100 %" : "< 100 %";
            return F(100 * ratio, ratio >= 1000 ? "0.##E+0" : exact ? "0.00" : "0.0") + " %";
        }

        public static string[] Modes { get { return new[] {
            T("Compresiune centrică","Zentrischer Druck"), T("Întindere centrică","Zentrischer Zug"),
            T("Secțiune · N, My, Mz, Vz","Querschnitt · N, My, Mz, Vz"), T("Deversare · My","Biegedrillknicken · My"),
            T("Stabilitate · N, My, Mz, V","Stabilität · N, My, Mz, V")
        }; } }
        public static string[] Methods { get { return new[] {
            T("Mcr introdus manual","Mcr manuell eingeben"),
            T("Auto · moment constant","Auto · konstantes Moment"),
            T("Auto · momente la capete","Auto · Endmomente"),
            T("Auto · sarcină uniformă","Auto · Gleichlast"),
            T("Auto · forță la mijloc","Auto · mittige Einzellast"),
            T("Blocaj lateral și torsional continuu","Durchgehend dreh- und seitenfest")
        }; } }
        public static string[] Connections { get { return new[] { T("Forfecarea șuruburilor","Abscheren der Schrauben"),
            T("Sudură dublă de colț","Doppelkehlnaht") }; } }
        public static string Family(string family)
        {
            switch (family)
            {
                case "PL": return T("Placă / platbandă", "Blech / Flachstahl");
                case "WELD": return T("I sudat", "I geschweisst");
                default: return family;
            }
        }
    }
}
