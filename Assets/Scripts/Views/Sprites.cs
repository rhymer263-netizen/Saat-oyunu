using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Hiç görsel dosya kullanmadan, çalışma anında üretilen basit sprite'lar:
    /// yuvarlak köşeli kutu (9-slice) ve daire. Hepsi beyazdır; Image.color ile boyanır.
    /// İleride gerçek çizimler eklendiğinde bu sınıfın yerini sprite dosyaları alabilir.
    /// </summary>
    public static class Sprites
    {
        /// <summary>Yuvarlak köşe sprite'ının piksel cinsinden köşe yarıçapı.</summary>
        public const float RoundedRadius = 48f;

        private static Sprite _rounded;
        private static Sprite _circle;

        public static Sprite Rounded
        {
            get
            {
                if (_rounded == null) _rounded = CreateRounded(128, (int)RoundedRadius);
                return _rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null) _circle = CreateCircle(128);
                return _circle;
            }
        }

        private static Sprite CreateRounded(int size, int radius)
        {
            var tex = NewTexture(size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float dx = px - cx, dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
        }

        private static Sprite CreateCircle(int size)
        {
            var tex = NewTexture(size);
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D NewTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }
    }
}
