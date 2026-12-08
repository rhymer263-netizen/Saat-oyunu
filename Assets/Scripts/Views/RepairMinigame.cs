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
    ///   Temizlik      : saatin üstündeki lekeleri parmağınla ovarak sil.
    ///   Pasta-Polisaj : çiziklerin üstünde ovala; ısı göstergesini yeşil bölgede tut (fazla hızlı = kasa ısınır).
    ///   Kayış         : eski kayışları sürükleyip at, yenilerini doğru yere (toka üste, delikli alta) tak.
    ///   Tamir         : açılan makineye çarkları, balansı ve vidayı doğru yuvalarına yerleştir.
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
        private Text _countText;
        private Text _starHint;
        private float _countdown = 3f;
        private int _shownCount = -1;
        private float _time;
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
            var hint = UIKit.MakeLabel(_card, _game.Hint, 28, Theme.TextSoft, TextAnchor.MiddleCenter);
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

            // Geri sayım: 3-2-1-BAŞLA!
            _countText = UIKit.MakeBold(_card, "", 220, Theme.GoldLight, TextAnchor.MiddleCenter);
            _countText.raycastTarget = false;
            UIKit.AddShadow(_countText, new Color(0f, 0f, 0f, 0.8f), 6f);
            UIKit.Place(_countText.rectTransform, 600f, 300f);
        }

        private void Update()
        {
            if (_finished || _game == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_countdown > 0f)
            {
                _countdown -= dt;
                int n = Mathf.CeilToInt(_countdown);
                if (n != _shownCount)
                {
                    _shownCount = n;
                    if (n > 0)
                    {
                        _countText.text = n.ToString();
                        Sfx.Play(Sfx.Kind.Click, 0.8f, 0.8f + 0.1f * (3 - n));
                    }
                    else
                    {
                        _countText.text = "";
                        _fx.Popup(Vector2.zero, "BAŞLA!", Theme.GoldLight, 110);
                        Sfx.Play(Sfx.Kind.Ding, 0.8f, 1.2f);
                    }
                }
                float frac = _countdown - Mathf.Floor(_countdown); // her saniyede büyükten küçüğe
                _countText.rectTransform.localScale = Vector3.one * (0.7f + 0.6f * frac);
                _countText.color = Theme.WithAlpha(Theme.GoldLight, Mathf.Clamp01(frac * 2f));
                _status.text = "Hazır ol…";
                return;
            }

            _time += dt;
            _game.Tick(dt, _time);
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
            if (!_finished && _countdown <= 0f && Local(e, out p)) _game.Down(p);
        }

        public void OnDrag(PointerEventData e)
        {
            Vector2 p;
            if (!_finished && _countdown <= 0f && Local(e, out p)) _game.Drag(p, e.delta / CanvasScale());
        }

        public void OnPointerUp(PointerEventData e)
        {
            Vector2 p;
            if (!_finished && _countdown <= 0f && Local(e, out p)) _game.Up(p);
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

            protected void Wrong(Vector2 at, string text)
            {
                Sfx.Play(Sfx.Kind.Buzz, 0.7f);
                Fx.Popup(at, text, Theme.NegativeText, 44);
                Fx.Shake(Shaker, 16f);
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
        //  Temizlik: lekeleri ovala
        // ------------------------------------------------------------------

        private sealed class CleanGame : MiniGame
        {
            private sealed class Spot
            {
                public Vector2 Pos;
                public float Radius;
                public float Dirt = 1f;
                public readonly List<Image> Images = new List<Image>();
            }

            private readonly List<Spot> _spots = new List<Spot>();
            private int _total;
            private float _now;
            private float _lastClear = -10f;
            private int _combo;
            private float _foam;
            private static readonly string[] Cheers = { "Temiz!", "Parladı!", "Tertemiz!", "Pırıl pırıl!" };

            public override string Hint => "Parmağını saatin üstünde gezdirerek lekeleri ovala, hepsini sil! Art arda silersen kombo!";
            public override float TimeLimit => 25f;
            public override float FastTime => 7f;

            public override void Tick(float dt, float time) => _now = time;

            public override void Build(RectTransform area, WatchItem watch)
            {
                BigWatch(area, watch, 0);
                var rng = new System.Random(watch.id * 31 + 7);
                int count = 7;
                for (int i = 0; i < count; i++)
                {
                    var s = new Spot();
                    float angle = (float)(rng.NextDouble() * Math.PI * 2);
                    float dist = (float)rng.NextDouble() * 240f;
                    s.Pos = new Vector2(Mathf.Cos(angle) * dist * 0.85f, Mathf.Sin(angle) * dist * 1.25f);
                    s.Radius = 46f + (float)rng.NextDouble() * 34f;
                    // Her leke birkaç üst üste binen yuvarlaktan oluşur (düzensiz görünsün).
                    for (int k = 0; k < 4; k++)
                    {
                        var off = new Vector2((float)(rng.NextDouble() - 0.5) * s.Radius, (float)(rng.NextDouble() - 0.5) * s.Radius);
                        float size = s.Radius * (0.9f + (float)rng.NextDouble() * 0.7f);
                        var col = k % 2 == 0 ? new Color(0.36f, 0.25f, 0.14f, 0.85f) : new Color(0.5f, 0.4f, 0.26f, 0.7f);
                        s.Images.Add(Blob(area, col, size, s.Pos + off));
                    }
                    _spots.Add(s);
                }
                _total = _spots.Count;
                Status = "Leke: " + _total;
            }

            public override void Drag(Vector2 p, Vector2 delta)
            {
                float stroke = delta.magnitude;
                int left = 0;
                bool scrubbing = false;
                foreach (var s in _spots)
                {
                    if (s.Dirt > 0f && Vector2.Distance(p, s.Pos) < s.Radius + 50f)
                    {
                        scrubbing = true;
                        s.Dirt -= stroke / (s.Radius * 7f);
                        if (s.Dirt < 0.06f)
                        {
                            s.Dirt = 0f;
                            Cleared(s);
                        }
                        foreach (var img in s.Images)
                        {
                            var c = img.color;
                            img.color = new Color(c.r, c.g, c.b, Mathf.Min(c.a, 0.85f * s.Dirt));
                        }
                    }
                    if (s.Dirt > 0f) left++;
                }
                if (scrubbing)
                {
                    // Köpük izi
                    _foam += stroke;
                    while (_foam > 22f)
                    {
                        _foam -= 22f;
                        Fx.Float(p, new Color(0.92f, 0.97f, 1f, 0.8f), 1, 26f, 70f, 0.9f, 26f);
                    }
                    Sfx.Play(Sfx.Kind.Scrub, 0.45f, UnityEngine.Random.Range(0.9f, 1.2f), 0.09f);
                }
                Progress = 1f - (float)left / _total;
                Status = left > 0 ? "Leke: " + left + (_combo > 1 ? "   ·   Kombo x" + _combo : "") : "Pırıl pırıl!";
                if (left == 0 && !Done)
                {
                    Done = true;
                    Fx.Burst(Vector2.zero, Color.white, 40, 700f, 16f, -400f, 0.9f);
                    Fx.Burst(Vector2.zero, Theme.GoldLight, 24, 500f, 12f, -400f, 0.9f);
                }
            }

            private void Cleared(Spot s)
            {
                _combo = _now - _lastClear < 1.6f ? _combo + 1 : 1;
                _lastClear = _now;
                Fx.Burst(s.Pos, Theme.GoldLight, 14, 380f, 14f, -600f);
                Fx.Burst(s.Pos, Color.white, 8, 260f, 10f, -300f);
                Fx.Popup(s.Pos + new Vector2(0f, 40f), _combo > 1 ? "Kombo x" + _combo + "!" : Cheers[_spots.IndexOf(s) % Cheers.Length],
                    _combo > 1 ? Theme.GoldLight : Theme.PositiveText, _combo > 1 ? 52 : 44);
                Sfx.Play(Sfx.Kind.Pop, 0.8f, 1f + 0.12f * Mathf.Min(_combo, 6));
                if (_combo > 2) _bonus = Mathf.Min(0.1f, _bonus + 0.03f);
            }

            private float _bonus; // kombo: hızlı temizliğe küçük ek puan

            public override double Score(float time) => Math.Min(1.0, TimeScore(time, 7f, 22f) + _bonus);
        }

        // ------------------------------------------------------------------
        //  Pasta-polisaj: çizikleri ovala, ısıyı yeşilde tut
        // ------------------------------------------------------------------

        private sealed class PolishGame : MiniGame
        {
            private const float SlowLimit = 0.22f;
            private const float HotLimit = 0.68f;

            private sealed class Scratch
            {
                public Vector2 A, B;
                public float Left = 1f;
                public Image Image;
            }

            private readonly List<Scratch> _scratches = new List<Scratch>();
            private Image _heatFill;
            private Image _glow;
            private float _stroke;     // bu karede ovalanan mesafe
            private float _speed;      // yumuşatılmış hız (px/sn)
            private float _heat;
            private float _burn;       // kırmızı bölgede geçen süre
            private float _sparkDist;
            private int _cleared;
            private RectTransform _gleam;
            private float _gleamT = -1f;

            public override string Hint => "Çiziklerin üstünde ovala. Isı yeşilde kalsın: fazla hızlı ovalarsan kasa yanar!";
            public override float TimeLimit => 30f;
            public override float FastTime => 9f;

            public override void Build(RectTransform area, WatchItem watch)
            {
                BigWatch(area, watch, 0);
                _glow = Blob(area, new Color(1f, 0.35f, 0.1f, 0f), 460f, Vector2.zero);

                // Bitince saatin üstünden geçen parıltı
                var gleam = UIKit.MakePanel(area, new Color(1f, 1f, 1f, 0f), 0f, "Gleam");
                gleam.raycastTarget = false;
                _gleam = gleam.rectTransform;
                UIKit.Place(_gleam, 90f, 900f, -600f, 0f);
                _gleam.localRotation = Quaternion.Euler(0f, 0f, -25f);

                var rng = new System.Random(watch.id * 17 + 3);
                for (int i = 0; i < 5; i++)
                {
                    var s = new Scratch();
                    var c = new Vector2((float)(rng.NextDouble() - 0.5) * 300f, (float)(rng.NextDouble() - 0.5) * 300f);
                    float ang = (float)(rng.NextDouble() * Math.PI);
                    float len = 110f + (float)rng.NextDouble() * 90f;
                    var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (len / 2f);
                    s.A = c - dir;
                    s.B = c + dir;
                    s.Image = UIKit.MakePanel(area, new Color(1f, 1f, 1f, 0.8f), 3f, "Scratch");
                    s.Image.raycastTarget = false;
                    UIKit.IgnoreLayout(s.Image.gameObject);
                    UIKit.Place(s.Image.rectTransform, len, 7f, c.x, c.y);
                    s.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                    _scratches.Add(s);
                }

                // Isı göstergesi (sağda, dikey): alt mavi, orta yeşil, üst kırmızı.
                var gauge = UIKit.MakePanel(area, Theme.Well, 18f, "Heat");
                gauge.raycastTarget = false;
                var g = gauge.rectTransform;
                g.anchorMin = g.anchorMax = new Vector2(1f, 0.5f);
                g.pivot = new Vector2(1f, 0.5f);
                g.sizeDelta = new Vector2(56f, 620f);
                g.anchoredPosition = new Vector2(-30f, 0f);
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

            public override void Drag(Vector2 p, Vector2 delta)
            {
                float d = delta.magnitude;
                _stroke += d;
                float eff = _heat < SlowLimit ? 0.35f : _heat > HotLimit ? 0.5f : 1f;
                bool onScratch = false;
                foreach (var s in _scratches)
                {
                    if (s.Left <= 0f || SegmentDistance(p, s.A, s.B) > 55f) continue;
                    onScratch = true;
                    s.Left -= d / 700f * eff;
                    if (s.Left < 0.05f)
                    {
                        s.Left = 0f;
                        _cleared++;
                        var mid = (s.A + s.B) / 2f;
                        Fx.Burst(mid, Color.white, 12, 360f, 10f, -300f, 0.5f, true);
                        Fx.Popup(mid + new Vector2(0f, 40f), _heat > HotLimit ? "Yanık iz kaldı…" : "Parladı!",
                            _heat > HotLimit ? Theme.Warning : Theme.PositiveText, 44);
                        Sfx.Play(Sfx.Kind.Ding, 0.6f, 1f + 0.1f * _cleared);
                    }
                    s.Image.color = new Color(1f, 1f, 1f, 0.8f * s.Left);
                }

                _sparkDist += d;
                if (_sparkDist > 30f)
                {
                    _sparkDist = 0f;
                    if (_heat > HotLimit)
                    {
                        Fx.Float(p, new Color(0.35f, 0.33f, 0.32f, 0.55f), 1, 60f, 160f, 1.1f, 20f);
                        Sfx.Play(Sfx.Kind.Sizzle, 0.6f, 1f, 0.25f);
                    }
                    else if (onScratch && _heat >= SlowLimit)
                    {
                        Fx.Sparks(p, -delta, 3);
                        Sfx.Play(Sfx.Kind.Scrub, 0.35f, 1.6f, 0.08f);
                    }
                    else if (onScratch) Sfx.Play(Sfx.Kind.Scrub, 0.25f, 1.1f, 0.12f);
                }
            }

            public override void Tick(float dt, float time)
            {
                float instant = dt > 0f ? _stroke / dt : 0f;
                _stroke = 0f;
                _speed = Mathf.Lerp(_speed, instant, 1f - Mathf.Exp(-6f * dt));
                _heat = Mathf.Clamp01(_speed / 2600f);
                if (_heat > HotLimit) _burn += dt;

                var n = _heatFill.rectTransform;
                n.anchoredPosition = new Vector2(0f, 8f + _heat * 604f);
                _glow.color = new Color(1f, 0.35f, 0.1f, Mathf.Clamp01((_heat - HotLimit) * 1.6f));

                int left = 0;
                foreach (var s in _scratches) if (s.Left > 0f) left++;
                Progress = 1f - (float)left / _scratches.Count;
                if (left == 0 && _gleamT < 0f)
                {
                    _gleamT = 0f; // önce parıltı geçsin, sonra bitsin
                    Sfx.Play(Sfx.Kind.Whoosh, 0.6f, 1.4f);
                }
                if (_gleamT >= 0f)
                {
                    _gleamT += dt;
                    float k = Mathf.Clamp01(_gleamT / 0.5f);
                    _gleam.anchoredPosition = new Vector2(Mathf.Lerp(-600f, 600f, k), 0f);
                    var gc = _gleam.GetComponent<Image>();
                    gc.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(k * Mathf.PI));
                    if (k >= 1f) Done = true;
                }
                Status = _heat > HotLimit ? "Çok hızlı! Kasa ısınıyor!"
                    : _heat < SlowLimit ? "Biraz daha hızlı ovala…"
                    : "Güzel, böyle devam! Çizik: " + left;
            }

            public override double Score(float time) => Math.Max(0.2, TimeScore(time - 0.5f, 9f, 26f) - _burn * 0.12);
        }

        // ------------------------------------------------------------------
        //  Kayış değişimi: eskileri at, yenileri doğru yere tak
        // ------------------------------------------------------------------

        private sealed class StrapGame : MiniGame
        {
            private sealed class Piece
            {
                public RectTransform Rect;
                public Vector2 Home;
                public Vector2 Target;
                public bool Old;
                public bool Top;
                public bool Placed;
            }

            private readonly List<Piece> _old = new List<Piece>();
            private readonly List<Piece> _new = new List<Piece>();
            private readonly List<Image> _slots = new List<Image>();
            private RectTransform _area;
            private Color _strapColor;
            private Piece _drag;
            private Vector2 _grab;
            private int _errors;
            private bool _phaseTwo;

            private sealed class Flying
            {
                public RectTransform Rect;
                public Vector2 Velocity;
                public float Spin, Age;
            }

            private readonly List<Flying> _flying = new List<Flying>();

            public override string Hint => "Eski kayışları sürükleyip at. Sonra yenilerini tak: tokalı parça üste, delikli parça alta.";
            public override float TimeLimit => 30f;
            public override float FastTime => 9f;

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
                // Yuvalar yanıp sönsün (ikinci aşamada nereye takılacağı belli olsun)
                if (_phaseTwo)
                {
                    float a = 0.35f + 0.35f * Mathf.Sin(time * 6f);
                    for (int i = 0; i < _slots.Count; i++)
                    {
                        bool filled = _new.Exists(n => n.Placed && (n.Top == (i == 0)));
                        _slots[i].color = filled ? new Color(1f, 1f, 1f, 0f) : new Color(1f, 0.85f, 0.4f, a);
                    }
                }
            }

            private const float StrapW = WatchWidth * 0.42f;
            private const float StrapH = WatchWidth * 0.48f;
            private static readonly float TopY = WatchWidth * WatchIcon.Aspect / 2f - StrapH / 2f;

            public override void Build(RectTransform area, WatchItem watch)
            {
                _area = area;
                _strapColor = Theme.Hex(watch.Model.Style.StrapColor);
                BigWatch(area, watch, 0);

                foreach (bool top in new[] { true, false })
                {
                    var pos = new Vector2(0f, top ? TopY : -TopY);
                    var slot = UIKit.MakeImage(area, Sprites.Outline, new Color(1f, 1f, 1f, 0f), "Slot");
                    slot.type = Image.Type.Sliced;
                    slot.raycastTarget = false;
                    UIKit.Place(slot.rectTransform, StrapW + 10f, StrapH + 10f, pos.x, pos.y);
                    _slots.Add(slot);

                    var old = MakeStrap(area, new Color(0.35f, 0.27f, 0.2f), top, true);
                    UIKit.Place(old, StrapW, StrapH, pos.x, pos.y);
                    _old.Add(new Piece { Rect = old, Home = pos, Old = true, Top = top });
                }
                Status = "Önce eski kayışları çıkar.";
            }

            private RectTransform MakeStrap(RectTransform area, Color color, bool top, bool old)
            {
                var img = UIKit.MakePanel(area, color, 22f, old ? "OldStrap" : "NewStrap");
                img.raycastTarget = false;
                UIKit.IgnoreLayout(img.gameObject);
                var rt = img.rectTransform;
                UIKit.AddShadow(img, new Color(0f, 0f, 0f, 0.4f), 5f);
                if (old)
                {
                    // Çatlaklar ve aşınma
                    for (int i = 0; i < 4; i++)
                    {
                        var crack = UIKit.MakePanel(rt, new Color(0.15f, 0.1f, 0.07f, 0.8f), 2f, "Crack");
                        crack.raycastTarget = false;
                        UIKit.Place(crack.rectTransform, StrapW * 0.6f, 5f, (i % 2 == 0 ? -10f : 14f), -80f + i * 50f);
                        crack.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 12f : -18f);
                    }
                }
                else if (top)
                {
                    // Toka
                    var buckle = UIKit.MakeImage(rt, Sprites.OutlineThick, Theme.Gold, "Buckle");
                    buckle.type = Image.Type.Sliced;
                    buckle.raycastTarget = false;
                    UIKit.Place(buckle.rectTransform, StrapW * 0.8f, 56f, 0f, StrapH / 2f - 40f);
                    var pin = UIKit.MakePanel(rt, Theme.GoldLight, 3f, "Pin");
                    pin.raycastTarget = false;
                    UIKit.Place(pin.rectTransform, 8f, 50f, 0f, StrapH / 2f - 40f);
                }
                else
                {
                    // Delikler
                    for (int i = 0; i < 4; i++)
                    {
                        var hole = UIKit.MakeCircle(rt, new Color(0f, 0f, 0f, 0.55f), "Hole");
                        hole.raycastTarget = false;
                        UIKit.Place(hole.rectTransform, 20f, 20f, 0f, -StrapH / 2f + 40f + i * 38f);
                    }
                }
                return rt;
            }

            private void StartPhaseTwo()
            {
                _phaseTwo = true;
                float trayY = -_area.rect.height / 2f + StrapH / 2f + 10f;
                Fx.Popup(new Vector2(0f, 60f), "Şimdi yenileri!", Theme.GoldLight, 50);
                Sfx.Play(Sfx.Kind.Pop, 0.7f, 0.9f);
                var pieces = new[] { false, true }; // solda delikli, sağda tokalı (ters sırada dursun)
                for (int i = 0; i < 2; i++)
                {
                    bool top = pieces[i];
                    var rt = MakeStrap(_area, _strapColor, top, false);
                    var home = new Vector2(i == 0 ? -380f : 380f, trayY);
                    UIKit.Place(rt, StrapW, StrapH, home.x, home.y);
                    rt.localScale = Vector3.one * 0.7f;
                    _new.Add(new Piece { Rect = rt, Home = home, Target = new Vector2(0f, top ? TopY : -TopY), Top = top });
                }
                foreach (var s in _slots) s.color = new Color(1f, 1f, 1f, 0.7f);
                Fx.BringToFront();
                Status = "Yeni kayışları yerlerine tak.";
            }

            private Piece Hit(List<Piece> list, Vector2 p)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var piece = list[i];
                    if (piece.Placed || piece.Rect == null) continue;
                    var pos = piece.Rect.anchoredPosition;
                    var half = new Vector2(StrapW, StrapH) * piece.Rect.localScale.x / 2f + new Vector2(20f, 20f);
                    if (Mathf.Abs(p.x - pos.x) <= half.x && Mathf.Abs(p.y - pos.y) <= half.y) return piece;
                }
                return null;
            }

            public override void Down(Vector2 p)
            {
                _drag = Hit(_phaseTwo ? _new : _old, p);
                if (_drag == null) return;
                Sfx.Play(Sfx.Kind.Click, 0.6f);
                _grab = _drag.Rect.anchoredPosition - p;
                _drag.Rect.SetAsLastSibling();
                Fx.BringToFront();
                _drag.Rect.localScale = Vector3.one;
            }

            public override void Drag(Vector2 p, Vector2 delta)
            {
                if (_drag != null) _drag.Rect.anchoredPosition = p + _grab;
            }

            public override void Up(Vector2 p)
            {
                var piece = _drag;
                _drag = null;
                if (piece == null) return;
                var pos = piece.Rect.anchoredPosition;

                if (piece.Old)
                {
                    if (Vector2.Distance(pos, piece.Home) > 260f)
                    {
                        piece.Placed = true;
                        var away = (pos - piece.Home).normalized;
                        _flying.Add(new Flying { Rect = piece.Rect, Velocity = away * 1500f + new Vector2(0f, 500f), Spin = away.x > 0 ? -540f : 540f });
                        Fx.Float(pos, new Color(0.45f, 0.36f, 0.27f, 0.6f), 6, 34f, 60f, 0.8f, 60f); // toz
                        Sfx.Play(Sfx.Kind.Whoosh, 0.8f);
                        piece.Rect = null;
                        int left = _old.FindAll(o => !o.Placed).Count;
                        Progress = (2 - left) * 0.25f;
                        if (left == 0) StartPhaseTwo();
                    }
                    else piece.Rect.anchoredPosition = piece.Home; // yeterince uzağa atılmadı
                    return;
                }

                // Yeni parça: doğru yuvaya yakınsa oturur; yanlış yuvaya bırakılırsa hata.
                var wrong = new Vector2(0f, -piece.Target.y);
                if (Vector2.Distance(pos, piece.Target) < 110f)
                {
                    piece.Placed = true;
                    piece.Rect.anchoredPosition = piece.Target;
                    int placed = _new.FindAll(n => n.Placed).Count;
                    Progress = 0.5f + placed * 0.25f;
                    Status = placed == 2 ? "Tık! Kayış yerinde." : "Tık! Bir parça kaldı.";
                    var pinY = piece.Target.y + (piece.Top ? -StrapH / 2f : StrapH / 2f); // yay pimi kasaya oturur
                    Fx.Burst(new Vector2(0f, pinY), Theme.GoldLight, 14, 340f, 12f, -600f, 0.5f);
                    Fx.Popup(piece.Target, "Tık!", Theme.PositiveText, 56);
                    Sfx.Play(Sfx.Kind.Tick, 1f);
                    Sfx.Play(Sfx.Kind.Pop, 0.6f, 1.2f);
                    if (placed == 2)
                    {
                        Done = true;
                        Sfx.Play(Sfx.Kind.Ding, 0.6f, 1.25f);
                    }
                }
                else
                {
                    if (Vector2.Distance(pos, wrong) < 110f)
                    {
                        _errors++;
                        Status = piece.Top ? "Tokalı parça üste takılır!" : "Delikli parça alta takılır!";
                        Wrong(wrong, "Ters!");
                    }
                    piece.Rect.anchoredPosition = piece.Home;
                    piece.Rect.localScale = Vector3.one * 0.7f;
                }
            }

            public override double Score(float time) => Math.Max(0.2, TimeScore(time, 9f, 26f) - _errors * 0.15);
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
                    Fx.Popup(part.Target + new Vector2(0f, part.Size * 0.4f), "Oturdu!", Theme.PositiveText, 40);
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
                        Wrong(other.Target, "Olmaz!");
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
                Fx.Popup(new Vector2(0f, 120f), "AYAR ZAMANI!", Theme.GoldLight, 64);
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
                Fx.Popup(at, text, color, 50);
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
                Status = "Ayar " + _round + "/" + RegRounds + " tamam.";
            }

            public override void Tick(float dt, float time)
            {
                _now = time;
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
        }
    }
}
