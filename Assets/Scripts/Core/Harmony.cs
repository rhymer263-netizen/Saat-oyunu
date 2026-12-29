using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Göze görünen renk aileleri: tasarım masasında renk süzgeci ve uyum puanı bunlarla çalışır.</summary>
    public enum Tint { Celik, Siyah, Beyaz, Altin, Gul, Kahve, Kirmizi, Yesil, Mavi, Mor }

    /// <summary>Bir tasarımın zevk notu: parçalar birbirine yakışıyor mu, Hikmet Usta ne diyor?</summary>
    public sealed class HarmonyNote
    {
        /// <summary>0-100.</summary>
        public int Score;
        /// <summary>0-5 yıldız.</summary>
        public int Stars;
        /// <summary>Uyumlu tasarımın değerine katkısı (yüzde puan).</summary>
        public int Bonus;
        /// <summary>Ustanın sözü ve yüzü (CustomerStyle ifadesi).</summary>
        public string Comment, Mood;
    }

    /// <summary>
    /// Kendi saatini tasarlarken parçaların uyumu: kasa ile bezelin metali, kayış ile kadranın rengi, parçaların tarzı
    /// (dalgıç, kronograf, pilot, klasik), sınıfları ve özgünlüğü (hepsi aynı saattense kopyadır). Uyumlu saat biraz
    /// daha değerli olur.
    /// </summary>
    public static class Harmony
    {
        public const int MaxBonus = 8;

        private static readonly int[] Colors = { 0xB8C0C8, 0x24262A, 0xF4F1E6, 0xDDB23C, 0xD9968A, 0x7A4A2A, 0xC23B30, 0x3E7D45, 0x2E66B0, 0x8D52C4 };
        private static readonly string[] Names = { "Çelik", "Siyah", "Beyaz", "Altın", "Gül", "Kahve", "Kırmızı", "Yeşil", "Mavi", "Mor" };

        /// <summary>Süzgeç düğmesinin rengi.</summary>
        public static int ColorOf(Tint t) => Colors[(int)t];
        public static string Name(Tint t) => Names[(int)t];
        public static int TintCount => Colors.Length;

        /// <summary>Rengin ailesi (0xRRGGBB).</summary>
        public static Tint Of(uint rgb)
        {
            float r = (rgb >> 16 & 255) / 255f, g = (rgb >> 8 & 255) / 255f, b = (rgb & 255) / 255f;
            float max = MathF.Max(r, MathF.Max(g, b)), min = MathF.Min(r, MathF.Min(g, b)), c = max - min, l = (max + min) / 2f;
            if (c < 0.14f && l > 0.82f) return Tint.Beyaz;
            if (c < 0.1f) return l < 0.28f ? Tint.Siyah : Tint.Celik;
            float h = max == r ? (g - b) / c % 6f : max == g ? (b - r) / c + 2f : (r - g) / c + 4f;
            h = (h * 60f + 360f) % 360f;
            if (h < 12f || h >= 345f) return l > 0.55f ? Tint.Gul : Tint.Kirmizi;
            if (h < 45f && l < 0.5f) return Tint.Kahve;
            if (h < 26f) return Tint.Gul;
            if (h < 65f) return Tint.Altin;
            if (h < 165f) return Tint.Yesil;
            if (h < 255f) return Tint.Mavi;
            return h < 315f ? Tint.Mor : Tint.Gul;
        }

        private static bool Has(WatchModel m, string feature)
        {
            foreach (string f in m.Style.Features.Split(','))
                if (f == feature) return true;
            return false;
        }

        /// <summary>Saatin bu parçasının renk ailesi.</summary>
        public static Tint Of(WatchModel m, PartKind kind)
        {
            var s = m.Style;
            switch (kind)
            {
                case PartKind.Bezel: return s.Bezel != 0 ? Of(s.Bezel) : Metal(m);
                case PartKind.Kadran: return Of(s.DialColor);
                case PartKind.Ibre: return Has(m, "bluehands") ? Tint.Mavi : Has(m, "goldhands") || Has(m, "goldidx") ? Tint.Altin : Metal(m);
                case PartKind.Kayis: return Of(s.StrapColor) == Tint.Beyaz && MetalStrap(m) ? Tint.Celik : Of(s.StrapColor);
                default: return Metal(m);
            }
        }

        private static Tint Metal(WatchModel m)
        {
            var t = Of(m.Style.CaseColor);
            return t == Tint.Beyaz ? Tint.Celik : t; // platin de çelik gibi durur
        }

        private static bool MetalStrap(WatchModel m) =>
            Has(m, "bracelet") || Has(m, "jubilee") || Has(m, "president") || Has(m, "halfmoon") || m.Style.StrapColor == m.Style.CaseColor;

        /// <summary>Parçanın tarzı: 0 klasik, 1 dalgıç, 2 kronograf, 3 pilot/saha.</summary>
        private static int Manner(WatchModel m) => Has(m, "diver") ? 1 : Has(m, "chrono") ? 2 : Has(m, "pilot") || Has(m, "field") ? 3 : 0;

        private static readonly Dictionary<string, HarmonyNote> Cache = new Dictionary<string, HarmonyNote>();

        /// <summary>Tasarımın notu; aynı parçalar hep aynı notu ve aynı sözü alır. Parçalar geçersizse null.</summary>
        public static HarmonyNote Rate(string[] parts)
        {
            if (!Crafting.ValidParts(parts)) return null;
            string key = string.Join("|", parts);
            if (Cache.TryGetValue(key, out var note)) return note;
            if (Cache.Count > 2000) Cache.Clear();
            return Cache[key] = Judge(parts, key);
        }

        private static HarmonyNote Judge(string[] parts, string key)
        {
            var m = new WatchModel[parts.Length];
            for (int i = 0; i < m.Length; i++) m[i] = Catalog.Get(parts[i]);
            WatchModel body = m[(int)PartKind.Kasa], bezel = m[(int)PartKind.Bezel], dial = m[(int)PartKind.Kadran], strap = m[(int)PartKind.Kayis];
            Tint metal = Metal(body), ring = Of(bezel, PartKind.Bezel), face = Of(dial, PartKind.Kadran), band = Of(strap, PartKind.Kayis);

            // Kasa ile bezel (20)
            int frame;
            if (bezel.Style.Bezel != 0) frame = ring == face ? 20 : ring == Tint.Siyah ? 17 : 10;
            else frame = ring == metal ? 20 : Dark(ring) && Dark(metal) ? 14 : 4;
            // Kayış (25)
            int belt;
            if (MetalStrap(strap)) belt = band == metal ? 25 : Dark(band) && Dark(metal) ? 15 : 4;
            else if (band == face) belt = 25;
            else if (band == Tint.Siyah) belt = metal == Tint.Altin || metal == Tint.Celik || metal == Tint.Siyah ? 22 : 17;
            else if (band == Tint.Kahve) belt = face == Tint.Mor || face == Tint.Kirmizi ? 9 : metal == Tint.Altin || metal == Tint.Gul || metal == Tint.Kahve ? 25 : 21;
            else belt = face == Tint.Siyah || face == Tint.Beyaz ? 19 : 4;
            // Tarz (20)
            var votes = new int[4];
            foreach (var w in m) votes[Manner(w)]++;
            int manner = new[] { 0, 3, 7, 13, 17, 20 }[Math.Max(Math.Max(votes[0], votes[1]), Math.Max(votes[2], votes[3]))];
            // Sınıf (20)
            int low = 9, high = 0;
            foreach (var w in m)
            {
                low = Math.Min(low, (int)w.Tier);
                high = Math.Max(high, (int)w.Tier);
            }
            int level = new[] { 20, 17, 9, 3, 0, 0 }[high - low];
            // Özgünlük (15)
            int kinds = new HashSet<string>(parts).Count, own = new[] { 0, 0, 7, 12, 14, 15 }[kinds];

            var n = new HarmonyNote { Score = frame + belt + manner + level + own };
            if (kinds == 1) n.Score = Math.Min(n.Score, 40);
            n.Stars = n.Score >= 92 ? 5 : n.Score >= 82 ? 4 : n.Score >= 68 ? 3 : n.Score >= 50 ? 2 : 1;
            n.Bonus = n.Stars == 5 ? MaxBonus : n.Stars == 4 ? 5 : n.Stars == 3 ? 2 : 0;

            int pick = 0;
            foreach (char c in key) pick = unchecked(pick * 31 + c) & 0xFFFFFF;
            pick = (pick ^ pick >> 11) * 7 >> 5;
            string Say(params string[] a) => a[pick % a.Length];
            if (kinds == 1)
            {
                n.Mood = "annoyed";
                n.Comment = Say("Bu düpedüz \"" + body.Name + "\". Hani senin imzan?", "Kopya çekmişsin evladım, hepsi aynı saatten.");
            }
            else if (n.Stars == 5)
            {
                n.Mood = "bigsmile";
                n.Comment = Say("İşte bu! Bunu ben bile takarım.", "Kırk yıldır böyle saat görmedim.", "Vitrine koy, kapıda kuyruk olur.", "Ver şunu bir takayım, geri veririm. Belki.");
            }
            else if (n.Stars == 4)
            {
                n.Mood = "happy";
                n.Comment = Say("Eline sağlık, pek yakışmış.", "Güzel! Bir dokunuş daha, efsane olur.", "Bu satılır. Hem de çabuk satılır.");
            }
            else
            {
                // En çok puan kaçıran yer ne ise onu söyler
                int a = (20 - frame) * 5, b = (25 - belt) * 4, c = (20 - manner) * 5, d = (20 - level) * 5, worst = Math.Max(Math.Max(a, b), Math.Max(c, d));
                n.Mood = n.Stars == 3 ? "neutral" : "annoyed";
                if (n.Stars == 3 && worst < 50) n.Comment = Say("Fena değil ama bir kıvılcımı eksik.", "Eli yüzü düzgün, biraz uslu durmuş.", "Olur bu. Bir parçayı daha dene.");
                else if (worst == a) n.Comment = Say("Kasayla bezel birbirini tanımıyor.", "Kasa düğünde, bezel tamirhanede.", "O bezel bu kasaya misafir gibi durmuş.");
                else if (worst == b) n.Comment = Say("Kayış bu kadrana küsmüş, belli.", "Takım elbiseye terlik giydirmişsin.", "O kayışı başka bir saate sakla.");
                else if (worst == d) n.Comment = Say("Biri saraydan, biri pazardan gelmiş.", "Bir yanı ipek, bir yanı çuval.", "Pahalı parçayı ucuzun yanında harcama.");
                else n.Comment = Say("Dalgıç mı, pilot mu? Saat de şaşırdı.", "Her parça ayrı telden çalıyor.", "Ondan bundan derken aşure olmuş.");
            }
            return n;
        }

        private static bool Dark(Tint t) => t == Tint.Celik || t == Tint.Siyah;
    }
}
