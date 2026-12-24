// Unity taklidi: yazı dizgisi ve tuvali PNG'ye çizme (SkiaSharp).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SkiaSharp;
using UnityEngine.UI;

namespace UnityEngine
{
    /// <summary>Yazıyı satırlara böler ve ölçer: zengin metin (b, i, color, size), kelime kaydırma.</summary>
    internal sealed class TextFlow
    {
        internal struct Style { public SKTypeface Face; public float Size; public bool Bold, Italic; public Color? Tint; }
        internal sealed class Run { public string Text; public Style Style; public SKTypeface Face; public float X, Width; }
        internal sealed class Line { public readonly List<Run> Runs = new List<Run>(); public float Width, Size; }

        private const float LineHeight = 1.149f; // Liberation Sans / Arial
        internal const float Ascent = 0.905f;
        private static readonly Dictionary<(bool, bool), SKTypeface> Faces = new Dictionary<(bool, bool), SKTypeface>();
        private static readonly Dictionary<(int, bool, bool), SKTypeface> Fallback = new Dictionary<(int, bool, bool), SKTypeface>();
        private static readonly Dictionary<(SKTypeface, int, float), float> Widths = new Dictionary<(SKTypeface, int, float), float>();

        public readonly List<Line> Lines = new List<Line>();
        private readonly float _spacing;
        public float Width => Lines.Count == 0 ? 0f : Lines.Max(l => l.Width);
        public float Height => Lines.Sum(HeightOf);
        public float HeightOf(Line l) => l.Size * LineHeight * _spacing;

        public TextFlow(Text t, float wrap, int size)
        {
            _spacing = t.lineSpacing;
            var glyphs = Parse(t, size);
            var word = new List<(int Cp, Style S)>();
            var line = new List<(int Cp, Style S)>();
            float lineW = 0f;
            void Flush(bool final)
            {
                float w = word.Sum(g => Adv(g.Cp, g.S));
                if (lineW > 0f && lineW + w > wrap + 0.5f)
                {
                    End(line, size);
                    line.Clear();
                    lineW = 0f;
                }
                foreach (var g in word)
                {
                    float a = Adv(g.Cp, g.S);
                    if (lineW > 0f && lineW + a > wrap + 0.5f) { End(line, size); line.Clear(); lineW = 0f; }
                    line.Add(g);
                    lineW += a;
                }
                word.Clear();
            }
            foreach (var g in glyphs)
            {
                if (g.Cp == '\n') { Flush(false); End(line, g.S.Size); line.Clear(); lineW = 0f; continue; }
                if (g.Cp == ' ')
                {
                    Flush(false);
                    line.Add(g);
                    lineW += Adv(g.Cp, g.S);
                    continue;
                }
                word.Add(g);
            }
            Flush(true);
            if (glyphs.Count > 0) End(line, size);
        }

        private void End(List<(int Cp, Style S)> glyphs, float size)
        {
            var line = new Line { Size = glyphs.Count == 0 ? size : 0f };
            int n = glyphs.Count;
            while (n > 0 && glyphs[n - 1].Cp == ' ') n--;
            float x = 0f;
            Run run = null;
            for (int i = 0; i < n; i++)
            {
                var (cp, s) = glyphs[i];
                var face = FaceOf(cp, s);
                if (run == null || run.Face != face || !run.Style.Equals(s)) line.Runs.Add(run = new Run { Text = "", Style = s, Face = face, X = x });
                run.Text += char.ConvertFromUtf32(cp);
                float a = Adv(cp, s);
                run.Width += a;
                x += a;
                line.Size = Math.Max(line.Size, s.Size);
            }
            if (line.Size <= 0f) line.Size = size;
            line.Width = x;
            Lines.Add(line);
        }

