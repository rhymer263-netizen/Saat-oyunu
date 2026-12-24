using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Halka gösterge: dolu kısmı color, kalanı soluk (kredi limiti, sigortalı saatler).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RingGauge : MaskableGraphic
    {
        private const int Steps = 72;

        private float _value;
        private float _thickness = 20f;

        public void Set(float value, float thickness)
        {
            _value = Mathf.Clamp01(value);
            _thickness = thickness;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Arc(vh, 1f, new Color(1f, 1f, 1f, 0.12f));
            if (_value > 0f) Arc(vh, _value, color);
        }

        /// <summary>Tepeden başlayıp saat yönünde döner.</summary>
        private void Arc(VertexHelper vh, float part, Color c)
        {
            var r = rectTransform.rect;
            float outer = Mathf.Min(r.width, r.height) * 0.5f, inner = outer - _thickness;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Steps * part));
            int n = vh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * 0.5f - part * i / steps * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(r.center + d * outer, c, Vector2.zero);
                vh.AddVert(r.center + d * inner, c, Vector2.zero);
                if (i == 0) continue;
                int k = n + i * 2;
                vh.AddTriangle(k - 2, k, k + 1);
                vh.AddTriangle(k + 1, k - 1, k - 2);
            }
        }
    }
}
