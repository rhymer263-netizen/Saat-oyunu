using System;

namespace SaatOyunu.Core
{
    public enum DealerOrderStatus
    {
        OnTheWay = 0,  // yolda: teslim gününü bekliyor
        Ready = 1,     // geldi ama vitrin doluydu: bayinin deposunda bekliyor
        Delivered = 2, // vitrine kondu
        Cancelled = 3, // iptal edildi (kesinti düşülerek iade)
    }

    /// <summary>Yetkili bayiye verilen sipariş (kaydedilir).</summary>
    [Serializable]
    public class DealerOrder
    {
        public int id;
        public string modelId;
        public long price;
        public int orderDay;
        public int arriveDay;
        public int status;     // DealerOrderStatus
        public int doneDay;    // teslim alındığı / iptal edildiği gün

        public WatchModel Model => Catalog.Get(modelId);
        public DealerOrderStatus Status => (DealerOrderStatus)status;
        public bool Open => Status == DealerOrderStatus.OnTheWay || Status == DealerOrderStatus.Ready;
    }

    /// <summary>
    /// Toptancıdaki "Bayi" kataloğu: markaların yetkili bayisinden sıfır, kutulu ve garanti belgeli saat sipariş edilir.
    ///  - Sadece daha önce en az bir tanesini sattığın modeller açıktır (bayi, satabildiğin malı verir).
    ///  - Fiyat piyasaya çok yakındır: kâr marjı düşüktür ama saat orijinal, tam takım ve istediğin modeldir.
    ///  - Para sipariş verilince ödenir. Ekonomik ve orta segment ertesi sabah, premium iki günde gelir; lüks saatler
    ///    bekleme listesindedir. Aynı markadan aldıkça bayi seni tanır: fiyat biraz düşer, bekleme kısalır.
    ///  - Teslim sabahı vitrin doluysa saat bayinin deposunda bekler; yer açınca toptancıdan teslim alınır.
    /// </summary>
    public static class Dealer
    {
        public const string AppName = "Bayi";
        public const int MaxOpenOrders = 3;
        /// <summary>Bayi fiyatı: tam takım sıfır saatin piyasa değerinin bu oranı (sadakatle düşer).</summary>
        public const double BaseRatio = 0.93;
        public const double LoyaltyStep = 0.01;
        public const int MaxLoyalty = 4;
        /// <summary>Yoldaki siparişi iptal etmenin kesintisi.</summary>
        public const double CancelFee = 0.1;
        /// <summary>Lüks saatlerde bekleme listesi (sadakatsiz, gün).</summary>
        public const int LuxuryWaitDays = 5;
        public const int UltraWaitDays = 10;   // ultra lüks: atölyede sipariş üzerine yapılır

        /// <summary>Bayisi olan saat mi (markalı)?</summary>
        public static bool Sells(WatchModel model) => model != null && model.IsBranded;

        /// <summary>Bayiden gelen saatin piyasa değeri: sıfır, kutulu, belgeli.</summary>
        public static long NewValue(WatchModel model) => FullSet.Value(model, WatchCondition.Sifir, 0, true, true);

        /// <summary>Bayi fiyatı (sadakat: bu markadan daha önce teslim alınan sipariş sayısı).</summary>
        public static long Price(WatchModel model, int loyalty)
        {
            int l = Math.Max(0, Math.Min(MaxLoyalty, loyalty));
            return Money.RoundNice(NewValue(model) * (BaseRatio - LoyaltyStep * l));
        }

        /// <summary>Teslim süresi (gün). Lüks saat bekleme listesindedir; sadakat bekleme süresini kısaltır.</summary>
        public static int Days(WatchModel model, int loyalty)
        {
            switch (model.Tier)
            {
                case WatchTier.Premium: return 2;
                case WatchTier.Luks: return Math.Max(2, LuxuryWaitDays - Math.Max(0, Math.Min(MaxLoyalty, loyalty)));
                case WatchTier.UltraLuks: return Math.Max(4, UltraWaitDays - Math.Max(0, Math.Min(MaxLoyalty, loyalty)));
                default: return 1;
            }
        }

        public static bool OnWaitlist(WatchModel model) => model.Tier >= WatchTier.Luks;

        public static long CancelRefund(DealerOrder o) => o.price - Money.RoundNice(o.price * CancelFee);

        /// <summary>"yarın sabah", "3 gün sonra"...</summary>
        public static string ArrivalText(int arriveDay, int today)
        {
            int d = arriveDay - today;
            if (d <= 0) return "bugün";
            if (d == 1) return "yarın sabah";
            return d + " gün sonra";
        }

        public static string StatusText(DealerOrder o, int today)
        {
            switch (o.Status)
            {
                case DealerOrderStatus.OnTheWay: return "Yolda · " + ArrivalText(o.arriveDay, today);
                case DealerOrderStatus.Ready: return "Geldi · bayinin deposunda bekliyor";
                case DealerOrderStatus.Delivered: return "Teslim alındı";
                default: return "İptal edildi";
            }
        }
    }
}
