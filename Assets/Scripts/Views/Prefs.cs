using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Oyunun adı ve ana menüde görünen yazılar (isim değişirse sadece burayı değiştir).</summary>
    public static class GameInfo
    {
        public const string Title = "Saat Dükkanı";
        public const string Tagline = "Mahalleden Nişantaşı'na bir saatçinin hikâyesi";
    }

    /// <summary>Cihazda saklanan ayarlar (kayıt dosyasından ayrı: yeni oyunda silinmez).</summary>
    public static class Prefs
    {
        private const string KeepAwakeKey = "keep_awake";
        private const string SeenHowToKey = "seen_howto";

        /// <summary>Oyun açıkken ekran kararmasın.</summary>
        public static bool KeepAwake
        {
            get => PlayerPrefs.GetInt(KeepAwakeKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeepAwakeKey, value ? 1 : 0);
                ApplyScreen();
            }
        }

        /// <summary>"Nasıl Oynanır" bir kez açıldı mı (açılana kadar ana menüde YENİ etiketi durur).</summary>
        public static bool SeenHowTo
        {
            get => PlayerPrefs.GetInt(SeenHowToKey, 0) == 1;
            set => PlayerPrefs.SetInt(SeenHowToKey, value ? 1 : 0);
        }

        public static void ApplyScreen()
        {
            Screen.sleepTimeout = KeepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        /// <summary>0..10 arası ses seviyesi (PlayerPrefs'te 0..1 saklanır).</summary>
        internal static float Level(string key, ref float? cache)
        {
            if (!cache.HasValue) cache = Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));
            return cache.Value;
        }

        internal static void SetLevel(string key, ref float? cache, float value)
        {
            cache = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(key, cache.Value);
        }
    }
}
