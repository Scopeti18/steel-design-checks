using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace SteelDesignChecks
{
    internal enum Phenomenon
    {
        Combined, BuckleY, BuckleZ, Strip, Twist, Lateral, Web, Flange, WebShear,
        Compression, Tension, BendY, BendZ, FlexTorsion, Uniform, Warping, BoxLocal, Shell,
        ShearZ, ShearY, Distortion, Patch, Plastic, Hinge, Sway, Bolts, Weld,
        Punching, Bearing, Net, Block, Prying
    }

    // No assessment or project is passed to this window. Neither the positions nor
    // the amplitude have a numerical relationship to the loads of a project.
    internal sealed partial class Guide
    {
        internal readonly Window Window;
        internal readonly Dictionary<Phenomenon,RadioButton> Topics=new Dictionary<Phenomenon,RadioButton>();
        internal Phenomenon Current { get; private set; }
        private readonly Slider amplitude;
        private readonly CheckBox original;
        private readonly GuideScene scene;
        private readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        private readonly Stopwatch watch=new Stopwatch();
        private double phase;
        private bool frame;
        internal T Get<T>(string name) where T:FrameworkElement { return (T)Window.FindName(name); }
        private static string T(string ro,string de) { return L.T(ro,de); }
        private void Label(string name,string text) { Get<TextBlock>(name).Text=text; }

        internal Guide(bool joint,int mode,int connection,Section profile,bool doubleShear=false)
        {
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Guide.xaml"))
                Window=(Window)XamlReader.Load(input);
            selected=preferred=profile;
            examples=Examples().GroupBy(NameOf).Select(g=>g.First()).ToArray();
            string family=profile==null?"":profile.Family;
            Window.Title=T("Deformate · Steel Design Checks","Verformungen · Steel Design Checks");
            Window.Width=Math.Min(Window.Width,SystemParameters.WorkArea.Width);
            Window.Height=Math.Min(Window.Height,SystemParameters.WorkArea.Height);
            if(SystemParameters.WorkArea.Width<Window.MinWidth || SystemParameters.WorkArea.Height<Window.MinHeight)
                Window.WindowState=WindowState.Maximized;
            Label("Heading",T("Ghid vizual al deformărilor","Verformungen im Überblick"));
            Label("Context",T("Verificare   /   ","Nachweis   /   ")+(joint?L.Connections[connection]:L.Modes[mode]));
            Label("Disclaimer",T("Ilustrații cu grosimi și deformări amplificate. Ghidul nu calculează deplasări sau rezistențe.",
                "Schematische Darstellung mit überhöhten Dicken und Verformungen. Keine Berechnung von Verschiebungen oder Widerständen."));
            Label("LabelOriginal",T("Forma inițială","Ausgangsform"));
            Label("LabelCurrent",T("Deformată","Verformung"));
            Label("LabelForces",T("Acțiuni","Belastung"));
            Get<Button>("Done").Click+=delegate { Window.Close(); };
            Get<Button>("Done").Content=T("Închide","Schliessen");
            original=Get<CheckBox>("Original");
            original.Content=T("Contur inițial","Ausgangsform");
            amplitude=Get<Slider>("Amplitude");
            Label("ScaleLabel",T("Deformare","Verformung"));
            AutomationProperties.SetName(amplitude,T("Amplificarea vizuală a deformării","Vergrösserung der Verformung"));
            scene=new GuideScene(Get<Grid>("Figure"),doubleShear);
            PrepareMenu();
            Group(T("Stabilitatea barei","Stabstabilität"));
            Entry(Phenomenon.Combined,"N + My + Mz",T("Compresiune și încovoiere biaxială","Druck und zweiachsige Biegung"),
                T("Forța N comprimă bara. Momentele My și Mz o încovoaie în două plane. Urmărește deplasarea centrului secțiunii pe ambele direcții.",
                  "Die Kraft N drückt den Stab zusammen. My und Mz biegen ihn in zwei Ebenen. Der Schwerpunkt verschiebt sich in beide Querrichtungen."));
            Entry(Phenomenon.BuckleY,T("Flambaj după y","Knicken um y"),T("Flambaj prin încovoiere după y","Biegeknicken um die y-Achse"),
                T("Sub compresiune axială, bara se curbează în planul x–z. La mijloc, centrul secțiunii se deplasează pe direcția z. Axa de încovoiere este y.",
                  "Unter axialem Druck knickt der Stab in der x–z-Ebene aus. In Stabmitte verschiebt sich der Schwerpunkt in z-Richtung. Die Biegeachse ist y."));
            Entry(Phenomenon.BuckleZ,T("Flambaj după z","Knicken um z"),T("Flambaj prin încovoiere după z","Biegeknicken um die z-Achse"),
                T("Bara comprimată se curbează în planul x–y. Centrul secțiunii se deplasează lateral, pe direcția y. Compară cu flambajul după y.",
                  "Der Druckstab knickt in der x–y-Ebene aus. Der Schwerpunkt weicht seitlich in y-Richtung aus. Vergleiche die Form mit dem Knicken um y."));
            Entry(Phenomenon.Strip,T("Flambajul platbandei","Knicken von Flachstahl"),T("Platbandă comprimată · flambaj după y","Flachstahl unter Druck · Knicken um y"),
                T("Platbanda cu marginile longitudinale libere se curbează pe direcția grosimii. În acest exemplu, lățimea este paralelă cu axa y, iar grosimea cu axa z.",
                  "Der Flachstahl mit freien Längsrändern knickt in Dickenrichtung aus. In diesem Beispiel liegt die Breite parallel zur y-Achse und die Dicke parallel zur z-Achse."));
            Entry(Phenomenon.Twist,T("Flambaj prin răsucire","Drillknicken"),null,
                T("Sub compresiune, secțiunile se rotesc în jurul axei longitudinale. La acest profil dublu simetric, centrul secțiunii rămâne pe axa inițială.",
                  "In diesem Beispiel drehen sich die Querschnitte des Druckstabs um seine Längsachse. Der Schwerpunkt des doppelsymmetrischen Profils bleibt auf der ursprünglichen Achse."));
            Entry(Phenomenon.FlexTorsion,T("Flambaj cu răsucire · N","Biegedrillknicken · N"),T("Flambaj prin încovoiere-răsucire sub N","Biegedrillknicken unter Druck"),
                T("Sub compresiune axială, profilul deschis se încovoaie și se răsucește simultan. Urmărește centrul secțiunii și rotirea aripilor la mijlocul barei.",
                  "Unter axialem Druck biegt und verdreht sich das offene Profil gleichzeitig. Im Schnitt in Stabmitte sind die Verschiebung des Schwerpunkts und die Drehung sichtbar."));
            Entry(Phenomenon.Lateral,T("Deversare","Biegedrillknicken"),T("Deversare · flambaj prin încovoiere-răsucire","Biegedrillknicken eines Trägers"),
                T("Talpa superioară comprimată se deplasează lateral și întreaga secțiune se rotește. Compară cu voalarea, unde se deformează local un perete al profilului.",
                  "Der obere Druckflansch weicht seitlich aus und der ganze Querschnitt verdreht sich. Beim Beulen verformt sich nur ein Teil des Querschnitts örtlich."));
            Group(T("Stabilitate locală","Lokale Stabilität"));
            Entry(Phenomenon.Web,T("Voalarea inimii","Stegbeulen"),T("Voalarea inimii din compresiune","Stegbeulen unter Druck"),
                T("Inima subțire formează unde între tălpi. Uită-te la secțiunea din mijloc. Inima iese din plan, iar axa barei rămâne dreaptă în această schemă.",
                  "Der dünne Steg bildet Wellen zwischen den Flanschen. Im mittleren Schnitt wölbt er sich aus seiner Ebene. Die Stabachse bleibt in dieser Darstellung gerade."));
            Entry(Phenomenon.Flange,T("Voalarea tălpii","Flanschbeulen"),T("Voalarea tălpii comprimate","Beulen des Druckflansches"),
                T("Marginea liberă a tălpii superioare comprimate formează unde. Deplasarea este mică lângă inimă și crește spre margine.",
                  "Der freie Rand des oberen Druckflansches bildet Wellen. Die Verschiebung ist neben dem Steg klein und nimmt zum freien Rand hin zu."));
            Entry(Phenomenon.WebShear,T("Voalare la forfecare","Schubbeulen"),T("Voalarea inimii la forfecare","Schubbeulen des Stegs"),
                T("Forfecarea produce compresiune pe o diagonală și întindere pe cealaltă. Inima zveltă poate forma unde oblice în afara planului ei.",
                  "Schub führt zu Druck entlang der einen und Zug entlang der anderen Diagonale. Ein schlanker Steg kann schräge Beulwellen ausbilden."));
            Entry(Phenomenon.BoxLocal,T("Voalare · RRW","Beulen · RRW"),T("Voalarea unui perete de tub rectangular","Lokales Beulen eines Rechteckrohrs"),
                T("Un perete plat comprimat se ondulează între colțurile tubului. În secțiunea din mijloc se vede deplasarea locală a peretelui din dreapta.",
                  "Eine gedrückte Rohrwand bildet zwischen den Ecken Wellen. Im mittleren Schnitt ist die örtliche Auslenkung der rechten Wand zu sehen."));
            Entry(Phenomenon.Shell,T("Voalare · ROR","Beulen · ROR"),T("Voalarea locală a tubului circular","Örtliches Schalenbeulen des Rundrohrs"),
                T("Peretele tubului subțire se poate deforma în lobi sub compresiune. Este ilustrată o formă posibilă de voalare, cu axa barei dreaptă.",
                  "Unter Druck kann die dünne Rohrwand örtliche Beulen bilden. Dargestellt ist eine mögliche Beulform bei gerader Stabachse."));
            Entry(Phenomenon.Distortion,T("Flambaj distorsional","Forminstabilität"),T("Flambaj distorsional · profil C cu buze","Forminstabilität eines C-Profils mit Lippen"),
                T("Talpa și buza profilului format la rece se rotesc împreună. Muchia dintre ele se deplasează, iar inima se curbează transversal.",
                  "Flansch und Lippe des kaltgeformten Profils drehen sich zusammen. Ihre gemeinsame Kante weicht aus und der Steg krümmt sich quer."));
            Entry(Phenomenon.Patch,T("Forță locală pe inimă","Örtliche Krafteinleitung"),T("Introducerea locală a forței în inimă","Örtliche Krafteinleitung in den Steg"),
                T("Placa transmite o forță concentrată prin talpă. Sub placă, inima fără rigidizări se poate plastifica sau poate voala local.",
                  "Die Platte leitet eine Einzellast über den Flansch ein. Der unversteifte Steg kann unter der Platte örtlich fliessen oder beulen."));
            Group(T("Eforturi și deformații","Schnittgrössen und Form"));
            Entry(Phenomenon.Compression,T("Compresiune · N","Druck · N"),T("Scurtare axială","Axiale Verkürzung"),
                T("Forțele de la capete comprimă bara. Capetele se apropie și axa rămâne dreaptă. La flambaj apare și o abatere transversală.",
                  "Die Druckkräfte an den Enden verkürzen den Stab. Seine Achse bleibt gerade. Beim Knicken kommt eine seitliche Auslenkung hinzu."));
            Entry(Phenomenon.Tension,T("Întindere · N","Zug · N"),T("Alungire axială","Axiale Verlängerung"),
                T("Forțele trag capetele în sensuri opuse. Bara se alungește în lungul axei x. Distanța față de capetele inițiale arată alungirea.",
                  "Zugkräfte ziehen die Enden auseinander. Der Stab verlängert sich entlang der x-Achse. Der Abstand zu den ursprünglichen Enden zeigt die Verlängerung."));
            Entry(Phenomenon.BendY,T("Încovoiere · My și Vz","Biegung · My und Vz"),T("Încovoiere după y și forfecare Vz","Biegung um y und Querkraft Vz"),
                T("Sarcina verticală încovoaie grinda. În deschidere, talpa superioară se comprimă și cea inferioară se întinde. Vz solicită în principal inima.",
                  "Die vertikale Last biegt den Träger. Im Feld steht der obere Flansch unter Druck, der untere unter Zug. Vz beansprucht vor allem den Steg."));
            Entry(Phenomenon.BendZ,T("Încovoiere · Mz și Vy","Biegung · Mz und Vy"),T("Încovoiere după z și forfecare Vy","Biegung um z und Querkraft Vy"),
                T("O sarcină transversală pe direcția y încovoaie bara lateral. În secțiunea de la mijloc se vede deplasarea laterală fără răsucire.",
                  "Eine Querlast in y-Richtung biegt den Stab seitlich. Im mittleren Schnitt ist die seitliche Verschiebung ohne Verdrehung zu sehen."));
            foreach(bool y in new[]{false,true})
            {
                string v=y?"Vy":"Vz";
                Entry(y?Phenomenon.ShearY:Phenomenon.ShearZ,T("Forfecare · ","Schub · ")+v,null,
                    T("Un mic element de material își schimbă unghiurile sub acțiunea tensiunilor tangențiale. Variația unghiului drept este deformația unghiulară γ.",
                      "Ein kleines Materialelement ändert unter Schubspannungen seine Winkel. Die Änderung des ursprünglich rechten Winkels ist die Schubverzerrung γ."));
            }
            Entry(Phenomenon.Uniform,T("Torsiune uniformă","St.-Venant-Torsion"),T("Torsiune uniformă · Saint-Venant","Gleichförmige Torsion nach Saint-Venant"),
                T("Cu deplanarea liberă, unghiul de răsucire variază liniar în lungul barei. Marcajul de la capăt arată rotația față de poziția inițială.",
                  "Bei freier Verwölbung ändert sich der Verdrehwinkel linear entlang des Stabs. Die Markierung am Ende zeigt die Drehung gegenüber der Ausgangslage."));
            Entry(Phenomenon.Warping,T("Torsiune împiedicată","Wölbkrafttorsion"),T("Torsiune cu deplanare împiedicată","Torsion mit behinderter Verwölbung"),
                T("Încastrarea din dreapta împiedică deplasarea longitudinală a tălpilor. Răsucirea devine neuniformă și apar tensiuni normale din deplanare.",
                  "Die rechte Einspannung verhindert die Längsverschiebung der Flansche. Die Verdrehung wird ungleichförmig und es entstehen Wölbnormalspannungen."));
            Group(T("Plasticitate și ordinul II","Plastizität und Theorie II"));
            Entry(Phenomenon.Plastic,T("Plastificarea secțiunii","Plastifizierung"),T("Plastificare progresivă la încovoiere","Fortschreitende Plastifizierung bei Biegung"),
                T("În modelul ideal elastic–perfect plastic, primele fibre ating fy la margine. Zona plastificată avansează spre axa neutră dacă stabilitatea permite.",
                  "Im ideal elastisch-plastischen Modell erreichen die Randfasern zuerst fy. Bei ausreichender Stabilität breitet sich die plastische Zone zur neutralen Achse aus."));
            Entry(Phenomenon.Hinge,T("Articulație plastică","Fliessgelenk"),T("Formarea unei articulații plastice","Bildung eines Fliessgelenks"),
                T("La atingerea momentului plastic, secțiunea poate continua să se rotească și să transmită Mpl. Exemplul presupune stabilizare și capacitate de rotire suficientă.",
                  "Bei Erreichen des plastischen Moments kann sich der Querschnitt weiter drehen und Mpl übertragen. Vorausgesetzt sind Stabilisierung und ausreichende Rotationsfähigkeit."));
            Entry(Phenomenon.Sway,T("Efect P–Δ","P–Δ-Effekt"),T("Efect global de ordinul II · P–Δ","Globaler Effekt nach Theorie II. Ordnung"),
                T("Cadrul se deplasează lateral cu Δ. Sarcina verticală totală P produce un moment suplimentar P·Δ față de baza cadrului.",
                  "Der Rahmen weicht seitlich um Δ aus. Die gesamte Vertikallast P erzeugt gegenüber der Rahmenbasis das zusätzliche Moment P·Δ."));
            Group(T("Îmbinări","Verbindungen"));
            Entry(Phenomenon.Bolts,T("Forfecarea șurubului","Abscheren der Schraube"),null,doubleShear?
                T("Șurubul lucrează în două plane de forfecare. În această schemă simetrică, fiecare placă exterioară preia jumătate din forța V transmisă de placa centrală.",
                  "Die Schraube hat zwei Scherfugen. In dieser symmetrischen Anordnung übernimmt jedes Aussenblech die Hälfte der vom Mittelblech übertragenen Kraft V."):
                T("Cele două plăci tind să alunece în sensuri opuse. Tija șurubului transmite forța V prin planul de contact dintre ele. Exemplul are un singur plan de forfecare.",
                  "Die Bleche verschieben sich gegeneinander. Der Schraubenschaft überträgt die Kraft V in der Kontaktfuge. Dieses Beispiel hat eine Scherfuge."));
            Entry(Phenomenon.Weld,T("Sudură dublă de colț","Doppelkehlnaht"),null,
                T("Forța acționează paralel cu cele două cordoane. Ele transmit efortul prin forfecare. În secțiune, a indică grosimea eficace a fiecărui cordon.",
                  "Die Kraft wirkt parallel zu den beiden Nähten. Sie übertragen die Last durch Schub. Im Schnitt bezeichnet a die wirksame Dicke jeder Naht."));

            Entry(Phenomenon.Punching,T("Străpungerea tablei","Durchstanzen"),T("Străpungerea tablei sub capul șurubului","Durchstanzen unter dem Schraubenkopf"),
                T("Șurubul tras axial poate provoca smulgerea unui dop din tablă. Vederea de sus arată conturul pe care se poate produce străpungerea.",
                  "Der axial gezogene Schraubenkopf kann einen Pfropfen aus dem Blech stanzen. Die Draufsicht zeigt den möglichen Durchstanzumfang."));
            Entry(Phenomenon.Bearing,T("Presiune pe gaură","Lochleibung"),T("Presiune pe gaură și ovalizare","Lochleibung und Lochaufweitung"),
                T("Tija apasă pe marginea găurii și transmite forța V. Gaura de diametru inițial d₀ se poate ovaliza în direcția forței.",
                  "Der Schaft drückt gegen den Lochrand und überträgt V. Das Loch mit dem Anfangsdurchmesser d₀ kann sich in Kraftrichtung aufweiten."));
            Entry(Phenomenon.Net,T("Ruperea secțiunii nete","Nettoquerschnittsbruch"),T("Ruperea secțiunii nete la întindere","Zugbruch im Nettoquerschnitt"),
                T("Găurile reduc aria care preia întinderea. Traseul transversal marcat trece prin materialul rămas între găuri și până la marginile plăcii.",
                  "Die Löcher verringern die Zugfläche. Der markierte Bruchpfad verläuft quer durch das Material zwischen den Löchern und bis zu den Blechrändern."));
            Entry(Phenomenon.Block,T("Rupere în bloc","Blockversagen"),null,
                T("Grupul de șuruburi poate desprinde un bloc de material. Traseul combină forfecarea pe două laturi longitudinale cu întinderea pe latura transversală.",
                  "Um die Schraubengruppe kann ein Materialblock ausreissen. Zwei Längsschnitte unter Schub und ein Querschnitt unter Zug begrenzen den Block."));
            Entry(Phenomenon.Prying,T("Efect de pârghie","Abstützkräfte"),T("Efect de pârghie la îmbinarea cu șuruburi","Hebelwirkung und Abstützkräfte"),
                T("Talpa se încovoaie, iar marginile se sprijină pe placa de bază. În cazul simetric ilustrat, reacțiunea Q mărește forța de întindere din fiecare șurub.",
                  "Der Flansch biegt sich und stützt sich an den Rändern ab. Im symmetrischen Beispiel erhöht die Abstützkraft Q die Zugkraft jeder Schraube."));

            original.Checked+=delegate { Refresh(); };
            original.Unchecked+=delegate { Refresh(); };
            amplitude.ValueChanged+=delegate { if(!frame) Pause(); Refresh(); };
            timer.Interval=TimeSpan.FromMilliseconds(40);
            timer.Tick+=delegate { Tick(); };
            Get<Button>("Animate").Click+=delegate { Toggle(); };
            Window.Closed+=delegate { timer.Stop(); watch.Stop(); };
            Window.Deactivated+=delegate { Pause(); };
            Window.Loaded+=delegate { Topics[Current].BringIntoView(); Topics[Current].Focus(); };
            Window.PreviewKeyDown+=(sender,e)=>{
                if(e.Key==Key.Escape) { e.Handled=true; Window.Close(); }
            };
            Pause();
            var axial=family=="PL"?Phenomenon.Strip:profile!=null && profile.OpenAsymmetric?Phenomenon.FlexTorsion:Phenomenon.BuckleZ;
            var initial=joint?(connection==0?Phenomenon.Bolts:Phenomenon.Weld):
                new[]{axial,Phenomenon.Tension,Phenomenon.BendY,Phenomenon.Lateral,
                    family=="PL" || profile!=null && profile.OpenAsymmetric?axial:Phenomenon.Combined}[mode];
            Topics[initial].IsChecked=true;
        }

        private void Group(string label)
        {
            var text=new TextBlock{Text=label.ToUpperInvariant(),FontSize=11.5,FontWeight=FontWeights.SemiBold,
                Margin=new Thickness(19,8,0,3),Foreground=new SolidColorBrush(Color.FromRgb(83,111,134))};
            groupTitle=text;
            Get<StackPanel>("Topics").Children.Add(text);
        }
        private void Entry(Phenomenon kind,string label,string title,string body)
        {
            var option=new RadioButton { Content=label,Style=(Style)Window.FindResource("Topic"),GroupName="Figures" };
            headings.Add(kind,groupTitle);
            texts.Add(kind,new[]{title??label,body});
            option.Checked+=delegate {
                Pause();
                Current=kind;
                SetChoices(kind);
                if(amplitude.Value==0) amplitude.Value=1;
                else Refresh();
                option.BringIntoView();
            };
            Topics.Add(kind,option);
            Get<StackPanel>("Topics").Children.Add(option);
        }

        private void Refresh()
        {
            bool show=original.IsChecked==true;
            Get<StackPanel>("KeyOriginal").Visibility=show?Visibility.Visible:Visibility.Collapsed;
            scene.Update(Current,amplitude.Value,show,Displayed);
        }
        internal bool Playing { get { return timer.IsEnabled; } }
        private void Toggle()
        {
            if(Playing) { Pause(); return; }
            phase=Math.Acos(2*amplitude.Value-1);
            watch.Restart();
            timer.Start();
            SetPlay(true);
        }
        private void Tick()
        {
            frame=true;
            try { amplitude.Value=0.5+0.5*Math.Cos(phase+watch.Elapsed.TotalSeconds*Math.PI/2.4); }
            finally { frame=false; }
        }
        private void Pause()
        {
            timer.Stop(); watch.Stop();
            SetPlay(false);
        }
        private void SetPlay(bool active)
        {
            string name=active?T("Pauză","Pause"):T("Animație","Animation");
            Label("PlayText",name);
            AutomationProperties.SetName(Get<Button>("Animate"),name);
            Get<System.Windows.Shapes.Path>("PlayIcon").Data=Geometry.Parse(active?"M0,0 H3 V12 H0 Z M7,0 H10 V12 H7 Z":"M0,0 L10,6 L0,12 Z");
        }
    }
}
