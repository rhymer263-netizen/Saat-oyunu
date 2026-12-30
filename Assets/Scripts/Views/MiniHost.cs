using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bir ekranın içinde duran canlı sahne (kule, mezat): her karede ilerletir, dokunmayı iletir. Sahnenin kendisi
    /// (MiniPlay) ekrana aittir; ekran yeniden kurulsa da kaldığı yerden sürer. Kaydırılan listelerin içinde de çalışır:
    /// sürüklemeyi almaz (sürükleme isteyen sahne için <see cref="MiniDragHost"/>).
    /// </summary>
    public class MiniHost : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private static bool _peopleReady;

        protected MiniStage Stage;
        private RectTransform _stageRect;
        private float _shake;
        private float _wait;
        private float _since;

        /// <summary>Her karede, sahne ilerledikten sonra.</summary>
        public Action Tick;
        /// <summary>Kaç saniyede bir ilerlesin (0: her kare). Haritadaki kule gibi durağan sahnelerde yormaz.</summary>
        public float Every;
        /// <summary>Every ile seyrek ilerlerken geçen sürenin tamamını sayar (yavaş çekim olmaz).</summary>
        public bool CatchUp;

        public static MiniHost Create(RectTransform area, MiniPlay play, float width, float minHeight, float maxHeight, bool touch = true, bool drag = false)
        {
            LoadPeople();
            if (touch && area.GetComponent<UnityEngine.UI.Graphic>() == null)
            {
                var hit = area.gameObject.AddComponent<UnityEngine.UI.Image>();
                hit.color = new Color(0f, 0f, 0f, 0.001f);
                hit.raycastTarget = true;
            }
            var host = drag ? area.gameObject.AddComponent<MiniDragHost>() : area.gameObject.AddComponent<MiniHost>();
            host.Stage = MiniStage.Create(area, play, width, minHeight, maxHeight);
            host._stageRect = (RectTransform)host.Stage.transform;
            host.Stage.Shaken = amount => host._shake = Mathf.Max(host._shake, amount);
            return host;
        }

        /// <summary>Müşteri katmanlarının yerlerini çizim çizelgesinden sahnelere verir.</summary>
        public static void LoadPeople()
        {
            if (_peopleReady) return;
            _peopleReady = true;
            foreach (var p in ArtManifest.CustomerParts)
                MiniPerson.Parts[p.Name] = new MiniPerson.Part { Tint = (int)p.Tint, X = p.X, Y = p.Y, W = p.Width, H = p.Height };
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (Every > 0f)
            {
                _wait -= dt;
                _since += dt;
                if (_wait > 0f) return;
                _wait = Every;
                if (CatchUp) dt = Mathf.Min(_since, 0.1f);
                _since = 0f;
            }
            Stage.Step(Tutorial.HoldsClock ? 0f : dt);
            if (_shake > 0.2f)
            {
                _stageRect.anchoredPosition = UnityEngine.Random.insideUnitCircle * _shake * 0.6f;
                _shake *= Mathf.Exp(-9f * dt);
            }
            else if (_shake > 0f)
            {
                _shake = 0f;
                _stageRect.anchoredPosition = Vector2.zero;
            }
            Tick?.Invoke();
        }

        public void OnPointerDown(PointerEventData e) => Stage.Down(e);

        public void OnPointerUp(PointerEventData e) => Stage.Up(e);
    }

    /// <summary>Sürüklemeyi de alan sahne (kulenin açılışındaki ip gibi).</summary>
    public sealed class MiniDragHost : MiniHost, IInitializePotentialDragHandler, IDragHandler
    {
        public void OnInitializePotentialDrag(PointerEventData e)
        {
            e.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData e) => Stage.Drag(e);
    }
}
