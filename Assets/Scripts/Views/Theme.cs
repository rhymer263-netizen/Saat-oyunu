using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Renkler ve yazı boyutları: sıcak ahşap tonları, altın vurgular, kâğıt rengi etiketler.
    /// Görünümü değiştirmek için ilk bakılacak yer.
    /// </summary>
    public static class Theme
    {
        // Zemin ve paneller (koyu ahşap)
        public static readonly Color Background = Hex(0x1A120D);
        public static readonly Color Panel = Hex(0x33241A);
        public static readonly Color PanelLight = Hex(0x4A3A2E);
        public static readonly Color PanelBorder = Hex(0x6B5543);
        public static readonly Color Well = Hex(0x120C08);      // çukur alanlar: fiyat kutusu, kaydırma yolu
        public static readonly Color TabBar = Hex(0x120D0A);
        public static readonly Color TabBarLine = Hex(0x3A2A1E);
        public static readonly Color Sea = Hex(0x255871);       // harita altındaki deniz

        // Altın / pirinç
        public static readonly Color Gold = Hex(0xE8B830);
        public static readonly Color GoldLight = Hex(0xF5CD4E);
        public static readonly Color Brass = Hex(0xC9A24A);
        public static readonly Color OnGold = Hex(0x3A2508);    // altın üstündeki yazı

        // Kâğıt (etiket, not, fiş, konuşma balonu)
        public static readonly Color Cream = Hex(0xF7F0DF);
        public static readonly Color CreamBorder = Hex(0xCDB98C);
        public static readonly Color Ink = Hex(0x2C2620);
        public static readonly Color InkMuted = Hex(0x7A6E5E);
        public static readonly Color Bubble = Hex(0xFFFBF2);
        public static readonly Color NameTag = Hex(0x2B3A55);
        public static readonly Color StarOff = Hex(0xCFC6B3);

        // Yazı
        public static readonly Color Text = Hex(0xFFFFFF);
        public static readonly Color TextWarm = Hex(0xF3E6C4);
        public static readonly Color TextSoft = Hex(0xE9DFC8);
        public static readonly Color TextMuted = Hex(0xB9A98F);
        public static readonly Color TextDim = Hex(0x8F826C);
        public static readonly Color TabIdle = Hex(0x9AA1AD);

        // Durum renkleri
        public static readonly Color Positive = Hex(0x3FA563);
        public static readonly Color PositiveText = Hex(0x7CE09D);
        public static readonly Color Negative = Hex(0xC8423A);
        public static readonly Color NegativeText = Hex(0xFF8E84);
        public static readonly Color Warning = Hex(0xE89B3C);
        public static readonly Color Info = Hex(0x4A90E2);
        public static readonly Color FxUp = Hex(0xF2A649);      // kur yükseldi: ithal saat pahalandı
        public static readonly Color FxDown = Hex(0x7FB6EE);    // kur düştü: ithal saat ucuzladı

        // Buton renkleri (üstten alta hafif koyulaşır)
        public static readonly Color ButtonGold = Hex(0xFBCF52);
        public static readonly Color ButtonGreen = Hex(0x4DB874);
        public static readonly Color ButtonRed = Hex(0xD9503F);
        public static readonly Color ButtonDark = Hex(0x5A4636);
        public static readonly Color ButtonBlue = Hex(0x4F8FD6);

        // Yarı saydam katmanlar
        public static readonly Color ChipFill = new Color(12f / 255f, 14f / 255f, 19f / 255f, 0.7f);
        public static readonly Color ChipBorder = new Color(1f, 1f, 1f, 0.16f);
        public static readonly Color Shade = new Color(0f, 0f, 0f, 0.28f);
        public static readonly Color ShadeBorder = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color Overlay = new Color(0f, 0f, 0f, 0.62f);
        public static readonly Color HudShade = new Color(8f / 255f, 9f / 255f, 12f / 255f, 0.8f);

        public const int FontTiny = 24;
        public const int FontSmall = 28;
        public const int FontBody = 34;
        public const int FontLarge = 44;
        public const int FontTitle = 56;
        public const int FontHuge = 92;

        public const float ButtonHeight = 132f;
        public const float CardRadius = 36f;
        public const int CardPadding = 36;
        public const float Gap = 24f;

        public static Color Hex(uint rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }

        public static Color WithAlpha(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        public static Color TierColor(WatchTier tier)
        {
            return Hex(Catalog.TierColor(tier));
        }

        /// <summary>Koyu zemin üstündeki artı/eksi değer rengi.</summary>
        public static Color SignColor(long value)
        {
            return value > 0 ? PositiveText : value < 0 ? NegativeText : TextMuted;
        }

        /// <summary>Kâğıt (krem) zemin üstündeki artı/eksi değer rengi.</summary>
        public static Color SignColorOnPaper(long value)
        {
            return value > 0 ? Hex(0x2E7D46) : value < 0 ? Hex(0xB23A2E) : InkMuted;
        }

        public static string ToHtml(Color c)
        {
            return ColorUtility.ToHtmlStringRGB(c);
        }
    }
}
