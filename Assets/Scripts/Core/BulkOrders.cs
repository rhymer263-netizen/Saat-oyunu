using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Bir şirketin toplu siparişi: senin tasarımından çok sayıda saat, belli bir güne kadar.</summary>
    [Serializable]
    public class BulkOrder
    {
        public int status;        // OrderStatus
        public int offeredDay;
        public int days;          // kaç gün içinde
        public string company;
        public string contact;    // gelen kişinin adı (hitapla)
        public bool female;
        public int look;
        public int reason;        // BulkOrders.Reasons
        public string design;     // tasarımın adı
        public string[] parts = new string[Crafting.PartCount];
        public int count;
        public long unitPrice;
        public long deposit;      // peşin ödenen kapora (toplamın içinde)
        public int reputation;
        public int resultDay;
        public List<WatchItem> packed = new List<WatchItem>(); // yapılıp koliye konanlar (vitrine gitmez)

        public OrderStatus Status => (OrderStatus)status;
        public int LastDay => offeredDay + days - 1;
        public int DaysLeft(int today) => LastDay - today + 1;
        public long Total => unitPrice * count;
        public long Remaining => Total - deposit;

        /// <summary>Bu saat sipariş edilen tasarım mı (parçalar aynı; ustalık değeri değişmiş olabilir)?</summary>
        public bool Matches(WatchItem w)
        {
            if (w == null || w.IsBroken || w.defects != 0) return false;
            var custom = Crafting.Parse(w.modelId);
            if (custom == null) return false;
            for (int i = 0; i < Crafting.PartCount; i++)
                if (custom.Parts[i] != parts[i]) return false;
            return true;
        }
    }

    /// <summary>
    /// Toplu sipariş: atölye açılıp kendi saatlerin satılmaya başlayınca arada bir şirket temsilcisi gelir, tasarımlarından
    /// birinden çok sayıda ister (personel hediyesi, yıl dönümü...). Kapora peşin. Sipariş sıranın başına girer, yapılan
    /// saatler doğrudan koliye konur. Hepsi zamanında teslim edilince kalan ödenir ve marka duyulur; yetişmezse kapora
    /// geri gider, itibar düşer.
    /// </summary>
    public static class BulkOrders
    {
        public const int AfterOpenDays = 8;       // atölye açıldıktan bu kadar gün sonra başlar
        public const int GapMin = 14, GapMax = 26;
        public const double DailyChance = 0.4;
        public const int MinCount = 4, MaxCount = 30;
        public const double DepositRate = 0.25;
        public const int FailReputation = 6;

        // Hepsi uydurma şirketler.
        public static readonly string[] Companies =
        {
            "Kumsaati Lojistik", "Martıkanat Havayolları", "Zembil Teknoloji", "Yakamoz Otelleri", "Çaydanlık Holding",
            "Kırlangıç Kargo", "Narçiçeği Sigorta", "Lodos Denizcilik", "Ihlamur İlaç", "Pusula Turizm",
        };

        public static readonly string[] Reasons =
        {
            "onuncu yıl hediyesi", "yılın çalışanları için ödül", "emekli olan personele veda hediyesi", "yılbaşı hediyesi",
            "bayilere teşekkür hediyesi", "açılışa gelen misafirlere hediye",
        };

        public static string Ask(BulkOrder o) =>
            "Merhaba, " + o.company + " adına geldim. \"" + o.design + "\" saatinizi çok beğendik: " +
            Reasons[Math.Max(0, Math.Min(Reasons.Length - 1, o.reason))] + " olarak aynısından " + o.count + " tane istiyoruz. " + o.days +
            " gün içinde yetişir mi?";
    }
}
