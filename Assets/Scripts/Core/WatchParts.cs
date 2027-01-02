using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Bir saatin atölye parçalarının ölçüsü (400x560 çizim tuvalinde).</summary>
    public sealed class WatchPartInfo
    {
        public readonly string Id;
        /// <summary>Kadran yarıçapı: bezelin bıraktığı açıklık. Kadran ve akrep-yelkovan buna göre ölçeklenir.</summary>
        public readonly float DialRadius;
        /// <summary>Logonun (marka yazısının) taban çizgisi: merkezin bu kadar kadran yarıçapı üstünde.</summary>
        public readonly float LogoY;
        /// <summary>Logo yazısının boyu (kadran yarıçapının oranı).</summary>
        public readonly float LogoSize;

        public WatchPartInfo(string id, float dialRadius, float logoY, float logoSize)
        {
            Id = id;
            DialRadius = dialRadius;
            LogoY = logoY;
            LogoSize = logoSize;
        }
    }

    /// <summary>
    /// Parçalarına ayrılabilen saatler (WatchParts.Generated.cs çizim aracından üretilir; çizimleri
    /// Assets/Resources/Art/WatchParts/&lt;model&gt;_&lt;parça&gt;.png).
    /// </summary>
    public static partial class WatchParts
    {
        public const float CenterX = 200f, CenterY = 280f, CanvasWidth = 400f, CanvasHeight = 560f;

        /// <summary>Katman adları ve 400x560 tuvaldeki kırpma alanları (watch-art.js PART_CROPS ile aynı).</summary>
        public static readonly string[] Layers = { "strap", "case", "bezel", "dial", "handsLight", "handsDark" };
        public static readonly float[][] Crops =
        {
            new[] { 100f, 0f, 200f, 560f }, new[] { 20f, 100f, 360f, 360f }, new[] { 50f, 130f, 300f, 300f },
            new[] { 70f, 150f, 260f, 260f }, new[] { 70f, 150f, 260f, 260f }, new[] { 70f, 150f, 260f, 260f },
        };

        private static Dictionary<string, WatchPartInfo> _all;
        private static List<string> _ids;

        static partial void Fill();

        private static void Add(string id, float dialRadius, float logoY, float logoSize)
        {
            _all[id] = new WatchPartInfo(id, dialRadius, logoY, logoSize);
            _ids.Add(id);
        }

        private static void Ensure()
        {
            if (_all != null) return;
            _all = new Dictionary<string, WatchPartInfo>();
            _ids = new List<string>();
            Fill();
        }

        public static bool Has(string modelId)
        {
            Ensure();
            return modelId != null && _all.ContainsKey(modelId);
        }

        /// <summary>Başka saatin kayışı kasanın kulplarının arasını tam doldursun diye enine ölçeği.</summary>
        public static float StrapScale(string caseId, string strapId) => StrapWidth(caseId) / StrapWidth(strapId);

        private static float StrapWidth(string id)
        {
            var s = WatchFaces.Get(id)?.Strap;
            return s != null && s.X1 - s.X0 > 20f ? s.X1 - s.X0 : 124f;
        }

        public static WatchPartInfo Get(string modelId)
        {
            Ensure();
            return modelId != null && _all.TryGetValue(modelId, out var p) ? p : null;
        }

        /// <summary>Parça verebilen tüm modeller (katalog sırasıyla).</summary>
        public static IReadOnlyList<string> Donors
        {
            get
            {
                Ensure();
                return _ids;
            }
        }
    }
}
