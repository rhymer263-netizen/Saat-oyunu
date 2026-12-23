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
        private bool _finished;

        public static void Open(Transform layer, string title, MiniPlay play, Action done)
        {
            SceneGame game = null;
            var frame = new MinigameFrame(layer, "SceneGame", title, "BIRAK", () => game.Close());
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

        private void Show() => _frame.Show(_play.Hint, _play.Status, 0f, 1f, 1f, _play.Progress);

        private void Update()
        {
            if (_finished) return;
            _stage.Step(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            Show();
            if (!_play.Done) return;
            Close();
            _done?.Invoke();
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
