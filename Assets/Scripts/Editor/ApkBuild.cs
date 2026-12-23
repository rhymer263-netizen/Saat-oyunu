using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.Build;
#endif

namespace SaatOyunu.EditorTools
{
    /// <summary>
    /// GitHub'da APK çıkaran derleme (.github/workflows/apk.yml çağırır). Yalnız komut satırından çalışır;
    /// Unity'de çalışırken hiçbir ayarı değiştirmez. Sahne repoda olmadığı için önce onu kurar.
    /// </summary>
    public static class ApkBuild
    {
        public static void Build()
        {
            try
            {
                Run();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void Run()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Bu derleme yalnız GitHub'da çalışır.");

            ProjectSetup.SetupFromMenu(); // sahne, uygulama adı, paket kimliği, dikey ekran
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("Derlenecek sahne yok.");

            string path = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("-customBuildPath verilmedi.");

            // Yeni telefonların bir kısmı yalnız 64 bit uygulama kurar; 64 bit için IL2CPP gerekir.
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            string version = Arg("-buildVersion");
            if (!string.IsNullOrEmpty(version)) PlayerSettings.bundleVersion = version;
            if (int.TryParse(Arg("-androidVersionCode"), out int code) && code > 0)
                PlayerSettings.Android.bundleVersionCode = code;
            Sign();

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("APK çıkmadı: " + report.summary.result + ", hata sayısı " + report.summary.totalErrors);
            Debug.Log("[Saat Oyunu] APK hazır: " + path);
        }

        /// <summary>Hep aynı anahtarla imzalanan APK eskisinin üstüne kurulur ve kayıt silinmez.</summary>
        private static void Sign()
        {
            string keystore = Arg("-androidKeystoreName");
            if (string.IsNullOrEmpty(keystore)) return; // anahtar yoksa Unity'nin geçici deneme anahtarı
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = System.IO.Path.GetFullPath(keystore);
            PlayerSettings.Android.keystorePass = Arg("-androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Arg("-androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Arg("-androidKeyaliasPass");
        }

        /// <summary>Komut satırındaki değer; yoksa ya da boşsa null (boş değerin ardından sıradaki seçenek gelir).</summary>
        private static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            if (i < 0 || i + 1 >= args.Length) return null;
            string value = args[i + 1];
            return value.Length == 0 || value.StartsWith("-", StringComparison.Ordinal) ? null : value;
        }
    }
}
