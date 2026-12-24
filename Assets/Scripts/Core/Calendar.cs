using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Günün havası. Tohum + günden hesaplanır; telefondaki takvimde birkaç gün önceden görünür.</summary>
    public enum Weather
    {
        Gunesli = 0,
        Bulutlu = 1,
        Yagmurlu = 2, // daha az ama daha ciddi müşteri
        Karli = 3,    // dükkân erken kapanır: az müşteri
    }

    /// <summary>Özel gün: Sevgililer Günü, Anneler Günü... Birkaç gün öncesinden hediye alışverişi başlar.</summary>
    public sealed class SpecialDay
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;
        public readonly int Month;            // 0 = Ocak
        public readonly int Date;             // ayın günü (1..Calendar.MonthLength)
        public readonly int LeadDays;         // kaç gün öncesinden hediye arayanlar gelir
        public readonly double CustomerFactor; // o gün (ve hediye sezonunda) müşteri çarpanı
        public readonly bool Gift;            // hediye günü mü (hediye paketi isteyenler)
        public readonly WatchCategory[] Categories; // daha çok satan saatler

        public SpecialDay(string id, string name, string description, string icon, int month, int date, int leadDays,
            double customerFactor, bool gift, params WatchCategory[] categories)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Month = month;
            Date = date;
            LeadDays = leadDays;
            CustomerFactor = customerFactor;
            Gift = gift;
            Categories = categories ?? new WatchCategory[0];
        }

        public bool Likes(WatchModel model)
        {
            foreach (var c in Categories)
                if (Trends.Matches(model, c)) return true;
            return false;
        }
    }

    /// <summary>Takvimde gösterilen bir olay.</summary>
    public enum CalendarKind
    {
        Special = 0,
        GiftSeason = 1,
        Fair = 2,
        Competition = 3,
        FleaMarket = 4,
        MasterVisit = 5,
        OrderDeadline = 6,
        Trend = 7,
        Hall = 8,
        Return = 9,   // setten dönen saat, biten kule, bayiden gelen saat
        Rent = 10,    // pazar: dükkânların haftalık kirası
        Loan = 11,    // kredinin son ödeme günü
        Service = 12, // servise bırakılan saatlerin teslimi
        Show = 13,    // televizyonda "Kaç Para Eder?"
        Brand = 14,   // televizyonda "Hangi Marka?"
    }

    public sealed class CalendarEntry
    {
        public int Day;
        public CalendarKind Kind;
        public string Id;      // özel günde SpecialDay.Id (resmi için)
        public string Title;
        public string Detail;
        public string Icon;
    }

    /// <summary>
    /// Oyunun takvimi. Bir ay 28 gündür (4 hafta): her ay pazartesiyle başlar, takvim sayfası 4 satır olur.
    /// Oyun 1 Şubat pazartesi başlar. Hava, özel günler, saat fuarı, tamirci yarışması, bit pazarı ve
    /// ustanın ziyareti tohum + günden hesaplanır (kayda yazılmaz).
    /// </summary>
    public static class Calendar
    {
        public const int MonthLength = 28;
        public const int StartMonth = 1;      // Şubat
        public const int ForecastDays = 6;    // hava tahmini bugünden kaç gün ilerisini gösterir

        private const int SaltWeather = 30;
        private const int SaltMonthPlan = 31;
        private const int SaltShow = 32;
        private const int SaltBrand = 33;

        public static readonly string[] MonthNames =
            { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };

        public static readonly string[] ShortWeekdays = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };

        // İklim: ay ay kar, yağmur ve bulut olasılıkları
        private static readonly double[] Snow = { 0.22, 0.18, 0.07, 0, 0, 0, 0, 0, 0, 0, 0.04, 0.14 };
        private static readonly double[] Rain = { 0.18, 0.18, 0.22, 0.2, 0.14, 0.08, 0.04, 0.05, 0.1, 0.18, 0.24, 0.22 };
        private static readonly double[] Cloud = { 0.3, 0.3, 0.28, 0.25, 0.2, 0.15, 0.1, 0.1, 0.18, 0.25, 0.3, 0.3 };

        // ------------------------------------------------------------------
        //  Tarih
        // ------------------------------------------------------------------

        /// <summary>Oyunun başından beri kaçıncı ay (0'dan).</summary>
        public static int MonthNumber(int day) => Math.Max(0, day - 1) / MonthLength;

        /// <summary>Ayın adı için indeks (0 = Ocak).</summary>
        public static int MonthOf(int day) => (StartMonth + MonthNumber(day)) % 12;

        /// <summary>Ayın kaçı (1..28).</summary>
        public static int DateOf(int day) => Math.Max(0, day - 1) % MonthLength + 1;

        public static int FirstDayOfMonth(int monthNumber) => monthNumber * MonthLength + 1;

        public static string MonthName(int day) => MonthNames[MonthOf(day)];

        /// <summary>"14 Şubat"</summary>
        public static string DateText(int day) => DateOf(day) + " " + MonthName(day);

        /// <summary>"14 Şubat Pazartesi"</summary>
        public static string LongDate(int day) => DateText(day) + " " + DayEvents.WeekdayName(day);

        /// <summary>Bugüne göre: "bugün", "yarın", "3 gün sonra".</summary>
        public static string Relative(int day, int today)
        {
            int d = day - today;
            if (d == 0) return "bugün";
            if (d == 1) return "yarın";
            if (d < 0) return -d + " gün önce";
            return d + " gün sonra";
        }

        // ------------------------------------------------------------------
        //  Hava
        // ------------------------------------------------------------------

        public static Weather WeatherOn(int seed, int day)
        {
            if (day <= 2) return Weather.Gunesli;
            int m = MonthOf(day);
            double r = Rng.For(seed, day, SaltWeather).NextDouble();
            if (r < Snow[m]) return Weather.Karli;
            r -= Snow[m];
            if (r < Rain[m]) return Weather.Yagmurlu;
            r -= Rain[m];
            return r < Cloud[m] ? Weather.Bulutlu : Weather.Gunesli;
        }

        public static string WeatherName(Weather w)
        {
            switch (w)
            {
                case Weather.Bulutlu: return "Bulutlu";
                case Weather.Yagmurlu: return "Yağmurlu";
                case Weather.Karli: return "Karlı";
                default: return "Güneşli";
            }
        }

        public static string WeatherIcon(Weather w)
        {
            switch (w)
            {
                case Weather.Bulutlu: return "cloud";
                case Weather.Yagmurlu: return "rain";
                case Weather.Karli: return "snow";
                default: return "sun";
            }
        }

        private static readonly string[] Seasons = { "kis", "ilkbahar", "yaz", "sonbahar" };
        private static readonly string[] WeatherIds = { "gunesli", "bulutlu", "yagmurlu", "karli" };

        /// <summary>Günün mevsim ve havasının resmi (Art/Calendar/kis_karli gibi).</summary>
        public static string SceneOf(int day, Weather w) => Seasons[(MonthOf(day) + 1) / 3 % 4] + "_" + WeatherIds[(int)w];

        /// <summary>Müşteri sayısı çarpanı: yağmurda az, karda dükkân erken kapanır.</summary>
        public static double WeatherCustomers(Weather w) =>
            w == Weather.Yagmurlu ? 0.72 : w == Weather.Karli ? 0.55 : 1.0;

        /// <summary>Yağmurda gelen müşteri gerçekten almaya/satmaya gelmiştir: daha cömert, daha sabırlı.</summary>
        public static double WeatherWillingness(Weather w) => w == Weather.Yagmurlu ? 0.06 : w == Weather.Karli ? 0.03 : 0;

        public static int WeatherPatience(Weather w) => w == Weather.Yagmurlu ? 1 : 0;

        /// <summary>Alıcının pazarlık etme olasılığı (normalde %55).</summary>
        public static double HagglerChance(Weather w) => w == Weather.Yagmurlu ? 0.35 : 0.55;

        public static bool IsBad(Weather w) => w == Weather.Yagmurlu || w == Weather.Karli;

        /// <summary>Sabah notu için kısa açıklama.</summary>
        public static string WeatherNote(Weather w)
        {
            switch (w)
            {
                case Weather.Yagmurlu: return "Yağmur yağıyor: az müşteri gelir ama gelenler ciddi, daha az pazarlık eder.";
                case Weather.Karli: return "Kar yağıyor! Yollar kapanmadan dükkân erken kapanır, müşteri az olur.";
                case Weather.Bulutlu: return "Hava kapalı ama yağmur yok.";
                default: return "Hava güzel, çarşı hareketli.";
            }
        }

        /// <summary>Telefonun saati: karlı günde dükkân 16:00'da kapanır.</summary>
        public static int ClosingHour(Weather w) => w == Weather.Karli ? 16 : 18;

        // ------------------------------------------------------------------
        //  Özel günler
        // ------------------------------------------------------------------

        public static readonly IReadOnlyList<SpecialDay> SpecialDays = new List<SpecialDay>
        {
            new SpecialDay("sevgililer", "Sevgililer Günü", "Herkes sevgilisine hediye arıyor: şık, deri kayışlı ve altın saatler kapışılır.",
                "heart", 1, 14, 4, 1.25, true, WatchCategory.DeriKayis, WatchCategory.AltinKasa),
            new SpecialDay("kadinlar", "Kadınlar Günü", "Annelere, eşlere, kızlara hediye: altın kasalı ve deri kayışlı saatler.",
                "sparkle", 2, 8, 3, 1.15, true, WatchCategory.AltinKasa, WatchCategory.DeriKayis),
            new SpecialDay("bayram", "Ramazan Bayramı", "Bayram harçlıkları cepte! Çelik bilezikli ve dijital saatler çok satar.",
                "star", 3, 21, 4, 1.3, true, WatchCategory.CelikBilezik, WatchCategory.Dijital),
            new SpecialDay("anneler", "Anneler Günü", "Anneler Günü hediyesi: altın kasalı ve deri kayışlı saatler.",
                "heart", 4, 14, 4, 1.25, true, WatchCategory.AltinKasa, WatchCategory.DeriKayis),
            new SpecialDay("babalar", "Babalar Günü", "Babalara saat hediye edilir: kronograf, pilot ve çelik bilezikli saatler.",
                "gift", 5, 21, 4, 1.25, true, WatchCategory.Kronograf, WatchCategory.Pilot, WatchCategory.CelikBilezik),
            new SpecialDay("mezuniyet", "Mezuniyet Sezonu", "Mezun olanlara ilk saatleri: dalgıç ve dijital saatler moda.",
                "flag", 6, 7, 4, 1.2, true, WatchCategory.Dalgic, WatchCategory.Dijital),
            new SpecialDay("kurban", "Kurban Bayramı", "Bayramlaşma telaşı: çelik bilezikli ve deri kayışlı saatler hediye edilir.",
                "star", 7, 18, 3, 1.2, true, WatchCategory.CelikBilezik, WatchCategory.DeriKayis),
            new SpecialDay("okul", "Okula Dönüş", "Okullar açılıyor: öğrencilere dayanıklı dijital ve dalgıç saatler.",
                "info", 8, 10, 3, 1.15, true, WatchCategory.Dijital, WatchCategory.Dalgic),
            new SpecialDay("ogretmenler", "Öğretmenler Günü", "Öğretmenlere zarif bir hediye: deri kayışlı saatler.",
                "chat", 10, 24, 3, 1.15, true, WatchCategory.DeriKayis),
            new SpecialDay("efsane", "Efsane Cuma", "Büyük indirim günü! Kalabalık ama herkes pazarlıkçı.",
                "tag", 10, 26, 0, 1.45, false),
            new SpecialDay("yilbasi", "Yılbaşı", "Yılbaşı hediyesi telaşı: her türlü saat satar, çarşı ana baba günü.",
                "gift", 11, 28, 6, 1.35, true,
                WatchCategory.Dalgic, WatchCategory.Kronograf, WatchCategory.Pilot, WatchCategory.AltinKasa,
                WatchCategory.Dijital, WatchCategory.DeriKayis, WatchCategory.CelikBilezik),
        };

        public static SpecialDay GetSpecial(string id)
        {
            foreach (var s in SpecialDays)
                if (s.Id == id) return s;
            return null;
        }

        /// <summary>Tam o gün olan özel gün (yoksa null).</summary>
        public static SpecialDay SpecialOn(int day)
        {
            int m = MonthOf(day), d = DateOf(day);
            foreach (var s in SpecialDays)
                if (s.Month == m && s.Date == d) return s;
            return null;
        }

        /// <summary>Bugün ya da birkaç gün sonraki hediye günü (hediye sezonu). daysLeft: 0 ise bugün.</summary>
        public static SpecialDay GiftSeason(int day, out int daysLeft)
        {
            daysLeft = 0;
            for (int ahead = 0; ahead <= 6; ahead++)
            {
                var s = SpecialOn(day + ahead);
                if (s != null && s.Gift && ahead <= s.LeadDays)
                {
                    daysLeft = ahead;
                    return s;
                }
            }
            return null;
        }

        /// <summary>Bugün geçerli müşteri çarpanı (özel gün ve hediye sezonu; sezonda yarı etki).</summary>
        public static double SpecialCustomers(int day)
        {
            var today = SpecialOn(day);
            if (today != null) return today.CustomerFactor;
            int left;
            var season = GiftSeason(day, out left);
            return season != null ? 1 + (season.CustomerFactor - 1) * 0.5 : 1.0;
        }

        /// <summary>Hediye arayan alıcı olasılığı.</summary>
        public static double GiftChance(int day)
        {
            int left;
            var season = GiftSeason(day, out left);
            if (season == null) return 0.08;
            return left == 0 ? 0.65 : 0.45;
        }

        /// <summary>Bugünün özel günü ya da hediye sezonundaki günü (kategoriler için).</summary>
        public static SpecialDay ActiveSpecial(int day)
        {
            var s = SpecialOn(day);
            if (s != null) return s;
            int left;
            return GiftSeason(day, out left);
        }

        // ------------------------------------------------------------------
        //  Aylık olaylar
        // ------------------------------------------------------------------

        private static Rng MonthRng(int seed, int monthNumber) => Rng.For(seed, monthNumber + 1, SaltMonthPlan);

        /// <summary>Fuarın olduğu hafta (ayın 2. ya da 3. hafta sonu).</summary>
        private static int FairWeek(int seed, int monthNumber) => MonthRng(seed, monthNumber).NextInt(1, 3);

        /// <summary>Saat fuarının ilk günü (cumartesi); fuar pazar günü de sürer.</summary>
        public static int FairStart(int seed, int monthNumber) => FirstDayOfMonth(monthNumber) + 7 * FairWeek(seed, monthNumber) + 5;

        public static bool IsFairDay(int seed, int day)
        {
            int start = FairStart(seed, MonthNumber(day));
            return day == start || day == start + 1;
        }

        /// <summary>Tamirci yarışması: fuar haftası dışında bir çarşamba.</summary>
        public static int CompetitionDay(int seed, int monthNumber)
        {
            var rng = MonthRng(seed, monthNumber);
            int fair = rng.NextInt(1, 3);
            int week = rng.NextInt(1, 3);
            if (week == fair) week = 3;
            return FirstDayOfMonth(monthNumber) + 7 * week + 2;
        }

        public static bool IsCompetitionDay(int seed, int day) => CompetitionDay(seed, MonthNumber(day)) == day;

        /// <summary>Bit pazarı: ayın ilk ve son pazarı (fuar hafta sonlarıyla çakışmaz).</summary>
        public static bool IsFleaMarketDay(int day)
        {
            if (day <= 1) return false;
            int d = DateOf(day);
            return d == 7 || d == 28;
        }

        /// <summary>Ünlü ustanın dükkâna uğradığı gün (ayda bir perşembe; ilk ay en erken 2. hafta).</summary>
        public static int MasterVisitDay(int seed, int monthNumber)
        {
            var rng = MonthRng(seed, monthNumber);
            rng.NextInt(1, 3);
            rng.NextInt(1, 3);
            int week = rng.NextInt(monthNumber == 0 ? 1 : 0, 4);
            return FirstDayOfMonth(monthNumber) + 7 * week + 3;
        }

        public static bool IsMasterVisitDay(int seed, int day) => MasterVisitDay(seed, MonthNumber(day)) == day;

        /// <summary>"Kaç Para Eder?" yayını: ayda bir salı, yarışma haftası dışında (ilk ay en erken 2. hafta).</summary>
        public static int ShowDay(int seed, int monthNumber)
        {
            int first = FirstDayOfMonth(monthNumber);
            int busy = (CompetitionDay(seed, monthNumber) - first) / 7;
            var rng = Rng.For(seed, monthNumber + 1, SaltShow);
            int from = monthNumber == 0 ? 1 : 0;
            int week = rng.NextInt(from, 3);
            if (week >= busy) week++;
            return first + 7 * week + 1;
        }

        public static bool IsShowDay(int seed, int day) => ShowDay(seed, MonthNumber(day)) == day;

        /// <summary>"Hangi Marka?" yayını: ayda bir salı, yarışmanın ve öteki yayının haftaları dışında.</summary>
        public static int BrandDay(int seed, int monthNumber)
        {
            int first = FirstDayOfMonth(monthNumber);
            int cup = (CompetitionDay(seed, monthNumber) - first) / 7, show = (ShowDay(seed, monthNumber) - first) / 7;
            var free = new List<int>();
            for (int w = monthNumber == 0 ? 1 : 0; w < 4; w++) if (w != cup && w != show) free.Add(w);
            return first + 7 * free[Rng.For(seed, monthNumber + 1, SaltBrand).NextInt(0, free.Count)] + 1;
        }

        public static bool IsBrandDay(int seed, int day) => BrandDay(seed, MonthNumber(day)) == day;

        /// <summary>from..to (dahil) arasındaki sabit takvim olayları: özel günler, fuar, yarışma, bit pazarı, usta, yayın.</summary>
        public static List<CalendarEntry> Entries(int seed, int from, int to)
        {
            var list = new List<CalendarEntry>();
            for (int day = Math.Max(1, from); day <= to; day++)
            {
                var s = SpecialOn(day);
                if (s != null)
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Special, Id = s.Id, Title = s.Name, Detail = s.Description, Icon = s.Icon,
                    });
                if (IsFairDay(seed, day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Fair,
                        Title = day == FairStart(seed, MonthNumber(day)) ? "Saat Fuarı (2 gün)" : "Saat Fuarı (son gün)",
                        Detail = "Haritada fuar alanı açılır: stant stant gez, fuar fiyatına saat al.", Icon = "tent",
                    });
                if (IsCompetitionDay(seed, day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Competition, Title = "Tamirciler Kupası",
                        Detail = "Sekiz usta, eleme ağacı, tek kupa. Sabah dükkânı açmadan katıl; birincilik kalıcı itibar getirir.",
                        Icon = "trophy",
                    });
                if (IsFleaMarketDay(day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.FleaMarket, Title = "Bit Pazarı",
                        Detail = "Tezgâhlar çoğu hurda ama dikkatli bakan değerli saat bulabilir.", Icon = "search",
                    });
                if (IsMasterVisitDay(seed, day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.MasterVisit, Title = "Usta Ziyareti",
                        Detail = "Hikmet Usta seni tezgâhına çağırıyor: önce teşhis, sonra tamir. 3 yıldıza mühür ve hediye!", Icon = "wrench",
                    });
                if (IsShowDay(seed, day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Show, Title = PriceShow.Title,
                        Detail = PriceShow.Channel + " canlı yayını: beş saatin fiyatını tahmin et, rakiplerini geç. Kazanan ünlü olur.", Icon = "play",
                    });
                if (IsBrandDay(seed, day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Brand, Title = BrandShow.Title,
                        Detail = PriceShow.Channel + " canlı yayını: markası saklanan beş saati tanı. Ne kadar erken bilirsen o kadar çok puan.", Icon = "play",
                    });
                if (Property.IsSunday(day))
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Hall, Title = "Mezat Salonu",
                        Detail = "Haritadaki salonda ekspertizli, kutulu saatler satılır. Son parça hep hikâyeli.", Icon = "gavel",
                    });
            }
            return list;
        }
    }
}
