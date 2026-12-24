using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Fener ışığı: elektrik kesilince üstüne konduğu alanı karartır, ortasında titreyen yuvarlak bir aydınlık bırakır.
    /// Dokunmalı kurulursa ışık parmağın altında gezer (saatin kadranını ve makinesini fenerle okumak için).
    /// </summary>
    public sealed class Lantern : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        /// <summary>Dükkânda elektrik kesik mi? (GameUI ekranı kurarken yazar; 3 boyutlu inceleme de buna bakar.)</summary>
        public static bool On;

        private static readonly Color Night = new Color(0.03f, 0.022f, 0.04f);
        private static readonly Color Warm = new Color(0.98f, 0.83f, 0.64f);
        private static Texture2D _hole;

        private RawImage _image;
        private RectTransform _glow;
        private Vector2 _at, _shown;
        private float _radius, _phase;
        private bool _moved, _fromBottom;

        /// <summary>Oyuncu feneri hiç gezdirdi mi?</summary>
        public bool Moved => _moved;

        /// <summary>Alanı karartır. at: ışığın yeri (alanın ortasına göre; fromBottom ise alt kenarın ortasına göre), radius: ışığın karanlığa karıştığı yarıçap.</summary>
        public static Lantern Create(RectTransform area, Vector2 at, float radius, float dark, bool touch = false, float glow = 0.22f, bool fromBottom = false)
        {
            var go = new GameObject("Lantern", typeof(RectTransform), typeof(RawImage));
            go.layer = area.gameObject.layer;
            go.transform.SetParent(area, false);
            var raw = go.GetComponent<RawImage>();
            raw.texture = Hole();
            raw.color = new Color(Night.r, Night.g, Night.b, dark);
            raw.raycastTarget = touch;
            UIKit.Stretch(raw.rectTransform);

            var light = go.AddComponent<Lantern>();
            light._image = raw;
            light._at = light._shown = at;
            light._radius = radius;
            light._phase = at.x * 0.013f;
            light._fromBottom = fromBottom;
            if (glow > 0f)
            {
                go.AddComponent<RectMask2D>(); // ışığın sıcaklığı alanın dışına taşmasın (tablette kenarlara vurmasın)
                var warm = UIKit.MakeArt(go.transform, "UI/glow", "Warm");
                if (warm != null)
                {
                    warm.color = new Color(1f, 0.68f, 0.3f, glow);
                    warm.raycastTarget = false;
                    light._glow = warm.rectTransform;
                }
            }
            light.Apply(1f);
            return light;
        }

        /// <summary>Fenerin aydınlattığı kişi: renkleri hafif kararır ve sıcaklaşır.</summary>
        public static void Tint(Transform root, float power = 1f)
        {
            var t = Color.Lerp(Color.white, Warm, power);
            foreach (var g in root.GetComponentsInChildren<Graphic>(true))
            {
                var c = g.color;
                g.color = new Color(c.r * t.r, c.g * t.g, c.b * t.b, c.a);
            }
        }

        /// <summary>Ortası saydam, kenarı opak yumuşak daire.</summary>
        private static Texture2D Hole()
        {
            if (_hole != null) return _hole;
            const int n = 128;
            _hole = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "LanternHole" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float t = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.38f) / 0.58f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * t * t * (3f - 2f * t)));
                }
            _hole.SetPixels32(px);
            _hole.Apply(false, true);
            return _hole;
        }

        private void Apply(float breathe)
        {
            var r = _image.rectTransform.rect;
            if (r.width < 1f || r.height < 1f) return;
            float d = _radius * 2f * breathe;
            var at = _fromBottom ? new Vector2(_shown.x, _shown.y - r.height / 2f) : _shown;
            _image.uvRect = new Rect(0.5f - (at.x + r.width / 2f) / d, 0.5f - (at.y + r.height / 2f) / d, r.width / d, r.height / d);
            if (_glow == null) return;
            _glow.anchoredPosition = at;
            _glow.sizeDelta = new Vector2(d * 0.95f, d * 0.95f);
        }

        private void Update()
        {
            float t = Time.unscaledTime + _phase;
            _shown = Vector2.Lerp(_shown, _at, 1f - Mathf.Exp(-16f * Mathf.Min(Time.unscaledDeltaTime, 0.1f)));
            Apply(1f + 0.018f * Mathf.Sin(t * 7.3f) + 0.014f * Mathf.Sin(t * 12.7f + 1.3f));
        }

        /// <summary>Işığı alanın içinde bir yere götürür (ortasına göre).</summary>
        public void MoveTo(Vector2 at) => _at = at;

        public void OnPointerDown(PointerEventData e) => Follow(e);

        public void OnDrag(PointerEventData e) => Follow(e);

        private void Follow(PointerEventData e)
        {
            Vector2 local;
            var rt = _image.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out local)) return;
            _moved = true;
            var r = rt.rect;
            _at = new Vector2(Mathf.Clamp(local.x - r.center.x, -r.width / 2f, r.width / 2f), Mathf.Clamp(local.y - r.center.y, -r.height / 2f, r.height / 2f));
        }
    }
}
