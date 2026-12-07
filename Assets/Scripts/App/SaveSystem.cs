using System;
using System.IO;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.App
{
    /// <summary>
    /// Oyunu cihazda JSON dosyası olarak saklar (Application.persistentDataPath/save.json).
    /// Önce geçici dosyaya yazar, sonra yerine taşır: yazma sırasında uygulama kapanırsa kayıt bozulmaz.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => SavePath + ".tmp";

        /// <summary>Kayıt yoksa ya da okunamazsa null döner.</summary>
        public static GameState Load()
        {
            string path = File.Exists(SavePath) ? SavePath : File.Exists(TempPath) ? TempPath : null;
            if (path == null) return null;

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<GameState>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Saat Oyunu] Kayıt okunamadı, yeni oyun başlıyor: " + e.Message);
                TryKeepCorruptCopy(path);
                return null;
            }
        }

        public static void Save(GameState state)
        {
            if (state == null) return;
            try
            {
                string json = JsonUtility.ToJson(state);
                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(TempPath, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Saat Oyunu] Kayıt yazılamadı: " + e.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(TempPath)) File.Delete(TempPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Saat Oyunu] Kayıt silinemedi: " + e.Message);
            }
        }

        private static void TryKeepCorruptCopy(string path)
        {
            try
            {
                File.Copy(path, path + ".bozuk", true);
            }
            catch (Exception)
            {
                // yedek alınamadıysa da oyun devam eder
            }
        }
    }
}
