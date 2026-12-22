using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Mini oyunların filmleri: dükkân temizliği, saat temizliği, pasta-polisaj, tamir, kovalamaca (Core/Mini'nin çizimleriyle).
    public static partial class Clips
    {
        private const float Tau = 6.2831853f, ToDeg = 57.29578f;

        // ------------------------------------------------------------------ dükkân temizliği

        private static Clip Clean()
        {
            var c = New("clean", "Dükkânı temizle", 7.6f).Note(0f, "Çekçeği yukarıdan aşağı çek").Note(3.6f, "Süpürgeyi gezdir, hepsini yutsun");
            const float cut = 3.5f;

            // Vitrin camı: arkasında saatler, üstünde dört şerit köpük; çekçek şeridi aşağı götürür
            c.Art("Mini/win_back", 880f, 1320f).Key(0f, 0f, -330f).Fade(cut, 0f);
            string[] watches = { Watch0, Watch1, Watch2, Watch1 };
            for (int i = 0; i < 4; i++) c.Watch(watches[i], 118f).Key(0f, -270f + i * 180f, 26f).Fade(cut, 0f);
            float[] wipe = { 0.8f, 2f, 9f, 9f };
            for (int i = 0; i < 4; i++)
            {
                var f = c.Art("Mini/foam", 190f, 937f);
                f.Cell = i;
                f.Cells = 4;
                float x = -284f + i * 189.3f;
                f.Key(0f, x, -358f, 1f, 0f, 0.97f);
                if (wipe[i] < 5f) f.Key(wipe[i], x, -358f, 1f, 0f, 0.97f).Key(wipe[i] + 0.9f, x, -958f, 1f, 0f, 0.97f);
                else f.Fade(cut, 0f);
            }
            var sq = c.Art("Mini/squeegee", 230f, 259f);
            sq.PivotY = 0.95f;
            var hand = c.Hand(0.1f, -284f, 60f);
            sq.Key(0f, -284f, 130f);
            for (int i = 0; i < 2; i++)
            {
                float x = -284f + i * 189.3f, t = wipe[i];
                sq.Key(t, x, 130f).Key(t + 0.9f, x, -250f).Key(t + 1.15f, x + (i == 0 ? 189.3f : 0f), i == 0 ? 130f : -250f);
                hand.Key(t, x, 20f, 1f, 12f).Key(t + 0.9f, x, -360f, 1f, 12f).Key(t + 1.15f, x + (i == 0 ? 189.3f : 0f), i == 0 ? 20f : -360f, 1f, 12f);
            }
            sq.Fade(cut - 0.1f, 0f);
            hand.Fade(cut - 0.1f, 0f);
            c.Icon("sparkle", 110f, 0xFFFFFF).Key(3f, -190f, 60f, 0.3f, 0f, 0f).Key(3.2f, -190f, 60f).Fade(cut, 0f);

            // Yer: süpürge tozu ve çöpü toplar
            Actor(c.Art("Mini/floor", 880f, 1320f), cut, 0f, -180f);
            float[] dustX = { -230f, -60f, 110f, 260f }, dustY = { 60f, 20f, 70f, 10f };
            float[] at = { 4.5f, 5f, 5.5f, 6f };
            string[] trash = { "trash_paper", "trash_leaf", "trash_wrapper", "trash_crumbs" };
            for (int i = 0; i < 4; i++)
            {
                Actor(c.Art("UI/shadow", 330f, 330f), cut, dustX[i], dustY[i], 0.6f).Key(at[i], dustX[i], dustY[i], 1f, 0f, 0.6f)
                    .Key(at[i] + 0.35f, dustX[i], dustY[i], 0.6f, 0f, 0f);
                Actor(c.Art("Minigame/" + trash[i], 92f, 84f), cut, dustX[i], dustY[i] - 10f).Key(at[i] - 0.1f, dustX[i], dustY[i] - 10f)
                    .Key(at[i] + 0.15f, dustX[i] + 20f, dustY[i] + 10f, 0.2f, 120f, 0f);
            }
            Actor(c.Art("Mini/cat_sleep", 170f, 156f), cut, 330f, 190f);
            var path = new List<ClipPose>();
            void Go(float t, float x, float y) => path.Add(new ClipPose { T = t, X = x, Y = y });
            Go(cut, -330f, -60f);
            Go(4.1f, -330f, -40f);
            for (int i = 0; i < 4; i++) Go(at[i], dustX[i], dustY[i]);
            Go(6.5f, 300f, -80f);
            Go(7.6f, 60f, -90f);
            // Hortum boğumları başlıkla gövde arasında; hepsi biraz geriden gelir
            for (int k = 9; k >= 0; k--)
            {
                float u = k / 9f;
                var part = k == 9 ? c.Art("Mini/vac_body", 190f, 253f) : c.Circle(30f, 0x262B31);
                if (k == 9) part.PivotY = 0.88f;
                float dx = u * (150f + 40f * (float)Math.Sin(u * 3.1f)), dy = -100f - u * 110f + (float)Math.Sin(u * 3.14f) * 46f, late = u * 0.16f;
                foreach (var q in path)
                {
                    float t = q.T <= cut ? q.T : Math.Min(c.Length, q.T + late);
                    if (q.T <= cut) part.Key(t, q.X + dx, q.Y + dy, 1f, k == 9 ? 24f : 0f, 0f).Key(t + 0.2f, q.X + dx, q.Y + dy, 1f, k == 9 ? 24f : 0f);
                    else part.Key(t, q.X + dx, q.Y + dy, 1f, k == 9 ? 24f : 0f);
                }
            }
            var pipe = c.Box(26f, 96f, 0x8A949D, 10f);
            var head = c.Art("Mini/vac_head", 230f, 138f);
            foreach (var q in path)
                foreach (var a in new[] { pipe, head })
                {
                    float y = q.Y + (a == pipe ? -66f : 0f);
                    if (q.T <= cut) a.Key(cut, q.X, y, 1f, 0f, 0f).Key(cut + 0.2f, q.X, y);
                    else a.Key(q.T, q.X, y);
                }
            var h2 = c.Hand(cut + 0.1f, -330f, -60f);
            foreach (var q in path) if (q.T > 3.95f && q.T < 6.6f) h2.Move(q.T, q.X, q.Y - 14f);
            h2.Fade(6.6f, 0f);
            c.Icon("sparkle", 150f, 0xFFE7A8).Key(6.4f, -170f, 90f, 0.3f, 0f, 0f).Key(6.7f, -170f, 90f).Key(7.5f, -170f, 90f, 0.8f, 40f, 0f);
            return c;
        }

        /// <summary>from anında belirir, orada durur.</summary>
        private static ClipActor Actor(ClipActor a, float from, float x, float y, float alpha = 1f) =>
            a.Key(from, x, y, 1f, 0f, 0f).Key(from + 0.2f, x, y, 1f, 0f, alpha);

        // ------------------------------------------------------------------ saat temizliği

        private static float SlotX(int i) => (i - 1) * 246f;

        private static Clip RepairClean()
        {
            var c = New("repair_clean", "Saati temizle", 8.2f).Note(0f, "Fırçayla tozu al").Note(2.7f, "Lekeye sprey sık").Note(5f, "Bezle sil");
            c.Art("Mini/clean_mat", 880f, 1320f).Key(0f, 0f, -10f);
            c.Art("UI/shadow", 420f, 420f).Key(0f, 8f, 60f, 1f, 0f, 0.7f);
            c.Watch(Watch0, 350f).Key(0f, 0f, 84f);
            c.Art("Mini/print1", 128f, 154f).Key(0f, -52f, 116f, 1f, 20f, 0.95f).Key(5.7f, -52f, 116f, 1f, 20f, 0.95f).Key(6.3f, -52f, 116f, 1f, 20f, 0f);
            c.Art("Mini/print2", 128f, 154f).Key(0f, 56f, 56f, 1f, -30f, 0.95f).Key(6.1f, 56f, 56f, 1f, -30f, 0.95f).Key(6.7f, 56f, 56f, 1f, -30f, 0f);
            float[] lintX = { -126f, 112f }, lintY = { 40f, 150f };
            for (int i = 0; i < 2; i++)
                c.Art("Mini/lint" + (i + 1), 130f, 110f).Key(0f, lintX[i], lintY[i]).Key(1.4f + i * 0.5f, lintX[i], lintY[i])
                    .Key(1.9f + i * 0.5f, lintX[i] + (i == 0 ? -120f : 120f), lintY[i] + 60f, 0.5f, 90f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float t = i == 0 ? 3.6f : 4.2f, x = i == 0 ? -52f : 56f, y = i == 0 ? 116f : 56f;
                c.Art("Mini/suds" + (i + 1), 190f, 190f).Key(t, x, y, 0.3f, 0f, 0f).Key(t + 0.25f, x, y, 1.05f).Key(5.6f + i * 0.4f, x, y)
                    .Key(6.2f + i * 0.4f, x, y, 0.7f, 0f, 0f);
            }

            // Tepsi: seçilen alet elde, gözü boş
            c.Art("Mini/tray3", 760f, 213f).Key(0f, 0f, -188f);
            float[] pick = { 0.7f, 2.8f, 5.1f, 9f };
            string[] art = { "Mini/t_brush", "Mini/t_spray", "Mini/t_cloth" }, name = { "FIRÇA", "SPREY", "BEZ" };
            for (int i = 0; i < 3; i++)
            {
                float x = SlotX(i);
                var glow = c.Box(214f, 168f, Gold, 20f).Key(0f, x, -182f, 1f, 0f, 0f).Key(pick[i], x, -182f, 1f, 0f, 0f).Key(pick[i] + 0.12f, x, -182f, 1f, 0f, 0.35f);
                if (i < 2) glow.Fade(pick[i + 1], 0f, 0.1f);
                var rest = c.Art(art[i], 150f, 128f).Key(0f, x, -168f).Key(pick[i], x, -168f).Key(pick[i] + 0.1f, x, -168f, 1f, 0f, 0f);
                if (i < 2) rest.Key(pick[i + 1] + 0.1f, x, -168f, 1f, 0f, 0f).Key(pick[i + 1] + 0.3f, x, -168f);
                c.Text(name[i], 28, White, 200f).Key(0f, x, -248f);
            }
            var hand = c.Hand(0.1f, SlotX(0), -190f);
            hand.Press(0.6f);
            var brush = c.Art(art[0], 158f, 270f);
            brush.PivotY = 0.06f;
            brush.Key(0.7f, SlotX(0), -210f, 0.6f, 0f, 0f).Key(0.8f, SlotX(0), -200f, 0.7f, -20f).Key(1.2f, -150f, 20f, 1f, -28f);
            brush.Scrub(1.25f, 1.75f, -150f, 20f, -100f, 60f, 2).Key(1.9f, 90f, 130f, 1f, -28f).Scrub(1.95f, 2.4f, 90f, 130f, 140f, 170f, 2).Fade(2.45f, 0f);
            hand.Key(1.2f, -110f, 100f, 1f, 12f).Scrub(1.25f, 1.75f, -110f, 100f, -60f, 140f, 2).Key(1.9f, 130f, 210f, 1f, 12f)
                .Scrub(1.95f, 2.4f, 130f, 210f, 180f, 250f, 2).Move(2.72f, SlotX(1), -190f).Press(2.74f);
            var spray = c.Art(art[1], 156f, 240f);
            spray.PivotX = 0.06f;
            spray.PivotY = 0.83f;
            spray.Key(2.8f, SlotX(1), -200f, 0.7f, 0f, 0f).Key(2.9f, SlotX(1), -190f, 0.8f).Key(3.45f, 40f, 90f).Press(3.5f, 0.94f).Key(4.05f, 150f, 30f)
                .Press(4.1f, 0.94f).Fade(4.7f, 0f);
            hand.Key(3.45f, 110f, 20f, 1f, 12f).Press(3.5f).Key(4.05f, 220f, -40f, 1f, 12f).Press(4.1f).Hold(4.6f).Move(5.02f, SlotX(2), -190f).Press(5.04f);
            var cloth = c.Art(art[2], 210f, 173f);
            cloth.Key(5.1f, SlotX(2), -180f, 0.7f, 0f, 0f).Key(5.2f, SlotX(2), -170f, 0.8f).Key(5.6f, -80f, 120f, 1f, -8f)
                .Scrub(5.65f, 7f, -80f, 120f, 80f, 50f, 3).Fade(7.2f, 0f);
            hand.Key(5.6f, -60f, 90f, 1f, 12f).Scrub(5.65f, 7f, -60f, 90f, 100f, 20f, 3).Fade(7.2f, 0f);
            c.Tap(0.7f, SlotX(0), -185f);
            c.Tap(2.85f, SlotX(1), -185f);
            c.Tap(3.55f, -30f, 100f);
            c.Tap(4.15f, 80f, 40f);
            c.Tap(5.15f, SlotX(2), -185f);
            c.Icon("sparkle", 130f, 0xFFF6C8).Key(7.1f, 120f, 170f, 0.3f, 0f, 0f).Key(7.35f, 120f, 170f, 1.1f).Key(8.1f, 120f, 170f, 0.9f, 30f, 0f);
            return c.Fit(7.8f);
        }

        // ------------------------------------------------------------------ pasta-polisaj

        private static Clip RepairPolish()
        {
            var c = New("repair_polish", "Çiziği parlat", 7.4f).Note(0f, "Basılı tut, çizik silinsin").Note(2.5f, "Yeşildeyken bırak!");
            const float home = 64f, dip = 0f, wheel = -272f;
            const float down0 = 0.9f, up0 = 2.9f, down1 = 4.2f, up1 = 6.2f;
            c.Art("Mini/pol_bench", 1000f, 1500f).Key(0f, 0f, -170f);
            float[,] move = { { 0f, home }, { down0, home }, { down0 + 0.25f, dip }, { up0, dip }, { up0 + 0.25f, home }, { down1, home }, { down1 + 0.25f, dip }, { up1, dip }, { up1 + 0.25f, home } };
            void Ride(ClipActor a, float dy, float rot0, float rot1, float rot2)
            {
                for (int i = 0; i < move.GetLength(0); i++)
                {
                    float r = i < 4 ? rot0 : i < 8 ? rot1 : rot2;
                    a.Key(move[i, 0] + (i == 4 || i == 8 ? 0.15f : 0f), 0f, move[i, 1] + dy, 1f, r);
                }
            }
            var arm = c.Art("Mini/pol_arm", 120f, 420f);
            arm.PivotY = 0f;
            Ride(arm, 104f, 0f, 0f, 0f);

            // Saat kafası ve kenarındaki iki çizik; ilki silinince saat döner, ikincisi alta gelir
            const float r1 = 104f;
            Ride(c.Art("StrapGame/" + Watch0 + "_head", 290f, 290f), 0f, 0f, 130f, 250f);
            for (int i = 0; i < 2; i++)
            {
                var s = c.Art("Mini/scratch_deep", 110f, 46f);
                s.PivotY = 0.5f + r1 / 46f; // saatin ortasından r1 uzakta, onunla döner
                float from = i == 0 ? down0 + 0.4f : down1 + 0.4f, to = i == 0 ? up0 - 0.3f : up1 - 0.3f, off = i == 0 ? 0f : -130f;
                float y0 = home, y1 = dip;
                s.Key(0f, 0f, y0, 1f, off);
                if (i == 1) s.Key(down0, 0f, y0, 1f, off).Key(down0 + 0.25f, 0f, y1, 1f, off).Key(up0, 0f, y1, 1f, off).Key(up0 + 0.4f, 0f, y0, 1f, off + 130f);
                float d = i == 0 ? down0 : down1;
                s.Key(d, 0f, y0, 1f, 0f).Key(d + 0.25f, 0f, y1, 1f, 0f).Key(from, 0f, y1, 1f, 0f).Key(to, 0f, y1, 1f, 0f, 0f);
            }
            var disc = c.Art("Mini/pol_wheel", 460f, 460f);
            disc.Linear = true;
            disc.Key(0f, 0f, wheel).Key(c.Length, 0f, wheel, 1f, -c.Length * 520f);

            // Kıvılcımlar (saat çarka değerken)
            for (int i = 0; i < 14; i++)
            {
                float t0 = i < 7 ? down0 + 0.3f + i * 0.24f : down1 + 0.3f + (i - 7) * 0.24f, side = i % 2 == 0 ? 1f : 0.55f;
                var sp = c.Circle(i % 3 == 0 ? 16f : 11f, i % 2 == 0 ? 0xFFD05A : 0xFF9A3A);
                sp.Linear = true;
                sp.Key(t0, 10f, -46f, 1f, 0f, 0f).Key(t0 + 0.02f, 10f, -46f).Key(t0 + 0.22f, 130f * side, 10f + 24f * (i % 4))
                    .Key(t0 + 0.42f, 230f * side, -30f - 10f * (i % 3), 0.5f, 0f, 0f);
            }

            // Yarım daire gösterge: kahverengi, yeşil, kırmızı; ibre basılı tutunca ilerler
            const float gr = 192f;
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < 25; i++)
                {
                    float u = i / 24f, a = 3.3f - u * 3.46f;
                    int color = u >= 0.6f && u <= 0.82f ? u >= 0.67f && u <= 0.76f ? 0x8CF0AE : 0x3FA563 : u > 0.82f ? 0xC8423A : 0x6B5543;
                    c.Box(layer == 0 ? 52f : 34f, layer == 0 ? 42f : 31f, layer == 0 ? 0x120C08 : color, layer == 0 ? 12f : 2f)
                        .Key(0f, (float)Math.Cos(a) * gr, home + (float)Math.Sin(a) * gr, 1f, a * ToDeg);
                }
            var needle = c.Box(66f, 13f, 0xFFFFFF, 6f);
            void Point(float t, float u)
            {
                float a = 3.3f - u * 3.46f;
                needle.Key(t, (float)Math.Cos(a) * gr, home + (float)Math.Sin(a) * gr, 1f, a * ToDeg);
            }
            needle.Linear = true;
            foreach (float s in new[] { down0, down1 })
            {
                Point(s - (s == down0 ? s : 0.4f), 0.01f);
                for (int i = 0; i <= 14; i++) Point(s + 0.2f + i / 14f * 1.8f, 0.01f + 0.7f * i / 14f);
                for (int i = 1; i <= 6; i++) Point(s + 2f + 0.3f + i * 0.06f, 0.71f * (1f - i / 6f) + 0.01f);
            }

            var hand = c.Hand(0.2f, 220f, -190f);
            foreach (float s in new[] { down0, down1 })
                hand.Key(s - 0.1f, 220f, -190f, 1f, 12f).Key(s, 220f, -190f, 0.84f, 12f).Key(s + 2f, 220f, -190f, 0.84f, 12f).Key(s + 2.12f, 220f, -170f, 1.05f, 12f);
            hand.Fade(6.7f, 0f);
            c.Tap(down0, 220f, -190f);
            c.Tap(down1, 220f, -190f);
            foreach (float t in new[] { up0 + 0.1f, up1 + 0.1f })
                c.Icon("star", 80f, 0xFFFFFF).Key(t, 0f, home - 90f, 0.2f, 0f, 0f).Key(t + 0.2f, 0f, home - 90f, 1.2f, 30f).Key(t + 0.7f, 0f, home - 60f, 0.8f, 60f, 0f);
            return c;
        }

        // ------------------------------------------------------------------ tamir

        private static Clip RepairMovement()
        {
            var c = New("repair_movement", "Makineyi tamir et", 9.6f).Note(0f, "Kırık çarka dokun, çıksın").Note(1.8f, "Rengi aynı yuvaya sürükle")
                .Note(4.6f, "Kurma kolunu çevir").Note(6.8f, "Çizgiyi dümdüz yap");
            c.Back = 0x1F3B34;
            c.Art("Minigame/strap_mat", 1000f, 900f).Key(0f, 0f, 0f);

            // Plaka ve çarklar (MiniRepair'in dizilişlerinden biri)
            const float ps = 0.43f, grow = 1.463f, py = 74f;
            float[] train = { -138.8f, 131f, 34f, 184.7f, 183.7f, 22f, 278.1f, -18.1f, 16f, 96.8f, -201f, 28f, -122.6f, -237.6f, 10f };
            c.Art("Mini/mv_dark", 960f * ps, 970f * ps).Key(0f, 0f, py);
            var angle = new float[5];
            for (int i = 1; i < 5; i++)
            {
                float phi = (float)Math.Atan2(train[i * 3 + 1] - train[i * 3 - 2], train[i * 3] - train[i * 3 - 3]);
                float n = train[i * 3 + 2], m = train[i * 3 - 1];
                angle[i] = phi + Tau / 2f - Tau / n * (0.5f - (phi - angle[i - 1]) * m / Tau);
            }
            const float run = 5.4f; // kurulunca çalışır
            ClipActor Gear(string art, int i, float size) => c.Art(art, size * grow * ps, size * grow * ps);
            void Spin(ClipActor a, int i, float x, float y)
            {
                float dir = i % 2 == 0 ? -1f : 1f, turns = 40f * 34f / train[i * 3 + 2];
                a.Hold(run).Key(run + 0.01f, x, y, 1f, -angle[i] * ToDeg).Key(c.Length, x, y, 1f, -angle[i] * ToDeg + dir * turns);
            }
            float Px(int i) => train[i * 3] * ps;
            float Py(int i) => py - train[i * 3 + 1] * ps;
            float[] width = { 304f, 270f / 1.3f, 208f / 1.3f, 333f / 1.3f };
            string[] teeth = { "", "22", "16", "28" };
            Spin(Gear("Mini/mv_barrel", 0, width[0]).Key(0f, Px(0), Py(0)), 0, Px(0), Py(0));
            for (int i = 1; i < 4; i++) Gear("Mini/gs" + teeth[i], i, width[i]).Key(0f, Px(i), Py(i), 1f, -angle[i] * ToDeg);
            var bal = c.Art("Watch3D/cal_altin_balance", 184f * grow * ps, 184f * grow * ps).Key(0f, Px(4), Py(4)).Hold(run);
            for (int i = 1; run + i * 0.22f < c.Length; i++) bal.Key(run + i * 0.22f, Px(4), Py(4), 1f, i % 2 == 0 ? -70f : 70f);

            // Alt panel: tepsi, sonra kurma kolu, sonra ayar cihazı
            const float ty = -206f;
            c.Art("Mini/tray3", 640f, 179f).Key(0f, 0f, ty).Key(4.2f, 0f, ty).Key(4.6f, 0f, ty - 190f);
            float[] slot = { -207f, 0f, 207f };
            int[] order = { 3, 1, 2 };                 // tepsideki sıra: altın, bakır, gümüş
            float[] grab = { 2.3f, 3.1f, 3.8f };
            var hand = c.Hand(0.3f, Px(3), Py(3) - 6f);
            hand.Press(0.95f);
            c.Tap(1f, Px(3), Py(3));
            for (int k = 0; k < 3; k++)
            {
                int i = order[k];
                float small = 86f / (width[i] * grow * ps), a = -angle[i] * ToDeg;
                var g = Gear("Mini/g" + teeth[i], i, width[i]).Key(0f, slot[k], ty + 8f, small, a + 40f).Key(grab[k], slot[k], ty + 8f, small, a + 40f)
                    .Key(grab[k] + 0.5f, Px(i), Py(i), 1f, a).Key(grab[k] + 0.6f, Px(i), Py(i), 1.1f, a).Key(grab[k] + 0.7f, Px(i), Py(i), 1f, a);
                Spin(g, i, Px(i), Py(i));
                hand.Move(grab[k] - 0.04f, slot[k], ty).Hold(grab[k]).Move(grab[k] + 0.5f, Px(i), Py(i) - 8f);
            }
            // Kırık çark: dokununca uçar
            float ka = -angle[3] * ToDeg;
            Gear("Mini/gb28", 3, width[3]).Key(0f, Px(3), Py(3), 1f, ka).Key(0.5f, Px(3), Py(3), 1.05f, ka + 3f).Key(1f, Px(3), Py(3), 1f, ka)
                .Key(1.35f, Px(3) + 190f, Py(3) + 60f, 1f, ka - 160f).Key(1.8f, Px(3) + 330f, Py(3) - 640f, 1f, ka - 460f);
            foreach (var tag in new[] { c.Box(150f, 52f, 0xD8483E, 16f), c.Text("KIRIK", 32, 0xFFFFFF, 150f) })
                tag.Key(0f, Px(3) + 130f, Py(3) + 66f).Fade(1f, 0f, 0.1f);

            // Kurma
            c.Art("Mini/wind_box", 700f, 204f).Key(4.2f, 0f, ty - 220f).Key(4.6f, 0f, ty).Key(6.5f, 0f, ty).Key(6.8f, 0f, ty - 240f);
            float cx = 102f, cy = ty + 24f;
            void Panel(ClipActor a, float x, float y) =>
                a.Key(4.2f, x, y - 220f).Key(4.6f, x, y).Key(6.5f, x, y).Key(6.8f, x, y - 240f);
            Panel(c.Art("Mini/crown_body", 392f, 119f), cx, cy);
            for (int i = 0; i < 13; i++)
            {
                var rib = c.Box(9f, 74f, 0x6A4710, 3f);
                float baseA = -1.35f + i * 0.225f;
                rib.Key(4.2f, cx + (float)Math.Sin(baseA) * 188f, cy - 220f).Key(4.6f, cx + (float)Math.Sin(baseA) * 188f, cy);
                for (int s = 0; s <= 24; s++)
                {
                    float t = 4.9f + s * 1.5f / 24f, sway = (float)Math.Sin((t - 4.9f) / 1.5f * Tau * 2f) * 0.11f;
                    rib.Key(t, cx + (float)Math.Sin(baseA + sway) * 188f, cy);
                }
                rib.Key(6.5f, cx + (float)Math.Sin(baseA) * 188f, cy).Key(6.8f, cx + (float)Math.Sin(baseA) * 188f, cy - 240f);
            }
            Panel(c.Art("Mini/crown_shade", 392f, 119f), cx, cy);
            var needle = c.Box(56f, 8f, 0x2A1408, 4f);
            needle.PivotX = 0.1f;
            float nx = -237f, ny = ty - 3f;
            needle.Key(4.2f, nx, ny - 220f, 1f, 200f).Key(4.6f, nx, ny, 1f, 200f).Key(4.9f, nx, ny, 1f, 200f).Key(6.4f, nx, ny, 1f, -20f).Key(6.5f, nx, ny, 1f, -20f)
                .Key(6.8f, nx, ny - 240f, 1f, -20f);
            hand.Move(4.85f, cx, cy - 10f).Scrub(4.9f, 6.4f, cx, cy - 10f, cx + 110f, cy - 10f, 2);

            // Ayar: noktalı çizgi eğikken kol kayınca düzelir
            const float my = -168f;
            c.Art("Mini/tg_box", 680f, 292f).Key(6.5f, 0f, my - 320f).Key(6.9f, 0f, my);
            for (int i = 0; i < 26; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = -290f + i * 23.2f, slope = (i - 12.5f) * 3.6f;
                    var dot = c.Circle(9f, 0x7CFFB0);
                    dot.Key(6.8f, x, my + 36f + s * 16f - slope, 1f, 0f, 0f).Key(7f, x, my + 36f + s * 16f - slope).Key(7.4f, x, my + 36f + s * 16f - slope)
                        .Key(8.6f, x, my + 36f + s * 16f);
                }
            c.Art("Mini/tg_knob", 86f, 89f).Key(6.5f, -190f, my - 416f).Key(6.9f, -190f, my - 96f).Key(7.4f, -190f, my - 96f).Key(8.6f, 110f, my - 96f);
            hand.Move(7.3f, -190f, my - 104f).Hold(7.4f).Move(8.6f, 110f, my - 104f).Fade(8.8f, 0f);
            // El hep en üstte
            c.Actors.Remove(hand);
            c.Actors.Add(hand);
            c.Icon("check", 130f, 0x8FE3A4).Key(8.7f, 320f, 120f, 0.3f, 0f, 0f).Key(8.95f, 320f, 120f, 1.1f).Key(9.1f, 320f, 120f);
            return c.Fit(8f);
        }

        // ------------------------------------------------------------------ kovalamaca

        /// <summary>Koşucunun t anındaki yeri (ayak bastığı nokta, y yukarı) ve duruşu.</summary>
        private struct RunnerAt
        {
            public float X, Y, Phase, Alpha;
            public MiniChase.Pose Pose;
        }

        /// <summary>Eklemli koşucu: her parça ayrı oyuncudur, saniyede 20 kare anahtarla hareket eder.</summary>
        private static void Runner(Clip c, string art, float scale, float from, float to, Func<float, RunnerAt> path)
        {
            ClipActor Part(string name, float bx, float by, float w, float h, bool back)
            {
                var a = c.Art(art + name, w * scale, h * scale);
                a.PivotX = -bx / w;
                a.PivotY = 1f + by / h;
                a.Linear = true;
                if (back) a.Color = 0xB8B8B8;
                return a;
            }
            ClipActor ArmL(bool back) => Part("_armL", -26f, -18f, 56f, 108f, back);
            ClipActor ArmU(bool back) => Part("_armU", -24f, -20f, 48f, 96f, back);
            ClipActor LegL(bool back) => Part("_legL", -30f, -20f, 94f, 130f, back);
            ClipActor LegU(bool back) => Part("_legU", -30f, -24f, 60f, 120f, back);
            ClipActor armBl = ArmL(true), armBu = ArmU(true), legBl = LegL(true), legBu = LegU(true), legAl = LegL(false), legAu = LegU(false);
            var head = Part("_head", -52f, -104f, 126f, 120f, false);
            var torso = Part("_torso", -60f, -140f, 118f, 160f, false);
            ClipActor armAl = ArmL(false), armAu = ArmU(false);

            int n = (int)Math.Round((to - from) * 20f);
            for (int i = 0; i <= n; i++)
            {
                float t = from + (to - from) * i / n;
                var at = path(t);
                var q = MiniChase.Bend(at.Pose, at.Phase);
                // (x,y): kalçaya göre, y aşağı; açı saat yönünde
                void Put(ClipActor a, float x, float y, float deg) => a.Key(t, at.X + x * scale, at.Y + (q.Hip - y) * scale, 1f, -deg, at.Alpha);
                float lean = q.Lean / ToDeg, sx = (float)Math.Sin(lean) * 104f, sy = -(float)Math.Cos(lean) * 104f;
                void Limb(ClipActor up, ClipActor low, float x, float y, float a, float bend, float length)
                {
                    float r = a / ToDeg;
                    Put(low, x + (float)Math.Sin(r) * length, y + (float)Math.Cos(r) * length, -a + bend);
                    Put(up, x, y, -a);
                }
                Limb(armBu, armBl, sx, sy, q.ArmB, -q.ElbowB, 54f);
                Limb(legBu, legBl, 0f, 0f, q.ThighB, q.KneeB, 72f);
                Limb(legAu, legAl, 0f, 0f, q.ThighA, q.KneeA, 72f);
                float cs = (float)Math.Cos(lean), sn = (float)Math.Sin(lean);
                Put(head, 4f * cs + 118f * sn, 4f * sn - 118f * cs, q.Lean * 0.25f + q.Head);
                Put(torso, 0f, 0f, q.Lean);
                Limb(armAu, armAl, sx, sy, q.ArmA, -q.ElbowA, 54f);
            }
        }

        private static Clip Chase()
        {
            var c = New("chase", "Hırsızı yakala", 7.6f).Note(0f, "Dokun: zıpla").Note(2.6f, "Aşağı kaydır: altından kay").Note(5f, "Yetişince dokun, yakala!");
            const float roof = -96f, speed = 430f, hero = -210f;
            const float grab = 6.1f; // yakalama anı: koşu da zemin de durur
            c.Art("Mini/sky", 900f, 1333f).Key(0f, 0f, 250f);
            ClipActor Roll(string art, float w, float h, float x, float y, float v)
            {
                var a = c.Art(art, w, h);
                a.Linear = true;
                return a.Key(0f, x, y).Key(grab, x - v * grab, y).Key(grab + 0.3f, x - v * (grab + 0.15f), y);
            }
            for (int i = 0; i < 2; i++) Roll("Mini/skyline", 1100f, 285f, 110f + i * 1098f, -30f, 34f);
            for (int i = 0; i < 3; i++) Roll("Mini/midtown", 1000f, 383f, 60f + i * 998f, -190f, 130f);
            // Çatılar: iki bina arasında boşluk (ilk zıplayış)
            const float tile = 238f, tall = 770f;
            float x0 = -560f, gapAt = 1.45f; // boşluğun koşucuya geldiği an
            int first = 6;
            float start2 = hero + speed * gapAt + 100f;
            x0 = hero + speed * gapAt - 60f - first * tile;
            string[] face = { "Mini/facade_sari", "Mini/facade_mavi" };
            for (int i = 0; i < first; i++) Roll(face[0], tile, tall, x0 + (i + 0.5f) * tile, roof - tall / 2f, speed);
            for (int i = 0; i < 14; i++) Roll(face[1], tile, tall, start2 + (i + 0.5f) * tile, roof - tall / 2f, speed);
            // Çamaşır ipi (altından kayılır)
            const float slideAt = 3.7f;
            Roll("Mini/ob_laundry", 330f, 258f, hero + speed * slideAt, roof + 126f, speed);

            RunnerAt At(float x, float y, float phase, MiniChase.Pose pose) => new RunnerAt { X = x, Y = y, Phase = phase, Alpha = 1f, Pose = pose };
            float Hop(float t, float at, float len, float high)
            {
                float u = (t - at) / len;
                return u <= 0f || u >= 1f ? 0f : 4f * u * (1f - u) * high;
            }
            Runner(c, "Mini/r_thief", 0.62f, 0f, c.Length, t =>
            {
                // Hırsız önde; sona doğru yetişilir, yakalanınca yere düşer
                float x = t < 4.6f ? 250f : t < grab ? 250f - (t - 4.6f) / (grab - 4.6f) * 130f : 120f - Math.Min(1f, (t - grab) / 0.3f) * 20f;
                if (t >= grab + 0.2f) return At(x, roof, 0f, MiniChase.Pose.Down);
                float y = Hop(t, 0.42f, 0.7f, 120f), slide = slideAt - 460f / speed;
                bool low = t > slide - 0.3f && t < slide + 0.42f;
                return At(x, roof + y, 1.4f + t * 11f, y > 0f ? MiniChase.Pose.Jump : low ? MiniChase.Pose.Slide : MiniChase.Pose.Run);
            });
            Runner(c, "Mini/r_player", 0.62f, 0f, c.Length, t =>
            {
                if (t >= grab - 0.35f)
                {
                    float u = Math.Min(1f, (t - grab + 0.35f) / 0.5f);
                    return t < grab + 0.35f ? At(hero + 200f * u, roof + Hop(t, grab - 0.35f, 0.6f, 60f), 0f, MiniChase.Pose.Dive)
                        : At(hero + 200f, roof, 0f, MiniChase.Pose.Win);
                }
                float y = Hop(t, 1.2f, 0.75f, 130f);
                bool low = t > slideAt - 0.42f && t < slideAt + 0.4f;
                return At(hero, roof + y, t * 11f, y > 0f ? MiniChase.Pose.Jump : low ? MiniChase.Pose.Slide : MiniChase.Pose.Run);
            });
            c.Hand(0.5f, 130f, -200f).Press(1.1f).Fade(1.8f, 0f);
            c.Tap(1.18f, 130f, -200f);
            c.Hand(2.5f, 130f, -60f).Hold(3f).Move(3.35f, 130f, -210f).Fade(3.6f, 0f);
            c.Box(330f, 92f, 0xF5CD4E, 34f).Key(4.9f, 190f, -200f, 0.8f, 0f, 0f).Key(5.1f, 190f, -200f, 1.06f).Key(5.4f, 190f, -200f).Fade(grab, 0f);
            c.Text("YAKALA!", 50, 0x3A2508, 330f).Key(4.9f, 190f, -200f, 0.8f, 0f, 0f).Key(5.1f, 190f, -200f, 1.06f).Key(5.4f, 190f, -200f).Fade(grab, 0f);
            c.Hand(4.9f, 220f, -210f).Press(5.6f).Fade(grab, 0f);
            c.Tap(5.7f, 220f, -210f);
            for (int i = 0; i < 3; i++)
            {
                float x = 70f + i * 60f, t = grab + 0.35f + i * 0.08f;
                c.Icon("star", 46f, 0xFFFFFF).Key(t, x, roof + 120f, 0.2f, 0f, 0f).Key(t + 0.2f, x, roof + 150f, 1.1f).Key(7.6f, x, roof + 160f, 1f, 60f);
            }
            return c;
        }
    }
}
