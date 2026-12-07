using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Arayüzü telefonun "güvenli alanına" (çentik, yuvarlak köşe, alt çubuk dışı) sığdırır.
    /// Ayrıca yatay ekranda / tablette / Editor'de içeriği ortada telefon genişliğinde bir sütunda tutar.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        public CanvasScaler Scaler;
        public RectTransform CanvasRect;
        public float MaxColumnWidth = 1080f;

        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;
        private float _lastCanvasWidth = -1f;

        private void Awake()
        {
            _rt = (RectTransform)transform;
        }

        private void Update()
        {
            Apply(false);
        }

        public void Apply(bool force)
        {
            if (_rt == null) _rt = (RectTransform)transform;
            var safe = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            float canvasWidth = CanvasRect != null ? CanvasRect.rect.width : 0f;

            if (!force && safe == _lastSafeArea && screen == _lastScreen && Mathf.Approximately(canvasWidth, _lastCanvasWidth))
                return;
            _lastSafeArea = safe;
            _lastScreen = screen;
            _lastCanvasWidth = canvasWidth;

            if (screen.x <= 0 || screen.y <= 0) return;

            // Dikeyde genişliğe, yatayda yüksekliğe göre ölçekle (yazılar her zaman okunur kalsın).
            if (Scaler != null) Scaler.matchWidthOrHeight = screen.x > screen.y ? 1f : 0f;

            var min = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            var max = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            _rt.anchorMin = min;
            _rt.anchorMax = max;

            float width = canvasWidth * (max.x - min.x);
            float inset = width > MaxColumnWidth * 1.15f ? (width - MaxColumnWidth) * 0.5f : 0f;
            _rt.offsetMin = new Vector2(inset, 0f);
            _rt.offsetMax = new Vector2(-inset, 0f);
        }
    }
}
