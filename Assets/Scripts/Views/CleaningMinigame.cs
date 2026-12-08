using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Dükkân temizliği mini oyunu: yerdeki ve camdaki lekeleri parmağınla ovarak sil.
    /// Süre bitince silinen kir oranı (0-1) puan olur; sonucu ShopGame.Clean uygular.
    /// </summary>
    public sealed class CleaningMinigame : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private const float TimeLimit = 12f;
        private const float BrushRadius = 70f;

        private sealed class Spot
        {
            public Image Image;
            public Vector2 Pos;
            public float Radius;
            public float Hp = 1f;
            public float Alpha;
            public float Weight;
        }

        private readonly List<Spot> _spots = new List<Spot>();
        private Func<double, ActionResult> _apply;
        private Action _closed;
        private GameObject _root;
        private RectTransform _area;
        private Text _status;
        private Image _timeFill;
        private MinigameFx _fx;
        private float _time;
        private float _countdown = 1.5f;
        private bool _finished;
        private float _total;
        private Vector2 _last;

        private static readonly Color[] DirtColors =
        {
            new Color(0.36f, 0.26f, 0.16f), new Color(0.30f, 0.24f, 0.18f), new Color(0.45f, 0.38f, 0.26f),
            new Color(0.25f, 0.22f, 0.20f),
        };

        public static void Open(Transform layer, int dirt, Func<double, ActionResult> apply, Action closed)
        {
            var root = UIKit.MakeRect("CleaningGame", layer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 0.82f), "Dim");
            dim.raycastTarget = true;
            UIKit.Stretch(dim.rectTransform);

            var card = UIKit.MakePanel(root, Theme.Brass, 44f, "Card");
            card.raycastTarget = true;
            UIKit.Stretch(card.rectTransform, 24f, 24f, 90f, 90f);
            var inner = UIKit.MakePanel(card.transform, Theme.Panel, 38f, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);

            var title = UIKit.MakeLabel(inner.transform, "Dükkânı Temizle", 54, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(title);
            UIKit.PlaceTop(title.rectTransform, 0f, 30f, 900f, 66f);
            var hint = UIKit.MakeLabel(inner.transform, "Parmağını lekelerin üstünde gezdirerek ovala. Süre bitmeden ne kadar çok silersen o kadar temiz!",
                28, Theme.TextSoft, TextAnchor.MiddleCenter);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(hint.rectTransform, 0f, 98f, 940f, 76f);

            var bar = UIKit.MakePanel(inner.transform, Theme.Well, 14f, "TimeBar");
            UIKit.PlaceTop(bar.rectTransform, 0f, 190f, 900f, 28f);
            var fill = UIKit.MakePanel(bar.transform, Theme.Gold, 14f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            // Zemin: dama karo
            var floor = UIKit.MakePanel(inner.transform, Theme.Hex(0xD9CBB0), 24f, "Floor");
            floor.raycastTarget = true;
            UIKit.Stretch(floor.rectTransform, 30f, 30f, 240f, 190f);
            var tiles = UIKit.MakeRect("Tiles", floor.transform);
            UIKit.Stretch(tiles);
            var grid = tiles.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(120f, 120f);
            for (int i = 0; i < 96; i++)
            {
                var t = UIKit.MakeImage(tiles, null, (i + i / 8) % 2 == 0 ? Theme.Hex(0xE6DAC2) : Theme.Hex(0xCDBE9F), "Tile");
                t.raycastTarget = false;
            }
            floor.gameObject.AddComponent<RectMask2D>();

            var status = UIKit.MakeBold(inner.transform, "", 30, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(status.rectTransform, 0f, 112f, 940f, 44f);

            var mg = floor.gameObject.AddComponent<CleaningMinigame>();
            mg._root = root.gameObject;
            mg._area = floor.rectTransform;
            mg._apply = apply;
            mg._closed = closed;
            mg._status = status;
            mg._timeFill = fill;

            var quit = UIKit.MakeButton(inner.transform, "Bitir", ButtonStyle.Dark, () => mg.Finish(), "check", 80f, 30);
            UIKit.PlaceBottom((RectTransform)quit.transform, 0f, 16f, 320f, 80f);

            mg.Spawn(Mathf.Clamp(dirt, 10, 100));
            mg._fx = MinigameFx.Create(floor.rectTransform);
            SlideIn.Play(card.rectTransform, new Vector2(0f, -40f), 0.22f);
        }

        private void Spawn(int dirt)
        {
            Canvas.ForceUpdateCanvases();
            var size = _area.rect.size;
            if (size.x < 100f) size = new Vector2(960f, 1300f);
            int count = 6 + dirt / 5;
            var rnd = new System.Random(Environment.TickCount);
            for (int i = 0; i < count; i++)
            {
                float r = 30f + (float)rnd.NextDouble() * (dirt >= Property.DirtyLevel ? 70f : 45f);
                var pos = new Vector2((float)(rnd.NextDouble() - 0.5) * (size.x - 2 * r), (float)(rnd.NextDouble() - 0.5) * (size.y - 2 * r));
                var c = DirtColors[rnd.Next(DirtColors.Length)];
                float a = 0.55f + (float)rnd.NextDouble() * 0.35f;
                var img = UIKit.MakeCircle(_area, new Color(c.r, c.g, c.b, a), "Spot");
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(r * 2f, r * 2f * (0.6f + (float)rnd.NextDouble() * 0.4f));
                rt.anchoredPosition = pos;
                rt.localRotation = Quaternion.Euler(0f, 0f, (float)rnd.NextDouble() * 180f);
                var s = new Spot { Image = img, Pos = pos, Radius = r, Alpha = a, Weight = r * r };
                _spots.Add(s);
                _total += s.Weight;
                // Leke içinde daha koyu bir çekirdek
                var core = UIKit.MakeCircle(rt, new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, 0.6f), "Core");
                core.raycastTarget = false;
                core.rectTransform.anchorMin = core.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                core.rectTransform.sizeDelta = rt.sizeDelta * 0.45f;
                core.rectTransform.anchoredPosition = new Vector2(r * 0.15f, -r * 0.1f);
            }
        }

        private float Cleaned
        {
            get
            {
                float done = 0f;
                foreach (var s in _spots) done += s.Weight * (1f - Mathf.Clamp01(s.Hp));
                return _total > 0f ? done / _total : 1f;
            }
        }

        private void Update()
        {
            if (_finished) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_countdown > 0f)
            {
                _countdown -= dt;
                _status.text = "Hazır ol…";
                return;
            }
            _time += dt;
            float left = Mathf.Clamp01(1f - _time / TimeLimit);
            _timeFill.rectTransform.anchorMax = new Vector2(left, 1f);
            _timeFill.color = left > 0.3f ? Theme.Gold : Theme.Negative;
            float cleaned = Cleaned;
            _status.text = "Temizlenen: %" + Mathf.RoundToInt(cleaned * 100f);
            if (cleaned >= 0.995f || _time >= TimeLimit) Finish();
        }

        private bool Local(PointerEventData e, out Vector2 p)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out p);
        }

        public void OnPointerDown(PointerEventData e)
        {
            Vector2 p;
            if (Local(e, out p)) _last = p;
        }

        public void OnDrag(PointerEventData e)
        {
            if (_finished || _countdown > 0f) return;
            Vector2 p;
            if (!Local(e, out p)) return;
            // Alan ortası (0,0); yerel nokta pivot'a göre.
            Vector2 center = p - _area.rect.center;
            float moved = (p - _last).magnitude;
            _last = p;
            bool scrubbed = false;
            foreach (var s in _spots)
            {
                if (s.Hp <= 0f) continue;
                if ((s.Pos - center).magnitude > s.Radius + BrushRadius) continue;
                s.Hp -= moved * 0.006f * (60f / Mathf.Max(30f, s.Radius));
                scrubbed = true;
                if (s.Hp <= 0f)
                {
                    s.Hp = 0f;
                    s.Image.gameObject.SetActive(false);
                    _fx.Float(s.Pos, Theme.GoldLight, 8, 14f);
                    Sfx.Play(Sfx.Kind.Pop, 0.5f, 1.3f);
                }
                else
                {
                    s.Image.color = Theme.WithAlpha(s.Image.color, s.Alpha * (0.25f + 0.75f * s.Hp));
                }
            }
            if (scrubbed) Sfx.Play(Sfx.Kind.Scrub, 0.4f, UnityEngine.Random.Range(0.9f, 1.2f), 0.09f);
        }

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            double score = Cleaned;
            var result = _apply != null ? _apply(score) : ActionResult.Success();
            if (score >= 0.9) _fx.Confetti(60);
            _status.text = score >= 0.9 ? "Pırıl pırıl!" : score >= 0.5 ? "Fena değil." : "Daha çok kir kaldı...";
            Sfx.Play(score >= 0.9 ? Sfx.Kind.Fanfare : Sfx.Kind.Ding, 0.8f, 1f);
            StartCoroutine(CloseSoon());
        }

        private System.Collections.IEnumerator CloseSoon()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            Destroy(_root);
            _closed?.Invoke();
        }
    }
}
