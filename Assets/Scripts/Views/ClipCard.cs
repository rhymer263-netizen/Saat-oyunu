using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// "Nasıl oynanır" penceresi: birkaç saniyelik, başa saran çizgi film (Core/Clips), altında birkaç kelime ve
    /// tek düğme. Bir şey ilk kez yapılırken bir kez çıkar; Ayarlar'dan yeniden izlenebilir.
    /// </summary>
    public sealed class ClipCard : MonoBehaviour
    {
        private const float Width = 960f;
        private const float HoldEnd = 0.6f; // film başa sarmadan önce son karede kısa bekleme

        private sealed class Part
        {
            public ClipActor Actor;
            public RectTransform Rect;
            public Graphic Graphic;
            public Image Image;
            public Sprite A, B;
            public Color Color;
        }

        private Clip _clip;
        private readonly List<Part> _parts = new List<Part>();
        private Text _note;
        private RectTransform _bar;
        private Action _onClose;
        private float _t;
        private string _shown;

        public static ClipCard Open(Transform parent, Clip clip, string button, Action onClose)
        {
            var root = UIKit.MakeRect("ClipCard", parent);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var card = root.gameObject.AddComponent<ClipCard>();
            card._clip = clip;
            card._onClose = onClose;
            card.Build(root, button);
            card.Apply(0f);
            Sfx.Play(Sfx.Kind.Whoosh, 0.35f, 1.2f);
            return card;
        }

        private void Build(RectTransform root, string button)
        {
            var dim = UIKit.MakeImage(root, null, Theme.Overlay, "Dim");
            dim.raycastTarget = true; // arkadaki oyuna dokunulmasın
            UIKit.Stretch(dim.rectTransform);

            var rim = UIKit.MakePanel(root, Theme.Brass, 44f, "Card");
            rim.raycastTarget = true;
            UIKit.AddShadow(rim, new Color(0f, 0f, 0f, 0.5f), 14f);
            var rt = rim.rectTransform;
            UIKit.Place(rt, Width, Width);
            var body = UIKit.MakePanel(rim.transform, Theme.Panel, 38f, "Body");
            UIKit.Stretch(body.rectTransform, 6f, 6f, 6f, 6f);

            var title = UIKit.MakeBold(body.transform, _clip.Title, 50, Theme.Gold, TextAnchor.MiddleCenter);
            UIKit.AddShadow(title);
            UIKit.PlaceTop(title.rectTransform, 0f, 26f, 880f, 66f);

            var view = UIKit.MakeImage(body.transform, null, Theme.Hex((uint)_clip.Back), "View");
            view.raycastTarget = false;
            view.gameObject.AddComponent<RectMask2D>();
            UIKit.PlaceTop(view.rectTransform, 0f, 108f, Clip.Width, Clip.Height);
            foreach (var a in _clip.Actors) _parts.Add(Make(view.rectTransform, a));

            _note = UIKit.MakeBold(body.transform, "", 46, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceTop(_note.rectTransform, 0f, 684f, 900f, 64f);

            var track = UIKit.MakePanel(body.transform, Theme.Well, 4f, "Track");
            UIKit.PlaceTop(track.rectTransform, 0f, 764f, Clip.Width, 8f);
            var fill = UIKit.MakePanel(track.transform, Theme.Gold, 4f, "Fill");
            _bar = fill.rectTransform;
            _bar.anchorMin = Vector2.zero;
            _bar.anchorMax = new Vector2(0f, 1f);
            _bar.offsetMin = _bar.offsetMax = Vector2.zero;

            var ok = UIKit.MakeButton(body.transform, button, ButtonStyle.Green, Close, "play", 112f, 44);
            UIKit.PlaceBottom((RectTransform)ok.transform, 0f, 34f, 520f, 112f);

            SlideIn.Play(rt, new Vector2(0f, -40f), 0.22f);
        }

        private static Part Make(RectTransform view, ClipActor a)
        {
            var color = Theme.Hex((uint)a.Color);
            var p = new Part { Actor = a, Color = color };
            switch (a.Kind)
            {
                case ClipKind.Art:
                case ClipKind.Icon:
                    string path = (a.Kind == ClipKind.Icon ? "Icons/" : "") + a.Source;
                    p.A = a.Cell >= 0 ? Art.Cell(path, a.Cell, a.Cells) : Art.Get(path);
                    if (a.Alt != null) p.B = Art.Get(a.Alt);
                    p.Image = UIKit.MakeImage(view, p.A, color, a.Source);
                    p.Image.preserveAspect = true;
                    p.Image.enabled = p.A != null;
                    p.Graphic = p.Image;
                    break;
                case ClipKind.Box:
                    p.Graphic = UIKit.MakePanel(view, color, a.Radius, "Box");
                    break;
                case ClipKind.Circle:
                    p.Graphic = UIKit.MakeCircle(view, color, "Circle");
                    break;
                case ClipKind.Ring:
                    p.Graphic = UIKit.MakeImage(view, Sprites.Ring, color, "Ring");
                    break;
                default:
                    var t = UIKit.MakeBold(view, a.Source, a.Size, color, TextAnchor.MiddleCenter);
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    p.Graphic = t;
                    break;
            }
            p.Graphic.raycastTarget = false;
            p.Rect = p.Graphic.rectTransform;
            p.Rect.anchorMin = p.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            p.Rect.pivot = new Vector2(a.PivotX, a.PivotY);
            p.Rect.sizeDelta = new Vector2(a.W, a.H);
            return p;
        }

        private void Update()
        {
            _t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_t > _clip.Length + HoldEnd) _t = 0f;
            Apply(Mathf.Min(_t, _clip.Length));
        }

        private void Apply(float t)
        {
            foreach (var p in _parts)
            {
                var pose = p.Actor.At(t);
                bool on = pose.Alpha > 0.01f;
                if (p.Rect.gameObject.activeSelf != on) p.Rect.gameObject.SetActive(on);
                if (!on) continue;
                p.Rect.anchoredPosition = new Vector2(pose.X, pose.Y);
                p.Rect.localScale = new Vector3(pose.Scale, pose.Scale, 1f);
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, pose.Rot);
                p.Graphic.color = new Color(p.Color.r, p.Color.g, p.Color.b, Mathf.Clamp01(pose.Alpha));
                if (p.B != null) p.Image.sprite = Mathf.FloorToInt(t * p.Actor.Fps) % 2 == 1 ? p.B : p.A;
            }
            string note = _clip.NoteAt(t);
            if (note != _shown) _note.text = _shown = note;
            _bar.anchorMax = new Vector2(Mathf.Clamp01(t / _clip.Length), 1f);
        }

        /// <summary>Düğmeye basıldı: pencere kapanır, öğretici devam eder.</summary>
        private void Close()
        {
            var done = _onClose;
            _onClose = null;
            Destroy(gameObject);
            done?.Invoke();
        }
    }
}
