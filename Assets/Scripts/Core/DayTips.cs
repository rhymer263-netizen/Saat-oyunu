namespace SaatOyunu.Core
{
    /// <summary>
    /// Akşam fişindeki "ustanın tavsiyesi": o gün neyin para kaybettirdiğini tek cümleyle söyler, ne yapacağını gösterir.
    /// Oyuncu hatasını yaptığı gün öğrenir; her şey yolundaysa tavsiye çıkmaz.
    /// </summary>
    public static class DayTips
    {
        /// <summary>Etiketi değerinin bu katını geçen saat pahalı sayılır.</summary>
        private const double SteepLabel = 1.35;

        /// <summary>Bugünün en işe yarar tavsiyesi (söylenecek bir şey yoksa null).</summary>
        public static string For(ShopGame g)
        {
            var s = g.State;
            var r = s.today;
            if (g.Phase != DayPhase.Evening || s.bankrupt) return null;

            // Yarın pazar: kira kapıda, para yetmiyor
            if (g.DaysToRent == 1)
            {
                long rent = g.RentDueThisWeek;
                if (rent > s.money)
                    return "Yarın akşam " + Money.Format(rent) + " kira var, kasan yetmiyor. Yarın birkaç saati ucuza da olsa elden çıkar.";
            }

            var order = g.ActiveOrder;
            if (order != null && order.LastDay - s.day == 1)
                return g.OrderMatches().Count > 0
                    ? order.name + " için yarın son gün ve uyan saat vitrinde duruyor. Sabah vitrinden teslim et!"
                    : order.name + " için yarın son gün: " + Orders.Summary(order) + " lazım.";

            if (r.walkouts >= 2)
                return r.walkouts + " müşterinin sabrı tükendi. Son fiyatından çok uzak teklif verme: teklif düğmesinde \"gücenebilir\" yazıyorsa biraz yaklaş.";

            int repairable = 0, steep = 0;
            long gain = 0;
            foreach (var w in s.inventory)
            {
                if (w.KnownFake) continue;
                long more = w.RepairedValue - w.MarketValue;
                if (w.defects != 0 && more > 0)
                {
                    repairable++;
                    gain += more;
                }
                if (w.listPrice > w.MarketValue * SteepLabel) steep++;
            }

            if (s.inventory.Count == 0)
                return "Vitrin boş kaldı: alıcı gelse de satacak saat yok. Sabah haritadan toptancıya uğra.";
            if (g.InventoryFull)
                return g.IsMaxed(UpgradeType.Vitrin)
                    ? "Vitrin ağzına kadar dolu: müşteriden saat alamıyorsun. Birkaç etiketi düşür, yer açılsın."
                    : "Vitrin ağzına kadar dolu: müşteriden saat alamıyorsun. " + Money.Format(g.UpgradeCost(UpgradeType.Vitrin)) +
                      " verip vitrini bir saatlik büyütebilirsin.";
            if (steep > 0 && r.sold == 0 && r.customers > 0)
                return "Bugün satış olmadı. " + steep + " saatin etiketi değerinin çok üstünde: vitrinden biraz indir.";
            if (repairable > 0 && gain >= 100)
                return "Vitrinde bakım isteyen " + repairable + " saat var. Bakımdan sonra toplam " + Money.Format(gain) + " daha değerli olurlar.";
            if (r.missedBuyers >= 3)
                return r.missedBuyers + " alıcı aradığını bulamadı. Toptancıdan farklı tarzda ve fiyatta saatler al.";
            if (r.walkouts > 0)
                return "Bir müşterinin sabrı tükendi. Sabır noktaları bitmeden anlaş ya da Kabul et.";
            return null;
        }
    }
}
