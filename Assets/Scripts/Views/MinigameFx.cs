using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Mini oyunlar için hafif arayüz efektleri: parçacık patlamaları (köpük, kıvılcım, konfeti, duman), uçan
    /// yazılar ("Temiz!", "Kombo x3") ve sarsıntı. Hepsi Image/Text ile, tek bir Update'te güncellenir.
    /// </summary>
    public sealed class MinigameFx : MonoBehaviour
    {
        private const int MaxParticles = 260;

        private sealed class Particle
        {
            public RectTransform Rect;
            public Graphic Graphic;
            public Vector2 Velocity;
            public float Gravity;
            public float Life, Age;
            public float Spin;
            public float StartScale, EndScale;
            public float Alpha;
            public bool IsText;
        }

        private readonly List<Particle> _live = new List<Particle>();
        private RectTransform _layer;
        private RectTransform _shakeTarget;
        private Vector2 _shakeBase;
        private float _shake;

        public static MinigameFx Create(RectTransform parent)
        {
            var layer = UIKit.MakeRect("Fx", parent);
            UIKit.Stretch(layer);
            layer.SetAsLastSibling();
            var fx = layer.gameObject.AddComponent<MinigameFx>();
            fx._layer = layer;
            return fx;
        }

        /// <summary>Efekt katmanını en üste al (yeni eklenen oyun parçalarının üstünde kalsın).</summary>
        public void BringToFront() => _layer.SetAsLastSibling();

        /// <summary>Bir noktadan her yöne parçacık saç.</summary>
        public void Burst(Vector2 pos, Color color, int count, float speed = 420f, float size = 16f, float gravity = -900f,
            float life = 0.6f, bool square = false)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float s = speed * Random.Range(0.35f, 1f);
                var c = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
                Spawn(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, c, size * Random.Range(0.6f, 1.3f), gravity,
                    life * Random.Range(0.7f, 1.2f), square, square ? Random.Range(-540f, 540f) : 0f, 1f, 0.2f);
            }
        }

        /// <summary>Yukarı süzülen yumuşak parçacıklar (köpük, duman).</summary>
        public void Float(Vector2 pos, Color color, int count, float size, float rise = 120f, float life = 0.9f, float spread = 30f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = pos + Random.insideUnitCircle * spread;
                var v = new Vector2(Random.Range(-40f, 40f), rise * Random.Range(0.6f, 1.3f));
                Spawn(p, v, color, size * Random.Range(0.6f, 1.4f), 0f, life * Random.Range(0.7f, 1.3f), false, 0f, 0.5f, 1.4f);
            }
        }

        /// <summary>Kıvılcım: hızlı, küçük, yerçekimli, bir yöne doğru.</summary>
        public void Sparks(Vector2 pos, Vector2 direction, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var dir = (direction.sqrMagnitude > 0.01f ? direction.normalized : Random.insideUnitCircle.normalized);
                dir = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-55f, 55f)) * dir);
                var c = Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.45f, 0.1f), Random.value);
                Spawn(pos, dir * Random.Range(300f, 700f), c, Random.Range(6f, 11f), -1400f, Random.Range(0.25f, 0.45f), true, 0f, 1f, 0.3f);
            }
        }

        /// <summary>Ekranın üstünden yağan renkli konfeti.</summary>
        public void Confetti(int count = 90)
        {
            var r = _layer.rect;
            Color[] colors =
            {
                Theme.GoldLight, Theme.Positive, new Color(0.35f, 0.6f, 1f), new Color(1f, 0.4f, 0.55f), Color.white,
            };
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector2(Random.Range(r.xMin, r.xMax), r.yMax + Random.Range(0f, 200f));
                var v = new Vector2(Random.Range(-120f, 120f), Random.Range(-500f, -200f));
                Spawn(pos, v, colors[i % colors.Length], Random.Range(14f, 24f), -300f, Random.Range(2f, 3.2f), true,
                    Random.Range(-400f, 400f), 1f, 1f);
            }
        }

        /// <summary>Uçan yazı (ör. "+%2", "Temiz!").</summary>
        public void Popup(Vector2 pos, string text, Color color, int size = 48)
        {
            var t = UIKit.MakeBold(_layer, text, size, color, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddShadow(t, new Color(0f, 0f, 0f, 0.7f), 3f);
            var rt = t.rectTransform;
            UIKit.Place(rt, 600f, size * 1.6f, pos.x, pos.y);
            Add(new Particle
            {
                Rect = rt, Graphic = t, Velocity = new Vector2(0f, 160f), Gravity = 0f, Life = 1.1f, StartScale = 0.6f,
                EndScale = 1.15f, Alpha = 1f, IsText = true,
            });
        }

        /// <summary>Bir hedefi kısa süre sars (yanlış hamle).</summary>
        public void Shake(RectTransform target, float amount = 18f)
        {
            if (target == null) return;
            if (_shakeTarget != target)
            {
                if (_shakeTarget != null) _shakeTarget.anchoredPosition = _shakeBase;
                _shakeTarget = target;
                _shakeBase = target.anchoredPosition;
            }
            _shake = Mathf.Max(_shake, amount);
        }

        private void Spawn(Vector2 pos, Vector2 velocity, Color color, float size, float gravity, float life, bool square,
            float spin, float startScale, float endScale)
        {
            if (_live.Count >= MaxParticles) return;
            var img = square ? UIKit.MakeImage(_layer, null, color, "P") : UIKit.MakeCircle(_layer, color, "P");
            img.raycastTarget = false;
            var rt = img.rectTransform;
            UIKit.Place(rt, size, square ? size * 0.6f : size, pos.x, pos.y);
            Add(new Particle
            {
                Rect = rt, Graphic = img, Velocity = velocity, Gravity = gravity, Life = Mathf.Max(0.05f, life), Spin = spin,
                StartScale = startScale, EndScale = endScale, Alpha = color.a,
            });
        }

        private void Add(Particle p)
        {
            p.Rect.localScale = Vector3.one * p.StartScale;
            _live.Add(p);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += dt;
                if (p.Rect == null || p.Age >= p.Life)
                {
                    if (p.Rect != null) Destroy(p.Rect.gameObject);
                    _live.RemoveAt(i);
                    continue;
                }
                float k = p.Age / p.Life;
                p.Velocity += new Vector2(0f, p.Gravity * dt);
                if (p.IsText) p.Velocity *= Mathf.Exp(-3f * dt);
                p.Rect.anchoredPosition += p.Velocity * dt;
                if (p.Spin != 0f) p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Rect.localEulerAngles.z + p.Spin * dt);
                float scale = p.IsText
                    ? (k < 0.15f ? Mathf.Lerp(p.StartScale, p.EndScale, k / 0.15f) : p.EndScale)
                    : Mathf.Lerp(p.StartScale, p.EndScale, k);
                p.Rect.localScale = Vector3.one * scale;
                var c = p.Graphic.color;
                float fade = p.IsText ? (k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f) : 1f - k * k;
                p.Graphic.color = new Color(c.r, c.g, c.b, p.Alpha * fade);
            }

            if (_shakeTarget != null)
            {
                if (_shake > 0.5f)
                {
                    _shake *= Mathf.Exp(-14f * dt);
                    _shakeTarget.anchoredPosition = _shakeBase + Random.insideUnitCircle * _shake;
                }
                else
                {
                    _shakeTarget.anchoredPosition = _shakeBase;
                    _shakeTarget = null;
                    _shake = 0f;
                }
            }
        }
    }
}
