using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum CustomerKind
    {
        Seller = 0, // kendi saatini satmaya gelir (sen alırsın)
        Buyer = 1,  // vitrinden saat almaya gelir (sen satarsın)
        Trader = 2, // kendi saatini vitrindeki bir saatle değiştirmek ister (takas)
        Service = 3, // kendi saatini bakıma getirir ya da bakımdaki saatini almaya gelir (servis tezgâhı)
        Visitor = 4, // alışverişe gelmedi: bir şey sorup gidecek (deli müşteri, bkz. Oddballs)
    }

    public enum DealState
    {
        Negotiating = 0,
        Deal = 1,      // anlaşma oldu
        Left = 2,      // müşterinin sabrı tükendi, gitti
        Rejected = 3,  // sen reddettin
        NoMatch = 4,   // alıcı vitrinde aradığını bulamadı
        Visited = 5,   // deli müşteri: cevabını aldı, gitti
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

        /// <summary>Satıcı ve takasçı: getirdiği saat (henüz envanterde değil). Alıcı: vitrinden beğendiği saat.</summary>
        public WatchItem Watch;
        public long MarketValue;

        /// <summary>Takasçı: vitrinden istediği saat (yoksa null).</summary>
        public WatchItem Wants;

        public bool Gift;                 // hediye arıyor (paket yaptırabilir)
        public RegularCustomer Regular;   // daha önce gelmiş, seni hatırlayan müşteri (yoksa null)
        public Celebrity Celebrity;       // ünlü müşteri (yoksa null)
        public CarDef Vehicle;            // kapıdaki arabaya (ya da yata, helikoptere) laf atan müşteri (yoksa null)

        /// <summary>Müşterinin tipi (öğrenci, emekli, turist...): konuşması, zevki ve görünüşü buna göre.</summary>
        public Persona Persona;
        /// <summary>Senaryolu müşteri: dükkâna getirdiği hikâye (yoksa null).</summary>
        public Story Story;
        /// <summary>Hikâyede aradığı saat (ör. kırdığı arkadaş saati; yoksa null).</summary>
        public WatchModel StoryModel;

        /// <summary>Görünen tanım: "Emekli öğretmen" (sıradan müşteride boş).</summary>
        public string Title => Celebrity != null ? Celebrity.Title : Personas.TitleFor(Persona, Look, Female);

        /// <summary>İsmin altındaki kısa satır: tanım ve hikâye ("Üniversite öğrencisi · İlk maaşını almış").</summary>
        public string Subtitle
        {
            get
            {
                string title = Title;
                string story = Story != null ? Story.Summary : "";
                if (title.Length > 0 && story.Length > 0) return title + " · " + story;
                return title.Length > 0 ? title : story;
            }
        }

        public bool IsRegular => Regular != null;
        public bool LikesYou => Regular != null && Regular.mood > 0;
        public bool HatesYou => Regular != null && Regular.mood < 0;
    }

    /// <summary>
    /// Bir müşteriyle yapılan pazarlık.
    /// Müşterinin gizli bir "sınır" fiyatı (Reservation) ve sabrı vardır:
    ///  - Satıcı müşteri: Reservation altına satmaz.
    ///  - Alıcı müşteri: Reservation üstüne çıkmaz (etiket fiyatının üstüne de asla).
    /// Her başarısız karşı teklif sabrı 1 azaltır; sabır biterse müşteri gider.
    /// </summary>
    /// <summary>Pazarlıkta söylenen bir fiyat.</summary>
    public readonly struct PriceMove
    {
        public readonly bool ByPlayer;
        public readonly long Price;
        public PriceMove(bool byPlayer, long price) { ByPlayer = byPlayer; Price = price; }
    }

    public sealed class Negotiation
    {
        private static readonly double[] BuyCounterFactors = { 0.9, 0.8, 0.65 };
        private static readonly double[] SellCounterFactors = { 1.05, 1.12, 1.25 };

        /// <summary>Karşı teklif aralığının sınırları (kaydırma çubuğu): eski hazır seçeneklerin uçlarıyla aynı.</summary>
        public const double MinBuyCounterFactor = 0.65;
        public const double MaxSellCounterFactor = 1.25;

        internal readonly Rng Rng;
        internal long Reservation;

        /// <summary>Konuşma seçimi için ayrı üreteç: söylenen cümleler pazarlığın gidişini değiştirmez.</summary>
        internal Rng Talk;
        /// <summary>Senaryolu müşteri pazarlık ortasında hikâyesinden bir kez bahsetti mi.</summary>
        internal bool StoryBeat;

        public Customer Customer { get; }
        public int MaxPatience { get; private set; }

        /// <summary>Kararsız müşteri: vitrinden saat gösterilmesini bekliyor (yoksa null).</summary>
        public BrowseState Browse { get; internal set; }

        /// <summary>Müşteri hâlâ saat bakıyor: önce ona bir saat göstermelisin.</summary>
        public bool Browsing => Browse != null && Browse.Active && State == DealState.Negotiating;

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

        /// <summary>Yapılan kontroller (FakeCheck bitleri): büyüteç, arka kapak, seri no.</summary>
        public int Checks { get; internal set; }

        public bool Checked(FakeCheck check) => (Checks & (1 << (int)check)) != 0;
        public DealState State { get; internal set; }
        public long FinalPrice { get; internal set; }

        /// <summary>Söylenen fiyatlar sırayla: (oyuncu mu söyledi, fiyat). İlk kayıt müşterinin açılış fiyatı.</summary>
        public List<PriceMove> History { get; } = new List<PriceMove>();

        /// <summary>Müşterinin son söylediği.</summary>
        public string Line { get; internal set; }

        /// <summary>Sonuç özeti (ör. "Saat 1.200 TL'ye satıldı").</summary>
        public string ResultText { get; internal set; }

        /// <summary>
        /// Satıcı ve takasçı müşteride: oyuncu onun saatini alıyor (takasta fiyat, onun saatine sayılan takas değeridir).
        /// </summary>
        public bool PlayerBuys => Customer.Kind == CustomerKind.Seller || Customer.Kind == CustomerKind.Trader;

        /// <summary>Takas: müşteri kendi saatini vitrindeki bir saatle değiştirmek istiyor.</summary>
        public bool IsTrade => Customer.Kind == CustomerKind.Trader;

        /// <summary>
        /// Servis müşterisi: saatini bakıma bırakıyor (ücret pazarlığı alıcıdaki gibi: o az verir, sen fazla istersin)
        /// ya da bakımdaki saatini almaya geldi (<see cref="IsPickup"/>).
        /// </summary>
        public bool IsService => Customer.Kind == CustomerKind.Service;

        /// <summary>Deli müşteri (değilse null): pazarlık yok, iki cevaptan birini verirsin.</summary>
        public Oddball Odd { get; internal set; }
        /// <summary>Alışverişe gelmemiş müşteri mi?</summary>
        public bool IsVisit => Odd != null;
        /// <summary>Verilen cevap (0, 1; -1: henüz yok).</summary>
        public int OddAnswer { get; internal set; } = -1;

        /// <summary>Servis ziyaretinin ayrıntıları (servis müşterisi değilse null).</summary>
        public ServiceVisit Service { get; internal set; }

        /// <summary>Bakıma bıraktığı saatini almaya geldi: pazarlık yok, teslim et ya da erteleme iste.</summary>
        public bool IsPickup => Service != null && Service.Pickup;

        /// <summary>Takasta senin saatinin fiyatı (müşteri geldiğindeki etiketi); takas değilse 0.</summary>
        public long TradeLabel { get; internal set; }

        /// <summary>Takasta bu takas değeriyle aradaki para: müşteri öder (+) ya da sen eklersin (-).</summary>
        public long TradeCash(long credit) => Trades.Cash(TradeLabel, credit);

        /// <summary>Alıcı saati bileğine takmış deniyor: "Bir bakayım" deyip geri al ya da denemesine izin ver.</summary>
        public bool TryOn { get; internal set; }

        /// <summary>Denemek isteyen aslında yankesici mi (oyuncu bilmez; hareketlerinden anlar).</summary>
        internal bool Thief;
        /// <summary>Pazarlık bitti ve müşterinin yankesici olduğu ortaya çıktı.</summary>
        public bool ThiefRevealed => Thief && !IsOpen;

        /// <summary>Müşterinin dikkat çeken hareketleri (Security.Tells indeksleri).</summary>
        public List<int> Tells { get; } = new List<int>();

        /// <summary>Satılan saat hediye paketi yapıldı mı.</summary>
        public bool Wrapped { get; internal set; }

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
            History.Add(new PriceMove(false, offer));
        }

        /// <summary>Kararsız müşteri bir saati beğendi: pazarlık o saat üzerinden baştan başlar.</summary>
        internal void Restart(long offer, long reservation, int patience, long listPrice)
        {
            Offer = offer;
            OpeningOffer = offer;
            Reservation = reservation;
            Patience = patience;
            MaxPatience = patience;
            ListPrice = listPrice;
            Rounds = 0;
            LastPlayerPrice = 0;
            History.Clear();
            History.Add(new PriceMove(false, offer));
        }

        /// <summary>
        /// Oyuncunun yapabileceği karşı teklifler.
        /// Alırken müşterinin fiyatının altında, satarken üstünde (ama etiketi geçmeyen) fiyatlar.
        /// Daha önce verdiğin tekliften geri adım atan seçenekler gösterilmez.
        /// </summary>
        public IReadOnlyList<long> CounterOptions()
        {
            var options = new List<long>(3);
            if (State != DealState.Negotiating || Browsing || IsPickup || IsVisit) return options;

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

        /// <summary>
        /// Kaydırma çubuğuyla verilebilecek karşı teklifler (küçükten büyüğe, "yuvarlak" adımlarla).
        /// Alırken: müşterinin fiyatının en fazla %35 altına kadar; satarken: en fazla %25 üstüne kadar
        /// ve asla etiketin üstüne değil. Daha önce verdiğin tekliften geri adım atılamaz.
        /// Liste boşsa karşı teklif verilemez (sadece kabul ya da red).
        /// </summary>
        public IReadOnlyList<long> CounterPrices()
        {
            var prices = new List<long>();
            if (State != DealState.Negotiating || Browsing || IsPickup || Offer <= 0) return prices;

            long step = Money.StepFor(Offer);
            long lo, hi;
            if (PlayerBuys)
            {
                // Eski hazır seçenek (RoundNice) daha aşağıdaysa o da seçilebilsin.
                double floor = Offer * MinBuyCounterFactor;
                lo = CeilTo(Math.Min((long)Math.Ceiling(floor), Money.RoundNice(floor)), step);
                if (LastPlayerPrice > 0) lo = Math.Max(lo, CeilTo(LastPlayerPrice + 1, step));
                hi = Offer - 1;
            }
            else
            {
                lo = CeilTo(Offer + 1, step);
                double ceiling = Offer * MaxSellCounterFactor;
                hi = Math.Min(ListPrice, Math.Max((long)Math.Floor(ceiling), Money.RoundNice(ceiling)));
                if (LastPlayerPrice > 0) hi = Math.Min(hi, LastPlayerPrice - 1);
            }

            for (long p = lo; p <= hi; p += step) prices.Add(p);

            // Satarken etiket fiyatının kendisi de istenebilsin (adımın katı olmasa bile).
            if (!PlayerBuys && hi == ListPrice && hi > Offer && (prices.Count == 0 || prices[prices.Count - 1] != hi))
                prices.Add(hi);
            return prices;
        }

        /// <summary>
        /// Kaydırma çubuğunun başlangıç konumu: eski hazır seçeneklerin ortancası
        /// (alırken fiyatın ~%80'i, satarken ~%112'si), izinli fiyatlardan en yakını.
        /// Karşı teklif verilemiyorsa 0.
        /// </summary>
        public long SuggestedCounter()
        {
            var prices = CounterPrices();
            if (prices.Count == 0) return 0;
            var options = CounterOptions();
            long target = options.Count > 0 ? options[options.Count / 2] : prices[prices.Count / 2];
            long best = prices[0];
            foreach (long p in prices)
                if (Math.Abs(p - target) < Math.Abs(best - target)) best = p;
            return best;
        }

        private static long CeilTo(long value, long step)
        {
            if (value <= 0) return step;
            return (value + step - 1) / step * step;
        }
    }
}
