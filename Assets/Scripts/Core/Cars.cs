using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Sarı Site "Vasıta" ilanındaki bir araba. Her arabadan bir tane alınabilir.</summary>
    public sealed class CarDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Detail;      // ilan alt satırı: yıl, kilometre, ilan notu
        public readonly long Price;
        public readonly int Prestige;       // garajdaki arabaların prestiji toplanır

        public CarDef(string id, string name, string detail, long price, int prestige)
        {
            Id = id;
            Name = name;
            Detail = detail;
            Price = price;
            Prestige = prestige;
        }

        /// <summary>Satarken eline geçen (alış fiyatının %75'i).</summary>
        public long ResalePrice => (long)Math.Round(Price * Cars.ResaleRate);

        /// <summary>İlk kez alınınca kazanılan itibar (sat-al yapınca tekrar gelmez).</summary>
        public int FirstBuyReputation => Prestige * Cars.ReputationPerPrestige;
    }

    /// <summary>
    /// Arabalar: kenarda biriken paranın gideceği yer. Garajdaki arabaların toplam prestiji dükkânlara zengin müşteri
    /// çeker; bir arabayı ilk kez alınca itibar da gelir. Satınca alış fiyatının %75'i geri döner.
    /// </summary>
    public static class Cars
    {
        public const double ResaleRate = 0.75;
        public const int ReputationPerPrestige = 2;
        public const double RichPerPrestige = 0.0007;
        public const double MaxRichChance = 0.15;

        public static readonly IReadOnlyList<CarDef> All = new List<CarDef>
        {
            new CarDef("tofus_sahin", "Tofuş Şahin 1.6", "2001 · 287.000 km · babadan kalma, motor açılmadı", 380_000, 2),
            new CarDef("renol_klio", "Renol Klio 1.0 TCe", "2024 · 18.000 km · galeriden, boyasız değişensiz", 1_350_000, 3),
            new CarDef("folks_pasat", "Folksvagen Pasat", "2019 · 96.000 km · hocadan temiz aile arabası", 2_200_000, 4),
            new CarDef("bmv_520i", "BMV 520i M Sport", "2024 · 24.000 km · galeriden, kırmızı deri, hatasız", 4_400_000, 6),
            new CarDef("porse_kayen", "Porşe Kayen Dizel", "2016 · 142.000 km · beyaz, bej deri, galeriden", 5_250_000, 7),
            new CarDef("bmv_m5", "BMV M5", "2022 · 31.000 km · garaj arabası, egzoz orijinal", 9_500_000, 8),
            new CarDef("mersedes_g", "Mersedes G 63 Cip", "2023 · 18.000 km · siyah, cam filmli, takas olmaz", 28_000_000, 14),
            new CarDef("porse_911", "Porşe 911 Turbo S", "2024 · 7.500 km · kırmızı, kapalı otoparkta durdu", 45_000_000, 20),
            new CarDef("bentli_gt", "Bentli Kontinental GT", "2024 · 4.200 km · ceviz kaplama, el dikişi deri", 90_000_000, 30),
            new CarDef("rols_hayalet", "Rols-Roys Hayalet", "2025 · 900 km · yıldızlı tavan, şoförü ayrıca", 180_000_000, 45),
            new CarDef("bugati_siron", "Bugati Şiron Süper Spor", "2025 · 120 km · Türkiye'de tek, galeriden çıkmadı", 1_000_000_000, 100),
        };

        public static CarDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var c in All) if (c.Id == id) return c;
            return null;
        }

        public static int TotalPrestige(IEnumerable<string> owned)
        {
            int p = 0;
            if (owned == null) return 0;
            foreach (var id in owned)
            {
                var c = Get(id);
                if (c != null) p += c.Prestige;
            }
            return p;
        }

        /// <summary>Garajdaki prestijin her dükkâna bir üst sınıftan müşteri getirme şansı.</summary>
        public static double RichChance(int prestige) => Math.Min(MaxRichChance, Math.Max(0, prestige) * RichPerPrestige);
    }
}
