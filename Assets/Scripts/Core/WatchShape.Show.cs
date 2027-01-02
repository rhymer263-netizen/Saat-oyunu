using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Ultra lüks saatlerin çalışan parçaları (gösteri düğmesi, WatchShow): dönen rulet çarkı ve topu, pistonlar, piyano
    /// tuşları, müzik silindirleri, perde, fırıldak tourbillonlar, ters dönen gövde ve ışıklar. Parçalar saatin üstünde
    /// hep durur; ışıklar gösteri başlayana kadar görünmez. Çizimleri watch-show.js üretir, hareketi WatchShow verir.
    /// </summary>
    public sealed partial class WatchShape
    {
        /// <summary>Çalışan parçaların dokusu; gösterisi olmayan saatte null.</summary>
        public string ShowTexture;

        /// <summary>Ters yüzün dönen gövdesi: kasa, kadran ve makine bunun altındadır, kayış dışarıda kalır.</summary>
        public const string BodyPivot = "govde";

        /// <summary>O an kurulan parçaların bağlandığı mil (boş: saatin kendisi).</summary>
        private string _body = "";

        private ShapePivot AddPivot(string name, Vec3 at, string parent = null, bool light = false, uint color = 0xFFFFFF)
        {
            var p = new ShapePivot { Name = name, Position = at, Parent = parent ?? _body, Light = light, Color = color };
            Pivots.Add(p);
            return p;
        }

        /// <summary>
        /// Çizimin bir parçasını yatık plaka olarak koyar. ox, oy: parçanın çizimde milin ortasına gelen noktası. layers:
        /// üst üste kat (kalınlık). back: arkaya bakar ve arkadan düz okunur.
        /// </summary>
        private void Plate(string part, string material, string pivot, float ox, float oy, float y, int layers = 1, float gap = 0.003f, float k = 1f,
            bool back = false, string model = null)
        {
            ShowPart p;
            if (!WatchShowArt.TryGet(model ?? _model.Id, part, out p)) return;
            bool light = material == "glow";
            var mesh = MeshFor(material, pivot, !light);
            var up = back ? -Vec3.Up : Vec3.Up;
            float s = K * k, side = back ? -1f : 1f;
            float x0 = (p.X - ox) * s * side, x1 = (p.X + p.W - ox) * s * side, z0 = (oy - p.Y - p.H) * s, z1 = (oy - p.Y) * s;
            for (int l = layers - 1; l >= 0; l--)
            {
                float yy = y - side * l * gap;
                int i = mesh.Add(new Vec3(x0, yy, z0), up, p.U0, p.V0);
                mesh.Add(new Vec3(x1, yy, z0), up, p.U1, p.V0);
                mesh.Add(new Vec3(x0, yy, z1), up, p.U0, p.V1);
                mesh.Add(new Vec3(x1, yy, z1), up, p.U1, p.V1);
                mesh.Tri(i, i + 1, i + 2, up);
                mesh.Tri(i + 1, i + 3, i + 2, up);
            }
        }

        /// <summary>Görünmeyen bir ışık: kendi mili ve rengi olur, gösteri onu yakıp söndürür.</summary>
        private void Light(string pivot, string part, Vec3 at, float k, uint color, string parent = null, float ox = 0f, float oy = 0f, bool back = false)
        {
            AddPivot(pivot, at, parent, true, color);
            Plate(part, "glow", pivot, ox, oy, 0f, 1, 0f, k, back, "");
        }

        private void BuildShow(WatchFace face)
        {
            Mat("show", 0xFFFFFF, 0.35f, 0.6f, ShapeTexture.Show, ShapeBlend.Cutout);
            Mat("showMat", 0xFFFFFF, 0f, 0.3f, ShapeTexture.Show, ShapeBlend.Cutout);
            Mat("glow", 0xFFFFFF, 0f, 0f, ShapeTexture.Glow, ShapeBlend.Glow);
            float over = CrystalY + 0.045f; // camın üstü
            switch (_model.Id)
            {
                case "t5_yakup_kumarhane":
                    AddPivot(WatchShow.Wheel, FromSvg(200f, 280f, DialLevel + 0.005f));
                    Plate("cark", "showMat", WatchShow.Wheel, 200f, 280f, 0f);
                    Mat("ball", 0xF6F4EC, 0f, 0.9f);
                    AddPivot(WatchShow.Ball, new Vec3(0f, DialLevel + 5f * K, -WatchShow.PocketRadius * K));
                    Sphere("ball", new Vec3(0f, 0f, 0f), 5.4f * K, 20, WatchShow.Ball);
                    Light(WatchShow.Star, "halka", new Vec3(0f, over, 0f), 0.34f, 0xFFD24A);
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, over - 0.01f, 0f), 1.1f, 0xFFD060);
                    break;
                case "t5_hublo_morsafir":
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, over, 0f), 3f, 0xE0B0FF);
                    for (int i = 0; i < 2; i++) Light(WatchShow.Rings[i], "halka", new Vec3(0f, over + 0.01f, 0f), 1f, 0xC070FF);
                    for (int i = 0; i < WatchShow.Sparks.Length; i++) Light(WatchShow.Sparks[i], "kivilcim", new Vec3(0f, over + 0.02f, 0f), 1.15f, 0xFFFFFF);
                    break;
                case "t5_sekio_kodo":
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, DialLevel + 0.022f, 0f), 3.4f, 0xFF2A3C);
                    for (int i = 0; i < WatchShow.Rings.Length; i++) Light(WatchShow.Rings[i], "halka", FromSvg(200f, 337f, DialLevel + 0.024f), 1f, 0xFF4A55);
                    // Elektro çizgisi dilim dilim: ışık soldan sağa geçer, arkasında iz bırakır
                    ShowPart p;
                    if (WatchShowArt.TryGet("", "ekg", out p))
                        for (int i = 0; i < WatchShow.Trace.Length; i++)
                        {
                            float w = WatchShow.TraceWidth * K / WatchShow.Trace.Length, t0 = i / (float)WatchShow.Trace.Length, t1 = (i + 1f) / WatchShow.Trace.Length;
                            AddPivot(WatchShow.Trace[i], FromSvg(200f - WatchShow.TraceWidth / 2f, 292f, over) + new Vec3(w * i, 0f, 0f), null, true, 0xFF5060);
                            var mesh = MeshFor("glow", WatchShow.Trace[i], false);
                            float h = p.H * WatchShow.TraceWidth / p.W * K, top = -p.Y / p.H * h;
                            int a = mesh.Add(new Vec3(0f, 0f, top - h), Vec3.Up, p.U0 + (p.U1 - p.U0) * t0, p.V0);
                            mesh.Add(new Vec3(w, 0f, top - h), Vec3.Up, p.U0 + (p.U1 - p.U0) * t1, p.V0);
                            mesh.Add(new Vec3(0f, 0f, top), Vec3.Up, p.U0 + (p.U1 - p.U0) * t0, p.V1);
                            mesh.Add(new Vec3(w, 0f, top), Vec3.Up, p.U0 + (p.U1 - p.U0) * t1, p.V1);
                            mesh.Tri(a, a + 1, a + 2, Vec3.Up);
                            mesh.Tri(a + 1, a + 3, a + 2, Vec3.Up);
                        }
                    break;
                case "t5_tagg_plazma":
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, over, 0f), 1.5f, 0xB9A0FF);
                    for (int i = 0; i < WatchShow.Bolts.Length; i++)
                    {
                        Light(WatchShow.Bolts[i], "simsek" + i % 4, new Vec3(0f, over - 0.01f + i * 0.002f, 0f), 1.06f, i % 3 == 0 ? 0x86B8FFu : i % 3 == 1 ? 0xB58CFFu : 0xFF8CE8u);
                        Plate("nokta", "glow", WatchShow.Bolts[i], 0f, 104f / 0.5f, 0f, 1, 0f, 0.5f, false, "");
                    }
                    for (int i = 0; i < WatchShow.Gems.Length; i++)
                        Light(WatchShow.Gems[i], "yildiz", new Vec3(0f, TopY + 0.03f, 122f * K).Yaw(WatchShow.GemDeg(i)), 0.5f, 0xE8F0FF);
                    break;
                case "t5_roler_gokkusagi":
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, over, 0f), 3.2f, 0xFFFFFF);
                    for (int i = 0; i < WatchShow.Stones.Length; i++)
                        Light(WatchShow.Stones[i], "nokta", new Vec3(0f, TopY + 0.02f, 122f * K).Yaw(i * 10f), 0.78f, WatchShow.StoneColor(i));
                    for (int i = 0; i < 3; i++) Light(WatchShow.Rings[i], "halka", new Vec3(0f, over + 0.01f, 0f), 1f, 0xFFFFFF);
                    break;
                case "t5_yakup_supermotor":
                    BuildEngine();
                    break;
                case "t5_luiviton_tambur":
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, DialLevel + 0.022f, 0f), 3.2f, 0xFFC24A);
                    for (int i = 0; i < 2; i++) Light(WatchShow.Rings[i], "halka", new Vec3(0f, over, 0f), 1f, 0xFFB030);
                    for (int i = 0; i < 12; i++) Light(WatchShow.Hours[i], "nokta", new Vec3(0f, over, 88f * K).Yaw(i * 30f), 0.62f, 0xFFC850);
                    break;
                case "t5_yakup_opera":
                    BuildOpera();
                    break;
                case "t5_purnel_kacis":
                    BuildGimbals(face);
                    break;
                case "t5_yeger_tersyuz":
                    Plate("arka", "showMat", _body, 200f, 280f, BackLevel - 0.005f, 1, 0f, 0.97f, true);
                    Light(WatchShow.Flash, "nokta", new Vec3(0f, CaseBottom - 0.02f, 0f), 2.6f, 0xFFD890, null, 0f, 0f, true);
                    for (int i = 0; i < WatchShow.Gems.Length; i++)
                    {
                        float[] s = StarSpots[i];
                        Light(WatchShow.Gems[i], "yildiz", new Vec3(-(s[0] - 200f) * K * 0.97f, CaseBottom - 0.014f, (280f - s[1]) * K * 0.97f), s[2], i == 0 ? 0xFFE9B0u : 0xDDE6FFu, null, 0f, 0f, true);
                    }
                    break;
            }
        }

        /// <summary>Ters yüzün gece göğünde parlayan yerler: hilal, yıldızlar, pencereler (x, y, boy).</summary>
        private static readonly float[][] StarSpots =
        {
            new[] { 264f, 168f, 0.34f }, new[] { 128f, 205f, 0.34f }, new[] { 200f, 168f, 0.4f }, new[] { 226f, 160f, 0.3f }, new[] { 176f, 182f, 0.28f }, new[] { 274f, 218f, 0.36f },
            new[] { 146f, 172f, 0.55f }, new[] { 145f, 376f, 0.3f }, new[] { 212f, 389f, 0.34f }, new[] { 268f, 388f, 0.3f }, new[] { 122f, 330f, 0.3f }, new[] { 278f, 336f, 0.32f },
        };

        /// <summary>Kafes biçimli tourbillon: denge çarkı, mavi yay ve üç kollu köprü (tek parça çizim, birkaç kat).</summary>
        private bool BuildCage(WatchFace face)
        {
            var t = face.Tourbillon;
            ShowPart p;
            if (!WatchShowArt.TryGet(_model.Id, "kafes", out p)) return false;
            AddPivot(TourbillonPivot, FromSvg(t[0], t[1], DialLevel + 0.006f)).Spin = new Vec3(0f, 60f, 0f);
            Plate("kafes", "show", TourbillonPivot, 0f, 0f, 0.016f, 4, 0.0036f, t[2] / 30f);
            return true;
        }

        // ------------------------------------------------------------------
        //  Süper Motor: 8 piston, krank dişlileri, dışarı sürülen egzozlar
        // ------------------------------------------------------------------

        private void BuildEngine()
        {
            Plate("blok", "show", "", 200f, 280f, DialLevel + 0.008f, 2, 0.0035f);
            for (int i = 0; i < WatchShow.Pistons.Length; i++)
            {
                int row = i / 4;
                AddPivot(WatchShow.Pistons[i], FromSvg(160f + i % 4 * 21f + row * 4f + 8f, 300f + row * 44f + 20f, DialLevel + 0.024f));
                Plate("piston", "show", WatchShow.Pistons[i], 0f, 0f, 0f, 4, 0.0036f);
                var mesh = MeshFor("show", WatchShow.Pistons[i]);
                float lean = WatchShow.PistonLean(i);
                for (int v = 0; v < mesh.VertexCount; v++) { mesh.Positions[v] = mesh.Positions[v].Yaw(lean); mesh.Normals[v] = mesh.Normals[v].Yaw(lean); }
            }
            for (int i = 0; i < 2; i++)
            {
                AddPivot(WatchShow.Gears[i], FromSvg(i == 0 ? 147f : 253f, 343f, DialLevel + 0.03f));
                Plate("disli", "show", WatchShow.Gears[i], 0f, 0f, 0f, 5, 0.004f);
            }
            Mat("pipe", 0xC9CED6, 0.95f, 0.9f);
            for (int i = 0; i < WatchShow.Pipes.Length; i++)
            {
                // Borular kasanın içinde durur; motor çalışınca alttan dışarı çıkar
                float svgX = WatchShow.PipeX(i), lean = (float)Math.Atan2(svgX, 160f), x = svgX * K;
                float z = -WatchFace.RadiusAt(Face.CaseR, 180f - lean * 180f / (float)Math.PI) * (float)Math.Cos(lean) * K;
                AddPivot(WatchShow.Pipes[i], new Vec3(x, -0.06f, z + 0.22f));
                Cylinder("pipe", new Vec3(0f, 0f, 0f), new Vec3(0f, 0f, -1f), 0.048f, 0.19f, 24, cap: false, pivot: WatchShow.Pipes[i]);
                Cylinder("pipe", new Vec3(0f, 0f, -0.17f), new Vec3(0f, 0f, -1f), 0.056f, 0.022f, 24, pivot: WatchShow.Pipes[i]);
                Disc("dark", new Vec3(0f, 0f, -0.1925f), new Vec3(0f, 0f, -1f), 0.042f, 24, WatchShow.Pipes[i]);
                Light(WatchShow.Flames[i], "alev", new Vec3(0f, 0f, -0.19f), 1.25f, i % 2 == 0 ? 0xFF8A2Au : 0xFF6A20u, WatchShow.Pipes[i]);
                // Dik ikinci yaprak: yandan bakınca da alev görünür
                var mesh = MeshFor("glow", WatchShow.Flames[i], false);
                int n = mesh.VertexCount;
                for (int v = 0; v < n; v++) { var q = mesh.Positions[v]; mesh.Add(new Vec3(0f, q.X, q.Z), new Vec3(1f, 0f, 0f), mesh.Uv[v * 2], mesh.Uv[v * 2 + 1]); }
                mesh.Tri(n, n + 1, n + 2, new Vec3(1f, 0f, 0f));
                mesh.Tri(n + 1, n + 3, n + 2, new Vec3(1f, 0f, 0f));
            }
            Light(WatchShow.Flash, "nokta", FromSvg(200f, 343f, CrystalY + 0.03f), 2f, 0xFF7A30);
        }

        // ------------------------------------------------------------------
        //  Opera: kadife perde, çalışan küçük saat, piyano klavyesi, dönen iki müzik silindiri, notalar
        // ------------------------------------------------------------------

        private void BuildOpera()
        {
            Mat("clockHand", 0x2A1509, 0.2f, 0.6f);
            AddPivot(HourPivot, FromSvg(200f, 207f, DialLevel + 0.010f));
            Box("clockHand", new Vec3(0f, 0f, 9f * K), new Vec3(4.4f * K, 0.007f, 26f * K), 0f, 0f, HourPivot);
            AddPivot(MinutePivot, FromSvg(200f, 207f, DialLevel + 0.019f));
            Box("clockHand", new Vec3(0f, 0f, 15f * K), new Vec3(2.8f * K, 0.007f, 40f * K), 0f, 0f, MinutePivot);
            Cylinder("gold", new Vec3(0f, 0f, 0f), Vec3.Up, 3.4f * K, 0.008f, 16, pivot: MinutePivot);

            AddPivot(WatchShow.Piano, FromSvg(142f, 250f, DialLevel + 0.016f));
            Plate("piyano", "show", WatchShow.Piano, 142f, 250f, 0f, 4, 0.0036f);

            for (int i = 0; i < 2; i++)
            {
                // Basık yatak: silindir içinde yuvarlak döner ama camın altına sığar
                AddPivot(WatchShow.Beds[i], FromSvg(i == 0 ? 148f : 252f, 292f, DialLevel + 0.008f)).Scale = new Vec3(1f, 0.42f, 1f);
                AddPivot(WatchShow.Drums[i], new Vec3(0f, 0f, 0f), WatchShow.Beds[i]);
                Roller("silindir", WatchShow.Drums[i], 37f * K, 15f * K);
            }

            // Klavye: alttaki tarağın yerinde gerçek tuşlar
            Mat("ivory", 0xF7F4E8, 0f, 0.75f);
            Mat("ebony", 0x15161A, 0.1f, 0.8f);
            float back = DialLevel + 0.03f;
            Box("dark", FromSvg(200f, 308.6f, DialLevel + 0.018f), new Vec3((WatchShow.KeyWidth * WatchShow.WhiteKeys + 6f) * K, 0.03f, 3.4f * K), 0f, 0f, "");
            for (int i = 0; i < WatchShow.Keys.Length; i++)
            {
                bool black = WatchShow.IsBlack(WatchShow.LowKey + i);
                AddPivot(WatchShow.Keys[i], FromSvg(WatchShow.KeyX(WatchShow.LowKey + i), 310f, back));
                if (black) Box("ebony", new Vec3(0f, 0.004f, -5.2f * K), new Vec3(4.4f * K, 0.022f, 10.4f * K), 0f, 0f, WatchShow.Keys[i]);
                else Box("ivory", new Vec3(0f, -0.01f, -8.6f * K), new Vec3((WatchShow.KeyWidth - 0.7f) * K, 0.018f, 17.2f * K), 0f, 0f, WatchShow.Keys[i]);
            }

            for (int i = 0; i < WatchShow.Curtain.Length; i++)
            {
                float x;
                var size = WatchShow.Fold(i, 0f, out x);
                AddPivot(WatchShow.Curtain[i], new Vec3(x, DialLevel + 0.066f + i % 2 * 0.006f + i % WatchShow.Folds * 0.0006f, 0f)).Scale = size;
                Plate("pile", "showMat", WatchShow.Curtain[i], 0f, 0f, 0f);
            }
            for (int i = 0; i < 2; i++) Light(WatchShow.Spots[i], "isin", FromSvg(i == 0 ? 118f : 282f, 196f, CrystalY + 0.02f), 1.3f, 0xFFE2A0);
            for (int i = 0; i < WatchShow.Hits.Length; i++) Light(WatchShow.Hits[i], "nokta", new Vec3(0f, DialLevel + 0.05f, 0f), 0.5f, 0xFFD060);
            for (int i = 0; i < WatchShow.Notes.Length; i++) Light(WatchShow.Notes[i], i % 2 == 0 ? "nota1" : "nota2", FromSvg(142f, 232f, CrystalY + 0.05f), 0.7f, 0xFFDA80);
        }

        /// <summary>Yatay müzik silindiri: yan yüzü çizimle sarılı, ekseni X.</summary>
        private void Roller(string part, string pivot, float half, float radius)
        {
            ShowPart p;
            if (!WatchShowArt.TryGet(_model.Id, part, out p)) return;
            var mesh = MeshFor("show", pivot);
            const int seg = 48;
            int first = mesh.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                double a = i * 2.0 * Math.PI / seg;
                var n = new Vec3(0f, (float)Math.Cos(a), (float)Math.Sin(a));
                float v = p.V0 + (p.V1 - p.V0) * i / seg;
                mesh.Add(new Vec3(-half, n.Y * radius, n.Z * radius), n, p.U0, v);
                mesh.Add(new Vec3(half, n.Y * radius, n.Z * radius), n, p.U1, v);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = first + i * 2;
                mesh.Tri(a, a + 1, a + 2, mesh.Normals[a]);
                mesh.Tri(a + 1, a + 3, a + 2, mesh.Normals[a]);
            }
        }

        // ------------------------------------------------------------------
        //  Kaçış: iki küresel tourbillon (iç içe üç halka, her biri başka eksende)
        // ------------------------------------------------------------------

        private void BuildGimbals(WatchFace face)
        {
            Mat("hoopA", _model.Style.CaseColor, 0.7f, 0.85f);
            Mat("hoopB", 0xE8ECF2, 0.95f, 0.9f);
            Mat("hoopC", 0xE2B84E, 0.95f, 0.88f);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? face.Tourbillon[0] : 247f, y = i == 0 ? face.Tourbillon[1] : 330f, r = i == 0 ? 27.5f : 29.5f;
                AddPivot(WatchShow.Wells[i], FromSvg(x, y, DialLevel + 0.005f));
                Plate("yuva", "showMat", WatchShow.Wells[i], 0f, 0f, 0f, 1, 0f, r / 31f);
                string bed = WatchShow.Beds[i], a = WatchShow.HoopA[i], b = WatchShow.HoopB[i], c = WatchShow.HoopC[i];
                AddPivot(bed, FromSvg(x, y, DialLevel + 0.056f)).Scale = new Vec3(1f, 0.3f, 1f);
                float s = i == 0 ? 1f : -1f, R = r * K;
                AddPivot(a, new Vec3(0f, 0f, 0f), bed).Spin = new Vec3(0f, 0f, 34f * s);
                AddPivot(b, new Vec3(0f, 0f, 0f), a).Spin = new Vec3(52f * s, 0f, 0f);
                AddPivot(c, new Vec3(0f, 0f, 0f), b).Spin = new Vec3(0f, 90f * s, 0f);
                Hoop("hoopA", a, R * 0.84f, R * 0.97f, 0.03f);
                Hoop("hoopB", b, R * 0.66f, R * 0.79f, 0.03f);
                Hoop("hoopC", c, R * 0.42f, R * 0.56f, 0.04f);
                for (int j = 0; j < 3; j++) Box("hoopC", new Vec3(0f, 0f, 0f), new Vec3(R * 0.9f, 0.03f, R * 0.09f), j * 60f, 0f, c);
                Cylinder("gem", new Vec3(0f, -0.05f, 0f), Vec3.Up, R * 0.16f, 0.1f, 16, pivot: c);
                Cylinder("screw", new Vec3(-R * 0.97f, 0f, 0f), new Vec3(1f, 0f, 0f), R * 0.05f, R * 0.2f, 10, pivot: a);
                Cylinder("screw", new Vec3(R * 0.97f, 0f, 0f), new Vec3(-1f, 0f, 0f), R * 0.05f, R * 0.2f, 10, pivot: a);
                Cylinder("screw", new Vec3(0f, 0f, -R * 0.79f), new Vec3(0f, 0f, 1f), R * 0.05f, R * 0.24f, 10, pivot: b);
                Cylinder("screw", new Vec3(0f, 0f, R * 0.79f), new Vec3(0f, 0f, -1f), R * 0.05f, R * 0.24f, 10, pivot: b);
                Light(WatchShow.Swirl[i], "halka", FromSvg(x, y, CrystalY + 0.03f), r / 52f, 0xFF5A66);
                Light(WatchShow.Cores[i], "nokta", FromSvg(x, y, CrystalY + 0.035f), r / 22f, 0xFF8A70);
            }
            for (int i = 0; i < WatchShow.Sparks.Length; i++) Light(WatchShow.Sparks[i], "kivilcim", new Vec3(0f, CrystalY + 0.045f, 0f), 0.5f, 0xFFB070);
        }

        /// <summary>Yassı halka: iç ve dış yarıçap, kalınlık (dikdörtgen kesit).</summary>
        private void Hoop(string material, string pivot, float inner, float outer, float thick)
        {
            var mesh = MeshFor(material, pivot);
            const int seg = 48;
            float h = thick / 2f;
            Vec3 P(int i, float r, float y) => new Vec3(0f, y, r).Yaw(i * 360f / seg);
            for (int i = 0; i < seg; i++)
            {
                var d = new Vec3(0f, 0f, 1f).Yaw((i + 0.5f) * 360f / seg);
                Quad(mesh, P(i, inner, h), P(i + 1, inner, h), P(i, outer, h), P(i + 1, outer, h), Vec3.Up);
                Quad(mesh, P(i, inner, -h), P(i + 1, inner, -h), P(i, outer, -h), P(i + 1, outer, -h), -Vec3.Up);
                Quad(mesh, P(i, outer, -h), P(i + 1, outer, -h), P(i, outer, h), P(i + 1, outer, h), d);
                Quad(mesh, P(i, inner, -h), P(i + 1, inner, -h), P(i, inner, h), P(i + 1, inner, h), -d);
            }
        }
    }
}
