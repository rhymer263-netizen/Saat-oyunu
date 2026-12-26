using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Oyunun müzikleri: her semtin kendi parçası, menü/akşam parçası ve kovalamaca.</summary>
    public enum MusicTrack
    {
        /// <summary>Ana menü ve akşam (dükkân kapandıktan sonra).</summary>
        Menu,
        Mahalle,
        Carsi,
        Kadikoy,
        Bagdat,
        Nisantasi,
        /// <summary>Hırsız kovalamacası.</summary>
        Chase,
    }

    /// <summary>
    /// Hangi dükkânda hangi müzik çalar. Ses dosyaları Assets/Resources/Music altındadır; besteler ve kayıt
    /// scriptleri Tools/MusicGen'de.
    /// </summary>
    public static class MusicTracks
    {
        private static readonly Dictionary<string, MusicTrack> ByDistrict = new Dictionary<string, MusicTrack>
        {
            { "mahalle", MusicTrack.Mahalle },
            { "carsi", MusicTrack.Carsi },
            { "kadikoy", MusicTrack.Kadikoy },
            { "bagdat", MusicTrack.Bagdat },
            { "nisantasi", MusicTrack.Nisantasi },
        };

        /// <summary>Semtteki dükkânın müziği (bilinmeyen semtte ilk dükkânınki).</summary>
        public static MusicTrack ForDistrict(string districtId)
            => districtId != null && ByDistrict.TryGetValue(districtId, out var track) ? track : MusicTrack.Mahalle;

        /// <summary>Resources yolu (uzantısız).</summary>
        public static string File(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Mahalle: return "Music/mahalle";
                case MusicTrack.Carsi: return "Music/carsi";
                case MusicTrack.Kadikoy: return "Music/kadikoy";
                case MusicTrack.Bagdat: return "Music/bagdat";
                case MusicTrack.Nisantasi: return "Music/nisantasi";
                case MusicTrack.Chase: return "Music/kovalamaca";
                default: return "Music/menu";
            }
        }
    }
}
