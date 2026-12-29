using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bakım atölyesinin mini oyunları (tam ekran pencere):
    ///   Temizlik      : fırçayla tozu al, lekelere sprey sık, bezle sil (Core/Mini/MiniClean).
    ///   Pasta-Polisaj : çiziği dönen keçe çarka getirip parlat (Core/Mini/MiniPolish).
    ///   Tamir         : arızaya göre dört ayrı oyun (Core/Faults): çark (MiniRepair), zemberek (MiniSpring), pil
    ///                   (MiniBattery), devre (MiniCircuit).
    ///   Kayış         : eski kayışı sök, ölçüsü uyan yenisini tak (StrapGame).
    /// Geri sayım ve uçan yazı yok; süre ilk dokunuşta başlar, yönlendirme alttaki durum satırındadır.
    /// Puan (0-1) hız ve hatalara göre hesaplanır; sonucu oyun çekirdeği (ShopGame.Repair) uygular.
    /// </summary>
    public sealed class RepairMinigame : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private WatchDefect _defect;
        private Func<double, ActionResult> _apply;
        private Action _closed;
        private MinigameFrame _frame;
        private MinigameFx _fx;

        private MiniStage _stage;  // temizlik, polisaj, tamir
        private StrapGame _strap;  // kayış
        private float _time, _anim; // kayış oyununun süresi (öğretici sürerken durur) ve animasyon zamanı
        private bool _touched;
        private float _hardness = 1f;
        private bool _finished;
        private bool _applied;
        private bool _quitScores;
        private Rival _rival;      // kupada karşındaki usta (yoksa null)
        private double _rivalScore;
        private bool _final;

        /// <summary>Mini oyunu açar. apply(puan) bakımı uygular; closed pencere kapanınca çağrılır.</summary>
        public static void Open(Transform layer, WatchItem watch, WatchDefect defect, Func<double, ActionResult> apply,
            Action closed)
        {
            Open(layer, watch, defect, apply, closed, 1f, null, false);
        }

        /// <summary>
        /// Zorluk ayarlı mini oyun. hardness &gt; 1: 3 yıldız için daha hızlı olmak gerekir (usta sınavı);
        /// &lt; 1: daha rahat (altın tornavida). title: başlığın önüne eklenir (ör. "Sınav"). quitScores: vazgeçince
        /// de apply(0) çağrılır.
        /// </summary>
        public static void Open(Transform layer, WatchItem watch, WatchDefect defect, Func<double, ActionResult> apply,
            Action closed, float hardness, string title, bool quitScores)
        {
            Start(layer, watch, defect, apply, closed, hardness, title, quitScores, null, 0);
        }

        /// <summary>Kupa maçı: üstte rakibin de ilerler, sonuçta iki puan yan yana çıkar. Bırakan maçı kaybeder.</summary>
        public static void OpenMatch(Transform layer, WatchItem watch, WatchDefect defect, Rival rival, double rivalScore, string title,
            Func<double, ActionResult> apply, Action closed)
        {
            Start(layer, watch, defect, apply, closed, Contests.CompetitionHardness, title, true, rival, rivalScore);
        }

        private static void Start(Transform layer, WatchItem watch, WatchDefect defect, Func<double, ActionResult> apply,
            Action closed, float hardness, string title, bool quitScores, Rival rival, double rivalScore)
        {
            string name = Faults.JobName(watch, defect);
            RepairMinigame mg = null;
            var frame = new MinigameFrame(layer, "RepairGame", string.IsNullOrEmpty(title) ? name : title + "  ·  " + name,
                "VAZGEÇ", () => mg.Quit());
            mg = frame.Area.gameObject.AddComponent<RepairMinigame>();
            mg._frame = frame;
            mg._defect = defect;
            mg._apply = apply;
            mg._closed = closed;
            mg._hardness = Mathf.Clamp(hardness, 0.5f, 2f);
            mg._quitScores = quitScores;
            mg._rival = rival;
            mg._rivalScore = rivalScore;
            mg._final = rival != null && title == Bracket.RoundNames[Bracket.Rounds - 1];
            if (rival != null) frame.Versus(rival); // alan küçülmeden oyun ölçülmesin
            mg.Build(watch);
        }

        private void Build(WatchItem watch)
        {
            int seed = Environment.TickCount;
            MiniPlay play = null;
            string film = "repair_strap";
            switch (_defect)
            {
                case WatchDefect.Cizik:
                    play = new MiniPolish(new MiniWatch(watch.Model), seed);
                    film = "repair_polish";
                    break;
                case WatchDefect.Bozuk:
                    // Arızanın dört çeşidi var: pilli saatte pil ya da devre, mekanikte çark ya da zemberek
                    var fault = Faults.Of(watch);
                    play = fault == FaultKind.Pil ? new MiniBattery(seed) : fault == FaultKind.Devre ? new MiniCircuit(seed, watch.Model.Style.Digital)
                        : fault == FaultKind.Zemberek ? new MiniSpring(seed) : (MiniPlay)new MiniRepair(seed);
                    film = fault == FaultKind.Cark ? "repair_movement" : null; // ötekilerde oyunun eli gösterir
                    break;
                case WatchDefect.KayisEski:
                    break;
                default:
                    play = new MiniClean(new MiniWatch(watch.Model), watch.HasDefect(WatchDefect.KayisEski), seed);
                    film = "repair_clean";
                    break;
            }
            if (play != null)
            {
                play.Hardness = _hardness;
                _stage = MiniStage.Create(_frame.Area, play, MiniPlay.AreaWidth, 1100f, 1900f);
            }
            else
            {
                _strap = new StrapGame { Hardness = _hardness };
                _strap.Build(_frame.Area, watch);
            }
            _fx = MinigameFx.Create(_frame.Area);
            if (_stage != null) _stage.Shaken = amount => _fx.Shake(_frame.Card, amount);
            else
            {
                _strap.Fx = _fx;
                _strap.Shaker = _frame.Card;
            }
            Show();

            // İlk kez: kısa film (bu sırada süre işlemez). Sonra kayışta el ipuçları, ötekilerde oyunun kendi eli yol gösterir.
            if (_strap != null) Tutorial.Run(film, new GuideFunc(_strap.Guide), this);
            else if (film != null) Tutorial.Run(film, new FilmOnly(), this);
        }

        private void Update()
        {
            if (_finished) return;
            bool hold = Tutorial.HoldsClock;
            if (_stage != null)
            {
                _stage.Step(hold ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.05f));
                Show();
                if (_stage.Play.Done) Finish(_stage.Play.Score, _stage.Play.Note);
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _anim += dt;
            if (_touched && !hold) _time += dt;
            _strap.Tick(dt, _anim);
            Show();
            if (_strap.Done) Finish(_strap.Score(_time), "Yakıştı, hayırlı olsun!");
            else if (_time >= _strap.TimeLimit) Finish(_strap.TimeoutScore(), "Süre doldu, iş yarım kaldı.");
        }

        private void Show()
        {
            if (_stage != null)
            {
                var p = _stage.Play;
                _frame.Show(p.Hint, p.Status, p.Time, p.Limit, p.Fast / _hardness, p.Progress);
            }
            else _frame.Show(_strap.Hint, _strap.Status, _time, _strap.TimeLimit, _strap.FastTime / _hardness, _strap.Progress);
            if (_rival == null) return;
            float at = RivalProgress;
            _frame.ShowVersus(_stage != null ? _stage.Play.Progress : _strap.Progress, at,
                at >= 1f ? _rival.Name + " bitirdi: %" + Mathf.RoundToInt((float)_rivalScore * 100f) : _rival.Name);
        }

        /// <summary>
        /// Rakibin işi ne kadar ilerledi (0-1): alacağı puana denk sürede bitirir, arada durup bakar. Eli çabuk ama
        /// dikkatsiz olanlar erken bitirir, puanı hatadan gider.
        /// </summary>
        private float RivalProgress
        {
            get
            {
                float t = _stage != null ? _stage.Play.Time : _time;
                float full = _stage != null ? _stage.Play.TimeFor(_rivalScore) : MiniPlay.TimeFor(_rivalScore, _strap.FastTime, StrapGame.SlowTime, _hardness);
                float u = Mathf.Clamp01(t / Mathf.Max(1f, full * (_rival.Wobble > 0.14 ? 0.6f : 1f)));
                return Mathf.Clamp01(u + 0.04f * Mathf.Sin(u * Mathf.PI * 6f));
            }
        }

        // ------------------------------------------------------------------
        //  Dokunma

        private bool Local(PointerEventData e, out Vector2 p)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_frame.Area, e.position, e.pressEventCamera, out p);
        }

        public void OnPointerDown(PointerEventData e)
        {
            Tutorial.Press(e);
            if (_finished) return;
            _touched = true;
            if (_stage != null) _stage.Down(e);
            else if (Local(e, out var p)) _strap.Down(p);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (_stage != null) e.useDragThreshold = false; // ayar kolu gibi ince hareketler hemen işlesin
        }

        public void OnDrag(PointerEventData e)
        {
            Tutorial.Drag(e);
            if (_finished) return;
            if (_stage != null) _stage.Drag(e);
            else if (Local(e, out var p)) _strap.Drag(p, e.delta / CanvasScale());
        }

        public void OnPointerUp(PointerEventData e)
        {
            Tutorial.Release(e);
            if (_finished) return;
            if (_stage != null) _stage.Up(e);
            else if (Local(e, out var p)) _strap.Up(p);
        }

        private float CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        }

        // ------------------------------------------------------------------
        //  Sonuç

        private void Finish(double score, string note)
        {
            if (_finished) return;
            _finished = true;
            if (_stage != null) _stage.Hush();
            score = Math.Max(0.0, Math.Min(1.0, score));
            var grade = Repairs.Grade(_defect, score);
            _applied = true;
            var result = _apply != null ? _apply(score) : ActionResult.Success();

            int stars = grade == RepairGrade.Perfect ? 3 : grade == RepairGrade.Good ? 2 : grade == RepairGrade.Ok ? 1 : 0;
            var color = grade == RepairGrade.Failed ? Theme.NegativeText : grade == RepairGrade.Ok ? Theme.TextWarm : Theme.PositiveText;
            string text = (string.IsNullOrEmpty(note) ? "" : note + "\n") + (result.Message ?? "");
            string head = Repairs.GradeName(grade) + "!";
            if (_rival != null)
            {
                bool won = Bracket.Beats(score, _rivalScore);
                head = !won ? "BU KEZ OLMADI" : _final ? "KUPA SENİN!" : "TURU GEÇTİN!";
                color = won ? Theme.PositiveText : Theme.NegativeText;
                text = "Sen %" + Mathf.RoundToInt((float)score * 100f) + "  -  %" + Mathf.RoundToInt((float)_rivalScore * 100f) + " " + _rival.Name + "\n" + (result.Message ?? "");
            }
            MinigameFrame.Result(_frame.Card, stars, head, color, text,
                new MinigameFrame.Choice("TAMAM", "check", ButtonStyle.Gold, Close));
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
            if (_frame.Root != null) Destroy(_frame.Root);
            _closed?.Invoke();
        }
    }
}
