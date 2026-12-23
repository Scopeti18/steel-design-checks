using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SteelDesignChecks
{
    internal static class Tests
    {
        private static int checks;
        private static void Check(bool value, string label)
        {
            if (!value) throw new Exception("Check failed: " + label);
            ++checks;
        }

        [STAThread]
        public static int Main()
        {
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ro-RO");
                EngineTests.Run();
                SectionTests.Run();
                CriticalTests.Run();
                EcInteractionTests.Run();
                SiaInteractionTests.Run();
                CombinedTests.Run();
                StiffenerTests.Run();
                Inputs();
                Reports();
                UI();
                Console.WriteLine("Application: {0} checks passed.", checks);
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
        }

        private static void Inputs()
        {
            double x;
            Check(!Project.Parse("4,25", true, out x), "decimal comma must be rejected");
            foreach (bool de in new[] {true,false})
            {
                L.German=de;
                Check(L.F(1.05)=="1.05" && L.Percent(0.125)=="12.5 %" && Project.Number(3.125)=="3.125","dot in both languages");
                Check(!Project.Parse("1,000", false, out x) && !Project.Parse("0,05",false, out x),"no commas");
            }
            Check(Project.Parse("3.55", true, out x) && x == 3.55, "decimal dot");
            Check(Project.Parse("0", false, out x) && x == 0, "zero force");
            foreach (string invalid in new[] { "", "NaN", "0", "3,5.0", "-50", "1e3", "2.0000001", "1001", "1 000" })
                Check(!Project.Parse(invalid, true, out x), "invalid length " + invalid);
            Check(Workspace.Percent(1.000002).StartsWith(">"), "rounding above limit");
            Check(Workspace.Percent(0.99999).StartsWith("<"), "rounding below limit");
            string file = "build/roundtrip.metal";
            var p = new Project { Standard = "SIA263-2013", Module = "Bolts", Name = "Șantier Zürich", V = 144.55, Lz = 6.234567 };
            p.Save(file);
            p.Save(file);
            var reload = Project.Read(file);
            Check(reload.Joint && reload.Sia && reload.Name == p.Name && reload.V == p.V && reload.Lz == p.Lz, "persistence");
            foreach (var bad in new[] { new Project { Standard = "NA" }, new Project { N = -0.000001 },
                new Project { Module = "" }, new Project { Ly = Double.NaN }, new Project { Profile = "unknown" } })
            {
                bool refused = false;
                try { bad.Save(file); } catch (InvalidDataException) { refused = true; }
                Check(refused && Project.Read(file).Name == p.Name, "bad project must leave original intact");
            }
            File.WriteAllText("build/corrupt.metal", "{\"Name\":\"bad\"}");
            bool invalidFile = false;
            try { Project.Read("build/corrupt.metal"); } catch (System.Runtime.Serialization.SerializationException) { invalidFile = true; }
            Check(invalidFile, "incomplete JSON");
        }

        private static void Reports()
        {
            Directory.CreateDirectory("build/examples");
            foreach (var de in new[] {false,true})
            {
                L.German=de;
                string suffix=de?"-DE.pdf":"-RO.pdf";
                foreach (var code in new[]{"EC3-2005","SIA263-2013"})
                {
                    foreach(var section in Section.Catalog.Values)
                    foreach(int fy in Engine.Steels)
                    {
                        var p=new Project { Standard=code,Profile=section.Name,Fy=fy };
                        var a=Assessment.For(p);
                        Check(a.Blocked ? a.Checks.Count==0 : a.Checks.Count==3 && a.Checks.All(r=>r.Ratio>=0 && !Double.IsInfinity(r.Ratio)),"catalog checks "+p.Profile);
                    }
                    foreach (string file in Directory.GetFiles("examples","*.metal"))
                    {
                        var p=Project.Read(file);
                        if(p.Standard!=code) continue;
                        byte[] bytes=Report.Pdf(p);
                        Check(bytes.Length>4000 && System.Text.Encoding.ASCII.GetString(bytes,0,5)=="%PDF-","export "+file);
                        File.WriteAllBytes("build/examples/"+Path.GetFileNameWithoutExtension(file)+suffix,bytes);
                    }
                    foreach (int m in new[]{1,2,3})
                    {
                        var p=new Project {Standard=code,Profile="HEM 200",N=100,Extra=new Extra{Mode=m,My=30,Mz=7,Vz=25,Mcr=300}};
                        var a=Assessment.For(p);
                        Check(!a.Blocked && a.Checks.Count==(m==1?1:m==2?5:2),"new member modes");
                        File.WriteAllBytes("build/"+code+"-"+m+suffix,Report.Pdf(p));
                    }
                    var weld = new Project {Module="Bolts",Standard=code,Extra=new Extra{Weld=true,WeldForce=60}};
                    var test=Assessment.For(weld);
                    Check(test.Checks.Count==(weld.Sia?2:1),"weld sections");
                    Check(Math.Abs(test.Checks[0].Ratio-60/(800*(weld.Sia?244.8:360/(Math.Sqrt(3)*1.25*0.8))/1000))<1e-9,"weld resistance");
                    var unsupported = new Project {Standard=code,Module="Bolts",Grade="10.9",Threaded=true};
                    try {Report.Pdf(unsupported); Check(!unsupported.Sia,"bolt support");}
                    catch(InvalidOperationException) {Check(unsupported.Sia,"SIA 10.9 threaded");}
                    File.WriteAllBytes("build/"+code+"-extreme"+suffix,Report.Pdf(new Project{Standard=code,Profile="IPE 300",Name=new String('W',64),Ly=0.000001,Lz=999,N=1000000}));
                }
            }
            L.German=false;
        }

        internal static void Render(Workspace ui, string name, int width, int height)
        {
            var element = (FrameworkElement)ui.Window.Content;
            element.Measure(new Size(width, height));
            element.Arrange(new Rect(0, 0, width, height));
            element.UpdateLayout();
            var render = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            render.Render(element);
            using (var file = File.Create("build/" + name + ".png"))
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(render));
                encoder.Save(file);
            }
            var viewer = ui.Get<ScrollViewer>("PageScroll");
            Console.WriteLine("{0} page {1:0}x{2:0} viewport {3:0}x{4:0}", name,
                viewer.ExtentWidth, viewer.ExtentHeight, viewer.ViewportWidth, viewer.ViewportHeight);
        }

        private static void UI()
        {
            var app = new Application();
            var ui = new Workspace();
            var status = ui.Get<TextBlock>("ResultStatus");
            var details = ui.Get<TextBlock>("Details");
            var checksPanel = ui.Get<Panel>("Checks");
            var export = ui.Get<Button>("ReportButton");
            Check(Section.Catalog.Count == 499, "catalog");
            Check(status.Text.Contains("Maxim") && checksPanel.Children.Count >= 10,"live combined default");
            Render(ui,"combined",1194,1120);
            GuideTests.Run(ui);
            var method=ui.Get<ComboBox>("Method");
            method.SelectedIndex=2;
            ui.Get<TextBox>("Psi").Text="-0,5";
            Check(!export.IsEnabled && checksPanel.Children.Count==0,"comma psi");
            ui.Get<TextBox>("Psi").Text="-0.5";
            Check(export.IsEnabled && details.Text.Contains("Mcr"),"signed psi");
            ui.Get<RadioButton>("German").IsChecked=true;
            Check(method.SelectedIndex==2 && ui.Get<TextBox>("Psi").Text=="-0.5" && details.Text.Contains("Mcr"),"preserve signed psi");
            Render(ui,"kombiniert",992,690);
            method.SelectedIndex=0;
            Check(checksPanel.Children.Count==0 && details.Text.Contains("Mcr"),"manual Mcr needed");
            ui.Get<TextBox>("Mcr").Text="240.25";
            Check(details.Text.Contains("240.25"),"manual value");
            ui.Get<TextBox>("Mcr").Text="240,25";
            Check(!export.IsEnabled,"manual comma");
            method.SelectedIndex=3;
            Check(export.IsEnabled && details.Text.Contains("261.0796"),"hidden Mcr ignored");
            ui.LoadProject(Project.Read("examples/Stabilitate-SIA.metal"),null);
            Render(ui,"sia_combined",1194,1120);
            ui.Get<RadioButton>("Romanian").IsChecked=true;
            ui.LoadProject(new Project(),null);
            Check(status.Text.Contains("Maxim") && checksPanel.Children.Count == 4, "live default");
            Render(ui, "element", 1174, 797);
            string original = status.Text;
            ui.Get<RadioButton>("Swiss").IsChecked = true;
            Check(status.Text != original && ui.Get<TextBlock>("CodeLabel").Text.StartsWith("SIA"), "switch SIA");
            Render(ui, "element_sia", 992, 690);
            ui.Get<TextBox>("Force").Text = "2000,0";
            Check(!export.IsEnabled && checksPanel.Children.Count == 0 && details.Text.Contains("punctul"),"comma rejected in Romanian");
            ui.Get<TextBox>("Force").Text = "2000.0";
            Check(status.Text.Contains("depășită"), "overloaded");
            ui.Get<TextBox>("Ly").Text = "0";
            Check(checksPanel.Children.Count == 0 && !export.IsEnabled, "invalid input clears results");
            ui.Get<TextBox>("Ly").Text = "4.5";
            ui.Get<TextBox>("Force").Text = "2";
            ui.Get<TextBox>("Lz").Text = "20";
            Check(status.Text.Contains("Zveltețe"), "SIA slenderness check");
            ui.Get<ComboBox>("Family").SelectedItem="IPE";
            ui.Get<ComboBox>("Profile").SelectedItem = "IPE 300";
            Check(checksPanel.Children.Count == 0 && details.Text.Contains("Clasa 4"), "class 4 clears resistance");
            ui.LoadProject(new Project { Module = "Bolts", Standard = "SIA263-2013" }, null);
            Check(export.IsEnabled && ui.Get<StackPanel>("MemberFields").Visibility == Visibility.Collapsed, "manual bolts");
            Render(ui, "imbinari", 1174, 797);
            ui.Get<ComboBox>("Grade").SelectedItem = "10.9";
            Check(!export.IsEnabled && checksPanel.Children.Count == 0, "unsupported SIA screws");
            ui.Get<RadioButton>("Euro").IsChecked = true;
            Check(export.IsEnabled && checksPanel.Children.Count > 0, "EC3 screws");
            ui.Get<TextBox>("Shear").Text = "";
            Check(!export.IsEnabled && checksPanel.Children.Count == 0, "invalid shear");
            ui.Get<RadioButton>("MemberTab").IsChecked = true;
            Check(!export.IsEnabled && checksPanel.Children.Count == 0, "hidden input warning");
            ui.LoadProject(new Project(), null);
            ui.LoadProject(Project.Read("examples/HEA260-EC3.metal"), null);
            Check(status.Text.Contains("83.8 %"), "EC3 example file");
            ui.LoadProject(Project.Read("examples/HEA180-SIA.metal"), null);
            Check(status.Text.Contains("91.8 %"), "SIA example file");
            ui.LoadProject(Project.Read("examples/Suruburi-M20.metal"), null);
            Check(checksPanel.Children.Count == 4 && details.Text.Contains("800 MPa"), "bolt example file");
            ui.LoadProject(Project.Read("examples/PL-100x10.metal"),null);
            Render(ui,"plate",1194,826);
            ui.Get<RadioButton>("German").IsChecked=true;
            Check(status.Text.Contains(".") && ui.Get<TextBlock>("ModuleTitle").Text=="Zentrischer Druck","Deutsch");
            Check(ui.Get<TextBlock>("CodeLabel").Text=="SIA 263:2013","independent code");
            Check(ui.Get<TextBox>("Ly").Text=="0.5","de-CH decimal format");
            Render(ui,"platte",1194,826);
            ui.Get<TextBox>("Thickness").Text="8,75";
            Check(!export.IsEnabled && details.Text.Contains("Dezimalpunkt"),"comma rejected in German");
            ui.Get<TextBox>("Thickness").Text="8.75";
            Check(export.IsEnabled && checksPanel.Children.Count==4,"decimal thickness");
            ui.LoadProject(Project.Read("examples/RRW-SIA.metal"),null);
            var sizes=ui.Get<ComboBox>("Tube");
            var profile=ui.Get<ComboBox>("Profile");
            Check((string)sizes.SelectedItem=="120 × 80" && (string)profile.SelectedItem=="RRW 120x80x6.3","RRW restored");
            Render(ui,"rohr",1194,826);
            sizes.SelectedItem="100 × 100";
            Check(profile.Items.Count>1 && profile.Items.Cast<string>().All(q=>q.StartsWith("RRW 100x100x")),"RRW filter");
            ui.Get<ComboBox>("Family").SelectedItem="ROR";
            sizes.SelectedItem="88.9";
            profile.SelectedItem="ROR 88.9x4";
            ui.Get<RadioButton>("Romanian").IsChecked=true;
            Check((string)sizes.SelectedItem=="88.9" && (string)profile.SelectedItem=="ROR 88.9x4","ROR culture change");
            ui.Get<RadioButton>("German").IsChecked=true;
            ui.Get<ComboBox>("Family").SelectedItem="RRW";
            Check((string)sizes.SelectedItem=="100 × 100","RRW last size retained");
            ui.LoadProject(Project.Read("examples/Doppelkehlnaht.metal"),null);
            Render(ui,"naht",1194,826);
            ui.LoadProject(new Project{Profile="WELD",Extra=new Extra{Mode=2,My=92,Mz=4,Vz=5}},null);
            Render(ui,"welded",1194,920);
            ui.Get<Button>("IncludeStability").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(ui.Get<ComboBox>("Mode").SelectedIndex==4 && ui.Get<TextBox>("My").Text=="92" && ui.Get<TextBox>("Vz").Text=="5","section to stability shortcut");
            ui.Get<TextBox>("Tw").Text="";
            Check(!export.IsEnabled && checksPanel.Children.Count==0,"invalid welded geometry");
            StiffenerTests.UI(ui);
            ui.LoadProject(new Project(),null);
            ui.Window.Close();
            app.Shutdown();
        }
    }
}
