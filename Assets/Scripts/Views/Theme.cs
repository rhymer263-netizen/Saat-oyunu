using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Renkler ve yazı boyutları. Görünümü değiştirmek için ilk bakılacak yer.</summary>
    public static class Theme
    {
        public static readonly Color Background = Hex(0x141B2D);
        public static readonly Color Surface = Hex(0x1F2940);
        public static readonly Color SurfaceAlt = Hex(0x2A3654);
        public static readonly Color SurfaceDeep = Hex(0x18203A);
        public static readonly Color Accent = Hex(0xE0B44C);    // altın sarısı
        public static readonly Color OnAccent = Hex(0x1A1A1A);  // altın buton üstündeki yazı
        public static readonly Color Text = Hex(0xF2F2F2);
        public static readonly Color TextMuted = Hex(0xA9B3C9);
        public static readonly Color Positive = Hex(0x43A86B);
        public static readonly Color Negative = Hex(0xD9534F);
        public static readonly Color Warning = Hex(0xE89B3C);
        public static readonly Color Neutral = Hex(0x3A4766);
        public static readonly Color Overlay = new Color(0f, 0f, 0f, 0.65f);

        public const int FontTiny = 28;
        public const int FontSmall = 33;
        public const int FontBody = 38;
        public const int FontLarge = 46;
        public const int FontTitle = 56;
        public const int FontHuge = 76;

        public const float ButtonHeight = 128f;
        public const float CardRadius = 36f;
        public const int CardPadding = 36;
        public const float Gap = 24f;

        public static Color Hex(uint rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }

        public static Color TierColor(WatchTier tier)
        {
            return Hex(Catalog.TierColor(tier));
        }

        public static Color SignColor(long value)
        {
            return value > 0 ? Positive : value < 0 ? Negative : TextMuted;
        }

        public static string ToHtml(Color c)
        {
            return ColorUtility.ToHtmlStringRGB(c);
        }
    }
}
