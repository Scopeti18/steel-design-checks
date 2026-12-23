using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SteelDesignChecks
{
    internal static partial class Report
    {
        internal static byte[] Pdf(Project p)
        {
            p.Validate();
            if (p.Unsupported)
                throw new InvalidOperationException(L.T(
                    "Calcul indisponibil pentru SIA 263 și șuruburi 10.9 forfecate prin filet.",
                    "Für SIA 263 und Schrauben der Klasse 10.9 mit Scherfuge im Gewinde ist keine Berechnung verfügbar."));
            var assessment=Assessment.For(p);
            if (p.Stiffener && assessment.Blocked) throw new InvalidOperationException(assessment.Notes);
            return new Layout(p, assessment).Render();
        }

        // Measure blocks first, so a page break never separates a table heading from its first row.
        private sealed class Block
        {
            public readonly double Height;
            public readonly Action<double> Draw;
            public Block(double height, Action<double> draw) { Height = height; Draw = draw; }
        }

        private sealed class Group
        {
            public Block Header;
            public readonly List<Block> Rows = new List<Block>();
            public double Height { get { return Header.Height + Rows.Sum(r => r.Height); } }
        }

        private sealed partial class Layout
        {
            private const double Left = 31, Width = 533, Right = Left + Width;
            private const double Top = 57, Bottom = 788;
            private const string Ink = "#15334C", Teal = "#087C78", Muted = "#486277", Rule = "#D5E1EA";
            private const string Red = "#A03327", Amber = "#8F5004";
            private readonly PdfDocument pdf = new PdfDocument();
            private readonly Project project;
            private readonly Assessment a;
            private readonly string date = DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            private double size, line, pad;

            public Layout(Project project, Assessment assessment)
            {
                this.project = project;
                a = assessment;
            }

            private void End(double x, double y, string text, double pt, string color, bool bold = false)
            {
                pdf.Text(x - pdf.Measure(text, pt, bold), y, text, pt, color, bold);
            }

            private string[] Wrap(string text, double width, double pt, bool bold = false)
            {
                var lines = new List<string>();
                foreach (string paragraph in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    string trimmed = paragraph.Replace('\t', ' ').Trim();
                    if (trimmed.Length == 0) continue;
                    if (pdf.Measure(trimmed, pt, bold) <= width)
                    {
                        lines.Add(trimmed);
                        continue;
                    }
                    string current = "";
                    foreach (string word in trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string candidate = current.Length == 0 ? word : current + " " + word;
                        if (pdf.Measure(candidate, pt, bold) <= width)
                        {
                            current = candidate;
                            continue;
                        }
                        if (current.Length != 0) lines.Add(current);
                        current = word;
                        if (pdf.Measure(word, pt, bold) <= width) continue;
                        // Long identifiers and formulas can lack spaces. Keep combining marks attached.
                        current = "";
                        var elements = StringInfo.GetTextElementEnumerator(word);
                        while (elements.MoveNext())
                        {
                            string element = elements.GetTextElement();
                            if (pdf.Measure(current + element, pt, bold) > width)
                            {
                                lines.Add(current);
                                current = "";
                            }
                            current += element;
                        }
                    }
                    if (current.Length != 0) lines.Add(current);
                }
                return lines.Count == 0 ? new[] { "" } : lines.ToArray();
            }

            private void Lines(string[] rows, double x, double y, double pt, double leading, string color,
                               bool bold = false, bool alignRight = false)
            {
                foreach (string text in rows)
                {
                    if (alignRight) End(x, y, text, pt, color, bold);
                    else pdf.Text(x, y, text, pt, color, bold);
                    y += leading;
                }
            }

            private void Header()
            {
                pdf.Rect(Left, 22, Width, 28, "#132D44");
                pdf.Rect(Left + 10, 29, 14, 3, "#53D8C3");
                pdf.Rect(Left + 15.5, 32, 3, 8, "#53D8C3");
                pdf.Rect(Left + 10, 40, 14, 3, "#53D8C3");
                pdf.Text(Left + 31, 29.1, "Steel Design Checks", 12, "#FFFFFF", true);
                End(Right - 10, 31.5, L.T("BREVIAR DE CALCUL", "BERECHNUNGSNACHWEIS") + "   /   " + date,
                    8.1, "#FFFFFF", true);
            }

            private void Footer(int page, int total)
            {
                pdf.Rect(Left, 797, Width, .8, Rule);
                pdf.Text(Left, 803, L.T("Prototip. Verifică independent datele și rezultatele înainte de proiectare.",
                    "Prototyp. Eingaben und Ergebnisse vor der Projektierung unabhängig prüfen."), 8, Ink, true);
                string note = L.T("Valorile afișate sunt rotunjite. Verificările folosesc valorile nerotunjite.",
                    "Angezeigte Werte sind gerundet. Die Nachweise verwenden ungerundete Werte.");
                if (!project.Sia) note += L.T(" Fără anexă națională selectată.", " Kein nationaler Anhang gewählt.");
                pdf.Text(Left, 814, note, 7.65, Muted);
                End(Right, 804, L.T("Pagina ", "Seite ") + page + " / " + total, 8.4, Ink, true);
            }

            private Block Title(bool continuation)
            {
                double pt = continuation ? 11 : 16;
                string[] titles = Wrap(a.Title, Width - 155, pt, true);
                string[] codes = Wrap(a.Standard, 147, 9.2, true);
                string[] names = Wrap(L.T("Proiect", "Projekt") + "  /  " + project.Name, Width, 8.8);
                double top = Math.Max(titles.Length * pt * 1.2, codes.Length * 11.5);
                double h = top + 4 + names.Length * 11.2;
                string description = a.Subtitle + (String.IsNullOrWhiteSpace(a.Tag) ? "" : "   ·   " + a.Tag);
                string[] label = Wrap(description, Width - 200, 9.6, true);
                string[] status = Wrap(a.Summary, 174, 10.2, true);
                double summaryHeight = 11 + Math.Max(label.Length, status.Length) * 12.4;
                string color = a.Blocked ? Amber : a.Alert ? Red : Teal;
                return new Block(h + (continuation ? 0 : summaryHeight + 4), delegate(double y)
                {
                    Lines(titles, Left, y, pt, pt * 1.2, Ink, true);
                    Lines(codes, Right, y + (pt - 9.2) * .55, 9.2, 11.5, Teal, true, true);
                    Lines(names, Left, y + top + 1, 8.8, 11.2, Muted);
                    if (continuation) return;
                    y += h + 4;
                    pdf.Rect(Left, y, Width, summaryHeight, a.Blocked ? "#FFF4E0" : a.Alert ? "#FFF0ED" : "#E6F6F4");
                    pdf.Rect(Left, y, 3, summaryHeight, color);
                    Lines(label, Left + 10, y + (summaryHeight - label.Length * 12.4) / 2 + .75, 9.6, 12.4, Ink, true);
                    Lines(status, Right - 8, y + (summaryHeight - status.Length * 12.4) / 2, 10.2, 12.4, color, true, true);
                });
            }

            private Group Table(string heading, string middle = null, string last = null, double column = 0)
            {
                double h = line + pad * 2 + 8;
                return new Group { Header = new Block(h, delegate(double y)
                {
                    pdf.Rect(Left, y + 7, Width, h - 7, "#E9F0F6");
                    y += 7 + pad;
                    pdf.Text(Left + 6, y, heading, size, Ink, true);
                    if (middle != null) pdf.Text(Left + column + 6, y, middle, size, Ink, true);
                    if (last != null) End(Right - 6, y, last, size, Ink, true);
                }) };
            }

            private Block Pair(string[] left, string[] right)
            {
                string[][] pairs = right == null ? new[] { left } : new[] { left, right };
                double col = Width / 2;
                var keys = pairs.Select(t => Wrap(t[0], 108, size)).ToArray();
                var values = pairs.Select(t => Wrap(t[1], col - 126, size, true)).ToArray();
                double h = Math.Max(keys.Max(t => t.Length), values.Max(t => t.Length)) * line + 2 * pad;
                return new Block(h, delegate(double y)
                {
                    for (int j = 0; j < pairs.Length; j++)
                    {
                        double x = Left + j * col;
                        if (j != 0) pdf.Rect(x, y + 2, .6, h - 4, Rule);
                        Lines(keys[j], x + 6, y + pad, size, line, Muted);
                        Lines(values[j], x + col - 6, y + pad, size, line, Ink, true, true);
                    }
                    pdf.Rect(Left, y + h - .5, Width, .5, Rule);
                });
            }

            private Block Row(string first, string middle, string last, double? ratio = null)
            {
                double col1 = ratio.HasValue ? 190 : 116;
                double col3 = ratio.HasValue ? 150 : 120;
                string[] name = Wrap(first, col1 - 12, size);
                string[] detail = Wrap(middle, Width - col1 - col3 - 12, size);
                string[] result = Wrap(last, col3 - 12, size, true);
                double h = Math.Max(name.Length, Math.Max(detail.Length, result.Length)) * line + pad * 2;
                return new Block(h, delegate(double y)
                {
                    Lines(name, Left + 6, y + pad, size, line, Ink);
                    Lines(detail, Left + col1 + 6, y + pad, size, line, Muted);
                    string color = ratio.HasValue ? (ratio.Value > 1 ? Red : Teal) : Ink;
                    Lines(result, Right - 6, y + pad, size, line, color, true, true);
                    if (ratio.HasValue && pdf.Measure(last, size, true) <= 70)
                    {
                        pdf.Rect(Right - 144, y + h / 2 - 2, 57, 4, Rule);
                        if (ratio.Value > 0) pdf.Rect(Right - 144, y + h / 2 - 2, 57 * Math.Min(ratio.Value, 1), 4, color);
                    }
                    pdf.Rect(Left, y + h - .5, Width, .5, Rule);
                });
            }

            private void Paragraph(Group group, string label, string text)
            {
                if (String.IsNullOrWhiteSpace(text)) return;
                string[] body = Wrap(text, Width - 104, size - .3);
                for (int i = 0; i < body.Length; i += 8)
                {
                    string[] part = body.Skip(i).Take(8).ToArray();
                    double h = part.Length * line + 2 * pad;
                    group.Rows.Add(new Block(h, delegate(double y)
                    {
                        pdf.Text(Left + 6, y + pad, label, size - .3, Teal, true);
                        Lines(part, Left + 98, y + pad, size - .3, line, Muted);
                    }));
                }
            }

            private List<Group> Sections(bool compact)
            {
                size = compact ? 8.3 : 9.1;
                line = compact ? 10.3 : 11.6;
                pad = compact ? 1.9 : 3;
                Group inputs = Table(L.T("Date de intrare", "Eingabedaten"));
                for (int i = 0; i < a.Inputs.Count; i += 2)
                    inputs.Rows.Add(Pair(a.Inputs[i], i + 1 < a.Inputs.Count ? a.Inputs[i + 1] : null));
                Group steps = Table(L.T("Pași de calcul", "Rechenschritte"), L.T("Relație / detaliu", "Formel / Detail"),
                    L.T("Rezultat", "Ergebnis"), 116);
                var groups=new List<Group>{inputs,steps};
                for(int i=0;i<a.Steps.Count;i++)
                {
                    string heading;
                    if(a.Topics.TryGetValue(i,out heading))
                    {
                        steps=Table(heading,L.T("Relație / detaliu","Formel / Detail"),L.T("Rezultat","Ergebnis"),116);
                        groups.Add(steps);
                    }
                    string[] step=a.Steps[i];
                    steps.Rows.Add(Row(step[0],step[1],step[2]));
                }
                Group checks = Table(L.T("Verificări", "Nachweise"), L.T("Rezistență / limită", "Widerstand / Grenze"),
                    L.T("Utilizare", "Ausnutzung"), 190);
                foreach (var check in a.Checks)
                    checks.Rows.Add(Row(check.Name, check.Capacity, L.Percent(check.Ratio, true), check.Ratio));
                Group notes = Table(L.T("Domeniu și ipoteze", "Geltungsbereich und Annahmen"));
                Paragraph(notes, L.T("Observații", "Hinweise"), a.Notes);
                Paragraph(notes, L.T("Limite", "Grenzen"), a.Scope);
                Paragraph(notes, L.T("Referințe", "Grundlagen"), a.Reference);
                if(project.Stiffener) groups.Add(StiffenerDetail());
                groups.Add(checks);
                groups.Add(notes);
                return groups.Where(s => s.Rows.Count != 0).ToList();
            }

            public byte[] Render()
            {
                Block first = Title(false), next = Title(true);
                var groups = Sections(false);
                double available = Bottom - Top;
                if (first.Height + groups.Sum(g => g.Height) > available)
                {
                    var compact = Sections(true);
                    groups = first.Height + compact.Sum(g => g.Height) <= available || a.Topics.Count>0 ? compact : Sections(false);
                }
                var pages = new List<List<Block>>();
                var page = new List<Block> { first };
                pages.Add(page);
                double free = available - first.Height;
                foreach (Group group in groups)
                {
                    bool keepTogether = group.Height <= available - next.Height;
                    double start = keepTogether ? group.Height : group.Header.Height + group.Rows[0].Height;
                    if (start > free)
                    {
                        page = new List<Block> { next };
                        pages.Add(page);
                        free = available - next.Height;
                    }
                    page.Add(group.Header);
                    free -= group.Header.Height;
                    foreach (Block row in group.Rows)
                    {
                        if (row.Height > free)
                        {
                            page = new List<Block> { next, group.Header };
                            pages.Add(page);
                            free = available - next.Height - group.Header.Height;
                        }
                        page.Add(row);
                        free -= row.Height;
                    }
                }
                for (int i = 0; i < pages.Count; ++i)
                {
                    if (i > 0) pdf.NewPage();
                    Header();
                    double y = Top;
                    foreach (Block block in pages[i])
                    {
                        block.Draw(y);
                        y += block.Height;
                    }
                    Footer(i + 1, pages.Count);
                }
                return pdf.Finish();
            }
        }
    }
}
