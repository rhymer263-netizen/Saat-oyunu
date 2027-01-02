using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Mini oyunlarda saatin çizimi: kayışsız gövde, kayış parçaları ya da tamamı. Ölçüler saat çiziminin biriminde
    /// (400x560, ortası 200,280). Atölyede yapılan saat parça katmanlarından kurulur (Views/WatchIcon ile aynı yerleşim).
    /// </summary>
    public sealed class MiniWatch
    {
        private struct Layer
        {
            public string Art;
            public float X, Y, W, H; // merkeze göre sol üst köşe
        }

        public readonly WatchModel Model;
        private readonly string _id;
        private readonly string _strapId;
        private readonly float _strapK = 1f; // başka saatin kayışı kasaya uysun diye enine ölçek
        private readonly List<Layer> _layers; // atölye saati: kasa, bezel, kadran, akrep-yelkovan (kayış ilk sırada)
        private readonly string _brand;
        private readonly float _brandY, _brandSize;
        private readonly int _brandColor;

        /// <summary>Atölye saatinde bezelin bıraktığı açıklığın yarıçapı.</summary>
        public readonly float DialRadius = 100f;

        /// <summary>Kasanın 48 yöndeki yarıçapı; 0 sağ, saat yönünde.</summary>
        public readonly float[] Outline = new float[48];

        public MiniWatch(WatchModel model)
        {
            Model = model ?? Catalog.Get("t0_klasik");
            _id = Model.Id;
            _strapId = _id;
            string body = _id;
            var made = Crafting.IsCustom(Model) ? Crafting.Parse(Model.Id) : null;
            if (made != null)
            {
                _strapId = made.Parts[(int)PartKind.Kayis];
                body = made.Parts[(int)PartKind.Kasa];
                _strapK = WatchParts.StrapScale(body, _strapId);
                _layers = Build(made, out _brand, out _brandY, out _brandSize, out _brandColor);
                var bezel = WatchParts.Get(made.Parts[(int)PartKind.Bezel]);
                if (bezel != null) DialRadius = bezel.DialRadius;
                if (_layers == null) _id = body; // parça çizimi eksik: kasanın geldiği saat
            }
            var face = WatchFaces.Get(body);
            for (int i = 0; i < Outline.Length; i++)
            {
                float r = face != null ? WatchFace.RadiusAt(face.CaseR, i * 360f / Outline.Length + 90f) : 0f;
                Outline[i] = r > 20f ? r : 130f;
            }
        }

        private static List<Layer> Build(CustomWatch c, out string brand, out float brandY, out float brandSize, out int brandColor)
        {
            brand = c.Brand;
            brandY = brandSize = 0f;
            brandColor = 0x1E1E1E;
            var bezel = WatchParts.Get(c.Parts[(int)PartKind.Bezel]);
            var dial = WatchParts.Get(c.Parts[(int)PartKind.Kadran]);
            var hands = WatchParts.Get(c.Parts[(int)PartKind.Ibre]);
            var dialModel = c.Donor(PartKind.Kadran);
            if (bezel == null || dial == null || hands == null || dialModel == null) return null;
            int rgb = (int)(dialModel.Style.DialColor & 0xFFFFFF);
            bool dark = ((rgb >> 16) & 255) * 0.299f + ((rgb >> 8) & 255) * 0.587f + (rgb & 255) * 0.114f < 127.5f;
            float dr = bezel.DialRadius;
            brandY = -dial.LogoY * dr;
            brandSize = dial.LogoSize * dr;
            brandColor = dark ? 0xEDEDE6 : 0x1E1E1E;
            var list = new List<Layer>();
            void Add(PartKind kind, int layer, float k, float kx = 0f)
            {
                if (kx <= 0f) kx = k;
                var crop = WatchParts.Crops[layer];
                list.Add(new Layer
                {
                    Art = "WatchParts/" + c.Parts[(int)kind] + "_" + WatchParts.Layers[layer],
                    X = (crop[0] - WatchParts.CenterX) * kx, Y = (crop[1] - WatchParts.CenterY) * k, W = crop[2] * kx, H = crop[3] * k,
                });
            }
            Add(PartKind.Kayis, 0, 1f, WatchParts.StrapScale(c.Parts[(int)PartKind.Kasa], c.Parts[(int)PartKind.Kayis]));
            Add(PartKind.Kasa, 1, 1f);
            Add(PartKind.Bezel, 2, 1f);
            Add(PartKind.Kadran, 3, dr / dial.DialRadius);
            Add(PartKind.Ibre, dark ? 5 : 4, dr / hands.DialRadius);
            return list;
        }

        // ---- Tek tek parçalar (tasarım, elle toplama, söküm)

        /// <summary>Saatin parça katmanlarından kurulu hali: katalog saati de kendi parçalarına ayrılır. Parçası çizilmemişse null.</summary>
        public static MiniWatch Parted(WatchModel model)
        {
            if (model == null) return null;
            if (!Crafting.IsCustom(model))
            {
                if (!Crafting.CanDonate(model)) return null;
                var parts = new string[Crafting.PartCount];
                for (int i = 0; i < parts.Length; i++) parts[i] = model.Id;
                model = Catalog.Get(Crafting.BuildId(parts, 100, Crafting.CleanBrand(model.Brand) ?? "SAAT", "Model"));
            }
            var w = model == null ? null : new MiniWatch(model);
            return w != null && w._layers != null ? w : null;
        }

        /// <summary>Uzun marka yazısı 11 ve 1 çizgilerine değmesin (kadran yarıçapına oranla en fazla genişlik).</summary>
        public const float BrandWidth = 0.76f;

        /// <summary>Kayışın saatin ortasından ucuna (toka ya da dil) uzaklığı.</summary>
        public const float StrapEnd = 330f;
        private const float StrapStart = 40f, StrapW = 200f; // kayış çiziminin bir gözü: 200x290

        /// <summary>
        /// Yalnız bir parça, saatteki yerinde (saatin ortası x,y). Kayış tam boydur: üstte toka, altta delikli uç.
        /// half: kayışın üst (-1), alt (1) yarısı ya da ikisi (0).
        /// </summary>
        public void Piece(MiniDraw d, PartKind kind, float x, float y, float u, int half = 0, uint tint = MiniDraw.White)
        {
            if (_layers == null) return;
            if (kind == PartKind.Kayis)
            {
                string art = "WatchParts/" + _strapId + "_belt";
                const float h = StrapEnd - StrapStart;
                float w = StrapW * _strapK * u;
                if (half <= 0) d.Part(art, 0f, 0f, 0.5f, 1f, x - w / 2f, y - StrapEnd * u, w, h * u, tint);
                if (half >= 0) d.Part(art, 0.5f, 0f, 1f, 1f, x - w / 2f, y + StrapStart * u, w, h * u, tint);
                return;
            }
            var l = _layers[1 + (int)kind];
            d.Part(l.Art, 0f, 0f, 1f, 1f, x + l.X * u, y + l.Y * u, l.W * u, l.H * u, tint);
            if (kind == PartKind.Kadran && tint == MiniDraw.White)
                d.Text(_brand, x, y + (_brandY - _brandSize * 0.35f) * u, Math.Max(6, (int)MathF.Round(_brandSize * u)), MiniDraw.Rgb(_brandColor), 0, false, DialRadius * BrandWidth * u);
        }

        /// <summary>Bezel ortası delik halka olarak (altındaki kadran ya da makine görünür).</summary>
        public void Hoop(MiniDraw d, float x, float y, float u, uint tint = MiniDraw.White)
        {
            if (_layers == null) return;
            var l = _layers[1 + (int)PartKind.Bezel];
            d.Hoop(l.Art, x + (l.X + l.W / 2f) * u, y + (l.Y + l.H / 2f) * u, l.W * u, l.H * u, DialRadius * 0.985f / (l.W / 2f), 1.03f, tint);
        }

        /// <summary>Tam boy kayışıyla bütün saat (saatin ortası x,y).</summary>
        public void Whole(MiniDraw d, float x, float y, float u)
        {
            Piece(d, PartKind.Kayis, x, y, u);
            for (int k = 0; k < (int)PartKind.Kayis; k++) Piece(d, (PartKind)k, x, y, u);
        }

        private uint[] _band;

        /// <summary>
        /// Bileğe sarılmış kayış: ortadan reach birim ötede kıvrılıp görünmez olur, uçlara doğru gölgelenir. reach StrapEnd
        /// ya da daha büyükse kayış düz ve tamdır.
        /// </summary>
        public void Band(MiniDraw d, float x, float y, float u, float reach, float alpha = 1f)
        {
            if (_layers == null) return;
            if (reach >= StrapEnd)
            {
                Piece(d, PartKind.Kayis, x, y, u, 0, MiniDraw.Rgb(0xFFFFFF, alpha));
                return;
            }
            const int rows = 40;
            const float h = StrapEnd - StrapStart;
            if (_band == null) _band = new uint[(rows + 1) * 2];
            for (int half = 0; half < 2; half++)
            {
                float top = half == 0 ? -StrapEnd : StrapStart;
                for (int j = 0; j <= rows; j++)
                {
                    float edge = (reach - MathF.Abs(top + h * j / rows)) / 70f;
                    float a = edge <= 0f ? 0f : MathF.Min(1f, edge * 7f), k = edge >= 1f ? 1f : 1f - (1f - MathF.Max(0f, edge)) * 0.72f;
                    int v = (int)(255f * k);
                    _band[j * 2] = _band[j * 2 + 1] = MiniDraw.Rgb(v << 16 | v << 8 | v, a * alpha);
                }
                d.Grid("WatchParts/" + _strapId + "_belt", x - StrapW * _strapK / 2f * u, y + top * u, StrapW * _strapK * u, h * u, 1, rows, _band, half * 0.5f, half * 0.5f + 0.5f);
            }
        }

        /// <summary>
        /// Havada yatan tek kat (parçalarına ayrılmış saat): flat yatıklığı, o açılma payı (0-1) - açıldıkça altında kalınlığı
        /// görünür. reach: kayışın görünen boyu.
        /// </summary>
        public void Sheet(MiniDraw d, PartKind kind, float x, float y, float u, float flat, float o, float alpha, float reach = StrapEnd)
        {
            if (alpha <= 0.01f) return;
            int thick = kind == PartKind.Kasa ? 5 : kind == PartKind.Bezel ? 3 : kind == PartKind.Kayis ? 2 : 1;
            for (int i = thick; i >= 0; i--)
            {
                if (i > 0 && o < 0.1f) continue;
                d.Save();
                d.Alpha *= alpha;
                d.Translate(x, y + i * 4.5f * o);
                d.Scale(1f, flat);
                uint tint = i == 0 ? MiniDraw.White : MiniDraw.Rgb(i == thick ? 0x15191E : 0x59616A);
                if (kind == PartKind.Kayis)
                {
                    if (i == 0) Band(d, 0f, 0f, u, reach);
                    else if (o > 0.9f) Piece(d, kind, 0f, 0f, u, 0, tint);
                }
                else if (kind == PartKind.Bezel) Hoop(d, 0f, 0f, u, tint);
                else if (kind != PartKind.Ibre || i == 0) Piece(d, kind, 0f, 0f, u, 0, tint);
                if (kind == PartKind.Kasa && i == 0 && o > 0.05f)
                {
                    // Makinenin oturduğu yuva
                    float r = DialRadius * 1.02f * u;
                    d.Disc(0f, 0f, r, MiniDraw.Rgb(0x59616A, o));
                    d.Disc(0f, 9f, r * 0.97f, MiniDraw.Rgb(0x1B2026, o));
                    d.Glow(0f, r * 0.5f, 0f, r * 0.7f, MiniDraw.Rgb(0x6E7A86, 0.5f * o));
                }
                d.Restore();
            }
        }

        /// <summary>Havada yatan makine (kasa ile kadranın arasındaki kat).</summary>
        public static void Movement(MiniDraw d, float x, float y, float u, float flat, float alpha, float clock)
        {
            if (alpha <= 0.01f) return;
            d.Save();
            d.Alpha *= MathF.Min(1f, alpha);
            d.Translate(x, y);
            d.Scale(1f, flat);
            float w = 216f * u;
            for (int i = 3; i > 0; i--) d.Disc(0f, i * 11f, w * 0.5f, MiniDraw.Rgb(i == 3 ? 0x15191E : 0x59616A));
            d.Disc(0f, 0f, w * 0.5f, MiniDraw.Rgb(0x7D8891));
            d.Disc(0f, -1f, w * 0.485f, MiniDraw.Rgb(0x39424B));
            d.Img("Watch3D/cal_altin_bridge", 0f, 0f, w * 0.97f, w * 0.97f);
            d.Img("Watch3D/cal_altin_balance", -w * 0.15f, w * 0.2f, w * 0.3f, w * 0.3f, MathF.Sin(clock * 13f) * 1.6f);
            d.Restore();
        }

        /// <summary>Parçanın kutuda ya da rafta küçük resmi: (x,y) ortası, w x h kutusuna sığar.</summary>
        public static void Thumb(MiniDraw d, string modelId, PartKind kind, float x, float y, float w, float h, uint tint = MiniDraw.White)
        {
            int layer = kind == PartKind.Ibre ? 5 : 1 + (int)kind;
            var crop = WatchParts.Crops[layer];
            float cw = crop[2], ch = crop[3];
            string art = "WatchParts/" + modelId + "_" + WatchParts.Layers[layer];
            if (kind == PartKind.Kayis)
            {
                // Tokalı ve delikli yarısı yan yana, uçları görünür
                const float cell = 128f;
                float s = MathF.Min(h / 290f, w / (cell * 2f)), pw = cell * s, ph = 290f * s, cut = (StrapW - cell) / 2f / (StrapW * 2f);
                string sheet = "WatchParts/" + modelId + "_belt";
                d.Part(sheet, cut, 0f, 0.5f - cut, 1f, x - pw, y - ph / 2f, pw, ph, tint);
                d.Part(sheet, 0.5f + cut, 0f, 1f - cut, 1f, x, y - ph / 2f, pw, ph, tint);
                return;
            }
            float k = MathF.Min(w / cw, h / ch) * (kind == PartKind.Ibre ? 1.15f : 1f);
            if (kind == PartKind.Bezel)
            {
                float hole = WatchParts.Get(modelId)?.DialRadius ?? 100f;
                d.Hoop(art, x, y, cw * k, ch * k, hole * 0.985f / (cw / 2f), 1.03f, tint);
                return;
            }
            d.Part(art, 0f, 0f, 1f, 1f, x - cw * k / 2f, y - ch * k / 2f, cw * k, ch * k, tint);
        }

        /// <summary>Kasanın (x,y) yönündeki yarıçapı (y aşağı).</summary>
        public float Reach(float x, float y)
        {
            float t = MathF.Atan2(y, x) / MiniDraw.Tau * Outline.Length;
            if (t < 0f) t += Outline.Length;
            int i = (int)t % Outline.Length;
            float f = t - MathF.Floor(t);
            return Outline[i] + (Outline[(i + 1) % Outline.Length] - Outline[i]) * f;
        }

        /// <summary>Kayışsız gövde; u: bir çizim biriminin ekrandaki boyu.</summary>
        public void Head(MiniDraw d, float x, float y, float u)
        {
            if (_layers == null)
            {
                d.Img("StrapGame/" + _id + "_head", x, y, 380f * u, 380f * u);
                return;
            }
            Layers(d, x, y, u, 1);
        }

        private void Layers(MiniDraw d, float x, float y, float u, int from)
        {
            for (int i = from; i < _layers.Count; i++)
            {
                var l = _layers[i];
                if (i == _layers.Count - 1)
                    d.Text(_brand, x, y + (_brandY - _brandSize * 0.35f) * u, Math.Max(6, (int)MathF.Round(_brandSize * u)), MiniDraw.Rgb(_brandColor), 0, false, DialRadius * BrandWidth * u);
                d.Part(l.Art, 0f, 0f, 1f, 1f, x + l.X * u, y + l.Y * u, l.W * u, l.H * u);
            }
        }

        /// <summary>Kayışın üst ya da alt parçası (yeni ya da yıpranmış), gölgesiyle.</summary>
        public void Strap(MiniDraw d, float x, float y, float u, bool top, bool old)
        {
            string art = "StrapGame/" + _strapId + "_strap";
            int cell = (old ? 2 : 0) + (top ? 0 : 1);
            float w = 200f * _strapK * u, h = 290f * u, cy = y + (top ? -185f : 185f) * u;
            for (int i = 0; i < 2; i++)
                d.Part(art, cell / 4f, 0f, (cell + 1) / 4f, 1f, x - w / 2f + 6f + i * 5f, cy - h / 2f + 8f + i * 7f, w, h, 0x00000038u);
            d.Part(art, cell / 4f, 0f, (cell + 1) / 4f, 1f, x - w / 2f, cy - h / 2f, w, h);
        }

        /// <summary>Kayışıyla tamamı: w genişlikte, (x,y) ortası.</summary>
        public void Full(MiniDraw d, float x, float y, float w, float rot = 0f)
        {
            if (_layers == null)
            {
                d.Img("Watches/" + _id, x, y, w, w * 1.4f, rot);
                return;
            }
            d.Save();
            d.Translate(x, y);
            d.Rotate(rot);
            Layers(d, 0f, 0f, w / 400f, 0);
            d.Restore();
        }

        /// <summary>Katalog saatinin tek renge boyanmış karartısı.</summary>
        public void Shade(MiniDraw d, float x, float y, float w, float rot, uint color, float alpha) =>
            d.Img("Watches/" + _id, x, y, w, w * 1.4f, rot, alpha, tint: color);
    }
}
