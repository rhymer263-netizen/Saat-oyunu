using System;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Arayüzü telefonun ekranına uydurur:
    ///  - Ölçek: 9:16'dan uzun ekranlarda genişliğe (1080), daha geniş ekranlarda (tablet, yatay, Editor)
    ///    yüksekliğe (1920) göre ölçekler; yazılar her cihazda aynı okunur kalır.
    ///  - Sütun: içerik en fazla 1080 birim genişliktedir ve ortalanır.
    ///  - Güvenli alan: çentik ve alt çubuk paylarını (TopInset / BottomInset) hesaplar. Sahne resimleri bu
    ///    payların altına da uzanır; üst bilgi çubuğu ve sekmeler ise bu payların içine yerleşir.
    /// Değerler değişince (döndürme, pencere boyutu) Changed olayı tetiklenir.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        public const float ReferenceWidth = 1080f;
        public const float ReferenceHeight = 1920f;

        public CanvasScaler Scaler;

        /// <summary>Çentik/durum çubuğu payı (sütunun üstünden, arayüz birimiyle).</summary>
        public float TopInset { get; private set; }

        /// <summary>Alt çubuk (ana ekran çizgisi) payı.</summary>
        public float BottomInset { get; private set; }

        /// <summary>Sütunun (ekranın) arayüz birimiyle yüksekliği.</summary>
        public float Height { get; private set; } = ReferenceHeight;

        public event Action Changed;

        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Update()
        {
            Apply(false);
        }

        public void Apply(bool force)
        {
            if (_rt == null) _rt = (RectTransform)transform;
            var screen = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (!force && safe == _lastSafeArea && screen == _lastScreen) return;
            if (screen.x <= 0 || screen.y <= 0) return;
            _lastSafeArea = safe;
            _lastScreen = screen;

            // CanvasScaler ile aynı hesap: genişliğe ya da yüksekliğe göre tek ölçek.
            bool wide = screen.x * ReferenceHeight > screen.y * ReferenceWidth;
            float scale = wide ? screen.y / ReferenceHeight : screen.x / ReferenceWidth;
            if (Scaler != null)
            {
                Scaler.matchWidthOrHeight = wide ? 1f : 0f;
                Scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            }

            float canvasWidth = screen.x / scale;
            float left = Mathf.Max(0f, safe.xMin / scale);
            float right = Mathf.Max(0f, (screen.x - safe.xMax) / scale);
            float bottom = Mathf.Max(0f, safe.yMin / scale);
            float top = Mathf.Max(0f, (screen.y - safe.yMax) / scale);

            float width = canvasWidth - left - right;
            float extra = Mathf.Max(0f, width - ReferenceWidth) * 0.5f;
            _rt.anchorMin = Vector2.zero;
            _rt.anchorMax = Vector2.one;
            _rt.pivot = new Vector2(0.5f, 0.5f);
            _rt.offsetMin = new Vector2(left + extra, 0f);
            _rt.offsetMax = new Vector2(-(right + extra), 0f);

            TopInset = top;
            BottomInset = bottom;
            Height = screen.y / scale;
            Changed?.Invoke();
        }
    }
}
