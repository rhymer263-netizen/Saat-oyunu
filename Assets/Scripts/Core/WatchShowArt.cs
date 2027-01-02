using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Gösteri dokusundaki tek parça: saatteki kutusu (SVG birimi) ve dokudaki yeri.</summary>
    public struct ShowPart
    {
        public float X, Y, W, H, U0, V0, U1, V1;
    }

    /// <summary>Ultra lüks saatlerin çalışan parçalarının çizimleri (Tools/ArtGen/watch-show.js üretir).</summary>
    public static partial class WatchShowArt
    {
        /// <summary>Bütün saatlerin ortak ışıkları (kıvılcım, halka, şimşek...).</summary>
        public const string GlowTexture = "Art/Watch3D/show_glow";

        private static Dictionary<string, ShowPart> _parts;
        private static HashSet<string> _models;

        static partial void Fill();

        private static void Add(string model, string name, float x, float y, float w, float h, float u0, float v0, float u1, float v1)
        {
            _parts[model + "/" + name] = new ShowPart { X = x, Y = y, W = w, H = h, U0 = u0, V0 = v0, U1 = u1, V1 = v1 };
            _models.Add(model);
        }

        private static void Ensure()
        {
            if (_parts != null) return;
            _parts = new Dictionary<string, ShowPart>();
            _models = new HashSet<string>();
            Fill();
        }

        public static bool TryGet(string model, string name, out ShowPart part)
        {
            Ensure();
            return _parts.TryGetValue(model + "/" + name, out part);
        }

        /// <summary>Modelin kendi parça dokusu var mı (Gökkuşağı'nın yok: yalnız ışıkla çalar).</summary>
        public static bool HasTexture(string model)
        {
            Ensure();
            return _models.Contains(model);
        }
    }
}
