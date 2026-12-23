using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace SteelDesignChecks
{
    [DataContract]
    internal sealed class Extra
    {
        [DataMember(IsRequired=true)] public int Mode = 0;
        [DataMember(IsRequired=true)] public bool Weld = false;
        [DataMember(IsRequired=true)] public double Width = 100;
        [DataMember(IsRequired=true)] public double Thickness = 10;
        [DataMember(IsRequired=true)] public double H = 300;
        [DataMember(IsRequired=true)] public double B = 160;
        [DataMember(IsRequired=true)] public double Tw = 10;
        [DataMember(IsRequired=true)] public double Tf = 12;
        [DataMember(IsRequired=true)] public double My = 0;
        [DataMember(IsRequired=true)] public double Mz = 0;
        [DataMember(IsRequired=true)] public double Vz = 0;
        [DataMember(IsRequired=true)] public double Mcr = 0;
        [DataMember(IsRequired=true)] public int WeldFy = 235;
        [DataMember(IsRequired=true)] public double Throat = 4;
        [DataMember(IsRequired=true)] public double Length = 100;
        [DataMember(IsRequired=true)] public double Filler = 510;
        [DataMember(IsRequired=true)] public double WeldForce = 0;
        public string Problem()
        {
            if (Mode < 0 || Mode > 4 || !Engine.Steels.Contains(WeldFy)) return L.T("Tip de calcul sau material invalid.", "Ungültige Berechnung oder Stahlsorte.");
            if (!(Width >= Thickness && Thickness >= 1 && Thickness <= 40 && Width <= 3000))
                return L.T("Placă. Introdu b ≥ t, b ≤ 3000 și 1 ≤ t ≤ 40 mm.", "Flachstahl. Es gilt b ≥ t, b ≤ 3000 und 1 ≤ t ≤ 40 mm.");
            if (!(H > 2*Tf && H <= 3000 && B > Tw && B <= 1500 && Tw >= 3 && Tf >= 3 && Tw <= 40 && Tf <= 40))
                return L.T("I sudat. h > 2tf, b > tw. Limite în mm pentru h ≤ 3000, b ≤ 1500 și grosimi 3–40.", "I geschweisst. h > 2tf, b > tw. Grenzen in mm für h ≤ 3000, b ≤ 1500 und Dicken 3–40.");
            if (!(Throat >= 3 && Throat <= 40 && Length >= Math.Max(30,6*Throat) && Length <= 150*Throat && Filler >= 300 && Filler <= 1000))
                return L.T("Sudură. a între 3 și 40 mm, max(30 mm, 6a) ≤ l ≤ 150a, fuE între 300 și 1000 MPa.", "Naht. a von 3 bis 40 mm, max(30 mm, 6a) ≤ l ≤ 150a, fuE von 300 bis 1000 MPa.");
            return null;
        }
    }

    [DataContract]
    internal sealed class BeamSettings
    {
        // Manual, uniform, linear, distributed, mid-span point, continuously restrained.
        [DataMember(IsRequired=true)] public int Method = 0;
        [DataMember(IsRequired=true)] public double Lb = 0;
        [DataMember(IsRequired=true)] public double Psi = 1;
        [DataMember(IsRequired=true)] public double Vy = 0;
        public bool Automatic { get { return Method >= 1 && Method <= 4; } }
        public bool Braced { get { return Method == 5; } }
    }

    [DataContract]
    internal sealed class Project
    {
        [DataMember(IsRequired = true)] public int Version = 3;
        [DataMember] public StiffenerSettings Rib = new StiffenerSettings();
        [DataMember] public BeamSettings Beam = new BeamSettings();
        [DataMember] public Extra Extra = new Extra();
        [DataMember(IsRequired = true)] public string Name = "Demo 01";
        [DataMember(IsRequired = true)] public string Standard = "EC3-2005";
        [DataMember(IsRequired = true)] public string Module = "Member";
        [DataMember(IsRequired = true)] public string Profile = "HEA 200";
        [DataMember(IsRequired = true)] public int Fy = 355;
        [DataMember(IsRequired = true)] public double N = 850;
        [DataMember(IsRequired = true)] public double Ly = 4;
        [DataMember(IsRequired = true)] public double Lz = 3.5;
        [DataMember(IsRequired = true)] public int Diameter = 20;
        [DataMember(IsRequired = true)] public int Count = 4;
        [DataMember(IsRequired = true)] public int Planes = 1;
        [DataMember(IsRequired = true)] public string Grade = "8.8";
        [DataMember(IsRequired = true)] public bool Threaded = true;
        [DataMember(IsRequired = true)] public double V = 240;

        public bool Sia { get { return Standard == "SIA263-2013"; } }
        public bool Joint { get { return Module == "Bolts"; } }
        public bool Stiffener { get { return Module == "Stiffeners"; } }
        public bool Unsupported { get { return Joint && !Extra.Weld && Sia && Threaded && Grade == "10.9"; } }
        public string Code { get { return Sia ? "SIA 263:2013" : Stiffener ? "EN 1993-1-5:2006" : (Joint ? "EN 1993-1-8:2005" : "EN 1993-1-1:2005"); } }
        public string Title { get { return Stiffener ? Rib.Title : Joint ? L.Connections[Extra.Weld ? 1 : 0] : L.Modes[Extra.Mode]; } }
        public Section Shape()
        {
            if (Profile == "PL") return Section.Plate(Extra.Width, Extra.Thickness);
            if (Profile == "WELD") return Section.Fabricated(Extra.H, Extra.B, Extra.Tw, Extra.Tf);
            return Section.Catalog[Profile];
        }

        public static string Number(double value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }

        public static bool Parse(string s, bool length, out double value)
        {
            value = 0;
            s = (s ?? "").Trim();
            return Regex.IsMatch(s, @"^[0-9]{1,7}(\.[0-9]{1,6})?$") &&
                Double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) &&
                (length ? value > 0 && value <= 1000 : value >= 0 && value <= 1000000);
        }

        public static bool ParsePsi(string text, out double value)
        {
            text=(text??"").Trim();
            bool negative=text.StartsWith("-",StringComparison.Ordinal);
            if(!Parse(negative ? text.Substring(1) : text,false,out value) || value>1 || text.Contains(" ")) return false;
            if(negative) value=-value;
            return true;
        }

        private static bool Valid(double d, bool length)
        {
            double parsed;
            return Parse(Number(d), length, out parsed) && parsed == d;
        }

        public void Validate()
        {
            if (Version != 3 || Beam == null || Extra == null || Rib == null || (Module != "Member" && !Joint && !Stiffener) || (Standard != "EC3-2005" && !Sia))
                throw new InvalidDataException(L.T("Versiune, modul sau normativ necunoscut.", "Ungültige oder nicht unterstützte Projektdatei."));
            if (String.IsNullOrWhiteSpace(Name) || Name.Length > 64 || Name.Any(Char.IsControl))
                throw new InvalidDataException(L.T("Introdu un nume de proiect de cel mult 64 de caractere.", "Projektname mit bis zu 64 Zeichen eingeben."));
            if (Profile == null || (Profile != "PL" && Profile != "WELD" && !Section.Catalog.ContainsKey(Profile)) || !Engine.Steels.Contains(Fy) ||
                !Valid(N, false) || !Valid(Ly, true) || !Valid(Lz, true))
                throw new InvalidDataException(L.T("Verifică profilul, oțelul, forța și lungimile de flambaj.", "Profil, Stahl, Kraft und Knicklängen prüfen."));
            foreach (var val in new[] { Extra.Width,Extra.Thickness,Extra.H,Extra.B,Extra.Tw,Extra.Tf,Extra.My,Extra.Mz,Extra.Vz,Extra.Mcr,Extra.Throat,Extra.Length,Extra.Filler,Extra.WeldForce })
                if (!Valid(val,false)) throw new InvalidDataException(L.T("Valoare numerică invalidă.", "Ungültiger Zahlenwert."));
            if (Beam.Method<0 || Beam.Method>5 || !Valid(Beam.Lb,false) || Beam.Lb>1000 ||
                !Valid(Beam.Vy,false) || !Valid(Math.Abs(Beam.Psi),false) || Math.Abs(Beam.Psi)>1)
                throw new InvalidDataException(L.T("Verifică metoda, Lb, Vy și raportul ψ între −1 și 1.","Verfahren, Lb, Vy und Verhältnis ψ zwischen −1 und 1 prüfen."));
            string issue = Extra.Problem();
            if (issue != null) throw new InvalidDataException(issue);
            if (Rib.Values.Any(value=>!Valid(value,false)))
                throw new InvalidDataException(L.T("Date numerice invalide la rigidizări.","Ungültige Zahlen für die Steifen."));
            if (!Valid(V, false) || !Engine.Threads.ContainsKey(Diameter) || !Engine.Counts.Contains(Count) ||
                (Grade != "8.8" && Grade != "10.9") || (Planes != 1 && Planes != 2))
                throw new InvalidDataException(L.T("Verifică datele introduse pentru îmbinare.", "Angaben zur Verbindung prüfen."));
        }

        public static Project Read(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > 32768) throw new InvalidDataException(L.T("Fișier prea mare pentru un proiect.", "Ungültige oder nicht unterstützte Projektdatei."));
                var project = (Project)new DataContractJsonSerializer(typeof(Project)).ReadObject(stream);
                if (project == null) throw new InvalidDataException(L.T("Lipsesc datele proiectului.", "Ungültige oder nicht unterstützte Projektdatei."));
                if (project.Version == 1) { project.Version = 2; project.Extra = new Extra(); }
                if (project.Version == 2)
                {
                    if (project.Extra==null || project.Extra.Mode>3) throw new InvalidDataException(L.T("Proiect v2 invalid.","Ungültiges v2-Projekt."));
                    project.Version=3;
                    project.Beam=new BeamSettings();
                }
                // Legacy projects have no stiffener data. Never invent a load
                // or repair a missing record for the active stiffener module.
                if (project.Rib==null && !project.Stiffener) project.Rib=new StiffenerSettings();
                project.Validate();
                return project;
            }
        }

        public void Save(string path)
        {
            Validate();
            using (var buffer = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(Project)).WriteObject(buffer, this);
                WriteFile(path, buffer.ToArray());
            }
        }

        public static void WriteFile(string path, byte[] data)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, data);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
