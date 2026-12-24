using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Takvim (hava, özel günler, hediye paketi), hırsızlık (gece soygunu, kasa, sigorta, yankesici, çalıntı mal),
    /// müşteri hafızası, ünlü müşteri, saat fuarı, bit pazarı, usta sınavı, tamirci yarışması, dükkân görünüşü ve
    /// başarımlar.
    /// </summary>
    public sealed partial class ShopGame
    {
        private const int SaltNight = 40;
        private const int SaltFootage = 17800;
        private const int SaltRaid = 41;
        private const int SaltCelebrity = 42;
        private const int SaltFair = 43;
        private const int SaltFlea = 44;
        private const int SaltExam = 45;
        private const int SaltCompetition = 46;
        private const int SaltStolenLot = 47;
        private const int SaltChase = 48;
        private const int SaltRegularBase = 5000;

        public const int GiftBoxPack = 5;
        public const long GiftBoxPackCost = 100;

        /// <summary>Yeni bir başarım açıldığında (arayüz kutlama gösterir).</summary>
        public event Action<AchievementDef> AchievementUnlocked;

        // =====================================================================
        //  Takvim ve hava
        // =====================================================================

        public Weather TodayWeather => Calendar.WeatherOn(State.seed, State.day);

        public Weather WeatherOn(int day) => Calendar.WeatherOn(State.seed, day);

        /// <summary>Tam bugün olan özel gün (yoksa null).</summary>
        public SpecialDay TodaySpecial => Calendar.SpecialOn(State.day);

        /// <summary>Bugün ya da yakında olan hediye günü (yoksa null).</summary>
        public SpecialDay UpcomingGiftDay(out int daysLeft) => Calendar.GiftSeason(State.day, out daysLeft);

        public int MonthNumber => Calendar.MonthNumber(State.day);

        /// <summary>
        /// Takvim uygulamasındaki olaylar: sabit olaylar + kira ve kredi günleri, sipariş ve servis teslimleri, yoldaki
        /// saatler + gündemdeki trendler.
        /// </summary>
        public List<CalendarEntry> CalendarEntries(int from, int to)
        {
            var list = Calendar.Entries(State.seed, from, to);
            var order = ActiveOrder;
            if (order != null && order.LastDay >= from && order.LastDay <= to)
                list.Add(new CalendarEntry
                {
                    Day = order.LastDay, Kind = CalendarKind.OrderDeadline, Title = "Sipariş son gün",
                    Detail = order.name + ": " + Orders.Summary(order) + " (" + Money.Format(order.reward) + ")", Icon = "star",
                });
            var bulk = ActiveBulk;
            if (bulk != null && bulk.LastDay >= from && bulk.LastDay <= to)
                list.Add(new CalendarEntry
                {
                    Day = bulk.LastDay, Kind = CalendarKind.OrderDeadline, Title = "Toplu sipariş son gün",
                    Detail = bulk.company + ": " + bulk.count + " adet \"" + bulk.design + "\"", Icon = "box",
                });
            var film = FilmAway;
            if (film != null && film.backDay >= from && film.backDay <= to)
                list.Add(new CalendarEntry
                {
                    Day = film.backDay, Kind = CalendarKind.Return, Title = "Saatin setten dönüyor",
                    Detail = "\"" + film.title + "\" çekimleri bitiyor.", Icon = "camera",
                });
            if (State.tower.Stage == TowerStage.Building && State.tower.readyDay >= from && State.tower.readyDay <= to)
                list.Add(new CalendarEntry
                {
                    Day = State.tower.readyDay, Kind = CalendarKind.Return, Title = "Kule bitiyor", Detail = TowerName + " açılışa hazır olacak.", Icon = "clock",
                });
            AddDueDays(list, from, to);
            foreach (var t in VisibleTrends)
                for (int d = Math.Max(from, t.startDay); d <= Math.Min(to, t.endDay); d++)
                    list.Add(new CalendarEntry
                    {
                        Day = d, Kind = CalendarKind.Trend, Title = Trends.Name(t.Category) + " +%" + t.percent,
                        Detail = Trends.Headline(t), Icon = Trends.Icon(t.Category),
                    });
            list.Sort((a, b) => a.Day != b.Day ? a.Day.CompareTo(b.Day) : a.Kind.CompareTo(b.Kind));
            return list;
        }

        /// <summary>Ödeme ve teslim günleri: kira, kredi, servis müşterileri, bayiden gelen saatler.</summary>
        private void AddDueDays(List<CalendarEntry> list, int from, int to)
        {
            for (int day = Math.Max(from, State.day); day <= to; day++)
            {
                if (!Property.IsSunday(day)) continue;
                long rent = RentOn(day);
                if (rent > 0)
                    list.Add(new CalendarEntry
                    {
                        Day = day, Kind = CalendarKind.Rent, Title = "Kira günü",
                        Detail = "Akşam dükkânların haftalık kirası kasadan çıkar: " + Money.Format(rent) + ".", Icon = "shop",
                    });
            }
            if (State.bankDebt > 0 && LoanDueDay >= from && LoanDueDay <= to)
                list.Add(new CalendarEntry
                {
                    Day = LoanDueDay, Kind = CalendarKind.Loan, Title = "Kredinin son günü",
                    Detail = Money.Format(State.bankDebt) + " borcu kapatmazsan bankadan " + Bank.CollectorName + " gelir.", Icon = "bank",
                });
            var pickups = new SortedDictionary<int, int>();
            foreach (var job in State.serviceJobs)
            {
                int day = Math.Max(job.pickupDay, job.dueDay);
                if (day < from || day > to || day < State.day) continue;
                int n;
                pickups.TryGetValue(day, out n);
                pickups[day] = n + 1;
            }
            foreach (var p in pickups)
                list.Add(new CalendarEntry
                {
                    Day = p.Key, Kind = CalendarKind.Service, Title = "Servis teslimi",
                    Detail = p.Value == 1 ? "Bir müşteri bakıma bıraktığı saati almaya gelecek." : p.Value + " müşteri bakıma bıraktığı saatini almaya gelecek.",
                    Icon = "wrench",
                });
            foreach (var o in State.dealerOrders)
                if (o.Status == DealerOrderStatus.OnTheWay && o.Model != null && o.arriveDay >= from && o.arriveDay <= to)
                    list.Add(new CalendarEntry
                    {
                        Day = o.arriveDay, Kind = CalendarKind.Return, Title = "Bayiden saat geliyor",
                        Detail = o.Model.FullName + ", sıfır ve kutulu.", Icon = "truck",
                    });
        }

        /// <summary>O pazar akşamı ödenecek kira (bu hafta için kesin, sonrakiler için bugünkü kiralarla).</summary>
        private long RentOn(int sunday)
        {
            if (sunday - State.day < 7) return RentDueThisWeek;
            long sum = 0;
            foreach (var shop in State.shops)
                if (!shop.owned) sum += shop.hikeRent > 0 ? shop.hikeRent : shop.weeklyRent;
            return sum;
        }

        /// <summary>Bugünkü olay; kötü havada sokak festivali ve turist kafilesi olmaz.</summary>
        private DayEvent EventFor(int day)
        {
            var e = DayEvents.For(State.seed, day);
            if (Calendar.IsBad(Calendar.WeatherOn(State.seed, day)) && (e.Id == "festival" || e.Id == "turist")) return DayEvents.All[0];
            return e;
        }

        /// <summary>Bugün hediye arayan alıcı olasılığı.</summary>
        private double GiftChanceToday => Math.Max(Calendar.GiftChance(State.day), TodayEvent.Id == "hediye" ? 0.4 : 0);

        // =====================================================================
        //  Hediye paketi
        // =====================================================================

        /// <summary>Hediye paketi için müşterinin fazladan ödediği.</summary>
        public static long GiftWrapBonus(long price) => Math.Max(30, Math.Min(3_000, Money.RoundNice(price * 0.06)));

        /// <summary>Az önce satılan saat hediye paketi yapılabilir mi?</summary>
        public bool CanGiftWrap
        {
            get
            {
                var n = _current;
                return n != null && n.State == DealState.Deal && !n.PlayerBuys && n.Customer.Gift && !n.Wrapped
                       && Phase == DayPhase.Open;
            }
        }

        public ActionResult BuyGiftBoxes()
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (State.money < GiftBoxPackCost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(GiftBoxPackCost) + ").");
            State.money -= GiftBoxPackCost;
            State.today.other -= GiftBoxPackCost;
            State.giftBoxes += GiftBoxPack;
            NotifyChanged();
            return ActionResult.Success(GiftBoxPack + " hediye kutusu alındı. Stok: " + State.giftBoxes);
        }

        /// <summary>Satılan saati hediye paketi yap: müşteri biraz fazla öder, memnun ayrılır.</summary>
        public ActionResult GiftWrap()
        {
            var n = _current;
            if (!CanGiftWrap) return ActionResult.Fail("Paketlenecek bir hediye yok.");
            if (State.giftBoxes <= 0) return ActionResult.Fail("Hediye kutun kalmadı! Toptancının atölye bölümünde satılıyor.");
            long bonus = GiftWrapBonus(n.FinalPrice);
            State.giftBoxes--;
            State.money += bonus;
            State.today.revenue += bonus;
            State.today.profit += bonus;
            State.stats.totalRevenue += bonus;
            State.stats.totalProfit += bonus;
            State.stats.giftWraps++;
            n.Wrapped = true;
            n.FinalPrice += bonus;
            n.Line = Dialogue.GiftWrappedLine(n.Rng);
            n.ResultText += " Hediye paketi: +" + Money.Format(bonus) + ".";
            if (n.Customer.Regular != null) n.Customer.Regular.mood = 1;
            NotifyChanged();
            return ActionResult.Success("Kurdeleli paket hazır! Müşteri " + Money.Format(bonus) + " fazla ödedi.");
        }

        // =====================================================================
        //  Haberler (sabah notu ve telefon)
        // =====================================================================

        private void AddNews(string title, string body, bool bad, string icon)
        {
            State.news.Add(new NewsItem { day = State.day, title = title, body = body, bad = bad, icon = icon });
            if (State.news.Count > MaxNews) State.news.RemoveAt(0);
        }

        private const int MaxNews = 20;

        /// <summary>Takvimdeki gazete: en yenisi başta; aynı haber her gün çıktıysa tek haber olur ("4 gündür").</summary>
        public List<NewsStory> NewsStories()
        {
            var stories = new List<NewsStory>();
            for (int i = State.news.Count - 1; i >= 0; i--)
            {
                var n = State.news[i];
                var same = stories.Find(s => s.Item.title == n.title && s.Item.body == n.body && s.FirstDay - n.day <= 1);
                if (same == null) stories.Add(new NewsStory { Item = n, FirstDay = n.day });
                else same.FirstDay = n.day;
            }
            return stories;
        }

        /// <summary>Bugünün haberleri (gece soygunu, polis baskını, kayıp mal ilanı...), önce kötüler.</summary>
        public List<NewsItem> TodayNews
        {
            get
            {
                var list = State.news.FindAll(n => n.day == State.day);
                list.Sort((a, b) => b.bad.CompareTo(a.bad));
                return list;
            }
        }

        // =====================================================================
        //  Sigorta ve gece soygunu
        // =====================================================================

        /// <summary>Gece kasaya kilitlenen saat sayısı (aktif dükkânın kasaları).</summary>
        public int SafeSlots => (int)Math.Round(Furniture.Total(ActiveShop, FurnitureEffect.Safe));

        public int SecurityLevel => ActiveShop.Level(UpgradeType.Guvenlik);

        /// <summary>Bu gece hırsız girme olasılığı (arayüzde risk göstergesi).</summary>
        public double RobberyRisk
        {
            get
            {
                long exposed = 0;
                var locked = Security.Locked(State.inventory, SafeSlots);
                foreach (var w in State.inventory) if (!locked.Contains(w)) exposed += w.MarketValue;
                if (exposed <= 0) return 0;
                return Security.RobberyChance(ActiveDistrict, SecurityLevel, StockMarketValue);
            }
        }

        /// <summary>Bir saatin sigorta primi: piyasa değerinin %10'u, bir kerelik.</summary>
        public long InsurancePremium(WatchItem watch) => watch == null ? 0 : Security.Premium(watch.MarketValue);

        public int InsuredCount => State.inventory.FindAll(w => w.insured).Count;

        public long InsuredValue
        {
            get
            {
                long v = 0;
                foreach (var w in State.inventory) if (w.insured) v += w.MarketValue;
                return v;
            }
        }

        /// <summary>Gece kasaya girmeyen (hırsıza açık) saatlerin piyasa değeri.</summary>
        public long ExposedStockValue
        {
            get
            {
                var locked = Security.Locked(State.inventory, SafeSlots);
                long v = 0;
                foreach (var w in State.inventory)
                    if (!locked.Contains(w)) v += w.MarketValue;
                return v;
            }
        }

        /// <summary>Saati Zaman Bank'ta sigortala: piyasa değerinin %10'u bir kerede ödenir.</summary>
        public ActionResult InsureWatch(int watchId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            if (watch.insured) return ActionResult.Fail("Bu saat zaten sigortalı.");
            long premium = InsurancePremium(watch);
            if (State.money < premium) return ActionResult.Fail("Prim için " + Money.Format(premium) + " gerekiyor.");
            State.money -= premium;
            State.today.other -= premium;
            watch.insured = true;
            NotifyChanged();
            return ActionResult.Success(watch.Model.FullName + " sigortalandı (" + Money.Format(premium) +
                                        "). Çalınırsa %70'i ödenir.");
        }

        /// <summary>Vitrindeki sigortasız saatlerin toplam primi.</summary>
        public long InsureAllPremium
        {
            get
            {
                long sum = 0;
                foreach (var w in State.inventory) if (!w.insured) sum += InsurancePremium(w);
                return sum;
            }
        }

        /// <summary>Vitrindeki bütün saatleri bir kerede sigortalar.</summary>
        public ActionResult InsureAll()
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var open = State.inventory.FindAll(w => !w.insured);
            if (open.Count == 0) return ActionResult.Fail("Sigortasız saat yok.");
            long premium = InsureAllPremium;
            if (State.money < premium) return ActionResult.Fail("Primler için " + Money.Format(premium) + " gerekiyor.");
            State.money -= premium;
            State.today.other -= premium;
            foreach (var w in open) w.insured = true;
            NotifyChanged();
            return ActionResult.Success(open.Count + " saat sigortalandı (" + Money.Format(premium) + ").");
        }

        /// <summary>Çalınan saatler için sigorta ödemesi: yalnızca sigortalı olanlar, değerlerinin %70'i.</summary>
        private long InsurancePayout(IEnumerable<WatchItem> watches)
        {
            long pay = 0;
            foreach (var w in watches)
                if (w.insured && w.MarketValue > 0) pay += Money.RoundNice(w.MarketValue * Security.InsurancePayout);
            State.money += pay;
            State.today.other += pay;
            return pay;
        }

        private void RecordStolen(WatchItem watch, bool pickpocket, Rng rng)
        {
            var st = new StolenWatch
            {
                id = State.nextStolenId++,
                watch = watch,
                day = State.day,
                pickpocket = pickpocket,
                auctionDay = rng.Chance(Security.ReappearChance) ? State.day + rng.NextInt(2, 6) : 0,
            };
            State.stolen.Add(st);
            if (State.stolen.Count > 20) State.stolen.RemoveAt(0);
            State.stats.robberies++;
            State.today.stolen += watch.MarketValue;
        }

        /// <summary>Gece: vitrin değerine, semte ve güvenliğe göre hırsız girebilir. Kasadakiler kurtulur.</summary>
        private void NightRobbery()
        {
            if (State.day < Security.FirstRobberyDay || State.inventory.Count == 0) return;
            if (State.lastRobberyDay > 0 && State.day - State.lastRobberyDay < Security.RobberyGapDays) return;
            var rng = Rng.For(State.seed, State.day, SaltNight);
            double p = Security.RobberyChance(ActiveDistrict, SecurityLevel, StockMarketValue);
            if (!rng.Chance(p)) return;

            State.lastRobberyDay = State.day;
            var locked = Security.Locked(State.inventory, SafeSlots);
            var exposed = State.inventory.FindAll(w => !locked.Contains(w));
            if (exposed.Count == 0)
            {
                RecordFootage(new List<WatchItem>(), exposed, 0, 0, locked.Count);
                AddNews("GECE HIRSIZ GİRDİ!", "Kilidi kırıp içeri girmiş ama saatlerin hepsi kasadaydı. Eli boş kaçtı! Kasa kendini amorti etti.",
                    false, "safe");
                return;
            }
            exposed.Sort((a, b) => b.MarketValue.CompareTo(a.MarketValue));
            int count = Math.Min(exposed.Count, rng.Chance(0.5) ? 2 : 1);
            long value = 0;
            var names = new List<string>();
            var taken = exposed.GetRange(0, count);
            for (int i = 0; i < count; i++)
            {
                var w = exposed[i];
                State.inventory.Remove(w);
                RecordStolen(w, false, rng);
                value += w.MarketValue;
                names.Add(w.Model.FullName);
            }
            long pay = InsurancePayout(taken);
            RecordFootage(taken, exposed.GetRange(count, exposed.Count - count), value, pay, locked.Count);
            string body = string.Join(" ve ", names) + " çalındı (değeri " + Money.Format(value) + "). ";
            body += pay > 0 ? "Sigorta " + Money.Format(pay) + " ödedi. " : "Saatler sigortasızdı, zarar sana kaldı. ";
            if (locked.Count > 0) body += "Kasadaki " + locked.Count + " saat kurtuldu. ";
            body += "Belki birkaç gün içinde mezatta çıkar...";
            AddNews("DÜKKÂNA HIRSIZ GİRDİ!", body, true, "mask");
        }

        /// <summary>Gece soygununu güvenlik kamerası kaydı olarak saklar (sabah izlenir).</summary>
        private void RecordFootage(List<WatchItem> taken, List<WatchItem> left, long value, long insurance, int safeSaved)
        {
            var rng = Rng.For(State.seed, State.day, SaltFootage);
            var r = new RobberyReport
            {
                day = State.day,
                shop = ActiveShop.districtId,
                minute = rng.NextInt(60, 300),
                value = value,
                insurance = insurance,
                safeSaved = safeSaved,
                camera = SecurityLevel,
                clue = rng.NextInt(0, Security.FootageClues.Length),
            };
            r.taken.AddRange(taken);
            foreach (var w in left) r.leftIds.Add(w.id);
            State.robbery = r;
        }

        /// <summary>Bugün sabah izlenecek kamera kaydı (bu gece soygun olduysa).</summary>
        public RobberyReport TodayRobbery => State.robbery != null && State.robbery.day == State.day ? State.robbery : null;

        /// <summary>Henüz izlenmemiş kamera kaydı: dükkân sabahı açılınca kendiliğinden oynar.</summary>
        public RobberyReport PendingFootage => TodayRobbery != null && !TodayRobbery.seen ? TodayRobbery : null;

        public void MarkFootageSeen()
        {
            if (State.robbery != null) State.robbery.seen = true;
        }

        /// <summary>Kayıtta tezgâhta görünen saatler: önce çalınanlar, sonra dokunulmayanlar (hâlâ vitrindeyse).</summary>
        public List<WatchItem> FootageShowcase(RobberyReport r)
        {
            var list = new List<WatchItem>();
            if (r == null) return list;
            list.AddRange(r.taken);
            foreach (int id in r.leftIds)
            {
                var w = FindWatch(id);
                if (w != null) list.Add(w);
            }
            return list;
        }

        /// <summary>Mezata çıkan çalıntı saatlerini lot olarak ekler.</summary>
        private void AddStolenLots()
        {
            var rng = Rng.For(State.seed, State.day, SaltStolenLot);
            foreach (var st in State.stolen)
            {
                if (st.result != 0 || st.auctionDay != State.day) continue;
                var w = st.watch;
                State.auctionLots.Add(new AuctionLot
                {
                    modelId = w.modelId,
                    condition = w.condition,
                    defects = w.defects,
                    startPrice = Math.Max(10, Money.RoundNice(w.TrueValue * rng.NextRange(0.3, 0.4))),
                    seller = rng.NextInt(0, Auctions.Nicknames.Length),
                    stolenId = st.id,
                });
            }
        }

        public StolenWatch FindStolen(int id) => id <= 0 ? null : State.stolen.Find(s => s.id == id);

        // =====================================================================
        //  Çalıntı mal ve kayıp mal ilanı
        // =====================================================================

        /// <summary>Polis bu saatin seri numarasını ilan etti mi?</summary>
        public bool IsWanted(WatchItem w) => w != null && w.hot && w.hotNoticeDay > 0 && State.day >= w.hotNoticeDay;

        /// <summary>Vitrinde olan ve polisin aradığı saatler.</summary>
        public List<WatchItem> WantedWatches => State.inventory.FindAll(IsWanted);

        /// <summary>Saati polise teslim et: para gider ama itibar kazanırsın.</summary>
        public ActionResult TurnInToPolice(int watchId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var w = FindWatch(watchId);
            if (w == null) return ActionResult.Fail("Saat bulunamadı.");
            if (!IsWanted(w)) return ActionResult.Fail("Bu saat için bir ilan yok.");
            if (IsInNegotiation(w)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            State.inventory.Remove(w);
            AddReputation(Security.TurnInReputation);
            State.stats.policeTurnIns++;
            NotifyChanged();
            return ActionResult.Success("Polis teşekkür etti, saat sahibine dönecek. Dürüstlüğün duyuldu: itibar +" +
                                        Security.TurnInReputation + ".");
        }

        /// <summary>Sabah: yeni ilanlar duyurulur; ilanı eskiyen çalıntı saat varsa polis baskını olabilir.</summary>
        private void PoliceMorning()
        {
            var rng = Rng.For(State.seed, State.day, SaltRaid);
            var all = new List<WatchItem>(State.inventory);
            all.AddRange(State.collection); // koleksiyondaki saat de aranır
            foreach (var shop in State.shops) if (shop.stock != null) all.AddRange(shop.stock); // şube vitrinleri de
            foreach (var w in all)
            {
                if (!w.hot || w.hotNoticeDay <= 0) continue;
                bool collected = State.collection.Contains(w);
                var branch = collected ? null : State.shops.Find(s => s.stock != null && s.stock.Contains(w));
                string where = collected ? "koleksiyonundaki" : branch != null ? branch.District.Name + " şubesindeki" : "vitrindeki";
                if (w.hotNoticeDay == State.day)
                {
                    AddNews("KAYIP MAL İLANI", "Emniyet duyurusu: seri numarası " + Fakes.SerialOf(w) + " olan " + w.Model.FullName +
                                               " çalıntı. " + (collected ? "Koleksiyonundaki" : branch != null ? branch.District.Name + " şubendeki" : "Vitrinindeki") +
                                               " saat bu! " + (collected ? "Vitrine alıp polise" : branch != null ? "Kuryeyle getirip polise" : "Polise") +
                                               " teslim edersen itibar kazanırsın.", true, "shield");
                }
                else if (w.hotNoticeDay < State.day && rng.Chance(Security.RaidChance))
                {
                    if (collected) State.collection.Remove(w);
                    else if (branch != null) branch.stock.Remove(w);
                    else State.inventory.Remove(w);
                    long fine = Money.RoundNice(w.MarketValue * Security.RaidFineRatio);
                    State.money -= fine;
                    State.today.other -= fine;
                    AddReputation(-Security.RaidReputation);
                    AddNews("POLİS BASKINI!", "Polis " + where + " çalıntı " + w.Model.FullName + " saatine el koydu. Ceza " +
                                              Money.Format(fine) + ", itibar -" + Security.RaidReputation + ".", true, "warning");
                }
            }
        }

        // =====================================================================
        //  Yankesici: "deneyebilir miyim?"
        // =====================================================================

        /// <summary>"Bir bakayım": saati müşterinin bileğinden geri al.</summary>
        public ActionResult TakeBackWatch()
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen || !n.TryOn) return ActionResult.Fail("Saati deneyen kimse yok.");
            n.TryOn = false;
            if (n.Thief)
            {
                n.State = DealState.Left;
                n.Line = Dialogue.ThiefFoiledLine(n.Rng);
                n.ResultText = "Saati bileğinden geri aldın; adam bir bahane uydurup sıvıştı. Yankesiciydi! İtibar +" +
                               Security.CatchReputation;
                AddReputation(Security.CatchReputation);
                State.stats.thievesCaught++;
                Resolve(n);
                NotifyChanged();
                return ActionResult.Success("Yankesiciyi atlattın!");
            }
            if (n.Patience > 1) n.Patience--;
            n.Line = Dialogue.HonestTakenBackLine(n.Rng, n.Offer);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Saati denemesine izin ver: dürüst müşteri memnun olur, yankesici saatle kaçar.</summary>
        public ActionResult LetTryOn()
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen || !n.TryOn) return ActionResult.Fail("Saati deneyen kimse yok.");
            n.TryOn = false;
            if (!n.Thief)
            {
                n.Patience++;
                n.Line = Dialogue.TriedOnLine(n.Rng, n.Offer);
                NotifyChanged();
                return ActionResult.Success();
            }

            var watch = n.Customer.Watch;
            n.State = DealState.Left;
            n.Line = Dialogue.ThiefRunsLine(n.Rng);
            // Saat elden çıktı: peşinden koşulacak (yakalanırsa geri gelir).
            State.inventory.Remove(watch);
            State.chaseWatch = watch;
            n.ResultText = "Yankesici " + watch.Model.FullName + " ile kaçıyor! " +
                           (GuardChases ? "Güvenlik görevlisi peşinde!" : "Peşinden koş!");
            Resolve(n);
            NotifyChanged();
            return ActionResult.Fail(n.ResultText);
        }

        /// <summary>Yankesicinin kaçırdığı, peşinden koşulan saat (yoksa null).</summary>
        public WatchItem PendingChase => State.chaseWatch;

        /// <summary>Dükkânda güvenlik varsa yankesiciyi görevli kovalar (daha hızlı koşar).</summary>
        public bool GuardChases => SecurityLevel >= 1;

        public double ChaseSpeedBonus => Security.ChaseSpeedBonus(SecurityLevel);

        /// <summary>Kovalamaca bitti: yakalandıysa saat vitrine döner, kaçtıysa çalınmış sayılır.</summary>
        public ActionResult FinishChase(bool caught)
        {
            var watch = State.chaseWatch;
            if (watch == null) return ActionResult.Fail("Kovalanan kimse yok.");
            State.chaseWatch = null;
            string text;
            if (caught)
            {
                State.inventory.Add(watch);
                AddReputation(Security.ChaseCatchReputation);
                State.stats.thievesCaught++;
                text = (GuardChases ? "Güvenlik görevlisi yankesiciyi yakaladı! " : "Yankesiciyi yakaladın! ") +
                       watch.Model.FullName + " vitrine döndü. Çarşıda adın kahramana çıktı: itibar +" + Security.ChaseCatchReputation + ".";
            }
            else
            {
                RecordStolen(watch, true, Rng.For(State.seed, State.day, SaltChase + State.customerIndex));
                long pay = InsurancePayout(new[] { watch });
                text = "Yankesici " + watch.Model.FullName + " ile kalabalığa karışıp kaçtı! " +
                       (pay > 0 ? "Sigorta " + Money.Format(pay) + " ödedi." : "Saat sigortasızdı.");
            }
            var n = _current;
            if (n != null && n.Customer != null && n.Customer.Watch == watch) n.ResultText = text;
            NotifyChanged();
            return caught ? ActionResult.Success(text) : ActionResult.Fail(text);
        }

        /// <summary>Kovalamaca oynanmadan geçildiyse (gün kapandı, uygulama kapandı): yankesici kaçmış sayılır.</summary>
        private void AbandonChase()
        {
            if (State.chaseWatch != null) FinishChase(false);
        }

        // =====================================================================
        //  Müşteri hafızası ve ünlü müşteri
        // =====================================================================

        /// <summary>Bugün ünlünün kaçıncı müşteri olacağı (-1: gelmez).</summary>
        private int CelebritySlotToday =>
            PartyToday && State.customersToday > 1 ? 1 : // partide tanıştığın ünlü bugün uğrar
            Regulars.CelebritySlot(Rng.For(State.seed, State.day, SaltCelebrity), State.day, State.reputation,
                State.lastCelebrityDay == State.day ? 0 : State.lastCelebrityDay, State.customersToday);

        /// <summary>Müşteriyi ünlüye ya da hatırlanan birine çevirir (gerekirse).</summary>
        private void ApplyIdentity(Customer customer, int index)
        {
            if (index == CelebritySlotToday && State.inventory.Count > 0)
            {
                var pick = Rng.For(State.seed, State.day, SaltCelebrity + 100);
                var celeb = pick.Pick(Regulars.Celebrities);
                customer.Celebrity = celeb;
                customer.Name = celeb.Name;
                customer.Female = celeb.Female;
                customer.Look = celeb.Look;
                customer.Tier = (WatchTier)MaxTradeTier;
                customer.Kind = CustomerKind.Buyer;
                customer.Persona = Persona.Siradan; // ünlünün kendi görünüşü ve cümleleri var
                return;
            }
            var reg = Regulars.PickReturning(Rng.For(State.seed, State.day, SaltRegularBase + index), State.regulars,
                ActiveShop.districtId, State.day);
            if (reg == null) return;
            customer.Regular = reg;
            customer.Name = reg.name;
            customer.Female = reg.female;
            customer.Look = reg.look;
            customer.Tier = (WatchTier)Math.Min(reg.tier, MaxTradeTier);
            customer.Persona = Personas.Roll(reg.look, reg.female, reg.tier, ActiveShop.districtId); // tipi de aynı kalır
        }

        /// <summary>Anlaşmadan sonra: müşteri hatırlanır; kazık fiyat kötü söz, ünlüyle fotoğraf ya da kötü basın.</summary>
        private void AfterDeal(Negotiation n, long price)
        {
            var c = n.Customer;
            long value = c.MarketValue;
            if (c.Regular != null) State.stats.regularsServed++;
            if (c.Celebrity != null && !n.PlayerBuys)
            {
                if (price <= value * Regulars.CelebrityFairRatio)
                {
                    int gain = Math.Max(300, State.followers / 4);
                    State.followers += gain;
                    AddReputation(Regulars.CelebrityPhotoReputation);
                    State.stats.celebrityPhotos++;
                    n.ResultText += " " + c.Celebrity.Name + " seninle fotoğraf çekip paylaştı: +" + gain + " takipçi, itibar +" +
                                    Regulars.CelebrityPhotoReputation + "!";
                    AddNews("ÜNLÜ MÜŞTERİ", c.Celebrity.FullName + " dükkânından saat aldı ve fotoğrafınız Saatgram'da patladı!",
                        false, "camera");
                }
                else if (price > value * Regulars.CelebrityRipOffRatio)
                {
                    int lost = State.followers / 7;
                    State.followers -= lost;
                    AddReputation(-Regulars.CelebrityPressReputation);
                    n.ResultText += " Ama " + c.Celebrity.Name + " saatin gerçek fiyatını öğrenince basına konuştu: \"Kazıklandım!\" İtibar -" +
                                    Regulars.CelebrityPressReputation + ", " + lost + " takipçi gitti.";
                    AddNews("KÖTÜ BASIN", c.Celebrity.FullName + " dükkânını magazin programında kötüledi.", true, "megaphone");
                }
                return;
            }
            if (c.Celebrity != null) return;

            bool ripOff = Regulars.IsRipOff(n.PlayerBuys, price, value);
            if (ripOff)
            {
                AddReputation(-Regulars.RipOffReputation);
                n.ResultText += " (Kazık fiyat! Çevresine anlatacak: itibar -" + Regulars.RipOffReputation + ")";
                Regulars.Remember(State.regulars, c, ActiveShop.districtId, State.day, -1);
            }
            else if (Regulars.IsFair(n.PlayerBuys, price, value))
            {
                Regulars.Remember(State.regulars, c, ActiveShop.districtId, State.day, 1);
            }
        }

        // =====================================================================
        //  Saat fuarı
        // =====================================================================

        public bool FairOpen => Calendar.IsFairDay(State.seed, State.day);

        /// <summary>Fuardaki saatlerin sınıf üst sınırı.</summary>
        private int MarketMaxTier => Math.Max(1, MaxTradeTier);

        private void EnsureFair()
        {
            if (!FairOpen || State.fairMonth == MonthNumber + 1) return;
            int start = Calendar.FairStart(State.seed, MonthNumber);
            var order = ActiveOrder;
            State.fairOffers = Markets.GenerateFair(Rng.For(State.seed, start, SaltFair), MarketMaxTier,
                order != null ? order.Category : (WatchCategory?)null);
            // Fuar fiyatları açılış gününün kuruyla belirlenir.
            foreach (var o in State.fairOffers)
                o.price = Math.Max(10, Money.RoundNice(o.price * FxMultiplierOn(Catalog.Get(o.modelId), start)));
            State.fairMonth = MonthNumber + 1;
        }

        /// <summary>Fuarda bir standın saatleri (fuar açık değilse boş).</summary>
        public List<int> FairOfferIndices(int stand)
        {
            var list = new List<int>();
            if (!FairOpen) return list;
            EnsureFair();
            for (int i = 0; i < State.fairOffers.Count; i++)
                if (State.fairOffers[i].stand == stand) list.Add(i);
            return list;
        }

        public ActionResult BuyFairOffer(int index)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (!FairOpen) return ActionResult.Fail("Fuar bugün kapalı.");
            EnsureFair();
            if (index < 0 || index >= State.fairOffers.Count) return ActionResult.Fail("Böyle bir saat yok.");
            var o = State.fairOffers[index];
            if (o.sold) return ActionResult.Fail("Bu saat satıldı.");
            var check = CanBuyWatch(o.price);
            if (!check.Ok) return check;
            o.sold = true;
            AddBoughtWatch(o.modelId, o.condition, o.defects, o.price, false, 0, false);
            NotifyChanged();
            return ActionResult.Success(o.Model.FullName + " fuardan alındı, vitrine kondu.");
        }

        /// <summary>Fuardaki parça standında malzeme fiyatı (%30 indirimli).</summary>
        public static long FairSupplyPrice(WatchDefect defect, int grade) =>
            Math.Max(5, Money.RoundNice(Repairs.SupplyPrice(defect, grade) * Markets.PartsDiscount));

        public ActionResult BuyFairSupply(WatchDefect defect, int grade, int count)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (!FairOpen) return ActionResult.Fail("Fuar bugün kapalı.");
            if (count <= 0 || grade < 0 || grade >= Repairs.SupplyGrades) return ActionResult.Fail("Geçersiz malzeme.");
            long cost = FairSupplyPrice(defect, grade) * count;
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            State.money -= cost;
            State.today.repairs += cost;
            State.supplies[Repairs.SupplySlot(defect, grade)] += count;
            NotifyChanged();
            return ActionResult.Success(count + " adet " + Repairs.SupplyName(defect) + " (" + Repairs.SupplyGradeName(grade) +
                                        ") alındı.");
        }

        /// <summary>Dışarıdan alınan saati vitrine koyar ve rapora yazar.</summary>
        private WatchItem AddBoughtWatch(string modelId, int condition, int defects, long price, bool fake, int fakeTells, bool fakeKnown)
        {
            var model = Catalog.Get(modelId);
            State.money -= price;
            var w = new WatchItem
            {
                id = State.nextWatchId++,
                modelId = modelId,
                condition = condition,
                defects = defects,
                purchasePrice = price,
                acquiredDay = State.day,
                fake = fake,
                fakeTells = fakeTells,
                fakeKnown = fakeKnown,
                serial = Fakes.MakeSerial(model, State.nextWatchId * 7919 + State.day),
            };
            w.listPrice = DefaultListPrice(w);
            State.inventory.Add(w);
            State.today.bought++;
            State.today.spent += price;
            State.stats.watchesBought++;
            if (fake) State.stats.fakesBought++;
            return w;
        }

        // =====================================================================
        //  Bit pazarı
        // =====================================================================

        public bool FleaOpen => Calendar.IsFleaMarketDay(State.day);

        public int FleaLooksMax => Markets.FleaLooks + (State.rareTools.Contains("usta_lupu") ? 3 : 0);

        private void EnsureFlea()
        {
            if (!FleaOpen || State.fleaDay == State.day) return;
            State.fleaItems = Markets.GenerateFlea(Rng.For(State.seed, State.day, SaltFlea), MarketMaxTier);
            State.fleaDay = State.day;
            State.fleaLooks = FleaLooksMax;
        }

        public List<FleaItem> FleaItems
        {
            get
            {
                if (!FleaOpen) return new List<FleaItem>();
                EnsureFlea();
                return State.fleaItems;
            }
        }

        public int FleaLooksLeft
        {
            get
            {
                EnsureFlea();
                return FleaOpen ? State.fleaLooks : 0;
            }
        }

        /// <summary>Tezgâhtaki saate yakından bak (sınırlı hak): markası, hâli ve taklitse izi belli olur.</summary>
        public ActionResult LookAtFlea(int index)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var items = FleaItems;
            if (index < 0 || index >= items.Count) return ActionResult.Fail("Böyle bir saat yok.");
            var item = items[index];
            if (item.looked || item.sold) return ActionResult.Success();
            if (State.fleaLooks <= 0) return ActionResult.Fail("Gözlerin yoruldu; bugün daha fazla yakından bakamazsın.");
            State.fleaLooks--;
            item.looked = true;
            NotifyChanged();
            return ActionResult.Success(Markets.LookText(item));
        }

        public ActionResult BuyFlea(int index)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var items = FleaItems;
            if (index < 0 || index >= items.Count) return ActionResult.Fail("Böyle bir saat yok.");
            var item = items[index];
            if (item.sold) return ActionResult.Fail("Bu saat satıldı.");
            var check = CanBuyWatch(item.price);
            if (!check.Ok) return check;
            item.sold = true;
            var w = AddBoughtWatch(item.modelId, item.condition, item.defects, item.price, item.fake, item.fakeTells, item.fake && item.looked);
            if (!item.fake && w.Model.Tier >= WatchTier.OrtaSegment && item.price * 3 <= w.MarketValue)
            {
                State.stats.gemsFound++;
                NotifyChanged();
                return ActionResult.Success("Hazine buldun! " + w.Model.FullName + " — piyasa değeri " + Money.Format(w.MarketValue) +
                                            ". Bakımını yapınca daha da değerlenir.");
            }
            NotifyChanged();
            return ActionResult.Success(item.looked || !item.fake ? w.Model.FullName + " alındı." : "Eski saati aldın, vitrine kondu.");
        }

        // =====================================================================
        //  Usta-çırak sınavı
        // =====================================================================

        /// <summary>Bu sabah usta dükkânda, sınav teklifi bekliyor.</summary>
        public bool MasterVisitToday =>
            Phase == DayPhase.Morning && Calendar.IsMasterVisitDay(State.seed, State.day) && State.examMonth != MonthNumber + 1;

        /// <summary>Ustanın getirdiği saat ve kusuru (her seferinde aynı).</summary>
        public WatchItem ExamWatch(out WatchDefect defect) =>
            Contests.ExamWatch(Rng.For(State.seed, State.day, SaltExam), MarketMaxTier, out defect);

        /// <summary>Sınavı reddet (usta gider).</summary>
        public ActionResult DeclineExam()
        {
            if (!MasterVisitToday) return ActionResult.Fail("Usta bugün gelmedi.");
            State.examMonth = MonthNumber + 1;
            State.examStars = -1;
            NotifyChanged();
            return ActionResult.Success(Contests.MasterName + ": \"Peki evlat, başka sefere.\"");
        }

        /// <summary>
        /// Sınavın sonucu (mini oyun puanı, zorlukla hesaplanmış). 3 yıldız: nadir alet/parça; 2 yıldız: itibar.
        /// </summary>
        public ActionResult FinishExam(double score)
        {
            if (!MasterVisitToday) return ActionResult.Fail("Usta bugün gelmedi.");
            WatchDefect defect;
            ExamWatch(out defect);
            var grade = Repairs.Grade(defect, Math.Max(0, score));
            int stars = grade == RepairGrade.Perfect ? 3 : grade == RepairGrade.Good ? 2 : grade == RepairGrade.Ok ? 1 : 0;
            State.examMonth = MonthNumber + 1;
            State.examStars = stars;
            string msg;
            if (stars == 3)
            {
                State.examsPassed++;
                var reward = NextRareReward();
                if (reward.Id == "isvicre_parca")
                {
                    foreach (var r in Repairs.All)
                    {
                        State.supplies[Repairs.SupplySlot(r.Defect, 3)] += 2;
                        State.supplies[Repairs.SupplySlot(r.Defect, 4)] += 2;
                    }
                }
                if (!State.rareTools.Contains(reward.Id)) State.rareTools.Add(reward.Id);
                AddReputation(ExamPerfectReputation);
                msg = Contests.MasterName + ": \"Aferin evlat, eline sağlık!\" Hediye: " + reward.Name + " — " + reward.Description;
            }
            else if (stars == 2)
            {
                AddReputation(Contests.ExamGoodReputation);
                msg = Contests.MasterName + ": \"Fena değil, ama daha hızlı olmalısın.\" İtibar +" + Contests.ExamGoodReputation + ".";
            }
            else
            {
                AddReputation(Contests.ExamTryReputation);
                msg = Contests.MasterName + ": \"Daha çok çalışman lazım. Gelecek ay yine uğrarım.\"";
            }
            NotifyChanged();
            return stars == 3 ? ActionResult.Success(msg) : ActionResult.Fail(msg);
        }

        private const int ExamPerfectReputation = 5;

        /// <summary>Sınavı 3 yıldızla geçersen ustanın vereceği hediye.</summary>
        public RareTool NextExamReward => NextRareReward();

        /// <summary>Sıradaki nadir ödül: önce aletler, sonra (tekrar tekrar) parça seti.</summary>
        private RareTool NextRareReward()
        {
            foreach (var t in Contests.RareTools)
                if (t.Id != "isvicre_parca" && !State.rareTools.Contains(t.Id)) return t;
            return Contests.GetRareTool("isvicre_parca");
        }

        // =====================================================================
        //  Tamirci yarışması
        // =====================================================================

        /// <summary>Bugün yarışma var ve henüz katılmadın (sadece sabah).</summary>
        public bool CompetitionToday =>
            Phase == DayPhase.Morning && Calendar.IsCompetitionDay(State.seed, State.day) && State.competitionMonth != MonthNumber + 1;

        public long CompetitionFee => Contests.EntryFee(MarketMaxTier);

        public double[] CompetitionRivals => Contests.RivalScores(Rng.For(State.seed, State.day, SaltCompetition));

        /// <summary>Yarışmadaki üç saat ve kusurları.</summary>
        public List<WatchItem> CompetitionWatches(out List<WatchDefect> defects) =>
            Contests.CompetitionWatches(Rng.For(State.seed, State.day, SaltCompetition + 100), MarketMaxTier, out defects);

        public ActionResult EnterCompetition()
        {
            if (!CompetitionToday) return ActionResult.Fail("Bugün yarışma yok.");
            long fee = CompetitionFee;
            if (State.money < fee) return ActionResult.Fail("Katılım ücreti için paran yetmiyor (" + Money.Format(fee) + ").");
            State.money -= fee;
            State.today.other -= fee;
            State.competitionMonth = MonthNumber + 1;
            State.competitionPlace = 0;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Yarışmaya girildi ama sonuç henüz yazılmadı (mini oyunlar sürüyor).</summary>
        public bool CompetitionRunning =>
            State.competitionMonth == MonthNumber + 1 && State.competitionPlace == 0 && Calendar.IsCompetitionDay(State.seed, State.day);

        /// <summary>Yarışmanın sonucu: puanların ortalaması rakiplerle karşılaştırılır.</summary>
        public ActionResult FinishCompetition(IList<double> scores)
        {
            if (!CompetitionRunning) return ActionResult.Fail("Süren bir yarışma yok.");
            double total = 0;
            for (int i = 0; i < Contests.CompetitionRounds; i++) total += i < scores.Count ? Math.Max(0, Math.Min(1, scores[i])) : 0;
            double avg = total / Contests.CompetitionRounds;
            var rivals = CompetitionRivals;
            int place = Contests.Place(avg, rivals);
            State.competitionPlace = place;
            if (place > 3)
            {
                NotifyChanged();
                return ActionResult.Fail("Derece alamadın (puanın %" + (int)Math.Round(avg * 100) + "). Gelecek ay yine dene!");
            }
            int rep = Contests.PlaceReputation[place - 1];
            long prize = CompetitionFee * Contests.PrizeMultiplier[place - 1];
            AddReputation(rep);
            if (prize > 0)
            {
                State.money += prize;
                State.today.other += prize;
            }
            State.trophies.Add(new Trophy { day = State.day, place = place });
            string text = place == 1 ? "BİRİNCİ OLDUN! Kupa dükkânının rafında." : place + ". oldun! Madalya rafta.";
            text += " İtibar +" + rep + (prize > 0 ? ", ödül " + Money.Format(prize) : "") + ".";
            AddNews(place == 1 ? "YARIŞMA ŞAMPİYONU!" : "YARIŞMADA DERECE", text, false, "trophy");
            NotifyChanged();
            return ActionResult.Success(text);
        }

        /// <summary>Kazanılan kupalar (birincilikler).</summary>
        public int Cups => State.trophies.FindAll(t => t.place == 1).Count;

        /// <summary>Kupalardan gelen ek itibar şansı (her anlaşmada).</summary>
        private double TrophyRepChance => Cups * Contests.TrophyRepChance;

        // =====================================================================
        //  Dükkân görünüşü
        // =====================================================================

        public long LookCost(LookPart part, int index)
        {
            var options = Looks.Options(part);
            if (index < 0 || index >= options.Count) return 0;
            return Looks.Cost(options[index], ActiveDistrict);
        }

        public ActionResult BuyLook(LookPart part, int index)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var options = Looks.Options(part);
            if (index < 0 || index >= options.Count) return ActionResult.Fail("Böyle bir seçenek yok.");
            var shop = ActiveShop;
            if (Looks.Selected(shop, part) == index) return ActionResult.Success();
            long cost = LookCost(part, index);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            State.money -= cost;
            State.today.invested += cost;
            switch (part)
            {
                case LookPart.Glass: shop.glass = index; break;
                case LookPart.Sign: shop.sign = index; break;
                default: shop.wall = index; break;
            }
            NotifyChanged();
            return ActionResult.Success(Looks.PartName(part) + ": " + options[index].Name + ". Dükkân yeni gibi oldu!");
        }

        // =====================================================================
        //  Başarımlar
        // =====================================================================

        /// <summary>Açılmış ama ödülü alınmamış başarım sayısı (telefonda rozet).</summary>
        public int UnclaimedAchievements => State.achievements.Count - State.achievementsClaimed.Count;

        public bool IsClaimed(string id) => State.achievementsClaimed.Contains(id);

        /// <summary>Bekleyen rozet ödüllerindeki toplam para.</summary>
        public long UnclaimedAchievementMoney
        {
            get
            {
                long sum = 0;
                foreach (var id in State.achievements)
                {
                    var a = IsClaimed(id) ? null : Achievements.Get(id);
                    if (a != null) sum += a.Money;
                }
                return sum;
            }
        }

        /// <summary>Rozet duvarında ödülü al: para kasaya, itibar hanene.</summary>
        public ActionResult ClaimAchievement(string id)
        {
            if (State.bankrupt) return ActionResult.Fail("İflas ettin: dükkân kapandı.");
            var a = Achievements.Get(id);
            if (a == null || !State.achievements.Contains(id)) return ActionResult.Fail("Bu rozet henüz açılmadı.");
            if (IsClaimed(id)) return ActionResult.Fail("Bu ödülü zaten aldın.");
            Reward(a);
            NotifyChanged();
            return ActionResult.Success("Rozet ödülü: " + a.RewardText + "!");
        }

        /// <summary>Bekleyen bütün rozet ödüllerini birden al (gün sonu fişindeki düğme).</summary>
        public ActionResult ClaimAllAchievements()
        {
            if (State.bankrupt) return ActionResult.Fail("İflas ettin: dükkân kapandı.");
            var waiting = new List<AchievementDef>();
            foreach (var id in State.achievements)
            {
                var a = IsClaimed(id) ? null : Achievements.Get(id);
                if (a != null) waiting.Add(a);
            }
            if (waiting.Count == 0) return ActionResult.Fail("Bekleyen rozet ödülü yok.");
            long money = 0;
            int reputation = 0;
            foreach (var a in waiting)
            {
                Reward(a);
                money += a.Money;
                reputation += a.Reputation;
            }
            NotifyChanged();
            return ActionResult.Success(waiting.Count + " rozetin ödülü: " + (money > 0 ? "+" + Money.Format(money) : "") +
                                        (money > 0 && reputation > 0 ? ", " : "") + (reputation > 0 ? "itibar +" + reputation : "") + "!");
        }

        private void Reward(AchievementDef a)
        {
            State.achievementsClaimed.Add(a.Id);
            if (a.Money > 0)
            {
                State.money += a.Money;
                State.today.other += a.Money;
            }
            if (a.Reputation > 0) AddReputation(a.Reputation);
            if (Phase != DayPhase.Evening) return;
            // Günün hesabı kapandı: ödül fişteki kasa ve itibar satırlarına da yansısın.
            State.today.moneyEnd = State.money;
            State.today.reputationEnd = State.reputation;
        }

        /// <summary>Koşulu sağlanan başarımları açar (ödül telefondaki rozet duvarından alınır).</summary>
        private void CheckAchievements()
        {
            var list = Achievements.Newly(State);
            if (list.Count == 0) return;
            foreach (var a in list) State.achievements.Add(a.Id);
            if (AchievementUnlocked != null)
                foreach (var a in list) AchievementUnlocked(a);
        }
    }
}
