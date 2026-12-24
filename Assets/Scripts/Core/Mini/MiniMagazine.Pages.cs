using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Derginin sayfaları. Koordinatlar sayfanın sol üst köşesinden: genişlik 900, yükseklik _h (ekrana göre 920-1290).
    public sealed partial class MiniMagazine
    {
        private const int Ink = 0x23201C, Grey = 0x7C7468, Paper = 0xFBF7EE, Pen = 0xD02B2B;
        private const float Margin = 54f;

        /// <summary>Saatgram fotoğraflarında saatin yeri (Views/PostPhoto ile aynı): merkez, genişlik, açı (derece), kol yüksekliği.</summary>
        private static readonly Dictionary<string, float[]> Spots = new Dictionary<string, float[]>
        {
            { "vitrin", new[] { 500f, 405f, 220f, 0f, 0f } },
            { "bilek", new[] { 600f, 400f, 200f, 0f, 210f } },
            { "takim", new[] { 600f, 400f, 200f, 0f, 210f } },
            { "direksiyon", new[] { 560f, 470f, 190f, 0f, 200f } },
            { "zirve", new[] { 600f, 470f, 190f, 0f, 200f } },
            { "dalis", new[] { 560f, 420f, 200f, 0f, 210f } },
            { "bogaz", new[] { 520f, 560f, 190f, -14f, 0f } },
            { "kumsal", new[] { 470f, 470f, 210f, 18f, 0f } },
            { "cay", new[] { 640f, 440f, 210f, -10f, 0f } },
            { "kahve", new[] { 420f, 440f, 210f, 12f, 0f } },
            { "serim", new[] { 500f, 385f, 230f, 0f, 0f } },
            { "makro", new[] { 500f, 375f, 330f, -8f, 0f } },
            { "kutu", new[] { 400f, 475f, 170f, 0f, 0f } },
            { "yagmur", new[] { 540f, 560f, 200f, -8f, 0f } },
            { "tezgah", new[] { 520f, 400f, 220f, 6f, 0f } },
        };

        private bool _live;

        private void DrawPage(int index, bool live)
        {
            var page = _pages[index];
            _live = live;
            if (page.Kind != MagazinePageKind.Cover) D.Rect(0f, 0f, PageW, _h, C(Paper));
            switch (page.Kind)
            {
                case MagazinePageKind.Cover: Cover(); break;
                case MagazinePageKind.Contents: Contents(); break;
                case MagazinePageKind.Guide: Guide(); break;
                case MagazinePageKind.Shop: Shop(); break;
                case MagazinePageKind.Slip: SlipPage(); break;
                case MagazinePageKind.More: More(page); break;
                default:
                    switch (Magazine.Style(page.Brand).Layout)
                    {
                        case MagazineLayout.Column: ColumnPage(page); break;
                        case MagazineLayout.Poster: PosterPage(page); break;
                        default: PhotoPage(page); break;
                    }
                    break;
            }
            if (index > 0)
            {
                Footer(index);
                Side(0f, 0f, Edge, _h, C(Black, 0.26f), C(Black, 0f)); // sırt
            }
            else Side(0f, 0f, 26f, _h, C(Black, 0.3f), C(Black, 0f));
            if (live && index + 1 < _pages.Count) Corner();
        }

        /// <summary>Sağ alt köşe: kıvrılıp sayfanın çevrildiğini belli eder.</summary>
        private void Corner()
        {
            float s = 54f;
            if (!_touched)
            {
                float t = Clock % 2.6f;
                if (t < 1f) s += 46f * MathF.Sin(t * MathF.PI);
            }
            D.Poly(C(0xE4DCCB), PageW, _h - s, PageW, _h, PageW - s, _h);
            D.Poly(C(Black, 0.16f), PageW - s - 9f, _h, PageW, _h - s - 9f, PageW - s * 0.86f, _h - s * 0.86f);
            D.Poly(C(0xFFFDF7), PageW - s, _h, PageW, _h - s, PageW - s * 0.92f, _h - s * 0.92f);
        }

        private void Footer(int index)
        {
            float y = _h - 32f;
            D.Text(Magazine.Title, Margin + 14f, y, 24, C(Ink, 0.75f), -1, false, 0f, MiniFace.Serif);
            D.Text(Calendar.MonthNames[_month], Margin + 122f, y, 21, C(Grey), -1, false, 0f, MiniFace.Plain);
            D.Text((index + 1).ToString(), PageW - 92f, y, 28, C(Ink, 0.8f), 1, false, 0f, MiniFace.Serif);
        }

        // ------------------------------------------------------------------
        //  Yazı ve saat parçaları

        private void Serif(string s, float x, float y, int size, uint c, int align = 0, float max = 0f) => D.Text(s, x, y, size, c, align, false, max, MiniFace.Serif);

        private void Italic(string s, float x, float y, int size, uint c, int align = 0, float max = 0f) => D.Text(s, x, y, size, c, align, false, max, MiniFace.SerifItalic);

        private void Bold(string s, float x, float y, int size, uint c, int align = 0, float max = 0f) => D.Text(s, x, y, size, c, align, false, max);

        private void Body(string s, float x, float y, int size, uint c, int align = 0, float max = 0f) => D.Text(s, x, y, size, c, align, false, max, MiniFace.Plain);

        /// <summary>Alt alta satırlar; sonraki satırın yerini döndürür.</summary>
        private float Para(string text, float x, float y, int size, int chars, uint c, MiniFace face = MiniFace.Plain, int align = -1, float leading = 1.3f)
        {
            foreach (string line in Wrap(text, chars))
            {
                D.Text(line, x, y, size, c, align, false, 0f, face);
                y += size * leading;
            }
            return y;
        }

        private void Touch(float x, float y, float w, float h, WatchModel m)
        {
            if (_live) _zones.Add(new Zone { X = x, Y = y, W = w, H = h, Model = m, Page = -1 });
        }

        private void Jump(float x, float y, float w, float h, int page)
        {
            if (_live) _zones.Add(new Zone { X = x, Y = y, W = w, H = h, Page = page });
        }

        /// <summary>Kalemle atılmış halka: iki tur, uçları tam kapanmaz.</summary>
        private void Circle(float x, float y, float rx, float ry)
        {
            float t = _live ? Clamp01(_pen / 0.42f) : 1f;
            const int n = 46;
            int last = (int)(n * Smooth(t));
            _ring.Clear();
            for (int i = 0; i <= last; i++)
            {
                float u = (float)i / n, a = -2.2f + u * Tau * 1.16f, r = 1f + 0.05f * MathF.Sin(u * 9f) + 0.06f * u;
                _ring.Add(new MiniVec(x + MathF.Cos(a) * rx * r, y + MathF.Sin(a) * ry * r));
            }
            if (_ring.Count > 1) D.Stroke(_ring, false, 8f, C(Pen, 0.9f), true);
        }

        private readonly List<MiniVec> _ring = new List<MiniVec>();

        /// <summary>Fiyat; kapalı modelde kilit ve soluk piyasa değeri.</summary>
        private void PriceTag(Entry e, float x, float y, int size, int color, bool onDark = false, int align = 0)
        {
            string text = Money.Format(e.Open ? e.Price : e.Market);
            float w = text.Length * size * 0.56f + size * (e.Open ? 1.1f : 2.1f), h = size * 1.55f;
            float cx = align < 0 ? x + w / 2f : align > 0 ? x - w / 2f : x;
            if (e.Open)
            {
                D.Box(cx - w / 2f, y - h / 2f, w, h, h * 0.24f, C(color));
                Bold(text, cx, y, size, C(White), 0, w - 12f);
                return;
            }
            D.Box(cx - w / 2f, y - h / 2f, w, h, h * 0.24f, onDark ? C(White, 0.16f) : C(0xE9E2D3));
            Lock(cx - w / 2f + size * 0.85f, y - size * 0.18f, size / 40f, onDark ? 0xF3E6C4 : 0x8A8071);
            Bold(text, cx + size * 0.55f, y, size, onDark ? C(0xF3E6C4) : C(Grey), 0, w - size * 1.6f);
        }

        /// <summary>Sipariş damgası: yeni verildiyse yukarıdan iner.</summary>
        private void OrderStamp(Entry e, float x, float y, float s)
        {
            if (e.Order == 0) return;
            float t = _live && _stamped == e.Watch.Model.Id ? Clamp01(_stamp / 0.22f) : 1f;
            if (t <= 0f) return;
            string text = e.Order == 2 ? "GELDİ" : "YOLDA";
            uint c = C(e.Order == 2 ? 0x2E8B4E : 0xC2282E, 0.92f);
            D.Save();
            D.Translate(x, y);
            D.Rotate(-0.24f);
            float z = s * (2.3f - 1.3f * t * t);
            D.Scale(z, z);
            D.Alpha *= t;
            D.Box(-92f, -34f, 184f, 68f, 10f, C(Paper, 0.86f));
            D.BoxLine(-90f, -32f, 180f, 64f, 9f, 6f, c);
            Bold(text, 0f, 0f, 44, c);
            D.Restore();
        }

        /// <summary>Sayfadaki bir model: saat, adı, künyesi ve fiyatı. (cx) orta, (y) üst kenar.</summary>
        private void Item(WatchModel m, float cx, float y, float w, float h, int color, bool disc = true)
        {
            var e = _entries[m.Id];
            float text = 112f, room = h - text, ww = MathF.Min(w * 0.72f, room / 1.42f), cy = y + room / 2f;
            Touch(cx - w / 2f, y, w, h, m);
            if (disc) D.Disc(cx, cy, MathF.Min(w * 0.44f, room * 0.4f), C(Mix(color, Paper, 0.8f)));
            Watch(e, cx, cy, ww, 0f);
            if (Selected == m) Circle(cx, cy, MathF.Min(ww * 0.62f, w * 0.47f), ww * 0.62f);
            OrderStamp(e, cx, cy + ww * 0.3f, Clamp(ww / 230f, 0.7f, 1.2f));
            Bold(m.Name, cx, y + room + 18f, 27, C(Ink), 0, w - 10f);
            Body(Magazine.Spec(m), cx, y + room + 47f, 21, C(Grey), 0, w - 10f);
            PriceTag(e, cx, y + room + 84f, 26, color);
        }

        /// <summary>Yan yana diziliş: saat bir yanda, iri yazısı öbür yanda.</summary>
        private void Beside(WatchModel m, float x, float y, float w, float h, int color, bool watchLeft)
        {
            var e = _entries[m.Id];
            float ww = MathF.Min(w * 0.4f, h * 0.9f / 1.4f), side = MathF.Max(ww * 1.36f, w * 0.36f), cy = y + h / 2f;
            float cx = watchLeft ? x + side / 2f + 8f : x + w - side / 2f - 8f, tx = watchLeft ? x + side + 30f : x + 26f, tw = w - side - 56f;
            Touch(x, y, w, h, m);
            D.Disc(cx, cy, ww * 0.56f, C(Mix(color, Paper, 0.72f)));
            Watch(e, cx, cy, ww, 0f);
            if (Selected == m) Circle(cx, cy, ww * 0.6f, ww * 0.62f);
            OrderStamp(e, cx, cy + ww * 0.3f, Clamp(ww / 230f, 0.7f, 1.3f));
            float k = Clamp(w / 700f, 0.72f, 1.1f);
            string[] name = Wrap(m.Name, (int)(tw / (23f * k)));
            float ny = cy - (20f + name.Length * 25f) * k;
            foreach (string line in name)
            {
                Serif(line, tx, ny, (int)(48f * k), C(Ink), -1, tw);
                ny += 54f * k;
            }
            Body(Magazine.Spec(m), tx, ny, (int)(28f * k), C(Grey), -1, tw);
            PriceTag(e, tx, ny + 56f * k, (int)(33f * k), color, false, -1);
        }

        private void Watch(Entry e, float x, float y, float w, float rot)
        {
            e.Watch.Shade(D, x + w * 0.05f, y + w * 0.05f, w, rot, C(Black), 0.22f);
            e.Watch.Full(D, x, y, w, rot);
        }

        /// <summary>Fotoğraf: Saatgram sahnesi, içinde saat. zoom ile saate yaklaşılır.</summary>
        private void Photo(string art, WatchModel m, float x, float y, float w, float h, float zoom, float aim = 0.54f)
        {
            var e = _entries[m.Id];
            float[] s;
            if (!Spots.TryGetValue(art, out s)) s = Spots[art = "vitrin"];
            float k = MathF.Max(w / 1000f, h / 750f) * zoom, vw = w / k, vh = h / k;
            float sx = Clamp(s[0] - vw * 0.5f, 0f, 1000f - vw), sy = Clamp(s[1] - vh * aim, 0f, 750f - vh);
            D.Part("Saatgram/" + art, sx / 1000f, sy / 750f, (sx + vw) / 1000f, (sy + vh) / 750f, x, y, w, h);
            float cx = x + (s[0] - sx) * k, cy = y + (s[1] - sy) * k, ww = s[2] * k;
            if (s[4] > 0f)
            {
                // Bilekteki saat: kayışın kolun dışında kalan kısmı görünmez
                float hh = ww * 1.4f, arm = s[4] * k, v = 0.5f - arm / hh * 0.5f;
                D.Part("Watches/" + m.Id, 0f, v, 1f, 1f - v, cx - ww / 2f, cy - arm / 2f, ww, arm, art == "dalis" ? 0xC7E6FFFFu : 0xFFFFFFFFu);
            }
            else Watch(e, cx, cy, ww, -s[3] / 360f * Tau);
            Touch(cx - ww * 0.75f, cy - ww * 0.8f, ww * 1.5f, ww * 1.6f, m);
            if (Selected == m) Circle(cx, cy, ww * 0.6f, ww * 0.62f);
            OrderStamp(e, cx, cy + ww * 0.34f, Clamp(ww / 230f, 0.9f, 1.3f));
        }

        /// <summary>Fotoğrafın köşesindeki künye: ad, tür, fiyat.</summary>
        private void Caption(WatchModel m, float x, float y, float w, int color)
        {
            var e = _entries[m.Id];
            Touch(x, y, w, 112f, m);
            D.Rect(x, y, w, 112f, C(Paper));
            D.Rect(x, y, 8f, 112f, C(color));
            Bold(m.Name, x + 28f, y + 32f, 32, C(Ink), -1, w - 44f);
            Body(Magazine.Spec(m), x + 28f, y + 74f, 23, C(Grey), -1, w - 250f);
            PriceTag(e, x + w - 16f, y + 76f, 27, color, false, 1);
        }

        // ------------------------------------------------------------------
        //  Kapak ve içindekiler

        private static readonly int[] Covers = { 0xB8372B, 0x21406B, 0xD99A25, 0x5E2B57, 0x23707A, 0xC55A2B, 0x2F3440 };

        private void Cover()
        {
            int color = Covers[_issue % Covers.Length];
            bool light = color == 0xD99A25;
            D.Rect(0f, 0f, PageW, _h, C(Mul(color, 1.12f)), C(Mul(color, 0.72f)));
            float cy = _h * 0.56f, ww = MathF.Min(600f, (_h - 270f) / 1.4f);
            for (int i = 0; i < 24; i += 2) // ışın deseni
            {
                float a = i * Tau / 24f + 0.06f, b = a + Tau / 24f, r = 640f;
                float x0 = PageW / 2f + MathF.Cos(a) * ww * 0.36f, y0 = cy + MathF.Sin(a) * ww * 0.36f;
                float ax = Clamp(PageW / 2f + MathF.Cos(a) * r, 0f, PageW), ay = Clamp(cy + MathF.Sin(a) * r, 0f, _h);
                float bx = Clamp(PageW / 2f + MathF.Cos(b) * r, 0f, PageW), by = Clamp(cy + MathF.Sin(b) * r, 0f, _h);
                D.Poly(C(White, 0.05f), x0, y0, ax, ay, bx, by);
            }
            D.Glow(PageW / 2f, cy, ww * 0.2f, ww * 0.95f, C(0xFFF3D0, 0.42f));
            // Logo saatin arkasında kalır
            Serif(Magazine.Title, PageW / 2f, 162f, 226, C(0xFFFBEF), 0, PageW - 90f);
            Bold("SAYI " + _issue, 48f, 30f, 23, C(0xFFFBEF, 0.9f), -1);
            Bold("YETKİLİ BAYİNİN SAAT DERGİSİ", PageW / 2f, 30f, 23, C(0xFFFBEF, 0.9f));
            Bold(Shout(Calendar.MonthNames[_month]), PageW - 48f, 30f, 23, C(0xFFFBEF, 0.9f), 1);
            Entry star;
            if (_entries.TryGetValue(_star.Id, out star)) Watch(star, PageW / 2f, cy, ww, 0.05f);

            int accent = light ? 0x3A2410 : 0xFFD766;
            float ty = _h * 0.285f, by2 = _h - 252f;
            CoverLine(48f, ty, -1, "AYIN SAATİ", _star.Brand, _star.Name, accent, PageOf(_star));
            CoverLine(PageW - 48f, ty, 1, "USTANIN KÖŞESİ", "Sahteyi", "3 adımda yakala", accent, PageOf(MagazinePageKind.Guide));
            CoverLine(48f, by2, -1, "BU SAYININ DÜKKÂNI", _shop, Districts.Get(_district)?.Name ?? "", accent, PageOf(MagazinePageKind.Shop));
            CoverLine(PageW - 48f, by2, 1, "SANA AÇIK", _openCount + " model", _openCount == 0 ? "sat, sayfan açılsın" : "sipariş ver, gelsin", accent, PageOf(MagazinePageKind.Contents));

            // Barkod
            float x = 48f, y = _h - 92f;
            D.Rect(x, y, 168f, 62f, C(White));
            var rnd = 7 + _issue;
            for (float q = x + 12f; q < x + 154f;)
            {
                rnd = (rnd * 73 + 41) % 97;
                float bw = 2f + rnd % 4 * 1.6f;
                D.Rect(q, y + 7f, bw, 48f, C(0x15130F));
                q += bw + 3f + rnd % 3 * 1.5f;
            }
            Italic("Bayiye bedava, meraklısına da.", x + 188f, y + 32f, 29, C(0xFFFBEF, 0.92f), -1);
        }

        private void CoverLine(float x, float y, int align, string kicker, string big, string small, int accent, int page)
        {
            const float w = 268f;
            Bold(kicker, x, y, 23, C(accent), align, w);
            Serif(big, x, y + 44f, 50, C(0xFFFBEF), align, w);
            Italic(small, x, y + 92f, 32, C(0xFFFBEF), align, w);
            Jump(align < 0 ? x - 20f : x - w - 10f, y - 26f, w + 30f, 150f, page);
        }

        private void Contents()
        {
            Serif("İçindekiler", Margin, 84f, 84, C(Ink), -1);
            Italic("Sattığın model sana açılır.", PageW - Margin, 102f, 28, C(Pen), 1, 320f);
            D.Rect(Margin, 142f, PageW - Margin * 2f, 4f, C(Ink));
            float cw = (PageW - Margin * 2f - 44f) / 2f, right = Margin + cw + 44f, y0 = 170f;
            // Sütunda en çok satır solda: 11 marka + 2 başlık
            float row = Clamp((_h - y0 - 96f) / 14.4f, 48f, 68f), y = y0;
            y = Group("EKONOMİK", WatchTier.Ekonomik, Margin, y, cw, row);
            Group("ORTA SEGMENT", WatchTier.OrtaSegment, Margin, y + row * 0.35f, cw, row);
            y = Group("PREMİUM", WatchTier.Premium, right, y0, cw, row);
            y = Group("LÜKS", WatchTier.Luks, right, y + row * 0.35f, cw, row) + row * 0.35f;
            Heading("BU SAYIDA", 0xD9503F, right, y, cw, row);
            y += row;
            Line(PageOf(MagazinePageKind.Guide), "Sahteyi yakala", "", 0, right, y, cw, row);
            Line(PageOf(MagazinePageKind.Shop), _shop, "", 0, right, y + row, cw, row);
            Line(PageOf(MagazinePageKind.Slip), "Sipariş fişi", _slips.Count > 0 ? _slips.Count.ToString() : "", 0x2E6DB5, right, y + row * 2f, cw, row);
        }

        private void Heading(string text, int color, float x, float y, float w, float row)
        {
            D.Box(x, y + 4f, w, row - 12f, 8f, C(color));
            Bold(text, x + 18f, y + row / 2f - 2f, 25, C(color == (int)Catalog.TierColor(WatchTier.Luks) ? 0x3A2410 : 0xFFFFFF), -1);
        }

        private float Group(string title, WatchTier section, float x, float y, float w, float row)
        {
            Heading(title, (int)Catalog.TierColor(section), x, y, w, row);
            y += row;
            for (int i = 0; i < _pages.Count; i++)
            {
                var p = _pages[i];
                if (p.Kind != MagazinePageKind.Brand || p.Section != section) continue;
                int open = 0, total = 0;
                foreach (var q in _pages)
                    if (q.Brand == p.Brand)
                        foreach (var m in q.Models)
                        {
                            total++;
                            if (_entries[m.Id].Open) open++;
                        }
                Line(i, p.Brand, open + " / " + total, open > 0 ? 0x2E8B4E : 0, x, y, w, row);
                y += row;
            }
            return y;
        }

        private void Line(int page, string name, string right, int color, float x, float y, float w, float row)
        {
            float cy = y + row / 2f;
            Serif((page + 1).ToString(), x + 44f, cy, 32, C(Pen), 1);
            Bold(name, x + 64f, cy, 30, C(Ink), -1, w - 170f);
            if (right.Length > 0)
            {
                if (color != 0)
                {
                    float bw = right.Length * 14f + 22f;
                    D.Box(x + w - bw, cy - 18f, bw, 36f, 18f, C(color));
                    Bold(right, x + w - bw / 2f, cy, 23, C(White));
                }
                else Body(right, x + w - 8f, cy, 23, C(Grey), 1);
            }
            D.Rect(x, y + row - 2f, w, 2f, C(Ink, 0.1f));
            Jump(x, y, w, row, page);
        }

        // ------------------------------------------------------------------
        //  Marka sayfaları

        private static string Shout(string s) => Crafting.UpperTr(s);

        /// <summary>Üstte boydan boya fotoğraf ve marka adı, altta modeller yan yana.</summary>
        private void PhotoPage(MagazinePage p)
        {
            var b = Magazine.Style(p.Brand);
            float ph = _h * (p.Models.Count > 1 ? 0.57f : 0.72f);
            // Saat, sözle künyenin tam ortasına gelsin; kısa sayfada biraz küçülür
            Photo(b.Photo, p.Models[0], 0f, 0f, PageW, ph, Clamp(ph / 560f, 1.04f, 1.32f), (ph + 130f) / 2f / ph);
            D.Rect(0f, ph, PageW, _h - ph, C(Paper)); // fotoğraftan taşan kayış görünmesin
            D.Rect(0f, 0f, PageW, 330f, C(Black, 0.78f), C(Black, 0f));
            D.Text(Shout(p.Brand), Margin, 86f, 116, C(0xFFFBEF), -1, true, PageW - Margin * 2f, MiniFace.Serif);
            D.Text(b.Slogan, Margin + 4f, 168f, 38, C(0xFFFBEF), -1, true, PageW - Margin * 2f, MiniFace.SerifItalic);
            Caption(p.Models[0], Margin, ph - 76f, 560f, b.Color);
            Row(p.Models, 1, ph + 52f, _h - ph - 116f, b.Color);
        }

        private void Row(List<WatchModel> models, int from, float y, float h, int color)
        {
            int n = models.Count - from;
            if (n <= 0) return;
            float w = (PageW - 60f) / n;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) D.Rect(30f + w * i - 1f, y + 20f, 2f, h - 40f, C(Ink, 0.12f));
                Item(models[from + i], 30f + w * (i + 0.5f), y, w - 14f, h, color);
            }
        }

        /// <summary>Ortada marka adı; solda uzun fotoğraf, sağda alt alta modeller.</summary>
        private void ColumnPage(MagazinePage p)
        {
            var b = Magazine.Style(p.Brand);
            Serif(Shout(p.Brand), PageW / 2f, 92f, 122, C(b.Color), 0, PageW - Margin * 2f);
            D.Rect(Margin, 172f, 150f, 3f, C(Ink, 0.6f));
            D.Rect(PageW - Margin - 150f, 172f, 150f, 3f, C(Ink, 0.6f));
            Italic(b.Slogan, PageW / 2f, 172f, 34, C(Ink), 0, PageW - Margin * 2f - 330f);
            float y = 218f, h = _h - y - 70f, w = 516f;
            int n = p.Models.Count - 1;
            float ph = n > 2 ? h * 0.66f : h; // üçüncü model fotoğrafın altına iner
            Photo(b.Photo, p.Models[0], Margin, y, w, ph, ph > 800f ? 1.02f : 1.2f);
            Caption(p.Models[0], Margin, y + ph - 112f, w - 40f, b.Color);
            if (n > 2) Beside(p.Models[--n + 1], Margin, y + ph + 8f, w, h - ph - 8f, b.Color, true);
            float cx = (Margin + w + PageW - 24f) / 2f, cw = PageW - 24f - Margin - w - 16f;
            for (int i = 0; i < n; i++)
            {
                float ih = MathF.Min(h / n, 560f), iy = y + (h - ih * n) / 2f + ih * i;
                if (i > 0) D.Rect(cx - cw / 2f + 30f, iy - 1f, cw - 60f, 2f, C(Ink, 0.12f));
                Item(p.Models[i + 1], cx, iy + 8f, cw, ih - 20f, b.Color);
            }
        }

        /// <summary>Düz zeminde dev saat, arkasında markanın adı.</summary>
        private void PosterPage(MagazinePage p)
        {
            var b = Magazine.Style(p.Brand);
            var m = p.Models[0];
            var e = _entries[m.Id];
            float ph = _h * 0.6f;
            D.Rect(0f, 0f, PageW, ph, C(Mul(b.Color, 0.8f)), C(Mul(b.Color, 1.5f)));
            Backdrop(b.Photo, ph);
            Italic(b.Slogan, Margin + 4f, 44f, 36, C(0xFFFBEF, 0.95f), -1, PageW - Margin * 2f);
            string name = Shout(p.Brand);
            Serif(name.Length < 4 ? string.Join(" ", name.ToCharArray()) : name, PageW / 2f, MathF.Max(ph * 0.255f, 166f), (int)Clamp(ph * 0.34f, 150f, 240f), C(0xFFFBEF, 0.95f), 0, PageW - 90f);
            float ww = MathF.Min(440f, (ph - 110f) / 1.4f), cy = MathF.Max(ph * 0.56f, 66f + ww * 0.7f);
            D.Glow(PageW / 2f, cy, ww * 0.2f, ww * 0.8f, C(0xFFF3D0, 0.3f));
            Watch(e, PageW / 2f, cy, ww, 0.2f);
            Touch(PageW / 2f - ww * 0.6f, cy - ww * 0.65f, ww * 1.2f, ww * 1.3f, m);
            if (Selected == m) Circle(PageW / 2f, cy, ww * 0.56f, ww * 0.56f);
            OrderStamp(e, PageW / 2f, cy + ww * 0.36f, 1.3f);
            D.Rect(0f, ph, PageW, _h - ph, C(Paper));
            Caption(m, Margin, ph - 70f, 560f, Mul(b.Color, 1.8f));
            Row(p.Models, 1, ph + 58f, _h - ph - 122f, Mul(b.Color, 1.8f));
        }

        private void Backdrop(string kind, float h)
        {
            if (kind == "uzay")
            {
                for (int i = 0; i < 60; i++)
                {
                    float x = (i * 271f + 53f) % PageW, y = (i * 157f + 31f) % h;
                    D.Disc(x, y, 1.4f + i % 4 * 0.9f, C(White, 0.35f + i % 5 * 0.12f));
                }
                D.Disc(PageW * 0.86f, h * 0.7f, 120f, C(0xD9D5C8));
                D.Disc(PageW * 0.82f, h * 0.66f, 22f, C(0xBDB8A8));
                D.Disc(PageW * 0.9f, h * 0.76f, 30f, C(0xBDB8A8));
                D.Disc(PageW * 0.87f, h * 0.61f, 13f, C(0xBDB8A8));
                return;
            }
            if (kind == "perde")
            {
                float w = PageW / 12f;
                for (int i = 0; i < 12; i++)
                {
                    Side(i * w, 0f, w * 0.5f, h, C(Black, 0.32f), C(White, 0.07f));
                    Side(i * w + w * 0.5f, 0f, w * 0.5f, h, C(White, 0.07f), C(Black, 0.32f));
                }
                return;
            }
            for (float y = 14f; y + 72f < h; y += 100f)
            for (int q = 0; q < 9; q++)
                D.BoxLine(q * 100f + 14f, y, 72f, 72f, 22f, 3f, C(White, 0.07f));
        }

        /// <summary>Markanın devam sayfası: dama gibi renkli kutularda modeller.</summary>
        private void More(MagazinePage p)
        {
            var b = Magazine.Style(p.Brand);
            Serif(Shout(p.Brand), Margin, 72f, 72, C(b.Color), -1);
            Italic("Aileden diğerleri", PageW - Margin, 80f, 34, C(Ink), 1);
            D.Rect(Margin, 124f, PageW - Margin * 2f, 4f, C(b.Color));
            int n = p.Models.Count, rows = n > 2 ? 2 : 1;
            float y0 = 150f, h = (_h - y0 - 76f) / rows, w = (PageW - Margin * 2f) / 2f;
            if (rows == 1)
            {
                for (int i = 0; i < n; i++)
                {
                    float y = y0 + h / n * i;
                    if (i == 0) D.Rect(Margin, y, w * 2f, h / n, C(Mix(b.Color, Paper, 0.86f)));
                    Beside(p.Models[i], Margin, y, w * 2f, h / n, b.Color, i % 2 == 0);
                }
                return;
            }
            for (int i = 0; i < n; i++)
            {
                int r = i / 2, c = i % 2;
                float x = Margin + c * w, y = y0 + r * h;
                if (i == n - 1 && n % 2 == 1) x += w / 2f;
                if ((r + c) % 2 == 0) D.Rect(x, y, w, h, C(Mix(b.Color, Paper, 0.86f)));
                Item(p.Models[i], x + w / 2f, y + 16f, w - 24f, h - 34f, b.Color, (r + c) % 2 != 0);
            }
        }

        // ------------------------------------------------------------------
        //  Ustanın köşesi, bu sayının dükkânı, sipariş fişi

        private void Guide()
        {
            D.Rect(0f, 0f, PageW, 262f, C(0xF0C95A), C(0xE8B63C));
            Bold("USTANIN KÖŞESİ", Margin, 52f, 27, C(0x7A2F12), -1);
            Serif("Sahteyi 3", Margin, 122f, 82, C(Ink), -1);
            Serif("adımda yakala", Margin, 204f, 72, C(Ink), -1, 560f);
            Seller?.Bust(D, 752f, 262f, 250f, "bigsmile");
            string brand = Shout(Catalog.Get("t4_roler_denizalti").Brand), typo = brand.Substring(0, 3) + brand.Substring(2);
            float y = 284f, h = (_h - y - 208f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                float cy = y + h * (i + 0.5f);
                if (i > 0) D.Rect(Margin, y + h * i, PageW - Margin * 2f, 2f, C(Ink, 0.14f));
                Serif((i + 1).ToString(), Margin + 26f, cy, 92, C(Pen));
                float x = 236f, r = MathF.Min(92f, h * 0.4f);
                if (i == 0)
                {
                    D.Zig(20f, C(0x3A2A1C), x + r * 0.75f, cy + r * 0.75f, x + r * 1.2f, cy + r * 1.2f);
                    D.Disc(x, cy, r, C(0x2B2B30));
                    D.Disc(x, cy, r * 0.88f, C(0x14324F));
                    Bold(typo, x, cy - 6f, 36, C(White), 0, r * 1.6f);
                    D.Zig(5f, C(0xFF5A4A), x - r * 0.62f, cy + 22f, x + r * 0.62f, cy + 22f);
                }
                else if (i == 1)
                {
                    float q = r * 0.68f, t = Clock * 0.9f;
                    Dial(x - q * 0.98f, cy, q, t, 0x2E8B4E, true);
                    Dial(x + q * 1.12f, cy, q, MathF.Floor(t), 0xC2282E, false);
                }
                else
                {
                    D.Box(x - r * 1.3f, cy - 38f, r * 2.6f, 76f, 12f, C(0xA9ADB5));
                    Bold("SN 48K2071", x, cy - 10f, 27, C(0x2E3036), 0, r * 2.4f);
                    Bold("KAYITTA YOK", x, cy + 20f, 21, C(0xB3231F), 0, r * 2.4f);
                }
                string title = i == 0 ? "Kadranı oku" : i == 1 ? "Saniyeyi izle" : "Numarayı sorgula";
                string text = i == 0 ? "Taklitçi harfi şaşırır: " + brand + " olur " + typo + ". Büyüteçle bak."
                    : i == 1 ? "Otomatiğin saniyesi akar gider. Tik tak atlıyorsa içi pillidir."
                    : "Kapaktaki seri no marka kaydında yoksa hiç pazarlık etme.";
                float tx = 396f, ty = cy - 42f;
                Serif(title, tx, ty, 42, C(Ink), -1);
                Para(text, tx, ty + 48f, 26, 34, C(0x4A443B));
            }
            float by = _h - 194f;
            D.Box(Margin, by, PageW - Margin * 2f, 122f, 16f, C(0x23201C));
            Bold("Ucuz saatin sahtesi olmaz!", PageW / 2f, by + 34f, 30, C(0xF4C04C), 0, 740f);
            Body("Orta segment ve üstüne dikkat. Mahallede rahatsın,", PageW / 2f, by + 68f, 24, C(White), 0, 740f);
            Body("Kapalıçarşı'dan itibaren İNCELE düğmesine bas.", PageW / 2f, by + 97f, 24, C(White), 0, 740f);
        }

        private void Dial(float x, float y, float r, float t, int color, bool good)
        {
            D.Disc(x, y, r, C(color));
            D.Disc(x, y, r * 0.86f, C(White));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tau / 12f;
                D.Disc(x + MathF.Cos(a) * r * 0.7f, y + MathF.Sin(a) * r * 0.7f, i % 3 == 0 ? 4f : 2.4f, C(Ink));
            }
            float q = t * Tau / 12f - Tau / 4f;
            D.Zig(5f, C(color), x, y, x + MathF.Cos(q) * r * 0.62f, y + MathF.Sin(q) * r * 0.62f);
            D.Disc(x, y, 6f, C(Ink));
            Bold(good ? "AKAR" : "ATLAR", x, y + r + 16f, 20, C(color));
        }

        private void Shop()
        {
            float ph = _h * 0.4f, pw = ph / 0.75f;
            string art = "Site/" + (Districts.Get(_district) != null ? _district : Districts.StartId) + "_open";
            if (pw >= PageW) D.Part(art, 0f, 0f, 1f, 1f, (PageW - pw) / 2f, 0f, pw, ph);
            else
            {
                float v = PageW * 0.75f, cut = (1f - ph / v) / 2f;
                D.Part(art, 0f, cut, 1f, 1f - cut, 0f, 0f, PageW, ph);
            }
            D.Rect(0f, 34f, 392f, 62f, C(0xC2282E));
            Bold("BU SAYININ DÜKKÂNI", Margin, 65f, 29, C(White), -1, 320f);
            D.Rect(Margin, ph - 58f, PageW - Margin * 2f, 130f, C(Paper));
            Serif(_shop, PageW / 2f, ph, 74, C(Ink), 0, PageW - Margin * 2f - 60f);
            Italic((Districts.Get(_district)?.Name ?? "") + ", küçük dükkân, büyük sabır", PageW / 2f, ph + 58f, 31, C(Pen), 0, PageW - Margin * 2f);
            float y = ph + 118f, step = (_h - y - 74f) / Math.Max(1, _talk.Length);
            foreach (var qa in _talk)
            {
                Bold(qa[0], Margin + 20f, y, 31, C(Pen), -1, PageW - Margin * 2f - 20f);
                Para(qa[1], Margin + 20f, y + 42f, 31, 52, C(0x3A352D));
                y += step;
            }
        }

        private void SlipPage()
        {
            Serif("Sipariş Fişi", PageW / 2f, 82f, 84, C(Ink));
            Italic("Kes, doldur, bayiye ver.", PageW / 2f, 148f, 32, C(Pen));
            float x = Margin - 6f, y = 192f, w = PageW - Margin * 2f + 12f, h = _h - y - 236f;
            for (float q = 0f; q < w; q += 34f) // kesik çizgi
            {
                D.Rect(x + q, y, 20f, 4f, C(Grey));
                D.Rect(x + q, y + h, 20f, 4f, C(Grey));
            }
            for (float q = 0f; q < h; q += 34f)
            {
                D.Rect(x, y + q, 4f, 20f, C(Grey));
                D.Rect(x + w, y + q, 4f, 20f, C(Grey));
            }
            // Makas
            D.Ring(x + 60f, y - 13f, 13f, 11f, 6f, C(Pen));
            D.Ring(x + 60f, y + 17f, 13f, 11f, 6f, C(Pen));
            D.Zig(6f, C(0x8D939B), x + 74f, y - 8f, x + 124f, y + 12f);
            D.Zig(6f, C(0x8D939B), x + 74f, y + 12f, x + 124f, y - 8f);

            float row = (h - 34f) / Dealer.MaxOpenOrders;
            for (int i = 0; i < Dealer.MaxOpenOrders; i++)
            {
                float ry = y + 22f + row * i, cy = ry + row / 2f;
                if (i > 0) D.Rect(x + 30f, ry, w - 60f, 2f, C(Ink, 0.14f));
                Serif((i + 1) + ".", x + 52f, cy, 44, C(Ink, 0.35f));
                if (i >= _slips.Count)
                {
                    D.Rect(x + 110f, cy + 16f, w - 170f, 3f, C(Ink, 0.2f));
                    Italic("boş", x + 116f, cy - 8f, 30, C(Ink, 0.3f), -1);
                    continue;
                }
                var s = _slips[i];
                bool on = s.Id == SelectedOrder;
                if (on) D.Box(x + 18f, ry + 10f, w - 36f, row - 18f, 14f, C(0xF7E3A6));
                float ww = MathF.Min(118f, row * 0.62f);
                Entry e;
                if (_entries.TryGetValue(s.Model.Id, out e)) Watch(e, x + 160f, cy, ww, 0f);
                Bold(s.Model.FullName, x + 244f, cy - 38f, 32, C(Ink), -1, w - 280f);
                Bold(s.Status, x + 244f, cy + 4f, 26, C(s.Ready ? 0x2E8B4E : 0x2E6DB5), -1, w - 280f);
                Body("Ödenen " + Money.Format(s.Paid), x + 244f, cy + 42f, 24, C(Grey), -1);
                if (_live) _zones.Add(new Zone { X = x, Y = ry, W = w, H = row, Order = s.Id, Page = -1 });
            }
            float ty = _h - 196f;
            Body("• Aynı anda en fazla " + Dealer.MaxOpenOrders + " sipariş açık durur.", Margin + 6f, ty, 25, C(0x4A443B), -1);
            Body("• Yoldayken vazgeçersen %" + (int)MathF.Round((float)Dealer.CancelFee * 100f) + " kesilir.", Margin + 6f, ty + 38f, 25, C(0x4A443B), -1);
            Body("• Aynı markadan aldıkça fiyat düşer, lüks saat daha çabuk gelir.", Margin + 6f, ty + 76f, 25, C(0x4A443B), -1);
        }
    }
}
