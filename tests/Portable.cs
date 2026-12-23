using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace SteelDesignChecks
{
    internal static class Portable
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                Directory.SetCurrentDirectory(args[0]);
                var asm = Assembly.LoadFrom(Path.GetFullPath("SteelDesignChecks.exe"));
                var type = asm.GetType("SteelDesignChecks.Workspace", true);
                object ui = Activator.CreateInstance(type);
                Window window = (Window)type.GetField("Window").GetValue(ui);
                var content = (FrameworkElement)window.Content;
                content.Measure(new Size(1174, 797));
                content.Arrange(new Rect(0, 0, 1174, 797));
                content.UpdateLayout();
                if (((ComboBox)window.FindName("Profile")).Items.Count != 8 || ((ComboBox)window.FindName("Family")).Items.Count != 10 ||
                    ((Panel)window.FindName("Checks")).Children.Count < 10)
                    throw new Exception("Embedded data or checks missing.");
                var info=(Button)window.FindName("ModeInfo");
                if(info==null || (string)info.Content!="i") throw new Exception("Guide button missing.");
                var guideType=asm.GetType("SteelDesignChecks.Guide",true);
                var flags=BindingFlags.Instance | BindingFlags.NonPublic;
                var demo=Activator.CreateInstance(guideType,flags,null,new object[]{false,3,0,null,false},null);
                var dialog=(Window)guideType.GetField("Window",flags).GetValue(demo);
                var panel=(FrameworkElement)dialog.Content;
                panel.Measure(new Size(1016,692)); panel.Arrange(new Rect(0,0,1016,692)); panel.UpdateLayout();
                if(!((TextBlock)dialog.FindName("PhenomenonTitle")).Text.Contains("Deversare"))
                    throw new Exception("Guide page missing.");
                ((Slider)dialog.FindName("Amplitude")).Value=0.5;
                dialog.Close();
                var read = asm.GetType("SteelDesignChecks.Project", true).GetMethod("Read");
                var load = type.GetMethod("LoadProject", BindingFlags.Instance | BindingFlags.NonPublic);
                string[] files = Directory.GetFiles("examples", "*.metal");
                if (files.Length != 12) throw new Exception("Missing samples.");
                foreach (string file in files)
                {
                    var project = read.Invoke(null, new object[] { file });
                    load.Invoke(ui, new object[] { project, file });
                    string label = ((TextBlock)window.FindName("CodeLabel")).Text;
                    foreach (string lang in new[] { "RO", "DE" })
                    {
                        ((RadioButton)window.FindName(lang=="DE"?"German":"Romanian")).IsChecked=true;
                        byte[] pdf = File.ReadAllBytes(Path.Combine("examples",Path.GetFileNameWithoutExtension(file)+"-"+lang+".pdf"));
                        if (System.Text.Encoding.ASCII.GetString(pdf,0,5)!="%PDF-" || !((Button)window.FindName("ReportButton")).IsEnabled)
                            throw new Exception("PDF missing or export blocked");
                        var output=(byte[])asm.GetType("SteelDesignChecks.Report",true).GetMethod("Pdf", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[]{project});
                        if(output.Length<4096) throw new Exception("PDF export failed");
                    }
                    Console.WriteLine("{0} {1}", file, label);
                }
                window.Close();
                Console.WriteLine("Portable WPF window, catalog, sample projects and report labels OK.");
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
        }
    }
}
