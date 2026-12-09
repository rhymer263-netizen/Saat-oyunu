using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Senaryolu müşteri: dükkâna bir hikâyeyle gelir ("Arkadaşımın saatini kırdım, aynısını arıyorum", "Yarın iş
    /// görüşmem var", "Eski eşimin hediyesi, görmek istemiyorum"). Hikâye; aradığı saati, bütçesini, sabrını ve
    /// söylediklerini değiştirir.
    /// </summary>
    public sealed class Story
    {
        public readonly string Id;
        /// <summary>Kısa özet (arayüzde müşterinin altında): "Arkadaşının saatini kırmış".</summary>
        public readonly string Summary;
        public readonly bool ForSeller;
        public readonly int Weight;

        /// <summary>Alıcı: bu tarzlardan biri şart (boşsa şart yok).</summary>
        public WatchCategory[] Requires = new WatchCategory[0];
        /// <summary>Alıcı: bu tarzlara artı puan verir.</summary>
        public WatchCategory[] Prefers = new WatchCategory[0];
        public bool NoDigital;
        /// <summary>Alıcı: belirli bir saatin (arkadaşının kırılan saati) aynısını ya da benzerini arıyor.</summary>
        public bool WantsModel;
        public bool Gift;
        public double Willingness;
        public double Haggle;
        public int Patience;
        public double Budget = 1.0;
        /// <summary>Satıcı: istediği fiyat ve alt sınır çarpanları.</summary>
        public double Ask = 1.0, Floor = 1.0;
        /// <summary>Bu tiplerdeki müşteriler bu hikâyeyle gelmez.</summary>
        public Persona[] Excludes = new Persona[0];
        /// <summary>Aradığını bulamazsa sonuç yazısı ({2}: aradığı saatin adı).</summary>
        public string NoMatchResult = "Aradığını bulamadı, eli boş gitti.";

        internal readonly Dictionary<LineKind, string[]> Lines = new Dictionary<LineKind, string[]>();

        public Story(string id, string summary, bool forSeller, int weight)
        {
            Id = id;
            Summary = summary;
            ForSeller = forSeller;
            Weight = weight;
        }

        internal Story Say(LineKind kind, params string[] lines)
        {
            Lines[kind] = lines;
            return this;
        }

        public IReadOnlyList<string> LinesFor(LineKind kind)
        {
            string[] lines;
            return Lines.TryGetValue(kind, out lines) ? lines : null;
        }

        public bool Allows(Persona p) => Array.IndexOf(Excludes, p) < 0;

        /// <summary>Alıcı: bu saat hikâyesine uyuyor mu (şart koştuğu tarz, dijital olmaması...).</summary>
        public bool Accepts(WatchModel model)
        {
            if (NoDigital && model.Style.Digital) return false;
            if (Requires.Length == 0) return true;
            foreach (var c in Requires)
                if (Trends.Matches(model, c)) return true;
            return false;
        }

        public bool Prefer(WatchModel model)
        {
            foreach (var c in Prefers)
                if (Trends.Matches(model, c)) return true;
            return false;
        }
    }

    public static class Stories
    {
        /// <summary>Hikâyeli müşteriler bu günden sonra gelir.</summary>
        public const int FirstDay = 2;
        public const double BuyerChance = 0.2;
        public const double SellerChance = 0.15;

        /// <summary>Kırılan saatin aynısı vitrinde: fazladan ödeme isteği.</summary>
        public const double ExactWillingness = 0.12;
        /// <summary>Aynısı değil ama benzeri: biraz isteklidir.</summary>
        public const double SimilarWillingness = 0.02;
        /// <summary>Kırılan saatin vitrindeki saatlerden biri olma şansı.</summary>
        public const double FriendFromShopChance = 0.55;

        public static readonly IReadOnlyList<Story> All = Build();

        public static Story Get(string id)
        {
            foreach (var s in All)
                if (s.Id == id) return s;
            return null;
        }

        /// <summary>Müşteriye hikâye seç (yoksa null).</summary>
        public static Story Roll(Rng rng, bool seller, Persona persona)
        {
            var pool = new List<Story>();
            var weights = new List<int>();
            foreach (var s in All)
            {
                if (s.ForSeller != seller || !s.Allows(persona)) continue;
                pool.Add(s);
                weights.Add(s.Weight);
            }
            if (pool.Count == 0) return null;
            return pool[rng.WeightedIndex(weights)];
        }

        /// <summary>
        /// Kırılan saate benzerlik puanı: aynı model 8, aynı marka +3, ortak her tarz +1, aynı sınıf +1.
        /// 3 ve üstü "benzer" sayılır.
        /// </summary>
        public static int Similarity(WatchModel wanted, WatchModel item)
        {
            if (wanted == null || item == null) return 0;
            if (wanted.Id == item.Id) return 8;
            int score = 0;
            if (wanted.IsBranded && wanted.Brand == item.Brand) score += 3;
            foreach (WatchCategory c in Enum.GetValues(typeof(WatchCategory)))
                if (Trends.Matches(wanted, c) && Trends.Matches(item, c)) score++;
            if (wanted.Tier == item.Tier) score++;
            return score;
        }

        public const int SimilarEnough = 3;

        private static WatchCategory[] C(params WatchCategory[] c) => c;
        private static Persona[] P(params Persona[] p) => p;

        private static List<Story> Build()
        {
            var list = new List<Story>();

            // ---------------- Alıcılar ----------------
            list.Add(new Story("kirik", "Arkadaşının saatini kırmış", false, 4)
                {
                    WantsModel = true, Patience = 1, Excludes = P(Persona.Turist),
                    NoMatchResult = "Arkadaşının kırılan {2} saatinin benzerini aradı, bulamadı.",
                }
                .Say(LineKind.StoryExact,
                    "Arkadaşımın {2} saatini yanlışlıkla düşürüp kırdım... Aa, aynısı sizde var! {0} veririm, ne olur verin.",
                    "Dün akşam arkadaşımın {2} saatinin üstüne oturdum, camı paramparça. Tıpatıp aynısı bu! {0} olur mu?",
                    "Arkadaşımın {2} saatini havuza düşürdüm. Bu tam olarak o model! {0}, hemen alayım.")
                .Say(LineKind.BuyerOpening,
                    "Arkadaşımın {2} saatini kırdım. Aynısı yok ama şu {1} ona çok benziyor. {0} versem?",
                    "Arkadaşımın {2} saatini düşürdüm, küstü bana. Şu {1} gönlünü alır mı sizce? {0}?",
                    "Kırdığım {2} saatinin yerine bir şey lazım. {1} ona yakın duruyor, {0} olur mu?")
                .Say(LineKind.BuyerCounter,
                    "Hem saati kırdım hem cebim yandı... {0} diyelim.",
                    "Arkadaşım zaten küs, bari siz küsmeyin: {0}.",
                    "Bir de özür pastası alacağım, {0} olsun.")
                .Say(LineKind.BuyerDeal,
                    "Oh be! Arkadaşım bunu görünce beni affeder artık.",
                    "Kurtardınız beni, arkadaşlığımız kurtuldu!")
                .Say(LineKind.BuyerLeaves,
                    "Arkadaşım beni affetmeyecek galiba... Hoşça kalın.",
                    "Başka dükkânlara da bakayım, belki aynısı vardır.")
                .Say(LineKind.BuyerNoMatch,
                    "Arkadaşımın {2} saatini kırdım, benzerini arıyorum. Sizde yokmuş, başka dükkâna bakayım.",
                    "{2} gibi bir saat arıyorum, arkadaşımınkini kırdım da... Yokmuş, neyse."));

            list.Add(new Story("emeklilik", "Babasına emeklilik hediyesi arıyor", false, 2)
                {
                    Gift = true, Willingness = 0.05, Prefers = C(WatchCategory.AltinKasa, WatchCategory.DeriKayis),
                    Excludes = P(Persona.Turist, Persona.Emekli, Persona.Teyze),
                }
                .Say(LineKind.BuyerOpening,
                    "Babam otuz yıl çalıştı, bu hafta emekli oluyor. Şu {1} ona çok yakışır. {0} olur mu?",
                    "Babamın emeklilik yemeğine hediye arıyorum. {1}, {0}?")
                .Say(LineKind.BuyerFullPrice, "Babam emekli oluyor, en iyisi olsun. {1}, {0}, tamam!")
                .Say(LineKind.BuyerCounter, "Kardeşlerle para topladık, kasa bu kadar: {0}.", "Babam duysa 'pahalı almayın' der... {0}.")
                .Say(LineKind.BuyerDeal, "Babam çok sevinecek, emekliliğini bununla sayar artık!", "Yemekte bunu takınca ağlar herhalde, teşekkürler!")
                .Say(LineKind.BuyerLeaves, "Bütçeyi aştı, kardeşlerle bir daha konuşayım.")
                .Say(LineKind.BuyerNoMatch, "Babama yakışacak klasik bir saat yokmuş, başka yere bakayım."));

            list.Add(new Story("gorusme", "Yarın iş görüşmesi var", false, 2)
                {
                    NoDigital = true, Patience = -2, Haggle = -0.3,
                    Excludes = P(Persona.Turist, Persona.Emekli, Persona.Teyze, Persona.IsInsani),
                    NoMatchResult = "Görüşmeye takacak ciddi bir saat arıyordu, bulamadı.",
                }
                .Say(LineKind.BuyerOpening,
                    "Yarın hayatımın iş görüşmesi var, bileğim çıplak kalmasın. Şu {1} ciddi duruyor, {0}?",
                    "Görüşmeye bir saat kaldı! {1} için {0}, çabuk olalım.")
                .Say(LineKind.BuyerFullPrice, "Vaktim yok, görüşmeye yetişmeliyim! {1}, {0}, tamam!")
                .Say(LineKind.BuyerCounter, "İşe girersem ilk maaşla gelir teşekkür ederim. Şimdilik {0}.", "Saat ilerliyor, {0} diyelim!")
                .Say(LineKind.BuyerDeal, "Harika! Yarın bununla girip o işi alacağım.", "Bana şans getirsin, dua edin!")
                .Say(LineKind.BuyerLeaves, "Görüşmeye geç kalacağım, gitmem lazım!")
                .Say(LineKind.BuyerNoMatch, "Ciddi duran, sade bir saat lazımdı. Yokmuş, koşmam lazım."));

            list.Add(new Story("ilkmaas", "İlk maaşını almış", false, 2)
                {
                    Willingness = 0.05, Budget = 0.9,
                    Excludes = P(Persona.Turist, Persona.Emekli, Persona.Teyze, Persona.IsInsani, Persona.Doktor),
                }
                .Say(LineKind.BuyerOpening,
                    "İlk maaşımı aldım! Kendime bir saat sözü vermiştim. {1} için {0} versem?",
                    "Bugün ilk maaş günüm! Şu {1}, {0} olur mu?")
                .Say(LineKind.BuyerFullPrice, "İlk maaşla ilk saat! {1}, {0}, pazarlık yok!")
                .Say(LineKind.BuyerCounter, "Kirayı da unutmamam lazım... {0}.", "Maaşın yarısı gitmesin bari, {0}.")
                .Say(LineKind.BuyerDeal, "İlk maaşla ilk saat! Bunu hiç çıkarmam.", "Annemlere fotoğrafını atacağım, çok sevinecekler!")
                .Say(LineKind.BuyerLeaves, "Maaş buna yetmiyor, gelecek ay gelirim."));

            list.Add(new Story("dalis", "Dalış tatiline çıkıyor", false, 1)
                {
                    Requires = C(WatchCategory.Dalgic), Willingness = 0.04, Excludes = P(Persona.Teyze, Persona.Emekli),
                    NoMatchResult = "Dalış için suya dayanıklı bir saat aradı, bulamadı.",
                }
                .Say(LineKind.BuyerOpening,
                    "Haftaya Kaş'ta dalış kursum başlıyor, suya dayanıklı bir şey lazım. Şu {1} tam bana göre: {0}?",
                    "Tekneyle Ege turuna çıkıyoruz, dalgıç saati şart. {1}, {0}?")
                .Say(LineKind.BuyerCounter, "Dalış kursu da pahalı... {0}.", "Kırk metreye ineceğim ama bu fiyat çok derin! {0}.")
                .Say(LineKind.BuyerDeal, "Süper! Balıklara bunu göstereceğim.", "Artık dalışa hazırım, teşekkürler!")
                .Say(LineKind.BuyerNoMatch, "Dalgıç saati yokmuş, denizde ne yapacağım şimdi?"));

            list.Add(new Story("nisan", "Söz için hediye arıyor", false, 2)
                {
                    Gift = true, Willingness = 0.06, Prefers = C(WatchCategory.AltinKasa, WatchCategory.CelikBilezik),
                    Excludes = P(Persona.Teyze, Persona.Emekli, Persona.Turist),
                }
                .Say(LineKind.BuyerOpening,
                    "Haftaya söz kesiyoruz, nişanlıma saat takacağım. Şu {1} çok zarif... {0} olur mu?",
                    "Kayınpederim saat meraklısıymış, gönlünü kazanmam lazım. {1}, {0}?")
                .Say(LineKind.BuyerFullPrice, "Böyle bir günde pazarlık olmaz. {1}, {0}, paketleyin!")
                .Say(LineKind.BuyerCounter, "Düğün masrafları da kapıda... {0}.", "Yüzükler de pahalıydı, {0} diyelim.")
                .Say(LineKind.BuyerDeal, "İnşallah beğenir! Beğenmezse yine gelirim ama, ha!", "Söz gecesinin yıldızı bu saat olacak!")
                .Say(LineKind.BuyerLeaves, "Bütçemi aştı, kuyumcuya bir bakayım."));

            list.Add(new Story("dede", "Dedesinin saatine benzer bir saat arıyor", false, 2)
                {
                    Prefers = C(WatchCategory.DeriKayis), NoDigital = true, Willingness = 0.04,
                    Excludes = P(Persona.Turist),
                    NoMatchResult = "Dedesinin saatine benzeyen bir saat aradı, bulamadı.",
                }
                .Say(LineKind.BuyerOpening,
                    "Rahmetli dedemin bir saati vardı, çocukken hep kurardım. Şu {1} tıpkı ona benziyor. {0}?",
                    "Dedemin saati kayboldu, her şeyimdi. Şu {1} onu hatırlatıyor. {0} olur mu?")
                .Say(LineKind.BuyerCounter, "Dedem pazarlıksız alışveriş etmezdi, {0}.", "Hatırası var ama bütçem de var: {0}.")
                .Say(LineKind.BuyerDeal, "Dedem görse çok sevinirdi...", "Tik takını duyunca çocukluğuma döndüm, sağ olun.")
                .Say(LineKind.BuyerNoMatch, "Dedemin saati gibi eski usul bir saat yokmuş."));

            list.Add(new Story("kosu", "Koşuya başlamış", false, 1)
                {
                    Requires = C(WatchCategory.Dijital), Excludes = P(Persona.Turist, Persona.Merakli),
                    NoMatchResult = "Koşu için dijital bir saat aradı, bulamadı.",
                }
                .Say(LineKind.BuyerOpening,
                    "Doktor 'her gün koşacaksın' dedi. Adım sayan bir şey lazım. Şu {1}: {0} olur mu?",
                    "Sahilde koşmaya başladım, süremi tutmam lazım. {1}, {0}?")
                .Say(LineKind.BuyerCounter, "Koşu ayakkabısı da aldım, cep delik. {0}.", "Bir tur daha atalım: {0}.")
                .Say(LineKind.BuyerDeal, "Yarın sabah altıda sahildeyim, bununla!", "Artık her adımım sayılacak!")
                .Say(LineKind.BuyerNoMatch, "Dijital saat yokmuş, koşarken neye bakacağım?"));

            list.Add(new Story("pilot", "Pilotaj okulunu kazanmış", false, 1)
                {
                    Requires = C(WatchCategory.Pilot), Willingness = 0.05,
                    Excludes = P(Persona.Teyze, Persona.Emekli, Persona.Turist),
                    NoMatchResult = "Pilot saati aradı, bulamadı.",
                }
                .Say(LineKind.BuyerOpening,
                    "Pilotaj okulunu kazandım! Hocalar 'pilot saati şart' dedi. {1} için {0}?",
                    "İlk uçuş dersim haftaya. Şu {1} kokpite yakışır. {0}?")
                .Say(LineKind.BuyerCounter, "Okul harcı da var... {0}.", "Pistten kalkmadan bir indirim: {0}.")
                .Say(LineKind.BuyerDeal, "Kaptan pilot olunca ilk sizi uçururum!", "Kokpite hazırım, teşekkürler!")
                .Say(LineKind.BuyerNoMatch, "Pilot saati yokmuş, okulda ne diyeceğim?"));

            list.Add(new Story("vapur", "Saatini vapurda denize düşürmüş", false, 2)
                {
                    Patience = -1, Willingness = 0.02, Excludes = P(Persona.Turist),
                }
                .Say(LineKind.BuyerOpening,
                    "Dün vapurda martılara simit atarken saatim denize düştü. Yenisi lazım: {1}, {0}?",
                    "Saatim Boğaz'ın dibini boyladı! Şu {1} için {0} versem?")
                .Say(LineKind.BuyerCounter, "Bir saati denize verdim zaten, bari bu ucuz olsun: {0}.", "Martılara kızgınım ama size değil: {0}.")
                .Say(LineKind.BuyerDeal, "Bu sefer vapurda bileğimi sıkı tutacağım!", "Martılardan uzak duracağım artık, sağ olun!")
                .Say(LineKind.BuyerLeaves, "Eski saatimi balıklara kaptırdım, bunu da size kaptırmayayım."));

            // ---------------- Satıcılar ----------------
            list.Add(new Story("bosanma", "Eski eşinin hediyesini satıyor", true, 2)
                {
                    Ask = 0.85, Floor = 0.82, Patience = -1, Excludes = P(Persona.Ogrenci, Persona.Turist),
                }
                .Say(LineKind.SellerOpening,
                    "Eski eşimin hediyesi. Görmek bile istemiyorum, {0}'ye alın gitsin.",
                    "Boşandık, bu saat bana hep onu hatırlatıyor. {0}, uzatmayalım.")
                .Say(LineKind.SellerCounter, "Pazarlık edecek hâlim yok, {0} de bitsin.", "Bu saat bir an önce gitsin, {0}.")
                .Say(LineKind.SellerDeal, "Oh, bir yük kalktı omzumdan.", "Yeni bir sayfa açıyorum, sağ olun.")
                .Say(LineKind.SellerLeaves, "Bunu da beceremedik ya... Hoşça kalın."));

            list.Add(new Story("tasinma", "Yurt dışına taşınıyor", true, 2)
                {
                    Patience = -2, Floor = 0.92, Excludes = P(Persona.Turist),
                }
                .Say(LineKind.SellerOpening,
                    "Yarın Almanya'ya taşınıyorum, valizde yer yok. {0} verirseniz bırakırım.",
                    "Akşam uçağım var, evi boşaltıyorum. Bu saat {0}.")
                .Say(LineKind.SellerCounter, "Uçağa yetişmem lazım, {0} diyelim hadi.", "Taksi kapıda bekliyor! {0}.")
                .Say(LineKind.SellerDeal, "Yetiştim! Hayırlı olsun, görüşmek üzere İstanbul!", "Valiz hafifledi, sağ olun!")
                .Say(LineKind.SellerLeaves, "Uçağı kaçıracağım, gitmem lazım!"));

            list.Add(new Story("miras", "Babasından kalan saati satıyor", true, 2)
                {
                    Ask = 1.05, Floor = 1.06, Patience = 2, Excludes = P(Persona.Turist, Persona.Ogrenci),
                }
                .Say(LineKind.SellerOpening,
                    "Babamdan kaldı. Değerini bilen birine gitsin istiyorum. {0} istiyorum.",
                    "Babamın yıllarca taktığı saat. Çekmecede çürümesin, {0}.")
                .Say(LineKind.SellerCounter, "Babamın hatırı var bu saatte. {0}'den aşağı gönlüm el vermez.", "Acelem yok, değerini bulsun: {0}.")
                .Say(LineKind.SellerDeal, "Babamın saati iyi ellere gitti, içim rahat.", "İyi bakın ona, emanet.")
                .Say(LineKind.SellerLeaves, "Babamın saatini bu fiyata veremem. Hoşça kalın."));

            list.Add(new Story("dugun", "Düğün masrafı için saat satıyor", true, 2)
                {
                    Floor = 0.95, Excludes = P(Persona.Turist, Persona.Emekli, Persona.Teyze),
                }
                .Say(LineKind.SellerOpening,
                    "Düğün masrafları bitmiyor, salona kapora lazım. Bu saati {0}'ye satıyorum.",
                    "Gelinlik, salon, davetiye... Para yetmiyor. {0} olur mu?")
                .Say(LineKind.SellerCounter, "Düğün yaklaşıyor, {0} diyelim.", "Davetiye yollarım size, {0} olsun.")
                .Say(LineKind.SellerDeal, "Salon kaporası çıktı! Düğüne beklerim.", "Allah razı olsun, düğün kurtuldu!")
                .Say(LineKind.SellerLeaves, "Başka yerden bulurum parayı. İyi günler."));

            list.Add(new Story("koleksiyon", "Koleksiyonunu küçültüyor", true, 1)
                {
                    Floor = 1.05, Patience = 1, Excludes = P(Persona.Turist, Persona.Ogrenci, Persona.Teyze),
                }
                .Say(LineKind.SellerOpening,
                    "Koleksiyonumu küçültüyorum, bu fazla kaldı. {0} makul bir fiyat.",
                    "Vitrinimde yer kalmadı, en sevmediğimi satıyorum: {0}.")
                .Say(LineKind.SellerCounter, "Ben bu işi bilirim, {0}'den aşağısı haksızlık olur.", "Piyasayı ikimiz de biliyoruz: {0}.")
                .Say(LineKind.SellerDeal, "Güzel bir parça oldu, hayırlı olsun.", "Koleksiyonum hafifledi, cüzdanım ağırlaştı.")
                .Say(LineKind.SellerLeaves, "Bu fiyata koleksiyonumda kalsın daha iyi."));

            list.Add(new Story("bitpazari", "Bit pazarında bulmuş", true, 1)
                {
                    Ask = 0.72, Floor = 0.7, Excludes = P(Persona.Merakli, Persona.IsInsani),
                }
                .Say(LineKind.SellerOpening,
                    "Bit pazarında bir kutunun içinden çıktı, ne olduğunu ben de bilmiyorum. {0} versen?",
                    "Babaannemin sandığında buldum, çalışıyor mu bilmem. {0}?")
                .Say(LineKind.SellerCounter, "Ben anlamam bu işlerden, {0} olsun.", "Hadi, {0} de çay parası çıksın.")
                .Say(LineKind.SellerDeal, "Hayırlı olsun, bir çay parası çıktı!", "Oh, sandıkta boşuna durmasın.")
                .Say(LineKind.SellerLeaves, "Hurdacıya veririm o zaman."));

            return list;
        }
    }
}