        private static List<(int Cp, Style S)> Parse(Text t, int size)
        {
            var list = new List<(int, Style)>();
            var stack = new Stack<(string Tag, Style S)>();
            float k = size / (float)Math.Max(1, t.fontSize);
            var s = new Style { Face = t.font?.Face, Size = size, Bold = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic, Italic = t.fontStyle == FontStyle.Italic || t.fontStyle == FontStyle.BoldAndItalic };
            string x = t.text;
            for (int i = 0; i < x.Length; i++)
            {
                if (t.supportRichText && x[i] == '<')
                {
                    int e = x.IndexOf('>', i);
                    string tag = e > 0 ? x.Substring(i + 1, e - i - 1) : "", name = tag.TrimStart('/').Split('=')[0];
                    if (name == "b" || name == "i" || name == "size" || name == "color")
                    {
                        if (tag[0] == '/') { if (stack.Count > 0) s = stack.Pop().S; }
                        else
                        {
                            stack.Push((name, s));
                            string v = tag.Contains('=') ? tag.Substring(tag.IndexOf('=') + 1).Trim('"') : "";
                            if (name == "b") s.Bold = true;
                            else if (name == "i") s.Italic = true;
                            else if (name == "size") s.Size = float.Parse(v, CultureInfo.InvariantCulture) * (t.resizeTextForBestFit ? k : 1f);
                            else if (SKColor.TryParse(v.Length == 9 ? "#" + v.Substring(7) + v.Substring(1, 6) : v, out var c)) s.Tint = new Color(c.Red / 255f, c.Green / 255f, c.Blue / 255f, c.Alpha / 255f);
                        }
                        i = e;
                        continue;
                    }
                }
                int cp = char.IsHighSurrogate(x[i]) && i + 1 < x.Length ? char.ConvertToUtf32(x[i], x[++i]) : x[i];
                if (cp == '\r' || cp == 0xFE0F) continue;
                list.Add((cp, s));
            }
            return list;
        }

        private static SKTypeface FaceOf(int cp, Style s)
        {
            if (s.Face != null && s.Face.ContainsGlyph(cp)) return s.Face;
            if (!Faces.TryGetValue((s.Bold, s.Italic), out var f))
                Faces[(s.Bold, s.Italic)] = f = SKTypeface.FromFamilyName("Liberation Sans", s.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, s.Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
            if (f.ContainsGlyph(cp)) return f;
            if (!Fallback.TryGetValue((cp, s.Bold, s.Italic), out var g)) Fallback[(cp, s.Bold, s.Italic)] = g = SKFontManager.Default.MatchCharacter(cp) ?? f;
            return g;
        }

        private static float Adv(int cp, Style s)
        {
            var f = FaceOf(cp, s);
            if (Widths.TryGetValue((f, cp, s.Size), out float w)) return w;
            using (var font = new SKFont(f, s.Size) { Subpixel = true })
            using (var p = new SKPaint(font)) w = p.MeasureText(char.ConvertFromUtf32(cp));
            return Widths[(f, cp, s.Size)] = w;
        }
    }

    /// <summary>Kök tuvali olduğu gibi resme çizer.</summary>
    public sealed class Painter
    {
        private const float Over = 2f; // iki kat büyük çizip küçültür (kenar yumuşatma)
        private readonly SKCanvas _c;
        private readonly SKMatrix _base;
        private readonly List<(Transform T, float Alpha, int Order)> _later = new List<(Transform, float, int)>();
        private readonly Dictionary<SKImage, SKShader> _shaders = new Dictionary<SKImage, SKShader>();

        private Painter(SKCanvas c)
        {
            _c = c;
            _base = new SKMatrix(Over, 0f, 0f, 0f, -Over, Screen.height * Over, 0f, 0f, 1f);
        }

