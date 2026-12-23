using System;
using System.Windows;
using System.Windows.Controls;

namespace SteelDesignChecks
{
    internal sealed partial class Workspace
    {
        private static readonly string[] RibNumbers={"RibForce","RibBearing","RibEdge","RibStress","RibWidth","RibThickness","RibCut","RibThroat","RibFiller","RibK","RibAdditional"};
        private double[] ribValues;
        private int ribSuggestion;

        private void ReadRibs(Project p)
        {
            var r=p.Rib;
            r.Support=List("RibPosition").SelectedIndex==0;
            r.Both=List("RibCount").SelectedIndex==0;
            for(int i=0;i<RibNumbers.Length;i++)
            {
                var id=RibNumbers[i];
                if(!p.Stiffener || (id=="RibEdge" && !r.Support) ||
                    (!p.Sia && (id=="RibFiller" || id=="RibStress"))) continue;
                double n;
                string issue=ReadNumber(id,Get<TextBlock>(id+"Label").Text,false,out n);
                if(issue==null) ribValues[i]=n;
                else error=error??issue;
            }
            r.Values=ribValues;
        }
        private void FitRibs()
        {
            Section s;
            try { s=current.Shape(); }
            catch(ArgumentException) { return; }
            if(!s.IShape) return;
            double limit=Math.Floor((s.B-s.Tw)/2);
            double b=Math.Max(0,limit-5);
            double c=s.Welded?Math.Min(10,Math.Floor(b/3)):Math.Ceiling(s.R+2);
            double t=Math.Min(40,Math.Max(6,Math.Ceiling(b/10)));
            double a=Math.Min(4,Math.Floor(Math.Min(s.Tw,t)*.7));
            updating=true;
            try
            {
                Box("RibWidth").Text=Project.Number(b);
                Box("RibCut").Text=Project.Number(c);
                Box("RibThickness").Text=Project.Number(t);
                Box("RibThroat").Text=Project.Number(Math.Max(3,a));
            }
            finally { updating=false; }
            Changed();
        }
        private void RibLayout(Project p,bool shapeI)
        {
            Visible("RibModeGroup",p.Stiffener);
            Visible("RibFields",p.Stiffener);
            Visible("ModeGroup",!p.Stiffener);
            Visible("MemberLoads",!p.Stiffener);
            Visible("RibEdgeGroup",p.Rib.Support);
            Visible("RibFillerGroup",p.Sia);
            Visible("RibStressGroup",p.Sia);
            Visible("RibLoadExtras",p.Rib.Support || p.Sia);
            Visible("WebComparison",false);
            Visible("RibSuggestion",false);
            ribSuggestion=0;
            Get<Border>("VisualBox").Height=p.Stiffener?246:204;
            Get<Border>("DetailsPanel").VerticalAlignment=p.Stiffener?VerticalAlignment.Top:VerticalAlignment.Bottom;
            if(!p.Stiffener) return;
            Get<Button>("FitRibs").IsEnabled=shapeI;
            Label("ModuleNote",T("Inimă de profil I sau H. Forță centrică pe o talpă, cu blocaj lateral și rotire locală împiedicată.",
                "I- oder H-Profil. Zentrische Kraft an einem Flansch, seitlich gehalten und gegen örtliche Verdrehung gesichert."));
            Label("RibForceLabel",p.Rib.Support?T("Reacțiune [kN]","Reaktion [kN]"):T("Forță FEd [kN]","Kraft FEd [kN]"));
            Label("RibHint",(p.Sia?"Lcr = k (h − tf)":"Lcr = k (h − 2tf)")+
                T(". Introdu separat aportul ΔNEd din forfecare. Profilul și oțelul sunt comune cu Elemente.",
                  ". Zusatzkraft ΔNEd aus Schub separat eingeben. Profil und Stahl wie in Bauteile."));
            Label("CodeNote",p.Sia?"§ 4.6, 6.3   ·   γM1 = 1.05   ·   γM2 = 1.25":"+ A1:2017   ·   § 6, 9.4   ·   EN 1993-1-8");
        }

        private void ShowStiffener(Project p,Assessment a,ContentControl preview)
        {
            var s=p.Shape();
            var r=p.Rib;
            var plate=a.PairResult;
            Get<Button>("ReportButton").IsEnabled=!a.Blocked;
            bool ok=r.GeometryIssue(s)==null;
            preview.Content=ok?StiffenerDrawing.Draw(p):Drawings.Shape(s);
            if(s.IShape)
            {
                Property("h / b",L.F(s.H)+" / "+L.F(s.B)+" mm");
                Property("tw / tf",L.F(s.Tw)+" / "+L.F(s.Tf)+" mm");
                Property(T("Lățime maximă bs","Max. Breite bs"),L.F((s.B-s.Tw)/2)+" mm");
                Property(T("Racordare r","Radius r"),L.F(s.R)+" mm");
                Property(T("Înălțime hw","Steghöhe hw"),L.F(s.H-2*s.Tf)+" mm");
                if(ok) Property(T("Masă plăci","Steifenmasse"),
                    L.F(r.PlateMass(s))+" kg");
            }
            if(a.BareWeb>0)
            {
                Visible("WebComparison",true);
                Label("WebLabel",T("Inimă fără rigidizare · estimare","Unversteifter Steg · Abschätzung")+
                    (p.Sia?T(" · confirmă (15)"," · (15) prüfen"):""));
                Label("WebText","FEd = "+L.F(r.Force)+" kN    /    FRd = "+L.F(a.BareWeb)+" kN"+
                    (r.Force>a.BareWeb?T("    ·    Limită depășită","    ·    Grenze überschritten"):""));
                var pct=Get<TextBlock>("WebRatio");
                pct.Text=L.Percent(r.Force/a.BareWeb);
                pct.Foreground=r.Force>a.BareWeb?Red:Ink;
            }
            if(plate==null || plate.Load==0) return;
            ribSuggestion=a.SuggestedThickness;
            Visible("RibSuggestion",true);
            Visible("UseThickness",ribSuggestion>0 && ribSuggestion!=r.Thickness);
            Label("RibMinimum",ribSuggestion>0?
                T("Grosime propusă ts = ","Vorschlag ts = ")+ribSuggestion+T(" mm · pas 1 mm"," mm · Schritt 1 mm"):
                T("Nicio grosime între 3 și 40 mm nu satisface toate verificările afișate cu geometria și sudura alese.",
                "Bei dieser Geometrie und Naht erfüllt keine Dicke von 3 bis 40 mm alle angezeigten Nachweise."));
        }
    }
}
