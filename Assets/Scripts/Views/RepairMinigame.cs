using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bakım atölyesinin mini oyunları (tam ekran pencere):
    ///   Temizlik      : FIRÇA ile tozu al, yağlı izlere SPREY sık, BEZ ile sil ve kalan damlaları kurula
    ///                   (bezi toza sürtersen cam çizilir).
    ///   Pasta-Polisaj : derin çiziğe kaba, inceye ince pasta sür; KEÇE motoruyla ovala, ısıyı yeşilde tut. Kaba pasta
    ///                   pus bırakır, ince pastayla bitirilir; sonunda kalıntı BEZ ile silinir.
    ///   Kayış         : pimin ucunu içeri itip eski kayışı sök ve at; kulp ölçüsüne uyan yeni kayışı doğru yöne tak,
    ///                   pimi itip oturt.
    ///   Tamir         : açılan makineye çarkları, balansı ve vidayı doğru yuvalarına yerleştir, sonra ayarını yap.
    /// Geri sayım yok: pencere açılınca oyun başlar. Ekranda uçan yazı yok; yönlendirme alttaki durum satırındadır.
    /// Puan (0-1) hız ve hatalara göre hesaplanır; sonucu oyun çekirdeği (ShopGame.Repair) uygular.
    /// </summary>
    public sealed class RepairMinigame : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float WatchWidth = 520f;

        private WatchItem _watch;
        private WatchDefect _defect;
        private Func<double, ActionResult> _apply;
        private Action _closed;

        private GameObject _root;
        private RectTransform _card;
        private RectTransform _area;      // oyun alanı (dokunmalar buraya gelir)
        private Text _status;
        private Image _timeFill;
        private Image _progressFill;

        private MiniGame _game;
        private MinigameFx _fx;
        private Text _starHint;
        private float _time;
        private float _anim;   // animasyon zamanı (öğretici süreyi tutarken de akar)
        private bool _finished;
        private float _hardness = 1f;
        private string _title;
        private bool _applied;
        private bool _quitScores;

        /// <summary>Mini oyunu açar. apply(puan) bakımı uygular; closed pencere kapanınca çağrılır.</summary>
        public static void Open(Transform layer, WatchItem watch, WatchDefect defect, Func<double, ActionResult> apply,
            Action closed)
        {
            Open(layer, watch, defect, apply, closed, 1f, null, false);
        }

        /// <summary>
        /// Zorluk ayarlı mini oyun. hardness &gt; 1: 3 yıldız için daha hızlı olmak gerekir (usta sınavı, yarışma);
        /// &lt; 1: daha rahat (altın tornavida). title: başlığın önüne eklenir (ör. "Tur 2/3"). quitScores: vazgeçince
        /// de apply(0) çağrılır (yarışmada tur boş geçilir).
        /// </summary>
        public static void Open(Transform layer, WatchItem watch, WatchDefect defect, Func<double, ActionResult> apply,
            Action closed, float hardness, string title, bool quitScores)
        {
            var root = UIKit.MakeRect("RepairGame", layer);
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

            var areaImg = UIKit.MakeImage(inner.transform, null, new Color(0f, 0f, 0f, 0.001f), "Area");
            areaImg.raycastTarget = true;
            UIKit.Stretch(areaImg.rectTransform, 0f, 0f, 250f, 190f);

            var mg = areaImg.gameObject.AddComponent<RepairMinigame>();
            mg._root = root.gameObject;
            mg._card = inner.rectTransform;
            mg._area = areaImg.rectTransform;
            mg._watch = watch;
            mg._defect = defect;
            mg._apply = apply;
            mg._closed = closed;
            mg._hardness = Mathf.Clamp(hardness, 0.5f, 2f);
            mg._title = title;
            mg._quitScores = quitScores;
            mg.Build();
            SlideIn.Play(card.rectTransform, new Vector2(0f, -40f), 0.22f);
        }

        private void Build()
        {
            var def = Repairs.Get(_defect);
            _game = MiniGame.Create(_defect);
            _game.Hardness = _hardness;

            // Başlık + tarif
            var title = UIKit.MakeLabel(_card, string.IsNullOrEmpty(_title) ? def.Name : _title + "  ·  " + def.Name, 54, Theme.Gold,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(title);
            UIKit.PlaceTop(title.rectTransform, 0f, 30f, 900f, 66f);
            var hint = UIKit.MakeLabel(_card, _game.Hint, 26, Theme.TextSoft, TextAnchor.MiddleCenter);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(hint.rectTransform, 0f, 98f, 940f, 76f);

            // Süre çubuğu
            var bar = UIKit.MakePanel(_card, Theme.Well, 14f, "TimeBar");
            UIKit.PlaceTop(bar.rectTransform, 0f, 190f, 900f, 28f);
            _timeFill = UIKit.MakePanel(bar.transform, Theme.Gold, 14f, "Fill");
            var fr = _timeFill.rectTransform;
            fr.anchorMin = new Vector2(0f, 0f);
            fr.anchorMax = new Vector2(1f, 1f);
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            var clock = UIKit.MakeIcon(_card, "clock", 40f, Theme.Gold);
            UIKit.PlaceTop(clock.rectTransform, -480f, 184f, 40f, 40f);

            // Alt: ilerleme ve durum yazısı, vazgeç düğmesi
            var pbar = UIKit.MakePanel(_card, Theme.Well, 14f, "ProgressBar");
            UIKit.PlaceBottom(pbar.rectTransform, 0f, 150f, 900f, 22f);
            _progressFill = UIKit.MakePanel(pbar.transform, Theme.Positive, 11f, "Fill");
            var pr = _progressFill.rectTransform;
            pr.anchorMin = Vector2.zero;
            pr.anchorMax = new Vector2(0f, 1f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;

            _status = UIKit.MakeBold(_card, "", 30, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(_status.rectTransform, 0f, 100f, 940f, 44f);

            var quit = UIKit.MakeButton(_card, "Vazgeç", ButtonStyle.Dark, Quit, "x", 80f, 30);
            UIKit.PlaceBottom((RectTransform)quit.transform, 0f, 16f, 320f, 80f);

            // 3 yıldız için kalan süre
            _starHint = UIKit.MakeBold(_card, "", 26, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.PlaceTop(_starHint.rectTransform, 0f, 222f, 900f, 34f);

            _game.Build(_area, _watch);
            _fx = MinigameFx.Create(_area);
            _game.Fx = _fx;
            _game.Shaker = _card;

            // İlk kez: el önce gösterir, sonra oyuncuya yaptırır (bu sırada süre işlemez)
            if (_game.TutorialId != null) Tutorial.Run(_game.TutorialId, new GuideFunc(_game.Guide), this);
        }

        private void Update()
        {
            if (_finished || _game == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _anim += dt;
            if (!Tutorial.HoldsClock) _time += dt;
            _game.Clock = _time;
            _game.Tick(dt, _anim);
            float fast = _game.FastTime / _hardness;
            _starHint.text = _game.HintOverride ?? (_time < fast ? "3 yıldız için: " + (fast - _time).ToString("0.0") + " sn"
                : "Hız bonusu kaçtı, ama temiz iş yine yıldız getirir!");
            _starHint.color = _time < fast ? Theme.GoldLight : Theme.TextMuted;

            float left = Mathf.Clamp01(1f - _time / _game.TimeLimit);
            _timeFill.rectTransform.anchorMax = new Vector2(left, 1f);
            _timeFill.color = left > 0.3f ? Theme.Gold : Theme.Negative;
            _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_game.Progress), 1f);
            _status.text = _game.Status;

            if (_game.Done) Finish(_game.Score(_time));
            else if (_time >= _game.TimeLimit) Finish(_game.TimeoutScore());
        }

        // ------------------------------------------------------------------
        //  Dokunma
        // ------------------------------------------------------------------

        private bool Local(PointerEventData e, out Vector2 p)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out p);
        }

        public void OnPointerDown(PointerEventData e)
        {
            Vector2 p;
            Tutorial.Press(e);
            if (!_finished && Local(e, out p)) _game.Down(p);
        }

        public void OnDrag(PointerEventData e)
        {
            Vector2 p;
            Tutorial.Drag(e);
            if (!_finished && Local(e, out p)) _game.Drag(p, e.delta / CanvasScale());
        }

        public void OnPointerUp(PointerEventData e)
        {
            Vector2 p;
            Tutorial.Release(e);
            if (!_finished && Local(e, out p)) _game.Up(p);
        }

        private float CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        }

        // ------------------------------------------------------------------
        //  Sonuç
        // ------------------------------------------------------------------

        private void Finish(double score)
        {
            if (_finished) return;
            _finished = true;
            score = Math.Max(0.0, Math.Min(1.0, score));
            var grade = Repairs.Grade(_defect, score);
            _applied = true;
            var result = _apply != null ? _apply(score) : ActionResult.Success();

            var shade = UIKit.MakeImage(_card, Sprites.Rounded, new Color(0f, 0f, 0f, 0.72f), "ResultShade");
            shade.type = Image.Type.Sliced;
            shade.raycastTarget = true;
            UIKit.Stretch(shade.rectTransform);

            var box = UIKit.MakePanel(_card, Theme.Brass, 40f, "Result");
            box.raycastTarget = true;
            UIKit.Place(box.rectTransform, 880f, 640f);
            var inner = UIKit.MakePanel(box.transform, Theme.Panel, 34f, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);

            int stars = grade == RepairGrade.Perfect ? 3 : grade == RepairGrade.Good ? 2 : grade == RepairGrade.Ok ? 1 : 0;
            StarReveal(inner.rectTransform, stars, grade);

            var color = grade == RepairGrade.Failed ? Theme.NegativeText : grade == RepairGrade.Ok ? Theme.TextWarm : Theme.PositiveText;
            var head = UIKit.MakeLabel(inner.transform, Repairs.GradeName(grade) + "!", 56, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(head);
            UIKit.PlaceTop(head.rectTransform, 0f, 180f, 820f, 70f);

            string text = result.Message ?? "";
            if (grade == RepairGrade.Ok && result.Ok) text += "\n(Daha hızlı ve hatasız yaparsan saatin değeri artar.)";
            var msg = UIKit.MakeLabel(inner.transform, text, 30, Theme.TextSoft, TextAnchor.UpperCenter);
            msg.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(msg.rectTransform, 0f, 266f, 800f, 220f);

            var ok = UIKit.MakeButton(inner.transform, "TAMAM", ButtonStyle.Gold, Close, "check", 96f, 36);
            UIKit.PlaceBottom((RectTransform)ok.transform, 0f, 36f, 420f, 96f);
            SlideIn.Play(box.rectTransform, new Vector2(0f, -50f), 0.25f);
        }

        /// <summary>Yıldızlar sırayla, sesle ve parıltıyla yanar; 3 yıldızda konfeti.</summary>
        private static void StarReveal(RectTransform inner, int stars, RepairGrade grade)
        {
            var fx = MinigameFx.Create(inner);
            var icons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var icon = UIKit.MakeIcon(inner, "star", 120f, new Color(0f, 0f, 0f, 0.4f));
                UIKit.PlaceTop(icon.rectTransform, (i - 1) * 150f, i == 1 ? 34f : 60f, 120f, 120f);
                icons[i] = icon;
            }
            fx.BringToFront();
            float t = 0f;
            int lit = 0;
            var ticker = inner.gameObject.AddComponent<FrameTicker>();
            ticker.Tick = () =>
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (lit < stars && t >= 0.35f + lit * 0.35f)
                {
                    var icon = icons[lit];
                    icon.color = Theme.GoldLight;
                    icon.rectTransform.localScale = Vector3.one * 1.7f;
                    fx.Burst(icon.rectTransform.anchoredPosition, Theme.GoldLight, 16, 420f, 14f, -500f);
                    Sfx.Play(Sfx.Kind.Star, 0.9f, 1f + 0.14f * lit);
                    lit++;
                    if (lit == 3)
                    {
                        fx.Confetti();
                        Sfx.Play(Sfx.Kind.Fanfare, 0.8f);
                    }
                }
                foreach (var icon in icons)
                {
                    float sc = icon.rectTransform.localScale.x;
                    if (sc > 1f) icon.rectTransform.localScale = Vector3.one * Mathf.Max(1f, sc - Time.unscaledDeltaTime * 4f);
                }
            };
            if (grade == RepairGrade.Failed) Sfx.Play(Sfx.Kind.Buzz, 0.8f);
        }

        private void Quit()
        {
            _finished = true;
            if (_quitScores && !_applied && _apply != null)
            {
                _applied = true;
                _apply(0.0);
            }
            Close();
        }

        private void Close()
        {
            if (_root != null) Destroy(_root);
            _closed?.Invoke();
        }

        // ==================================================================
        //  Oyunlar
        // ==================================================================

        private abstract class MiniGame
        {
            public abstract string Hint { get; }
            public abstract float TimeLimit { get; }
            public string Status = "";
            public float Progress;
            public bool Done;
            public MinigameFx Fx;
            /// <summary>Zorluk: süre puanı bu katla hesaplanır (1 = normal).</summary>
            public float Hardness = 1f;
            public RectTransform Shaker;   // yanlış hamlede sarsılan kart

            /// <summary>Bu sürede biterse hız puanı tam (3 yıldız için hedef).</summary>
            public virtual float FastTime => 8f;

            /// <summary>Yıldız ipucu yerine gösterilecek yazı (ör. ayar aşamasında).</summary>
            public virtual string HintOverride => null;

            /// <summary>Oyun süresi (öğretici gösterirken durur; puan buna göre).</summary>
            public float Clock;

            // ---- Öğretici: oyunun durumuna bakıp elin sıradaki hamlesini söyler ----

            /// <summary>Bu oyunun öğreticisinin adı (bir kez gösterilir).</summary>
            public virtual string TutorialId => null;

            /// <summary>Sıradaki hamle; null: öğretici bitti.</summary>
            public virtual TutorialMove Guide(Tutorial t) => null;

            private readonly Dictionary<string, TutorialMove> _moves = new Dictionary<string, TutorialMove>();

            /// <summary>Aynı adım için hep aynı hamle nesnesi (durum oyundan okunur; oyuncu ilerledikçe adım değişir).</summary>
            protected TutorialMove Move(string key, Func<TutorialMove> make)
            {
                TutorialMove m;
                if (!_moves.TryGetValue(key, out m))
                {
                    m = make();
                    m.Reps = 0;
                    _moves[key] = m;
                }
                return m;
            }

            /// <summary>Tepsiden alet seçtirir.</summary>
            protected TutorialMove ToolTap(int index, string caption)
            {
                var m = Move("tool" + index, () => TutorialMove.Tap("tool" + index, caption));
                m.Caption = caption;
                return m.At(Area, Tools[index].Pos + new Vector2(0f, 10f));
            }

            /// <summary>Yanlış hamle: vızıltı ve sarsıntı (açıklaması durum satırında).</summary>
            protected void Wrong()
            {
                Sfx.Play(Sfx.Kind.Buzz, 0.7f);
                Fx.Shake(Shaker, 16f);
            }

            // ---- Alet tepsisi (temizlik ve polisaj): dokununca seçilir, seçili alet parmağı izler ----

            protected sealed class ToolSlot
            {
                public string Name;
                public Vector2 Pos;
                public Image Back;
                public Image Frame;
                public Action<RectTransform> Draw;
            }

            protected readonly List<ToolSlot> Tools = new List<ToolSlot>();
            protected int Active = -1;
            protected RectTransform Area;
            private RectTransform _cursor;

            protected static float TrayY(RectTransform area) => -(area.rect.height > 200f ? area.rect.height : 1300f) / 2f + 100f;

            protected void AddTool(RectTransform area, string name, float x, Action<RectTransform> draw)
            {
                var pos = new Vector2(x, TrayY(area));
                var back = UIKit.MakePanel(area, new Color(0f, 0f, 0f, 0.38f), 28f, "Tool");
                back.raycastTarget = false;
                UIKit.Place(back.rectTransform, 210f, 180f, pos.x, pos.y);
                var frame = UIKit.MakeImage(back.transform, Sprites.OutlineThick, new Color(1f, 1f, 1f, 0.12f), "Frame");
                frame.type = Image.Type.Sliced;
                frame.raycastTarget = false;
                UIKit.Stretch(frame.rectTransform);
                var art = UIKit.MakeRect("Art", back.transform);
                UIKit.Place(art, 120f, 110f, 0f, 18f);
                draw(art);
                var label = UIKit.MakeBold(back.transform, name, 26, Theme.TextSoft, TextAnchor.MiddleCenter);
                label.raycastTarget = false;
                UIKit.Place(label.rectTransform, 210f, 36f, 0f, -64f);
                Tools.Add(new ToolSlot { Name = name, Pos = pos, Back = back, Frame = frame, Draw = draw });
            }

            protected int ToolAt(Vector2 p)
            {
                for (int i = 0; i < Tools.Count; i++)
                    if (Mathf.Abs(p.x - Tools[i].Pos.x) < 112f && Mathf.Abs(p.y - Tools[i].Pos.y) < 96f) return i;
                return -1;
            }

            protected void SelectTool(int index)
            {
                Active = index;
                for (int k = 0; k < Tools.Count; k++)
                {
                    bool on = k == index;
                    Tools[k].Frame.color = on ? Theme.GoldLight : new Color(1f, 1f, 1f, 0.12f);
                    Tools[k].Back.color = on ? new Color(0.85f, 0.65f, 0.25f, 0.35f) : new Color(0f, 0f, 0f, 0.38f);
                    Tools[k].Back.rectTransform.localScale = Vector3.one * (on ? 1.06f : 1f);
                }
                if (_cursor != null) Destroy(_cursor.gameObject);
                _cursor = null;
                if (index < 0 || Area == null) return;
                _cursor = UIKit.MakeRect("Cursor", Area);
                _cursor.sizeDelta = new Vector2(120f, 110f);
                Tools[index].Draw(_cursor);
                _cursor.localScale = Vector3.one * 1.15f;
                _cursor.gameObject.SetActive(false);
            }

            /// <summary>Seçili alet parmağın biraz üstünde görünsün (parmak örtmesin).</summary>
            protected void CursorAt(Vector2 p, bool show)
            {
                if (_cursor == null) return;
                _cursor.gameObject.SetActive(show);
                if (!show) return;
                _cursor.anchoredPosition = p + new Vector2(38f, 52f);
                _cursor.SetAsLastSibling();
            }

            protected static Image Shape(Transform parent, Color color, float w, float h, float x, float y, float rot = 0f,
                float radius = 6f)
            {
                var img = UIKit.MakePanel(parent, color, radius, "Shape");
                img.raycastTarget = false;
                UIKit.Place(img.rectTransform, w, h, x, y);
                if (rot != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
                return img;
            }

            private static RectTransform Holder(RectTransform r, float rot)
            {
                var h = UIKit.MakeRect("Tool", r);
                h.sizeDelta = new Vector2(120f, 110f);
                h.anchoredPosition = Vector2.zero;
                h.localRotation = Quaternion.Euler(0f, 0f, rot);
                return h;
            }

            protected static void DrawBrush(RectTransform r)
            {
                var h = Holder(r, -30f);
                Shape(h, new Color(0.62f, 0.38f, 0.2f), 22f, 62f, 0f, 26f, 0f, 10f);   // sap
                Shape(h, new Color(0.82f, 0.82f, 0.85f), 30f, 10f, 0f, -6f, 0f, 3f);   // bilezik
                Shape(h, new Color(0.3f, 0.24f, 0.2f), 60f, 22f, 0f, -20f, 0f, 6f);    // gövde
                for (int i = 0; i < 6; i++)
                    Shape(h, new Color(0.95f, 0.9f, 0.78f), 6f, 24f, -25f + i * 10f, -42f, 0f, 2f); // kıllar
            }

            protected static void DrawSpray(RectTransform r)
            {
                var h = Holder(r, 0f);
                Shape(h, new Color(0.55f, 0.8f, 0.95f, 0.95f), 50f, 66f, 0f, -18f, 0f, 14f); // şişe
                Shape(h, new Color(1f, 1f, 1f, 0.35f), 12f, 50f, -12f, -18f, 0f, 5f);        // parlaklık
                Shape(h, new Color(0.9f, 0.9f, 0.92f), 22f, 14f, 0f, 22f, 0f, 3f);           // boyun
                Shape(h, new Color(0.85f, 0.25f, 0.25f), 46f, 20f, 6f, 38f, 0f, 6f);         // başlık
                Shape(h, new Color(0.85f, 0.25f, 0.25f), 12f, 26f, -6f, 22f, -20f, 4f);      // tetik
                Shape(h, new Color(0.2f, 0.2f, 0.2f), 8f, 8f, 30f, 40f, 0f, 2f);             // ağız
            }

            protected static void DrawCloth(RectTransform r)
            {
                var h = Holder(r, 12f);
                Shape(h, new Color(0.3f, 0.55f, 0.9f), 84f, 72f, 0f, 0f, 0f, 12f);
                for (int i = 0; i < 3; i++) Shape(h, new Color(1f, 1f, 1f, 0.18f), 76f, 8f, 0f, -20f + i * 20f, 0f, 3f);
                Shape(h, new Color(0.22f, 0.45f, 0.8f), 30f, 30f, 30f, 26f, 45f, 6f); // kıvrılmış köşe
            }

            protected static void DrawTube(RectTransform r, Color body, Color cap)
            {
                var h = Holder(r, -20f);
                Shape(h, body, 46f, 74f, 0f, -6f, 0f, 10f);
                Shape(h, new Color(0f, 0f, 0f, 0.15f), 46f, 10f, 0f, -40f, 0f, 3f);  // kıvrık dip
                Shape(h, new Color(1f, 1f, 1f, 0.3f), 10f, 56f, -12f, -4f, 0f, 4f);
                Shape(h, cap, 26f, 20f, 0f, 40f, 0f, 5f);
            }

            protected static void DrawMotor(RectTransform r)
            {
                var h = Holder(r, -20f);
                Shape(h, new Color(0.35f, 0.37f, 0.42f), 40f, 70f, 0f, -14f, 0f, 14f);  // gövde
                Shape(h, new Color(0.95f, 0.55f, 0.15f), 40f, 10f, 0f, -2f, 0f, 3f);    // şerit
                Shape(h, new Color(0.6f, 0.62f, 0.66f), 14f, 14f, 0f, 26f, 0f, 3f);     // mil
                var disc = UIKit.MakeCircle(h, new Color(0.96f, 0.95f, 0.9f), "Felt");
                disc.raycastTarget = false;
                UIKit.Place(disc.rectTransform, 64f, 24f, 0f, 40f);
            }

            public static MiniGame Create(WatchDefect defect)
            {
                switch (defect)
                {
                    case WatchDefect.Cizik: return new PolishGame();
                    case WatchDefect.KayisEski: return new StrapGame();
                    case WatchDefect.Bozuk: return new MovementGame();
                    default: return new CleanGame();
                }
            }

            public abstract void Build(RectTransform area, WatchItem watch);
            public virtual void Down(Vector2 p) { }
            public virtual void Drag(Vector2 p, Vector2 delta) { }
            public virtual void Up(Vector2 p) { }
            public virtual void Tick(float dt, float time) { }

            /// <summary>İş bitince puan (0-1).</summary>
            public abstract double Score(float time);

            /// <summary>Süre dolunca puan (bitmeyen iş ancak "idare eder" sayılır).</summary>
            public virtual double TimeoutScore() => Math.Min(0.35, Progress * 0.6);

            /// <summary>tFast saniyede biterse 1; sonrasında yavaş yavaş düşer.</summary>
            protected double TimeScore(float time, float fast, float slow)
            {
                time *= Hardness;
                if (time <= fast) return 1.0;
                return Math.Max(0.4, 1.0 - 0.6 * (time - fast) / Math.Max(1f, slow - fast));
            }

            protected static RectTransform BigWatch(RectTransform area, WatchItem watch, int defects)
            {
                var w = WatchIcon.Create(area, watch.Model, WatchWidth, defects);
                UIKit.IgnoreLayout(w.gameObject);
                UIKit.Place(w, WatchWidth, WatchWidth * WatchIcon.Aspect);
                foreach (var g in w.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                return w;
            }

            protected static Image Blob(Transform parent, Color color, float size, Vector2 pos)
            {
                var img = UIKit.MakeCircle(parent, color, "Blob");
                img.raycastTarget = false;
                UIKit.Place(img.rectTransform, size, size, pos.x, pos.y);
                return img;
            }

            protected static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
            {
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                return Vector2.Distance(p, a + ab * t);
            }
        }

        // ------------------------------------------------------------------
        //  Temizlik: fırça, sprey, bez
        // ------------------------------------------------------------------

        private sealed class CleanGame : MiniGame
        {
            private const int BrushTool = 0, SprayTool = 1, ClothTool = 2;

            private sealed class Speck
            {
                public RectTransform Rect;
                public Image Image;
                public Vector2 Pos;
                public Vector2 Velocity;
                public bool Gone;
                public float Age;
                public int Cluster;
            }

            private sealed class Grease
            {
                public Vector2 Pos;
                public float Radius;
                public float Dirt = 1f;
                public float Wet;
                public bool Clean;
                public readonly List<Image> Images = new List<Image>();
                public readonly List<float> Alphas = new List<float>();
                public readonly List<Image> Foam = new List<Image>();
            }

            private sealed class Drop
            {
                public Image Image;
                public Vector2 Pos;
                public bool Gone;
            }

            private readonly List<Speck> _specks = new List<Speck>();
            private readonly List<Grease> _grease = new List<Grease>();
            private readonly List<Drop> _drops = new List<Drop>();
            private readonly List<Vector2> _clusters = new List<Vector2>();
            private RectTransform _area;
            private int _errors;
            private float _errorCool;
            private float _foamDist;
            private float _sprayDist;
            private float _hold;
            private RectTransform _gleam;
            private float _gleamT = -1f;

            public override string Hint => "Tozu FIRÇA ile al, yağlı izlere SPREY sık, sonra BEZ ile sil ve damlaları kurula. " +
                                           "Bezi toza sürtme: cam çizilir!";
            public override float TimeLimit => 40f;
            public override float FastTime => 13f;

            public override void Build(RectTransform area, WatchItem watch)
            {
                _area = area;
                Area = area;
                BigWatch(area, watch, 0);
                var rng = new System.Random(watch.id * 31 + 7);

                // Toz kümeleri: kulpların dibinde, kurma kolunun yanında, çerçevenin kenarında
                var spots = new List<Vector2>
                {
                    new Vector2(-150f, 205f), new Vector2(150f, 205f), new Vector2(-150f, -205f), new Vector2(150f, -205f),
                    new Vector2(232f, 0f), new Vector2(-190f, 40f),
                };
                for (int c = 0; c < 3; c++)
                {
                    int pick = rng.Next(spots.Count);
                    var center = spots[pick];
                    spots.RemoveAt(pick);
                    _clusters.Add(center);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (float)(rng.NextDouble() * Math.PI * 2);
                        float r = (float)Math.Sqrt(rng.NextDouble()) * 52f;
                        var pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        float size = 7f + (float)rng.NextDouble() * 8f;
                        float shade = 0.45f + (float)rng.NextDouble() * 0.25f;
                        var img = Blob(area, new Color(shade, shade * 0.92f, shade * 0.82f, 0.92f), size, pos);
                        _specks.Add(new Speck { Rect = img.rectTransform, Image = img, Pos = pos, Cluster = c });
                    }
                }

                // Yağlı parmak izleri: halka halka, hafif oval
                for (int i = 0; i < 3; i++)
                {
                    var g = new Grease();
                    float angle = (float)(rng.NextDouble() * Math.PI * 2);
                    float dist = 40f + (float)rng.NextDouble() * 120f;
                    g.Pos = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist * 1.15f);
                    g.Radius = 52f + (float)rng.NextDouble() * 18f;
                    float tilt = (float)(rng.NextDouble() * 60.0 - 30.0);
                    var film = Blob(area, new Color(0.62f, 0.52f, 0.32f, 0.28f), g.Radius * 2.1f, g.Pos);
                    film.rectTransform.localScale = new Vector3(0.85f, 1.1f, 1f);
                    g.Images.Add(film);
                    g.Alphas.Add(0.28f);
                    for (int k = 0; k < 4; k++)
                    {
                        var ring = UIKit.MakeImage(area, Sprites.Ring, new Color(0.45f, 0.36f, 0.22f, 0.5f), "Print");
                        ring.raycastTarget = false;
                        float s = g.Radius * (0.55f + 0.42f * k);
                        UIKit.Place(ring.rectTransform, s * 0.85f, s * 1.1f, g.Pos.x, g.Pos.y);
                        ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                        g.Images.Add(ring);
                        g.Alphas.Add(0.5f);
                    }
                    _grease.Add(g);
                }

                var gleam = UIKit.MakePanel(area, new Color(1f, 1f, 1f, 0f), 0f, "Gleam");
                gleam.raycastTarget = false;
                _gleam = gleam.rectTransform;
                UIKit.Place(_gleam, 90f, 900f, -600f, 0f);
                _gleam.localRotation = Quaternion.Euler(0f, 0f, -25f);

                AddTool(area, "FIRÇA", -290f, DrawBrush);
                AddTool(area, "SPREY", 0f, DrawSpray);
                AddTool(area, "BEZ", 290f, DrawCloth);
                SelectTool(BrushTool);
                UpdateStatus();
            }

            private void Say(string text)
            {
                Status = text;
                _hold = 1.6f;
            }

            public override void Down(Vector2 p)
            {
                int t = ToolAt(p);
                if (t >= 0)
                {
                    SelectTool(t);
                    Sfx.Play(Sfx.Kind.Click, 0.6f, 1.1f);
                    return;
                }
                CursorAt(p, true);
                _sprayDist = 0f;
                if (Active == SprayTool) SprayAt(p);
            }

            public override void Drag(Vector2 p, Vector2 delta)
            {
                CursorAt(p, true);
                if (Active == BrushTool) BrushAt(p, delta);
                else if (Active == ClothTool) WipeAt(p, delta);
                else if (Active == SprayTool)
                {
                    _sprayDist += delta.magnitude;
                    if (_sprayDist > 80f)
                    {
                        _sprayDist = 0f;
                        SprayAt(p);
                    }
                }
            }

            public override void Up(Vector2 p) => CursorAt(p, false);

            private void BrushAt(Vector2 p, Vector2 delta)
            {
                float stroke = delta.magnitude;
                if (stroke < 1.5f) return;
                var dir = delta / stroke;
                bool hit = false;
                foreach (var s in _specks)
                {
                    if (s.Gone || Vector2.Distance(p, s.Pos) > 72f) continue;
                    s.Gone = true;
                    hit = true;
                    s.Velocity = dir * UnityEngine.Random.Range(650f, 950f) + UnityEngine.Random.insideUnitCircle * 160f;
                    if (_specks.TrueForAll(x => x.Cluster != s.Cluster || x.Gone))
                    {
                        Fx.Burst(_clusters[s.Cluster], Color.white, 10, 260f, 9f, -300f, 0.5f, true);
                        Sfx.Play(Sfx.Kind.Pop, 0.6f, 1.3f);
                    }
                }
                if (hit)
                {
                    Fx.Float(p, new Color(0.7f, 0.66f, 0.6f, 0.5f), 2, 22f, 50f, 0.6f, 30f);
                    Sfx.Play(Sfx.Kind.Scrub, 0.4f, 1.5f, 0.07f);
                }
                else if (_grease.Exists(g => !g.Clean && Vector2.Distance(p, g.Pos) < g.Radius + 30f))
                    Say("Fırça yağı almaz: SPREY sık, BEZ ile sil.");
            }

            private void SprayAt(Vector2 p)
            {
                Sfx.Play(Sfx.Kind.Whoosh, 0.45f, 2.3f, 0.12f);
                Fx.Float(p, new Color(0.9f, 0.96f, 1f, 0.7f), 6, 20f, 50f, 0.6f, 46f);
                bool any = false;
                foreach (var g in _grease)
                {
                    if (g.Clean || Vector2.Distance(p, g.Pos) > g.Radius + 45f) continue;
                    any = true;
                    g.Wet = 1f;
                    for (int i = 0; i < 4 && g.Foam.Count < 14; i++)
                    {
                        var off = UnityEngine.Random.insideUnitCircle * g.Radius * 0.8f;
                        var bubble = Blob(_area, new Color(1f, 1f, 1f, 0.85f), UnityEngine.Random.Range(16f, 34f), g.Pos + off);
                        g.Foam.Add(bubble);
                    }
                }
                Fx.BringToFront();
                if (!any) Say(_grease.TrueForAll(g => g.Clean) ? "Yağlı iz kalmadı." : "Boşa sıktın: spreyi yağlı ize sık.");
            }

            private void WipeAt(Vector2 p, Vector2 delta)
            {
                float stroke = delta.magnitude;
                // Bezle toza sürtmek camı çizer
                if (_errorCool <= 0f && _specks.Exists(s => !s.Gone && Vector2.Distance(p, s.Pos) < 40f))
                {
                    _errors++;
                    _errorCool = 1.2f;
                    var line = UIKit.MakePanel(_area, new Color(1f, 1f, 1f, 0.45f), 2f, "Scratch");
                    line.raycastTarget = false;
                    UIKit.Place(line.rectTransform, UnityEngine.Random.Range(40f, 70f), 3f, p.x, p.y);
                    line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    Wrong();
                    Say("Toz camı çizdi! Önce FIRÇA ile tozu al.");
                }

                bool rubbing = false;
                foreach (var g in _grease)
                {
                    if (g.Clean || Vector2.Distance(p, g.Pos) > g.Radius + 40f) continue;
                    rubbing = true;
                    float eff = g.Wet > 0f ? 1f : 0.12f;
                    g.Dirt -= stroke / (g.Radius * 6f) * eff;
                    if (g.Wet > 0f) g.Wet = Mathf.Max(0f, g.Wet - stroke / (g.Radius * 16f));
                    else Say("Kuru bez yağı yayıyor: önce SPREY sık.");
                    for (int i = 0; i < g.Images.Count; i++)
                    {
                        var c = g.Images[i].color;
                        g.Images[i].color = new Color(c.r, c.g, c.b, g.Alphas[i] * Mathf.Clamp01(g.Dirt));
                    }
                    float foamAlpha = 0.85f * Mathf.Clamp01(g.Wet + 0.2f);
                    foreach (var f in g.Foam) f.color = new Color(1f, 1f, 1f, foamAlpha);
                    if (g.Dirt <= 0.05f) Cleaned(g);
                }

                for (int i = 0; i < _drops.Count; i++)
                {
                    var d = _drops[i];
                    if (d.Gone || Vector2.Distance(p, d.Pos) > 44f) continue;
                    d.Gone = true;
                    d.Image.enabled = false;
                    Fx.Burst(d.Pos, new Color(0.75f, 0.9f, 1f, 0.9f), 5, 200f, 8f, -300f, 0.4f);
                    Sfx.Play(Sfx.Kind.Pop, 0.35f, 1.8f, 0.05f);
                }

                if (rubbing)
                {
                    _foamDist += stroke;
                    while (_foamDist > 24f)
                    {
                        _foamDist -= 24f;
                        Fx.Float(p, new Color(0.92f, 0.97f, 1f, 0.75f), 1, 24f, 60f, 0.8f, 24f);
                    }
                    Sfx.Play(Sfx.Kind.Scrub, 0.45f, UnityEngine.Random.Range(0.9f, 1.2f), 0.09f);
                }
            }

            private void Cleaned(Grease g)
            {
                g.Clean = true;
                g.Dirt = 0f;
                foreach (var img in g.Images) img.enabled = false;
                foreach (var f in g.Foam) f.enabled = false;
                Fx.Burst(g.Pos, Color.white, 10, 300f, 10f, -400f, 0.6f, true);
                Sfx.Play(Sfx.Kind.Pop, 0.7f, 1.1f);
                // Silinen köpükten geriye su damlaları kalır: kurula
                for (int i = 0; i < 3; i++)
                {
                    float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    var pos = g.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(55f, 95f);
                    var drop = Blob(_area, new Color(0.62f, 0.82f, 1f, 0.75f), UnityEngine.Random.Range(18f, 26f), pos);
                    var shine = Blob(drop.transform, new Color(1f, 1f, 1f, 0.9f), 7f, new Vector2(-4f, 4f));
                    shine.raycastTarget = false;
                    _drops.Add(new Drop { Image = drop, Pos = pos });
                }
                Fx.BringToFront();
            }

            private void UpdateStatus()
            {
                int dust = 0;
                for (int c = 0; c < _clusters.Count; c++)
                    if (_specks.Exists(s => s.Cluster == c && !s.Gone)) dust++;
                int grease = _grease.FindAll(g => !g.Clean).Count;
                int drops = _drops.FindAll(d => !d.Gone).Count;
                Status = dust + grease + drops == 0 ? "Pırıl pırıl!"
                    : "Toz: " + dust + "   ·   Yağlı iz: " + grease + (drops > 0 ? "   ·   Damla: " + drops : "") +
                      (_errors > 0 ? "   ·   Çizik: " + _errors : "");
            }

            public override void Tick(float dt, float time)
            {
                if (_errorCool > 0f) _errorCool -= dt;
                foreach (var s in _specks)
                {
                    if (!s.Gone || s.Rect == null) continue;
                    s.Age += dt;
                    s.Velocity *= Mathf.Exp(-3f * dt);
                    s.Rect.anchoredPosition += s.Velocity * dt;
                    var c = s.Image.color;
                    s.Image.color = new Color(c.r, c.g, c.b, Mathf.Max(0f, 0.92f * (1f - s.Age / 0.45f)));
                    if (s.Age > 0.45f)
                    {
                        Destroy(s.Rect.gameObject);
                        s.Rect = null;
                    }
                }

                int total = _specks.Count + _grease.Count * 4 + _grease.Count * 3;
                int done = _specks.FindAll(s => s.Gone).Count + _grease.FindAll(g => g.Clean).Count * 4 +
                           _drops.FindAll(d => d.Gone).Count;
                Progress = (float)done / total;

                if (_hold > 0f) _hold -= dt;
                else UpdateStatus();

                bool clean = _specks.TrueForAll(s => s.Gone) && _grease.TrueForAll(g => g.Clean) && _drops.TrueForAll(d => d.Gone);
                if (clean && _gleamT < 0f)
                {
                    _gleamT = 0f;
                    CursorAt(Vector2.zero, false);
                    Sfx.Play(Sfx.Kind.Whoosh, 0.6f, 1.4f);
                    Fx.Burst(Vector2.zero, Theme.GoldLight, 24, 500f, 12f, -400f, 0.9f);
                }
                if (_gleamT >= 0f && !Done)
                {
                    _gleamT += dt;
                    float k = Mathf.Clamp01(_gleamT / 0.5f);
                    _gleam.anchoredPosition = new Vector2(Mathf.Lerp(-600f, 600f, k), 0f);
                    _gleam.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(k * Mathf.PI));
                    if (k >= 1f) Done = true;
                }
            }

            public override double Score(float time) => Math.Max(0.25, TimeScore(time, 13f, 34f) - _errors * 0.1);

            public override string TutorialId => "repair_clean";

            /// <summary>Sıra: fırçayla toz → spreyle yağlı iz → bezle silme → damlaları kurulama.</summary>
            public override TutorialMove Guide(Tutorial t)
            {
                if (Done || _gleamT >= 0f) return null;
                int cluster = -1;
                for (int c = 0; c < _clusters.Count && cluster < 0; c++)
                    if (_specks.Exists(s => s.Cluster == c && !s.Gone)) cluster = c;
                if (cluster >= 0)
                {
                    if (Active != BrushTool) return ToolTap(BrushTool, "Önce FIRÇA'yı al: toz fırçayla alınır.");
                    var c = _clusters[cluster];
                    return Move("brush", () => TutorialMove.Scrub("brush", "Fırçayı tozun üstünde ileri geri gezdir, toz uçup gitsin.", 1.2f))
                        .At(Area, c + new Vector2(-75f, 12f), c + new Vector2(75f, -12f));
                }
                var dry = _grease.Find(g => !g.Clean && g.Wet <= 0f);
                if (dry != null)
                {
                    if (Active != SprayTool) return ToolTap(SprayTool, "Toz bitti. Yağlı izler için SPREY'i al.");
                    return Move("spray", () =>
                    {
                        var m = TutorialMove.Tap("spray", "Yağlı izin üstüne dokunup sprey sık.");
                        m.Real = true;
                        return m;
                    }).At(Area, dry.Pos);
                }
                var wet = _grease.Find(g => !g.Clean);
                if (wet != null)
                {
                    if (Active != ClothTool) return ToolTap(ClothTool, "Köpüklü izleri silmek için BEZ'i al.");
                    return Move("wipe", () => TutorialMove.Scrub("wipe", "Bezi köpüklü izin üstünde ileri geri sürt.", 1.6f))
                        .At(Area, wet.Pos + new Vector2(-70f, 0f), wet.Pos + new Vector2(70f, 0f));
                }
                var drop = _drops.Find(d => !d.Gone);
                if (drop != null)
                {
                    if (Active != ClothTool) return ToolTap(ClothTool, "Su damlaları için BEZ'i al.");
                    return Move("dry", () => TutorialMove.Drag("dry", "Bezi damlanın üstünden geçir, kurula.", 0.6f))
                        .At(Area, drop.Pos + new Vector2(-75f, 0f), drop.Pos + new Vector2(75f, 0f));
                }
                return TutorialMove.Wait;
            }
        }

        // ------------------------------------------------------------------
        //  Pasta-polisaj: kaba pasta, ince pasta, keçe motoru, bez
        // ------------------------------------------------------------------

        private sealed class PolishGame : MiniGame
        {
            private const int CoarseTool = 0, FineTool = 1, MotorTool = 2, ClothTool = 3;
            private const float SlowLimit = 0.22f;
            private const float HotLimit = 0.68f;

            private static readonly Color CoarseColor = new Color(0.78f, 0.36f, 0.3f, 0.92f);
            private static readonly Color FineColor = new Color(0.97f, 0.94f, 0.86f, 0.95f);

            private sealed class Scratch
            {
                public Vector2 A, B;
                public float Length, Angle;
                public bool Deep;
                public float Left = 1f;   // çizik
                public bool Hazy;         // kaba pastadan kalan pus
                public float Haze;
                public float Paste;       // üstündeki pasta (ovaladıkça biter)
                public int PasteKind = -1;
                public bool Done;
                public Image Line, Core, HazeImage;
            }

            private sealed class Residue
            {
                public Image Image;
                public Vector2 Pos;
                public float Left = 1f;
                public Scratch Owner;
            }

            private readonly List<Scratch> _scratches = new List<Scratch>();
            private readonly List<Residue> _residue = new List<Residue>();
            private RectTransform _area;
            private Image _heatFill;
            private Image _glow;
            private float _stroke;
            private bool _dryStroke;
            private float _speed;
            private float _heat;
            private float _burn;
            private float _sparkDist;
            private float _hold;
            private RectTransform _gleam;
            private float _gleamT = -1f;

            public override string Hint => "Derin çiziğe KABA, inceye İNCE pasta sür, KEÇE ile ovala (ısı yeşilde). " +
                                           "Kaba pus bırakır: İNCE ile bitir, BEZ ile sil.";
            public override float TimeLimit => 55f;
            public override float FastTime => 18f;

            public override void Build(RectTransform area, WatchItem watch)
            {
                _area = area;
                Area = area;
                BigWatch(area, watch, 0);
                _glow = Blob(area, new Color(1f, 0.35f, 0.1f, 0f), 460f, Vector2.zero);

                var rng = new System.Random(watch.id * 17 + 3);
                int count = 5;
                for (int i = 0; i < count; i++)
                {
                    var s = new Scratch { Deep = i < 2 };
                    Vector2 c = Vector2.zero;
                    for (int tries = 0; tries < 12; tries++)
                    {
                        c = new Vector2((float)(rng.NextDouble() - 0.5) * 300f, (float)(rng.NextDouble() - 0.5) * 320f);
                        bool far = true;
                        foreach (var o in _scratches)
                            if (Vector2.Distance(c, (o.A + o.B) / 2f) < 95f) far = false;
                        if (far) break;
                    }
                    s.Angle = (float)(rng.NextDouble() * Math.PI);
                    s.Length = (s.Deep ? 130f : 95f) + (float)rng.NextDouble() * 70f;
                    var dir = new Vector2(Mathf.Cos(s.Angle), Mathf.Sin(s.Angle)) * (s.Length / 2f);
                    s.A = c - dir;
                    s.B = c + dir;
                    s.Line = UIKit.MakePanel(area, new Color(1f, 1f, 1f, s.Deep ? 0.92f : 0.6f), 3f, "Scratch");
                    s.Line.raycastTarget = false;
                    UIKit.Place(s.Line.rectTransform, s.Length, s.Deep ? 11f : 5f, c.x, c.y);
                    s.Line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, s.Angle * Mathf.Rad2Deg);
                    if (s.Deep)
                    {
                        s.Core = UIKit.MakePanel(area, new Color(0.15f, 0.12f, 0.1f, 0.55f), 2f, "Groove");
                        s.Core.raycastTarget = false;
                        UIKit.Place(s.Core.rectTransform, s.Length * 0.92f, 4f, c.x, c.y);
                        s.Core.rectTransform.localRotation = s.Line.rectTransform.localRotation;
                    }
                    _scratches.Add(s);
                }

                var gleam = UIKit.MakePanel(area, new Color(1f, 1f, 1f, 0f), 0f, "Gleam");
                gleam.raycastTarget = false;
                _gleam = gleam.rectTransform;
                UIKit.Place(_gleam, 90f, 900f, -600f, 0f);
                _gleam.localRotation = Quaternion.Euler(0f, 0f, -25f);

                // Isı göstergesi (sağda, dikey): alt mavi, orta yeşil, üst kırmızı.
                var gauge = UIKit.MakePanel(area, Theme.Well, 18f, "Heat");
                gauge.raycastTarget = false;
                var g = gauge.rectTransform;
                g.anchorMin = g.anchorMax = new Vector2(1f, 0.5f);
                g.pivot = new Vector2(1f, 0.5f);
                g.sizeDelta = new Vector2(56f, 560f);
                g.anchoredPosition = new Vector2(-30f, 60f);
                Band(g, 0f, SlowLimit, Theme.WithAlpha(Theme.Info, 0.45f));
                Band(g, SlowLimit, HotLimit, Theme.WithAlpha(Theme.Positive, 0.6f));
                Band(g, HotLimit, 1f, Theme.WithAlpha(Theme.Negative, 0.6f));
                _heatFill = UIKit.MakePanel(g, Color.white, 4f, "Needle");
                _heatFill.raycastTarget = false;
                var n = _heatFill.rectTransform;
                n.anchorMin = n.anchorMax = new Vector2(0.5f, 0f);
                n.sizeDelta = new Vector2(76f, 12f);
                var icon = UIKit.MakeIcon(g, "sun", 46f, Theme.Warning);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                icon.rectTransform.anchoredPosition = new Vector2(0f, 36f);

                AddTool(area, "KABA", -372f, r => DrawTube(r, CoarseColor, new Color(0.95f, 0.95f, 0.95f)));
                AddTool(area, "İNCE", -124f, r => DrawTube(r, FineColor, new Color(0.25f, 0.45f, 0.85f)));
                AddTool(area, "KEÇE", 124f, DrawMotor);
                AddTool(area, "BEZ", 372f, DrawCloth);
                SelectTool(CoarseTool);
                UpdateStatus();
            }

            private static void Band(RectTransform gauge, float from, float to, Color color)
            {
                var b = UIKit.MakePanel(gauge, color, 0f, "Band");
                b.raycastTarget = false;
                var r = b.rectTransform;
                r.anchorMin = new Vector2(0f, from);
                r.anchorMax = new Vector2(1f, to);
                r.offsetMin = new Vector2(8f, from == 0f ? 8f : 0f);
                r.offsetMax = new Vector2(-8f, to == 1f ? -8f : 0f);
            }

            private void Say(string text)
            {
                Status = text;
                _hold = 1.8f;
            }

            private Scratch ScratchAt(Vector2 p, float reach)
            {
                Scratch best = null;
                float bestD = reach;
                foreach (var s in _scratches)
                {
                    if (s.Done) continue;
                    float d = SegmentDistance(p, s.A, s.B);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = s;
                    }
                }
                return best;
            }

            public override void Down(Vector2 p)
            {
                int t = ToolAt(p);
                if (t >= 0)
                {
                    SelectTool(t);
                    Sfx.Play(Sfx.Kind.Click, 0.6f, 1.1f);
                    return;
                }
                CursorAt(p, true);
                if (Active == CoarseTool || Active == FineTool) Dab(p);
            }

            /// <summary>Seçili pastayı çiziğin üstüne sür.</summary>
            private void Dab(Vector2 p)
            {
                var s = ScratchAt(p, 60f);
                if (s == null)
                {
                    Say("Pastayı çiziğin üstüne sür.");
                    return;
                }
                s.Paste = 1f;
                s.PasteKind = Active;
                var color = Active == CoarseTool ? CoarseColor : FineColor;
                for (int i = 0; i < 3; i++)
                {
                    var pos = Vector2.Lerp(s.A, s.B, 0.2f + 0.3f * i) + UnityEngine.Random.insideUnitCircle * 8f;
                    var blob = Blob(_area, color, UnityEngine.Random.Range(30f, 42f), pos);
                    blob.rectTransform.localScale = new Vector3(1.25f, 0.8f, 1f);
                    blob.rectTransform.localRotation = Quaternion.Euler(0f, 0f, s.Angle * Mathf.Rad2Deg);
                    _residue.Add(new Residue { Image = blob, Pos = pos, Owner = s });
                }
                Fx.BringToFront();
                Sfx.Play(Sfx.Kind.Pop, 0.55f, 0.7f, 0.05f);
                if (Active == FineTool && s.Deep && !s.Hazy) Say("Bu çizik derin: KABA pasta ister.");
                else if (Active == CoarseTool && s.Hazy) Say("Pus İNCE pasta ister.");
                else Say("Şimdi KEÇE ile ovala.");
            }

            public override void Drag(Vector2 p, Vector2 delta)
            {
                CursorAt(p, true);
                float d = delta.magnitude;
                if (Active == MotorTool) Buff(p, delta, d);
                else if (Active == ClothTool) Wipe(p, d);
            }

            public override void Up(Vector2 p) => CursorAt(p, false);

            private void Buff(Vector2 p, Vector2 delta, float d)
            {
                _stroke += d;
                float eff = _heat < SlowLimit ? 0.35f : _heat > HotLimit ? 0.5f : 1f;
                var s = ScratchAt(p, 58f);
                if (s == null) return;
                if (s.Paste <= 0f)
                {
                    _dryStroke = true;
                    Say("Kuru keçe! Önce pasta sür.");
                    return;
                }
                s.Paste = Mathf.Max(0f, s.Paste - d / 1300f);
                if (!s.Hazy)
                {
                    if (s.PasteKind == CoarseTool)
                    {
                        s.Left -= d / (s.Deep ? 620f : 380f) * eff;
                        if (s.Left <= 0f) MakeHazy(s);
                    }
                    else
                    {
                        s.Left -= d / (s.Deep ? 5200f : 650f) * eff;
                        if (s.Deep) Say("Bu çizik derin: KABA pasta ister.");
                        if (s.Left <= 0f) Finish(s);
                    }
                    float a = Mathf.Clamp01(s.Left);
                    s.Line.color = new Color(1f, 1f, 1f, (s.Deep ? 0.92f : 0.6f) * a);
                    if (s.Core != null) s.Core.color = new Color(0.15f, 0.12f, 0.1f, 0.55f * a);
                }
                else
                {
                    if (s.PasteKind == FineTool)
                    {
                        s.Haze -= d / 560f * eff;
                        s.HazeImage.color = new Color(1f, 1f, 1f, 0.42f * Mathf.Clamp01(s.Haze));
                        if (s.Haze <= 0f) Finish(s);
                    }
                    else Say("Pus İNCE pasta ister.");
                }
                if (s.Paste <= 0f && !s.Done) Say("Pasta bitti, tekrar sür.");

                _sparkDist += d;
                if (_sparkDist > 30f)
                {
                    _sparkDist = 0f;
                    if (_heat > HotLimit)
                    {
                        Fx.Float(p, new Color(0.35f, 0.33f, 0.32f, 0.55f), 1, 60f, 160f, 1.1f, 20f);
                        Sfx.Play(Sfx.Kind.Sizzle, 0.6f, 1f, 0.25f);
                    }
                    else if (_heat >= SlowLimit)
                    {
                        Fx.Sparks(p, -delta, 3);
                        Sfx.Play(Sfx.Kind.Scrub, 0.35f, 1.6f, 0.08f);
                    }
                    else Sfx.Play(Sfx.Kind.Scrub, 0.25f, 1.1f, 0.12f);
                }
            }

            private void MakeHazy(Scratch s)
            {
                s.Left = 0f;
                s.Hazy = true;
                s.Haze = 1f;
                s.Line.enabled = false;
                if (s.Core != null) s.Core.enabled = false;
                var mid = (s.A + s.B) / 2f;
                s.HazeImage = Blob(_area, new Color(1f, 1f, 1f, 0.42f), 100f, mid);
                s.HazeImage.rectTransform.sizeDelta = new Vector2(s.Length + 40f, 70f);
                s.HazeImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, s.Angle * Mathf.Rad2Deg);
                Fx.BringToFront();
                Sfx.Play(Sfx.Kind.Ding, 0.45f, 0.9f);
                Say("Çizik gitti, pus kaldı: İNCE pasta sür, keçeyle bitir.");
            }

            private void Finish(Scratch s)
            {
                s.Done = true;
                s.Left = 0f;
                s.Line.enabled = false;
                if (s.Core != null) s.Core.enabled = false;
                if (s.HazeImage != null) s.HazeImage.enabled = false;
                var mid = (s.A + s.B) / 2f;
                Fx.Burst(mid, Color.white, 12, 360f, 10f, -300f, 0.5f, true);
                Sfx.Play(Sfx.Kind.Ding, 0.6f, 1f + 0.1f * _scratches.FindAll(x => x.Done).Count);
            }

            private void Wipe(Vector2 p, float d)
            {
                bool any = false;
                foreach (var r in _residue)
                {
                    if (r.Left <= 0f || Vector2.Distance(p, r.Pos) > 50f) continue;
                    any = true;
                    r.Left -= d / 240f;
                    if (r.Owner != null && !r.Owner.Done && r.Owner.Paste > 0f)
                    {
                        r.Owner.Paste = 0f;
                        Say("Pastayı sildin! Çizik bitmeden silme, tekrar sür.");
                    }
                    var c = r.Image.color;
                    r.Image.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(r.Left) * 0.9f);
                    if (r.Left <= 0f) r.Image.enabled = false;
                }
                if (any) Sfx.Play(Sfx.Kind.Scrub, 0.4f, 1.3f, 0.08f);
            }

            private void UpdateStatus()
            {
                int deep = 0, fine = 0, hazy = 0;
                foreach (var s in _scratches)
                {
                    if (s.Done) continue;
                    if (s.Hazy) hazy++;
                    else if (s.Deep) deep++;
                    else fine++;
                }
                int residue = _residue.FindAll(r => r.Left > 0f).Count;
                if (deep + fine + hazy == 0)
                    Status = residue > 0 ? "Çizik kalmadı! Pasta kalıntısını BEZ ile sil." : "Ayna gibi!";
                else if (Active == MotorTool && _speed > 30f)
                    Status = _heat > HotLimit ? "Çok hızlı! Kasa ısınıyor!" : _heat < SlowLimit ? "Biraz daha hızlı ovala…"
                        : "Güzel, böyle devam!";
                else
                    Status = "Derin: " + deep + "   ·   İnce: " + fine + (hazy > 0 ? "   ·   Pus: " + hazy : "");
            }

            public override void Tick(float dt, float time)
            {
                float instant = dt > 0f ? _stroke / dt : 0f;
                if (_dryStroke) instant *= 1.5f; // kuru keçe çabuk ısınır
                _stroke = 0f;
                _dryStroke = false;
                _speed = Mathf.Lerp(_speed, instant, 1f - Mathf.Exp(-6f * dt));
                _heat = Mathf.Clamp01(_speed / 2600f);
                if (_heat > HotLimit) _burn += dt;
                _heatFill.rectTransform.anchoredPosition = new Vector2(0f, 8f + _heat * 544f);
                _glow.color = new Color(1f, 0.35f, 0.1f, Mathf.Clamp01((_heat - HotLimit) * 1.6f));

                int units = _scratches.Count * 2 + _residue.Count;
                int done = 0;
                foreach (var s in _scratches) done += s.Done ? 2 : s.Hazy ? 1 : 0;
                foreach (var r in _residue) if (r.Left <= 0f) done++;
                Progress = units > 0 ? (float)done / units : 0f;

                if (_hold > 0f) _hold -= dt;
                else UpdateStatus();

                bool clean = _scratches.TrueForAll(s => s.Done) && _residue.TrueForAll(r => r.Left <= 0f);
                if (clean && _gleamT < 0f)
                {
                    _gleamT = 0f;
                    CursorAt(Vector2.zero, false);
                    Sfx.Play(Sfx.Kind.Whoosh, 0.6f, 1.4f);
                }
                if (_gleamT >= 0f && !Done)
                {
                    _gleamT += dt;
                    float k = Mathf.Clamp01(_gleamT / 0.5f);
                    _gleam.anchoredPosition = new Vector2(Mathf.Lerp(-600f, 600f, k), 0f);
                    _gleam.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(k * Mathf.PI));
                    if (k >= 1f) Done = true;
                }
            }

            public override double Score(float time) => Math.Max(0.2, TimeScore(time - 0.5f, 18f, 46f) - _burn * 0.12);

            public override string TutorialId => "repair_polish";

            private Scratch _guideTarget;

            /// <summary>Her çizik için: doğru pastayı seç → çiziğe sür → keçeyi al → ovala. En sonda bezle kalıntı.</summary>
            public override TutorialMove Guide(Tutorial t)
            {
                if (Done || _gleamT >= 0f) return null;
                if (_guideTarget == null || _guideTarget.Done) _guideTarget = _scratches.Find(x => !x.Done);
                var s = _guideTarget;
                if (s != null)
                {
                    int need = s.Hazy || !s.Deep ? FineTool : CoarseTool;
                    bool pasted = s.Paste > 0f && s.PasteKind == need;
                    var mid = (s.A + s.B) / 2f;
                    if (!pasted)
                    {
                        if (Active != need)
                            return ToolTap(need, need == CoarseTool ? "Derin çizik KABA pasta ister: KABA'yı al."
                                : s.Hazy ? "Pusu İNCE pasta giderir: İNCE'yi al." : "İnce çizik İNCE pasta ister: İNCE'yi al.");
                        return Move("paste", () =>
                        {
                            var m = TutorialMove.Tap("paste", "Çiziğe dokunup pastayı üstüne sür.");
                            m.Real = true;
                            return m;
                        }).At(Area, mid);
                    }
                    if (Active != MotorTool) return ToolTap(MotorTool, "Pasta sürüldü: şimdi KEÇE motorunu al.");
                    var dir = (s.B - s.A).normalized;
                    return Move("buff", () => TutorialMove.Scrub("buff",
                            "Keçeyle çizik boyunca ileri geri ovala. Sağdaki ısı göstergesi YEŞİLDE kalsın.", 2f))
                        .At(Area, s.A - dir * 45f, s.B + dir * 45f);
                }
                var r = _residue.Find(x => x.Left > 0f);
                if (r != null)
                {
                    if (Active != ClothTool) return ToolTap(ClothTool, "Çizikler bitti! Kalıntı için BEZ'i al.");
                    return Move("cloth", () => TutorialMove.Scrub("cloth", "Bezle pasta kalıntısını sil.", 1.2f))
                        .At(Area, r.Pos + new Vector2(-60f, 0f), r.Pos + new Vector2(60f, 0f));
                }
                return TutorialMove.Wait;
            }
        }

        // ------------------------------------------------------------------
        //  Kayış değişimi: pimi sök, eskiyi at, ölçüsü uyan yeniyi seç, pimi oturt
        // ------------------------------------------------------------------

        private sealed class StrapGame : MiniGame
        {
            // Çizim ölçüleri (strap-art.js strapSheet): bir parça 200x290 birimlik hücrede; üst parça tuvalde y = -50..240,
            // alt parça 320..610 arasındadır. Kasa kayışın üstüne çizildiği için iç uçları kasanın altında kalır.
            private const float U = WatchWidth / 400f;
            private const float PieceW = 200f * U;
            private const float PieceH = 290f * U;
            private const float SlotOffset = 185f * U;
            private const float HeadSize = 380f * U;
            private const float TrayH = 280f;
            private const float PinTravel = 26f;
            private const float CaliperScale = 0.9f;

            private sealed class Piece
            {
                public RectTransform Rect;
                public Vector2 Home;
                public bool Old;
                public bool Top;
                public int Mm;
                public bool Loose;   // eski: pimi söküldü · yeni: yuvaya kondu, pimi oturmadı
                public bool Placed;  // eski: atıldı · yeni: pimi oturdu
                public GameObject Tag;
                public float Pop;    // tepsiye gelişi (0-1)
            }

            private sealed class Pin
            {
                public RectTransform Rect;
                public Image Ring;
                public Vector2 Base;
                public float Side;   // -1 sol, +1 sağ
                public Piece Owner;
            }

            private sealed class Flying
            {
                public RectTransform Rect;
                public Vector2 Velocity;
                public float Spin, Age;
            }

            private readonly List<Piece> _old = new List<Piece>();
            private readonly List<Piece> _new = new List<Piece>();
            private readonly List<Pin> _pins = new List<Pin>();
            private readonly List<Flying> _flying = new List<Flying>();
            private readonly List<Image> _slots = new List<Image>();
            private RectTransform _area;
            private StrapFit _fit;
            private float TrayScale => _fit.Long ? 0.56f : 0.7f; // uzun kayış da tepsinin gözüne sığsın
            private int _lug;
            private float _cy;                // saatin ortası (alttaki tepsiye yer açmak için yukarıda)
            private float _trayY;
            private RectTransform _head;      // kayışsız saat; kayışlar bunun altına girer
            private RectTransform _tool;
            private Vector2 _toolHome;
            private RectTransform _caliper, _jaw;
            private Text _reading;
            private float _measure = -1f;     // kumpasın zamanı (-1: daha gelmedi)
            private Piece _drag;
            private Vector2 _grab;
            private Pin _pin;
            private Vector2 _pinStart;
            private int _errors;
            private bool _phaseTwo;
            private float _hold;

            public override string Hint => "Pimin ucunu içeri iterek eski kayışı sök ve at. Kulp ölçüsüne uyan yeni kayışı tak " +
                                           "(tokalı üste), pimi içeri itip oturt.";
            public override float TimeLimit => 45f;
            public override float FastTime => 14f;

            private float SlotY(bool top) => _cy + (top ? SlotOffset : -SlotOffset);

            /// <summary>Çizim birimindeki yatay yerin ekrandaki karşılığı.</summary>
            private static float ScreenX(float x) => (x - 200f) * U;

            /// <summary>Pimin yüksekliği: kulpların ucunda. offset: kayış yuvadan ne kadar dışarıda duruyor.</summary>
            private float PinY(bool top, float offset)
            {
                float d = (280f - _fit.PinY) * U + offset;
                return _cy + (top ? d : -d);
            }

            public override void Build(RectTransform area, WatchItem watch)
            {
                _area = area;
                Area = area;
                _fit = StrapFit.For(watch.Model) ?? StrapFit.For(Catalog.Get("t0_klasik"));
                _lug = _fit.Mm;

                // Yerleşim: altta parça tepsisi, saat üstte kalan yerin ortasında
                float height = area.rect.height > 200f ? area.rect.height : 1288f;
                _trayY = -height / 2f + TrayH / 2f + 6f;
                float trayTop = _trayY + TrayH / 2f;
                _cy = (trayTop + height / 2f) / 2f;

                var mat = UIKit.MakeArt(area, "Minigame/strap_mat", "Mat");
                mat.raycastTarget = false;
                UIKit.Place(mat.rectTransform, 1000f, height / 2f - trayTop - 12f, 0f, _cy);
                var tray = UIKit.MakeArt(area, "Minigame/strap_tray", "Tray");
                tray.raycastTarget = false;
                UIKit.Place(tray.rectTransform, 1000f, TrayH, 0f, _trayY);

                foreach (bool top in new[] { true, false })
                {
                    // Boş yuvanın yanıp sönen çerçevesi: kayışın kasanın dışında kalan boyu
                    var slot = UIKit.MakeImage(area, Sprites.Outline, new Color(1f, 1f, 1f, 0f), "Slot");
                    slot.type = Image.Type.Sliced;
                    slot.raycastTarget = false;
                    UIKit.Place(slot.rectTransform, (_fit.X1 - _fit.X0) * U + 22f, 190f * U, 0f, SlotY(top) + (top ? 1f : -1f) * 45f * U);
                    _slots.Add(slot);

                    var pos = new Vector2(0f, SlotY(top));
                    var old = MakeStrap(top, true, 1f);
                    old.anchoredPosition = pos;
                    _old.Add(new Piece { Rect = old, Home = pos, Old = true, Top = top, Mm = _lug });
                }
                _head = MakeHead(area, watch);
                foreach (var piece in _old) AddPins(piece, 0f);

                _tool = UIKit.MakeArt(area, "Minigame/strap_tool", "Tool").rectTransform;
                _tool.GetComponent<Image>().raycastTarget = false;
                UIKit.Place(_tool, 378f, 63f);
                _tool.pivot = new Vector2(0.015f, 0.5f);
                _toolHome = new Vector2(112f, height / 2f - 62f);
                _tool.anchoredPosition = _toolHome;
                Status = "Pimin ucunu (parlayan halka) içeri doğru it.";
            }

            /// <summary>Kayışsız saat; atölye saatinde katmanlardan kayış çıkarılır.</summary>
            private RectTransform MakeHead(RectTransform area, WatchItem watch)
            {
                var sprite = Crafting.IsCustom(watch.Model) ? null : Art.Get("StrapGame/" + watch.Model.Id + "_head");
                if (sprite != null)
                {
                    var img = UIKit.MakeImage(area, sprite, Color.white, "Head");
                    img.raycastTarget = false;
                    UIKit.Place(img.rectTransform, HeadSize, HeadSize, 0f, _cy);
                    return img.rectTransform;
                }
                var w = BigWatch(area, watch, 0);
                w.anchoredPosition = new Vector2(0f, _cy);
                var strap = w.Find("strap");
                if (strap != null) strap.gameObject.SetActive(false);
                return w;
            }

            private void AddPins(Piece owner, float offset)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var basePos = new Vector2(ScreenX(side < 0f ? _fit.PinLeft : _fit.PinRight), PinY(owner.Top, offset));
                    var ring = UIKit.MakeImage(_area, Sprites.Ring, new Color(1f, 0.85f, 0.4f, 0.8f), "PinRing");
                    ring.raycastTarget = false;
                    UIKit.Place(ring.rectTransform, 54f, 54f, basePos.x, basePos.y);
                    // Pimin ucu: kulptan dışarı taşan kısa çelik mil
                    var knob = UIKit.MakePanel(_area, new Color(0.36f, 0.38f, 0.42f), 5f, "Pin");
                    knob.raycastTarget = false;
                    UIKit.Place(knob.rectTransform, 22f, 14f, basePos.x, basePos.y);
                    var shine = UIKit.MakePanel(knob.transform, new Color(0.9f, 0.92f, 0.95f), 3f, "Shine");
                    shine.raycastTarget = false;
                    UIKit.Place(shine.rectTransform, 18f, 6f, 0f, 1.5f);
                    _pins.Add(new Pin { Rect = knob.rectTransform, Ring = ring, Base = basePos, Side = side, Owner = owner });
                }
                Raise();
            }

            /// <summary>Alet ve efektler hep en üstte.</summary>
            private void Raise()
            {
                if (_tool != null) _tool.SetAsLastSibling();
                if (Fx != null) Fx.BringToFront(); // kurulumda efekt katmanı henüz yok
            }

            /// <summary>Kayışı kasanın altına alır (iç ucu kulpların arasında kaybolur).</summary>
            private void TuckUnder(Piece piece)
            {
                if (piece.Rect.GetSiblingIndex() > _head.GetSiblingIndex())
                    piece.Rect.SetSiblingIndex(_head.GetSiblingIndex());
            }

            private void RemovePins(Piece owner)
            {
                for (int i = _pins.Count - 1; i >= 0; i--)
                {
                    if (_pins[i].Owner != owner) continue;
                    Destroy(_pins[i].Rect.gameObject);
                    Destroy(_pins[i].Ring.gameObject);
                    _pins.RemoveAt(i);
                }
            }

            /// <summary>Saatin kendi kayışı: yenisi ya da yıpranmışı, tokalı üst ya da delikli alt parça.</summary>
            private RectTransform MakeStrap(bool top, bool old, float widthScale)
            {
                var sprite = Art.Cell("StrapGame/" + _fit.StrapId + "_strap", (old ? 2 : 0) + (top ? 0 : 1), 4);
                var img = UIKit.MakeImage(_area, sprite, Color.white, old ? "OldStrap" : "NewStrap");
                img.raycastTarget = false;
                UIKit.IgnoreLayout(img.gameObject);
                UIKit.AddShadow(img, new Color(0f, 0f, 0f, 0.38f), 6f);
                UIKit.Place(img.rectTransform, PieceW * widthScale, PieceH);
                return img.rectTransform;
            }

            private void Say(string text)
            {
                Status = text;
                _hold = 2f;
            }

            private void StartPhaseTwo()
            {
                _phaseTwo = true;
                Sfx.Play(Sfx.Kind.Pop, 0.7f, 0.9f);
                // Dört yeni parça: ikisi doğru ölçüde, biri geniş biri dar (karışık sırada)
                var specs = new List<(bool Top, int Mm)> { (true, _lug), (false, _lug), (true, _lug + 4), (false, _lug - 4) };
                var rng = new System.Random(_lug * 7 + 3);
                for (int i = specs.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    var t = specs[i];
                    specs[i] = specs[j];
                    specs[j] = t;
                }
                for (int i = 0; i < specs.Count; i++)
                {
                    var rt = MakeStrap(specs[i].Top, false, (float)specs[i].Mm / _lug);
                    // Çizimde iç uçta boşluk var (kasanın altına giren pay); parça göze ortalansın diye kaydırılır
                    var home = new Vector2(-361.5f + i * 241f - 24f, _trayY + 3f + (_fit.Long ? 0f : specs[i].Top ? -23f : 23f) * U * TrayScale);
                    rt.anchoredPosition = home;
                    rt.localScale = Vector3.zero;
                    var tag = UIKit.MakePanel(_area, Theme.Hex(0xF3E7C9), 8f, "Tag");
                    tag.raycastTarget = false;
                    UIKit.AddShadow(tag, new Color(0f, 0f, 0f, 0.4f), 3f);
                    UIKit.Place(tag.rectTransform, 62f, 66f, -361.5f + i * 241f + 76f, _trayY + 78f);
                    var label = UIKit.MakeBold(tag.transform, specs[i].Mm + "\nmm", 26, Theme.Hex(0x3A2413), TextAnchor.MiddleCenter);
                    label.raycastTarget = false;
                    label.lineSpacing = 0.85f;
                    UIKit.Stretch(label.rectTransform);
                    _new.Add(new Piece { Rect = rt, Home = home, Top = specs[i].Top, Mm = specs[i].Mm, Tag = tag.gameObject, Pop = -0.18f * i });
                }
                MakeCaliper();
                Raise();
                Status = "Kulplar " + _lug + " mm: ölçüsü uyan kayışları yerine sürükle.";
            }

            // ---- Dijital kumpas: kulpların arasını kendisi ölçer, sonra köşede durur ----

            private void MakeCaliper()
            {
                _caliper = UIKit.MakeRect("Caliper", _area);
                UIKit.Place(_caliper, 560f, 190f);
                _caliper.pivot = new Vector2(29f / 560f, 2f / 190f); // sabit çenenin ucu
                var beam = UIKit.MakeArt(_caliper, "Minigame/strap_caliper", "Beam");
                beam.raycastTarget = false;
                UIKit.PlaceTL(beam.rectTransform, 0f, 0f, 560f, 190f);
                var jaw = UIKit.MakeArt(_caliper, "Minigame/strap_jaw", "Jaw");
                jaw.raycastTarget = false;
                _jaw = jaw.rectTransform;
                UIKit.PlaceTL(_jaw, 12f, 0f, 230f, 190f);
                _reading = UIKit.MakeBold(_jaw, "0 mm", 38, Theme.Hex(0x1C261A), TextAnchor.MiddleCenter);
                _reading.raycastTarget = false;
                UIKit.PlaceTL(_reading.rectTransform, 48f, 43f, 158f, 54f);
                _measure = 0f;
                PoseCaliper();
                Sfx.Play(Sfx.Kind.Whoosh, 0.4f, 1.2f);
            }

            private void PoseCaliper()
            {
                float gap = (_fit.GapRight - _fit.GapLeft) * U / CaliperScale;
                var measuring = new Vector2(ScreenX(_fit.GapLeft), PinY(true, 4f));
                var parked = new Vector2(-474f, _toolHome.y - 78f);
                float inn = Mathf.SmoothStep(0f, 1f, _measure / 0.3f);
                float open = Mathf.SmoothStep(0f, 1f, (_measure - 0.3f) / 0.4f);
                float park = Mathf.SmoothStep(0f, 1f, (_measure - 1.15f) / 0.35f);
                _caliper.anchoredPosition = Vector2.Lerp(Vector2.Lerp(measuring + new Vector2(0f, 420f), measuring, inn), parked, park);
                _caliper.localScale = Vector3.one * Mathf.Lerp(CaliperScale, 0.62f, park);
                // Hareketli çenenin ucu (resimde x = 17) sağ kulba dayanır
                _jaw.anchoredPosition = new Vector2(12f + gap * open, 0f);
                _reading.text = Mathf.RoundToInt(_lug * open) + " mm";
            }

            private Piece Hit(List<Piece> list, Vector2 p)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var piece = list[i];
                    if (piece.Placed || piece.Rect == null) continue;
                    var pos = piece.Rect.anchoredPosition;
                    var half = new Vector2(((_fit.X1 - _fit.X0) * U + 24f) * piece.Mm / _lug, PieceH) * piece.Rect.localScale.x / 2f + new Vector2(24f, 8f);
                    if (Mathf.Abs(p.x - pos.x) <= half.x && Mathf.Abs(p.y - pos.y) <= half.y) return piece;
                }
                return null;
            }

            public override void Down(Vector2 p)
            {
                // Önce pimler (en öncelikli)
                _pin = null;
                foreach (var pin in _pins)
                    if (Vector2.Distance(p, pin.Base) < 58f)
                    {
                        _pin = pin;
                        _pinStart = p;
                        Sfx.Play(Sfx.Kind.Click, 0.5f, 1.4f);
                        return;
                    }

                if (!_phaseTwo)
                {
                    var piece = Hit(_old, p);
                    if (piece == null) return;
                    if (!piece.Loose)
                    {
                        Say("Pim takılı! Önce pimin ucunu (halka) içeri it.");
                        Sfx.Play(Sfx.Kind.Buzz, 0.4f);
                        Fx.Shake(Shaker, 6f);
                        return;
                    }
                    Grab(piece, p);
                    return;
                }

                var fresh = Hit(_new, p);
                if (fresh == null || fresh.Loose) return;
                Grab(fresh, p);
                if (fresh.Tag != null) fresh.Tag.SetActive(false);
            }

            private void Grab(Piece piece, Vector2 p)
            {
                _drag = piece;
                Sfx.Play(Sfx.Kind.Click, 0.6f);
                _grab = piece.Rect.anchoredPosition - p;
                piece.Rect.SetAsLastSibling();
                piece.Rect.localScale = Vector3.one;
                piece.Rect.localRotation = Quaternion.identity;
                piece.Pop = 1f;
                Raise();
            }

            public override void Drag(Vector2 p, Vector2 delta)
            {
                if (_pin != null)
                {
                    float push = Mathf.Clamp((p.x - _pinStart.x) * -_pin.Side, 0f, PinTravel);
                    _pin.Rect.anchoredPosition = _pin.Base + new Vector2(-_pin.Side * push, 0f);
                    if (push >= PinTravel) Release(_pin);
                    return;
                }
                if (_drag != null) _drag.Rect.anchoredPosition = p + _grab;
            }

            /// <summary>Pim içeri itildi: eski kayış serbest kalır, yeni kayış yerine oturur.</summary>
            private void Release(Pin pin)
            {
                var piece = pin.Owner;
                _pin = null;
                RemovePins(piece);
                var at = new Vector2(0f, pin.Base.y);
                TuckUnder(piece);
                if (piece.Old)
                {
                    piece.Loose = true;
                    piece.Rect.anchoredPosition = piece.Home + new Vector2(0f, piece.Top ? 22f : -22f);
                    piece.Rect.localRotation = Quaternion.Euler(0f, 0f, piece.Top ? 5f : -5f);
                    Fx.Burst(pin.Base, new Color(0.85f, 0.87f, 0.9f), 8, 260f, 8f, -600f, 0.4f, true);
                    Sfx.Play(Sfx.Kind.Tick, 0.9f, 0.8f);
                    Say("Pim çıktı! Eski kayışı tut, dışarı at.");
                    return;
                }

                piece.Placed = true;
                piece.Loose = false;
                piece.Rect.anchoredPosition = new Vector2(0f, SlotY(piece.Top));
                piece.Rect.localRotation = Quaternion.identity;
                Fx.Burst(at, Theme.GoldLight, 14, 340f, 12f, -600f, 0.5f);
                Sfx.Play(Sfx.Kind.Tick, 1f);
                Sfx.Play(Sfx.Kind.Pop, 0.6f, 1.2f);
                int placed = _new.FindAll(n => n.Placed).Count;
                if (placed == 2)
                {
                    Done = true;
                    Status = "Tık! İki parça da yerinde.";
                    Sfx.Play(Sfx.Kind.Ding, 0.6f, 1.25f);
                }
                else Say("Tık! Pim oturdu. Diğer parçayı tak.");
            }

            public override void Up(Vector2 p)
            {
                if (_pin != null)
                {
                    _pin.Rect.anchoredPosition = _pin.Base; // yeterince itilmedi
                    _pin = null;
                    return;
                }
                var piece = _drag;
                _drag = null;
                if (piece == null) return;
                var pos = piece.Rect.anchoredPosition;

                if (piece.Old)
                {
                    if (Vector2.Distance(pos, piece.Home) > 240f)
                    {
                        piece.Placed = true;
                        var away = (pos - piece.Home).normalized;
                        _flying.Add(new Flying
                        {
                            Rect = piece.Rect, Velocity = away * 1500f + new Vector2(0f, 500f), Spin = away.x > 0 ? -540f : 540f,
                        });
                        Fx.Float(pos, new Color(0.45f, 0.36f, 0.27f, 0.6f), 6, 34f, 60f, 0.8f, 60f); // toz
                        Sfx.Play(Sfx.Kind.Whoosh, 0.8f);
                        piece.Rect = null;
                        if (_old.TrueForAll(o => o.Placed)) StartPhaseTwo();
                        else Say("Biri gitti! Diğer kayışın pimini sök.");
                    }
                    else
                    {
                        piece.Rect.anchoredPosition = piece.Home + new Vector2(0f, piece.Top ? 22f : -22f);
                        piece.Rect.localRotation = Quaternion.Euler(0f, 0f, piece.Top ? 5f : -5f);
                        TuckUnder(piece);
                        Say("Daha uzağa at!");
                    }
                    return;
                }

                // Yeni parça: hangi yuvaya bırakıldı?
                bool nearTop = Vector2.Distance(pos, new Vector2(0f, SlotY(true))) < 120f;
                bool nearBottom = Vector2.Distance(pos, new Vector2(0f, SlotY(false))) < 120f;
                if (nearTop || nearBottom)
                {
                    bool top = nearTop;
                    bool taken = _new.Exists(n => n != piece && (n.Loose || n.Placed) && n.Top == top);
                    if (taken)
                        Say("O yuva dolu.");
                    else if (piece.Mm != _lug)
                    {
                        _errors++;
                        Say("Bu kayış " + piece.Mm + " mm, kulplar " + _lug + " mm! " + (piece.Mm > _lug ? "Sığmaz." : "Boşta kalır."));
                        Wrong();
                    }
                    else if (piece.Top != top)
                    {
                        _errors++;
                        Say(piece.Top ? "Tokalı parça üste takılır!" : "Delikli parça alta takılır!");
                        Wrong();
                    }
                    else
                    {
                        piece.Loose = true;
                        piece.Rect.anchoredPosition = new Vector2(0f, SlotY(top) + (top ? 22f : -22f));
                        piece.Rect.localRotation = Quaternion.Euler(0f, 0f, top ? -4f : 4f);
                        TuckUnder(piece);
                        AddPins(piece, 22f);
                        Sfx.Play(Sfx.Kind.Pop, 0.5f, 0.9f);
                        Say("Kayış yuvada. Pimin ucunu içeri it, otursun.");
                        return;
                    }
                }
                piece.Rect.anchoredPosition = piece.Home;
                piece.Rect.localScale = Vector3.one * TrayScale;
                if (piece.Tag != null) piece.Tag.SetActive(true);
            }

            public override void Tick(float dt, float time)
            {
                for (int i = _flying.Count - 1; i >= 0; i--)
                {
                    var f = _flying[i];
                    f.Age += dt;
                    if (f.Rect == null || f.Age > 0.7f)
                    {
                        if (f.Rect != null) Destroy(f.Rect.gameObject);
                        _flying.RemoveAt(i);
                        continue;
                    }
                    f.Velocity += new Vector2(0f, -1800f * dt);
                    f.Rect.anchoredPosition += f.Velocity * dt;
                    f.Rect.localRotation = Quaternion.Euler(0f, 0f, f.Rect.localEulerAngles.z + f.Spin * dt);
                    f.Rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, f.Age / 0.7f);
                }

                // Pim halkaları nabız gibi atsın (nereye dokunacağı belli olsun)
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 7f);
                foreach (var pin in _pins)
                {
                    pin.Ring.color = new Color(1f, 0.85f, 0.4f, 0.35f + 0.55f * pulse);
                    pin.Ring.rectTransform.localScale = Vector3.one * (0.9f + 0.25f * pulse);
                }

                // Alet: iterken ucu pimde (sapı dışarıda), boştayken köşesinde durur
                bool left = _pin != null && _pin.Side < 0f;
                var goal = _pin != null ? _pin.Rect.anchoredPosition + new Vector2(_pin.Side * 6f, 0f) : _toolHome;
                float k = _pin != null ? 1f : 1f - Mathf.Exp(-12f * dt);
                _tool.anchoredPosition = Vector2.Lerp(_tool.anchoredPosition, goal, k);
                _tool.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);

                // Yeni parçalar tepsiye sırayla gelir
                foreach (var n in _new)
                {
                    if (n.Pop >= 1f || n.Rect == null) continue;
                    n.Pop = Mathf.Min(1f, n.Pop + dt / 0.25f);
                    float e = Mathf.Clamp01(n.Pop);
                    n.Rect.localScale = Vector3.one * (TrayScale * (e < 1f ? 1.12f * Mathf.Sin(e * Mathf.PI * 0.5f) : 1f));
                }

                // Kumpas ölçer: sayı durunca tık
                if (_measure >= 0f && _measure < 1.5f)
                {
                    float before = _measure;
                    _measure += dt;
                    PoseCaliper();
                    if (before < 0.7f && _measure >= 0.7f) Sfx.Play(Sfx.Kind.Tick, 0.8f, 1.3f);
                }

                // İkinci aşamada boş yuvalar yanıp sönsün
                if (_phaseTwo)
                {
                    float a = 0.35f + 0.35f * Mathf.Sin(time * 6f);
                    for (int i = 0; i < _slots.Count; i++)
                    {
                        bool top = i == 0;
                        bool filled = _new.Exists(n => (n.Loose || n.Placed) && n.Top == top);
                        _slots[i].color = filled ? new Color(1f, 1f, 1f, 0f) : new Color(1f, 0.85f, 0.4f, a);
                    }
                }

                int removed = _old.FindAll(o => o.Placed).Count, loose = _old.FindAll(o => o.Loose).Count;
                int seated = _new.FindAll(n => n.Placed).Count, inSlot = _new.FindAll(n => n.Loose).Count;
                Progress = (loose * 0.5f + removed * 0.5f + inSlot * 0.5f + seated * 1f) / 4f;

                if (_hold > 0f) _hold -= dt;
                else if (!Done)
                {
                    if (!_phaseTwo)
                        Status = loose > removed ? "Serbest kalan eski kayışı dışarı at." : "Pimin ucunu (parlayan halka) içeri doğru it.";
                    else
                        Status = inSlot > 0 ? "Pimin ucunu içeri it, kayış otursun." : "Kulplar " + _lug + " mm: ölçüsü uyan kayışları yerine sürükle.";
                }
            }

            public override double Score(float time) => Math.Max(0.2, TimeScore(time, 14f, 36f) - _errors * 0.12);

            public override string TutorialId => "repair_strap";

            /// <summary>Pimi it → eski kayışı at (ikisi için) → ölçüsü uyan yeniyi yuvaya sürükle → pimi it (ikisi için).</summary>
            public override TutorialMove Guide(Tutorial t)
            {
                if (Done) return null;
                if (!_phaseTwo)
                {
                    var loose = _old.Find(o => o.Loose && !o.Placed && o.Rect != null);
                    if (loose != null)
                    {
                        var pos = loose.Rect.anchoredPosition;
                        if (_drag == loose) pos = loose.Home;
                        return Move("throw", () => TutorialMove.Drag("throw", "Serbest kalan eski kayışı tut ve dışarı fırlat.", 0.7f))
                            .At(Area, pos, pos + new Vector2(360f, loose.Top ? 130f : -130f));
                    }
                    var pin = _pins.Find(x => x.Owner != null && x.Owner.Old && !x.Owner.Loose && x.Side > 0f);
                    return pin != null
                        ? PinMove(pin, "pin", "Pimin ucundaki parlayan halkayı içeri doğru it, eski kayış serbest kalsın.")
                        : TutorialMove.Wait;
                }
                var seat = _pins.Find(x => x.Owner != null && !x.Owner.Old && x.Side > 0f);
                if (seat != null) return PinMove(seat, "seat", "Pimi içeri it: kayış tık diye yerine otursun.");
                var piece = _new.Find(n => !n.Placed && !n.Loose && n.Mm == _lug && n.Rect != null &&
                                           !_new.Exists(o => o != n && (o.Loose || o.Placed) && o.Top == n.Top));
                if (piece == null) return TutorialMove.Wait;
                var from = _drag == piece ? piece.Home : piece.Rect.anchoredPosition;
                return Move("fit", () => TutorialMove.Drag("fit", "Kulplar " + _lug + " mm. Aynı ölçüdeki kayışı yuvasına sürükle " +
                                                                   "(tokalı parça üste, delikli alta).", 1.1f))
                    .At(Area, from, new Vector2(0f, SlotY(piece.Top)));
            }

            private TutorialMove PinMove(Pin pin, string key, string caption)
            {
                return Move(key, () => TutorialMove.Drag(key, caption, 0.55f))
                    .At(Area, pin.Base, pin.Base + new Vector2(-pin.Side * 70f, 0f));
            }
        }

        // ------------------------------------------------------------------
        //  Tamir: parçaları makinedeki yuvalarına yerleştir
        // ------------------------------------------------------------------

        private sealed class MovementGame : MiniGame
        {
            private const int MaxErrors = 4;

            private sealed class Part
            {
                public string Name;
                public RectTransform Rect;
                public Vector2 Home;
                public Vector2 Target;
                public float Size;
                public bool Placed;
                public float Spin;     // yerleşince döner (derece/sn)
            }

            private readonly List<Part> _parts = new List<Part>();
            private Part _drag;
            private Vector2 _grab;
            private int _errors;
            private float _flash;
            private Image _plate;
            private RectTransform _area;
            private float _now;

            // Ayar aşaması: parçalar takılınca balansın ritmi ayarlanır (iğneyi yeşilde durdur).
            private const int RegRounds = 3;
            private static readonly float[] ZoneWidths = { 0.24f, 0.17f, 0.12f };
            private static readonly float[] NeedleSpeeds = { 0.9f, 1.15f, 1.4f };
            private bool _regulating;
            private int _round;
            private float _regScore;
            private float _partsTime = -1f;
            private float _needle;     // 0-1
            private float _needleT;
            private float _zoneCenter;
            private float _pause;      // turlar arası kısa bekleme
            private RectTransform _gauge, _zone, _needleRect;
            private Text _beat;
            private string _lastTap = "";

            public override string Hint => "Makineye her parçayı kendi yuvasına sürükle (gölgelerine bak). Sonra balansın ayarını yap!";
            public override float TimeLimit => 40f;
            public override float FastTime => 10f;
            public override string HintOverride => _regulating ? "Ayar " + Mathf.Min(_round + 1, RegRounds) + "/" + RegRounds +
                                                                 ": iğne yeşildeyken dokun!" : null;

            private static readonly Color Steel = new Color(0.78f, 0.8f, 0.84f);
            private static readonly Color Brass = new Color(0.85f, 0.68f, 0.32f);
            private static readonly Color Ruby = new Color(0.82f, 0.15f, 0.25f);

            public override void Build(RectTransform area, WatchItem watch)
            {
                _area = area;
                float plateY = 120f;
                var rim = UIKit.MakeCircle(area, Theme.Hex(watch.Model.Style.CaseColor), "Case");
                rim.raycastTarget = false;
                UIKit.Place(rim.rectTransform, 700f, 700f, 0f, plateY);
                _plate = UIKit.MakeCircle(area, new Color(0.42f, 0.44f, 0.48f), "Plate");
                _plate.raycastTarget = false;
                UIKit.Place(_plate.rectTransform, 640f, 640f, 0f, plateY);
                // Cotes de Genève benzeri hafif şeritler
                for (int i = -2; i <= 2; i++)
                {
                    var stripe = UIKit.MakePanel(area, new Color(1f, 1f, 1f, 0.05f), 0f, "Stripe");
                    stripe.raycastTarget = false;
                    UIKit.Place(stripe.rectTransform, 520f - Mathf.Abs(i) * 80f, 46f, 0f, plateY + i * 100f);
                }
                foreach (var jewel in new[] { new Vector2(-150f, 200f), new Vector2(170f, 40f), new Vector2(-40f, -180f) })
                {
                    var j = UIKit.MakeCircle(area, Ruby, "Jewel");
                    j.raycastTarget = false;
                    UIKit.Place(j.rectTransform, 24f, 24f, jewel.x, plateY + jewel.y);
                }

                var defs = new[]
                {
                    new { Name = "Büyük çark", Kind = 0, Size = 230f, Pos = new Vector2(-95f, 60f), Spin = -40f },
                    new { Name = "Küçük çark", Kind = 1, Size = 140f, Pos = new Vector2(120f, 150f), Spin = 66f },
                    new { Name = "Balans", Kind = 2, Size = 170f, Pos = new Vector2(110f, -125f), Spin = 0f },
                    new { Name = "Vida", Kind = 3, Size = 70f, Pos = new Vector2(-170f, -160f), Spin = 0f },
                };

                float trayY = plateY - 350f - 150f;
                float[] trayX = { 280f, -330f, -90f, 150f }; // karışık sırada
                for (int i = 0; i < defs.Length; i++)
                {
                    var d = defs[i];
                    var target = new Vector2(d.Pos.x, plateY + d.Pos.y);
                    var ghost = MakePart(area, d.Kind, d.Size, new Color(0f, 0f, 0f, 0.38f));
                    UIKit.Place(ghost, d.Size, d.Size, target.x, target.y);

                    var part = MakePart(area, d.Kind, d.Size, d.Kind == 1 || d.Kind == 0 ? Brass : Steel);
                    var home = new Vector2(trayX[i], trayY);
                    UIKit.Place(part, d.Size, d.Size, home.x, home.y);
                    part.localScale = Vector3.one * TrayScale(d.Size);
                    _parts.Add(new Part
                    {
                        Name = d.Name, Rect = part, Home = home, Target = target, Size = d.Size, Spin = d.Spin,
                    });
                }
                Status = "Hata: 0/" + (MaxErrors - 1);
            }

            private static float TrayScale(float size) => Mathf.Min(1f, 150f / size);

            private static RectTransform MakePart(RectTransform area, int kind, float size, Color color)
            {
                var root = UIKit.MakeRect("Part", area);
                UIKit.IgnoreLayout(root.gameObject);
                bool ghost = color.a < 1f;
                Color dark = ghost ? color : Color.Lerp(color, Color.black, 0.35f);

                switch (kind)
                {
                    case 0:
                    case 1:
                    {
                        // Çark: dişler + gövde + kollar + göbek
                        int teeth = kind == 0 ? 18 : 12;
                        for (int i = 0; i < teeth; i++)
                        {
                            var tooth = UIKit.MakePanel(root, color, 2f, "Tooth");
                            tooth.raycastTarget = false;
                            var tr = tooth.rectTransform;
                            float a = i * 360f / teeth;
                            tr.sizeDelta = new Vector2(size * 0.09f, size * 0.14f);
                            tr.anchoredPosition = (Vector2)(Quaternion.Euler(0f, 0f, a) * new Vector2(0f, size * 0.44f));
                            tr.localRotation = Quaternion.Euler(0f, 0f, a);
                        }
                        Disc(root, color, size * 0.86f);
                        if (!ghost)
                        {
                            Disc(root, dark, size * 0.62f);
                            for (int i = 0; i < 4; i++)
                            {
                                var spoke = UIKit.MakePanel(root, color, 2f, "Spoke");
                                spoke.raycastTarget = false;
                                spoke.rectTransform.sizeDelta = new Vector2(size * 0.62f, size * 0.08f);
                                spoke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                            }
                        }
                        Disc(root, ghost ? color : Ruby, size * 0.16f);
                        break;
                    }
                    case 2:
                    {
                        // Balans çarkı: halka + çapraz kol + yay
                        var ring = UIKit.MakeImage(root, Sprites.Ring, color, "Ring");
                        ring.raycastTarget = false;
                        ring.rectTransform.sizeDelta = new Vector2(size, size);
                        if (!ghost)
                        {
                            var spring = UIKit.MakeImage(root, Sprites.Ring, new Color(0.25f, 0.35f, 0.75f), "Spring");
                            spring.raycastTarget = false;
                            spring.rectTransform.sizeDelta = new Vector2(size * 0.5f, size * 0.5f);
                        }
                        for (int i = 0; i < 2; i++)
                        {
                            var arm = UIKit.MakePanel(root, color, 2f, "Arm");
                            arm.raycastTarget = false;
                            arm.rectTransform.sizeDelta = new Vector2(size * 0.92f, size * 0.08f);
                            arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + i * 90f);
                        }
                        Disc(root, ghost ? color : Ruby, size * 0.14f);
                        break;
                    }
                    default:
                    {
                        // Vida: yuvarlak baş + yarık
                        Disc(root, color, size);
                        if (!ghost)
                        {
                            Disc(root, Color.Lerp(color, Color.white, 0.25f), size * 0.8f);
                            var slot = UIKit.MakePanel(root, dark, 2f, "Slot");
                            slot.raycastTarget = false;
                            slot.rectTransform.sizeDelta = new Vector2(size * 0.7f, size * 0.14f);
                            slot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                        }
                        break;
                    }
                }

                // Hayalet yuvanın kenarı hafifçe parlasın.
                if (ghost)
                {
                    var mark = UIKit.MakeImage(root, Sprites.Ring, new Color(1f, 1f, 1f, 0.12f), "Mark");
                    mark.raycastTarget = false;
                    mark.rectTransform.sizeDelta = new Vector2(size * 1.08f, size * 1.08f);
                }
                return root;
            }

            private static void Disc(RectTransform parent, Color color, float size)
            {
                var d = UIKit.MakeCircle(parent, color, "Disc");
                d.raycastTarget = false;
                d.rectTransform.sizeDelta = new Vector2(size, size);
                d.rectTransform.anchoredPosition = Vector2.zero;
            }

            public override void Down(Vector2 p)
            {
                if (_regulating)
                {
                    RegulateTap();
                    return;
                }
                _drag = null;
                for (int i = _parts.Count - 1; i >= 0; i--)
                {
                    var part = _parts[i];
                    if (part.Placed) continue;
                    float r = part.Size * part.Rect.localScale.x / 2f + 30f;
                    if (Vector2.Distance(p, part.Rect.anchoredPosition) <= r)
                    {
                        _drag = part;
                        break;
                    }
                }
                if (_drag == null) return;
                _grab = _drag.Rect.anchoredPosition - p;
                _drag.Rect.SetAsLastSibling();
                _drag.Rect.localScale = Vector3.one;
                Fx.BringToFront();
                Sfx.Play(Sfx.Kind.Click, 0.6f);
            }

            public override void Drag(Vector2 p, Vector2 delta)
            {
                if (_drag != null) _drag.Rect.anchoredPosition = p + _grab;
            }

            public override void Up(Vector2 p)
            {
                if (_regulating) return;
                var part = _drag;
                _drag = null;
                if (part == null) return;
                var pos = part.Rect.anchoredPosition;

                if (Vector2.Distance(pos, part.Target) < Mathf.Max(60f, part.Size * 0.35f))
                {
                    part.Placed = true;
                    part.Rect.anchoredPosition = part.Target;
                    int placed = _parts.FindAll(x => x.Placed).Count;
                    Progress = (float)placed / _parts.Count * 0.7f;
                    Fx.Burst(part.Target, Theme.GoldLight, 12, 300f, 10f, -500f, 0.5f, true);
                    Sfx.Play(Sfx.Kind.Tick, 1f, 0.8f + 0.15f * placed);
                    if (placed == _parts.Count) StartRegulation();
                    else Status = part.Name + " yerinde. Hata: " + _errors + "/" + (MaxErrors - 1);
                    return;
                }

                // Başka bir parçanın yuvasına bırakıldıysa hata.
                foreach (var other in _parts)
                {
                    if (other == part || other.Placed) continue;
                    if (Vector2.Distance(pos, other.Target) < Mathf.Max(60f, other.Size * 0.35f))
                    {
                        _errors++;
                        _flash = 0.35f;
                        Status = "Olmaz! " + part.Name + " oraya girmez. Hata: " + _errors + "/" + (MaxErrors - 1);
                        Wrong();
                        if (_errors >= MaxErrors) Done = true;
                        break;
                    }
                }
                part.Rect.anchoredPosition = part.Home;
                part.Rect.localScale = Vector3.one * TrayScale(part.Size);
            }

            // ---------------- Ayar aşaması ----------------

            private void StartRegulation()
            {
                _regulating = true;
                _partsTime = _now;
                _round = 0;
                _pause = 0.6f;
                Status = "Parçalar yerinde! Şimdi balansı ayarla.";
                Sfx.Play(Sfx.Kind.Ding, 0.7f);

                float y = 120f - 350f - 150f;
                var gauge = UIKit.MakePanel(_area, Theme.Well, 20f, "Gauge");
                gauge.raycastTarget = false;
                _gauge = gauge.rectTransform;
                UIKit.Place(_gauge, 780f, 90f, 0f, y);
                var zone = UIKit.MakePanel(_gauge, Theme.WithAlpha(Theme.Positive, 0.75f), 12f, "Zone");
                zone.raycastTarget = false;
                _zone = zone.rectTransform;
                var needle = UIKit.MakePanel(_gauge, Color.white, 4f, "Needle");
                needle.raycastTarget = false;
                _needleRect = needle.rectTransform;
                _needleRect.anchorMin = _needleRect.anchorMax = new Vector2(0f, 0.5f);
                _needleRect.sizeDelta = new Vector2(12f, 120f);
                UIKit.AddShadow(needle, new Color(0f, 0f, 0f, 0.5f), 3f);
                _beat = UIKit.MakeBold(_area, "", 30, Theme.TextSoft, TextAnchor.MiddleCenter);
                _beat.raycastTarget = false;
                UIKit.Place(_beat.rectTransform, 780f, 40f, 0f, y + 80f);
                NewZone();
                Fx.BringToFront();
            }

            private void NewZone()
            {
                float w = ZoneWidths[Mathf.Min(_round, ZoneWidths.Length - 1)];
                _zoneCenter = UnityEngine.Random.Range(w / 2f + 0.05f, 1f - w / 2f - 0.05f);
                _zone.anchorMin = new Vector2(_zoneCenter - w / 2f, 0f);
                _zone.anchorMax = new Vector2(_zoneCenter + w / 2f, 1f);
                _zone.offsetMin = new Vector2(0f, 8f);
                _zone.offsetMax = new Vector2(0f, -8f);
                _needleT = UnityEngine.Random.value * 2f;
                if (_beat != null) _beat.text = "Saat ritmi: " + (_round == 0 ? "çok hızlı, tik-tik-tik!" : _round == 1 ? "biraz yavaş…" : "neredeyse tamam!");
            }

            private void RegulateTap()
            {
                if (_pause > 0f || _round >= RegRounds) return;
                float w = ZoneWidths[Mathf.Min(_round, ZoneWidths.Length - 1)];
                float off = Mathf.Abs(_needle - _zoneCenter);
                float acc;
                string text;
                Color color;
                var at = new Vector2((_needle - 0.5f) * 780f, _gauge.anchoredPosition.y + 90f);
                if (off <= w * 0.2f) { acc = 1f; text = "Mükemmel!"; color = Theme.GoldLight; }
                else if (off <= w / 2f) { acc = 0.75f; text = "İyi!"; color = Theme.PositiveText; }
                else { acc = Mathf.Max(0f, 0.4f - (off - w / 2f) * 2f); text = "Kaçtı!"; color = Theme.NegativeText; }
                _regScore += acc;
                _lastTap = text;
                if (acc >= 0.75f)
                {
                    Fx.Burst(at, color, acc >= 1f ? 20 : 10, 380f, 12f, -600f, 0.6f);
                    Sfx.Play(acc >= 1f ? Sfx.Kind.Star : Sfx.Kind.Pop, 0.8f, 1f + 0.12f * _round);
                }
                else
                {
                    Sfx.Play(Sfx.Kind.Buzz, 0.6f);
                    Fx.Shake(Shaker, 10f);
                }
                _round++;
                Progress = 0.7f + 0.3f * _round / RegRounds;
                if (_round >= RegRounds)
                {
                    Done = true;
                    Status = "Tik tak… saat çalışıyor!";
                    Fx.Burst(new Vector2(0f, 120f), Theme.GoldLight, 30, 600f, 14f, -500f, 0.8f, true);
                    Sfx.Play(Sfx.Kind.Ding, 0.8f, 1.3f);
                    return;
                }
                _pause = 0.55f;
                Status = "Ayar " + _round + "/" + RegRounds + ": " + _lastTap;
            }

            public override void Tick(float dt, float time)
            {
                _now = Clock;
                if (_regulating && !Done)
                {
                    if (_pause > 0f)
                    {
                        _pause -= dt;
                        if (_pause <= 0f && _round > 0) NewZone();
                    }
                    else
                    {
                        _needleT += dt * NeedleSpeeds[Mathf.Min(_round, NeedleSpeeds.Length - 1)];
                        _needle = Mathf.PingPong(_needleT, 1f);
                    }
                    _needleRect.anchoredPosition = new Vector2(_needle * 780f, 0f);
                }
                bool running = Done && _errors < MaxErrors;
                foreach (var part in _parts)
                {
                    if (part.Placed && part.Spin != 0f)
                        part.Rect.localRotation = Quaternion.Euler(0f, 0f, part.Rect.localEulerAngles.z + part.Spin * dt);
                    else if (part.Placed && part.Name == "Balans") // balans ileri geri salınır (ayar ilerledikçe sakinleşir)
                        part.Rect.localRotation = Quaternion.Euler(0f, 0f,
                            Mathf.Sin(time * (_regulating ? 22f - 4f * _round : 12f)) * 35f);
                }
                if (_flash > 0f)
                {
                    _flash -= dt;
                    _plate.color = Color.Lerp(new Color(0.42f, 0.44f, 0.48f), Theme.Negative, Mathf.Clamp01(_flash / 0.35f));
                }
                else if (!running) _plate.color = new Color(0.42f, 0.44f, 0.48f);
            }

            public override double Score(float time)
            {
                if (_errors >= MaxErrors) return 0.2; // fazla hata: tamir tutmadı
                float partsTime = _partsTime >= 0f ? _partsTime : time;
                double parts = Math.Max(0.4, TimeScore(partsTime, 10f, 26f) - _errors * 0.12);
                double reg = _regScore / RegRounds;
                return Math.Max(0.4, parts * 0.65 + reg * 0.35);
            }

            /// <summary>Parçalar takıldıysa saat çalışır (ayar yarım kalsa da); takılmadıysa tamir tutmaz.</summary>
            public override double TimeoutScore() => _regulating ? Score(_partsTime) : base.TimeoutScore();

            public override string TutorialId => "repair_movement";

            /// <summary>Parçaları gölgelerine sürükle; sonra iğne yeşildeyken dokun.</summary>
            public override TutorialMove Guide(Tutorial t)
            {
                if (Done) return null;
                if (!_regulating)
                {
                    var part = _parts.Find(x => !x.Placed && x.Rect != null);
                    if (part == null) return TutorialMove.Wait;
                    var from = _drag == part ? part.Home : part.Rect.anchoredPosition;
                    return Move("part", () => TutorialMove.Drag("part", "Parçayı tut, makinedeki aynı şekilli gölgesine sürükle.", 1.1f))
                        .At(_area, from, part.Target);
                }
                if (_gauge == null) return TutorialMove.Wait;
                return Move("reg", () =>
                {
                    var m = TutorialMove.Tap("reg", "Balans ayarı: beyaz iğne YEŞİL bölgeye girince ekrana dokun!");
                    m.Real = true;
                    m.When = () => _pause <= 0f &&
                                   Mathf.Abs(_needle - _zoneCenter) < ZoneWidths[Mathf.Min(_round, ZoneWidths.Length - 1)] * 0.18f;
                    return m;
                }).At(_area, _gauge.anchoredPosition + new Vector2(0f, -70f));
            }
        }
    }
}
