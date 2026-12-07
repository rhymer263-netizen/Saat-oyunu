using System;
using System.Globalization;
using System.Text;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Para birimi yardımcıları. Oyundaki tüm paralar tam sayı TL'dir (long).
    /// Cihaz diline bağlı kalmamak için biçimlendirme elle yapılır: 1250000 -> "1.250.000 TL".
    /// </summary>
    public static class Money
    {
        public const string Currency = "TL";

        /// <summary>1250 -> "1.250 TL"</summary>
        public static string Format(long amount)
        {
            return (amount < 0 ? "-" : "") + Digits(Math.Abs(amount)) + " " + Currency;
        }

        /// <summary>1250 -> "+1.250 TL", -40 -> "-40 TL"</summary>
        public static string FormatSigned(long amount)
        {
            string sign = amount > 0 ? "+" : amount < 0 ? "-" : "";
            return sign + Digits(Math.Abs(amount)) + " " + Currency;
        }

        /// <summary>Binlik ayırıcı olarak nokta kullanır: 1250000 -> "1.250.000"</summary>
        public static string Digits(long value)
        {
            string raw = Math.Abs(value).ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder(raw.Length + raw.Length / 3 + 1);
            if (value < 0) sb.Append('-');
            int firstGroup = raw.Length % 3;
            if (firstGroup == 0) firstGroup = 3;
            sb.Append(raw, 0, firstGroup);
            for (int i = firstGroup; i < raw.Length; i += 3)
            {
                sb.Append('.');
                sb.Append(raw, i, 3);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Fiyatı göze hoş gelen bir sayıya yuvarlar (1.237 -> 1.250, 48.310 -> 48.500).
        /// Basamak büyüdükçe yuvarlama adımı da büyür.
        /// </summary>
        public static long RoundNice(double value)
        {
            if (value <= 0) return 0;
            long step = StepFor(value);
            long rounded = (long)Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
            return Math.Max(step, rounded);
        }

        /// <summary>Pazarlık ve etiket ayarlarında kullanılan "yuvarlak" adım büyüklüğü.</summary>
        public static long StepFor(double value)
        {
            if (value < 1_000) return 10;
            if (value < 10_000) return 50;
            if (value < 100_000) return 500;
            if (value < 1_000_000) return 5_000;
            return 10_000;
        }
    }
}
