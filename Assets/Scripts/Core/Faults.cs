namespace SaatOyunu.Core
{
    /// <summary>Bozuk saatin arızası: her birinin tamir oyunu ayrıdır.</summary>
    public enum FaultKind
    {
        Cark = 0,     // mekanik: kırık çark
        Pil = 1,      // pilli: akmış pil
        Devre = 2,    // pilli: yanmış devre parçası
        Zemberek = 3, // mekanik: kopmuş zemberek
    }

    /// <summary>
    /// Bozuk saatin arızasını makinesine göre belirler: pilli saatte pil ya da devre, mekanik saatte çark ya da zemberek.
    /// Aynı saat hep aynı arızayı verir (seri numarasından), kayda ayrıca yazılmaz. Bedeli ve malzemesi hepsinde aynıdır.
    /// </summary>
    public static class Faults
    {
        private static readonly string[] Names = { "Çark Değişimi", "Pil Değişimi", "Devre Tamiri", "Zemberek Tamiri" };
        private static readonly string[] Troubles = { "Çarkı kırık", "Pili akmış", "Devresi yanık", "Zembereği kopuk" };
        private static readonly string[] Texts =
        {
            "Kırık çark sökülür, üç yeni çark takılır, saatin ayarı yapılır.",
            "Akmış pil çıkarılır, yuvası temizlenir, doğru pil takılıp saat ayarlanır.",
            "Yanık parça bulunur, yenisi takılır, kopan yollar havyayla lehimlenir.",
            "Kopan zemberek çıkarılır, yenisi yerine oturtulup kararında kurulur.",
        };

        /// <summary>Bakımın adı: bozuk saatte arızasına göre, ötekilerde kusurun bakımı.</summary>
        public static string JobName(WatchItem w, WatchDefect defect) =>
            defect == WatchDefect.Bozuk ? Name(Of(w)) : Repairs.Get(defect).Name;

        public static string Name(FaultKind k) => Names[(int)k];
        public static string Trouble(FaultKind k) => Troubles[(int)k];
        public static string Text(FaultKind k) => Texts[(int)k];

        public static bool IsQuartz(WatchModel model) => model != null && (model.Style.Digital || !Fakes.IsAutomatic(model));

        public static FaultKind Of(WatchItem w)
        {
            if (w == null || w.Model == null) return FaultKind.Cark;
            uint h = 2166136261;
            foreach (char c in Fakes.SerialOf(w) + w.modelId) h = (h ^ c) * 16777619;
            h ^= h >> 15;
            return IsQuartz(w.Model) ? h % 5 < 3 ? FaultKind.Pil : FaultKind.Devre : h % 2 == 0 ? FaultKind.Cark : FaultKind.Zemberek;
        }
    }
}
