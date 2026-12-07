using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Çalışma anında üretilen basit, beyaz sprite'lar (Image.color ile boyanır):
    /// yuvarlak köşeli kutu, kabartmalı buton, çerçeve, daire, halka ve saydamlaşan geçişler.
    /// Çizimlerin kendisi (saatler, müşteriler, dükkân) Assets/Resources/Art içindedir (bkz. Art).
    /// </summary>
    public static class Sprites
    {
        /// <summary>Yuvarlak köşe sprite'ının piksel cinsinden köşe yarıçapı (9-slice kenarı).</summary>
        public const float RoundedRadius = 48f;

        /// <summary>Buton sprite'ının köşe yarıçapı ve alttaki koyu "kalınlık" payı.</summary>
        public const float BevelRadius = 40f;
        public const float BevelLip = 12f;

        private static Sprite _rounded, _circle, _bevel, _outline, _outlineThick, _ring, _fadeTop, _fadeBottom;

        /// <summary>Yuvarlak köşeli kutu (9-slice).</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded == null) _rounded = CreateRounded();
                return _rounded;
            }
        }

        /// <summary>Yuvarlak köşeli kutunun sadece çerçevesi (9-slice).</summary>
        public static Sprite Outline
        {
            get
            {
                if (_outline == null) _outline = CreateOutline(4f);
                return _outline;
            }
        }

        /// <summary>Aynı çerçevenin kalın hâli (seçim halkası gibi).</summary>
        public static Sprite OutlineThick
        {
            get
            {
                if (_outlineThick == null) _outlineThick = CreateOutline(12f);
                return _outlineThick;
            }
        }

        /// <summary>Kabartmalı buton: üstten alta hafif koyulaşan yüz ve altta koyu kalınlık (9-slice).</summary>
        public static Sprite Bevel
        {
            get
            {
                if (_bevel == null) _bevel = CreateBevel();
                return _bevel;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null) _circle = CreateCircle(128, 0f);
                return _circle;
            }
        }

        /// <summary>İçi boş daire (halka).</summary>
        public static Sprite Ring
        {
            get
            {
                if (_ring == null) _ring = CreateCircle(128, 9f);
                return _ring;
            }
        }

        /// <summary>Üstte opak, aşağı doğru saydamlaşan geçiş (üst bilgi çubuğunun gölgesi).</summary>
        public static Sprite FadeTop
        {
            get
            {
                if (_fadeTop == null) _fadeTop = CreateFade(true);
                return _fadeTop;
            }
        }

        /// <summary>Altta opak, yukarı doğru saydamlaşan geçiş (panellerin koyulaşması).</summary>
        public static Sprite FadeBottom
        {
            get
            {
                if (_fadeBottom == null) _fadeBottom = CreateFade(false);
                return _fadeBottom;
            }
        }

        // ------------------------------------------------------------------

        /// <summary>Yuvarlak köşeli dikdörtgenin bir pikseli ne kadar kapladığı (kenar yumuşatmalı, 0..1).</summary>
        private static float Coverage(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            if (x1 - x0 < 2f * r || y1 - y0 < 2f * r) r = Mathf.Min(x1 - x0, y1 - y0) * 0.5f;
            float cx = Mathf.Clamp(px, x0 + r, x1 - r);
            float cy = Mathf.Clamp(py, y0 + r, y1 - r);
            float dx = px - cx, dy = py - cy;
            return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
        }

        private static Sprite CreateRounded()
        {
            const int size = 128;
            const float r = RoundedRadius;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = Coverage(x + 0.5f, y + 0.5f, 0f, 0f, size, size, r);
                pixels[y * size + x] = new Color32(255, 255, 255, ToByte(a));
            }
            return Make(size, size, pixels, new Vector4(r, r, r, r));
        }

        private static Sprite CreateOutline(float thickness)
        {
            const int size = 128;
            const float r = RoundedRadius;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float outer = Coverage(px, py, 0f, 0f, size, size, r);
                float inner = Coverage(px, py, thickness, thickness, size - thickness, size - thickness, r - thickness);
                pixels[y * size + x] = new Color32(255, 255, 255, ToByte(outer - inner));
            }
            return Make(size, size, pixels, new Vector4(r, r, r, r));
        }

        private static Sprite CreateBevel()
        {
            const int size = 128;
            const float r = BevelRadius, lip = BevelLip;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float face = Coverage(px, py, 0f, lip, size, size, r);
                float body = Coverage(px, py, 0f, 0f, size, size - lip, r);
                float alpha = Mathf.Max(face, body);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = new Color32(255, 255, 255, 0);
                    continue;
                }
                float faceShade = Mathf.Lerp(0.82f, 1f, Mathf.Clamp01((py - lip) / (size - lip)));
                const float lipShade = 0.6f;
                float v = (face * faceShade + Mathf.Max(0f, alpha - face) * lipShade) / alpha;
                byte c = ToByte(v);
                pixels[y * size + x] = new Color32(c, c, c, ToByte(alpha));
            }
            return Make(size, size, pixels, new Vector4(r, r + lip, r, r));
        }

        private static Sprite CreateCircle(int size, float thickness)
        {
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d);
                if (thickness > 0f) a -= Mathf.Clamp01(r - thickness - d);
                pixels[y * size + x] = new Color32(255, 255, 255, ToByte(a));
            }
            return Make(size, size, pixels, Vector4.zero);
        }

        private static Sprite CreateFade(bool opaqueTop)
        {
            const int w = 8, h = 128;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);                 // 0 = alt, 1 = üst
                float a = opaqueTop ? t : 1f - t;
                a = a * a * (3f - 2f * a);              // yumuşak geçiş
                for (int x = 0; x < w; x++) pixels[y * w + x] = new Color32(255, 255, 255, ToByte(a));
            }
            return Make(w, h, pixels, Vector4.zero);
        }

        private static byte ToByte(float v)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
        }

        private static Sprite Make(int w, int h, Color32[] pixels, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
        }
    }
}
