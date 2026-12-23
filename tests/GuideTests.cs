using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SteelDesignChecks
{
    internal static class GuideTests
    {
        private static void Check(bool valid, string detail)
        {
            if(!valid) throw new Exception("Guide "+detail);
        }
        private static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
        private static void CheckProfiles()
        {
            var welded=Section.Fabricated(380,190,9,16);
            var plate=Section.Plate(120,8);
            foreach(var s in Section.Catalog.Values.Concat(new[]{plate,welded,Section.Plate(3000,1),Section.Fabricated(3000,60,3,3)}))
            {
                var outline=new GuideSection(s);
                Check(outline.Loops.Length==(s.Tube?2:1) && outline.Faces.Count>0,s.Name+" loops");
                Check(outline.Width>0 && outline.Height>0 && outline.Loops.SelectMany(loop=>loop)
                    .All(p=>p.X>=outline.Left-1e-6 && p.X<=outline.Right+1e-6 && p.Y>=outline.Top-1e-6 && p.Y<=outline.Bottom+1e-6),s.Name+" bounds");
            }
            foreach(var s in new[]{welded,plate,Section.Catalog["HEM 200"],Section.Catalog["UPN 160"],
                Section.Catalog["RRW 120x80x6.3"],Section.Catalog["ROR 114.3x4"]})
            {
                var g=new Guide(false,0,0,s);
                Check(g.Displayed==s && g.Get<TextBlock>("Source").Text=="Profilul din proiect",s.Name+" load");
                var kind=s.Welded?Phenomenon.Patch:s.Family=="RRW"?Phenomenon.BoxLocal:s.Family=="ROR"?Phenomenon.Shell:g.Current;
                g.Topics[kind].IsChecked=true;
                Check(g.Displayed==s,s.Name+" example");
                Snapshot(g,s.Family);
                g.Topics[Phenomenon.ShearY].IsChecked=true;
                Check(g.Displayed==s,s.Name+" shear");
                Snapshot(g,s.Family+"-shear");
                g.Topics[Phenomenon.Plastic].IsChecked=true;
                Check(g.Displayed==s,s.Name+" plastic");
                Snapshot(g,s.Family+"-plastic");
                g.Window.Close();
            }
        }
        private static void CheckSearch(Guide g)
        {
            var filter=g.Get<TextBox>("Filter");
            var picker=g.Get<ComboBox>("Example");
            Check(g.Current==Phenomenon.FlexTorsion && g.Displayed.Family=="LNP","angle shortcut");
            g.Topics[Phenomenon.BuckleY].IsChecked=true;
            Check(g.Get<TextBlock>("PhenomenonTitle").Text.EndsWith(" u"),"principal axes");
            Snapshot(g,"LNP");
            filter.Text="parghie";
            Check(g.Current==Phenomenon.Prying && picker.Visibility==Visibility.Collapsed,"diacritics and joint");
            filter.Text="p-delta";
            Check(g.Current==Phenomenon.Sway,"delta");
            filter.Text="xyzxyz";
            Check(g.Get<TextBlock>("NoMatch").Visibility==Visibility.Visible,"no match");
            Click(g.Get<Button>("ClearFilter"));
            Check(g.Topics.All(p=>p.Value.Visibility==Visibility.Visible),"clear search");
            g.Topics[Phenomenon.Shell].IsChecked=true;
            Check(g.Displayed.Family=="ROR" && g.Get<TextBlock>("Source").Text=="Profil de exemplu","round fallback");
            g.Topics[Phenomenon.BuckleZ].IsChecked=true;
            Check(g.Displayed.Family=="LNP" && g.Get<TextBlock>("PhenomenonTitle").Text.EndsWith(" v"),"restore profile");
            picker.SelectedIndex=picker.Items.Count-1;
            Check(g.Displayed.Welded,"example selection");
            g.Topics[Phenomenon.Block].IsChecked=true;
            g.Topics[Phenomenon.Web].IsChecked=true;
            Check(g.Displayed.Welded,"retain example");
            picker.SelectedIndex=0;
            g.Window.Close();
        }
        private static void Snapshot(Guide guide,string name,int w=1016,int h=692)
        {
            FrameworkElement panel=(FrameworkElement)guide.Window.Content;
            panel.Measure(new Size(w,h)); panel.Arrange(new Rect(0,0,w,h)); panel.UpdateLayout();
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bitmap.Render(panel);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using(var file=File.Create("build/guide-"+name+".png")) png.Save(file);
        }
        public static void Run(Workspace ui)
        {
            var mode=ui.Get<ComboBox>("Mode");
            var project=ui.Get<TextBox>("ProjectName").Text;
            var title=ui.Window.Title;
            var status=ui.Get<TextBlock>("ResultStatus").Text;
            int calls=0;
            ui.ShowGuide=delegate(Guide g)
            {
                calls++;
                Check(g.Current==Phenomenon.Combined && g.Topics.Count==32,"first mode");
                foreach(var pair in g.Topics)
                {
                    pair.Value.IsChecked=true;
                    Check(g.Current==pair.Key && g.Get<TextBlock>("Explanation").Text.Length>30,pair.Key.ToString());
                    Snapshot(g,pair.Key.ToString());
                }
                g.Topics[Phenomenon.Lateral].IsChecked=true;
                var slider=g.Get<Slider>("Amplitude");
                Click(g.Get<Button>("Animate")); Check(g.Playing,"play");
                var wait=new DispatcherFrame();
                var finish=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(230)};
                finish.Tick+=delegate { finish.Stop(); wait.Continue=false; };
                finish.Start();
                Dispatcher.PushFrame(wait);
                Check(slider.Value<1 && g.Playing,"timer must change section");
                slider.Value=0;
                Check(!g.Playing,"manual pause");
                g.Get<CheckBox>("Original").IsChecked=false;
                Snapshot(g,"start");
                g.Get<CheckBox>("Original").IsChecked=true;
                slider.Value=0.55;
                Snapshot(g,"small",780,470);
                g.Window.Close();
            };
            Click(ui.Get<Button>("ModeInfo"));
            Check(calls==1 && mode.SelectedIndex==4 && title==ui.Window.Title && ui.Get<TextBox>("ProjectName").Text==project &&
                ui.Get<TextBlock>("ResultStatus").Text==status,"side effects");
            ui.Get<RadioButton>("German").IsChecked=true;
            ui.ShowGuide=delegate(Guide g)
            {
                calls++;
                Check(g.Current==Phenomenon.Lateral && g.Get<TextBlock>("Heading").Text.Contains("Verformungen"),"de-CH LTB");
                Snapshot(g,"de");
                g.Get<TextBox>("Filter").Text="abstutz";
                Check(g.Current==Phenomenon.Prying,"de-CH search");
                Snapshot(g,"prying-de");
                Click(g.Get<Button>("ClearFilter"));
                foreach(var pair in g.Topics)
                {
                    pair.Value.IsChecked=true;
                    Check(g.Current==pair.Key && g.Get<TextBlock>("Explanation").Text.Length>30,"de-CH "+pair.Key);
                    g.Get<Slider>("Amplitude").Value=0.45;
                    Snapshot(g,pair.Key+"-mid-de");
                }
                g.Window.Close();
            };
            mode.SelectedIndex=3;
            Click(ui.Get<Button>("ModeInfo"));
            ui.Get<RadioButton>("BoltTab").IsChecked=true;
            ui.ShowGuide=delegate(Guide g)
            {
                calls++;
                Check(g.Current==(calls==3?Phenomenon.Bolts:Phenomenon.Weld),"joints");
                Snapshot(g,g.Current+"-de");
                g.Window.Close();
            };
            Click(ui.Get<Button>("ConnectionInfo"));
            ui.Get<ComboBox>("Connection").SelectedIndex=1;
            Click(ui.Get<Button>("ConnectionInfo"));
            Check(calls==4,"wiring");
            ui.Get<RadioButton>("Romanian").IsChecked=true;
            ui.LoadProject(Project.Read("examples/PL-100x10.metal"),null);
            ui.ShowGuide=delegate(Guide g)
            {
                calls++;
                Check(g.Current==Phenomenon.Strip,"flat bar shortcut");
                Click(g.Get<Button>("Animate"));
                Click(g.Get<Button>("Done"));
                Check(!g.Playing,"stop on close");
            };
            Click(ui.Get<Button>("ModeInfo"));
            Check(calls==5,"flat bar guide");
            CheckProfiles();
            ui.LoadProject(new Project{Profile="LNP 80x80x8",Extra=new Extra{Mode=4}},null);
            ui.ShowGuide=delegate(Guide g) { calls++; CheckSearch(g); };
            Click(ui.Get<Button>("ModeInfo"));
            ui.ShowGuide=delegate(Guide g) {
                calls++;
                Check(g.Displayed.Family=="LNP","example selection left project unchanged");
                g.Window.Close();
            };
            Click(ui.Get<Button>("ModeInfo"));
            Check(calls==7,"profile forwarding");
            ui.LoadProject(new Project{Module="Bolts",Planes=2},null);
            ui.ShowGuide=delegate(Guide g) {
                calls++;
                Check(g.Current==Phenomenon.Bolts && g.Get<TextBlock>("Explanation").Text.Contains("două plane"),"double shear");
                Snapshot(g,"DoubleShear");
                g.Get<Slider>("Amplitude").Value=0;
                Snapshot(g,"DoubleShearStart");
                g.Window.Close();
            };
            Click(ui.Get<Button>("ConnectionInfo"));
            Check(calls==8,"bolt parameters");
            ui.ShowGuide=null;
            ui.LoadProject(Project.Read("examples/Stabilitate-EC3.metal"),null);
            Console.WriteLine("Guide: 32 phenomena, {0} catalog outlines, custom shapes, selectors, search, animation and de-CH checked.",Section.Catalog.Count);
        }
    }
}
