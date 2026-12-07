using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.Build;
#endif

namespace SaatOyunu.EditorTools
{
    /// <summary>
    /// Proje Unity'de ilk açıldığında bir kez çalışır:
    ///  - Assets/Scenes/Main.unity sahnesini oluşturur ve açar,
    ///  - sahneyi Build Settings'e ekler,
    ///  - ürün adını, paket kimliğini ve dikey (portrait) ekranı ayarlar.
    /// Aynı işlemler "Saat Oyunu" menüsünden elle de yapılabilir.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/Main.unity";
        private const string SessionKey = "SaatOyunu.ProjectSetup.Checked";
        private const string ProductName = "Saat Dükkanı";
        private const string BundleId = "com.saatoyunu.saatdukkani";

        static ProjectSetup()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += AutoSetup;
        }

        private static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                // Kaydedilmemiş bir sahne açıksa ona asla dokunma; menüden kurulabilir.
                var active = SceneManager.GetActiveScene();
                bool untouchedUntitled = string.IsNullOrEmpty(active.path) && !active.isDirty;
                if (!untouchedUntitled)
                {
                    Debug.Log("[Saat Oyunu] Main sahnesi yok. Menüden 'Saat Oyunu > Projeyi Kur' ile oluşturabilirsin.");
                    return;
                }
                CreateMainScene();
                ConfigurePlayer();
            }
            EnsureBuildSettings();
        }

        [MenuItem("Saat Oyunu/Projeyi Kur (Sahne + Ayarlar)")]
        public static void SetupFromMenu()
        {
            if (File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                CreateMainScene();
            }
            ConfigurePlayer();
            EnsureBuildSettings();
            Debug.Log("[Saat Oyunu] Proje ayarları tamam. Play'e basarak oynayabilirsin.");
        }

        [MenuItem("Saat Oyunu/Kayıt Dosyasını Sil (Sıfırdan Başla)")]
        public static void DeleteSave()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Saat Oyunu", "Önce Play modundan çık.", "Tamam");
                return;
            }
            string path = Path.Combine(Application.persistentDataPath, "save.json");
            if (!File.Exists(path) && !File.Exists(path + ".tmp"))
            {
                EditorUtility.DisplayDialog("Saat Oyunu", "Silinecek kayıt yok.", "Tamam");
                return;
            }
            if (!EditorUtility.DisplayDialog("Saat Oyunu", "Kayıt silinsin mi? Tüm ilerleme kaybolur.", "Sil", "Vazgeç"))
                return;
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            Debug.Log("[Saat Oyunu] Kayıt silindi: " + path);
        }

        [MenuItem("Saat Oyunu/Kayıt Klasörünü Aç")]
        public static void OpenSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        private static void CreateMainScene()
        {
            Directory.CreateDirectory(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 27, 45, 255);
            cam.orthographic = true;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.AddComponent<AudioListener>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Saat Oyunu] " + ScenePath + " oluşturuldu. Oyun koddan kurulur: Play'e basman yeterli.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);
#endif
        }

        private static void EnsureBuildSettings()
        {
            if (!File.Exists(ScenePath)) return;
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == ScenePath) return;
            if (scenes.Length > 0) return; // kendi sahne listen varsa dokunma
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
