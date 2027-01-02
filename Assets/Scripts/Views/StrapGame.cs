using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Kayış değiştirme oyunu (RepairMinigame penceresinde): pimin ucunu içeri itip eski kayışı sök ve at; kulp ölçüsüne
    /// uyan yeni kayışı doğru yöne tak, pimi itip oturt.
    /// </summary>
    internal sealed class StrapGame
    {
        private const float WatchWidth = 520f;

        public string Status = "";
        public float Progress;
        public bool Done;
        public MinigameFx Fx;
        /// <summary>Zorluk: süre puanı bu katla hesaplanır (1 = normal).</summary>
        public float Hardness = 1f;
        /// <summary>Yanlış hamlede sarsılan kart.</summary>
        public RectTransform Shaker;
        private RectTransform Area;
        private readonly Dictionary<string, TutorialMove> _moves = new Dictionary<string, TutorialMove>();

        /// <summary>Aynı adım için hep aynı hamle nesnesi (durum oyundan okunur; oyuncu ilerledikçe adım değişir).</summary>
        private TutorialMove Move(string key, Func<TutorialMove> make)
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

        /// <summary>Yanlış hamle: vızıltı ve sarsıntı (açıklaması durum satırında).</summary>
        private void Wrong()
        {
            Sfx.Play(Sfx.Kind.Buzz, 0.7f);
            Fx.Shake(Shaker, 16f);
        }

        /// <summary>Süre dolunca puan (bitmeyen iş ancak "idare eder" sayılır).</summary>
        public double TimeoutScore() => Math.Min(0.35, Progress * 0.6);

        /// <summary>tFast saniyede biterse 1; sonrasında yavaş yavaş düşer.</summary>
        private double TimeScore(float time, float fast, float slow)
        {
            time *= Hardness;
            if (time <= fast) return 1.0;
            return Math.Max(0.4, 1.0 - 0.6 * (time - fast) / Math.Max(1f, slow - fast));
        }

        private static RectTransform BigWatch(RectTransform area, WatchItem watch, int defects)
        {
            var w = WatchIcon.Create(area, watch.Model, WatchWidth, defects);
            UIKit.IgnoreLayout(w.gameObject);
            UIKit.Place(w, WatchWidth, WatchWidth * WatchIcon.Aspect);
            foreach (var g in w.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            return w;
        }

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

        public string Hint => "Pimin ucunu içeri iterek eski kayışı sök ve at. Kulp ölçüsüne uyan yeni kayışı tak " +
                                       "(tokalı üste), pimi içeri itip oturt.";
        public float TimeLimit => 45f;
        public float FastTime => 14f;
        public const float SlowTime = 36f;

        private float SlotY(bool top) => _cy + (top ? SlotOffset : -SlotOffset);

        /// <summary>Çizim birimindeki yatay yerin ekrandaki karşılığı.</summary>
        private static float ScreenX(float x) => (x - 200f) * U;

        /// <summary>Pimin yüksekliği: kulpların ucunda. offset: kayış yuvadan ne kadar dışarıda duruyor.</summary>
        private float PinY(bool top, float offset)
        {
            float d = (280f - _fit.PinY) * U + offset;
            return _cy + (top ? d : -d);
        }

        public void Build(RectTransform area, WatchItem watch)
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
                UnityEngine.Object.Destroy(_pins[i].Rect.gameObject);
                UnityEngine.Object.Destroy(_pins[i].Ring.gameObject);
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
            UIKit.Place(img.rectTransform, PieceW * widthScale * _fit.Scale, PieceH);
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

        public void Down(Vector2 p)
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

        public void Drag(Vector2 p, Vector2 delta)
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

        public void Up(Vector2 p)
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

        public void Tick(float dt, float time)
        {
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                var f = _flying[i];
                f.Age += dt;
                if (f.Rect == null || f.Age > 0.7f)
                {
                    if (f.Rect != null) UnityEngine.Object.Destroy(f.Rect.gameObject);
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

        public double Score(float time) => Math.Max(0.2, TimeScore(time, FastTime, SlowTime) - _errors * 0.12);

        public string TutorialId => "repair_strap";

        /// <summary>Pimi it → eski kayışı at (ikisi için) → ölçüsü uyan yeniyi yuvaya sürükle → pimi it (ikisi için).</summary>
        public TutorialMove Guide(Tutorial t)
        {
            if (Done) return null;
            if (!_phaseTwo)
            {
                var loose = _old.Find(o => o.Loose && !o.Placed && o.Rect != null);
                if (loose != null)
                {
                    var pos = loose.Rect.anchoredPosition;
                    if (_drag == loose) pos = loose.Home;
                    return Move("throw", () => TutorialMove.Drag("throw", "Eski kayışı dışarı at", 0.7f))
                        .At(Area, pos, pos + new Vector2(360f, loose.Top ? 130f : -130f));
                }
                var pin = _pins.Find(x => x.Owner != null && x.Owner.Old && !x.Owner.Loose && x.Side > 0f);
                return pin != null
                    ? PinMove(pin, "pin", "Halkayı içeri it")
                    : TutorialMove.Wait;
            }
            var seat = _pins.Find(x => x.Owner != null && !x.Owner.Old && x.Side > 0f);
            if (seat != null) return PinMove(seat, "seat", "Pimi içeri it");
            var piece = _new.Find(n => !n.Placed && !n.Loose && n.Mm == _lug && n.Rect != null &&
                                       !_new.Exists(o => o != n && (o.Loose || o.Placed) && o.Top == n.Top));
            if (piece == null) return TutorialMove.Wait;
            var from = _drag == piece ? piece.Home : piece.Rect.anchoredPosition;
            return Move("fit", () => TutorialMove.Drag("fit", _lug + " mm kayışı yerine sürükle", 1.1f))
                .At(Area, from, new Vector2(0f, SlotY(piece.Top)));
        }

        private TutorialMove PinMove(Pin pin, string key, string caption)
        {
            return Move(key, () => TutorialMove.Drag(key, caption, 0.55f))
                .At(Area, pin.Base, pin.Base + new Vector2(-pin.Side * 70f, 0f));
        }
    }
}
