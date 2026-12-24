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
                    d.Text(_brand, x, y + (_brandY - _brandSize * 0.35f) * u, Math.Max(6, (int)MathF.Round(_brandSize * u)), MiniDraw.Rgb(_brandColor), 0, false);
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
