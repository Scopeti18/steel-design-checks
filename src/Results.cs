using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SteelDesignChecks
{
    internal sealed partial class Workspace
    {
        private static Brush ColorBrush(string hex)
        {
            var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            brush.Freeze();
            return brush;
        }

        internal static string Percent(double ratio) { return L.Percent(ratio); }

        private static TextBlock Text(string text, Brush brush, double size = 14, bool bold = false)
        {
            return new TextBlock { Text = text, ToolTip = text, Foreground = brush, FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        }

        private static Border Pair(string title, string value, double height)
        {
            var row = new DockPanel { Height = height };
            var right = Text(value, Ink, 14, true);
            DockPanel.SetDock(right, Dock.Right);
            row.Children.Add(right);
            row.Children.Add(Text(title, Slate, 13));
            return new Border { BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = ColorBrush("#E9EEF3"), Child = row };
        }

        private void Property(string key, string value)
        {
            Get<Panel>("Properties").Children.Add(Pair(key, value, 33));
        }

        private static void Cell(Grid row, FrameworkElement el, int col, bool end = false)
        {
            Grid.SetColumn(el, col);
            if (end) el.HorizontalAlignment = HorizontalAlignment.Right;
            row.Children.Add(el);
        }

        private void CheckRow(string title, string capacity, double? utilization)
        {
            var row = new Grid { Height = utilization.HasValue ? (current!=null && current.Stiffener ? 34 : current!=null && !current.Joint && current.Extra.Mode==4 ? 28 : 41) : 26 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star), MinWidth = 169 });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(139) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 68 });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(101) });
            if (!utilization.HasValue)
            {
                Cell(row, Text(title, Slate, 12.5, true), 0);
                Cell(row, Text(capacity, Slate, 12.5, true), 1, true);
                Cell(row, Text(T("Utilizare","Ausnutzung"), Slate, 12.5, true), 3, true);
            }
            else
            {
                double ratio = utilization.Value;
                var color = ratio > 1 ? Red : ratio >= 0.90 ? Amber : Green;
                Cell(row, Text(title, Ink, 13.5, true), 0);
                Cell(row, Text(capacity, Ink, 13.5), 1, true);
                var fill = new Grid();
                double fraction = Math.Min(1, ratio);
                fill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(fraction, GridUnitType.Star) });
                fill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - fraction, GridUnitType.Star) });
                fill.Children.Add(new Border { Background = color, CornerRadius = new CornerRadius(4) });
                Cell(row, new Border { Margin = new Thickness(20, 0, 0, 0), Height = 8, CornerRadius = new CornerRadius(4),
                    Background = ColorBrush("#E6EDF3"), Child = fill }, 2);
                Cell(row, Text(Percent(ratio), color, 15, true), 3, true);
            }
            Get<Panel>("Checks").Children.Add(new Border { Child = row, BorderThickness = new Thickness(0, 0, 0, 1),
                BorderBrush = ColorBrush("#E6EEF3") });
        }

        private void Status(string status, Brush color, string details)
        {
            Label("ResultStatus", status);
            Get<TextBlock>("ResultStatus").Foreground = color;
            Label("Details", details);
        }

        private void ShowResults(Project p)
        {
            var preview=Get<ContentControl>("Preview");
            var checks=Get<Panel>("Checks");
            checks.Children.Clear();
            Get<Panel>("Properties").Children.Clear();
            if (error!=null)
            {
                preview.Content=null;
                Label("VisualTitle",T("Date incomplete","Unvollständige Angaben"));
                Label("VisualTag","—");
                Status(T("Verifică datele","Eingaben prüfen"),Red,error);
                return;
            }
            var a=Assessment.For(p);
            Label("VisualTitle",a.Subtitle);
            Label("VisualTag",a.Tag);
            if(p.Stiffener)
                ShowStiffener(p,a,preview);
            else if (!p.Joint)
            {
                var s=p.Shape();
                preview.Content=Drawings.Shape(s);
                Property(T("Arie A","Fläche A"),L.F(s.Area/100,"0.####")+" cm²");
                Property(T("Inerție Iy","Trägheitsmoment Iy"),L.F(s.Iy/10000,"0.###")+" cm⁴");
                Property(T("Inerție Iz","Trägheitsmoment Iz"),L.F(s.Iz/10000,"0.###")+" cm⁴");
                Property(T("Masă liniară","Masse pro Meter"),L.F(s.Mass,"0.###")+" kg/m");
                if(a.Mcr>0) Property("Mcr",L.F(a.Mcr,"0.###")+" kNm");
                else if(s.Flat) Property("iy / iz",L.F(Math.Sqrt(s.Iy/s.Area))+" / "+L.F(Math.Sqrt(s.Iz/s.Area))+" mm");
                else if(s.Family=="LNP") Property("iv",L.F(s.IMin)+" mm");
                else if(s.Tube) Property(T("Finisat la cald","Warmgefertigt"),"EN 10210");
                else if(s.Welded) Property("tw / tf",L.F(s.Tw)+" / "+L.F(s.Tf)+" mm");
                else Property(T("Racordare r","Radius r"),L.F(s.R)+" mm");
                Property(T("Limită de curgere fy","Streckgrenze fy"),p.Fy+" MPa");
            }
            else if (!p.Extra.Weld)
            {
                preview.Content=Drawings.Bolts(p.Diameter,p.Count,p.Threaded,p.Planes);
                Property(T("Diametru d","Durchmesser d"),p.Diameter+" mm");
                Property(T("Clasă","Klasse"),p.Grade);
                Property(T("Șuruburi","Schrauben"),p.Count.ToString());
                Property(T("Plane pe șurub","Scherfugen"),p.Planes.ToString());
                Property(T("Secțiune","Scherfuge"),Selected("Cut"));
                Property(T("Arie de calcul","Fläche"),a.Blocked ? "—" : a.Steps[0][2]);
                if (!a.Blocked)
                {
                    checks.Children.Add(Pair(a.Steps[1][0],a.Steps[1][2],33));
                    checks.Children.Add(Pair(a.Steps[2][0],a.Steps[2][2],33));
                }
            }
            else
            {
                var x=p.Extra;
                preview.Content=Drawings.Fillet(x.Throat,x.Length);
                Property(T("Grosime a","Nahtdicke a"),L.F(x.Throat)+" mm");
                Property(T("Lungime eficace","Wirksame Länge"),L.F(x.Length)+" mm");
                Property(T("Arie Aw","Nahtfläche Aw"),a.Steps[0][2]);
                Property("fy",x.WeldFy+" MPa");
                Property(a.Inputs[3][0],a.Inputs[3][1]);
                Property("fw,Rd",a.Steps[1][2]);
            }
            if(a.Checks.Count>0)
            {
                CheckRow(T("Verificare","Nachweis"),T("Rezistență / limită","Widerstand / Grenze"),null);
                foreach(var row in a.Checks) CheckRow(row.Name,row.Capacity,row.Ratio);
            }
            Status(a.Summary,a.Blocked?Amber:a.Alert?Red:p.Stiffener?Ink:Green,a.Notes+(p.Joint && !a.Blocked ? "\n"+a.Scope : ""));
        }
    }
}
