using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Giriş ekranındaki küçük canlılıklar: yıldızlar parıldar, vitrinlerin ve sokak lambasının ışığı hafifçe titrer,
    /// bacadan duman tüter, martılar süzülür, kaldırımdaki kedi göz kırpar, logo hafifçe süzülür ve üstünden ışık
    /// geçer. Her şey saate göre hesaplanır (durum tutulmaz): ekran yeniden çizilince kaldığı yerden sürer.
    /// Yerler Menu/title_bg çiziminin pikselleridir (sol üstten x sağa, y aşağı); bkz. Tools/ArtGen/title-art.js.
    /// </summary>
    public sealed class TitleScene : MonoBehaviour
    {
        // Parıldayan yıldızlar: x, y, boy
        private static readonly Vector3[] StarSpots =
        {
            new Vector3(96f, 120f, 46f), new Vector3(318f, 54f, 34f), new Vector3(690f, 92f, 40f), new Vector3(988f, 210f, 36f),
            new Vector3(178f, 430f, 30f), new Vector3(936f, 520f, 28f), new Vector3(560f, 300f, 26f), new Vector3(430f, 180f, 24f),
            new Vector3(820f, 330f, 26f), new Vector3(262f, 250f, 22f), new Vector3(1036f, 84f, 24f), new Vector3(40f, 560f, 22f),
            new Vector3(760f, 470f, 22f), new Vector3(640f, 610f, 20f),
        };

        // Işıklar: merkez x, y, genişlik, yükseklik (iki vitrin ve kapının camı)
        private static readonly Vector4[] WindowSpots =
        {
            new Vector4(288f, 1476f, 430f, 560f), new Vector4(792f, 1476f, 430f, 560f), new Vector4(540f, 1518f, 250f, 420f),
        };

        private static readonly Vector2 LampSpot = new Vector2(58f, 1162f);
        private static readonly Vector2 ChimneySpot = new Vector2(775f, 842f);
        private static readonly Vector2[] CatEyes = { new Vector2(804f, 1804f), new Vector2(820f, 1804f) };

        private const int SmokePuffs = 3;
        private const int Gulls = 2;

        private static readonly Color StarColor = new Color(1f, 0.97f, 0.88f, 1f);
        private static readonly Color WarmLight = new Color(1f, 0.85f, 0.56f, 1f);
        private static readonly Color SmokeColor = new Color(0.84f, 0.78f, 0.9f, 1f);
        private static readonly Color CatColor = new Color32(0x1B, 0x14, 0x24, 0xFF);

        private Image[] _stars;
        private Image[] _windows;
        private Image _lamp;
        private Image[] _smoke;
        private Image[] _lids;
        private Image[] _gulls;
        private Sprite _gullUp;
        private Sprite _gullDown;
        private RectTransform _logo;
        private RectTransform _shine;

        /// <param name="scene">Menu/title_bg resmi (1080 x 2340, ekranın altına hizalı).</param>
        /// <param name="logo">Hafifçe süzülen logo (null olabilir).</param>
        /// <param name="shine">Logonun maskesinin içinde soldan sağa geçen ışık (null olabilir).</param>
        public static TitleScene Attach(RectTransform scene, RectTransform logo, RectTransform shine)
        {
            var t = scene.gameObject.AddComponent<TitleScene>();
            t._logo = logo;
            t._shine = shine;
            t.Build(scene);
            t.Update();
            return t;
        }

        private void Build(RectTransform scene)
        {
            var glow = Art.Get("UI/glow");
            var sparkle = Art.Icon("sparkle");

            _windows = new Image[glow != null ? WindowSpots.Length : 0];
            for (int i = 0; i < _windows.Length; i++)
            {
                var w = WindowSpots[i];
                _windows[i] = Spot(scene, glow, WarmLight, "WindowGlow", w.x, w.y, w.z, w.w);
            }
            if (glow != null) _lamp = Spot(scene, glow, WarmLight, "LampGlow", LampSpot.x, LampSpot.y, 330f, 330f);

            _stars = new Image[sparkle != null ? StarSpots.Length : 0];
            for (int i = 0; i < _stars.Length; i++)
                _stars[i] = Spot(scene, sparkle, StarColor, "Star", StarSpots[i].x, StarSpots[i].y, StarSpots[i].z, StarSpots[i].z);

            _smoke = new Image[glow != null ? SmokePuffs : 0];
            for (int i = 0; i < _smoke.Length; i++)
                _smoke[i] = Spot(scene, glow, SmokeColor, "Smoke", ChimneySpot.x, ChimneySpot.y, 40f, 40f);

            _lids = new Image[CatEyes.Length];
            for (int i = 0; i < _lids.Length; i++)
                _lids[i] = Spot(scene, Sprites.Circle, CatColor, "CatLid", CatEyes[i].x, CatEyes[i].y, 13f, 10f);

            _gullUp = Art.Get("Menu/gull_up");
            _gullDown = Art.Get("Menu/gull_down");
            _gulls = new Image[_gullUp != null && _gullDown != null ? Gulls : 0];
            for (int i = 0; i < _gulls.Length; i++)
                _gulls[i] = Spot(scene, _gullUp, Color.white, "Gull", -300f, 700f, 140f, 70f);
        }

        /// <summary>Çizimin üstüne, çizimin piksel koordinatıyla bir resim koyar (merkezinden).</summary>
        private static Image Spot(RectTransform scene, Sprite sprite, Color color, string name, float x, float y, float w, float h)
        {
            var img = UIKit.MakeImage(scene, sprite, color, name);
            UIKit.Set(img.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, -y), new Vector2(w, h));
            return img;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            const float Tau = Mathf.PI * 2f;

            // Yıldızlar: çoğu zaman sönük, arada bir parlar
            for (int i = 0; i < _stars.Length; i++)
            {
                float period = 2.3f + (i * 0.61f) % 2f;
                float k = 0.5f + 0.5f * Mathf.Sin(t * Tau / period + i * 1.9f);
                k = k * k * k;
                _stars[i].color = new Color(StarColor.r, StarColor.g, StarColor.b, 0.12f + 0.88f * k);
                float size = StarSpots[i].z * (0.7f + 0.5f * k);
                _stars[i].rectTransform.sizeDelta = new Vector2(size, size);
            }

            // Vitrinler nefes alır gibi; lamba hafifçe titrer
            for (int i = 0; i < _windows.Length; i++)
                _windows[i].color = new Color(WarmLight.r, WarmLight.g, WarmLight.b, 0.1f + 0.06f * (0.5f + 0.5f * Mathf.Sin(t * 1.1f + i * 1.7f)));
            if (_lamp != null)
            {
                float flicker = 0.3f + 0.05f * Mathf.Sin(t * 6.7f) * Mathf.Sin(t * 2.3f + 1f) + 0.025f * Mathf.Sin(t * 17.9f);
                _lamp.color = new Color(WarmLight.r, WarmLight.g, WarmLight.b, flicker);
            }

            // Bacadan duman: yükselir, büyür, sağa savrulur, kaybolur
            for (int i = 0; i < _smoke.Length; i++)
            {
                const float life = 4.8f;
                float p = Mathf.Repeat(t + i * life / SmokePuffs, life) / life;
                float x = ChimneySpot.x + p * 46f + Mathf.Sin(p * 5f + i) * 7f;
                float y = ChimneySpot.y - 10f - p * 160f;
                float size = 26f + p * 96f;
                var rt = _smoke[i].rectTransform;
                rt.anchoredPosition = new Vector2(x, -y);
                rt.sizeDelta = new Vector2(size, size * 0.85f);
                _smoke[i].color = new Color(SmokeColor.r, SmokeColor.g, SmokeColor.b, 0.3f * Mathf.Sin(p * Mathf.PI));
            }

            // Kedi göz kırpar (arada bir iki kez üst üste)
            float b = Mathf.Repeat(t, 4.3f);
            bool blink = b < 0.13f || (Mathf.Repeat(t, 17.2f) < 4.3f && b > 0.3f && b < 0.42f);
            for (int i = 0; i < _lids.Length; i++) _lids[i].enabled = blink;

            // Martılar: arada bir gökyüzünü bir uçtan öbür uca geçer
            for (int i = 0; i < _gulls.Length; i++) FlyGull(i, t);

            // Logo: hafifçe süzülür, arada bir üstünden ışık geçer
            if (_logo != null) _logo.anchoredPosition = new Vector2(0f, Mathf.Sin(t * Tau / 5.5f) * 7f);
            if (_shine != null)
            {
                var area = ((RectTransform)_shine.parent).rect;
                const float cycle = 6.5f, sweep = 1.15f;
                float p = Mathf.Repeat(t - 1.4f, cycle) / sweep;
                float x = p < 1f ? Mathf.Lerp(-0.62f, 0.62f, p) * area.width : -2f * area.width;
                _shine.anchoredPosition = new Vector2(x, 0f);
                _shine.sizeDelta = new Vector2(area.width * 0.12f, area.height * 1.7f);
                _shine.localRotation = Quaternion.Euler(0f, 0f, -18f);
            }
        }

        private void FlyGull(int i, float t)
        {
            float period = 23f + 9f * i, flight = 15f + 4f * i;
            float tt = t + 6f + i * 13.7f;
            int cycle = Mathf.FloorToInt(tt / period);
            float u = (tt - cycle * period) / flight;
            var gull = _gulls[i];
            if (u > 1f)
            {
                gull.enabled = false;
                return;
            }
            gull.enabled = true;
            bool right = Hash(cycle, i) < 0.5f;
            float scale = 0.5f + Hash(cycle, i + 31) * 0.3f;
            float y = 580f + Hash(cycle, i + 17) * 260f + Mathf.Sin(u * Mathf.PI * 2.5f + i) * 16f;
            float x = right ? Mathf.Lerp(-120f, 1200f, u) : Mathf.Lerp(1200f, -120f, u);
            var rt = gull.rectTransform;
            rt.anchoredPosition = new Vector2(x, -y);
            rt.localScale = new Vector3(right ? scale : -scale, scale, 1f);
            bool glide = Mathf.Sin(t * 0.8f + i * 2f) > 0.35f;
            gull.sprite = glide || Mathf.FloorToInt(t * 3.4f + i * 0.5f) % 2 == 0 ? _gullUp : _gullDown;
        }

        /// <summary>0..1 arası, girdilerine göre hep aynı "rastgele" sayı.</summary>
        private static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }

    /// <summary>Siyahtan açılış: resim, verilen andan başlayarak saydamlaşır ve kendini siler.</summary>
    public sealed class FadeAway : MonoBehaviour
    {
        private Image _image;
        private float _start;
        private float _duration;

        /// <param name="start">Saydamlaşmanın başladığı an (Time.unscaledTime); ekran yeniden çizilse de aynı yerden sürer.</param>
        public static void Play(Image image, float start, float duration)
        {
            var f = image.gameObject.AddComponent<FadeAway>();
            f._image = image;
            f._start = start;
            f._duration = Mathf.Max(0.01f, duration);
            f.Update();
        }

        private void Update()
        {
            float p = (Time.unscaledTime - _start) / _duration;
            if (p >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            var c = _image.color;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p));
            _image.color = c;
        }
    }
}
