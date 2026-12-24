using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum MagazinePageKind
    {
        Cover = 0,     // kapak: ayın saati
        Contents = 1,  // içindekiler
        Brand = 2,     // markanın açılış sayfası: büyük fotoğraf ve yanındaki modeller
        More = 3,      // markanın devam sayfası
        Guide = 4,     // ustanın köşesi: sahteyi yakalama
        Shop = 5,      // bu sayının dükkânı: oyuncunun kendi dükkânı
        Slip = 6,      // sipariş fişi
    }

    /// <summary>Derginin bir sayfası.</summary>
    public sealed class MagazinePage
    {
        public MagazinePageKind Kind;
        public string Brand;
        /// <summary>Sayfanın hangi bölüme (saat sınıfına) düştüğü; marka sayfası değilse Markasiz.</summary>
        public WatchTier Section;
        public readonly List<WatchModel> Models = new List<WatchModel>();
    }

    /// <summary>Marka sayfasının dizilişi.</summary>
    public enum MagazineLayout
    {
        Photo = 0,   // üstte boydan boya fotoğraf, altta modeller
        Column = 1,  // ortada marka adı, solda uzun fotoğraf, sağda modeller
        Poster = 2,  // düz renk zeminde dev saat
    }

    /// <summary>Marka sayfasının sözü, fotoğrafı ve rengi.</summary>
    public sealed class MagazineBrand
    {
        public readonly string Slogan, Photo;
        public readonly int Color;
        public readonly MagazineLayout Layout;

        public MagazineBrand(string slogan, MagazineLayout layout, string photo, int color)
        {
            Slogan = slogan;
            Layout = layout;
            Photo = photo;
            Color = color;
        }
    }

    /// <summary>
    /// Yetkili bayinin aylık dergisi: toptancıdaki bayi kataloğu. Her sayfa bir markanın; dokunulan saat sipariş edilir.
    /// Burada sayfa sırası ve yazılar var, çizimi Mini/MiniMagazine yapar.
    /// </summary>
    public static class Magazine
    {
        public const string Title = "TIKIR";
        /// <summary>Marka açılış sayfasında ve devam sayfasında en fazla bu kadar model olur.</summary>
        public const int PerPage = 4;

        private static readonly Dictionary<string, MagazineBrand> Brands = new Dictionary<string, MagazineBrand>
        {
            { "Kasi", new MagazineBrand("Pili biter, kendisi bitmez.", MagazineLayout.Photo, "kahve", 0x2F6DB5) },
            { "Svoç", new MagazineBrand("Renkten korkana göre değil.", MagazineLayout.Column, "cay", 0xD8412F) },
            { "Sekio", new MagazineBrand("Uzaktan gelir, dakik gelir.", MagazineLayout.Photo, "dalis", 0x1F7A8C) },
            { "People", new MagazineBrand("Güneşi görsün, yeter.", MagazineLayout.Column, "kumsal", 0xE08A2C) },
            { "Lorien", new MagazineBrand("Bağırmaz ama duyulur.", MagazineLayout.Photo, "bilek", 0x7A5230) },
            { "Timeks", new MagazineBrand("Düşür, al, tak. Çalışıyor.", MagazineLayout.Column, "tezgah", 0x35694B) },
            { "Dizel", new MagazineBrand("Kol kası bedava.", MagazineLayout.Photo, "yagmur", 0xA33327) },
            { "Hamilten", new MagazineBrand("Dağda, bayırda, bakkalda.", MagazineLayout.Photo, "zirve", 0xC8602A) },
            { "Kissot", new MagazineBrand("Damatlığın son düğmesi.", MagazineLayout.Column, "takim", 0x2C3E63) },
            { "Mango", new MagazineBrand("Pilot değilsen de kimse sormaz.", MagazineLayout.Photo, "serim", 0x8A6A2F) },
            { "Versene", new MagazineBrand("Sade seven öbür sayfaya geçsin.", MagazineLayout.Column, "vitrin", 0x9C1F3F) },
            { "Tagg", new MagazineBrand("Trafikte dursan da yarışta gibi.", MagazineLayout.Photo, "direksiyon", 0xB02A2A) },
            { "Shortines", new MagazineBrand("Acelesi olmayana.", MagazineLayout.Photo, "bogaz", 0x5B4A8A) },
            { "Psi", new MagazineBrand("Yukarıda da aynı saat.", MagazineLayout.Poster, "uzay", 0x101B3A) },
            { "Cartir", new MagazineBrand("Kutusunu da saklarsın.", MagazineLayout.Column, "kutu", 0x8E1B2E) },
            { "Roler", new MagazineBrand("Sıra sende. Beş gün sonra.", MagazineLayout.Poster, "perde", 0x3A1420) },
            { "Ad", new MagazineBrand("Sekiz köşe, sıfır tevazu.", MagazineLayout.Poster, "izgara", 0x20303F) },
            { "Petek", new MagazineBrand("Torununa bırakırsın, o da torununa.", MagazineLayout.Photo, "makro", 0x6B4A1E) },
        };

        private static readonly MagazineBrand Plain = new MagazineBrand("Yeni geldi.", MagazineLayout.Photo, "vitrin", 0x4A4F63);

        public static MagazineBrand Style(string brand)
        {
            MagazineBrand b;
            return brand != null && Brands.TryGetValue(brand, out b) ? b : Plain;
        }

        /// <summary>Kaçıncı sayı: her oyun ayında yeni kapak.</summary>
        public static int Issue(int day) => Calendar.MonthNumber(day) + 1;

        /// <summary>
        /// Sayfalar: kapak, içindekiler, markalar (kataloğun sırasıyla ucuzdan pahalıya), ustanın köşesi orta sınıfın
        /// başında, sonda bu sayının dükkânı ve sipariş fişi.
        /// </summary>
        public static List<MagazinePage> Build()
        {
            var pages = new List<MagazinePage>
            {
                new MagazinePage { Kind = MagazinePageKind.Cover },
                new MagazinePage { Kind = MagazinePageKind.Contents },
            };
            var brands = new List<string>();
            var models = new Dictionary<string, List<WatchModel>>();
            foreach (var m in Catalog.Models)
            {
                if (!Dealer.Sells(m)) continue;
                List<WatchModel> list;
                if (!models.TryGetValue(m.Brand, out list))
                {
                    models[m.Brand] = list = new List<WatchModel>();
                    brands.Add(m.Brand);
                }
                list.Add(m);
            }
            bool guide = false;
            foreach (string brand in brands)
            {
                var list = models[brand];
                var section = list[0].Tier;
                if (!guide && section > WatchTier.Ekonomik)
                {
                    guide = true;
                    pages.Add(new MagazinePage { Kind = MagazinePageKind.Guide });
                }
                // Beş model 3 + 2 bölünür: devam sayfasında tek saat kalmasın
                int first = list.Count == PerPage + 1 ? PerPage - 1 : PerPage;
                for (int i = 0; i < list.Count;)
                {
                    var page = new MagazinePage { Kind = i == 0 ? MagazinePageKind.Brand : MagazinePageKind.More, Brand = brand, Section = section };
                    int n = i == 0 ? first : PerPage;
                    while (n-- > 0 && i < list.Count) page.Models.Add(list[i++]);
                    pages.Add(page);
                }
            }
            pages.Add(new MagazinePage { Kind = MagazinePageKind.Shop });
            pages.Add(new MagazinePage { Kind = MagazinePageKind.Slip });
            return pages;
        }

        /// <summary>Kapaktaki ayın saati: orta sınıf ve üstünden her ay başka biri.</summary>
        public static WatchModel Star(int day)
        {
            var list = new List<WatchModel>();
            foreach (var m in Catalog.Models)
                if (Dealer.Sells(m) && m.Tier >= WatchTier.OrtaSegment) list.Add(m);
            return list[(Issue(day) * 17 + 5) % list.Count];
        }

        /// <summary>Saatin altındaki kısa künye: "Otomatik · Çelik bilezik".</summary>
        public static string Spec(WatchModel m)
        {
            string type = m.Style.Digital ? "Dijital" : Fakes.IsHandWound(m) ? "Kurmalı" : Fakes.IsAutomatic(m) ? "Otomatik" : "Pilli";
            foreach (var c in Trends.CategoriesOf(m))
                if (c != WatchCategory.Dijital) return type + " · " + Trends.Label(c);
            return type;
        }

        /// <summary>"Bu sayının dükkânı" söyleşisi: soru ve cevap, oyuncunun kendi defterinden.</summary>
        public static string[][] Interview(ShopGame g)
        {
            var s = g.State.stats;
            return new[]
            {
                new[]
                {
                    "Bugüne kadar kaç saat sattın?",
                    s.watchesSold == 0 ? "Daha yeni açtım. İlk müşteriyi kapıda bekliyorum." : s.watchesSold + " tane. Hepsi güle güle kullansın.",
                },
                new[]
                {
                    "En iyi satışın?",
                    s.bestSale <= 0 ? "Onu bir sonraki sayıda konuşalım." : Money.Format(s.bestSale) + ". O gece uyku tutmadı.",
                },
                new[]
                {
                    "Hiç sahteci yakaladın mı?",
                    s.fakesCaught == 0 ? "Henüz yok ama büyütecim cebimde." : s.fakesCaught + " tane. Harfi yanlış yazanı kapıda tanırım.",
                },
                new[] { "Bu işin sırrı ne?", "Çay. Önce çay, sonra pazarlık." },
            };
        }
    }
}
