using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Sahnedeki bir grubu (müşteri, balon, tezgâhtaki saat) ekran kısa kaldığında orantılı küçültür.
    /// Grup ebeveyninin altına göre konumlanır; pivotunun üstünde DesignHeight kadar yer kaplar.
    /// </summary>
    public sealed class FitScale : MonoBehaviour
    {
        /// <summary>Grubun pivotundan yukarı kapladığı yükseklik.</summary>
        public float DesignHeight = 1000f;

        /// <summary>Pivotun ebeveynin alt kenarından yüksekliği.</summary>
        public float BottomOffset;

        /// <summary>Üstte boş kalması gereken alan (üst bilgi çubuğu).</summary>
        public float ReservedTop;

        public float MinScale = 0.7f;

        private RectTransform _rt;
        private float _lastHeight = -1f;

        public static FitScale Attach(RectTransform target, float designHeight, float bottomOffset, float reservedTop)
        {
            var fit = target.gameObject.AddComponent<FitScale>();
            fit.DesignHeight = designHeight;
            fit.BottomOffset = bottomOffset;
            fit.ReservedTop = reservedTop;
            fit.Apply();
            return fit;
        }

        private void LateUpdate()
        {
            Apply();
        }

        public void Apply()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            var parent = _rt.parent as RectTransform;
            if (parent == null) return;
            float h = parent.rect.height;
            if (h <= 0f || Mathf.Approximately(h, _lastHeight)) return;
            _lastHeight = h;
            float available = h - BottomOffset - ReservedTop;
            float s = Mathf.Clamp(available / Mathf.Max(1f, DesignHeight), MinScale, 1f);
            _rt.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Pasif düğmenin gri görünüşü; yeniden etkin olunca asıl renkler geri gelir (bkz. UIKit.SetInteractable).</summary>
    public sealed class DisabledLook : MonoBehaviour
    {
        private Graphic[] _parts;
        private Color[] _colors;

        public void Apply(bool disabled, Color fill, Color text)
        {
            if (_parts == null)
            {
                _parts = GetComponentsInChildren<Graphic>(true);
                _colors = new Color[_parts.Length];
                for (int i = 0; i < _parts.Length; i++) _colors[i] = _parts[i].color;
            }
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] == null) continue;
                if (!disabled)
                {
                    _parts[i].color = _colors[i];
                    continue;
                }
                // Zemin gri, yazı ve ikon açık gri; aradaki süsler (yuvarlak düğmenin yüzü gibi) kendi tonunun grisi.
                bool ink = _parts[i] is Text || _parts[i].name == "Icon";
                var c = _colors[i];
                float gray = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) * 0.85f;
                _parts[i].color = _parts[i].gameObject == gameObject ? fill : ink ? text : new Color(gray, gray, gray, c.a);
            }
        }
    }

    /// <summary>Hafifçe büyüyüp küçülen nesne (haritada bulunduğun semt, dikkat çeken buton).</summary>
    public sealed class Pulse : MonoBehaviour
    {
        public float Amount = 0.08f;
        public float Period = 1.4f;

        private Vector3 _base;
        private bool _ready;

        public static Pulse Attach(Component target, float amount, float period)
        {
            var p = target.gameObject.AddComponent<Pulse>();
            p.Amount = amount;
            p.Period = period;
            return p;
        }

        private void Update()
        {
            if (!_ready)
            {
                _base = transform.localScale;
                _ready = true;
            }
            float k = 1f + Amount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / Mathf.Max(0.1f, Period)));
            transform.localScale = _base * k;
        }
    }

    /// <summary>Kart çevirme: nesne yatayda sıfırdan açılır (biraz taşıp yerine oturur), sonra kendini siler.</summary>
    public sealed class FlipIn : MonoBehaviour
    {
        private Vector3 _base;
        private float _delay;
        private float _duration;
        private float _time;

        public static FlipIn Play(Component target, float delay = 0f, float duration = 0.35f)
        {
            var f = target.gameObject.AddComponent<FlipIn>();
            f._base = target.transform.localScale;
            f._delay = Mathf.Max(0f, delay);
            f._duration = Mathf.Max(0.01f, duration);
            f.Apply(0f); // ilk karede kapalı görünsün
            return f;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01((_time - _delay) / _duration);
            Apply(p);
            if (p >= 1f)
            {
                transform.localScale = _base;
                Destroy(this);
            }
        }

        private void Apply(float p)
        {
            // ease-out-back: hızlı açılır, biraz taşar, yerine oturur
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float q = p - 1f;
            float e = p <= 0f ? 0f : 1f + c3 * q * q * q + c1 * q * q;
            transform.localScale = new Vector3(_base.x * Mathf.Max(0.001f, e), _base.y, _base.z);
        }
    }

    /// <summary>Ekrana kayarak ve belirerek giriş (yeni gelen müşteri, açılan sayfa).</summary>
    public sealed class SlideIn : MonoBehaviour
    {
        private RectTransform _rt;
        private CanvasGroup _group;
        private Vector2 _target;
        private Vector2 _from;
        private float _duration;
        private float _delay;
        private float _time;

        /// <summary>Nesneyi şu anki konumuna, from kadar uzaktan kaydırarak getirir.</summary>
        public static SlideIn Play(RectTransform rt, Vector2 from, float duration = 0.3f, float delay = 0f)
        {
            var s = rt.gameObject.AddComponent<SlideIn>();
            s._rt = rt;
            s._target = rt.anchoredPosition;
            s._from = from;
            s._duration = Mathf.Max(0.01f, duration);
            s._delay = delay;
            s._group = rt.GetComponent<CanvasGroup>();
            if (s._group == null) s._group = rt.gameObject.AddComponent<CanvasGroup>();
            s.Apply(0f); // ilk karede yanlış yerde görünmesin
            return s;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01((_time - _delay) / _duration);
            Apply(p);
            if (p >= 1f) Destroy(this);
        }

        private void Apply(float p)
        {
            float e = 1f - (1f - p) * (1f - p) * (1f - p); // yavaşlayarak dur
            _rt.anchoredPosition = _target + _from * (1f - e);
            _group.alpha = e;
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
