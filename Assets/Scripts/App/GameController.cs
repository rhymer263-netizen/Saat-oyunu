using System;
using SaatOyunu.Core;
using SaatOyunu.Views;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaatOyunu.App
{
    /// <summary>
    /// Unity ile oyun çekirdeği (ShopGame) arasındaki köprü:
    /// kaydı yükler, değişiklikleri kaydeder, kamerayı / EventSystem'i / arayüzü kurar.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        public ShopGame Game { get; private set; }

        /// <summary>Yeni oyun başlatılınca tetiklenir (arayüz yeni oyuna bağlanır).</summary>
        public event Action GameReplaced;

        private bool _saveQueued;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;

            var saved = SaveSystem.Load();
            SetGame(saved != null ? new ShopGame(saved) : ShopGame.NewGame(NewSeed()));

            EnsureCamera();
            EnsureEventSystem();
            GameUI.Create(this);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            // Aynı karede birden çok değişiklik olursa tek seferde kaydet.
            if (_saveQueued)
            {
                _saveQueued = false;
                SaveSystem.Save(Game.State);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        public void SaveNow()
        {
            if (Game == null) return;
            _saveQueued = false;
            SaveSystem.Save(Game.State);
        }

        /// <summary>Tüm ilerlemeyi siler ve sıfırdan başlar.</summary>
        public void StartNewGame()
        {
            SaveSystem.Delete();
            SetGame(ShopGame.NewGame(NewSeed()));
            GameReplaced?.Invoke();
        }

        private void SetGame(ShopGame game)
        {
            if (Game != null) Game.Changed -= OnGameChanged;
            Game = game;
            Game.Changed += OnGameChanged;
            SaveSystem.Save(Game.State);
        }

        private void OnGameChanged()
        {
            _saveQueued = true;
        }

        private static int NewSeed()
        {
            return unchecked(Environment.TickCount * 397 ^ (int)DateTime.UtcNow.Ticks);
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null) return;

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Background;
            cam.orthographic = true;
            go.transform.position = new Vector3(0f, 0f, -10f);
            DontDestroyOnLoad(go);
        }

        private static void EnsureEventSystem()
        {
            // Sahnede zaten etkin bir EventSystem varsa onu kullan.
            if (EventSystem.current != null) return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            // Proje sadece yeni Input System'e ayarlı: onun UI modülünü kullan (paket kuruluysa).
            var moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (moduleType != null)
                go.AddComponent(moduleType);
            else
                Debug.LogError("[Saat Oyunu] Dokunma/tıklama çalışmayacak: Player Settings > Active Input Handling " +
                               "'Input System Package (New)' seçili ama Input System paketi kurulu değil. " +
                               "Ayarı 'Both' ya da 'Input Manager (Old)' yap (README > Sorun giderme).");
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            DontDestroyOnLoad(go);
        }
    }
}
