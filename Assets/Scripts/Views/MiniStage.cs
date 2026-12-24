using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Core/Mini altındaki oyunların sahnesi: alanı ölçer, dokunmaları iletir, her karede çizim listesini ekrana basar,
    /// istenen sesleri çalar. Oyunun kendisi (kurallar, çizim, puan) Unity'den bağımsızdır.
    /// </summary>
    public sealed class MiniStage : MonoBehaviour
    {
        private sealed class Slot
        {
            public RectTransform Rect;
            public MiniMesh Mesh;
            public Text Text;
            public Shadow Shadow;
            public bool ShowsText;
            public int Hash;
        }

        private readonly List<Slot> _slots = new List<Slot>();
        private RectTransform _host;
        private RectTransform _board;
        private float _width, _minHeight, _maxHeight;
        private Vector2 _size;
        private int _finger = int.MinValue;
        private Vector2 _last;
        private bool _looping;

        public MiniPlay Play { get; private set; }

        /// <summary>Oyun sarsıntı isteyince (yanlış hamle, çarpma).</summary>
        public Action<float> Shaken;

        /// <summary>host alanını dolduran sahne kurar. width: oyunun birimindeki genişlik; yükseklik ekrana göre değişir.</summary>
        public static MiniStage Create(RectTransform host, MiniPlay play, float width, float minHeight, float maxHeight)
        {
            var board = UIKit.MakeRect("Board", host);
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);
            board.gameObject.AddComponent<Canvas>(); // her karede değişen çizim, pencerenin geri kalanını yeniden kurdurmasın
            board.gameObject.AddComponent<RectMask2D>();
            var stage = board.gameObject.AddComponent<MiniStage>();
            stage._host = host;
            stage._board = board;
            stage._width = width;
            stage._minHeight = minHeight;
            stage._maxHeight = maxHeight;
            stage.Play = play;
            Canvas.ForceUpdateCanvases();
            stage.Fit();
            stage.Step(0f);
            return stage;
        }

        /// <summary>Sahneyi alana sığdırır: genişlik sabit, yükseklik telefona göre.</summary>
        private void Fit()
        {
            var size = _host.rect.size;
            if (size.x < 100f || size.y < 100f) size = new Vector2(_width, (_minHeight + _maxHeight) / 2f);
            if (size == _size) return;
            _size = size;
            float scale = Mathf.Min(size.x / _width, size.y / _minHeight);
            float height = Mathf.Clamp(size.y / scale, _minHeight, _maxHeight);
            _board.sizeDelta = new Vector2(_width, height);
            _board.localScale = new Vector3(scale, scale, 1f);
            Play.Resize(height);
        }

        /// <summary>Oyunu dt kadar ilerletir ve çizer (dt 0: öğretici filmi sürerken yalnızca görünür).</summary>
        public void Step(float dt)
        {
            Fit();
            if (dt > 0f)
            {
                Play.Advance(dt);
                Play.Step(dt);
            }
            Play.Paint();
            Upload();
            foreach (var s in Play.Sounds) Sfx.Play(KindOf(s.Kind), s.Volume, s.Pitch, 0.03f);
            Play.Sounds.Clear();
            // Sürekli ses tektir: sesi olmayan sahne (arkadaki kule, haritadaki saat) başkasınınkini susturmasın.
            if (Play.Loop != MiniLoop.None || _looping)
            {
                Sfx.Loop(Play.Loop, dt > 0f ? Play.LoopLevel : 0f, Play.LoopPitch);
                _looping = Play.Loop != MiniLoop.None;
            }
            if (Play.Shake > 0f)
            {
                Shaken?.Invoke(Play.Shake);
                Play.Shake = 0f;
            }
        }

        /// <summary>Oyun bitti: sürekli sesleri kes.</summary>
        public void Hush() => Sfx.StopLoop();

        private void OnDisable()
        {
            if (_looping) Sfx.StopLoop();
        }

        // ------------------------------------------------------------------
        //  Dokunma: tek parmak geçerli; ikinci parmak basarsa sıra ona geçer

        private bool Local(PointerEventData e, out Vector2 p)
        {
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(_board, e.position, e.pressEventCamera, out p);
            p.y = -p.y;
            return ok;
        }

        public void Down(PointerEventData e)
        {
            Vector2 p;
            if (Tutorial.HoldsClock || !Local(e, out p)) return; // film açılırken/oynarken oyun bekler
            if (_finger != int.MinValue) Play.PointerUp(_last.x, _last.y);
            _finger = e.pointerId;
            _last = p;
            Play.PointerDown(p.x, p.y);
        }

        public void Drag(PointerEventData e)
        {
            Vector2 p;
            if (e.pointerId != _finger || !Local(e, out p)) return;
            _last = p;
            Play.PointerMove(p.x, p.y);
        }

        public void Up(PointerEventData e)
        {
            if (e.pointerId != _finger) return;
            _finger = int.MinValue;
            Vector2 p;
            if (Local(e, out p)) _last = p;
            Play.PointerUp(_last.x, _last.y);
        }

        // ------------------------------------------------------------------
        //  Çizim listesi

        public static Color32 ToColor(uint c) => new Color32((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c);

        private void Upload()
        {
            var d = Play.D;
            while (_slots.Count < d.Count) _slots.Add(MakeSlot());
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                var item = i < d.Count ? d.Items[i] : null;
                bool text = item != null && item.Text != null;
                if (s.ShowsText && !text) ShowText(s, false);
                s.Mesh.Set(text ? null : item);
                if (!text) continue;
                if (!s.ShowsText) ShowText(s, true);
                else if (s.Hash == item.Hash)
                {
                    Place(s, item);
                    continue;
                }
                s.Hash = item.Hash;
                Fill(s, item);
                Place(s, item);
            }
        }

        private Slot MakeSlot()
        {
            var rect = UIKit.MakeRect("Item", _board);
            UIKit.Stretch(rect);
            var mesh = rect.gameObject.AddComponent<MiniMesh>();
            mesh.raycastTarget = false;
            return new Slot { Rect = rect, Mesh = mesh };
        }

        private static void ShowText(Slot s, bool on)
        {
            s.ShowsText = on;
            if (s.Text == null)
            {
                s.Text = UIKit.MakeBold(s.Rect, "", 30, Color.white, TextAnchor.MiddleCenter);
                s.Text.raycastTarget = false;
                s.Text.horizontalOverflow = HorizontalWrapMode.Overflow;
                s.Text.verticalOverflow = VerticalWrapMode.Overflow;
                s.Shadow = UIKit.AddShadow(s.Text, new Color(0f, 0f, 0f, 0.55f), 3f);
                var rt = s.Text.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(8f, 40f);
            }
            s.Text.enabled = on;
        }

        private static void Fill(Slot s, MiniItem item)
        {
            var t = s.Text;
            t.alignment = item.Align < 0 ? TextAnchor.MiddleLeft : item.Align > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            t.rectTransform.pivot = new Vector2(item.Align < 0 ? 0f : item.Align > 0 ? 1f : 0.5f, 0.5f);
            t.font = item.Face == MiniFace.Serif ? UIKit.Serif : item.Face == MiniFace.SerifItalic ? UIKit.SerifItalic : UIKit.Font;
            t.fontStyle = item.Face == MiniFace.Bold ? FontStyle.Bold : FontStyle.Normal;
            t.fontSize = item.Size;
            t.text = item.Text;
            t.color = ToColor(item.Color);
            if (item.Max > 0f && t.preferredWidth > item.Max) t.fontSize = Mathf.Max(8, Mathf.FloorToInt(item.Size * item.Max / t.preferredWidth));
            s.Shadow.enabled = item.Shadow;
            s.Shadow.effectDistance = new Vector2(0f, -Mathf.Max(2f, item.Size * 0.06f));
        }

        private static void Place(Slot s, MiniItem item)
        {
            var rt = s.Text.rectTransform;
            rt.anchoredPosition = new Vector2(item.X, -item.Y);
            rt.localRotation = item.Rot == 0f ? Quaternion.identity : Quaternion.Euler(0f, 0f, -item.Rot * Mathf.Rad2Deg);
            rt.localScale = new Vector3(item.Scale * item.Wide, item.Scale / Mathf.Max(0.01f, item.Wide), 1f);
        }

        // ------------------------------------------------------------------

        private static Sfx.Kind KindOf(MiniSfx k)
        {
            switch (k)
            {
                case MiniSfx.Pop: return Sfx.Kind.Pop;
                case MiniSfx.Tick: return Sfx.Kind.Tick;
                case MiniSfx.Ding: return Sfx.Kind.Ding;
                case MiniSfx.Buzz: return Sfx.Kind.Buzz;
                case MiniSfx.Whoosh: return Sfx.Kind.Whoosh;
                case MiniSfx.Thud: return Sfx.Kind.Thud;
                case MiniSfx.Star: return Sfx.Kind.Star;
                case MiniSfx.Fanfare: return Sfx.Kind.Fanfare;
                case MiniSfx.Boing: return Sfx.Kind.Boing;
                case MiniSfx.Meow: return Sfx.Kind.Meow;
                case MiniSfx.Coo: return Sfx.Kind.Coo;
                case MiniSfx.Spray: return Sfx.Kind.Spray;
                case MiniSfx.Squeak: return Sfx.Kind.Squeak;
                default: return Sfx.Kind.Scrub;
            }
        }
    }
}
