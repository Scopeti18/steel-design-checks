using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Media;

namespace SteelDesignChecks
{
    // Small single-purpose PDF writer. The public drawing coordinates are points from the top left.
    internal sealed class PdfDocument
    {
        private const int Height = 842;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private readonly List<StringBuilder> pages = new List<StringBuilder>();
        private readonly Face normal = new Face(false);
        private readonly Face heavy = new Face(true);
        private StringBuilder content;

        public PdfDocument() { NewPage(); }

        public void NewPage()
        {
            content = new StringBuilder();
            pages.Add(content);
        }

        private static string N(double n)
        {
            if (Double.IsNaN(n) || Double.IsInfinity(n)) throw new ArgumentOutOfRangeException("n");
            return n.ToString("0.####", Invariant);
        }

        private static string Color(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#')
                throw new ArgumentException(L.T("Culoare PDF invalidă.", "Ungültige PDF-Farbe."));
            int rgb = Int32.Parse(hex.Substring(1), NumberStyles.AllowHexSpecifier, Invariant);
            return N((rgb >> 16) / 255.0) + " " + N(((rgb >> 8) & 255) / 255.0) + " " + N((rgb & 255) / 255.0) + " rg ";
        }

        public void Rect(double x, double y, double w, double h, string color)
        {
            content.Append(Color(color)).Append(N(x)).Append(' ').Append(N(Height - y - h))
                .Append(' ').Append(N(w)).Append(' ').Append(N(h)).Append(" re f\n");
        }

        public void Polygon(string color,params double[] points)
        {
            content.Append(Color(color));
            for(int i=0;i<points.Length;i+=2)
                content.Append(N(points[i])).Append(' ').Append(N(Height-points[i+1])).Append(i==0?" m ":" l ");
            content.Append("h f\n");
        }

        public double Measure(string text, double size, bool bold = false)
        {
            return (bold ? heavy : normal).Run(text, size, null, null);
        }

        public void Text(double x, double y, string text, double size, string color, bool bold = false)
        {
            if (String.IsNullOrEmpty(text)) return;
            Face face = bold ? heavy : normal;
            double baseline = y + size * face.Font.Baseline;
            var encoded = new StringBuilder();
            face.Run(text, size, encoded, delegate(double middle)
            {
                // Arial's isolated combining macron needs mark positioning. Keep the base and
                // accent as a single searchable Unicode sequence, then draw the bar above it.
                Rect(x + middle - .16 * size, baseline - .855 * size, .32 * size, .06 * size, color);
            });
            content.Append(Color(color)).Append("BT /").Append(face.Resource).Append(' ').Append(N(size))
                .Append(" Tf 1 0 0 1 ").Append(N(x)).Append(' ').Append(N(Height - baseline))
                .Append(" Tm <").Append(encoded).Append("> Tj ET\n");
        }

        // Each used character receives its own CID. This preserves distinct Unicode values
        // even when two characters share the same TrueType glyph.
        private sealed class Face
        {
            public readonly GlyphTypeface Font;
            public readonly string Resource;
            private readonly bool bold;
            private readonly Dictionary<string, int> codes = new Dictionary<string, int>();
            private readonly List<ushort> glyphs = new List<ushort> { 0 };
            private readonly List<string> unicode = new List<string> { "" };

            public Face(bool bold)
            {
                this.bold = bold;
                Resource = bold ? "F2" : "F1";
                string folder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                Font = new GlyphTypeface(new Uri(Path.Combine(folder, bold ? "arialbd.ttf" : "arial.ttf")));
                if (Font.EmbeddingRights != FontEmbeddingRight.Editable &&
                    Font.EmbeddingRights != FontEmbeddingRight.Installable &&
                    Font.EmbeddingRights != FontEmbeddingRight.PreviewAndPrint)
                    throw new InvalidOperationException(L.T("Fontul Arial instalat nu permite încorporarea unui subset în PDF.",
                        "Die installierte Arial-Schrift erlaubt keine Einbettung als Untergruppe im PDF."));
            }

