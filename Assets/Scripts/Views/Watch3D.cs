using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saatin 3 boyutlu modelini koddan kurar: kasa, bezel, kadran, akrep/yelkovan/saniye, kurma kolu, kulplar ve
    /// kayış (deri ya da çelik bilezik). Modelin renkleri ve özellikleri (dalgıç bezeli, kronograf, tarih, ay fazı,
    /// tırtıklı bezel, tourbillon, dijital ekran...) ile kusurları (kir, çizik, eski kayış, çatlak cam) görünür.
    /// Model yerel olarak +Y yönüne bakar (kadran üstte), saat 12 +Z yönündedir.
    /// </summary>
    public sealed class Watch3D
    {
        public GameObject Root { get; private set; }

        private Transform _hour, _minute, _second, _gmt, _tourbillon;
        private TextMesh _lcd, _date;
        private bool _stopped;

        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private System.Random _rng;

        private const float Scale = 1f;

        private bool _sweep;
        private string _dialText;
        private string _serial;

        /// <summary>
        /// dialText: kadrandaki marka yazısı (taklitte hatalı olabilir); sweep: saniye akıcı mı (otomatik) yoksa tik tak mı;
        /// serial: arka kapağa kazınan seri numarası. Boş bırakılırsa modelin orijinal değerleri kullanılır.
        /// </summary>
        public static Watch3D Build(WatchModel model, int defects, int seed, Transform parent, int layer,
            string dialText = null, bool? sweep = null, string serial = null)
        {
            var w = new Watch3D();
            w._sweep = sweep ?? Fakes.IsAutomatic(model);
            w._dialText = dialText ?? (string.IsNullOrEmpty(model.Brand) ? "" : UpperTr(model.Brand));
            w._serial = serial;
            w.Create(model, defects, seed, parent, layer);
            return w;
        }

        // ------------------------------------------------------------------
        //  Kurulum
        // ------------------------------------------------------------------

        private void Create(WatchModel model, int defects, int seed, Transform parent, int layer)
        {
            _rng = new System.Random(seed);
            var style = model.Style;
            string f = "," + style.Features + ",";
            bool Has(string k) => f.Contains("," + k + ",");

            bool square = style.Shape == CaseShape.Square;
            bool dirty = Repairs.Has(defects, WatchDefect.Kirli);
            bool scratched = Repairs.Has(defects, WatchDefect.Cizik);
            bool wornStrap = Repairs.Has(defects, WatchDefect.KayisEski);
            _stopped = Repairs.Has(defects, WatchDefect.Bozuk);

            Root = new GameObject("Watch3D");
            Root.transform.SetParent(parent, false);

            var caseColor = Theme.Hex(style.CaseColor);
            var dialColor = Theme.Hex(style.DialColor);
            var strapColor = Theme.Hex(style.StrapColor);
            bool plastic = style.Digital;
            float caseMetal = plastic ? 0.05f : 0.75f;
            float caseGloss = plastic ? 0.45f : 0.82f;
            if (dirty)
            {
                caseColor = Color.Lerp(caseColor, new Color(0.35f, 0.28f, 0.2f), 0.3f);
                dialColor = Color.Lerp(dialColor, new Color(0.4f, 0.32f, 0.22f), 0.25f);
                caseGloss *= 0.55f;
            }
            if (scratched) caseGloss *= 0.75f;

            var caseMat = Mat(caseColor, caseMetal, caseGloss);
            var dialMat = Mat(dialColor, 0.1f, 0.55f);
            float lum = dialColor.r * 0.299f + dialColor.g * 0.587f + dialColor.b * 0.114f;
            var inkColor = lum > 0.5f ? new Color(0.1f, 0.1f, 0.12f) : new Color(0.93f, 0.93f, 0.9f);
            var inkMat = Mat(inkColor, lum > 0.5f ? 0.2f : 0.6f, 0.8f);
            int seg = square ? 4 : 72;
            float start = square ? 45f : 0f;
            float k = square ? 1.27f : 1f; // köşegen: kare kasada köşe uzaklığı

            // Kasa ve kapak
            var caseProfile = Profile(k,
                0f, -0.30f, 0.70f, -0.30f, 0.86f, -0.24f, 0.98f, -0.14f, 1.0f, 0.02f, 0.97f, 0.14f, 0.82f, 0.14f);
            Lathe("Case", caseProfile, seg, start, 360f, square, caseMat);
            // Kapak ortasında hafif bir halka (arka kapak)
            var backMat = Mat(Color.Lerp(caseColor, Color.white, 0.15f), caseMetal, caseGloss);
            Lathe("Caseback", Profile(k, 0.55f, -0.305f, 0f, -0.305f), seg, start, 360f, square, backMat, flipDown: true);

            // Bezel
            uint bezel = style.Bezel;
            bool diver = Has("diver") || bezel != 0;
            var bezelProfile = Profile(k, 0.97f, 0.14f, 0.985f, 0.20f, 0.94f, 0.27f, 0.83f, 0.285f, 0.80f, 0.23f, 0.80f, 0.12f);
            if (style.Bezel2 != 0 && !square)
            {
                Lathe("BezelA", bezelProfile, 36, 0f, 180f, false, Mat(Theme.Hex(bezel), 0.3f, 0.85f));
                Lathe("BezelB", bezelProfile, 36, 180f, 180f, false, Mat(Theme.Hex(style.Bezel2), 0.3f, 0.85f));
            }
            else
            {
                var bm = bezel != 0 ? Mat(Theme.Hex(bezel), 0.3f, 0.85f) : caseMat;
                Lathe("Bezel", bezelProfile, seg, start, 360f, square, bm);
            }
            if (diver && !square)
            {
                var white = Mat(new Color(0.92f, 0.92f, 0.88f), 0.1f, 0.7f);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f;
                    if (i == 0)
                    {
                        var tri = Box("Pip", white, new Vector3(0.09f, 0.02f, 0.06f), Polar(0.9f, 0.285f, a));
                        tri.localRotation = Quaternion.Euler(0f, a + 45f, 0f);
                        continue;
                    }
                    var m = Box("BezelMark", white, new Vector3(0.025f, 0.015f, i % 3 == 0 ? 0.08f : 0.05f), Polar(0.89f, 0.282f, a));
                    m.localRotation = Quaternion.Euler(0f, a, 0f);
                }
            }
            if (Has("fluted") && !square)
            {
                for (int i = 0; i < 60; i++)
                {
                    float a = i * 6f;
                    var r = Box("Flute", caseMat, new Vector3(0.03f, 0.05f, 0.1f), Polar(0.905f, 0.255f, a));
                    r.localRotation = Quaternion.Euler(0f, a, 0f);
                }
            }

            // Kadran
            Lathe("Dial", Profile(k, 0.81f, 0.10f, 0f, 0.10f), seg, start, 360f, square, dialMat);
            float dialTop = 0.10f;
            float dialR = square ? 0.72f : 0.80f;

            if (Has("stripes"))
            {
                var stripe = Mat(Color.Lerp(dialColor, Color.white, 0.12f), 0.2f, 0.7f);
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * 0.2f;
                    float len = Mathf.Sqrt(Mathf.Max(0.01f, dialR * dialR - x * x)) * 2f * (square ? 1.1f : 1f);
                    Box("Stripe", stripe, new Vector3(0.09f, 0.004f, Mathf.Min(len, 1.5f)), new Vector3(x, dialTop + 0.002f, 0f));
                }
            }

            if (style.Digital)
            {
                // Dijital: koyu LCD ekran ve saat yazısı
                var lcdMat = Mat(new Color(0.62f, 0.68f, 0.56f), 0f, 0.5f);
                Box("LCD", lcdMat, new Vector3(1.0f, 0.01f, 0.55f), new Vector3(0f, dialTop + 0.006f, 0f));
                _lcd = Label("10:08", new Vector3(0f, dialTop + 0.015f, 0f), 0.09f, new Color(0.1f, 0.12f, 0.1f));
                if (!string.IsNullOrEmpty(_dialText))
                    Label(_dialText, new Vector3(0f, dialTop + 0.005f, 0.48f), 0.035f, inkColor);
            }
            else
            {
                // Saat çizgileri
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f;
                    bool big = i % 3 == 0;
                    var size = new Vector3(i == 0 ? 0.07f : 0.04f, 0.02f, big ? 0.15f : 0.1f);
                    var m = Box("Index", inkMat, size, Polar(dialR * 0.82f, dialTop + 0.01f, a));
                    m.localRotation = Quaternion.Euler(0f, a, 0f);
                }
                if (!string.IsNullOrEmpty(_dialText))
                    Label(_dialText, new Vector3(0f, dialTop + 0.005f, 0.33f), 0.045f, inkColor);
                Label(Fakes.IsAutomatic(model) ? "AUTOMATIC" : "QUARTZ", new Vector3(0f, dialTop + 0.005f, 0.22f), 0.022f, inkColor);
                if (diver) Label("200m", new Vector3(0f, dialTop + 0.005f, -0.3f), 0.028f, Theme.Hex(0xD9503F));

                if (Has("chrono"))
                {
                    var sub = Mat(Color.Lerp(dialColor, lum > 0.5f ? Color.black : Color.white, 0.18f), 0.1f, 0.5f);
                    foreach (var p in new[] { new Vector2(-0.36f, 0f), new Vector2(0.36f, 0f), new Vector2(0f, -0.36f) })
                    {
                        Disc("SubDial", sub, 0.17f, new Vector3(p.x, dialTop + 0.004f, p.y));
                        var h = Box("SubHand", inkMat, new Vector3(0.012f, 0.01f, 0.13f), new Vector3(p.x, dialTop + 0.012f, p.y + 0.06f));
                        h.localRotation = Quaternion.identity;
                    }
                    // Kronometre düğmeleri (saat 2 ve 4)
                    foreach (float a in new[] { 60f, 120f })
                    {
                        var push = Cylinder("Pusher", caseMat, new Vector3(0.09f, 0.05f, 0.09f), Polar(1.04f * (square ? 0.95f : 1f), 0.02f, a));
                        push.localRotation = Quaternion.Euler(0f, a, 90f);
                    }
                }
                if (Has("date"))
                {
                    var white = Mat(new Color(0.96f, 0.96f, 0.94f), 0f, 0.4f);
                    Box("DateWindow", white, new Vector3(0.13f, 0.01f, 0.1f), new Vector3(0.52f, dialTop + 0.006f, 0f));
                    _date = Label(DateTime.Now.Day.ToString(), new Vector3(0.52f, dialTop + 0.013f, 0f), 0.05f, Color.black);
                }
                if (Has("moon"))
                {
                    var night = Mat(Theme.Hex(0x1B2A5A), 0.2f, 0.7f);
                    Disc("MoonWindow", night, 0.16f, new Vector3(0f, dialTop + 0.004f, -0.4f));
                    var moon = Sphere("Moon", Mat(Theme.Hex(0xF5D36A), 0.6f, 0.8f), new Vector3(0.12f, 0.02f, 0.12f),
                        new Vector3(0.03f, dialTop + 0.012f, -0.4f));
                    moon.name = "Moon";
                }
                if (Has("tourbillon"))
                {
                    var hole = Mat(new Color(0.08f, 0.08f, 0.1f), 0f, 0.3f);
                    Disc("Aperture", hole, 0.2f, new Vector3(0f, dialTop + 0.003f, -0.42f));
                    var cage = new GameObject("Tourbillon").transform;
                    cage.SetParent(Root.transform, false);
                    cage.localPosition = new Vector3(0f, dialTop + 0.012f, -0.42f);
                    var gold = Mat(Theme.Hex(0xE8C060), 0.9f, 0.9f);
                    for (int i = 0; i < 3; i++)
                    {
                        var arm = Box("CageArm", gold, new Vector3(0.3f, 0.012f, 0.02f), Vector3.zero, cage);
                        arm.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
                    }
                    Disc("CageHub", gold, 0.04f, new Vector3(0f, 0.004f, 0f), cage);
                    _tourbillon = cage;
                }

                // Akrep, yelkovan, saniye (ve GMT)
                var handMat = Mat(inkColor, 0.6f, 0.85f);
                _hour = Hand("Hour", handMat, 0.07f, dialR * 0.5f, dialTop + 0.025f);
                _minute = Hand("Minute", handMat, 0.05f, dialR * 0.78f, dialTop + 0.04f);
                if (Has("gmt"))
                {
                    _gmt = Hand("GMT", Mat(Theme.Hex(0xD9503F), 0.2f, 0.8f), 0.025f, dialR * 0.75f, dialTop + 0.05f);
                }
                _second = Hand("Second", Mat(Theme.Hex(0xD9503F), 0.2f, 0.8f), 0.018f, dialR * 0.85f, dialTop + 0.06f, 0.18f);
                Disc("Cap", handMat, 0.05f, new Vector3(0f, dialTop + 0.07f, 0f));
            }

            // Arka kapak yazısı: marka ve seri numarası (saat çevrilince okunur)
            var engrave = Color.Lerp(caseColor, Color.black, 0.55f);
            if (!string.IsNullOrEmpty(_dialText)) BackLabel(_dialText, new Vector3(0f, -0.312f, 0.2f), 0.05f, engrave);
            if (!string.IsNullOrEmpty(_serial)) BackLabel("SN " + _serial, new Vector3(0f, -0.312f, -0.05f), 0.035f, engrave);
            BackLabel(Fakes.IsAutomatic(model) ? "AUTOMATIC" : "QUARTZ", new Vector3(0f, -0.312f, -0.25f), 0.03f, engrave);

            // Kurma kolu
            bool pilot = Has("pilot");
            float crownR = 0.98f * (square ? 0.92f : 1f);
            var crown = Cylinder("Crown", caseMat, new Vector3(pilot ? 0.24f : 0.16f, 0.07f, pilot ? 0.24f : 0.16f),
                new Vector3(crownR + 0.07f, -0.02f, 0f));
            crown.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Kulplar
            float lugZ = square ? 0.98f : 0.96f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                var lug = Box("Lug", caseMat, new Vector3(0.16f, 0.14f, 0.4f), new Vector3(sx * 0.45f, -0.06f, sz * lugZ));
                lug.localRotation = Quaternion.Euler(sz * 12f, 0f, 0f);
            }

            // Kayış
            bool bracelet = Has("bracelet");
            var strapCol = strapColor;
            if (wornStrap) strapCol = Color.Lerp(strapCol, new Color(0.45f, 0.4f, 0.33f), 0.45f);
            Strap(true, bracelet, strapCol, caseMat, wornStrap, caseMetal, caseGloss);
            Strap(false, bracelet, strapCol, caseMat, wornStrap, caseMetal, caseGloss);

            // Kusurlar
            if (dirty) Dirt(dialTop, dialR);
            if (scratched) Scratches(dialTop, dialR);
            if (_stopped) Cracks(dialTop, dialR);

            SetLayer(Root.transform, layer);
            UpdateTime(0f);
        }

        // ------------------------------------------------------------------
        //  Zaman
        // ------------------------------------------------------------------

        /// <summary>Akrebi/yelkovanı gerçek saate göre çevirir (bozuk saat 10:08'de durur).</summary>
        public void UpdateTime(float dt)
        {
            var now = DateTime.Now;
            double h, m, s;
            if (_stopped)
            {
                h = 10; m = 8; s = 37;
            }
            else
            {
                s = now.Second + now.Millisecond / 1000.0;
                m = now.Minute + s / 60.0;
                h = now.Hour % 12 + m / 60.0;
            }
            if (_hour != null) _hour.localRotation = Quaternion.Euler(0f, (float)(h * 30.0), 0f);
            if (_minute != null) _minute.localRotation = Quaternion.Euler(0f, (float)(m * 6.0), 0f);
            // Otomatik makinede saniye akıcı süzülür, pilli makinede saniyede bir atlar.
            if (_second != null) _second.localRotation = Quaternion.Euler(0f, (float)((_sweep ? s : Math.Floor(s)) * 6.0), 0f);
            if (_gmt != null) _gmt.localRotation = Quaternion.Euler(0f, (float)((now.Hour + m / 60.0) * 15.0), 0f);
            if (_tourbillon != null && !_stopped) _tourbillon.Rotate(0f, 60f * dt, 0f, Space.Self);
            if (_lcd != null) _lcd.text = _stopped ? "" : now.ToString("HH:mm");
        }

        public void Destroy()
        {
            foreach (var o in _owned) if (o != null) UnityEngine.Object.Destroy(o);
            _owned.Clear();
            if (Root != null) UnityEngine.Object.Destroy(Root);
        }

        // ------------------------------------------------------------------
        //  Parçalar
        // ------------------------------------------------------------------

        private void Strap(bool top, bool bracelet, Color color, Material caseMat, bool worn, float metal, float gloss)
        {
            float sz = top ? 1f : -1f;
            var pos = new Vector3(0f, -0.1f, sz * 1.12f);
            float angle = 0f;
            const int count = 15;
            const float len = 0.2f;
            int missing = worn && !top ? 3 : 0; // eski kayışın ucu kopmuş
            var leather = Mat(color, bracelet ? metal : 0f, bracelet ? gloss : (worn ? 0.05f : 0.3f));
            var center = bracelet ? Mat(Color.Lerp(color, Color.white, 0.2f), metal, Mathf.Min(1f, gloss + 0.1f)) : null;
            var hole = Mat(new Color(0.05f, 0.04f, 0.03f), 0f, 0.1f);
            var crack = Mat(Color.Lerp(color, new Color(0.85f, 0.8f, 0.7f), 0.5f), 0f, 0.05f);

            for (int i = 0; i < count - missing; i++)
            {
                var dir = new Vector3(0f, -Mathf.Sin(angle * Mathf.Deg2Rad), sz * Mathf.Cos(angle * Mathf.Deg2Rad));
                var c = pos + dir * (len / 2f);
                var rot = Quaternion.Euler(sz * angle, 0f, 0f);
                float width = 0.74f - (bracelet ? 0f : Mathf.Max(0, i - 8) * 0.025f);
                if (bracelet)
                {
                    // Bilezik: üç sıra baklava, aralarında küçük boşluk
                    var side = Box("Link", leather, new Vector3(width, 0.08f, len * 0.9f), c);
                    side.localRotation = rot;
                    var mid = Box("LinkMid", center, new Vector3(width * 0.36f, 0.09f, len * 0.92f), c + rot * new Vector3(0f, 0.006f, 0f));
                    mid.localRotation = rot;
                }
                else
                {
                    var piece = Box("Strap", leather, new Vector3(width, 0.07f, len * 1.03f), c);
                    piece.localRotation = rot;
                    if (!top && i >= 5 && i % 2 == 1 && i < 13)
                    {
                        var h = Cylinder("Hole", hole, new Vector3(0.05f, 0.01f, 0.05f), c + rot * new Vector3(0f, 0.035f, 0f));
                        h.localRotation = rot;
                    }
                    if (worn && i % 3 == 1)
                    {
                        var cr = Box("Wear", crack, new Vector3(width * 0.7f, 0.01f, 0.012f), c + rot * new Vector3(0.05f, 0.036f, 0f));
                        cr.localRotation = rot * Quaternion.Euler(0f, 15f, 0f);
                    }
                }
                if (top && i == count - 2 && !bracelet)
                {
                    // Toka
                    var buckle = Mat(Color.Lerp(Color.gray, Color.white, 0.4f), 0.9f, 0.85f);
                    var b = Box("Buckle", buckle, new Vector3(width + 0.08f, 0.05f, 0.05f), c + rot * new Vector3(0f, 0.03f, len * 0.45f));
                    b.localRotation = rot;
                }
                pos += dir * len;
                angle += i < 2 ? 4f : 12f;
            }
        }

        private void Dirt(float dialTop, float dialR)
        {
            var brown = Mat(new Color(0.32f, 0.23f, 0.13f), 0f, 0.05f);
            var dust = Mat(new Color(0.55f, 0.47f, 0.35f), 0f, 0.05f);
            for (int i = 0; i < 8; i++)
            {
                float a = (float)_rng.NextDouble() * 360f;
                float r = (float)_rng.NextDouble() * dialR * 0.85f;
                float s = 0.08f + (float)_rng.NextDouble() * 0.14f;
                var p = Polar(r, dialTop + 0.075f, a);
                Sphere("Dirt", i % 2 == 0 ? brown : dust, new Vector3(s, 0.012f, s * 0.8f), p);
            }
            // Kasanın yanında da kir
            for (int i = 0; i < 5; i++)
            {
                float a = (float)_rng.NextDouble() * 360f;
                Sphere("CaseDirt", brown, new Vector3(0.14f, 0.1f, 0.1f), Polar(0.97f, 0.05f, a));
            }
        }

        private void Scratches(float dialTop, float dialR)
        {
            var white = Mat(new Color(1f, 1f, 1f), 0f, 0.9f);
            for (int i = 0; i < 7; i++)
            {
                float a = (float)_rng.NextDouble() * 360f;
                float r = (float)_rng.NextDouble() * dialR * 0.7f;
                var s = Box("Scratch", white, new Vector3(0.008f, 0.004f, 0.2f + (float)_rng.NextDouble() * 0.3f), Polar(r, dialTop + 0.08f, a));
                s.localRotation = Quaternion.Euler(0f, (float)_rng.NextDouble() * 180f, 0f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = (float)_rng.NextDouble() * 360f;
                var s = Box("BezelScratch", white, new Vector3(0.006f, 0.004f, 0.12f), Polar(0.89f, 0.288f, a));
                s.localRotation = Quaternion.Euler(0f, a + 60f, 0f);
            }
        }

        private void Cracks(float dialTop, float dialR)
        {
            var dark = Mat(new Color(0.85f, 0.9f, 0.95f), 0f, 1f);
            var origin = new Vector3(0.25f, dialTop + 0.09f, 0.2f);
            for (int i = 0; i < 7; i++)
            {
                float ang = i * 51f + (float)_rng.NextDouble() * 20f;
                float l = 0.25f + (float)_rng.NextDouble() * 0.35f;
                var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                var c = Box("Crack", dark, new Vector3(0.012f, 0.006f, l), origin + dir * (l / 2f));
                c.localRotation = Quaternion.Euler(0f, ang, 0f);
            }
        }

        private Transform Hand(string name, Material mat, float width, float length, float y, float tail = 0.08f)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(Root.transform, false);
            pivot.localPosition = new Vector3(0f, y, 0f);
            float total = length + tail;
            Box(name + "Blade", mat, new Vector3(width, 0.012f, total), new Vector3(0f, 0f, (length - tail) / 2f), pivot);
            return pivot;
        }

        private TextMesh Label(string text, Vector3 pos, float height, Color color)
        {
            var font = UIKit.Font;
            if (font == null) return null;
            var go = new GameObject("Label");
            go.transform.SetParent(Root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // kadranın üstünde yatık, 12 yönüne okunur
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = height / 6.4f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            return tm;
        }

        private void BackLabel(string text, Vector3 pos, float height, Color color)
        {
            var tm = Label(text, pos, height, color);
            if (tm == null) return;
            // Alta bakar (arka kapak), yazının üstü saat 12 yönünde: saat ters çevrilince düz okunur.
            tm.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f);
        }

        private Transform Box(string name, Material mat, Vector3 size, Vector3 pos, Transform parent = null)
        {
            return Primitive(PrimitiveType.Cube, name, mat, size, pos, parent);
        }

        private Transform Cylinder(string name, Material mat, Vector3 size, Vector3 pos, Transform parent = null)
        {
            // Unity silindiri 2 birim yüksekliğindedir
            return Primitive(PrimitiveType.Cylinder, name, mat, new Vector3(size.x, size.y / 2f, size.z), pos, parent);
        }

        private Transform Sphere(string name, Material mat, Vector3 size, Vector3 pos, Transform parent = null)
        {
            return Primitive(PrimitiveType.Sphere, name, mat, size, pos, parent);
        }

        private void Disc(string name, Material mat, float radius, Vector3 pos, Transform parent = null)
        {
            Primitive(PrimitiveType.Cylinder, name, mat, new Vector3(radius * 2f, 0.004f, radius * 2f), pos, parent);
        }

        private Transform Primitive(PrimitiveType type, string name, Material mat, Vector3 scale, Vector3 pos, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            var t = go.transform;
            t.SetParent(parent != null ? parent : Root.transform, false);
            t.localPosition = pos;
            t.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return t;
        }

        private static Vector3 Polar(float r, float y, float angleDeg)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }

        private static Vector2[] Profile(float rScale, params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2] * rScale, xy[i * 2 + 1]);
            return p;
        }

        /// <summary>
        /// Profili (yarıçap, yükseklik) Y ekseni etrafında döndürerek yüzey kurar. Normaller profilin "dışına" bakar
        /// (profil eksenden dışarı ve yukarı doğru, saat yönünün tersine verilir). flipDown: tek parçalı alt yüzey.
        /// </summary>
        private void Lathe(string name, Vector2[] profile, int segments, float startDeg, float sweepDeg, bool flat, Material mat,
            bool flipDown = false)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < profile.Length - 1; i++)
            {
                var p0 = profile[i];
                var p1 = profile[i + 1];
                var t = p1 - p0;
                var n2 = new Vector2(t.y, -t.x).normalized;
                if (flipDown) n2 = new Vector2(0f, -1f);

                for (int j = 0; j < segments; j++)
                {
                    float a0 = (startDeg + sweepDeg * j / segments) * Mathf.Deg2Rad;
                    float a1 = (startDeg + sweepDeg * (j + 1) / segments) * Mathf.Deg2Rad;
                    var v00 = Rev(p0, a0);
                    var v01 = Rev(p0, a1);
                    var v10 = Rev(p1, a0);
                    var v11 = Rev(p1, a1);
                    Vector3 n0 = RevN(n2, a0), n1 = RevN(n2, a1);
                    if (flat)
                    {
                        var nf = RevN(n2, (a0 + a1) / 2f);
                        n0 = n1 = nf;
                    }
                    int b = verts.Count;
                    verts.Add(v00); norms.Add(n0);
                    verts.Add(v01); norms.Add(n1);
                    verts.Add(v10); norms.Add(n0);
                    verts.Add(v11); norms.Add(n1);
                    var mid = (n0 + n1).normalized;
                    AddTri(tris, verts, b, b + 2, b + 1, mid);
                    AddTri(tris, verts, b + 1, b + 2, b + 3, mid);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            _owned.Add(mesh);

            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
        }

        private static void AddTri(List<int> tris, List<Vector3> verts, int a, int b, int c, Vector3 normal)
        {
            var cross = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(cross, normal) < 0f)
            {
                int tmp = b;
                b = c;
                c = tmp;
            }
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }

        private static Vector3 Rev(Vector2 p, float a) => new Vector3(Mathf.Sin(a) * p.x, p.y, Mathf.Cos(a) * p.x);
        private static Vector3 RevN(Vector2 n, float a) => new Vector3(Mathf.Sin(a) * n.x, n.y, Mathf.Cos(a) * n.x).normalized;

        // ------------------------------------------------------------------
        //  Malzemeler
        // ------------------------------------------------------------------

        private static Material _base;

        private static Material BaseMaterial()
        {
            if (_base != null) return _base;
            _base = Resources.Load<Material>("Materials/Watch3D");
            if (_base == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
                if (shader != null) _base = new Material(shader);
            }
            return _base;
        }

        private Material Mat(Color color, float metallic, float smoothness)
        {
            string key = ColorUtility.ToHtmlStringRGB(color) + "|" + metallic.ToString("0.00") + "|" + smoothness.ToString("0.00");
            Material m;
            if (_materials.TryGetValue(key, out m)) return m;
            var b = BaseMaterial();
            m = b != null ? new Material(b) : new Material(Shader.Find("Sprites/Default"));
            m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            _materials[key] = m;
            _owned.Add(m);
            return m;
        }

        private static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        private static string UpperTr(string s) => UIKit.UpperTr(s);
    }
}
