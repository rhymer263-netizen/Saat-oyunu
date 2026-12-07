using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum CustomerKind
    {
        Seller = 0, // kendi saatini satmaya gelir (sen alırsın)
        Buyer = 1,  // vitrinden saat almaya gelir (sen satarsın)
    }

    public enum DealState
    {
        Negotiating = 0,
        Deal = 1,      // anlaşma oldu
        Left = 2,      // müşterinin sabrı tükendi, gitti
        Rejected = 3,  // sen reddettin
        NoMatch = 4,   // alıcı vitrinde aradığını bulamadı
    }

    /// <summary>Dükkana gelen bir müşteri.</summary>
    public sealed class Customer
    {
        public int Index;
        public CustomerKind Kind;
        public string Name;
        public bool Female;
        public int Look;          // avatar görünümü için tohum
        public WatchTier Tier;    // ilgilendiği saat sınıfı
        public long Budget;       // sadece alıcılar için

        /// <summary>Satıcı: getirdiği saat (henüz envanterde değil). Alıcı: vitrinden beğendiği saat.</summary>
        public WatchItem Watch;
        public long MarketValue;
    }

    /// <summary>
    /// Bir müşteriyle yapılan pazarlık.
    /// Müşterinin gizli bir "sınır" fiyatı (Reservation) ve sabrı vardır:
    ///  - Satıcı müşteri: Reservation altına satmaz.
    ///  - Alıcı müşteri: Reservation üstüne çıkmaz (etiket fiyatının üstüne de asla).
    /// Her başarısız karşı teklif sabrı 1 azaltır; sabır biterse müşteri gider.
    /// </summary>
    public sealed class Negotiation
    {
        private static readonly double[] BuyCounterFactors = { 0.9, 0.8, 0.65 };
        private static readonly double[] SellCounterFactors = { 1.05, 1.12, 1.25 };

        internal readonly Rng Rng;
        internal long Reservation;

        public Customer Customer { get; }
        public int MaxPatience { get; }

        /// <summary>Alıcı müşteride etiket fiyatı; satıcı müşteride 0.</summary>
        public long ListPrice { get; internal set; }

        /// <summary>Müşterinin şu anki teklifi.</summary>
        public long Offer { get; internal set; }

        /// <summary>Müşterinin ilk teklifi.</summary>
        public long OpeningOffer { get; internal set; }

        public int Patience { get; internal set; }

        /// <summary>Oyuncunun son karşı teklifi (0 = henüz yok).</summary>
        public long LastPlayerPrice { get; internal set; }

        public int Rounds { get; internal set; }
        public DealState State { get; internal set; }
        public long FinalPrice { get; internal set; }

        /// <summary>Müşterinin son söylediği.</summary>
        public string Line { get; internal set; }

        /// <summary>Sonuç özeti (ör. "Saat 1.200 TL'ye satıldı").</summary>
        public string ResultText { get; internal set; }

        /// <summary>Satıcı müşteride: oyuncu saat alıyor.</summary>
        public bool PlayerBuys => Customer.Kind == CustomerKind.Seller;

        public bool IsOpen => State == DealState.Negotiating;

        internal Negotiation(Customer customer, Rng rng, long offer, long reservation, int patience, long listPrice)
        {
            Customer = customer;
            Rng = rng;
            Offer = offer;
            OpeningOffer = offer;
            Reservation = reservation;
            Patience = patience;
            MaxPatience = patience;
            ListPrice = listPrice;
            State = DealState.Negotiating;
        }

        /// <summary>
        /// Oyuncunun yapabileceği karşı teklifler.
        /// Alırken müşterinin fiyatının altında, satarken üstünde (ama etiketi geçmeyen) fiyatlar.
        /// Daha önce verdiğin tekliften geri adım atan seçenekler gösterilmez.
        /// </summary>
        public IReadOnlyList<long> CounterOptions()
        {
            var options = new List<long>(3);
            if (State != DealState.Negotiating) return options;

            if (PlayerBuys)
            {
                foreach (double f in BuyCounterFactors)
                {
                    long price = Money.RoundNice(Offer * f);
                    if (price >= Offer) continue;
                    if (LastPlayerPrice > 0 && price <= LastPlayerPrice) continue;
                    if (!options.Contains(price)) options.Add(price);
                }
            }
            else
            {
                foreach (double f in SellCounterFactors)
                {
                    long price = Money.RoundNice(Offer * f);
                    if (price > ListPrice) price = ListPrice;
                    if (price <= Offer) continue;
                    if (LastPlayerPrice > 0 && price >= LastPlayerPrice) continue;
                    if (!options.Contains(price)) options.Add(price);
                }
            }
            return options;
        }
    }
}