            public double Run(string value, double size, StringBuilder encoded, Action<double> macron)
            {
                if (String.IsNullOrEmpty(value)) return 0;
                string text = value.Normalize(NormalizationForm.FormC);
                double x = 0;
                for (int i = 0; i < text.Length; )
                {
                    int start = i;
                    int code = Char.ConvertToUtf32(text, i);
                    i += code > 65535 ? 2 : 1;
                    ushort glyph;
                    if (!Font.CharacterToGlyphMap.TryGetValue(code, out glyph) || glyph == 0)
                        throw new InvalidOperationException(String.Format(Invariant, L.T(
                            "Caracterul U+{0:X4} nu există în Arial. Înlocuiește caracterul pentru exportul PDF.",
                            "Das Zeichen U+{0:X4} fehlt in Arial. Bitte das Zeichen für den PDF-Export ersetzen."), code));
                    double width = Font.AdvanceWidths[glyph] * size;
                    if (i < text.Length && text[i] == '\u0304')
                    {
                        if (macron != null) macron(x + width / 2);
                        ++i;
                    }
                    if (encoded != null)
                    {
                        string key = text.Substring(start, i - start);
                        int cid;
                        if (!codes.TryGetValue(key, out cid))
                        {
                            cid = glyphs.Count;
                            codes.Add(key, cid);
                            glyphs.Add(glyph);
                            unicode.Add(key);
                        }
                        encoded.Append(cid.ToString("X4", Invariant));
                    }
                    x += width;
                }
                return x;
            }

            private byte[] ToUnicode()
            {
                var cmap = new StringBuilder(
                    "/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n" +
                    "/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n" +
                    "/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n" +
                    "1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
                for (int first = 1; first < unicode.Count; first += 100)
                {
                    int end = Math.Min(first + 100, unicode.Count);
                    cmap.Append(end - first).Append(" beginbfchar\n");
                    for (int i = first; i < end; ++i)
                    {
                        cmap.Append('<').Append(i.ToString("X4", Invariant)).Append("> <");
                        foreach (char ch in unicode[i]) cmap.Append(((int)ch).ToString("X4", Invariant));
                        cmap.Append(">\n");
                    }
                    cmap.Append("endbfchar\n");
                }
                cmap.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
                return Encoding.ASCII.GetBytes(cmap.ToString());
            }

            public string Embed(Objects pdf)
            {
                if (codes.Count == 0) return "";
                // WPF keeps original glyph indices in the subset. CIDToGIDMap stores them
                // as two-byte big-endian integers, including the reserved .notdef at CID 0.
                byte[] ttf = Font.ComputeSubset(new HashSet<ushort>(glyphs));
                byte[] mapping = new byte[glyphs.Count * 2];
                var widths = new StringBuilder();
                for (int i = 1; i < glyphs.Count; ++i)
                {
                    mapping[i * 2] = (byte)(glyphs[i] >> 8);
                    mapping[i * 2 + 1] = (byte)(glyphs[i] & 255);
                    widths.Append(N(Font.AdvanceWidths[glyphs[i]] * 1000)).Append(' ');
                }
                byte[] id = Guid.NewGuid().ToByteArray();
                var tag = new StringBuilder();
                for (int i = 0; i < 6; ++i) tag.Append((char)('A' + id[i] % 26));
                string name = "/" + tag + (bold ? "+Arial-BoldMT" : "+ArialMT");
                string file = pdf.Stream(ttf, "/Length1 " + ttf.Length);
                string descriptor = pdf.Add("<< /Type /FontDescriptor /FontName " + name +
                    " /Flags 4 /FontBBox [-800 -400 2100 1200] /ItalicAngle 0 /Ascent " + N(Font.Baseline * 1000) +
                    " /Descent " + N((Font.Baseline - Font.Height) * 1000) + " /CapHeight " + N(Font.CapsHeight * 1000) +
                    " /StemV " + (bold ? "140" : "80") + " /FontFile2 " + file + " >>");
                string descendant = pdf.Add("<< /Type /Font /Subtype /CIDFontType2 /BaseFont " + name +
                    " /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor " +
                    descriptor + " /CIDToGIDMap " + pdf.Stream(mapping) + " /W [1 [" + widths + "]] >>");
                string type0 = pdf.Add("<< /Type /Font /Subtype /Type0 /BaseFont " + name +
                    " /Encoding /Identity-H /DescendantFonts [" + descendant + "] /ToUnicode " + pdf.Stream(ToUnicode()) + " >>");
                return "/" + Resource + " " + type0 + " ";
            }
        }

