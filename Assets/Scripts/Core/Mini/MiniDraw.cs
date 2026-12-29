using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Mini oyun alanında bir nokta (y aşağı doğru artar).</summary>
    public struct MiniVec
    {
        public float X, Y;

        public MiniVec(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static float Dist(MiniVec a, MiniVec b) => Dist(a.X, a.Y, b.X, b.Y);

        public static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return MathF.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>Çizim köşesi: yer, dokudaki yer (v yukarıdan aşağı) ve renk (0xRRGGBBAA).</summary>
    public struct MiniVert
    {
        public float X, Y, U, V;
        public uint C;
    }

    /// <summary>Yazı yüzü: oyunun kalın yazısı, incesi; derginin çentikli başlığı ve eğik spotu.</summary>
    public enum MiniFace { Bold, Plain, Serif, SerifItalic }

    /// <summary>Çizim listesinin bir parçası: tek dokulu üçgenler ya da bir yazı.</summary>
    public sealed class MiniItem
    {
        /// <summary>Art altındaki çizim; boşsa düz renkli şekil.</summary>
        public string Art;
        public readonly List<MiniVert> Verts = new List<MiniVert>();
        public readonly List<int> Tris = new List<int>();

        /// <summary>Yazıysa metni (o zaman üçgen yoktur).</summary>
        public string Text;
        public float X, Y, Rot, Scale;
        public int Size;
        public uint Color;
        public int Align;      // -1 sol, 0 orta, 1 sağ
        public float Max;      // en fazla genişlik (0: sınırsız)
        public bool Shadow;
        public MiniFace Face;
        /// <summary>Yana esneme: 1'den küçükse yazı daralır (dönen sayfa).</summary>
        public float Wide = 1f;

        /// <summary>İçerik özeti: ekran, değişmeyen parçayı yeniden kurmaz.</summary>
        public int Hash;
    }

    /// <summary>
    /// Mini oyunların çizim defteri. Unity'den bağımsızdır: oyunlar her karede buraya çizer, ekran (Views/MiniStage)
    /// çıkan listeyi gösterir; testler ve önizleme aynı listeyi kullanır. Koordinatlar alanın ortasına göredir,
    /// y aşağı doğru artar, açılar saat yönündedir (radyan).
    /// </summary>
    public sealed class MiniDraw
    {
        public const float Tau = MathF.PI * 2f;
        private const float Feather = 1.3f; // kenar yumuşatma payı (ekran birimi)

        private struct State
        {
            public float A, B, C, D, E, F, Alpha;
        }

        public readonly List<MiniItem> Items = new List<MiniItem>();
        public int Count { get; private set; }

        private State _s;
        private readonly Stack<State> _stack = new Stack<State>();
        private readonly List<MiniVec> _pts = new List<MiniVec>();
        private uint[] _colors = new uint[256];

        /// <summary>Yeni kare.</summary>
        public void Begin()
        {
            Count = 0;
            _stack.Clear();
            _s = new State { A = 1f, D = 1f, Alpha = 1f };
        }

        /// <summary>Kare bitti: her parçanın özetini çıkarır.</summary>
        public void End()
        {
            for (int i = 0; i < Count; i++)
            {
                var it = Items[i];
                unchecked
                {
                    int h = 17;
                    if (it.Text != null)
                    {
                        h = h * 31 + it.Text.GetHashCode();
                        h = h * 31 + it.Size + it.Align * 7 + (it.Shadow ? 3 : 0) + (int)it.Face * 1009;
                        h = h * 31 + (int)it.Color + it.Max.GetHashCode();
                    }
                    else
                    {
                        var v = it.Verts;
                        h = h * 31 + v.Count;
                        for (int k = 0; k < v.Count; k++)
                        {
                            var q = v[k];
                            h = h * 31 + q.X.GetHashCode();
                            h = h * 31 + q.Y.GetHashCode();
                            h = h * 31 + (int)q.C;
                            h = h * 31 + q.U.GetHashCode() + q.V.GetHashCode() * 3;
                        }
                        h = h * 31 + it.Tris.Count;
                    }
                    it.Hash = h;
                }
            }
        }

        // ------------------------------------------------------------------
        //  Renk

        /// <summary>0xRRGGBB ve saydamlıktan renk.</summary>
        public static uint Rgb(int rgb, float a = 1f)
        {
            int v = (int)(a * 255f + 0.5f);
            return ((uint)rgb << 8) | (uint)(v < 0 ? 0 : v > 255 ? 255 : v);
        }

        public static uint Fade(uint c, float a)
        {
            float v = (c & 0xFF) * a;
            return (c & 0xFFFFFF00u) | (uint)(v < 0f ? 0f : v > 255f ? 255f : v + 0.5f);
        }

        // ------------------------------------------------------------------
        //  Dönüşüm

        public float Alpha
        {
            get => _s.Alpha;
            set => _s.Alpha = value;
        }

        public void Save() => _stack.Push(_s);

        public void Restore() => _s = _stack.Pop();

        public void Translate(float x, float y)
        {
            _s.E += _s.A * x + _s.C * y;
            _s.F += _s.B * x + _s.D * y;
        }

        public void Rotate(float r)
        {
            float c = MathF.Cos(r), s = MathF.Sin(r);
            float a = _s.A * c + _s.C * s, b = _s.B * c + _s.D * s;
            _s.C = _s.C * c - _s.A * s;
            _s.D = _s.D * c - _s.B * s;
            _s.A = a;
            _s.B = b;
        }

        public void Scale(float x, float y)
        {
            _s.A *= x;
            _s.B *= x;
            _s.C *= y;
            _s.D *= y;
        }

        private float ScaleNow => MathF.Sqrt(MathF.Abs(_s.A * _s.D - _s.B * _s.C));

        private float Soft => Feather / MathF.Max(0.05f, ScaleNow);

        // ------------------------------------------------------------------
        //  Liste

        private MiniItem Take()
        {
            if (Count == Items.Count) Items.Add(new MiniItem());
            var it = Items[Count++];
            it.Text = null;
            it.Verts.Clear();
            it.Tris.Clear();
            return it;
        }

        private MiniItem Mesh(string art)
        {
            if (Count > 0)
            {
                var last = Items[Count - 1];
                if (last.Text == null && last.Art == art && last.Verts.Count < 30000) return last;
            }
            var it = Take();
            it.Art = art;
            return it;
        }

        private int Vert(MiniItem it, float x, float y, float u, float v, uint c)
        {
            it.Verts.Add(new MiniVert
            {
                X = _s.A * x + _s.C * y + _s.E, Y = _s.B * x + _s.D * y + _s.F, U = u, V = v,
                C = _s.Alpha >= 0.999f ? c : Fade(c, MathF.Max(0f, _s.Alpha)),
            });
            return it.Verts.Count - 1;
        }

        private static void Tri(MiniItem it, int a, int b, int c)
        {
            it.Tris.Add(a);
            it.Tris.Add(b);
            it.Tris.Add(c);
        }

        private static void Quad(MiniItem it, int a, int b, int c, int d)
        {
            Tri(it, a, b, c);
            Tri(it, a, c, d);
        }

        // ------------------------------------------------------------------
        //  Resimler

        public const uint White = 0xFFFFFFFFu;

        /// <summary>Resim: (x,y) tutma noktası (ax, ay: 0-1) olacak şekilde, w x h boyunda.</summary>
        public void Img(string art, float x, float y, float w, float h, float rot = 0f, float alpha = 1f, float ax = 0.5f,
            float ay = 0.5f, float sx = 1f, float sy = 1f, uint tint = White)
        {
            if (alpha <= 0.003f) return;
            Save();
            Translate(x, y);
            if (rot != 0f) Rotate(rot);
            if (sx != 1f || sy != 1f) Scale(sx, sy);
            _s.Alpha *= alpha;
            Part(art, 0f, 0f, 1f, 1f, -w * ax, -h * ay, w, h, tint);
            Restore();
        }

        /// <summary>Resmin bir parçası (u,v: 0-1, yukarıdan aşağı) sol üst köşesi (x,y) olan kutuya.</summary>
        public void Part(string art, float u0, float v0, float u1, float v1, float x, float y, float w, float h, uint tint = White)
        {
            var it = Mesh(art);
            int a = Vert(it, x, y, u0, v0, tint), b = Vert(it, x + w, y, u1, v0, tint);
            int c = Vert(it, x + w, y + h, u1, v1, tint), d = Vert(it, x, y + h, u0, v1, tint);
            Quad(it, a, b, c, d);
        }

        /// <summary>Resmin yumuşak gölgesi: karartılmış kopyaları (dx, dy) kayık çizer. Resmin kendisini çizmez.</summary>
        public void Shadow(string art, float x, float y, float w, float h, float dx, float dy, float alpha, float rot = 0f,
            float ax = 0.5f, float ay = 0.5f, float sx = 1f, float sy = 1f)
        {
            for (int i = 0; i < 3; i++)
            {
                float k = 0.7f + 0.3f * i;
                Img(art, x + dx * k, y + dy * k, w, h, rot, alpha * 0.42f, ax, ay, sx, sy, 0x000000FFu);
            }
        }

        /// <summary>Izgara renkleri için ortak tampon: en az n eleman.</summary>
        public uint[] Colors(int n)
        {
            if (_colors.Length < n) _colors = new uint[n * 2];
            return _colors;
        }

        /// <summary>
        /// nx x ny parçaya bölünmüş resim (art boşsa düz renk); köşe renkleri tek tek verilir ((nx+1)*(ny+1), satır satır).
        /// Silinen leke, süpürülen toz ve yumuşak geçişler bununla çizilir. u0-u1: resmin yan yana gözlerinden biri.
        /// </summary>
        public void Grid(string art, float x, float y, float w, float h, int nx, int ny, uint[] colors, float u0 = 0f, float u1 = 1f)
        {
            var it = Mesh(art);
            int first = it.Verts.Count, row = nx + 1;
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                float u = (float)i / nx, v = (float)j / ny;
                Vert(it, x + w * u, y + h * v, u0 + (u1 - u0) * u, v, colors[j * row + i]);
            }
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * row + i;
                if (((colors[k] | colors[k + 1] | colors[k + row] | colors[k + row + 1]) & 0xFF) == 0) continue;
                Quad(it, first + k, first + k + 1, first + k + row + 1, first + k + row);
            }
        }

        /// <summary>Resmin halka biçimli parçası (ortası delik bezel gibi): (x,y) ortası, r0-r1 yarı genişliğe oranla.</summary>
        public void Hoop(string art, float x, float y, float w, float h, float r0, float r1, uint tint = White)
        {
            var it = Mesh(art);
            const int n = 56;
            int first = it.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                float ca = MathF.Cos(i * Tau / n) * 0.5f, sa = MathF.Sin(i * Tau / n) * 0.5f;
                Vert(it, x + ca * r0 * w, y + sa * r0 * h, 0.5f + ca * r0, 0.5f + sa * r0, tint);
                Vert(it, x + ca * r1 * w, y + sa * r1 * h, 0.5f + ca * r1, 0.5f + sa * r1, tint);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                Quad(it, a, a + 1, b + 1, b);
            }
        }

        /// <summary>Ortası (x,y)'de duran yuvarlak resmin a0-a1 dilimi (pasta dilimi gibi). half: resimde yüzün yarıçapı (0-0,5).</summary>
        public void Slice(string art, float x, float y, float r, float half, float a0, float a1, uint tint = White)
        {
            var it = Mesh(art);
            int n = Math.Max(3, (int)((a1 - a0) * 12f)), mid = Vert(it, x, y, 0.5f, 0.5f, tint), first = it.Verts.Count;
            for (int i = 0; i <= n; i++)
            {
                float a = a0 + (a1 - a0) * i / n, ca = MathF.Cos(a), sa = MathF.Sin(a);
                Vert(it, x + ca * r, y + sa * r, 0.5f + ca * half, 0.5f + sa * half, tint);
            }
            for (int i = 0; i < n; i++) Tri(it, mid, first + i, first + i + 1);
        }

        // ------------------------------------------------------------------
        //  Düz renkli şekiller

        /// <summary>Kenarı yumuşatılmamış dikdörtgen (sol üst köşesinden).</summary>
        public void Rect(float x, float y, float w, float h, uint c) => Rect(x, y, w, h, c, c);

        /// <summary>Yukarıdan aşağı renk geçişli dikdörtgen.</summary>
        public void Rect(float x, float y, float w, float h, uint top, uint bottom)
        {
            var it = Mesh(null);
            Quad(it, Vert(it, x, y, 0.5f, 0.5f, top), Vert(it, x + w, y, 0.5f, 0.5f, top), Vert(it, x + w, y + h, 0.5f, 0.5f, bottom),
                Vert(it, x, y + h, 0.5f, 0.5f, bottom));
        }

        /// <summary>Yuvarlak köşeli kutu (sol üst köşesinden).</summary>
        public void Box(float x, float y, float w, float h, float r, uint c)
        {
            if (w <= 0f || h <= 0f) return;
            RoundPath(x, y, w, h, r);
            Convex(c);
        }

        public void BoxLine(float x, float y, float w, float h, float r, float width, uint c)
        {
            RoundPath(x, y, w, h, r);
            Stroke(_pts, true, width, c);
        }

        private void RoundPath(float x, float y, float w, float h, float r)
        {
            r = MathF.Min(r, MathF.Min(w, h) / 2f);
            _pts.Clear();
            int n = Math.Max(2, Math.Min(10, (int)(MathF.Sqrt(r * ScaleNow) * 1.1f) + 1));
            for (int q = 0; q < 4; q++)
            {
                float cx = q == 0 || q == 3 ? x + w - r : x + r, cy = q < 2 ? y + h - r : y + r;
                for (int i = 0; i <= n; i++)
                {
                    float a = (q + (float)i / n) * MathF.PI / 2f;
                    _pts.Add(new MiniVec(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r));
                }
            }
        }

        private static int Segments(float r) => Math.Max(8, Math.Min(120, (int)(MathF.Sqrt(r) * 2.4f + r * 0.1f) + 4));

        public void Disc(float x, float y, float r, uint c)
        {
            if (r <= 0f) return;
            _pts.Clear();
            int n = Segments(r * ScaleNow);
            for (int i = 0; i < n; i++) _pts.Add(new MiniVec(x + MathF.Cos(i * Tau / n) * r, y + MathF.Sin(i * Tau / n) * r));
            Convex(c);
        }

        /// <summary>Dışbükey çokgen.</summary>
        public void Poly(uint c, params float[] xy)
        {
            _pts.Clear();
            for (int i = 0; i + 1 < xy.Length; i += 2) _pts.Add(new MiniVec(xy[i], xy[i + 1]));
            Convex(c);
        }

        /// <summary>_pts'deki dışbükey yolu doldurur; kenarı bir piksel kadar yumuşar.</summary>
        private void Convex(uint c)
        {
            int n = _pts.Count;
            float area = 0f, cx = 0f, cy = 0f;
            for (int i = 0; i < n; i++)
            {
                var a = _pts[i];
                var b = _pts[(i + 1) % n];
                area += a.X * b.Y - b.X * a.Y;
                cx += a.X;
                cy += a.Y;
            }
            cx /= n;
            cy /= n;
            float sign = area >= 0f ? 1f : -1f, f = Soft * 0.5f;
            var it = Mesh(null);
            uint clear = c & 0xFFFFFF00u;
            int mid = Vert(it, cx, cy, 0.5f, 0.5f, c), first = it.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                var p = _pts[(i + n - 1) % n];
                var q = _pts[i];
                var r = _pts[(i + 1) % n];
                Normal(p, q, r, sign, out float nx, out float ny);
                Vert(it, q.X - nx * f, q.Y - ny * f, 0.5f, 0.5f, c);
                Vert(it, q.X + nx * f, q.Y + ny * f, 0.5f, 0.5f, clear);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                Tri(it, mid, a, b);
                Quad(it, a, a + 1, b + 1, b);
            }
        }

        /// <summary>q köşesinde dışarı bakan (köşe payı düzeltilmiş) dikme.</summary>
        private static void Normal(MiniVec p, MiniVec q, MiniVec r, float sign, out float nx, out float ny)
        {
            float ax = q.Y - p.Y, ay = p.X - q.X, bx = r.Y - q.Y, by = q.X - r.X;
            float al = MathF.Sqrt(ax * ax + ay * ay), bl = MathF.Sqrt(bx * bx + by * by);
            if (al < 0.0001f) { ax = bx; ay = by; al = bl; }
            if (bl < 0.0001f) { bx = ax; by = ay; bl = al; }
            if (al < 0.0001f) { nx = 0f; ny = 0f; return; }
            ax /= al; ay /= al; bx /= bl; by /= bl;
            nx = ax + bx;
            ny = ay + by;
            float l = MathF.Sqrt(nx * nx + ny * ny);
            if (l < 0.3f) { nx = ax * sign; ny = ay * sign; return; }
            nx /= l;
            ny /= l;
            float k = sign / MathF.Max(0.4f, nx * ax + ny * ay);
            nx *= k;
            ny *= k;
        }

        /// <summary>Ortası dolu, r0'dan r1'e doğru sönen ışık.</summary>
        public void Glow(float x, float y, float r0, float r1, uint c)
        {
            var it = Mesh(null);
            uint clear = c & 0xFFFFFF00u;
            int n = Math.Max(16, Segments(r1 * ScaleNow));
            int mid = Vert(it, x, y, 0.5f, 0.5f, c), first = it.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                float ca = MathF.Cos(i * Tau / n), sa = MathF.Sin(i * Tau / n);
                Vert(it, x + ca * r0, y + sa * r0, 0.5f, 0.5f, c);
                Vert(it, x + ca * r1, y + sa * r1, 0.5f, 0.5f, clear);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                if (r0 > 0f) Tri(it, mid, a, b);
                Quad(it, a, a + 1, b + 1, b);
            }
        }

        /// <summary>Merkezden dışa halkalar: radii her yöndeki yarıçap, fr halkaların oranı, colors halka halka renkler.</summary>
        public void Radial(float x, float y, float scale, float[] radii, float[] fr, uint[] colors)
        {
            var it = Mesh(null);
            int n = radii.Length, first = it.Verts.Count;
            for (int k = 0; k < fr.Length; k++)
            for (int i = 0; i < n; i++)
            {
                float a = i * Tau / n, r = radii[i] * scale * fr[k];
                Vert(it, x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, 0.5f, 0.5f, colors[k * n + i]);
            }
            for (int k = 0; k + 1 < fr.Length; k++)
            for (int i = 0; i < n; i++)
            {
                int a = first + k * n + i, b = first + k * n + (i + 1) % n;
                Quad(it, a, a + n, b + n, b);
            }
        }

        // ------------------------------------------------------------------
        //  Çizgiler

        /// <summary>Yumuşak kenarlı çizgi (keskin köşesi olmayan yollar için).</summary>
        public void Stroke(List<MiniVec> pts, bool closed, float width, uint c, bool round = false)
        {
            int n = pts.Count;
            if (n < 2) return;
            float f = Soft * 0.5f, inner = MathF.Max(0f, width / 2f - f), outer = width / 2f + f;
            var it = Mesh(null);
            uint clear = c & 0xFFFFFF00u;
            int first = it.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                var q = pts[i];
                var p = i > 0 ? pts[i - 1] : closed ? pts[n - 1] : q;
                var r = i < n - 1 ? pts[i + 1] : closed ? pts[0] : q;
                Normal(p, q, r, 1f, out float nx, out float ny);
                Vert(it, q.X - nx * outer, q.Y - ny * outer, 0.5f, 0.5f, clear);
                Vert(it, q.X - nx * inner, q.Y - ny * inner, 0.5f, 0.5f, c);
                Vert(it, q.X + nx * inner, q.Y + ny * inner, 0.5f, 0.5f, c);
                Vert(it, q.X + nx * outer, q.Y + ny * outer, 0.5f, 0.5f, clear);
            }
            int m = closed ? n : n - 1;
            for (int i = 0; i < m; i++)
            {
                int a = first + i * 4, b = first + (i + 1) % n * 4;
                for (int k = 0; k < 3; k++) Quad(it, a + k, a + k + 1, b + k + 1, b + k);
            }
            if (!round || closed) return;
            Cap(it, pts[0], pts[1], inner, outer, c, clear);
            Cap(it, pts[n - 1], pts[n - 2], inner, outer, c, clear);
        }

        private void Cap(MiniItem it, MiniVec at, MiniVec from, float inner, float outer, uint c, uint clear)
        {
            float a0 = MathF.Atan2(at.Y - from.Y, at.X - from.X) - MathF.PI / 2f;
            int n = Math.Max(4, Segments(outer * ScaleNow) / 2), mid = Vert(it, at.X, at.Y, 0.5f, 0.5f, c), first = it.Verts.Count;
            for (int i = 0; i <= n; i++)
            {
                float a = a0 + MathF.PI * i / n, ca = MathF.Cos(a), sa = MathF.Sin(a);
                Vert(it, at.X + ca * inner, at.Y + sa * inner, 0.5f, 0.5f, c);
                Vert(it, at.X + ca * outer, at.Y + sa * outer, 0.5f, 0.5f, clear);
            }
            for (int i = 0; i < n; i++)
            {
                int k = first + i * 2;
                Tri(it, mid, k, k + 2);
                Quad(it, k, k + 1, k + 3, k + 2);
            }
        }

        /// <summary>Köşeli kısa çizgi (onay işareti, ok ucu): uçları ve köşeleri yuvarlak.</summary>
        public void Zig(float width, uint c, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2)
            {
                _line.Clear();
                _line.Add(new MiniVec(xy[i], xy[i + 1]));
                _line.Add(new MiniVec(xy[i + 2], xy[i + 3]));
                Stroke(_line, false, width, c, true);
            }
        }

        private readonly List<MiniVec> _line = new List<MiniVec>();

        public void Arc(float x, float y, float r, float width, float a0, float a1, uint c, bool round = false)
        {
            if (a1 - a0 < 0.0005f) return;
            int n = Math.Max(2, (int)(Segments(r * ScaleNow) * 1.3f * (a1 - a0) / Tau) + 1);
            _line.Clear();
            for (int i = 0; i <= n; i++)
            {
                float a = a0 + (a1 - a0) * i / n;
                _line.Add(new MiniVec(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r));
            }
            Stroke(_line, false, width, c, round);
        }

        public void Ring(float x, float y, float rx, float ry, float width, uint c)
        {
            int n = Segments(MathF.Max(rx, ry) * ScaleNow) + 8;
            _line.Clear();
            for (int i = 0; i < n; i++) _line.Add(new MiniVec(x + MathF.Cos(i * Tau / n) * rx, y + MathF.Sin(i * Tau / n) * ry));
            Stroke(_line, true, width, c);
        }

        /// <summary>Sekiz köşeli parıltı yıldızı.</summary>
        public void Star(float x, float y, float r, uint c)
        {
            var it = Mesh(null);
            int mid = Vert(it, x, y, 0.5f, 0.5f, c), first = it.Verts.Count;
            for (int i = 0; i < 8; i++)
            {
                float q = i % 2 == 0 ? r : r * 0.2f;
                Vert(it, x + MathF.Cos(i * Tau / 8f) * q, y + MathF.Sin(i * Tau / 8f) * q, 0.5f, 0.5f, c);
            }
            for (int i = 0; i < 8; i++) Tri(it, mid, first + i, first + (i + 1) % 8);
        }

        // ------------------------------------------------------------------
        //  Yazı

        /// <summary>Tek satır yazı; y yazının ortası. align: -1 sol, 0 orta, 1 sağ. max: sığmazsa küçülür.</summary>
        public void Text(string s, float x, float y, int size, uint c, int align = 0, bool shadow = true, float max = 0f,
            MiniFace face = MiniFace.Bold)
        {
            if (string.IsNullOrEmpty(s) || _s.Alpha <= 0.01f) return;
            var it = Take();
            it.Art = null;
            it.Text = s;
            it.X = _s.A * x + _s.C * y + _s.E;
            it.Y = _s.B * x + _s.D * y + _s.F;
            it.Rot = MathF.Atan2(_s.B, _s.A);
            it.Scale = ScaleNow;
            it.Wide = it.Scale > 0.0001f ? MathF.Sqrt(_s.A * _s.A + _s.B * _s.B) / it.Scale : 1f;
            it.Size = size;
            it.Color = _s.Alpha >= 0.999f ? c : Fade(c, _s.Alpha);
            it.Align = align;
            it.Max = max;
            it.Shadow = shadow;
            it.Face = face;
        }
    }
}
