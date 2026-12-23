using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SteelDesignChecks
{
    internal sealed partial class Guide
    {
        private readonly Dictionary<Phenomenon,TextBlock> headings=new Dictionary<Phenomenon,TextBlock>();
        private readonly Dictionary<Phenomenon,string[]> texts=new Dictionary<Phenomenon,string[]>();
        private TextBlock groupTitle;
        private readonly Section selected;
        private Section preferred;
        private readonly Section[] examples;
        private Section[] choices;
        private bool changing;
        internal Section Displayed { get; private set; }

        private static string Fold(string text)
        {
            var result=new StringBuilder();
            foreach(char ch in text.ToLowerInvariant().Replace("ß","ss").Replace("δ","delta").Normalize(NormalizationForm.FormD))
                if(Char.IsLetterOrDigit(ch)) result.Append(ch);
            return result.ToString();
        }
        private void Filter(string query)
        {
            string term=Fold(query);
            var visible=new List<Phenomenon>();
            foreach(var heading in headings.Values) heading.Visibility=Visibility.Collapsed;
            foreach(var item in Topics)
            {
                var k=item.Key;
                bool match=term=="" || Fold(item.Value.Content+" "+texts[k][0]+" "+texts[k][1]).Contains(term) ||
                    (k==Phenomenon.FlexTorsion && ("lnp".Contains(term) || "upn".Contains(term))) ||
                    Fold(headings[k].Text).Contains(term);
                item.Value.Visibility=match?Visibility.Visible:Visibility.Collapsed;
                if(match)
                {
                    headings[k].Visibility=Visibility.Visible;
                    visible.Add(k);
                }
            }
            Get<TextBlock>("Placeholder").Visibility=query.Length==0?Visibility.Visible:Visibility.Collapsed;
            Get<Button>("ClearFilter").Visibility=query.Length>0?Visibility.Visible:Visibility.Collapsed;
            Get<TextBlock>("NoMatch").Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
            Get<ScrollViewer>("MenuScroll").ScrollToTop();
            if(visible.Count>0 && !visible.Contains(Current)) Topics[visible[0]].IsChecked=true;
            if(term=="") Topics[Current].BringIntoView();
        }

        private void PrepareMenu()
        {
            var filter=Get<TextBox>("Filter");
            string prompt=T("Caută un fenomen","Phänomen suchen");
            Label("Placeholder",prompt);
            AutomationProperties.SetName(filter,prompt);
            Label("NoMatch",T("Niciun rezultat. Încearcă alt termen.","Keine Treffer. Anderen Suchbegriff versuchen."));
            var clear=Get<Button>("ClearFilter");
            AutomationProperties.SetName(clear,T("Șterge căutarea","Suche löschen"));
            clear.Click+=delegate {filter.Clear(); filter.Focus();};
            filter.TextChanged+=delegate {Filter(filter.Text);};
            filter.PreviewKeyDown+=(sender,e)=>{
                if((e.Key==Key.Enter || e.Key==Key.Down) && Topics[Current].Visibility==Visibility.Visible)
                {
                    e.Handled=true; Topics[Current].Focus();
                }
            };
            var picker=Get<ComboBox>("Example");
            string hint=T("Schimbă profilul doar în ilustrație","Profil nur in der Darstellung wechseln");
            picker.ToolTip=hint;
            AutomationProperties.SetName(picker,hint);
            picker.SelectionChanged+=delegate {
                if(changing || picker.SelectedIndex<0) return;
                Pause();
                Displayed=preferred=choices[picker.SelectedIndex];
                Captions();
                Refresh();
            };
        }

        private static bool UsesSection(Phenomenon p)
        {
            return p<=Phenomenon.ShearY || p==Phenomenon.Patch || p==Phenomenon.Plastic;
        }
        internal static bool Allows(Phenomenon p,Section s)
        {
            switch(p)
            {
                case Phenomenon.FlexTorsion:return s.OpenAsymmetric;
                case Phenomenon.Twist: return s.IShape;
                case Phenomenon.Lateral: case Phenomenon.Web: case Phenomenon.Flange:
                case Phenomenon.WebShear: case Phenomenon.Warping: case Phenomenon.Patch:
                    return s.IShape || s.Family=="UPN";
                case Phenomenon.Strip: return s.Flat;
                case Phenomenon.BoxLocal: return s.Family=="RRW";
                case Phenomenon.Shell: return s.Family=="ROR";
                default:return UsesSection(p);
            }
        }
        private static string NameOf(Section s)
        {
            if(s.Welded) return s.Display+" × "+L.F(s.Tw)+" × "+L.F(s.Tf);
            return s.Display;
        }
        private IEnumerable<Section> Examples()
        {
            if(selected!=null) yield return selected;
            foreach(string name in new[]{"IPE 240","HEA 200","HEB 180","HEM 200","UPN 160","LNP 80x80x8",
                "RRW 120x80x6.3","RRW 100x100x6.3","ROR 114.3x4","ROR 168.3x8"})
                yield return Section.Catalog[name];
            yield return Section.Plate(100,10);
            yield return Section.Fabricated(320,140,8,14);
        }
        private void SetChoices(Phenomenon k)
        {
            var picker=Get<ComboBox>("Example");
            changing=true;
            try
            {
                choices=examples.Where(s=>Allows(k,s)).ToArray();
                Displayed=choices.Contains(preferred)?preferred:choices.FirstOrDefault();
                picker.ItemsSource=choices.Select(NameOf).ToArray();
                picker.SelectedIndex=Array.IndexOf(choices,Displayed);
                picker.Visibility=Displayed!=null?Visibility.Visible:Visibility.Collapsed;
                picker.IsEnabled=choices.Length>1;
            }
            finally { changing=false; }
            Captions();
        }
        private void Captions()
        {
            var k=Current;
            string title=texts[k][0],body=texts[k][1];
            bool angle=Displayed!=null && Displayed.Family=="LNP";
            bool principal=angle && (k==Phenomenon.BuckleY || k==Phenomenon.BuckleZ);
            bool tube=Displayed!=null && Displayed.Tube;
            if(principal)
            {
                string axis=k==Phenomenon.BuckleY?"u":"v",normal=axis=="u"?"v":"u";
                title=T("Flambaj după axa principală ","Knicken um die Hauptachse ")+axis;
                body=T("La cornierul cu aripi egale, axele principale u și v sunt înclinate. Centrul se deplasează pe direcția ",
                       "Beim gleichschenkligen Winkel sind die Hauptachsen u und v geneigt. Der Schwerpunkt verschiebt sich in Richtung ")+normal+".";
            }
            if(k==Phenomenon.BendY && (tube || Displayed.Flat || angle))
                body=T("Forța pe direcția z produce încovoiere și forfecare. Urmărește forma barei și poziția secțiunii de la mijloc.",
                       "Die Kraft in z-Richtung bewirkt Biegung und Schub. Beobachte die Stabform und die Lage des mittleren Schnitts.");
            if(k==Phenomenon.Uniform && Displayed.Family=="ROR")
                body=T("Tubul circular se răsucește uniform. Secțiunile rămân plane. Urmărește rotația razei marcate și traiectoria liniei de pe tub.",
                       "Das Rundrohr verdreht sich gleichförmig. Seine Querschnitte bleiben eben. Der markierte Radius und die Linie am Rohr machen die Drehung sichtbar.");
            if(k==Phenomenon.Lateral && Displayed.Family=="UPN")
                body=T("La încovoiere, talpa comprimată se poate deplasa lateral în timp ce secțiunea se rotește. La UPN contează poziția încărcării față de centrul de forfecare.",
                       "Beim Biegen kann der Druckflansch seitlich ausweichen und das Profil verdreht sich. Beim UPN ist die Lastlage zum Schubmittelpunkt wichtig.");
            bool angleAxes=preferred!=null && preferred.Family=="LNP";
            Topics[Phenomenon.BuckleY].Content=angleAxes?T("Flambaj după u","Knicken um u"):T("Flambaj după y","Knicken um y");
            Topics[Phenomenon.BuckleZ].Content=angleAxes?T("Flambaj după v","Knicken um v"):T("Flambaj după z","Knicken um z");
            Label("PhenomenonTitle",title);
            Label("Explanation",body);
            AutomationProperties.SetName(Get<Grid>("Figure"),title+". "+body);
            bool demo=Displayed!=null && Displayed!=selected;
            string source=Displayed==null ? (k==Phenomenon.Distortion?T("Exemplu · profil C format la rece","Beispiel · kaltgeformtes C-Profil"):
                    k>=Phenomenon.Bolts?T("Schemă de îmbinare","Verbindungsschema"):
                    T("Schemă de principiu","Prinzipskizze")) :
                demo?T("Profil de exemplu","Beispielprofil"):T("Profilul din proiect","Projektprofil");
            Label("Source",source);
            Get<TextBlock>("Source").Foreground=new SolidColorBrush(demo?Color.FromRgb(150,90,16):Color.FromRgb(8,124,120));
            string baseline=k==Phenomenon.Plastic?T("Prima curgere","Fliessbeginn"):T("Contur inițial","Ausgangsform");
            original.Content=baseline;
            Label("LabelOriginal",baseline);
            Label("LabelCurrent",k==Phenomenon.Plastic?T("Tensiuni","Spannungen"):T("Deformată","Verformung"));
            Label("ScaleLabel",k==Phenomenon.Plastic?T("Încărcare","Last"):T("Deformare","Verformung"));
            bool critical=k>=Phenomenon.Punching || k==Phenomenon.Plastic || k==Phenomenon.Hinge;
            Get<StackPanel>("KeyCritical").Visibility=critical?Visibility.Visible:Visibility.Collapsed;
            Label("LabelCritical",T("Zonă critică","Kritischer Bereich"));
            Get<StackPanel>("KeyActions").Visibility=k==Phenomenon.Plastic?Visibility.Collapsed:Visibility.Visible;
        }
    }
}