        public byte[] Finish()
        {
            var pdf = new Objects();
            var kids = new StringBuilder();
            string fonts = normal.Embed(pdf) + heavy.Embed(pdf);
            foreach (StringBuilder page in pages)
            {
                string stream = pdf.Stream(Encoding.ASCII.GetBytes(page.ToString()));
                kids.Append(pdf.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << " +
                    fonts + ">> >> /Contents " + stream + " >>")).Append(' ');
            }
            return pdf.Save("<< /Type /Pages /Count " + pages.Count + " /Kids [" + kids + "] >>");
        }

        private sealed class Objects
        {
            // Objects 1 and 2 are reserved for the catalog and page tree.
            private readonly List<byte[]> bodies = new List<byte[]>
            {
                Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"), null
            };

            public string Add(string body)
            {
                bodies.Add(Encoding.ASCII.GetBytes(body));
                return bodies.Count + " 0 R";
            }

            private static void Write(MemoryStream output, string text)
            {
                byte[] bytes = Encoding.ASCII.GetBytes(text);
                output.Write(bytes, 0, bytes.Length);
            }

            // .NET Framework DeflateStream writes raw DEFLATE. PDF FlateDecode expects the
            // zlib envelope as well, with an Adler-32 checksum of the uncompressed bytes.
            private static byte[] Compress(byte[] bytes)
            {
                uint a = 1, b = 0;
                foreach (byte value in bytes)
                {
                    a = (a + value) % 65521;
                    b = (b + a) % 65521;
                }
                using (var output = new MemoryStream())
                {
                    output.WriteByte(0x78);
                    output.WriteByte(0x9c);
                    using (var zip = new DeflateStream(output, CompressionMode.Compress, true))
                        zip.Write(bytes, 0, bytes.Length);
                    output.WriteByte((byte)(b >> 8));
                    output.WriteByte((byte)(b & 255));
                    output.WriteByte((byte)(a >> 8));
                    output.WriteByte((byte)(a & 255));
                    return output.ToArray();
                }
            }

            public string Stream(byte[] bytes, string extra = "")
            {
                if (bytes.Length > 256)
                {
                    bytes = Compress(bytes);
                    extra += " /Filter /FlateDecode";
                }
                using (var output = new MemoryStream())
                {
                    Write(output, "<< /Length " + bytes.Length + " " + extra + " >>\nstream\n");
                    output.Write(bytes, 0, bytes.Length);
                    Write(output, "\nendstream");
                    bodies.Add(output.ToArray());
                    return bodies.Count + " 0 R";
                }
            }

            public byte[] Save(string pageTree)
            {
                bodies[1] = Encoding.ASCII.GetBytes(pageTree);
                using (var output = new MemoryStream())
                {
                    Write(output, "%PDF-1.7\n%");
                    output.Write(new byte[] { 0xe2, 0xe3, 0xcf, 0xd3, 10 }, 0, 5);
                    var xref = new StringBuilder("xref\n0 " + (bodies.Count + 1) + "\n0000000000 65535 f \n");
                    for (int i = 0; i < bodies.Count; ++i)
                    {
                        xref.Append(output.Position.ToString("D10", Invariant)).Append(" 00000 n \n");
                        Write(output, (i + 1) + " 0 obj\n");
                        output.Write(bodies[i], 0, bodies[i].Length);
                        Write(output, "\nendobj\n");
                    }
                    long start = output.Position;
                    Write(output, xref + "trailer\n<< /Size " + (bodies.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + start + "\n%%EOF\n");
                    return output.ToArray();
                }
            }
        }
    }
}