        public static void Save(string path, int width)
        {
            Canvas.ForceUpdateCanvases();
            var info = new SKImageInfo((int)(Screen.width * Over), (int)(Screen.height * Over), SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var surface = SKSurface.Create(info))
            {
                surface.Canvas.Clear(SKColors.Black);
                var p = new Painter(surface.Canvas);
                foreach (var b in Lite.Behaviours.ToArray()) if (b is Canvas c && c.transform.parent == null) p.Visit(c.transform, 1f, true);
                foreach (var l in p._later.OrderBy(l => l.Order).ToArray()) p.Visit(l.T, l.Alpha, true);
                using (var image = surface.Snapshot())
                using (var small = new SKBitmap(new SKImageInfo(width, (int)Math.Round(width * Screen.height / (double)Screen.width), SKColorType.Rgba8888, SKAlphaType.Premul)))
                {
                    image.ScalePixels(small.PeekPixels(), SKFilterQuality.High);
                    using (var data = SKImage.FromBitmap(small).Encode(SKEncodedImageFormat.Png, 100))
                    using (var f = System.IO.File.Create(path)) data.SaveTo(f);
                }
            }
        }

        private void Space(Transform t)
        {
            var w = t.World;
            _c.SetMatrix(_base.PreConcat(new SKMatrix(w.a, w.c, w.tx, w.b, w.d, w.ty, 0f, 0f, 1f)));
        }

        private void Visit(Transform t, float alpha, bool force = false)
        {
            var go = t.gameObject;
            if (!go.Self) return;
            Graphic graphic = null;
            Mask mask = null;
            RectMask2D clip = null;
            foreach (var p in go.Parts)
            {
                if (p is Behaviour b && !b.isActiveAndEnabled) continue;
                if (p is Canvas cv && cv.overrideSorting && !force) { _later.Add((t, alpha, cv.sortingOrder)); return; }
                if (p is CanvasGroup g) alpha *= g.alpha;
                if (p is Graphic gr) graphic = gr;
                if (p is Mask m) mask = m;
                if (p is RectMask2D r) clip = r;
            }
            if (alpha <= 0.001f) return;
            int saved = _c.Save();
            if (graphic is object && (mask is null || mask.showMaskGraphic)) Draw(graphic, alpha, null);
            if (clip is object)
            {
                Space(t);
                var r = ((RectTransform)t).rect;
                _c.ClipRect(new SKRect(r.x, r.y, r.xMax, r.yMax), SKClipOperation.Intersect, true);
            }
            if (mask is object && graphic is object) _c.SaveLayer(null);
            foreach (var k in t.Kids.ToArray()) Visit(k, alpha);
            if (mask is object && graphic is object)
            {
                using (var p = new SKPaint { BlendMode = SKBlendMode.DstIn }) _c.SaveLayer(p);
                Draw(graphic, 1f, Color.white);
                _c.Restore();
                _c.Restore();
            }
            _c.RestoreToCount(saved);
        }

        private void Draw(Graphic g, float alpha, Color? solid)
        {
            Space(g.transform);
            var effects = solid.HasValue ? new Shadow[0] : g.GetComponents<Shadow>().Where(s => s.isActiveAndEnabled).ToArray();
            foreach (var s in effects)
            {
                var d = s.effectDistance;
                var at = s is Outline ? new[] { d, new Vector2(d.x, -d.y), new Vector2(-d.x, d.y), -d } : new[] { d };
                foreach (var o in at)
                {
                    int n = _c.Save();
                    _c.Translate(o.x, o.y);
                    One(g, alpha, s.effectColor);
                    _c.RestoreToCount(n);
                }
            }
            if (solid.HasValue && !(g is Text)) Mesh(g, 1f, null, true);
            else One(g, alpha, null);
        }

        private void One(Graphic g, float alpha, Color? tint)
        {
            if (g is Text t) Write(t, alpha, tint);
            else Mesh(g, alpha, tint, false);
        }

