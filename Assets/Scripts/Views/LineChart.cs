using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Çizgi grafik (banka): değerler soldan sağa; altı renkli geçişle dolar, son nokta yuvarlakla işaretlenir.
    /// Değerler slots'tan azsa çizgi sağa yaslanır, sol taraf boş kalır.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LineChart : MaskableGraphic
    {
        private const float Thickness = 7f;
        private const float Dot = 13f;

        private readonly List<float> _values = new List<float>(); // 0 (alt) .. 1 (üst)
        private int _slots;
        private float _baseline = -1f;

        /// <summary>values lo ile hi arasında çizilir; baseline verilirse o değerde ince kesik çizgi durur.</summary>
        public void Set(IList<double> values, double lo, double hi, int slots, double? baseline = null)
        {
            _values.Clear();
            double span = System.Math.Max(1e-9, hi - lo);
            foreach (var v in values) _values.Add(Mathf.Clamp01((float)((v - lo) / span)));
            _slots = Mathf.Max(slots, _values.Count);
            _baseline = baseline.HasValue ? (float)((baseline.Value - lo) / span) : -1f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (_values.Count == 0 || r.width <= 1f) return;
            float x0 = r.xMin + Dot, w = r.width - Dot * 2f, y0 = r.yMin + Dot, h = r.height - Dot * 2f;

            if (_baseline >= 0f && _baseline <= 1f)
                for (float x = r.xMin; x < r.xMax - 4f; x += 26f)
                    Quad(vh, new Vector2(x, y0 + h * _baseline - 1.5f), new Vector2(Mathf.Min(x + 14f, r.xMax), y0 + h * _baseline + 1.5f), new Color(1f, 1f, 1f, 0.28f));

            float step = _slots > 1 ? w / (_slots - 1) : 0f;
            int first = _slots - _values.Count;
            var pts = new Vector2[_values.Count];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(x0 + (first + i) * step, y0 + _values[i] * h);

            Color top = color, bottom = color;
            top.a *= 0.38f;
            bottom.a = 0f;
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                // Dolgu: üstte koyu, altta saydam (yüksekliğe göre)
                Vector2 a = pts[i], b = pts[i + 1];
                int n = vh.currentVertCount;
                vh.AddVert(a, Fade(bottom, top, (a.y - r.yMin) / r.height), Vector2.zero);
                vh.AddVert(b, Fade(bottom, top, (b.y - r.yMin) / r.height), Vector2.zero);
                vh.AddVert(new Vector2(b.x, r.yMin), bottom, Vector2.zero);
                vh.AddVert(new Vector2(a.x, r.yMin), bottom, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n + 2, n + 3, n);
            }
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1], d = (b - a).normalized, side = new Vector2(-d.y, d.x) * (Thickness * 0.5f);
                int n = vh.currentVertCount;
                vh.AddVert(a + side, color, Vector2.zero);
                vh.AddVert(b + side, color, Vector2.zero);
                vh.AddVert(b - side, color, Vector2.zero);
                vh.AddVert(a - side, color, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n + 2, n + 3, n);
                Disc(vh, a, Thickness * 0.5f, color, 10); // köşelerde kırık görünmesin
            }
            var last = pts[pts.Length - 1];
            Disc(vh, last, Dot, Color.white, 24);
            Disc(vh, last, Dot * 0.62f, color, 24);
        }

        private static Color Fade(Color a, Color b, float t)
        {
            var c = b;
            c.a = Mathf.Lerp(a.a, b.a, Mathf.Clamp01(t));
            return c;
        }

        private static void Quad(VertexHelper vh, Vector2 min, Vector2 max, Color c)
        {
            int n = vh.currentVertCount;
            vh.AddVert(min, c, Vector2.zero);
            vh.AddVert(new Vector2(min.x, max.y), c, Vector2.zero);
            vh.AddVert(max, c, Vector2.zero);
            vh.AddVert(new Vector2(max.x, min.y), c, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n + 2, n + 3, n);
        }

        private static void Disc(VertexHelper vh, Vector2 center, float radius, Color c, int sides)
        {
            int n = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, Vector2.zero);
                if (i > 0) vh.AddTriangle(n, n + i + 1, n + i);
            }
        }
    }
}
