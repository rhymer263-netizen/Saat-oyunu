using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum DayTone
    {
        Good = 0,
        Bad = 1,
        Plain = 2,
    }

    /// <summary>Takvim yaprağındaki olaydan gidilecek yer.</summary>
    public enum DayGo
    {
        None = 0,
        Fair = 1,
        Flea = 2,
        Hall = 3,
        Contest = 4,
        Show = 5,
        Brand = 6,
        Cabinet = 7,
    }

    /// <summary>Dükkândaki yaprak takvimde bugün yazan bir şey.</summary>
    public sealed class DayItem
    {
        public string Id;
        public string Title;
        public string Body;     // bütün açıklama
        public string Effect;   // iki üç kelime: bugün ne değişiyor
        public string Art;      // Art/Calendar resmi
        public DayTone Tone;
        public DayGo Go;
    }

    /// <summary>
    /// Yaprak takvimin bugünkü sayfası. Aynı güne birkaç olay denk gelirse hiçbiri kaybolmaz: liste önem sırasındadır,
    /// ilki yaprakta büyük resimle durur, kalanlar altında "ayrıca" diye yazar. Sıra: kötü haber ve bugün yapılacak iş,
    /// bugün açık olan yerler, günün olayı, sonra gündem, hava ve hafta sonu. Hiçbir şey yoksa dedenin öğüdü.
    /// </summary>
    public static class DayPages
    {
        public const string AdviceId = "ogut";

        public static readonly string[] Advice =
        {
            "Satıcıların ilk fiyatı genelde yüksektir. Karşı teklif ver ama sabırlarına dikkat et!",
            "Tezgâhın camına dokun: vitrin dolabında etiket fiyatlarını ayarlarsın. Çok pahalı saat satılmaz, çok ucuz saat kâr getirmez.",
            "Vitrin dolunca müşteriden saat alamazsın. Haritadaki mobilyacıdan vitrin dolabını büyüt.",
            "Adil fiyata alış yaptıkça ve satış yaptıkça itibarın artar. Sabrı tükenen müşteri itibarını düşürür.",
            "Haritadaki toptancı her sabah yeni saatler getirir. Sıfır saat pahalıdır ama vitrinin boş kalmaz.",
            "Pahalı semtlerde zengin müşteriler var ama kira da yüksek.",
            "Mobilyacıdaki tablolar alıcıları cömertleştirir, dış vitrin ve tabela müşteri getirir.",
            "Hafta sonları çarşı kalabalık olur. Her sabah takvime bak, günün olayını kaçırma!",
            "Müşteri az mı? Sabah haritadaki reklam ajansından o güne kampanya yaptırabilirsin.",
            "Premium, Lüks ve Ultra Lüks saat müşterileri ancak güvenlikli dükkâna gelir. Güvenlik şirketi haritada.",
            "Başka semtte dükkân açınca eski dükkânın şube olur: kendi vitrini vardır, tezgâhtar tutarsan alıp satar, tamir eder.",
            "Her dükkânın kendi saatleri var. Saati başka dükkâna taşımak için vitrindeki KURYE'yi kullan.",
            "Aradığını bulamayan alıcının bütçesine bak: vitrinine ne koyman gerektiğini söyler.",
            "Kirli saati ucuza al, vitrinde BAKIM'a basıp temizle: değeri artar!",
            "Polisaj, kayış değişimi ve tamir için atölye aleti gerekir. İtibarın yükseldikçe aletler satışa çıkar.",
            "Pahalı markalı saat çok ucuza mı geliyor? İNCELE'ye bas: kadran yazısı, saniyenin hareketi, seri numarası.",
            "Otomatik saatin saniyesi akıcı süzülür. Tik tak atlıyorsa içinde ucuz pilli makine var: taklit olabilir!",
            "Fark etmeden aldığın taklidi alıcı yakalar ve itibarın düşer. Şüphelendiğin saati vitrinde ekspertize gönder.",
            "Telefondaki Saatgram'da her gün bir saatini paylaş. Takipçilerin müşteri olarak dükkânına gelir.",
            "Canlı Mezat'ta her gün açık artırma var. Rakipler pes edene kadar teklif ver, süre bitince saat senin.",
            "Para mı lazım? Telefondaki Zaman Bank'tan kredi çekebilirsin; ama borca her gün %1 faiz işler.",
            "Bozuk saati alıcılar almaz. Tamire değmiyorsa Canlı Mezat'ta satıp elden çıkar.",
        };

        /// <summary>Günün olayının yapraktaki kısa etkisi.</summary>
        public static string EffectOf(DayEvent e)
        {
            switch (e.Id)
            {
                case "maas": return "Alıcılar bugün cömert";
                case "turist": return "Çok ve varlıklı müşteri";
                case "durgun": return "Az ve pinti müşteri";
                case "koleksiyon": return "Saat satan çok gelecek";
                case "hediye": return "Hediye arayan çok";
                case "mac": return "Sokaklar boş, az müşteri";
                case "festival": return "Dükkâna akın var";
                case "elektrik": return "Saatlere fenerle bak";
                default: return "";
            }
        }

        public static string ArtOf(DayEvent e)
        {
            switch (e.Id)
            {
                case "hediye": return "dugun";
                case "mac": return "derbi";
                default: return e.Id;
            }
        }

        /// <summary>Haberin resmi: konusu belliyse onun resmi, değilse gazete.</summary>
        public static string ArtOf(NewsItem n)
        {
            switch (n.icon)
            {
                case "mask":
                case "safe": return "hirsiz";
                case "gavel": return "mezat";
                case "trophy": return "yarisma";
                case "play": return "yayin";
                case "wrench": return "servis";
                case "doc": return "dede";
                case "bulb": return "elektrik";
                default: return "haber";
            }
        }

        /// <summary>Gazete başlığını cümleye çevirir: "DÜKKÂNA HIRSIZ GİRDİ!" → "Dükkâna hırsız girdi!"</summary>
        public static string Sentence(string title)
        {
            if (string.IsNullOrEmpty(title)) return "";
            return title.Substring(0, 1) + title.Substring(1).Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();
        }

        public static List<DayItem> For(ShopGame g)
        {
            var list = new List<DayItem>();
            int day = g.State.day;
            void Add(string id, string title, string effect, string body, string art, DayTone tone, DayGo go = DayGo.None) =>
                list.Add(new DayItem { Id = id, Title = title, Effect = effect, Body = body, Art = art, Tone = tone, Go = go });
            void News(bool bad)
            {
                foreach (var n in g.TodayNews)
                    if (n.bad == bad && !(g.PowerCutToday && n.icon == PowerCuts.Event.Icon)) // kesinti zaten günün olayı
                        Add("haber", Sentence(n.title), "", n.body, ArtOf(n), bad ? DayTone.Bad : DayTone.Good);
            }
            var e = g.TodayEvent;
            void Event() => Add(e.Id, e.Name, EffectOf(e), e.Description, ArtOf(e), e.Good ? DayTone.Good : DayTone.Bad);

            // Kötü haberler ve bugün yapılacak işler
            News(true);
            if (g.PowerCutToday) Event();
            var order = g.ActiveOrder;
            int left = order == null ? 0 : order.DaysLeft(day);
            void Order()
            {
                bool have = g.OrderMatches().Count > 0;
                Add("siparis", left <= 1 ? "Sipariş: son gün!" : "Sipariş: " + left + " gün kaldı", have ? "Uyan saat vitrinde, teslim et" : "Uyan saat vitrinde yok",
                    order.name + " bekliyor: " + Orders.Summary(order) + ". " + (have ? "Uyan saatin var, vitrinden teslim et!" : g.OrderHint(order)),
                    "siparis", have ? DayTone.Good : left <= 1 ? DayTone.Bad : DayTone.Plain, have ? DayGo.Cabinet : DayGo.None);
            }
            if (order != null && left <= 1) Order();
            int pickups = g.ServicePickupsToday, late = g.ServiceDueNotReady.Count;
            if (pickups > 0)
                Add("servis", "Servis: " + pickups + " teslim", late > 0 ? late + " saatin bakımı bitmedi!" : "Hepsi hazır",
                    "Bugün " + pickups + " müşteri bakımdaki saatini almaya gelecek. " + (late > 0
                        ? late + " saatin işi bitmedi: dükkânı açmadan vitrin dolabından bakımını bitir." : "Hepsi hazır!"),
                    "servis", late > 0 ? DayTone.Bad : DayTone.Good, late > 0 ? DayGo.Cabinet : DayGo.None);
            var failed = g.FailedToday;
            if (failed != null)
                Add("kacti", "Sipariş kaçtı", "İtibar -" + Orders.FailReputation, failed.name + " beklemekten sıkıldı, başka dükkândan aldı.", "siparis", DayTone.Bad);
            News(false);

            // Bugün olan, bugün açık olan yerler
            var special = g.TodaySpecial;
            if (special != null)
                Add(special.Id, special.Name, special.Gift ? "Hediye arayan çok" : "Kalabalık ama pazarlıkçı",
                    special.Description + (special.Gift ? " Satıştan sonra hediye paketi yap. Hediye kutun: " + g.State.giftBoxes + "." : ""), special.Id, DayTone.Good);
            if (g.CompetitionToday || g.CompetitionRunning)
                Add("kupa", "Tamirciler Kupası", "Yalnız bu sabah", "Sekiz usta, eleme ağacı, tek kupa. Dükkânı açmadan katıl.", "yarisma", DayTone.Good, DayGo.Contest);
            if (g.ShowToday || g.ShowRunning)
                Add("yayin", PriceShow.Title, "Yalnız bu sabah", PriceShow.Channel + " seni canlı yayına çağırıyor: beş saatin fiyatını tahmin et.", "yayin", DayTone.Good, DayGo.Show);
            if (g.BrandToday || g.BrandRunning)
                Add("marka", BrandShow.Title, "Yalnız bu sabah", PriceShow.Channel + " seni canlı yayına çağırıyor: markası saklanan beş saati tanı.", "marka", DayTone.Good, DayGo.Brand);
            if (g.FairOpen)
                Add("fuar", "Saat fuarı açık", "Haritadan git", "Bu hafta sonu fuar var! İsviçre, Japon, vintage stantları ve ucuz malzeme.", "fuar", DayTone.Good, DayGo.Fair);
            if (g.FleaOpen)
                Add("bitpazari", "Bit pazarı kuruldu", "Haritadan git", "Yakından bakma hakkın sınırlı: hurdayla hazineyi ayırt et!", "bitpazari", DayTone.Good, DayGo.Flea);
            if (g.GenevaToday && !g.AtGeneva)
                Add("cenevre", "Cenevre fuarı", "Helikopterle uç", "Cumartesi: helikopterle Cenevre fuarına uçabilirsin (telefonda Sarı Site › Vasıta).", "fuar", DayTone.Good);

            // Günün olayı
            if (!e.IsQuiet && !g.PowerCutToday) Event();
            if (g.PartyToday)
                Add("parti", "Yat partisi konuşuluyor", "+" + Vehicles.PartyExtraCustomers + " müşteri ve bir ünlü",
                    "Dünkü yat partisi dilden dile: daha çok müşteri, daha çok zengin müşteri ve bir ünlü gelecek.", "festival", DayTone.Good);
            if (order != null && left > 1) Order();
            if (special == null)
            {
                int until;
                var season = g.UpcomingGiftDay(out until);
                if (season != null && season.Gift)
                    Add(season.Id, season.Name + ": " + (until == 1 ? "yarın" : until + " gün"), "Hediye arayan çok",
                        "Hediye arayan müşteri çok. Satıştan sonra hediye paketi yap, fazladan para alırsın. Kutular toptancının atölye bölümünde. Hediye kutun: " +
                        g.State.giftBoxes + ".", season.Id, DayTone.Good);
            }

            // Gündem, hava, hafta sonu
            foreach (var t in g.VisibleTrends)
            {
                bool rumor = t.Rumor(day);
                Add("trend", (rumor ? "Yarın trend: " : "Trend: ") + Trends.Label(t.Category), "Fiyatlar " + (rumor ? "yarın" : "bugün") + " +%" + t.percent,
                    Trends.Headline(t), "trend", DayTone.Good);
            }
            if (g.HallOpen) Add("mezat", "Mezat salonu açık", "Haritadan git", "Her pazar canlı mezat: salona git, artır ya da kendi saatini sat.", "mezat", DayTone.Good, DayGo.Hall);
            var w = g.TodayWeather;
            if (Calendar.IsBad(w))
                Add("hava", w == Weather.Karli ? "Kar yağıyor" : "Yağmur yağıyor", w == Weather.Karli ? "Dükkân erken kapanır" : "Gelen az ama ciddi",
                    Calendar.WeatherNote(w), Calendar.SceneOf(day, w), DayTone.Plain);
            if (DayEvents.IsWeekend(day))
                Add("haftasonu", "Hafta sonu", "Daha çok müşteri", "Çarşı kalabalık, bugün daha çok müşteri gelir.", "haftasonu", DayTone.Good);

            if (list.Count == 0) Add(AdviceId, "Dedenin öğüdü", "", Advice[(Math.Max(1, day) - 1) % Advice.Length], "dede", DayTone.Plain);
            return list;
        }
    }
}