        private void Mesh(Graphic g, float alpha, Color? tint, bool opaque)
        {
            var vh = new VertexHelper();
            g.Fill(vh);
            if (vh.T.Count == 0 || g.mainTexture is null || g.mainTexture.Picture == null) return;
            var tex = g.mainTexture;
            int n = vh.P.Count;
            var pos = new SKPoint[n];
            var uv = new SKPoint[n];
            var col = new SKColor[n];
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                pos[i] = new SKPoint(vh.P[i].x, vh.P[i].y);
                uv[i] = new SKPoint(vh.U[i].x * tex.width, (1f - vh.U[i].y) * tex.height);
                Color c = vh.C[i];
                if (opaque) c = Color.white;
                if (tint.HasValue) c = new Color(tint.Value.r, tint.Value.g, tint.Value.b, tint.Value.a * c.a);
                c.a *= alpha;
                Color32 k = c;
                any |= k.a > 0;
                col[i] = new SKColor(k.r, k.g, k.b, k.a);
            }
            if (!any) return;
            if (!_shaders.TryGetValue(tex.Picture, out var shader))
                _shaders[tex.Picture] = shader = tex.Picture.ToShader(tex.wrapMode == TextureWrapMode.Repeat && g is RawImage ? SKShaderTileMode.Repeat : SKShaderTileMode.Clamp,
                    tex.wrapMode == TextureWrapMode.Repeat && g is RawImage ? SKShaderTileMode.Repeat : SKShaderTileMode.Clamp);
            var idx = vh.T.Select(i => (ushort)i).ToArray();
            // Düz renkte bütün doku köşeleri aynı noktadadır; Skia böyle üçgeni çizmez, dokusuz boya
            bool plain = ReferenceEquals(tex, Texture2D.whiteTexture);
            using (var v = SKVertices.CreateCopy(SKVertexMode.Triangles, pos, plain ? null : uv, col, idx))
            using (var p = new SKPaint { Color = SKColors.White, Shader = plain ? null : shader, IsAntialias = true, FilterQuality = tex.filterMode == FilterMode.Point ? SKFilterQuality.None : SKFilterQuality.Medium })
                _c.DrawVertices(v, SKBlendMode.Modulate, p);
        }

        private void Write(Text t, float alpha, Color? tint)
        {
            if (string.IsNullOrEmpty(t.text)) return;
            var r = t.rectTransform.rect;
            bool wrap = t.horizontalOverflow == HorizontalWrapMode.Wrap;
            int size = t.fontSize;
            var f = t.Flow(wrap ? r.width : float.PositiveInfinity, size);
            if (t.resizeTextForBestFit)
                for (size = t.resizeTextMaxSize; size >= t.resizeTextMinSize; size--)
                {
                    f = t.Flow(wrap ? r.width : float.PositiveInfinity, size);
                    if (f.Height <= r.height + 0.5f && f.Width <= r.width + 0.5f) break;
                }
            var lines = f.Lines;
            if (t.verticalOverflow == VerticalWrapMode.Truncate)
            {
                float h = 0f;
                lines = lines.TakeWhile(l => (h += f.HeightOf(l)) <= r.height + 1f).ToList();
            }
            float total = lines.Sum(f.HeightOf);
            int row = (int)t.alignment / 3, colm = (int)t.alignment % 3;
            float y = row == 0 ? r.yMax : row == 1 ? r.y + r.height / 2f + total / 2f : r.y + total;
            foreach (var l in lines)
            {
                float x = colm == 0 ? r.x : colm == 1 ? r.x + (r.width - l.Width) / 2f : r.xMax - l.Width;
                float baseline = y - l.Size * (TextFlow.Ascent + 0.02f);
                foreach (var run in l.Runs)
                {
                    var c = run.Style.Tint ?? t.color;
                    if (run.Style.Tint.HasValue) c.a *= t.color.a;
                    if (tint.HasValue) c = new Color(tint.Value.r, tint.Value.g, tint.Value.b, tint.Value.a * c.a);
                    c.a *= alpha;
                    Color32 k = c;
                    using (var font = new SKFont(run.Face, run.Style.Size) { Subpixel = true, Edging = SKFontEdging.Antialias })
                    using (var p = new SKPaint { Color = new SKColor(k.r, k.g, k.b, k.a), IsAntialias = true })
                    {
                        int n = _c.Save();
                        _c.Translate(x + run.X, baseline);
                        _c.Scale(1f, -1f);
                        _c.DrawText(run.Text, 0f, 0f, font, p);
                        _c.RestoreToCount(n);
                    }
                }
                y -= f.HeightOf(l);
            }
        }
    }
}
