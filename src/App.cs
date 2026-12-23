using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Automation;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Steel Design Checks")]
[assembly: AssemblyProduct("Steel Design Checks")]
[assembly: AssemblyVersion("0.6.0.0")]

namespace SteelDesignChecks
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            try
            {
                var app = new Application();
                var screen = new Workspace();
                Rect available = SystemParameters.WorkArea;
                screen.Window.Width = Math.Min(screen.Window.Width, available.Width);
                screen.Window.Height = Math.Min(screen.Window.Height, available.Height);
                if (available.Height < 840 || available.Width < 1100)
                    screen.Window.WindowState = WindowState.Maximized;
                var pref = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SteelDesignChecks", "language.txt");
                try { if (File.Exists(pref) && File.ReadAllText(pref) == "de-CH") screen.Get<RadioButton>("German").IsChecked = true; }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
                bool previous = L.German;
                app.Run(screen.Window);
                if (previous != L.German)
                {
                    try { Directory.CreateDirectory(Path.GetDirectoryName(pref)); File.WriteAllText(pref, L.German ? "de-CH" : "ro-RO"); }
                    catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.GetBaseException().Message, "Steel Design Checks", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    internal sealed partial class Workspace
    {
        public readonly Window Window;
        private bool updating, dirty;
        private string filename;
        private Project current;
        private string error;
        private static string T(string ro,string ch) { return L.T(ro,ch); }
        private string ProjectFilter { get { return T("Proiect Steel Design Checks","Steel Design Checks Projekt")+" (*.metal)|*.metal"; } }
        private static readonly string[] Families = { "IPE","HEA","HEB","HEM","RRW","ROR","LNP","UPN","PL","WELD" };
        private readonly List<Action> translations = new List<Action>();
        private readonly Dictionary<string,string> lastProfiles = new Dictionary<string,string>();
        private static readonly string[] MoreNumbers = { "Width","Thickness","H","B","Tw","Tf","My","Mz","Vz","Mcr","Throat","Length","Filler","WeldForce" };
        private string Family { get { return Families[List("Family").SelectedIndex]; } }
        private void Visible(string id,bool on) { Get<FrameworkElement>(id).Visibility=on?Visibility.Visible:Visibility.Collapsed; }

        private void Remember(DependencyObject item,DependencyProperty property)
        {
            string value=item.GetValue(property) as string;
            if (value==null || !value.Contains("|")) return;
            string[] pair=value.Split('|');
            translations.Add(delegate { item.SetValue(property,T(pair[0],pair[1])); });
        }

        private void Collect(DependencyObject el)
        {
            if (el is TextBlock) Remember(el,TextBlock.TextProperty);
            if (el is ContentControl) Remember(el,ContentControl.ContentProperty);
            if (el is FrameworkElement)
            {
                Remember(el,FrameworkElement.ToolTipProperty);
                Remember(el,AutomationProperties.NameProperty);
            }
            foreach (object child in LogicalTreeHelper.GetChildren(el))
                if (child is DependencyObject) Collect((DependencyObject)child);
        }

        private void ReplaceOptions(string id, string[] options)
        {
            int before=List(id).SelectedIndex;
            List(id).ItemsSource=options;
            List(id).SelectedIndex=Math.Max(0,before);
        }

        private void Translate()
        {
            updating=true;
            try
            {
                L.German=Tab("German").IsChecked==true;
                foreach(var apply in translations) apply();
                ReplaceOptions("Mode",L.Modes);
                ReplaceOptions("RibPosition",new[]{T("Reazem de capăt","Endauflager"),T("Forță concentrată în câmp","Einzellast im Feld")});
                ReplaceOptions("RibCount",new[]{T("Două plăci simetrice","Zwei symmetrische Steifen"),T("O placă · doar geometrie","Einseitig · nur Geometrie")});
                ReplaceOptions("Method",L.Methods);
                ReplaceOptions("Connection",L.Connections);
                ReplaceOptions("Family",Families.Select(L.Family).ToArray());
                ReplaceOptions("Cut",new[] { T("Prin filet","Im Gewinde"),T("Prin tija netedă","Im Schaft") });
                if (current!=null)
                {
                    if(Family=="RRW" || Family=="ROR") Profiles(current.Profile);
                }
            }
            finally { updating=false; }
            if (current!=null) Refresh();
        }

        private static string SizeKey(Section s)
        {
            return s.Family=="RRW" ? L.F(s.H)+" × "+L.F(s.B) : L.F(s.H);
        }

        private void Profiles(string requested, bool keepSize=false)
        {
            bool custom=Family=="PL" || Family=="WELD";
            var profiles=Section.Catalog.Values.Where(s=>s.Family==Family)
                .OrderBy(s=>s.H).ThenBy(s=>s.B).ThenBy(s=>s.Tw).ToArray();
            if(requested==null) lastProfiles.TryGetValue(Family,out requested);
            if (Family=="RRW" || Family=="ROR")
            {
                if(!keepSize)
                {
                    List("Tube").ItemsSource=profiles.Select(SizeKey).Distinct().ToArray();
                    List("Tube").SelectedItem=SizeKey(profiles.FirstOrDefault(o=>o.Name==requested)??profiles.First());
                }
                profiles=profiles.Where(s=>SizeKey(s)==Selected("Tube")).ToArray();
            }
            var options=custom? new[]{Family} : profiles.Select(s=>s.Name).ToArray();
            List("Profile").ItemsSource=options;
            List("Profile").SelectedItem=requested!=null && options.Contains(requested)?requested:options.First();
        }
        private static readonly Brush Ink = ColorBrush("#15334C");
        private static readonly Brush Slate = ColorBrush("#526B80");
        private static readonly Brush Green = ColorBrush("#087C78");
        private static readonly Brush Red = ColorBrush("#BA3B28");
        private static readonly Brush Amber = ColorBrush("#95600D");

        internal T Get<T>(string id) where T : FrameworkElement { return (T)Window.FindName(id); }
        private TextBox Box(string id) { return Get<TextBox>(id); }
        private ComboBox List(string id) { return Get<ComboBox>(id); }
        private RadioButton Tab(string id) { return Get<RadioButton>(id); }
        private bool Joint { get { return Tab("BoltTab").IsChecked == true; } }
        private bool Sia { get { return Tab("Swiss").IsChecked == true; } }
        private void Label(string id, string value) { Get<TextBlock>(id).Text = value; }
        private string Selected(string id) { return (string)List(id).SelectedItem; }

        public Workspace()
        {
            using (var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
                Window = (Window)XamlReader.Load(resource);
            Collect(Window);
            Translate();
            List("WeldFy").ItemsSource = Engine.Steels.Select(x => "S" + x).ToArray();
            List("Steel").ItemsSource = Engine.Steels.Select(x => "S" + x).ToArray();
            List("Diameter").ItemsSource = Engine.Threads.Keys.OrderBy(x => x).Select(x => "M" + x).ToArray();
            List("Count").ItemsSource = Engine.Counts.Select(x => x.ToString()).ToArray();
            List("Planes").ItemsSource = new[] { "1", "2" };
            List("Grade").ItemsSource = new[] { "8.8", "10.9" };
            List("Family").SelectionChanged += delegate {
                if(updating) return;
                updating=true;
                try { Profiles(null); } finally { updating=false; }
                Changed();
            };
            List("Tube").SelectionChanged += delegate {
                if(updating) return;
                updating=true;
                try { Profiles(null,true); } finally { updating=false; }
                Changed();
            };
            Tab("Romanian").Checked += delegate { Translate(); };
            Tab("German").Checked += delegate { Translate(); };

            foreach (string id in new[] { "Force", "Ly", "Lz", "Shear", "ProjectName", "Vy", "Psi", "Lb" }.Concat(MoreNumbers).Concat(RibNumbers))
            {
                Box(id).TextChanged += delegate { Changed(); };
                Box(id).GotKeyboardFocus += (o, e) => ((TextBox)o).SelectAll();
                if(id!="ProjectName") Box(id).PreviewKeyDown += DecimalKey;
            }
            foreach (string id in new[] { "Profile", "Steel", "Diameter", "Count", "Grade", "Planes", "Cut","Mode","Method","Connection","WeldFy","RibCount","RibPosition" })
                List(id).SelectionChanged += delegate { Changed(); };
            foreach (string id in new[] { "Euro", "Swiss", "MemberTab", "RibTab", "BoltTab" })
                Tab(id).Checked += delegate { Changed(); };
            Get<Button>("RibInfo").Click += delegate { OpenGuide(); };
            Get<Button>("FitRibs").Click += delegate { FitRibs(); };
            Get<Button>("UseThickness").Click += delegate { if(ribSuggestion>0) Box("RibThickness").Text=Project.Number(ribSuggestion); };
            Get<Button>("ModeInfo").Click += delegate { OpenGuide(); };
            Get<Button>("ConnectionInfo").Click += delegate { OpenGuide(); };
            Get<Button>("IncludeStability").Click += delegate { List("Mode").SelectedIndex=4; };
            Get<Button>("NewButton").Click += delegate { NewProject(); };
            Get<Button>("OpenButton").Click += delegate { Open(); };
            Get<Button>("SaveButton").Click += delegate { Save(false); };
            Get<Button>("ReportButton").Click += delegate { Export(); };
            Window.Closing += (o, e) => e.Cancel = !MayLeave();
            Window.PreviewKeyDown += (o, e) =>
            {
                if (e.Key==Key.F1 && Keyboard.Modifiers==ModifierKeys.None)
                {
                    e.Handled=true;
                    if(!e.IsRepeat) OpenGuide();
                    return;
                }
                if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.S)
                {
                    e.Handled = true;
                    Save(true);
                    return;
                }
                if (Keyboard.Modifiers != ModifierKeys.Control) return;
                e.Handled = true;
                switch (e.Key)
                {
                    case Key.N: NewProject(); break;
                    case Key.O: Open(); break;
                    case Key.S: Save(false); break;
                    case Key.E: Export(); break;
                    default: e.Handled = false; break;
                }
            };
            LoadProject(new Project { Name="HEA 200 · Demo", Rib=new StiffenerSettings { Force=350 }, N=420, Ly=4, Lz=4,
                Extra=new Extra{Mode=4,My=42,Mz=6,Vz=42},
                Beam=new BeamSettings{Method=3,Lb=4} }, null);
        }

        internal void LoadProject(Project p, string path)
        {
            p.Validate();
            updating = true;
            try
            {
                filename = path;
                Box("ProjectName").Text = p.Name;
                Tab(p.Stiffener ? "RibTab" : p.Joint ? "BoltTab" : "MemberTab").IsChecked = true;
                List("RibPosition").SelectedIndex=p.Rib.Support?0:1;
                List("RibCount").SelectedIndex=p.Rib.Both?0:1;
                ribValues=p.Rib.Values;
                for(int i=0;i<ribValues.Length;i++) Box(RibNumbers[i]).Text=Project.Number(ribValues[i]);
                Tab(p.Sia ? "Swiss" : "Euro").IsChecked = true;
                var x = p.Extra;
                lastProfiles.Clear();
                List("Family").SelectedIndex = Array.IndexOf(Families,p.Shape().Family);
                Profiles(p.Profile);
                List("Mode").SelectedIndex = x.Mode;
                List("Method").SelectedIndex = p.Beam.Method;
                Box("Vy").Text=Project.Number(p.Beam.Vy);
                Box("Lb").Text=Project.Number(p.Beam.Lb);
                Box("Psi").Text=Project.Number(p.Beam.Psi);
                List("Connection").SelectedIndex = x.Weld ? 1 : 0;
                List("WeldFy").SelectedItem = "S"+x.WeldFy;
                var values = new[]{ x.Width,x.Thickness,x.H,x.B,x.Tw,x.Tf,x.My,x.Mz,x.Vz,x.Mcr,x.Throat,x.Length,x.Filler,x.WeldForce };
                for(int i=0;i<values.Length;i++) Box(MoreNumbers[i]).Text=Project.Number(values[i]);
                List("Steel").SelectedItem = "S" + p.Fy;
                Box("Force").Text = Project.Number(p.N);
                Box("Ly").Text = Project.Number(p.Ly);
                Box("Lz").Text = Project.Number(p.Lz);
                List("Diameter").SelectedItem = "M" + p.Diameter;
                List("Grade").SelectedItem = p.Grade;
                List("Count").SelectedItem = p.Count.ToString();
                List("Planes").SelectedItem = p.Planes.ToString();
                List("Cut").SelectedIndex = p.Threaded ? 0 : 1;
                Box("Shear").Text = Project.Number(p.V);
            }
            finally { updating = false; }
            dirty = false;
            Refresh();
            Get<ScrollViewer>("PageScroll").ScrollToTop();
        }

        private void Changed()
        {
            if (updating) return;
            dirty = true;
            Refresh();
        }

        private void UpdateTitle()
        {
            string name = filename == null ? T("Proiect nesalvat","Ungespeichertes Projekt") : Path.GetFileName(filename);
            Window.Title = (dirty ? "* " : "") + name + "   —   Steel Design Checks";
            Label("FileStatus", (dirty ? T("Modificat    •    ","Geändert    •    ") : "") + name);
            Get<TextBlock>("FileStatus").ToolTip = filename;
        }

        private static void DecimalKey(object sender, KeyEventArgs e)
        {
            // A numeric keypad key is independent of the operating system's locale.
            if (e.Key!=Key.Decimal || Keyboard.Modifiers!=ModifierKeys.None) return;
            e.Handled=true;
            var field=(TextBox)sender;
            if (field.Text.Length-field.SelectionLength>=field.MaxLength) return;
            int pos=field.SelectionStart;
            field.SelectedText=".";
            field.Select(pos+1,0);
        }

        private string ReadNumber(string id, string caption, bool length, out double result)
        {
            var field = Box(id);
            bool ok = Project.Parse(field.Text, length, out result);
            if (ok) field.ClearValue(Control.BorderBrushProperty);
            else field.BorderBrush = Red;
            if (ok) return null;
            if (field.Text.Contains(",")) return caption + T(" folosește numai punctul zecimal. Exemplu 3.5.",
                " erfordert einen Dezimalpunkt. Beispiel 3.5.");
            return caption + (length ? T(" trebuie să fie între 0 (exclusiv) și 1000 m."," muss über 0 und höchstens 1000 m sein.") :
                T(" trebuie să fie între 0 și 1 000 000."," muss zwischen 0 und 1 000 000 liegen.")) +
                T(" Max. 6 zecimale."," Max. 6 Dezimalstellen.");
        }

        private void Refresh()
        {
            var p = new Project {
                Name = Box("ProjectName").Text.Trim(), Standard = Sia ? "SIA263-2013" : "EC3-2005",
                Module = Tab("RibTab").IsChecked==true ? "Stiffeners" : Joint ? "Bolts" : "Member", Profile = Selected("Profile"),
                Fy = Int32.Parse(Selected("Steel").Substring(1)),
                Diameter = Int32.Parse(Selected("Diameter").Substring(1)), Grade = Selected("Grade"),
                Count = Int32.Parse(Selected("Count")), Planes = Int32.Parse(Selected("Planes")),
                Threaded = List("Cut").SelectedIndex == 0
            };
            lastProfiles[Family]=p.Profile;
            var x=p.Extra;
            x.Mode=List("Mode").SelectedIndex;
            x.Weld=List("Connection").SelectedIndex==1;
            x.WeldFy=Int32.Parse(Selected("WeldFy").Substring(1));
            string n=ReadNumber("Force","NEd",false,out p.N);
            string ly=ReadNumber("Ly",Family=="LNP"?"Lcr,u":"Lcr,y",true,out p.Ly);
            string lz=ReadNumber("Lz",Family=="LNP"?"Lcr,v":"Lcr,z",true,out p.Lz);
            string v=ReadNumber("Shear","VEd",false,out p.V);
            error=n ?? ly ?? lz ?? v;
            ReadRibs(p);
            double[] values=new double[MoreNumbers.Length];
            for(int i=0;i<values.Length;i++)
            {
                string id=MoreNumbers[i];
                string issue=ReadNumber(id,Get<TextBlock>(id+"Label").Text,false,out values[i]);
                if(id=="Mcr" && issue!=null) { values[i]=0; continue; }
                error=error??issue;
            }
            x.Width=values[0]; x.Thickness=values[1]; x.H=values[2]; x.B=values[3]; x.Tw=values[4]; x.Tf=values[5];
            x.My=values[6]; x.Mz=values[7]; x.Vz=values[8]; x.Mcr=values[9]; x.Throat=values[10]; x.Length=values[11];
            x.Filler=values[12]; x.WeldForce=values[13];
            var beam=p.Beam;
            beam.Method=List("Method").SelectedIndex;
            bool combined=x.Mode==4, lateral=x.Mode==3, bending=combined || x.Mode==2;
            bool shapeI=Family=="WELD" || Family!="PL" && Section.Catalog[p.Profile].IShape;
            bool panel=lateral || combined && (shapeI || (Family=="RRW" && p.Shape().H!=p.Shape().B && x.My>0));
            bool torsion=combined && !Sia && shapeI && !beam.Braced && p.N>0;
            bool showLength=panel && (beam.Automatic || torsion);
            bool showMcr=panel && beam.Method==0 && (lateral || x.My>0);
            if(showMcr && !Joint && !p.Stiffener) { string issue=ReadNumber("Mcr","Mcr",false,out x.Mcr); error=error??issue; }
            string vy=ReadNumber("Vy","Vy",false,out beam.Vy);
            string lb=ReadNumber("Lb","Lb",false,out beam.Lb);
            if(beam.Lb>1000) lb=T("Lb nu poate depăși 1000 m.","Lb darf höchstens 1000 m betragen.");
            if(vy!=null && (!combined || Joint || p.Stiffener)) beam.Vy=0; else error=error??vy;
            if(lb!=null && (!showLength || Joint || p.Stiffener)) beam.Lb=0; else error=error??lb;
            var psi=Box("Psi");
            if(!Project.ParsePsi(psi.Text,out beam.Psi))
            {
                beam.Psi=1;
                if(!Joint && !p.Stiffener && panel && beam.Method==2)
                {
                    psi.BorderBrush=Red;
                    error=error??T("ψ între −1 și 1. Folosește punctul zecimal, de exemplu -0.5.","ψ zwischen −1 und 1. Dezimalpunkt verwenden, z. B. -0.5.");
                }
            }
            else psi.ClearValue(Control.BorderBrushProperty);
            if (error==null)
            {
                try { p.Validate(); }
                catch (InvalidDataException ex) { error=ex.Message; }
            }
            current=p;
            UpdateTitle();
            Visible("MemberFields",!Joint); Visible("JointFields",Joint);
            Visible("TubeGroup",Family=="RRW" || Family=="ROR");
            Label("TubeLabel",Family=="RRW"?"h × b   [mm]":"Ø   [mm]");
            Visible("ProfileGroup",Family!="PL" && Family!="WELD");
            Visible("PlateFields",Family=="PL"); Visible("Fabricated",Family=="WELD");
            Visible("ForceGroup",!lateral); Visible("Lengths",x.Mode==0 || combined);
            Visible("Moments",x.Mode>=2); Visible("MzGroup",bending);
            Visible("IncludeStability",x.Mode==2);
            Visible("Shears",bending); Visible("VyGroup",combined);
            Visible("BeamPanel",panel); Visible("McrGroup",showMcr); Visible("LbGroup",showLength);
            Visible("PsiGroup",panel && beam.Method==2);
            Grid.SetColumn(Get<StackPanel>("McrGroup"),showLength?2:0);
            Label("LbLabel",beam.Automatic?(torsion?"Lb = LT   [m]":"Lb   [m]"):"LT   [m]");
            Label("BeamHint",beam.Braced ? T("Numai cu blocaj continuu verificat la deplasare laterală și răsucire.","Nur bei nachgewiesener durchgehender Seiten- und Drehhalterung.") :
                beam.Automatic ? T("Lb între reazeme tip furcă, deplanare liberă. Sarcină prin centrul de forfecare.","Lb zwischen Gabellagern, freie Verwölbung. Last im Schubmittelpunkt.") +
                (beam.Method==2 ? T(" ψ = Mmic/Mmare cu semn. Folosește momentele interioare la capete."," ψ = Mklein/Mgross mit Vorzeichen der inneren Endmomente.") :
                beam.Method>=3 ? T(" Momente nule la capete."," Endmomente null.") : "") :
                (torsion?T("LT este lungimea efectivă de flambaj prin răsucire. ","LT ist die wirksame Drillknicklänge. "):"")+
                (showMcr?T("Mcr din calculul separat pentru rezemările și încărcarea reale.","Mcr für die tatsächliche Lagerung und Last separat ermitteln."):""));
            Visible("BoltFields",!x.Weld); Visible("WeldFields",x.Weld); Visible("FillerGroup",Sia);
            Label("LyLabel",Family=="LNP"?"Lcr,u   [m]":"Lcr,y   [m]");
            Label("LzLabel",Family=="LNP"?"Lcr,v   [m]":"Lcr,z   [m]");
            Label("ForceLabel",(x.Mode==0 || combined?T("Compresiune","Druck"):x.Mode==1?T("Întindere","Zug"):T("Efort axial în modul","Betrag Normalkraft"))+" NEd   [kN]");
            Label("ModuleTitle",p.Title);
            string[] hints={ T("Efort pozitiv de calcul și lungimi efective de flambaj pe cele două axe.","Positive Druckkraft und effektive Knicklängen für beide Achsen."),
                T("Întindere pe secțiunea brută fără goluri.","Zug am Bruttoquerschnitt ohne Löcher."),
                T("Estimare elastică. Introdu valorile absolute, fără semn.","Elastische Abschätzung. Absolute Werte ohne Vorzeichen eingeben."),
                T("My maxim în modul. Alege calculul automat sau introdu Mcr.","Maximaler Betrag von My. Mcr berechnen lassen oder eingeben."),
                T("Compresiune și maximele absolute din aceeași combinație. Toate verificările apar în același PDF.","Druck und Maximalbeträge derselben Kombination. Alle Nachweise in einem PDF.") };
            Label("ModuleNote",Joint ? (x.Weld ? T("Două cordoane de colț la 90°, încărcate uniform.","Zwei gleichmässig belastete Kehlnähte bei 90°.") :
                T("Șuruburi nepretensionate, încărcate uniform.","Nicht vorgespannte Schrauben mit gleichmässiger Last.")) : hints[x.Mode]);
            Label("CodeLabel", p.Code);
            string gamma = Joint ? "γM2 = "+L.F(1.25) : Sia ? "γM1 = "+L.F(1.05) : "γM0 = γM1 = "+L.F(1,"0.00");
            Label("CodeNote", gamma + "   ·   "+(Sia ? (Joint ? (x.Weld?"§ 6.3.2.2":"Tab. 16") : x.Mode==0 ?
                T("Element principal, λ ≤ 200.","Haupttragglied, λ ≤ 200.") : T("Calcul static.","Statischer Nachweis.")) :
                T("Fără anexă națională.","Ohne nationalen Anhang.")));
            RibLayout(p,shapeI);
            Visible("InputWarning",error!=null);
            Label("InputWarning",error??"");
            Get<Button>("ReportButton").IsEnabled=error==null && !p.Unsupported;
            ShowResults(p);
        }

        internal Action<Guide> ShowGuide { get; set; }
        private void OpenGuide()
        {
            // The guide is independent of input validation, even while typing a value.
            Section s=null;
            try { s=current.Shape(); }
            catch(ArgumentException) { /* An unfinished plate or weld uses a labelled example. */ }
            var guide=new Guide(Joint,List("Mode").SelectedIndex,List("Connection").SelectedIndex,s,current.Planes==2);
            if(current.Stiffener)
            {
                guide.Get<TextBlock>("Context").Text=current.Rib.Title;
                guide.Topics[Phenomenon.Patch].IsChecked=true;
            }
            if(ShowGuide!=null) { ShowGuide(guide); return; }
            guide.Window.Owner=Window;
            guide.Window.ShowDialog();
        }

        private bool MayLeave()
        {
            if (!dirty) return true;
            var answer = MessageBox.Show(Window, T("Salvezi modificările înainte de a închide proiectul?","Änderungen vor dem Schliessen speichern?"),
                "Steel Design Checks", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            return answer == MessageBoxResult.No || (answer == MessageBoxResult.Yes && Save(false));
        }

        private void NewProject()
        {
            if (!MayLeave()) return;
            LoadProject(new Project { Name = T("Proiect nou","Neues Projekt"), Standard = current.Standard, Module = current.Module,
                Extra = new Extra { Mode = 4 }, N = 0, V = 0, Ly = 3, Lz = 3 }, null);
            Box("ProjectName").Focus();
        }

        private void Open()
        {
            var d = new OpenFileDialog { Filter = ProjectFilter, Title = T("Deschide proiectul","Projekt öffnen") };
            if (d.ShowDialog(Window) != true) return;
            try
            {
                if (!String.Equals(Path.GetExtension(d.FileName), ".metal", StringComparison.OrdinalIgnoreCase))
                {
                    Warn(T("Alege un fișier cu extensia .metal.","Eine Datei mit der Endung .metal auswählen."));
                    return;
                }
                // Validate before offering to discard unsaved changes. If the user saves to
                // this same path in the prompt, the just-saved version takes precedence.
                var incoming = Project.Read(d.FileName);
                if (!MayLeave()) return;
                if (String.Equals(filename, d.FileName, StringComparison.OrdinalIgnoreCase))
                    incoming = Project.Read(d.FileName);
                LoadProject(incoming, d.FileName);
            }
            catch (Exception e) { Warn(T("Nu pot deschide proiectul. ","Projekt kann nicht geöffnet werden. ") + e.GetBaseException().Message); }
        }

        private void Warn(string text)
        {
            MessageBox.Show(Window, text, "Steel Design Checks", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private string SafeName()
        {
            string name = String.Concat(current.Name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
            return name.Trim().TrimEnd('.');
        }

        private bool Save(bool asNew)
        {
            if (error != null) { Warn(error); return false; }
            string path = filename;
            if (asNew || path == null)
            {
                var d = new SaveFileDialog { Title = T("Salvează proiectul","Projekt speichern"), Filter = ProjectFilter, FileName = SafeName() + ".metal",
                    DefaultExt = ".metal", AddExtension = true };
                if (d.ShowDialog(Window) != true) return false;
                path = d.FileName;
            }
            if (!String.Equals(Path.GetExtension(path), ".metal", StringComparison.OrdinalIgnoreCase))
            {
                Warn(T("Salvează proiectul cu extensia .metal.","Projekt mit der Endung .metal speichern."));
                return false;
            }
            try
            {
                current.Save(path);
                filename = path;
                dirty = false;
                UpdateTitle();
                return true;
            }
            catch (Exception e) { Warn(T("Nu pot salva proiectul. ","Projekt kann nicht gespeichert werden. ") + e.GetBaseException().Message); return false; }
        }

        private void Export()
        {
            if (error != null) { Warn(error); return; }
            if (current.Unsupported || (current.Stiffener && Assessment.For(current).Blocked)) { Warn(Assessment.For(current).Notes); return; }
            var d = new SaveFileDialog {
                Title=T("Exportă breviar PDF","Berechnung als PDF speichern"),Filter="PDF (*.pdf)|*.pdf",
                FileName=SafeName()+" - "+current.Title.Replace("/","-")+(Sia?" SIA":" EC3")+T(" RO"," DE")+".pdf",
                DefaultExt=".pdf", AddExtension=true
            };
            if (d.ShowDialog(Window)!=true) return;
            if (!String.Equals(Path.GetExtension(d.FileName),".pdf",StringComparison.OrdinalIgnoreCase))
            {
                Warn(T("Folosește extensia .pdf.","Bitte die Endung .pdf verwenden."));
                return;
            }
            try
            {
                Project.WriteFile(d.FileName, Report.Pdf(current));
                MessageBox.Show(Window,T("Breviar PDF salvat","PDF gespeichert")+"\n\n"+d.FileName,
                    "Steel Design Checks", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception e) { Warn(T("Eroare la exportul PDF. ","Fehler beim PDF-Export. ")+e.GetBaseException().Message); }
        }
    }
}
