using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Dükkân temizliği mini oyunu, iki aşama:
    ///   1) Tezgâh: camın altında vitrindeki saatlerin duruyor; camdaki tozu, parmak izlerini ve çay lekelerini bezle sil.
    ///   2) Yer: süpürgeyle tozu ve çöpleri faraşa süpür.
    /// Puan (0-1) iki aşamanın ortalamasıdır; sonucu ShopGame.Clean uygular.
    /// </summary>
    public sealed class CleaningMinigame : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float WipeTime = 11f;
        private const float SweepTime = 24f;
        private const float Countdown = 0f; // geri sayım yok: aşama hemen başlar

        // Tezgâh tahtası (counter çizimi) 1000 x 720, zemin tahtası 1000 x 1100
        private static readonly Vector2 CounterBoard = new Vector2(1000f, 720f);
        private static readonly Vector2 FloorBoard = new Vector2(1000f, 1100f);
        private const float ClothRadius = 100f;
        private const float BroomRadius = 120f;

        private sealed class Spot
        {
            public Image Image;
            public Vector2 Pos;
            public float Hp = 1f;
            public float Alpha;
            public float Weight;
            public float Toughness; // 1 = toz, büyük = inatçı leke
        }

        private sealed class Trash
        {
            public RectTransform Rect;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Spin;
            public float Weight;
            public bool Collected;
            public float CollectT;
        }

        private IList<WatchItem> _watches;
        private int _dirt;
        private Func<double, ActionResult> _apply;
        private Action _closed;

        private GameObject _root;
        private RectTransform _area;
        private RectTransform _board;
        private Text _title;
        private Text _hint;
        private Text _status;
        private Image _timeFill;
        private Image _progressFill;
        private Text _skipLabel;
        private MinigameFx _fx;

        private int _phase; // 0: tezgâh, 1: yer, 2: bitti
        private float _time;
        private float _countdown;
        private bool _finished;
        private double _wipeScore;

        private readonly List<Spot> _spots = new List<Spot>();
        private float _spotTotal;
        private RectTransform _cloth;

        private readonly List<Trash> _trash = new List<Trash>();
        private float _trashTotal;
        private RectTransform _broom;
        private RectTransform _pan;
        private float _broomTilt;

        private bool _down;
        private Vector2 _last;

        private System.Random _rnd;

        public static void Open(Transform layer, int dirt, IList<WatchItem> watches, Func<double, ActionResult> apply, Action closed)
        {
            var root = UIKit.MakeRect("CleaningGame", layer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 0.84f), "Dim");
            dim.raycastTarget = true;
            UIKit.Stretch(dim.rectTransform);

            var card = UIKit.MakePanel(root, Theme.Brass, 44f, "Card");
            card.raycastTarget = true;
            UIKit.Stretch(card.rectTransform, 20f, 20f, 80f, 80f);
            var inner = UIKit.MakePanel(card.transform, Theme.Panel, 38f, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);

            var title = UIKit.MakeLabel(inner.transform, "", 50, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(title);
            UIKit.PlaceTop(title.rectTransform, 0f, 26f, 960f, 62f);
            var hint = UIKit.MakeLabel(inner.transform, "", 28, Theme.TextSoft, TextAnchor.MiddleCenter);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(hint.rectTransform, 0f, 92f, 960f, 76f);

            var bar = UIKit.MakePanel(inner.transform, Theme.Well, 14f, "TimeBar");
            UIKit.PlaceTop(bar.rectTransform, 30f, 180f, 880f, 26f);
            var fill = UIKit.MakePanel(bar.transform, Theme.Gold, 13f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var clock = UIKit.MakeIcon(inner.transform, "clock", 40f, Theme.Gold);
            UIKit.PlaceTop(clock.rectTransform, -440f, 173f, 40f, 40f);

            var areaImg = UIKit.MakeImage(inner.transform, null, new Color(0f, 0f, 0f, 0.001f), "Area");
            areaImg.raycastTarget = true;
            UIKit.Stretch(areaImg.rectTransform, 16f, 16f, 224f, 196f);
            areaImg.gameObject.AddComponent<RectMask2D>();

            var pbar = UIKit.MakePanel(inner.transform, Theme.Well, 14f, "ProgressBar");
            UIKit.PlaceBottom(pbar.rectTransform, 0f, 160f, 900f, 22f);
            var pfill = UIKit.MakePanel(pbar.transform, Theme.Positive, 11f, "Fill");
            pfill.rectTransform.anchorMin = Vector2.zero;
            pfill.rectTransform.anchorMax = new Vector2(0f, 1f);
            pfill.rectTransform.offsetMin = pfill.rectTransform.offsetMax = Vector2.zero;

            var status = UIKit.MakeBold(inner.transform, "", 30, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(status.rectTransform, 0f, 106f, 940f, 44f);

            var mg = areaImg.gameObject.AddComponent<CleaningMinigame>();
            mg._root = root.gameObject;
            mg._area = areaImg.rectTransform;
            mg._dirt = Mathf.Clamp(dirt, 10, 100);
            mg._watches = watches;
            mg._apply = apply;
            mg._closed = closed;
            mg._title = title;
            mg._hint = hint;
            mg._status = status;
            mg._timeFill = fill;
            mg._progressFill = pfill;
            mg._rnd = new System.Random(Environment.TickCount);

            var skip = UIKit.MakeButton(inner.transform, "Geç", ButtonStyle.Dark, mg.Skip, "arrowup", 80f, 30);
            UIKit.PlaceBottom((RectTransform)skip.transform, 0f, 16f, 340f, 80f);
            mg._skipLabel = skip.GetComponentInChildren<Text>();

            SlideIn.Play(card.rectTransform, new Vector2(0f, -40f), 0.22f);
            mg.StartWipe();
            Tutorial.Run("clean", new Guide(mg), mg);
        }

        private float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

        // ------------------------------------------------------------------
        //  Tahta: oyun alanına sığacak şekilde ölçeklenen sabit boyutlu çizim alanı

        private RectTransform MakeBoard(Vector2 size)
        {
            if (_board != null) Destroy(_board.gameObject);
            _board = UIKit.MakeRect("Board", _area);
            _board.anchorMin = _board.anchorMax = new Vector2(0.5f, 0.5f);
            _board.pivot = new Vector2(0.5f, 0.5f);
            _board.sizeDelta = size;
            _board.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            var area = _area.rect.size;
            if (area.x < 100f || area.y < 100f) area = new Vector2(1000f, 1300f);
            float scale = Mathf.Min(area.x / size.x, area.y / size.y);
            _board.localScale = Vector3.one * scale;
            if (_fx != null) Destroy(_fx.gameObject);
            return _board;
        }

        private Image BoardImage(string path, Vector2 center, Vector2 size, string name)
        {
            var img = UIKit.MakeArt(_board, path, name);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = center;
            return img;
        }

        // ------------------------------------------------------------------
        //  1. aşama: tezgâh

        private void StartWipe()
        {
            _phase = 0;
            _time = 0f;
            _countdown = Countdown;
            _title.text = "1/2  ·  Tezgâhı Sil";
            _hint.text = "Bezi camın üstünde gezdir: tozu, parmak izlerini ve çay lekelerini sil. Saatlerin pırıl pırıl görünsün!";
            _skipLabel.text = "Geç";
            MakeBoard(CounterBoard);
            BoardImage("Minigame/clean_counter", Vector2.zero, CounterBoard, "Counter");

            // Camın altında vitrindeki saatler (en fazla 8, kadife yuvalarda)
            int n = 0;
            if (_watches != null)
                foreach (var w in _watches)
                {
                    if (w == null || w.Model == null) continue;
                    int col = n % 4, row = n / 4;
                    float cx = 170f + col * 220f - 500f;
                    float cy = 360f - (220f + row * 290f);
                    const float width = 150f;
                    var icon = WatchIcon.Create(_board, w.Model, width, w.defects);
                    icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
                    icon.pivot = new Vector2(0.5f, 0.5f);
                    icon.sizeDelta = new Vector2(width, width * WatchIcon.Aspect);
                    icon.anchoredPosition = new Vector2(cx, cy + 10f);
                    icon.localRotation = Quaternion.Euler(0f, 0f, n % 2 == 0 ? -5f : 5f);
                    foreach (var g in icon.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    if (++n >= 8) break;
                }
            BoardImage("Minigame/clean_glass", Vector2.zero, CounterBoard, "Glass");

            // Toz tabakası: camın üstünde yumuşak lekelerden ızgara
            _spots.Clear();
            _spotTotal = 0f;
            float dustAlpha = Mathf.Lerp(0.28f, 0.6f, _dirt / 100f);
            for (float y = 62f + 37f; y < 658f; y += 74f)
                for (float x = 62f + 37f; x < 938f; x += 74f)
                {
                    var pos = new Vector2(x - 500f + R(-10f, 10f), 360f - y + R(-10f, 10f));
                    var img = BoardImage("UI/glow", pos, Vector2.one * R(140f, 180f), "Dust");
                    var a = dustAlpha * R(0.7f, 1.1f);
                    img.color = new Color(0.62f, 0.56f, 0.46f, a);
                    AddSpot(img, pos, a, 1f, 1f);
                }
            int smudges = 3 + _dirt / 14;
            for (int i = 0; i < smudges; i++)
            {
                bool ring = i % 3 == 2;
                var pos = new Vector2(R(-400f, 400f), R(-260f, 260f));
                var img = BoardImage(ring ? "Minigame/smudge_ring" : "Minigame/smudge_finger", pos,
                    ring ? new Vector2(170f, 170f) : new Vector2(110f, 125f), ring ? "Ring" : "Finger");
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, R(0f, 360f));
                img.color = new Color(1f, 1f, 1f, 0.95f);
                AddSpot(img, pos, 0.95f, 5f, ring ? 3.2f : 2.2f);
            }

            var cloth = BoardImage("Minigame/cloth", new Vector2(360f, -250f), new Vector2(230f, 210f), "Cloth");
            _cloth = cloth.rectTransform;
            _fx = MinigameFx.Create(_board);
        }

        private void AddSpot(Image img, Vector2 pos, float alpha, float weight, float toughness)
        {
            _spots.Add(new Spot { Image = img, Pos = pos, Alpha = alpha, Weight = weight, Toughness = toughness });
            _spotTotal += weight;
        }

        private float WipeProgress
        {
            get
            {
                float done = 0f;
                foreach (var s in _spots) done += s.Weight * (1f - s.Hp);
                return _spotTotal > 0f ? done / _spotTotal : 1f;
            }
        }

        private void Wipe(Vector2 p, float moved)
        {
            _cloth.anchoredPosition = p;
            _cloth.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 18f) * 8f);
            if (moved <= 0f) return;
            bool any = false;
            foreach (var s in _spots)
            {
                if (s.Hp <= 0f) continue;
                float d = (s.Pos - p).magnitude;
                if (d > ClothRadius + 40f) continue;
                float k = 1f - Mathf.Clamp01(d / (ClothRadius + 40f));
                s.Hp -= moved * 0.0065f * k / s.Toughness;
                any = true;
                if (s.Hp <= 0.02f)
                {
                    s.Hp = 0f;
                    s.Image.enabled = false;
                    if (s.Toughness > 1.5f)
                    {
                        _fx.Float(s.Pos, Theme.GoldLight, 10, 16f);
                        Sfx.Play(Sfx.Kind.Pop, 0.5f, R(1.2f, 1.5f));
                    }
                }
                else s.Image.color = Theme.WithAlpha(s.Image.color, s.Alpha * s.Hp);
            }
            if (any) Sfx.Play(Sfx.Kind.Scrub, 0.4f, R(1.1f, 1.4f), 0.09f);
        }

        // ------------------------------------------------------------------
        //  2. aşama: yer

        private void StartSweep()
        {
            _phase = 1;
            _time = 0f;
            _countdown = Countdown;
            _title.text = "2/2  ·  Yerleri Süpür";
            _hint.text = "Süpürgeyle tozu ve çöpleri aşağıdaki mavi faraşa süpür!";
            _skipLabel.text = "Bitir";
            _spots.Clear();
            MakeBoard(FloorBoard);
            BoardImage("Minigame/clean_floor", Vector2.zero, FloorBoard, "Floor");

            var pan = BoardImage("Minigame/dustpan", new Vector2(0f, -375f), new Vector2(420f, 341f), "Dustpan");
            _pan = pan.rectTransform;
            var arrow = UIKit.MakeIcon(_board, "arrowdown", 70f, Theme.GoldLight);
            arrow.raycastTarget = false;
            arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.anchoredPosition = new Vector2(0f, -165f);
            Pulse.Attach(arrow, 0.15f, 0.8f);

            _trash.Clear();
            _trashTotal = 0f;
            int dust = 3 + _dirt / 22, junk = 4 + _dirt / 12;
            string[] kinds = { "paper", "receipt", "leaf", "wrapper", "crumbs" };
            Vector2[] sizes = { new Vector2(88f, 80f), new Vector2(80f, 96f), new Vector2(104f, 80f), new Vector2(108f, 72f), new Vector2(110f, 72f) };
            for (int i = 0; i < dust + junk; i++)
            {
                bool isDust = i < dust;
                int k = _rnd.Next(kinds.Length);
                var pos = new Vector2(R(-370f, 370f), R(-110f, 380f));
                var img = BoardImage(isDust ? "Minigame/dust" : "Minigame/trash_" + kinds[k], pos,
                    isDust ? new Vector2(160f, 113f) * R(0.8f, 1.15f) : sizes[k], isDust ? "DustPile" : "Trash");
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, isDust ? 0f : R(0f, 360f));
                var t = new Trash { Rect = img.rectTransform, Pos = pos, Weight = isDust ? 2f : 1f };
                _trash.Add(t);
                _trashTotal += t.Weight;
            }
            _pan.SetAsLastSibling();

            var broom = BoardImage("Minigame/broom", new Vector2(300f, -100f), new Vector2(170f, 363f), "Broom");
            _broom = broom.rectTransform;
            _broom.pivot = new Vector2(0.5f, 0.04f);
            _fx = MinigameFx.Create(_board);
        }

        private float SweepProgress
        {
            get
            {
                float done = 0f;
                foreach (var t in _trash) if (t.Collected) done += t.Weight;
                return _trashTotal > 0f ? done / _trashTotal : 1f;
            }
        }

        private void Sweep(Vector2 p, Vector2 delta, float dt)
        {
            _broom.anchoredPosition = p;
            _broomTilt = Mathf.Lerp(_broomTilt, Mathf.Clamp(-delta.x * 0.9f, -28f, 28f), 0.35f);
            _broom.localRotation = Quaternion.Euler(0f, 0f, _broomTilt);
            if (delta.sqrMagnitude < 0.5f) return;
            var head = p + new Vector2(0f, 30f);
            bool any = false;
            foreach (var t in _trash)
            {
                if (t.Collected) continue;
                var off = t.Pos - head;
                if (Mathf.Abs(off.x) > BroomRadius + 30f || Mathf.Abs(off.y) > BroomRadius * 0.75f + 20f) continue;
                // Süpürge geçtiği yöne iter; toz biraz daha zor kayar
                float push = t.Weight > 1.5f ? 0.8f : 1.05f;
                t.Vel = Vector2.Lerp(t.Vel, delta / Mathf.Max(0.016f, dt) * push, 0.6f);
                t.Spin = R(-200f, 200f);
                any = true;
                if (t.Weight > 1.5f && _rnd.NextDouble() < 0.3) _fx.Float(t.Pos, new Color(0.7f, 0.64f, 0.55f, 0.8f), 3, 10f, 40f, 0.5f);
            }
            if (any) Sfx.Play(Sfx.Kind.Scrub, 0.35f, R(0.7f, 0.9f), 0.1f);
        }

        // Faraşın ağzı ve çevresi: bu yakınlığa gelen çöp ağza doğru kayar, kenarda takılıp kalmaz.
        private const float MouthHalf = 185f;
        private const float PullRange = 330f;

        private Vector2 Mouth => _pan.anchoredPosition + new Vector2(0f, 125f);

        private void TickTrash(float dt)
        {
            var mouth = Mouth;
            foreach (var t in _trash)
            {
                if (t.Collected)
                {
                    if (t.CollectT < 1f)
                    {
                        t.CollectT += dt * 3f;
                        t.Pos = Vector2.Lerp(t.Pos, _pan.anchoredPosition + new Vector2(0f, 20f), 0.25f);
                        t.Rect.anchoredPosition = t.Pos;
                        t.Rect.localScale = Vector3.one * Mathf.Max(0f, 1f - t.CollectT);
                        if (t.CollectT >= 1f) t.Rect.gameObject.SetActive(false);
                    }
                    continue;
                }
                var toMouth = mouth - t.Pos;
                if (toMouth.magnitude < PullRange) t.Vel += toMouth.normalized * 620f * dt;
                if (t.Vel.sqrMagnitude > 1f)
                {
                    t.Pos += t.Vel * dt;
                    t.Vel *= Mathf.Exp(-5.5f * dt);
                    t.Rect.localRotation *= Quaternion.Euler(0f, 0f, t.Spin * dt);
                    t.Spin *= Mathf.Exp(-4f * dt);
                }
                // Süpürgenin arkasına geçebileceği kadar içeride tut: kenara ve faraşın yanına sıkışan çöp alınamıyordu.
                t.Pos.x = Mathf.Clamp(t.Pos.x, -400f, 400f);
                t.Pos.y = Mathf.Clamp(t.Pos.y, mouth.y - 30f, 410f);
                t.Rect.anchoredPosition = t.Pos;
                // Faraşın ağzına girdi mi?
                if (Mathf.Abs(t.Pos.x - mouth.x) < MouthHalf && t.Pos.y < mouth.y + 45f)
                {
                    t.Collected = true;
                    t.CollectT = 0f;
                    _fx.Float(t.Pos, Theme.GoldLight, 8, 14f);
                    Sfx.Play(Sfx.Kind.Ding, 0.45f, R(1.2f, 1.6f));
                }
            }
        }

        // ------------------------------------------------------------------

        private void Update()
        {
            if (_finished) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_phase == 1) TickTrash(dt);
            if (_countdown > 0f)
            {
                _countdown -= dt; // aşama geçişi (sonuç durum satırında yazar)
                return;
            }
            if (!Tutorial.HoldsClock) _time += dt; // öğretici gösterirken süre işlemez
            float limit = _phase == 0 ? WipeTime : SweepTime;
            float left = Mathf.Clamp01(1f - _time / limit);
            _timeFill.rectTransform.anchorMax = new Vector2(left, 1f);
            _timeFill.color = left > 0.3f ? Theme.Gold : Theme.Negative;
            float progress = _phase == 0 ? WipeProgress : SweepProgress;
            _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            _status.text = (_phase == 0 ? "Cam: %" : "Faraşta: %") + Mathf.RoundToInt(progress * 100f);
            if (progress >= 0.985f || _time >= limit) NextPhase();
        }

        private void Skip()
        {
            if (_finished) return;
            NextPhase();
        }

        private void NextPhase()
        {
            if (_phase == 0)
            {
                _wipeScore = WipeProgress;
                _status.text = _wipeScore >= 0.9 ? "Cam pırıl pırıl!" : "Tezgâh: %" + Mathf.RoundToInt((float)_wipeScore * 100f);
                Sfx.Play(Sfx.Kind.Star, 0.7f, 1f);
                _down = false;
                StartCoroutine(After(0.9f, StartSweep));
                _phase = 2; // geçiş sırasında dokunma yok
                _countdown = 99f;
                return;
            }
            if (_phase == 1) Finish();
        }

        private System.Collections.IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }

        // ------------------------------------------------------------------
        //  Dokunma

        private bool Local(PointerEventData e, out Vector2 p)
        {
            p = Vector2.zero;
            if (_board == null) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_board, e.position, e.pressEventCamera, out p);
        }

        public void OnPointerDown(PointerEventData e)
        {
            Vector2 p;
            if (!Local(e, out p)) return;
            Tutorial.Press(e);
            _down = true;
            _last = p;
            if (_phase == 0 && _cloth != null) Wipe(p, 0f);
            if (_phase == 1 && _broom != null) Sweep(p, Vector2.zero, 0.016f);
        }

        public void OnDrag(PointerEventData e)
        {
            Vector2 p;
            if (_finished || !_down || !Local(e, out p)) return;
            Tutorial.Drag(e);
            var delta = p - _last;
            _last = p;
            bool playing = _countdown <= 0f;
            float dt = Mathf.Max(0.008f, Time.unscaledDeltaTime);
            if (_phase == 0 && _cloth != null) Wipe(p, playing ? delta.magnitude : 0f);
            else if (_phase == 1 && _broom != null) Sweep(p, playing ? delta : Vector2.zero, dt);
        }

        public void OnPointerUp(PointerEventData e)
        {
            _down = false;
            Tutorial.Release(e);
        }

        // ------------------------------------------------------------------
        //  Öğretici: önce el bir lekeyi siler ve bir çöpü faraşa süpürür, sonra oyuncu yapar

        private sealed class Guide : ITutorialGuide
        {
            private readonly CleaningMinigame _g;
            private TutorialMove _wipe;
            private TutorialMove _sweep;
            private Spot _spot;
            private Trash _target;
            private float _base;
            private int _collected;

            public Guide(CleaningMinigame g)
            {
                _g = g;
            }

            public TutorialMove Next(Tutorial t)
            {
                if (_g._finished) return null;
                if (_g._phase == 0)
                {
                    if (t.Learned("wipe") || _g._board == null) return TutorialMove.Wait;
                    if (_spot == null || _spot.Hp < 0.15f) _spot = Dirtiest();
                    if (_spot == null) return TutorialMove.Wait;
                    if (_wipe == null)
                    {
                        _wipe = TutorialMove.Scrub("wipe", "Lekeyi ovala", 1.6f);
                        _wipe.Begin = () => _base = _g.WipeProgress;
                        _wipe.Done = () => _g.WipeProgress >= _base + 0.04f;
                    }
                    var c = Clamp(_spot.Pos, 380f, 260f);
                    return _wipe.At(_g._board, c + new Vector2(-120f, -18f), c + new Vector2(120f, 18f));
                }
                if (_g._phase == 1)
                {
                    if (t.Learned("sweep")) return null;
                    if (_g._board == null || _g._pan == null) return TutorialMove.Wait;
                    if (_target == null || _target.Collected) _target = NearestTrash();
                    if (_target == null) return null;
                    if (_sweep == null)
                    {
                        _sweep = TutorialMove.Drag("sweep", "Çöpü faraşa it", 1f);
                        _sweep.Begin = () => _collected = Collected;
                        _sweep.Done = () => Collected > _collected;
                    }
                    var mouth = _g.Mouth;
                    var d = (mouth - _target.Pos).normalized;
                    var head = new Vector2(0f, 30f); // süpürgenin fırçası tutulan noktanın biraz üstünde
                    var from = _target.Pos - d * 70f - head;
                    var to = mouth - d * 50f - head;
                    _sweep.Duration = Mathf.Clamp((to - from).magnitude / 650f, 0.7f, 1.4f);
                    return _sweep.At(_g._board, from, to);
                }
                return TutorialMove.Wait;
            }

            private int Collected
            {
                get
                {
                    int n = 0;
                    foreach (var tr in _g._trash) if (tr.Collected) n++;
                    return n;
                }
            }

            /// <summary>Gösterilecek leke: önce parmak izi / çay halkası, yoksa en kalın toz.</summary>
            private Spot Dirtiest()
            {
                Spot best = null;
                float score = 0f;
                foreach (var s in _g._spots)
                {
                    if (s.Hp < 0.3f) continue;
                    float v = s.Hp * s.Weight * (s.Toughness > 1.5f ? 3f : 1f) - Mathf.Abs(s.Pos.x) * 0.002f;
                    if (best == null || v > score)
                    {
                        best = s;
                        score = v;
                    }
                }
                return best;
            }

            /// <summary>Faraşa en yakın çöp (gösterim en kısa yoldan, kesin girsin).</summary>
            private Trash NearestTrash()
            {
                var mouth = _g.Mouth;
                Trash best = null;
                float dist = 0f;
                foreach (var tr in _g._trash)
                {
                    if (tr.Collected) continue;
                    float d = (tr.Pos - mouth).sqrMagnitude;
                    if (best == null || d < dist)
                    {
                        best = tr;
                        dist = d;
                    }
                }
                return best;
            }

            private static Vector2 Clamp(Vector2 p, float x, float y)
            {
                return new Vector2(Mathf.Clamp(p.x, -x, x), Mathf.Clamp(p.y, -y, y));
            }
        }

        // ------------------------------------------------------------------

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            double sweep = SweepProgress;
            double score = (_wipeScore + sweep) / 2.0;
            var result = _apply != null ? _apply(score) : ActionResult.Success();
            if (score >= 0.9) _fx.Confetti(70);
            _title.text = score >= 0.9 ? "Pırıl pırıl!" : score >= 0.6 ? "Temizlendi" : "Biraz kir kaldı";
            _status.text = "Tezgâh %" + Mathf.RoundToInt((float)_wipeScore * 100f) + "  ·  Yer %" + Mathf.RoundToInt((float)sweep * 100f);
            Sfx.Play(score >= 0.9 ? Sfx.Kind.Fanfare : Sfx.Kind.Ding, 0.8f, 1f);
            StartCoroutine(After(1.5f, Close));
        }

        private void Close()
        {
            Destroy(_root);
            _closed?.Invoke();
        }
    }
}
