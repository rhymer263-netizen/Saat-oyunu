using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Vasıtaların işleri (prestijin dışında):
    ///  - Park: bir arabayı bir dükkânın kapısının önüne koyarsın; o dükkâna arabanın prestijiyle orantılı zengin müşteri gelir.
    ///  - Müşteri yorumu: kapıdaki arabayı (ya da marinadaki yatı, helipattaki helikopteri) gören müşteri laf atar. Alıcı
    ///    biraz daha istekli olur (daha az indirim ister), satıcı ise "paran çok" diye biraz pahalı ister.
    ///  - Yat partisi: haftada bir; ertesi gün dükkâna fazladan müşteri, zengin müşteri ve bir ünlü gelir.
    ///  - Yattaki vitrin: Bodrum sezonunda (Haziran-Eylül) yattaki saatler turistlere pahalıya satılır.
    ///  - Helikopter: cumartesileri Cenevre fuarına uçulur; lüks ve ultra lüks saatler fuar fiyatına bulunur.
    /// </summary>
    public static class Vehicles
    {
        // Park
        public const double ParkRichPerPrestige = 0.0015; // kapıdaki arabanın her prestij puanı o dükkâna

        // Müşteri yorumu
        public const double RemarkChanceParked = 0.35;     // kapıda araba varken laf atma şansı
        public const double RemarkChanceFleet = 0.10;      // kapıda araba yokken yattan/helikopterden söz açma şansı
        public const double RemarkWillingnessPerPrestige = 0.0015;
        public const double MaxRemarkWillingness = 0.08;
        public const double RemarkAskPerPrestige = 0.0008;
        public const double MaxRemarkAsk = 0.05;

        // Yat partisi
        public const long PartyCost = 400_000;
        public const int PartyCooldown = 7;
        public const int PartyReputation = 10;
        public const int PartyExtraCustomers = 2;
        public const double PartyRichChance = 0.2;

        // Yattaki vitrin (Bodrum sezonu)
        public const int YachtCapacity = 4;
        public const double YachtSellChance = 0.35;
        public const double YachtPriceMin = 1.10, YachtPriceMax = 1.30; // turist piyasa değerinin üstünü verir
        public const int YachtLogMax = 6;

        // Cenevre fuarı
        public const long GenevaFuel = 150_000;
        public const int GenevaWeekday = 5; // cumartesi
        public const int GenevaOffers = 4;
        public const double GenevaPriceMin = 0.78, GenevaPriceMax = 0.9;

        /// <summary>Kapıdaki arabanın o dükkâna kattığı zengin müşteri şansı.</summary>
        public static double ParkRichChance(CarDef car) => car == null ? 0 : car.Prestige * ParkRichPerPrestige;

        public static double RemarkWillingness(CarDef car) =>
            car == null ? 0 : Math.Min(MaxRemarkWillingness, car.Prestige * RemarkWillingnessPerPrestige);

        public static double RemarkAsk(CarDef car) => car == null ? 0 : Math.Min(MaxRemarkAsk, car.Prestige * RemarkAskPerPrestige);

        /// <summary>Bodrum sezonu: Haziran, Temmuz, Ağustos, Eylül.</summary>
        public static bool IsBodrumSeason(int day)
        {
            int m = Calendar.MonthOf(day);
            return m >= 5 && m <= 8;
        }

        public static bool IsGenevaDay(int day) => DayEvents.WeekdayIndex(day) == GenevaWeekday;

        /// <summary>Arabanın kısa adı (laf arasında): "Ferari F12 Berlineta" → "Ferari".</summary>
        public static string ShortName(CarDef car)
        {
            if (car == null) return "";
            switch (car.Id)
            {
                case "tofus_sahin": return "Şahin";
                case "renol_klio": return "Klio";
                case "folks_pasat": return "Pasat";
                case "bmv_520i": return "BMV";
                case "porse_kayen": return "Kayen";
                case "bmv_z4": return "Z4";
                case "reync_sport": return "Reync Rovır";
                case "avdi_rs6": return "RS6";
                case "ferari_f12": return "Ferari";
                case "mersedis_g63": return "G 63";
                case "mersedis_s680": return "Meybah";
                case "sansiker_75": return "yat";
                case "agustos_av109": return "helikopter";
            }
            return car.Name;
        }

        // ------------------------------------------------------------------
        //  Müşterilerin lafları ({0}: vasıtanın kısa adı)
        // ------------------------------------------------------------------

        private static readonly string[] CheapBuyer =
        {
            "Kapıdaki {0} sizin mi? Babamın da vardı, hâlâ yürüyor mu o? ",
            "Kapıda {0} görünce \"burası dürüst esnaftır\" dedim, gösterişe kaçmamışsınız. ",
            "O {0} kapıda kaç yıldır duruyor abi, dükkânla beraber eskimiş. ",
            "{0}'ın camına \"satılık mı\" diye not bırakacaktım, sonra vazgeçtim. ",
        };

        private static readonly string[] MidBuyer =
        {
            "Kapıdaki {0} sizin mi? Temiz araba, işler iyi demek. ",
            "{0}'ı görünce girdim; zevkli adamın saati de iyi olur dedim. ",
            "Kapının önünde {0} duruyor, bu dükkâna güvenilir. ",
            "Güzel araba o {0}, kaç model? Neyse, saate bakalım. ",
        };

        private static readonly string[] LuxBuyer =
        {
            "Kapıdaki {0} sizin mi?! Vay be, saatçilik iyi para ediyormuş. ",
            "{0}'ın yanında fotoğraf çektirdim, kusura bakmayın. Neyse, bir saat bakacaktım. ",
            "Kapıda {0} varsa burada sahte saat olmaz dedim, girdim. ",
            "O {0}'ı görünce \"en iyi saat buradadır\" dedim. ",
        };

        private static readonly string[] BoatBuyer =
        {
            "Bodrum'da marinada yatınızı gördüm, adınız dilden dile. Bir saat alayım dedim. ",
            "Yat sahibi saatçi ancak sizsiniz. Bakalım vitrinde neler var. ",
            "Marinadaki o beyaz yat sizinmiş, doğru mu? Saatleriniz de ona yakışır herhalde. ",
        };

        private static readonly string[] HeliBuyer =
        {
            "Geçen gün tepeden helikopterle geçen siz miydiniz? Herkes sizi konuşuyor. ",
            "Helikopteri olan saatçi mi olur! Bakalım vitrinde neler var. ",
            "Kuyruğunda bayrak olan kırmızı helikopter sizinmiş, duydum. ",
        };

        private static readonly string[] Seller =
        {
            "Kapıdaki {0}'a bakılırsa işler yolunda; saatimi ucuza bırakmam o zaman. ",
            "{0} sahibi biri benim saate de iyi para verir herhalde. ",
            "Dükkânın önündeki {0} sizinse pazarlıkta beni üzmezsiniz. ",
        };

        private static readonly string[] BoatSeller =
        {
            "Yatınız varmış, duydum; bu saati de koleksiyonunuza katarsınız artık. ",
            "Marinada yatı olan biri saate cimrilik etmez herhalde. ",
        };

        private static readonly string[] HeliSeller =
        {
            "Helikopteriniz varmış, paranız bol. Saate de cömert davranırsınız. ",
            "Helikopterle gezen adam bu saate iyi para verir. ",
        };

        /// <summary>Vasıtayı gören müşterinin lafı (alıcı ya da satıcı).</summary>
        public static string Remark(Rng rng, CarDef car, bool seller)
        {
            if (car == null) return "";
            string[] pool = seller ? (car.IsBoat ? BoatSeller : car.IsHeli ? HeliSeller : Seller)
                : car.IsBoat ? BoatBuyer
                : car.IsHeli ? HeliBuyer
                : car.Prestige <= 7 ? CheapBuyer
                : car.Prestige <= 22 ? MidBuyer
                : LuxBuyer;
            return string.Format(rng.Pick(pool), ShortName(car));
        }

        /// <summary>Partiden sonraki sabah notu.</summary>
        public static readonly string[] PartyNotes =
        {
            "Dünkü yat partisi dilden dile: bugün dükkâna kalabalık ve kalantor müşteri gelecek.",
            "Partide tanıştığın bir ünlü bugün dükkâna uğrayacağını söyledi.",
        };

        public static List<CarDef> Parkable(IEnumerable<string> owned)
        {
            var list = new List<CarDef>();
            foreach (var id in owned)
            {
                var c = Cars.Get(id);
                if (c != null && c.Kind == VehicleKind.Car) list.Add(c);
            }
            return list;
        }
    }
}
