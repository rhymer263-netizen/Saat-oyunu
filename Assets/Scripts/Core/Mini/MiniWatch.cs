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
            void Add(PartKind kind, int layer, float k)
            {
                var crop = WatchParts.Crops[layer];
                list.Add(new Layer
                {
                    Art = "WatchParts/" + c.Parts[(int)kind] + "_" + WatchParts.Layers[layer],
                    X = (crop[0] - WatchParts.CenterX) * k, Y = (crop[1] - WatchParts.CenterY) * k, W = crop[2] * k, H = crop[3] * k,
                });
            }
            Add(PartKind.Kayis, 0, 1f);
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

        /// <summary>Yalnız bir parça, saatteki yerinde (saatin ortası x,y). half: kayışın üst (-1) ya da alt (1) yarısı.</summary>
        public void Piece(MiniDraw d, PartKind kind, float x, float y, float u, int half = 0, uint tint = MiniDraw.White)
        {
            if (_layers == null) return;
            var l = _layers[(int)kind == (int)PartKind.Kayis ? 0 : 1 + (int)kind];
            if (kind == PartKind.Kadran && tint == MiniDraw.White)
            {
                d.Part(l.Art, 0f, 0f, 1f, 1f, x + l.X * u, y + l.Y * u, l.W * u, l.H * u);
                d.Text(_brand, x, y + (_brandY - _brandSize * 0.35f) * u, Math.Max(6, (int)MathF.Round(_brandSize * u)), MiniDraw.Rgb(_brandColor), 0, false, DialRadius * BrandWidth * u);
                return;
            }
            float v0 = half > 0 ? 0.5f : 0f, v1 = half < 0 ? 0.5f : 1f;
            d.Part(l.Art, 0f, v0, 1f, v1, x + l.X * u, y + (l.Y + l.H * v0) * u, l.W * u, l.H * (v1 - v0) * u, tint);
        }

        /// <summary>Bezel ortası delik halka olarak (altındaki kadran ya da makine görünür).</summary>
        public void Hoop(MiniDraw d, float x, float y, float u, uint tint = MiniDraw.White)
        {
            if (_layers == null) return;
            var l = _layers[1 + (int)PartKind.Bezel];
            d.Hoop(l.Art, x + (l.X + l.W / 2f) * u, y + (l.Y + l.H / 2f) * u, l.W * u, l.H * u, DialRadius * 0.985f / (l.W / 2f), 1.03f, tint);
        }

        private uint[] _band;

        /// <summary>
        /// Yastığa ya da bileğe sarılmış kayış: ortadan reach birim ötede kıvrılıp görünmez olur, uçlara doğru gölgelenir.
        /// shade 0 ise düz durur (parçalarına ayrılmış saatte).
        /// </summary>
        public void Band(MiniDraw d, float x, float y, float u, float reach, float shade, float alpha = 1f)
        {
            if (_layers == null) return;
            const int rows = 56;
            var l = _layers[0];
            if (_band == null) _band = new uint[(rows + 1) * 2];
            for (int j = 0; j <= rows; j++)
            {
                float at = MathF.Abs(l.Y + l.H * j / rows), edge = (reach - at) / 70f;
                float a = reach >= 285f ? 1f : edge <= 0f ? 0f : MathF.Min(1f, edge * 7f);
                float k = 1f - shade * (edge >= 1f ? 0f : (1f - MathF.Max(0f, edge)) * 0.72f);
                int v = (int)(255f * k);
                _band[j * 2] = _band[j * 2 + 1] = MiniDraw.Rgb(v << 16 | v << 8 | v, a * alpha);
            }
            d.Grid(l.Art, x + l.X * u, y + l.Y * u, l.W * u, l.H * u, 1, rows, _band);
        }

        /// <summary>Parçanın kutuda ya da rafta küçük resmi: (x,y) ortası, w x h kutusuna sığar.</summary>
        public static void Thumb(MiniDraw d, string modelId, PartKind kind, float x, float y, float w, float h, uint tint = MiniDraw.White)
        {
            int layer = kind == PartKind.Kayis ? 0 : kind == PartKind.Ibre ? 5 : 1 + (int)kind;
            var crop = WatchParts.Crops[layer];
            float cw = crop[2], ch = crop[3];
            string art = "WatchParts/" + modelId + "_" + WatchParts.Layers[layer];
            if (kind == PartKind.Kayis)
            {
                // Uzun kayışın iki yarısı yan yana
                float s = MathF.Min(w * 0.5f / 96f, h / (ch * 0.33f)), pw = cw * s, ph = ch * 0.33f * s;
                d.Part(art, 0f, 0f, 1f, 0.33f, x - w * 0.23f - pw / 2f, y - ph / 2f, pw, ph, tint);
                d.Part(art, 0f, 0.67f, 1f, 1f, x + w * 0.23f - pw / 2f, y - ph / 2f, pw, ph, tint);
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
            float w = 200f * u, h = 290f * u, cy = y + (top ? -185f : 185f) * u;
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
