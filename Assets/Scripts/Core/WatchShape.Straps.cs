using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// 3D saatin kayışı ve bileziği. Kabartmalar (dikiş, dolgu, oluk, körük, bakla, toka) burada geometri olarak kurulur;
    /// yüzey dokuları Tools/ArtGen/strap-art.js'ten gelir.
    /// </summary>
    public sealed partial class WatchShape
    {
        // ------------------------------------------------------------------
        //  Kayış / bilezik: kasadan çıkıp bileğe doğru kıvrılan şerit
        // ------------------------------------------------------------------

        private void BuildStraps(WatchFace face, bool worn)
        {
            // Tokanın gölgesi arka kapağa düşmesin
            MeshFor("buckle", "", false);
            var s = face.Strap;
            float lugEnd = 0f, lugBottom = 0f;
            if (face.Blocks != null)
                foreach (var b in face.Blocks)
                {
                    if (b.Kind != WatchFaceBlockKind.Lug) continue;
                    lugEnd = Math.Max(lugEnd, (WatchFace.CenterY - b.Y) * K);
                    lugBottom = Math.Max(lugBottom, (b.Y + b.H - WatchFace.CenterY) * K);
                }
            for (int side = 0; side < 2; side++)
            {
                bool top = side == 0;
                float sz = top ? 1f : -1f;
                float tip = top ? lugEnd : lugBottom;
                float start = Math.Min(WatchFace.RadiusAt(face.CaseR, top ? 0f : 180f) * 0.9f, CaseCover(face.CaseR, s, top) * 0.96f) * K;
                if (tip > 0f) tip += 0.05f;
                Strap(s, sz, start, Math.Max(tip - start, 0.1f), worn && !top ? 0.6f : 0f, !top);
            }
        }

        /// <summary>
        /// Kayış genişliği boyunca kasa hattının merkeze en yakın olduğu mesafe (SVG birimi): kenarı eğik kasada
        /// (ör. üçgen Ventura) kayış kasanın altından başlasın, kenarla kayış arasında boşluk kalmasın.
        /// </summary>
        private static float CaseCover(float[] caseR, WatchFaceStrap s, bool top)
        {
            if (caseR == null || caseR.Length == 0) return float.MaxValue;
            int n = caseR.Length;
            float best = float.MaxValue;
            for (int k = 0; k <= 8; k++)
            {
                float x = s.X0 + (s.X1 - s.X0) * k / 8f - WatchFace.CenterX, reach = 0f;
                for (int i = 0; i < n; i++)
                {
                    // Kutupsal tablo: 0 = saat 12, saat yönünde; burada x sağa, y yukarı
                    double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n;
                    float r0 = caseR[i], r1 = caseR[(i + 1) % n];
                    float x0 = r0 * (float)Math.Sin(a0), y0 = r0 * (float)Math.Cos(a0);
                    float x1 = r1 * (float)Math.Sin(a1), y1 = r1 * (float)Math.Cos(a1);
                    if ((x0 - x) * (x1 - x) > 0f || x0 == x1) continue;
                    float y = y0 + (y1 - y0) * (x - x0) / (x1 - x0);
                    reach = Math.Max(reach, top ? y : -y);
                }
                if (reach > 0f) best = Math.Min(best, reach);
            }
            return best;
        }

        /// <summary>Kayışın orta çizgisi: kulpların arasında düz çıkar, sonra bileğe doğru kıvrılır.</summary>
        private sealed class StrapPath
        {
            public readonly List<Vec3> P = new List<Vec3>();
            public readonly List<float> A = new List<float>();
            public const float Step = 0.02f;
            private readonly float _sz;

            public StrapPath(float sz, float startZ, float lead, float length)
            {
                _sz = sz;
                var p = new Vec3(0f, -0.055f, sz * startZ);
                float angle = 0f, dist = 0f;
                while (dist <= length + Step)
                {
                    P.Add(p);
                    A.Add(angle);
                    double a = angle * Math.PI / 180.0;
                    p = p + new Vec3(0f, -(float)Math.Sin(a), sz * (float)Math.Cos(a)) * Step;
                    dist += Step;
                    // Kulpun içinde hafif eğim, ucundan sonra yumuşakça artan kıvrım
                    float t = dist - lead;
                    angle += (t < 0f ? 26f : t < 0.35f ? 34f + 74f * t : 60f) * Step;
                }
            }

            public Vec3 At(float s, out Vec3 up, out Vec3 dir)
            {
                float f = Math.Max(0f, Math.Min(P.Count - 1.001f, s / Step));
                int i = (int)f;
                float t = f - i;
                double a = (A[i] + (A[i + 1] - A[i]) * t) * Math.PI / 180.0;
                up = new Vec3(0f, (float)Math.Cos(a), _sz * (float)Math.Sin(a));
                dir = new Vec3(0f, -(float)Math.Sin(a), _sz * (float)Math.Cos(a));
                return P[i] + (P[i + 1] - P[i]) * t;
            }
        }

        private static uint StitchColor(uint strap, string feat)
        {
            if (feat.Contains(",redaccents,") || feat.Contains(",redsec,") || feat.Contains(",redhands,")) return 0xC8372D;
            float light = (((strap >> 16) & 255) * 0.3f + ((strap >> 8) & 255) * 0.59f + (strap & 255) * 0.11f) / 255f;
            // Açık deride koyu, koyu deride krem iplik
            return light > 0.6f ? Mix(strap, 0x5A3A20, 0.55f) : Mix(strap, 0xF3E6CC, 0.72f);
        }

        private void Strap(WatchFaceStrap s, float sz, float startZ, float lead, float missing, bool lower)
        {
            float length = lead + 2.7f - missing;
            var path = new StrapPath(sz, startZ, lead, length + 0.4f);
            float w = (s.X1 - s.X0) * K, xc = ((s.X0 + s.X1) / 2f - WatchFace.CenterX) * K;
            if (s.Kind == WatchFaceStrapKind.Bracelet) Bracelet(path, xc, w, lead, length, lower && missing <= 0f);
            else Band(path, s, xc, w, lead, length, lower);
            Vec3 up, dir;
            float extent = Math.Abs(path.At(length / 2f, out up, out dir).Z) + 0.3f;
            if (extent > Extent) Extent = extent;
        }

        private static float Smooth(float a, float b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, (t - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        // ------------------------------------------------------------------
        //  Metal bilezik: her bakla ayrı bir parça, düzeni markaya göre değişir
        // ------------------------------------------------------------------

        private enum BraceletStyle
        {
            Oyster,    // üç parça: fırçalı yanlar, parlak orta
            Jubilee,   // geniş yanlar, ortada üç sıra boncuk
            President, // üç yuvarlak bakla
            HalfMoon,  // tek parça, yarım ay kenarlı
            Five,      // beş parça: fırçalı, ince parlak, fırçalı orta
            Ladder,    // orta baklası yarım adım kayık (H bakla)
            Integrated,// geniş plakalar, aralarında çift bağlantı
            Screwed,   // iki vidalı düz bakla
            Brick,     // tuğla gibi kaydırmalı ince baklalar
            Fine,      // ince sıkı baklalar (retro dijital)
        }

        private BraceletStyle StyleOf()
        {
            if (Has("jubilee")) return BraceletStyle.Jubilee;
            if (Has("president")) return BraceletStyle.President;
            if (Has("halfmoon")) return BraceletStyle.HalfMoon;
            if (Has("integrated") || Has("octagon")) return BraceletStyle.Integrated;
            if (Has("screws")) return BraceletStyle.Screwed;
            if (Has("vintage")) return BraceletStyle.Fine;
            if (_model.Id == "t4_kartal_panter" || _model.Id == "t0_kadin") return BraceletStyle.Brick;
            if (_model.Brand == "Psi" || _model.Brand == "Shortines" || _model.Brand == "Versene") return BraceletStyle.Five;
            if (_model.Brand == "Tagg" || _model.Brand == "Dizel") return BraceletStyle.Ladder;
            return BraceletStyle.Oyster;
        }

        private void Bracelet(StrapPath path, float xc, float w, float lead, float length, bool clasp)
        {
            var style = StyleOf();
            bool wide = Has("integrated");
            float pitch = style == BraceletStyle.President ? 0.155f : style == BraceletStyle.Fine ? 0.115f : style == BraceletStyle.Brick ? 0.13f
                : style == BraceletStyle.Integrated ? 0.215f : 0.185f;
            const float thick = 0.105f, gap = 0.010f;
            float Width(float d) => w * ((wide ? 1.15f : 1f) - (wide ? 0.37f : 0.22f) * Smooth(0f, 1f, d / length));
            // Kasaya oturan uç parçası
            float first = Math.Max(lead, 0.12f);
            float ew = w * (wide ? 1.22f : 1f);
            if (style == BraceletStyle.Integrated || style == BraceletStyle.Screwed || style == BraceletStyle.HalfMoon || style == BraceletStyle.Fine)
                Link("link", path, 0f, first - gap, xc, ew, thick, 0.016f, false);
            else
            {
                Link("link", path, 0f, first - gap, xc - ew * 0.36f, ew * 0.28f - gap, thick, 0.016f, false);
                Link("link", path, 0f, first - gap, xc + ew * 0.36f, ew * 0.28f - gap, thick, 0.016f, false);
                Link("linkShine", path, 0f, first + 0.012f, xc, ew * 0.44f - gap, thick * 0.96f, 0.02f, false);
            }
            float s = first, end = clasp ? length - 0.62f : length;
            int row = 0;
            var rows = new List<float>();
            while (s + pitch <= end + 0.001f)
            {
                float width = Width(s), a = s, b = s + pitch - gap;
                rows.Add(s);
                // Bir parça: from/to = bilezik genişliğinin oranı (-0.5 .. 0.5)
                void Piece(string material, float from, float to, float s0, float s1, float k, float bevel, bool round)
                    => Link(material, path, s0, s1, xc + (from + to) / 2f * width, (to - from) * width - gap * 0.7f, thick * k, bevel, round);
                switch (style)
                {
                    case BraceletStyle.Jubilee:
                        Piece("link", -0.5f, -0.24f, a, b, 1f, 0.016f, false);
                        Piece("link", 0.24f, 0.5f, a, b, 1f, 0.016f, false);
                        for (int h = 0; h < 2; h++)
                            for (int m = 0; m < 3; m++)
                                Piece("linkShine", -0.24f + m * 0.16f, -0.08f + m * 0.16f, a + h * pitch / 2f, a + (h + 1) * pitch / 2f - gap * 0.7f, 1.06f, 0.014f, true);
                        break;
                    case BraceletStyle.President:
                        Piece("link", -0.5f, -0.19f, a, b, 1f, 0.016f, true);
                        Piece("linkShine", -0.19f, 0.19f, a, b, 1.05f, 0.016f, true);
                        Piece("link", 0.19f, 0.5f, a, b, 1f, 0.016f, true);
                        break;
                    case BraceletStyle.HalfMoon:
                        Piece("link", -0.5f, 0.5f, a, b - 0.022f, 1f, 0.02f, false);
                        Piece("linkShine", -0.44f, 0.44f, b - 0.026f, b + 0.004f, 0.86f, 0.008f, false);
                        break;
                    case BraceletStyle.Five:
                        Piece("link", -0.5f, -0.27f, a, b, 1f, 0.016f, false);
                        Piece("linkShine", -0.27f, -0.18f, a, b, 1.06f, 0.012f, true);
                        Piece("link", -0.18f, 0.18f, a, b, 1f, 0.016f, false);
                        Piece("linkShine", 0.18f, 0.27f, a, b, 1.06f, 0.012f, true);
                        Piece("link", 0.27f, 0.5f, a, b, 1f, 0.016f, false);
                        break;
                    case BraceletStyle.Ladder:
                        Piece("link", -0.5f, -0.2f, a, b, 1f, 0.018f, false);
                        Piece("link", 0.2f, 0.5f, a, b, 1f, 0.018f, false);
                        if (s + pitch * 1.5f <= end + pitch * 0.4f) Piece("linkShine", -0.2f, 0.2f, a + pitch * 0.5f, b + pitch * 0.5f, 1.06f, 0.022f, false);
                        if (row == 0) Piece("linkShine", -0.2f, 0.2f, a, a + pitch * 0.5f - gap, 1.06f, 0.018f, false);
                        break;
                    case BraceletStyle.Integrated:
                        Piece("link", -0.5f, 0.5f, a, a + pitch * 0.72f, 1f, 0.02f, false);
                        Piece("linkShine", -0.36f, -0.03f, a + pitch * 0.735f, b + 0.004f, 0.9f, 0.012f, false);
                        Piece("linkShine", 0.03f, 0.36f, a + pitch * 0.735f, b + 0.004f, 0.9f, 0.012f, false);
                        break;
                    case BraceletStyle.Screwed:
                        Piece("link", -0.5f, 0.5f, a, b, 1f, 0.018f, false);
                        for (int sx = -1; sx <= 1; sx += 2) LinkScrew(path, (a + b) / 2f, xc + sx * width * 0.34f, thick / 2f, row * 37f + sx * 20f);
                        break;
                    case BraceletStyle.Brick:
                    {
                        // Tuğla örgü: sıralar yarım tuğla kayar
                        int n = 5;
                        float step = 1f / n, from = -0.5f - (row % 2 == 0 ? 0f : step / 2f);
                        for (; from < 0.499f; from += step)
                        {
                            float x0 = Math.Max(-0.5f, from), x1 = Math.Min(0.5f, from + step);
                            if (x1 - x0 > 0.03f) Piece(row % 2 == 0 ? "linkShine" : "link", x0, x1, a, b, 1f, 0.018f, true);
                        }
                        break;
                    }
                    case BraceletStyle.Fine:
                        Piece("link", -0.5f, -0.3f, a, b, 1f, 0.010f, false);
                        Piece("linkShine", -0.3f, 0.3f, a, b, 1.03f, 0.012f, true);
                        Piece("link", 0.3f, 0.5f, a, b, 1f, 0.010f, false);
                        break;
                    default:
                        Piece("link", -0.5f, -0.23f, a, b, 1f, 0.018f, false);
                        Piece("link", 0.23f, 0.5f, a, b, 1f, 0.018f, false);
                        Piece("linkShine", -0.23f, 0.23f, a + pitch * 0.1f, b + pitch * 0.1f, 1.04f, 0.022f, false);
                        break;
                }
                // Baklaların arasından boşluk değil, koyu ara parça görünsün
                Link("linkGap", path, s - gap, s + pitch, xc, width * 0.93f, thick * 0.55f, 0.004f, false);
                s += pitch;
                row++;
            }
            // Ayar baklalarının yan pimleri
            for (int i = Math.Max(0, rows.Count - 5); i < rows.Count; i++)
            {
                float d = rows[i] + pitch * (style == BraceletStyle.Integrated ? 0.33f : 0.5f);
                Vec3 up, dir;
                var c = path.At(d, out up, out dir);
                var at = new Vec3(xc + (Width(rows[i]) - gap * 0.7f) / 2f, c.Y, c.Z);
                Cylinder("linkGap", at, new Vec3(1f, 0f, 0f), 0.021f, 0.0015f, 14);
                Cylinder("linkShine", at, new Vec3(1f, 0f, 0f), 0.016f, 0.004f, 14);
            }
            if (!clasp) return;
            // Katlanır toka: tek parça kavisli kapak, parlak kenar, basma düğmeleri; dalgıçta emniyet mandalı
            float cw = Width(s) * 1.05f;
            const int plates = 8;
            float plate = 0.60f / plates;
            for (int i = 0; i < plates; i++)
            {
                Link("link", path, s + i * plate, s + (i + 1) * plate, xc, cw * 0.86f, thick * 1.34f, 0.002f, false);
                for (int sx = -1; sx <= 1; sx += 2)
                    Link("linkShine", path, s + i * plate, s + (i + 1) * plate, xc + sx * cw * 0.465f, cw * 0.07f, thick * 1.28f, 0.002f, false);
            }
            bool diver = IsDiver(_model);
            if (diver || style == BraceletStyle.Oyster || style == BraceletStyle.Jubilee)
            {
                for (int i = 0; i < 4; i++) Link("linkShine", path, s + 0.30f + i * 0.075f, s + 0.375f + i * 0.075f, xc, cw * 0.5f, thick * 1.62f, 0.003f, false);
                Link("linkShine", path, s + 0.60f, s + 0.635f, xc, cw * 0.34f, thick * 1.75f, 0.01f, false);
            }
            else
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Vec3 up, dir;
                    var c = path.At(s + 0.3f, out up, out dir);
                    Cylinder("linkShine", new Vec3(xc + sx * cw * 0.49f, c.Y, c.Z), new Vec3(sx, 0f, 0f), 0.034f, 0.035f, 18);
                }
        }

        private void LinkScrew(StrapPath path, float s, float x, float height, float deg)
        {
            Vec3 up, dir;
            var c = path.At(s, out up, out dir);
            var at = new Vec3(x, c.Y, c.Z) + up * (height - 0.001f);
            Cylinder("linkGap", at, up, 0.030f, 0.0025f, 16);
            Cylinder("linkShine", at, up, 0.025f, 0.006f, 16);
            var right = new Vec3(1f, 0f, 0f);
            float a = deg * (float)Math.PI / 180f;
            Vec3 t = right * (float)Math.Cos(a) + dir * (float)Math.Sin(a), n = right * -(float)Math.Sin(a) + dir * (float)Math.Cos(a);
            var o = at + up * 0.0072f;
            Quad(MeshFor("linkGap"), o - t * 0.022f - n * 0.004f, o + t * 0.022f - n * 0.004f, o - t * 0.022f + n * 0.004f, o + t * 0.022f + n * 0.004f, up);
        }

        /// <summary>
        /// Tek bakla: s0-s1 arasında, pahları parlak kutu. round: üstü yay kesitli (boncuk ve başkan baklaları).
        /// </summary>
        private void Link(string material, StrapPath path, float s0, float s1, float x, float width, float thick, float bevel, bool round)
        {
            Vec3 up, dir;
            var c = path.At((s0 + s1) / 2f, out up, out dir);
            var right = new Vec3(1f, 0f, 0f);
            float hl = (s1 - s0) / 2f, hw = width / 2f, ht = thick / 2f;
            bevel = Math.Min(bevel, Math.Min(hl, hw) * 0.6f);
            var mesh = MeshFor(material);
            // Pahlar her zaman parlak: fırçalı baklanın kenarında ışık çizgisi olur
            var edge = material == "link" ? MeshFor("linkShine") : mesh;
            Vec3 P(float px, float pl, float ph) => new Vec3(x + px, c.Y, c.Z) + dir * pl + up * ph;
            float U(float px) => 0.5f + (x + px) * 0.8f;
            float V(float pl) => ((s0 + s1) / 2f + pl) * 0.8f;
            // Boyuna profil: uçta alçak, ortada yüksek (konum, yükseklik, normal eğimi)
            var prof = new List<float[]>();
            if (round)
            {
                const int n = 6;
                float drop = Math.Min(hl * 0.62f, thick * 0.55f);
                for (int i = 0; i <= n; i++)
                {
                    double t = Math.PI * i / n;
                    prof.Add(new[] { -hl * (float)Math.Cos(t), ht - drop * (1f - (float)Math.Sin(t)) });
                }
            }
            else
            {
                prof.Add(new[] { -hl, ht - bevel });
                prof.Add(new[] { -hl + bevel, ht });
                prof.Add(new[] { hl - bevel, ht });
                prof.Add(new[] { hl, ht - bevel });
            }
            float ix = hw - bevel;
            for (int i = 0; i < prof.Count - 1; i++)
            {
                float l0 = prof[i][0], h0 = prof[i][1], l1 = prof[i + 1][0], h1 = prof[i + 1][1];
                bool flat = !round && i == 1;
                var target = round || flat ? mesh : edge;
                int b = target.VertexCount;
                for (int e = 0; e < 2; e++)
                {
                    float l = e == 0 ? l0 : l1, h = e == 0 ? h0 : h1;
                    var n = round ? up + dir * (l / hl * 0.85f) : flat ? up : up + dir * (i == 0 ? -1f : 1f);
                    target.Add(P(-ix, l, h), n, U(-ix), V(l));
                    target.Add(P(ix, l, h), n, U(ix), V(l));
                }
                target.Tri(b, b + 1, b + 2, up);
                target.Tri(b + 1, b + 3, b + 2, up);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Quad(edge, P(sx * ix, l0, h0), P(sx * ix, l1, h1), P(sx * hw, l0, h0 - bevel), P(sx * hw, l1, h1 - bevel), up + right * sx);
                    Quad(edge, P(sx * hw, l0, h0 - bevel), P(sx * hw, l1, h1 - bevel), P(sx * hw, l0, -ht), P(sx * hw, l1, -ht), right * sx);
                }
            }
            float he = prof[0][1];
            Quad(edge, P(-hw, -hl, -ht), P(hw, -hl, -ht), P(-ix, -hl, he), P(ix, -hl, he), -dir);
            Quad(edge, P(-hw, hl, -ht), P(hw, hl, -ht), P(-ix, hl, he), P(ix, hl, he), dir);
            {
                // Bileğe değen yüz
                int b = mesh.VertexCount;
                for (int e = 0; e < 2; e++)
                {
                    float l = e == 0 ? -hl : hl;
                    mesh.Add(P(-hw, l, -ht), -up, U(-hw), V(l));
                    mesh.Add(P(hw, l, -ht), -up, U(hw), V(l));
                }
                mesh.Tri(b, b + 1, b + 2, -up);
                mesh.Tri(b + 1, b + 3, b + 2, -up);
            }
        }

        // ------------------------------------------------------------------
        //  Deri, kauçuk, kumaş, hasır: tek parça şerit; dolgu, oluk ve körük gerçek kabartmadır
        // ------------------------------------------------------------------

        /// <summary>Kesitin enine örnekleme noktaları (kenar pahı, dikiş çukuru ve oluklar için sıklaşır).</summary>
        private static readonly float[] Across =
        {
            0f, 0.14f, 0.28f, 0.36f, 0.41f, 0.46f, 0.51f, 0.56f, 0.61f, 0.66f, 0.71f, 0.76f, 0.81f, 0.86f, 0.90f, 0.94f, 0.97f, 0.99f, 1f,
        };

        private void Band(StrapPath path, WatchFaceStrap s, float xc, float w, float lead, float length, bool lower)
        {
            float tile = Math.Max(0.05f, (s.Y1 - s.Y0) * K);
            bool leather = s.Kind == WatchFaceStrapKind.Leather, rubber = s.Kind == WatchFaceStrapKind.Rubber;
            bool nato = s.Kind == WatchFaceStrapKind.Nato, mesh = s.Kind == WatchFaceStrapKind.Mesh;
            bool soft = leather || rubber;
            bool diver = rubber && (IsDiver(_model) || Has("gshock"));
            bool sport = rubber && !diver && !Has("checkerstrap") && !_model.Style.Digital && (_model.Tier >= WatchTier.OrtaSegment || Has("oversize"));
            float thick = nato ? 0.042f : mesh ? 0.055f : leather && Has("thin") ? 0.095f : 0.125f;
            float Thick(float d) => soft ? thick - (thick - 0.07f) * Smooth(0f, 1.3f, d - lead) : thick;
            const float tip = 0.27f;
            float Half(float d)
            {
                float taper = soft ? 0.17f * Smooth(0f, 1.9f, d - lead) : 0f;
                float hw = w / 2f * (1f - taper);
                // Alt kayışın dili
                if (lower && !mesh && d > length - tip)
                {
                    float t = (d - (length - tip)) / tip;
                    hw *= (float)Math.Sqrt(Math.Max(0.03f, 1f - t * t * 0.97f));
                }
                return hw;
            }
            // Üst yüzün orta çizgiden yüksekliği
            float Height(float u, float d)
            {
                float th = Thick(d), au = Math.Abs(u), h = th / 2f;
                float edge = Math.Max(0f, (au - 0.9f) / 0.1f);
                h -= th * (soft ? 0.30f : 0.12f) * edge * edge;
                if (leather)
                {
                    // Dikişin içinde kalan dolgu, uca doğru söner
                    float pad = (Has("thin") ? 0.022f : 0.045f) * (1f - Smooth(0.5f, 1.5f, d - lead));
                    h += pad * (1f - Smooth(0.5f, 0.76f, au)) * (1f - 0.35f * au);
                    // İplik deriye gömülür
                    float g = (au - 0.84f) / 0.045f;
                    h -= 0.007f * (float)Math.Exp(-g * g);
                }
                else if (diver)
                {
                    // Dalış elbisesinin üstünde esneyen körük
                    float zone = Smooth(0.03f, 0.10f, d - lead) * (1f - Smooth(0.74f, 0.82f, d - lead));
                    float wave = 0.5f + 0.5f * (float)Math.Cos((d - lead) / 0.118f * 2.0 * Math.PI);
                    h -= 0.034f * zone * wave * (1f - Smooth(0.86f, 0.93f, au));
                    float g = (au - 0.70f) / 0.05f;
                    h -= 0.012f * (1f - zone) * (float)Math.Exp(-g * g);
                }
                else if (sport)
                {
                    // İki boyuna oluk ve aralarında yüksek sırt
                    h -= 0.026f * Smooth(0.44f, 0.50f, au) * (1f - Smooth(0.62f, 0.68f, au));
                    h += 0.012f * (1f - Smooth(0.40f, 0.48f, au)) * (1f - Smooth(1.2f, 1.9f, d - lead));
                }
                else if (rubber) h += 0.012f * (1f - au * au);
                return h;
            }

            int side0 = Across.Length - 1, n = side0 * 2;
            float U(int j) => j <= side0 ? -Across[side0 - j] : Across[j - side0];
            int count = (int)Math.Ceiling(length / (diver ? 0.0197f : 0.045f));
            // Dilin yuvarlağı pürüzsüz olsun
            var ds = new List<float>();
            for (int i = 0; i <= count; i++)
            {
                float d = length * i / count;
                if (lower && !mesh && d > length - tip) break;
                ds.Add(d);
            }
            if (lower && !mesh)
                for (int i = 0; i <= 16; i++)
                {
                    float d = length - tip + tip * (float)Math.Sin(Math.PI / 2 * i / 16);
                    if (d > ds[ds.Count - 1] + 0.001f) ds.Add(d);
                }
            count = ds.Count - 1;

            var top = MeshFor("strapTop");
            var side = MeshFor("strapSide");
            var under = MeshFor(mesh || nato ? "strapTop" : "lining");
            int baseTop = top.VertexCount;
            var edges = new List<Vec3[]>();
            for (int i = 0; i <= count; i++)
            {
                float d = ds[i];
                Vec3 up, dir;
                var c = path.At(d, out up, out dir);
                float hw = Half(d), th = Thick(d);
                for (int j = 0; j <= n; j++)
                {
                    float u = U(j), h = Height(u, d);
                    const float eu = 0.012f, ed = 0.006f;
                    float du = (Height(Math.Min(1f, u + eu), d) - Height(Math.Max(-1f, u - eu), d)) / ((Math.Min(1f, u + eu) - Math.Max(-1f, u - eu)) * Math.Max(0.05f, hw));
                    float dd = (Height(u, d + ed) - Height(u, d - ed)) / (2f * ed);
                    // Doku kayış daralınca sıkışmasın: u gerçek genişlikten
                    top.Add(new Vec3(xc + u * hw, c.Y, c.Z) + up * h, up + new Vec3(-du, 0f, 0f) + dir * -dd, 0.5f + u * hw / w, d / tile);
                }
                float e = Height(1f, d), low = -th / 2f;
                edges.Add(new[]
                {
                    new Vec3(xc - hw, c.Y, c.Z) + up * e, new Vec3(xc - hw - 0.004f, c.Y, c.Z) + up * ((e + low) / 2f), new Vec3(xc - hw * 0.985f, c.Y, c.Z) + up * low,
                    new Vec3(xc + hw * 0.985f, c.Y, c.Z) + up * low, new Vec3(xc + hw + 0.004f, c.Y, c.Z) + up * ((e + low) / 2f), new Vec3(xc + hw, c.Y, c.Z) + up * e,
                });
            }
            for (int i = 0; i < count; i++)
            {
                Vec3 up, dir;
                path.At((ds[i] + ds[i + 1]) / 2f, out up, out dir);
                for (int j = 0; j < n; j++)
                {
                    int a = baseTop + i * (n + 1) + j, b = a + n + 1;
                    top.Tri(a, a + 1, b, up);
                    top.Tri(a + 1, b + 1, b, up);
                }
                Vec3[] p = edges[i], q = edges[i + 1];
                var right = new Vec3(1f, 0f, 0f);
                Quad(side, p[0], q[0], p[1], q[1], up * 0.3f - right);
                Quad(side, p[1], q[1], p[2], q[2], up * -0.3f - right);
                Quad(side, p[3], q[3], p[4], q[4], up * -0.3f + right);
                Quad(side, p[4], q[4], p[5], q[5], up * 0.3f + right);
                int v = under.VertexCount;
                under.Add(p[2], -up, 0f, ds[i] / tile);
                under.Add(p[3], -up, 1f, ds[i] / tile);
                under.Add(q[2], -up, 0f, ds[i + 1] / tile);
                under.Add(q[3], -up, 1f, ds[i + 1] / tile);
                under.Tri(v, v + 1, v + 2, -up);
                under.Tri(v + 1, v + 3, v + 2, -up);
            }
            {
                Vec3 up, dir;
                path.At(length, out up, out dir);
                var p = edges[count];
                Quad(side, p[2], p[3], p[0], p[5], dir);
            }

            if (leather) Stitches(path, xc, Half, Height, lead, length, lower);
            if (mesh)
            {
                // Hasırın ucunda sürgülü düz toka
                if (!lower) return;
                for (int i = 0; i < 5; i++) Link("buckle", path, length - 0.30f + i * 0.06f, length - 0.24f + i * 0.06f, xc, w * 1.06f, thick * 2.1f, 0.003f, false);
                Link("buckle", path, length + 0.002f, length + 0.03f, xc, w * 0.5f, thick * 2.8f, 0.008f, false);
                return;
            }
            if (lower)
            {
                for (int k = 0; k < 7; k++)
                {
                    float d = length - 0.42f - k * 0.17f;
                    if (d < lead + (diver ? 1.0f : 0.8f)) break;
                    Vec3 up, dir;
                    var c = path.At(d, out up, out dir);
                    var o = new Vec3(xc, c.Y, c.Z);
                    if (rubber && !nato)
                    {
                        // Kauçukta yatık uzun delik
                        Disc("hole", o + up * (Height(0f, d) + 0.0025f) + new Vec3(-0.022f, 0f, 0f), up, 0.024f, 14);
                        Disc("hole", o + up * (Height(0f, d) + 0.0025f) + new Vec3(0.022f, 0f, 0f), up, 0.024f, 14);
                        Disc("hole", o + up * (Height(0f, d) + 0.0027f), up, 0.024f, 14);
                    }
                    else
                    {
                        if (nato) Tube("buckle", Ellipse(o + up * (Height(0f, d) + 0.002f), new Vec3(1f, 0f, 0f), dir, 0.032f, 0.032f, 18), true, up, 0.007f, 0.006f, 6);
                        Disc("hole", o + up * (Height(0f, d) + 0.0025f), up, 0.025f, 16);
                    }
                }
                return;
            }
            Buckle(path, xc, Half(length), length);
            if (nato)
            {
                // NATO: iki kalın metal halka ve geri katlanan ikinci kat
                foreach (float back in new[] { 0.30f, 0.62f }) Keeper("buckle", path, xc, length - back, Half(length - back), thick * 1.6f, 0.014f, 0.036f);
                return;
            }
            foreach (float back in new[] { 0.17f, 0.46f })
                Keeper("keeper", path, xc, length - back, Half(length - back), Thick(length - back), 0.013f, back < 0.3f ? 0.036f : 0.042f);
        }

        /// <summary>Derinin iki kenarı boyunca kabarık iplik dikişleri; kulpun dibinde ve toka katında enine birer sıra.</summary>
        private void Stitches(StrapPath path, float xc, Func<float, float> half, Func<float, float, float> height, float lead, float length, bool lower)
        {
            var thread = MeshFor("stitch", "", false);
            const float pitch = 0.062f, len = 0.042f, r = 0.0088f;
            void One(Vec3 a, Vec3 b, Vec3 up)
            {
                var t = (b - a).Normalized;
                var side = Vec3.Cross(up, t).Normalized;
                // Ortası kabarık, uçları deriye giren iplik
                var rings = new[] { 0f, 0.22f, 0.5f, 0.78f, 1f };
                int first = thread.VertexCount;
                foreach (float k in rings)
                {
                    float arch = 1f - (2f * k - 1f) * (2f * k - 1f);
                    var c = a + (b - a) * k + up * (r * (1.25f * arch - 0.55f));
                    float q = r * (0.55f + 0.45f * arch);
                    for (int j = 0; j < 4; j++)
                    {
                        double g = Math.PI * j / 3;
                        var o = side * (float)Math.Cos(g) + up * (float)Math.Sin(g);
                        thread.Add(c + o * q, o + up * 0.15f + t * ((2f * k - 1f) * 0.5f), 0f, 0f);
                    }
                }
                for (int i = 0; i < rings.Length - 1; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        int v = first + i * 4 + j;
                        var f = side * (float)Math.Cos(Math.PI * (j + 0.5) / 3) + up * (float)Math.Sin(Math.PI * (j + 0.5) / 3);
                        thread.Tri(v, v + 1, v + 4, f);
                        thread.Tri(v + 1, v + 5, v + 4, f);
                    }
            }
            float end = lower ? length - 0.11f : length - 0.03f;
            Vec3 Point(float d, int sx, float slant, out Vec3 up)
            {
                Vec3 dir;
                var c = path.At(d, out up, out dir);
                float hw = half(d), x = Math.Max(0.03f, hw * 0.84f);
                return new Vec3(xc + sx * x + slant, c.Y, c.Z) + up * height(x / hw, d);
            }
            for (float d = Math.Max(0.02f, lead - 0.15f); d + len < end; d += pitch)
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Vec3 u0, u1;
                    var a = Point(d, sx, -0.004f, out u0);
                    var b = Point(d + len, sx, 0.004f, out u1);
                    One(a, b, u0 + u1);
                }
            foreach (float d in lower ? new[] { lead + 0.09f } : new[] { lead + 0.09f, length - 0.30f })
            {
                Vec3 up, dir;
                var c = path.At(d, out up, out dir);
                float hw = half(d), span = hw * 0.84f;
                int m = Math.Max(4, (int)(2f * span / pitch));
                float step = 2f * span / m;
                for (int i = 0; i < m; i++)
                {
                    float x0 = -span + step * (i + 0.16f), x1 = x0 + step * 0.68f;
                    One(new Vec3(xc + x0, c.Y, c.Z) + up * height(x0 / hw, d), new Vec3(xc + x1, c.Y, c.Z) + up * height(x1 / hw, d), up);
                }
            }
        }

        /// <summary>İğneli toka: yuvarlatılmış çerçeve, mil ve hafif kavisli iğne.</summary>
        private void Buckle(StrapPath path, float xc, float half, float length)
        {
            Vec3 up, dir;
            var c = path.At(length, out up, out dir);
            var right = new Vec3(1f, 0f, 0f);
            var o = new Vec3(xc, c.Y, c.Z);
            float hw = half + 0.045f, len = 0.27f, round = 0.075f;
            // Çerçeve: arkası mil, önü yuvarlak köşeli
            var frame = new List<Vec3> { o - right * hw - dir * 0.012f };
            for (int i = 0; i <= 6; i++)
            {
                double a = Math.PI / 2 * i / 6;
                frame.Add(o - right * (hw - round + round * (float)Math.Cos(a)) + dir * (len - round + round * (float)Math.Sin(a)) + up * 0.012f);
            }
            for (int i = 6; i >= 0; i--)
            {
                double a = Math.PI / 2 * i / 6;
                frame.Add(o + right * (hw - round + round * (float)Math.Cos(a)) + dir * (len - round + round * (float)Math.Sin(a)) + up * 0.012f);
            }
            frame.Add(o + right * hw - dir * 0.012f);
            Tube("buckle", frame, false, up, 0.030f, 0.024f, 10);
            Cylinder("buckle", o - right * (hw + 0.014f), right, 0.019f, 2f * hw + 0.028f, 12);
            // İğne
            var pin = new List<Vec3>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                pin.Add(o + dir * (-0.01f + t * (len + 0.02f)) + up * (0.022f + 0.022f * (float)Math.Sin(Math.PI * t * 0.8f)));
            }
            Tube("buckle", pin, false, up, 0.019f, 0.012f, 8);
        }

        /// <summary>Kayış halkası: kesitin çevresini saran yuvarlak köşeli bant.</summary>
        private void Keeper(string material, StrapPath path, float xc, float d, float half, float thick, float wall, float reach)
        {
            Vec3 up, dir;
            var c = path.At(d, out up, out dir);
            var right = new Vec3(1f, 0f, 0f);
            var o = new Vec3(xc, c.Y, c.Z) + up * 0.004f;
            float hw = half + wall + 0.004f, hh = thick / 2f + wall + 0.016f, r = Math.Min(hh * 0.8f, 0.05f);
            var loop = new List<Vec3>();
            for (int q = 0; q < 4; q++)
            {
                float sx = q == 0 || q == 3 ? 1f : -1f, sy = q < 2 ? 1f : -1f;
                for (int i = 0; i <= 4; i++)
                {
                    double a = Math.PI / 2 * (q + i / 4.0);
                    loop.Add(o + right * (sx * (hw - r) + r * (float)Math.Cos(a)) + up * (sy * (hh - r) + r * (float)Math.Sin(a)));
                }
            }
            Tube(material, loop, true, dir, wall, reach, 8);
        }

        private static List<Vec3> Ellipse(Vec3 center, Vec3 a, Vec3 b, float ra, float rb, int seg)
        {
            var p = new List<Vec3>();
            for (int i = 0; i < seg; i++)
            {
                double t = Math.PI * 2 * i / seg;
                p.Add(center + a * (ra * (float)Math.Cos(t)) + b * (rb * (float)Math.Sin(t)));
            }
            return p;
        }

        /// <summary>
        /// Düzlemsel bir yol boyunca oval kesitli tel. normal: yolun düzleminin dikmesi; rIn: düzlem içindeki, rUp: dikme yönündeki yarıçap.
        /// </summary>
        private void Tube(string material, List<Vec3> pts, bool closed, Vec3 normal, float rIn, float rUp, int seg)
        {
            var mesh = MeshFor(material, "", material != "buckle");
            int n = pts.Count, first = mesh.VertexCount;
            var ins = new Vec3[n];
            for (int i = 0; i < n; i++)
            {
                Vec3 prev = pts[closed ? (i + n - 1) % n : Math.Max(0, i - 1)], next = pts[closed ? (i + 1) % n : Math.Min(n - 1, i + 1)];
                ins[i] = Vec3.Cross(normal, next - prev).Normalized;
                for (int j = 0; j <= seg; j++)
                {
                    double a = Math.PI * 2 * j / seg;
                    float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    mesh.Add(pts[i] + ins[i] * (rIn * ca) + normal * (rUp * sa), ins[i] * (ca / rIn) + normal * (sa / rUp), 0f, 0f);
                }
            }
            int rows = closed ? n : n - 1;
            for (int i = 0; i < rows; i++)
            {
                int k = (i + 1) % n;
                for (int j = 0; j < seg; j++)
                {
                    double a = Math.PI * 2 * (j + 0.5) / seg;
                    var f = (ins[i] + ins[k]) * ((float)Math.Cos(a) / rIn) + normal * (2f * (float)Math.Sin(a) / rUp);
                    int v = first + i * (seg + 1) + j, q = first + k * (seg + 1) + j;
                    mesh.Tri(v, v + 1, q, f);
                    mesh.Tri(v + 1, q + 1, q, f);
                }
            }
            if (closed) return;
            // Uçlar
            foreach (int i in new[] { 0, n - 1 })
            {
                var f = i == 0 ? pts[0] - pts[1] : pts[n - 1] - pts[n - 2];
                int o = mesh.Add(pts[i], f, 0f, 0f);
                for (int j = 0; j <= seg; j++) mesh.Add(mesh.Positions[first + i * (seg + 1) + j], f, 0f, 0f);
                for (int j = 0; j < seg; j++) mesh.Tri(o, o + 1 + j, o + 2 + j, f);
            }
        }
    }
}
