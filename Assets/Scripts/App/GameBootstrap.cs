using UnityEngine;

namespace SaatOyunu.App
{
    /// <summary>
    /// Oyunu sahneden bağımsız başlatır: Play'e basınca (ya da uygulama açılınca) otomatik çalışır.
    /// Sahneye hiçbir şey sürüklemeye gerek yok; tüm arayüz koddan kurulur.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (GameController.Instance != null) return;

            var go = new GameObject("SaatOyunu");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<GameController>();
        }
    }
}
