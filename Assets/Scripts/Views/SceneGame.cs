using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Süresiz mini oyun penceresi (kule için döküm ve makine kurma): sahne bitince sonuç uygulanır ve pencere kapanır.
    /// Yarıda bırakılırsa hiçbir şey olmaz.
    /// </summary>
    public sealed class SceneGame : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        private MinigameFrame _frame;
        private MiniStage _stage;
        private MiniPlay _play;
        private MinigameFx _fx;
        private Action _done;
        private Func<double, ActionResult> _apply; // puanlı iş: sonuç kartı gösterilir
        private bool _finished;

        /// <summary>skip: iş zaten bitti, bu yalnız seyri (söküm makinesi); düğme "GEÇ" olur ve done yine çağrılır.</summary>
        public static void Open(Transform layer, string title, MiniPlay play, Action done, bool skip = false)
        {
            SceneGame game = null;
            var frame = new MinigameFrame(layer, "SceneGame", title, skip ? "GEÇ" : "BIRAK", () =>
            {
                bool over = game._finished;
                game.Close();
                if (skip && !over) done?.Invoke();
            });
            frame.HideTime();
            game = frame.Area.gameObject.AddComponent<SceneGame>();
            game._frame = frame;
            game._play = play;
            game._done = done;
            game._stage = MiniStage.Create(frame.Area, play, MiniPlay.AreaWidth, 1200f, 1900f);
            game._fx = MinigameFx.Create(frame.Area);
            game._stage.Shaken = amount => game._fx.Shake(frame.Card, amount);
            game.Show();
        }

        /// <summary>
        /// Puanlı iş (elle toplama, söküm): bitince apply(puan) uygulanır, yıldızlı sonuç kartı çıkar; TAMAM ile closed çağrılır.
        /// Süre gösterilmez. Yarıda bırakılırsa hiçbir şey olmaz.
        /// </summary>
        public static void OpenScored(Transform layer, string title, MiniPlay play, Func<double, ActionResult> apply, Action closed)
        {
            Open(layer, title, play, closed);
            var game = layer.GetComponentsInChildren<SceneGame>();
            game[game.Length - 1]._apply = apply;
        }

        private void Show() => _frame.Show(_play.Hint, _play.Status, 0f, 1f, 1f, _play.Progress);

        private void Update()
        {
            if (_finished) return;
            _stage.Step(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            Show();
            if (!_play.Done) return;
            if (_apply == null)
            {
                Close();
                _done?.Invoke();
                return;
            }
            _finished = true;
            _stage.Hush();
            var result = _apply(_play.Score);
            int stars = MinigameFrame.StarsOf(_play.Score);
            MinigameFrame.Result(_frame.Card, stars, stars == 3 ? "USTA İŞİ!" : stars == 2 ? "GÜZEL İŞ!" : stars == 1 ? "İDARE EDER" : "ACEMİ İŞİ",
                stars >= 2 ? Theme.PositiveText : Theme.TextWarm, (string.IsNullOrEmpty(_play.Note) ? "" : _play.Note + "\n") + (result.Message ?? ""),
                new MinigameFrame.Choice("TAMAM", "check", ButtonStyle.Gold, () =>
                {
                    Destroy(_frame.Root);
                    _done?.Invoke();
                }));
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_finished) _stage.Down(e);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            e.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_finished) _stage.Drag(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!_finished) _stage.Up(e);
        }

        private void Close()
        {
            if (_finished) return;
            _finished = true;
            _stage.Hush();
            Destroy(_frame.Root);
        }
    }
}
