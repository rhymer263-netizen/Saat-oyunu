using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Vasıtanın türü: sadece yazılar değişir (garajında / marinada / helipatta).</summary>
    public enum VehicleKind { Car, Boat, Heli }

    /// <summary>Sarı Site "Vasıta" ilanındaki bir araba (ya da yat, helikopter). Her birinden bir tane alınabilir.</summary>
    public sealed class CarDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Detail;      // ilan alt satırı: yıl, kilometre, ilan notu
        public readonly long Price;
        public readonly int Prestige;       // garajdaki arabaların prestiji toplanır
        public readonly VehicleKind Kind;   // araba garajda, yat marinada, helikopter helipatta durur
        public bool IsBoat => Kind == VehicleKind.Boat;
        public bool IsHeli => Kind == VehicleKind.Heli;

        public CarDef(string id, string name, string detail, long price, int prestige, VehicleKind kind = VehicleKind.Car)
        {
            Id = id;
            Name = name;
            Detail = detail;
            Price = price;
            Prestige = prestige;
            Kind = kind;
        }

        /// <summary>İlanın index. fotoğrafının yolu (0'dan başlar), "Art/" sonrası.</summary>
        public string Photo(int index) => "Cars/" + Id + "_" + (index + 1);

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
        public const double MaxRichChance = 0.25;

        /// <summary>Her ilanda bu kadar fotoğraf var: dördü dıştan, sonuncusu içten (Art/Cars/&lt;id&gt;_1 … _5).</summary>
        public const int PhotoCount = 5;

        public static readonly IReadOnlyList<CarDef> All = new List<CarDef>
        {
            new CarDef("tofus_sahin", "Tofuş Şahin 1.6", "2001 · 287.000 km · babadan kalma, motor açılmadı", 380_000, 3),
            new CarDef("renol_klio", "Renol Klio 1.0 TCe", "2024 · 18.000 km · galeriden, boyasız değişensiz", 1_350_000, 5),
            new CarDef("folks_pasat", "Folksvagen Pasat", "2019 · 96.000 km · hocadan temiz aile arabası", 2_200_000, 7),
            new CarDef("bmv_520i", "BMV 520i M Sport", "2024 · 24.000 km · galeriden, kırmızı deri, hatasız", 4_400_000, 12),
            new CarDef("porse_kayen", "Porşe Kayen Dizel", "2016 · 142.000 km · beyaz, bej deri, galeriden", 5_250_000, 14),
            new CarDef("bmv_z4", "BMV Z4 sDrive20i", "2025 · 6.000 km · mor, üstü açılır, galeriden", 6_400_000, 16),
            new CarDef("reync_sport", "Reync Rovır Sport Dynamic SE", "2023 · 48.000 km · antrasit, açık gri deri, galeriden", 9_800_000, 22),
            new CarDef("avdi_rs6", "Avdi RS6 Avant", "2023 · 29.000 km · siyah, hatasız, galeriden", 13_500_000, 26),
            new CarDef("ferari_f12", "Ferari F12 Berlineta", "2013 · 21.000 km · kırmızı, taba deri, V12, galeriden", 16_900_000, 32),
            new CarDef("mersedis_g63", "Mersedis G 63", "2024 · 12.000 km · siyah, kırmızı iç, arka ekranlar, galeriden", 18_500_000, 35),
            new CarDef("mersedis_s680", "Mersedis-Meybah S 680", "2025 · 4.500 km · iki renk, yıldızlı tavan, galeriden", 32_500_000, 42),
            new CarDef("sansiker_75", "Sansiker 75 Flybridge Yat", "2016 · 23 m · 4 kabin, 1.150 motor saati · Bodrum'da bağlı", 48_000_000, 55, VehicleKind.Boat),
            new CarDef("agustos_av109", "Ağustos AV109 Helikopter", "2008 · 2.400 uçuş saati · çift motor, 6 yolcu · helipatıyla", 62_000_000, 65, VehicleKind.Heli),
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
