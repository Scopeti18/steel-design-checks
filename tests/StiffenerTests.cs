using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SteelDesignChecks
{
    internal static class StiffenerTests
    {
        private static int checks;
        private static void Assert(bool condition,string name)
        {
            if(!condition) throw new Exception("Steifen: "+name);
            checks++;
        }
        private static void Close(double value,double expected,string name)
        {
            Assert(Math.Abs(value-expected)<1e-6,name+" got "+value+" expected "+expected);
        }
        internal static void Run()
        {
            L.German=false;
            var p=Project.Read("examples/Rigidizari-EC3.metal");
            var a=Assessment.For(p);
            var pair=a.PairResult;
            Assert(!a.Blocked && a.Checks.Count==5 && pair!=null && a.SuggestedThickness==9,"EC3 end");
            Close(a.BareWeb,312.597070279,"HEA200 at end");
            Close(pair.Load,350,"full reaction");
            Close(pair.Contact,390.5,"snipes");
            Close(pair.EffectiveLength,122,"effective length");
            Close(pair.Strip,100,"limited web");
            Close(pair.Area,2150,"area");
            Close(pair.Inertia,2*(10*Math.Pow(75,3)/12+750*40.75*40.75)+100*Math.Pow(6.5,3)/12,"parallel axis");
            Close(pair.WeldResistance,4*4*122*510/(Math.Sqrt(3)*.9*1.25*1000),"weld");
            p.Rib.Support=false;
            Close(Assessment.For(p).BareWeb,440.594140558,"HEA200 internal");
            p.Rib.Additional=80;
            a=Assessment.For(p);
            Assert(a.Alert && a.SuggestedThickness==12,"additional load and thickness");
            p.Rib.Thickness=a.SuggestedThickness;
            Assert(!Assessment.For(p).Alert,"proposal works");
            p.Rib.Force=10000;
            Assert(Assessment.For(p).SuggestedThickness==0,"no possible thickness");
            p=Project.Read("examples/Steifen-SIA.metal");
            a=Assessment.For(p);
            Assert(!a.Blocked && a.Checks.Count==6,"SIA");
            Close(a.PairResult.Strip,25*p.Shape().Tw,"SIA internal");
            Close(a.PairResult.Length,p.Shape().H-p.Shape().Tf,"SIA length");
            Close(a.PairResult.WeldStrength,244.8,"SIA weld");
            p.Rib.Support=true;
            p.Rib.Edge=100;
            p.Rib.K=.75;
            p.Rib.Stress=17.6;
            p.Rib.Additional=5.55;
            Close(Assessment.For(p).PairResult.Strip,12*p.Shape().Tw,"SIA end");
            p.Save("build/stiff-roundtrip.metal");
            var copy=Project.Read("build/stiff-roundtrip.metal");
            Assert(copy.Stiffener && copy.Rib.Support && copy.Rib.Both && copy.Rib.Values.SequenceEqual(p.Rib.Values),"round trip");
            Assert(Project.Read("examples/PL-100x10.metal").Rib.Force==0,"legacy load");
            p.Rib.Both=false;
            a=Assessment.For(p);
            Assert(a.Blocked && a.Checks.Count==0 && a.BareWeb>0 && a.PairResult==null,"eccentricity");
            bool prevented=false;
            try { Report.Pdf(p); } catch(InvalidOperationException) { prevented=true; }
            Assert(prevented,"no PDF for one plate");
            foreach(var bad in new Action<StiffenerSettings>[] { r=>r.Bearing=0,r=>r.Edge=10,r=>r.K=.5,r=>r.Width=500,
                r=>r.Throat=1,r=>r.Cut=2,r=>r.Thickness=0,r=>r.Cut=75,r=>r.Filler=0,r=>r.Stress=360 })
            {
                p=new Project{Module="Stiffeners",Standard="SIA263-2013"};
                bad(p.Rib);
                Assert(Assessment.For(p).Blocked,"reject invalid data");
            }
            // SCI P363 C-106, UB 356x171x51 S275, ss=100 and no end projection.
            p=new Project{Module="Stiffeners",Profile="WELD",Fy=275,Extra=new Extra{H=355,B=171.5,Tw=7.4,Tf=11.5},
                Rib=new StiffenerSettings{Bearing=100,Edge=50,Force=290}};
            Close(Assessment.For(p).BareWeb,277.699631701,"P363 end");
            p.Rib.Support=false;
            Close(Assessment.For(p).BareWeb,434.562451623,"P363 internal");
            // SIA example with beta1..4 at the end, translated to d=150
            // so that the full 300 mm loaded length fits on the flange.
            p=new Project{Module="Stiffeners",Standard="SIA263-2013",Profile="WELD",
                Extra=new Extra{H=2000,B=500,Tw=12,Tf=30},
                Rib=new StiffenerSettings{Bearing=300,Edge=150,Force=2500,Width=200,Thickness=20,Cut=30,Throat=6}};
            Close(Math.Round(Assessment.For(p).BareWeb/.575*.5,1),612.8,"SIA example, normalised");
            p.Standard="EC3-2005";
            Assert(Assessment.For(p).PairResult.LongFactor<1,"long weld");
            foreach(var s in Section.Catalog.Values)
            {
                p=new Project{Module="Stiffeners",Profile=s.Name};
                a=Assessment.For(p);
                Assert(a.Blocked || (s.IShape && a.Checks.All(c=>c.Ratio>=0 && !Double.IsInfinity(c.Ratio))),s.Name);
            }
            Console.WriteLine("Stiffeners: "+checks+" checks passed.");
        }

        private static void Click(Workspace ui,string name)
        {
            ui.Get<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        internal static void UI(Workspace ui)
        {
            ui.Get<RadioButton>("Romanian").IsChecked=true;
            ui.LoadProject(Project.Read("examples/Rigidizari-EC3.metal"),null);
            var export=ui.Get<Button>("ReportButton");
            var fields=ui.Get<FrameworkElement>("RibFields");
            ui.LoadProject(Project.Read("examples/Stabilitate-EC3.metal"),null);
            ui.Get<RadioButton>("RibTab").IsChecked=true;
            Assert(ui.Get<TextBox>("RibForce").Text=="0" && ui.Get<TextBlock>("ResultStatus").Text=="Efort nul" &&
                ui.Get<TextBox>("Vz").Text=="42","do not assume reaction equals member shear");
            ui.LoadProject(Project.Read("examples/Rigidizari-EC3.metal"),null);
            Assert(fields.Visibility==Visibility.Visible && export.IsEnabled,"open EC3 project");
            Tests.Render(ui,"rigidizari",1194,1050);
            bool patch=false;
            ui.ShowGuide=delegate(Guide guide) {patch=guide.Current==Phenomenon.Patch; guide.Window.Close();};
            Click(ui,"RibInfo");
            ui.ShowGuide=null;
            Assert(patch,"guide");
            Click(ui,"UseThickness");
            Assert(ui.Get<TextBox>("RibThickness").Text=="9","apply thickness");
            ui.Get<TextBox>("RibForce").Text="310,1";
            Assert(!export.IsEnabled && ui.Get<Panel>("Checks").Children.Count==0,"dot separator");
            ui.Get<TextBox>("RibForce").Text="310.1";
            ui.Get<RadioButton>("BoltTab").IsChecked=true;
            Assert(fields.Visibility==Visibility.Collapsed,"joint tab");
            ui.Get<RadioButton>("MemberTab").IsChecked=true;
            Assert(ui.Get<TextBox>("Force").Text=="420","separate loads");
            ui.Get<RadioButton>("RibTab").IsChecked=true;
            Assert(export.IsEnabled && ui.Get<TextBox>("RibForce").Text=="310.1","switch");
            ui.Get<ComboBox>("Family").SelectedItem="IPE";
            ui.Get<ComboBox>("Profile").SelectedItem="IPE 300";
            Click(ui,"FitRibs");
            Assert(export.IsEnabled,"fit");
            ui.Get<ComboBox>("RibCount").SelectedIndex=1;
            Assert(!export.IsEnabled && ui.Get<TextBlock>("Details").Text.Contains("excentricitate"),"unilateral");
            Tests.Render(ui,"rib-single",1050,880);
            ui.Get<ComboBox>("Family").SelectedItem="ROR";
            Assert(!export.IsEnabled,"tube");
            ui.LoadProject(Project.Read("examples/Steifen-SIA.metal"),null);
            ui.Get<RadioButton>("German").IsChecked=true;
            Assert(export.IsEnabled && ui.Get<TextBlock>("ModuleTitle").Text=="Steife unter Einzellast","German SIA");
            Tests.Render(ui,"steifen",1194,1110);
            Tests.Render(ui,"steifen-small",940,680);
            ui.Get<RadioButton>("Romanian").IsChecked=true;
            ui.Get<RadioButton>("Euro").IsChecked=true;
            Assert(export.IsEnabled && ui.Get<ComboBox>("RibPosition").SelectedIndex==1,"EC3 internal");
            ui.Get<RadioButton>("Swiss").IsChecked=true;
            Assert(ui.Get<TextBox>("RibStress").Text=="110" && ui.Get<TextBox>("RibForce").Text=="800","restore SIA load");
            ui.Get<ComboBox>("RibPosition").SelectedIndex=0;
            Assert(export.IsEnabled,"SIA end");
            ui.Get<ComboBox>("Family").SelectedIndex=9;
            Click(ui,"FitRibs");
            Assert(export.IsEnabled && ui.Get<FrameworkElement>("Fabricated").Visibility==Visibility.Visible,"fabricated section");
            ui.Get<TextBox>("Tw").Text="";
            Assert(!export.IsEnabled,"incomplete welded section");
        }
    }
}
