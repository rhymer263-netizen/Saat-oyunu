using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Yan yana dizili, parmakla sağa sola kaydırılan fotoğraflar (ilan sayfası). Yanlarda ‹ › düğmeleri, altta noktalar,
    /// fotoğrafın adı ve "2 / 5" sayacı vardır; decorate verilirse her fotoğrafın üstüne bir şey eklenebilir. Parmak dikey giderse hareket sayfanın kendi kaydırmasına bırakılır.
    /// </summary>
    public sealed class PhotoStrip : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float FlickSpeed = 700f; // bu hızdan (birim/sn) çabuk savrulursa yarıyı geçmese de sonraki fotoğrafa geçer

        private readonly List<Image> _dots = new List<Image>();
        private RectTransform _strip;
        private ScrollRect _page;
        private Canvas _canvas;
        private Text _count, _name;
        private GameObject _prev, _next;
        private Func<int, string> _names;
        private Action<int> _changed;
        private float _width, _x, _velocity;
        private int _total, _index;
        private bool _dragging, _vertical;

        public static PhotoStrip Create(RectTransform frame, ScrollRect page, float width, int total, int index,
            Func<int, string> path, Func<int, string> names, Action<int> changed, Action<int, RectTransform> decorate = null)
        {
            var hit = UIKit.MakeImage(frame, null, new Color(0f, 0f, 0f, 0f), "PhotoStrip");
            hit.raycastTarget = true; // sürükleme burada yakalanır
            UIKit.Stretch(hit.rectTransform);
            var s = hit.gameObject.AddComponent<PhotoStrip>();
            s._page = page;
            s._width = width;
            s._total = total;
            s._index = Mathf.Clamp(index, 0, total - 1);
            s._names = names;
            s._changed = changed;
            s.Build(path, decorate);
            return s;
        }

        private void Build(Func<int, string> path, Action<int, RectTransform> decorate)
        {
            _strip = UIKit.MakeRect("Strip", transform);
            _strip.anchorMin = new Vector2(0f, 0f);
            _strip.anchorMax = new Vector2(0f, 1f);
            _strip.pivot = new Vector2(0f, 0.5f);
            _strip.sizeDelta = new Vector2(_width * _total, 0f);
            for (int i = 0; i < _total; i++)
            {
                var img = UIKit.MakeArt(_strip, path(i), "Photo" + (i + 1));
                img.preserveAspect = true;
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(_width, 0f);
                rt.anchoredPosition = new Vector2(i * _width, 0f);
                if (decorate != null) decorate(i, rt); // fotoğrafla birlikte kayan yazı (dükkânın tabelası)
            }
            _x = -_index * _width;
            _strip.anchoredPosition = new Vector2(_x, 0f);

            // Altta koyu geçiş: beyaz fotoğrafta da noktalar okunsun
            var shade = UIKit.MakeShadeOverlay(transform, new Color(0f, 0f, 0f, 0.5f));
            shade.raycastTarget = false;
            UIKit.DockBottom(shade.rectTransform, 120f);

            _prev = Arrow(true);
            _next = Arrow(false);

            float gap = 30f;
            for (int i = 0; i < _total && _total > 1; i++)
            {
                var dot = UIKit.MakeCircle(transform, Color.white, "Dot");
                UIKit.PlaceBottom(dot.rectTransform, (i - (_total - 1) * 0.5f) * gap, 32f, 16f, 16f, new Vector2(0.5f, 0.5f));
                _dots.Add(dot);
            }

            var chip = UIKit.MakePanel(transform, new Color(0f, 0f, 0f, 0.62f), 14f, "Count");
            UIKit.Set(chip.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 14f), new Vector2(104f, 44f));
            chip.gameObject.SetActive(_total > 1); // tek fotoğrafta sayaç ve nokta yok
            _count = UIKit.MakeBold(chip.transform, "", 26, Color.white, TextAnchor.MiddleCenter);
            UIKit.Stretch(_count.rectTransform);

            _name = UIKit.MakeBold(transform, "", 28, Color.white, TextAnchor.MiddleLeft);
            UIKit.AddShadow(_name, new Color(0f, 0f, 0f, 0.6f), 2f);
            UIKit.Set(_name.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 14f), new Vector2(330f, 44f));
            Mark();
        }

        private GameObject Arrow(bool left)
        {
            var back = UIKit.MakeCircle(transform, new Color(0f, 0f, 0f, 0.5f), left ? "Prev" : "Next");
            float side = left ? 0f : 1f;
            UIKit.Set(back.rectTransform, new Vector2(side, 0.5f), new Vector2(side, 0.5f), new Vector2(left ? 18f : -18f, 0f), new Vector2(92f, 92f));
            var icon = UIKit.MakeIcon(back.transform, "arrowleft", 44f, Color.white);
            UIKit.Place(icon.rectTransform, 44f, 44f, left ? -3f : 3f, 0f);
            if (!left) icon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            UIKit.AddButton(back, () => Go(_index + (left ? -1 : 1)));
            return back.gameObject;
        }

        private void Go(int index)
        {
            index = Mathf.Clamp(index, 0, _total - 1);
            if (index == _index) return;
            _index = index;
            Mark();
            if (_changed != null) _changed(index);
        }

        private void Mark()
        {
            for (int i = 0; i < _dots.Count; i++)
                _dots[i].color = new Color(1f, 1f, 1f, i == _index ? 1f : 0.45f);
            _count.text = (_index + 1) + " / " + _total;
            _name.text = _names(_index);
            _prev.SetActive(_index > 0);
            _next.SetActive(_index < _total - 1);
        }

        private void Update()
        {
            if (_dragging) return;
            float target = -_index * _width;
            if (Mathf.Abs(_x - target) < 0.5f && _x == _strip.anchoredPosition.x) return;
            _x = Mathf.Abs(_x - target) < 0.5f ? target : Mathf.Lerp(_x, target, 1f - Mathf.Exp(-14f * Mathf.Min(Time.unscaledDeltaTime, 0.1f)));
            _strip.anchoredPosition = new Vector2(_x, 0f);
        }

        // ------------------------------------------------------------------
        //  Sürükleme

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (_page != null) _page.OnInitializePotentialDrag(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            var move = e.position - e.pressPosition;
            _vertical = Mathf.Abs(move.y) > Mathf.Abs(move.x);
            if (_vertical)
            {
                if (_page != null) _page.OnBeginDrag(e);
                return;
            }
            _dragging = true;
            _velocity = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (_vertical)
            {
                if (_page != null) _page.OnDrag(e);
                return;
            }
            if (!_dragging) return;
            float dx = e.delta.x / Scale();
            float min = -(_total - 1) * _width;
            if (_x + dx > 0f || _x + dx < min) dx *= 0.35f; // ilk ve son fotoğrafta lastik gibi direnir
            _x += dx;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            _velocity = Mathf.Lerp(_velocity, dx / dt, 0.4f);
            _strip.anchoredPosition = new Vector2(_x, 0f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_vertical)
            {
                _vertical = false;
                if (_page != null) _page.OnEndDrag(e);
                return;
            }
            if (!_dragging) return;
            _dragging = false;
            int target = Mathf.RoundToInt(-_x / _width);
            if (target == _index && Mathf.Abs(_velocity) > FlickSpeed) target += _velocity < 0f ? 1 : -1;
            Go(Mathf.Clamp(target, _index - 1, _index + 1));
        }

        private float Scale()
        {
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            return _canvas != null && _canvas.rootCanvas.scaleFactor > 0.01f ? _canvas.rootCanvas.scaleFactor : 1f;
        }
    }
}
