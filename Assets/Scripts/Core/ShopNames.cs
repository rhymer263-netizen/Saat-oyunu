using System.Text;

namespace SaatOyunu.Core
{
    /// <summary>Oyuncunun dükkânına verdiği ad: temizleme ve gösterim.</summary>
    public static class ShopNames
    {
        public const int MaxLength = 20;
        public const string Default = "SAATÇİ";

        /// <summary>Kontrol karakterlerini ve zengin metin işaretlerini atar, boşlukları sadeleştirir, kısaltır. Boşsa null.</summary>
        public static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var sb = new StringBuilder();
            bool space = false;
            foreach (char c in name)
            {
                if (char.IsWhiteSpace(c)) { space = sb.Length > 0; continue; }
                if (char.IsControl(c) || c == '<' || c == '>' || char.IsSurrogate(c)) continue;
                if (space) { sb.Append(' '); space = false; }
                sb.Append(c);
                if (sb.Length >= MaxLength) break;
            }
            string s = sb.ToString().Trim();
            return s.Length == 0 ? null : Capitalize(s);
        }

        /// <summary>Hepsi küçük harfle yazılmış ada baş harfleri koyar: "zaman ustası" → "Zaman Ustası" (Türkçe i/ı kuralıyla).</summary>
        private static string Capitalize(string s)
        {
            foreach (char c in s)
                if (char.IsUpper(c)) return s; // oyuncu kendi biçimini seçmiş
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool first = i == 0 || s[i - 1] == ' ';
                sb.Append(!first ? c : c == 'i' ? 'İ' : c == 'ı' ? 'I' : char.ToUpperInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>Tabelada yazan ad.</summary>
        public static string Title(ShopState shop) => shop != null && !string.IsNullOrEmpty(shop.name) ? shop.name : Default;

        /// <summary>Yazılarda geçen ad: verilmişse "Ad (Semt)", yoksa semt adı.</summary>
        public static string Label(ShopState shop)
        {
            if (shop == null) return "";
            string district = shop.District != null ? shop.District.Name : shop.districtId;
            return string.IsNullOrEmpty(shop.name) ? district : shop.name + " (" + district + ")";
        }
    }
}
