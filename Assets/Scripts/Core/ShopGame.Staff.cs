using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Sarı Site: dükkân kiralama / satın alma, ev sahibi, elemanlar, şube aramaları ve temizlik.
    public sealed partial class ShopGame
    {
        // =====================================================================
        //  İlanlar
        // =====================================================================

        public ShopListing ListingFor(District d) => Property.Listing(State.seed, State.day, d);

        /// <summary>Sarı Site'de duran dükkân ilanları (henüz sende olmayan semtler).</summary>
        public List<ShopListing> ShopListings
        {
            get
            {
                var list = new List<ShopListing>();
                foreach (var d in Districts.All)
                    if (!Owns(d.Id)) list.Add(ListingFor(d));
                return list;
            }
        }

        public long RentCost(District d) => Property.DepositFor(d);

        /// <summary>Sarı Site'den dükkân kirala: depozito peşin, kira her pazar akşamı.</summary>
        public ActionResult RentShop(string districtId)
        {
            var d = Districts.Get(districtId);
            var check = CanTakeShop(d);
            if (!check.Ok) return check;
            var listing = ListingFor(d);
            if (State.money < listing.Deposit)
                return ActionResult.Fail("Depozito için " + Money.Format(listing.Deposit) + " gerekli.");

            State.money -= listing.Deposit;
            State.today.invested += listing.Deposit;
            var shop = AddShop(d);
            shop.weeklyRent = listing.WeeklyRent;
            shop.deposit = listing.Deposit;
            shop.landlord = listing.Landlord;
            NotifyChanged();
            return ActionResult.Success(d.Name + " dükkânını kiraladın! Ev sahibi " + listing.Landlord +
                                        ", haftalık kira " + Money.Format(listing.WeeklyRent) + "." + SecurityNote(d));
        }

        /// <summary>Sarı Site'den dükkânı satın al: kira yok, kimse seni çıkaramaz.</summary>
        public ActionResult BuyShop(string districtId)
        {
            var d = Districts.Get(districtId);
            var check = CanTakeShop(d);
            if (!check.Ok) return check;
            var listing = ListingFor(d);
            if (State.money < listing.BuyPrice)
                return ActionResult.Fail("Satın almak için " + Money.Format(listing.BuyPrice) + " gerekli.");

            State.money -= listing.BuyPrice;
            State.today.invested += listing.BuyPrice;
            var shop = AddShop(d);
            shop.owned = true;
            shop.weeklyRent = 0;
            shop.landlord = listing.Landlord;
            NotifyChanged();
            return ActionResult.Success(d.Name + " dükkânı artık senin malın! Kira derdi bitti." + SecurityNote(d));
        }

        /// <summary>Eski adıyla: dükkânı kirala.</summary>
        public ActionResult OpenNewShop(string districtId) => RentShop(districtId);

        private ActionResult CanTakeShop(District d)
        {
            if (d == null) return ActionResult.Fail("Böyle bir semt yok.");
            if (Owns(d.Id)) return ActionResult.Fail("Bu semtte zaten dükkânın var.");
            if (State.reputation < d.RequiredReputation)
                return ActionResult.Fail("İtibarın yetmiyor (" + d.RequiredReputation + " gerekli).");
            return ActionResult.Success();
        }

        private ShopState AddShop(District d)
        {
            var shop = new ShopState { districtId = d.Id, openedDay = State.day, leaseDay = State.day };
            shop.Normalize(); // lüks semtte güvenlik hazır gelir
            State.shops.Add(shop);
            return shop;
        }

        private static string SecurityNote(District d)
        {
            return d.BuiltInSecurity > 0
                ? " Binada güvenlik hazır: premium" + (d.BuiltInSecurity >= 2 ? " ve lüks" : "") + " müşteriler hemen gelir."
                : "";
        }

        /// <summary>Kiradaki dükkânı ev sahibinden satın al (depozito fiyattan düşülür).</summary>
        public ActionResult BuyOutShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.owned) return ActionResult.Fail("Bu dükkân zaten senin.");
            long price = Property.BuyOutPrice(State.seed, State.day, shop);
            if (State.money < price) return ActionResult.Fail("Ev sahibi " + Money.Format(price) + " istiyor.");
            State.money -= price;
            State.today.invested += price;
            shop.owned = true;
            shop.weeklyRent = 0;
            shop.deposit = 0;
            shop.hikeRent = 0;
            bool wasEvicting = shop.evictionDay > 0;
            shop.evictionDay = 0;
            NotifyChanged();
            return ActionResult.Success(shop.landlord + " tapuyu verdi: " + shop.District.Name + " dükkânı artık senin!" +
                                        (wasEvicting ? " Tahliye ihtarı da çöpe gitti." : ""));
        }

        /// <summary>
        /// Çalışmadığın bir dükkânı kapat (kiralıksa bırakırsın, tapuluysa satarsın): depozito, mülk bedeli ve eşyaların
        /// bir kısmı geri gelir, o dükkânın kirası biter. Günün her saatinde olur; bugün çalıştığın dükkân kapatılamaz.
        /// </summary>
        public ActionResult LeaveShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            if (State.shops.Count < 2) return ActionResult.Fail("Tek dükkânını kapatamazsın.");
            if (shopIndex == State.activeShop)
                return ActionResult.Fail("Bugün bu dükkândasın: önce başka dükkâna geç (ya da oraya taşın).");
            var shop = State.shops[shopIndex];
            string staff;
            long back = CloseShop(shopIndex, out staff);
            NotifyChanged();
            return ActionResult.Success(shop.District.Name + " dükkânını " + (shop.owned ? "sattın" : "kapattın, kirası bitti") +
                                        ". Kasaya " + Money.Format(back) + " girdi." + staff);
        }

        /// <summary>
        /// Başka dükkânına taşın: bugünden orada çalışırsın ve şu an çalıştığın dükkân kapanır (kirası biter,
        /// depozito ve eşyaların bir kısmı geri gelir). Yalnız sabah.
        /// </summary>
        public ActionResult MoveToShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            if (shopIndex == State.activeShop) return ActionResult.Fail("Zaten bu dükkândasın.");
            if (Phase != DayPhase.Morning) return ActionResult.Fail("Taşınmak için sabahı beklemelisin.");
            var old = ActiveShop;
            var target = State.shops[shopIndex];
            var switched = SwitchActiveShop(shopIndex);
            if (!switched.Ok) return switched;
            string staff;
            long back = CloseShop(State.shops.IndexOf(old), out staff);
            NotifyChanged();
            string message = target.District.Name + " dükkânına taşındın! " + old.District.Name + " dükkânını " +
                             (old.owned ? "sattın" : "kapattın") + ", kasaya " + Money.Format(back) + " girdi." + staff;
            if (State.inventory.Count > DisplayCapacity) message += " Bu dükkânın vitrini küçük, önce saat satmalısın.";
            return ActionResult.Success(message);
        }

        /// <summary>Dükkân kapanırsa kasaya ne geri gelir (depozito + mülkün %85'i + eşyaların iadesi).</summary>
        public long CloseRefund(ShopState shop)
        {
            var d = shop.District;
            long back = shop.deposit;
            if (shop.owned) back += Money.RoundNice(ListingFor(d).BuyPrice * Property.SellBackShare); // mülkü satarsın
            foreach (string id in shop.furniture)
            {
                var def = Furniture.Get(id);
                if (def != null) back += Money.RoundNice(Furniture.Cost(def, d) * Property.FurnitureRefund);
            }
            return back;
        }

        /// <summary>Kimse çalışmayan (sen orada değilsin, tezgâhtar yok) ama kirası işleyen dükkân: boşuna para yer.</summary>
        public bool IdleRentedShop(ShopState shop) => shop != ActiveShop && !shop.owned && TellerOf(shop) == null;

        /// <summary>
        /// Dükkânı kapatır; geri gelen parayı döndürür. Temizlikçi, temizlikçisi olmayan aktif dükkâna geçer;
        /// tezgâhtar boşta kalır (maaşı sürer). staff: elemanlara ne olduğunu anlatan cümle.
        /// </summary>
        private long CloseShop(int shopIndex, out string staff)
        {
            var shop = State.shops[shopIndex];
            long back = CloseRefund(shop);
            State.money += back;
            State.today.other += back;
            State.calls.RemoveAll(c => c.shop == shop.districtId && c.Status == CallStatus.Pending);
            var active = ActiveShop;
            State.shops.RemoveAt(shopIndex);
            int idx = State.shops.IndexOf(active);
            State.activeShop = idx >= 0 ? idx : 0;

            staff = "";
            var here = ActiveShop;
            foreach (var e in State.employees)
            {
                if (e.shop != shop.districtId) continue;
                if (!e.IsTeller && here != null && CleanerOf(here) == null)
                {
                    e.shop = here.districtId;
                    staff += " Temizlikçin " + e.name + " artık " + here.District.Name + " dükkânında.";
                }
                else
                {
                    e.shop = null;
                    staff += " " + e.name + " boşta kaldı (maaşı sürüyor: Sarı Site'den başka şubeye gönder ya da yollarınızı ayırın).";
                }
            }
            return back;
        }

        // =====================================================================
        //  Kira ve ev sahibi
        // =====================================================================

        public long TotalWeeklyRent
        {
            get
            {
                long sum = 0;
                foreach (var shop in State.shops) if (!shop.owned) sum += shop.weeklyRent;
                return sum;
            }
        }

        /// <summary>Eski arayüz için: haftalık kiranın günlük karşılığı.</summary>
        public long TotalDailyRent => Money.RoundNice(TotalWeeklyRent / 7.0);

        public int DaysToRent => (7 - DayEvents.WeekdayIndex(State.day)) % 7;

        /// <summary>Bu pazar ödenecek kira (bu hafta kiralanan dükkân, kiraladığın günden itibaren öder).</summary>
        public long RentDueOf(ShopState shop)
        {
            if (shop.owned) return 0;
            long rent = shop.hikeRent > 0 ? shop.hikeRent : shop.weeklyRent;
            int weekStart = State.day - DayEvents.WeekdayIndex(State.day);
            int days = Math.Min(7, Math.Max(1, State.day - Math.Max(weekStart, shop.leaseDay) + 1 + DaysToRent));
            return days >= 7 ? rent : Money.RoundNice(rent * days / 7.0);
        }

        public long RentDueThisWeek
        {
            get
            {
                long sum = 0;
                foreach (var shop in State.shops) sum += RentDueOf(shop);
                return sum;
            }
        }

        /// <summary>Ev sahibinin zam isteğini kabul et.</summary>
        public ActionResult AcceptHike(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.hikeRent <= 0) return ActionResult.Fail("Zam isteği yok.");
            shop.weeklyRent = shop.hikeRent;
            shop.hikeRent = 0;
            NotifyChanged();
            return ActionResult.Success(shop.landlord + " memnun. Yeni haftalık kira " + Money.Format(shop.weeklyRent) + ".");
        }

        /// <summary>Zammı reddet: ev sahibi ya yumuşar ya da tahliye ihtarı çeker.</summary>
        public ActionResult RejectHike(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (shop.hikeRent <= 0) return ActionResult.Fail("Zam isteği yok.");
            var rng = Rng.For(State.seed, State.day, Property.SaltWeekly + 100 + shopIndex);
            shop.hikeRent = 0;
            if (State.shops.Count < 2 || rng.Chance(0.5))
            {
                shop.weeklyRent = Money.RoundNice(shop.weeklyRent * (1 + Property.HikeSoftened));
                NotifyChanged();
                return ActionResult.Success(shop.landlord + " biraz söylendi ama yumuşadı: sadece %5 zam. Yeni kira " +
                                            Money.Format(shop.weeklyRent) + ".");
            }
            shop.evictionDay = State.day + Property.NoticeDays;
            AddNews("TAHLİYE İHTARI", shop.landlord + " zammı kabul etmediğin için " + shop.District.Name +
                                      " dükkânını " + Property.NoticeDays + " gün içinde boşaltmanı istiyor. Dükkânı satın alırsan kurtulursun.",
                true, "key");
            NotifyChanged();
            return ActionResult.Fail(shop.landlord + " çok kızdı: " + Property.NoticeDays + " gün içinde dükkânı boşalt dedi! " +
                                     "Dükkânı satın alırsan kurtulursun.");
        }

        /// <summary>Pazartesi sabahı: kiralar artar, ev sahipleri zam / tahliye ister, tahliyeler gerçekleşir.</summary>
        private void WeeklyLandlords()
        {
            // Süresi dolan tahliyeler (her sabah bakılır).
            for (int i = State.shops.Count - 1; i >= 0; i--)
            {
                var shop = State.shops[i];
                if (shop.evictionDay <= 0 || State.day < shop.evictionDay) continue;
                if (shop.owned || State.shops.Count < 2) { shop.evictionDay = 0; continue; }
                string name = shop.District.Name, lord = shop.landlord;
                string staff;
                long back = CloseShop(i, out staff);
                AddNews("DÜKKÂNDAN ÇIKARILDIN!", lord + " " + name + " dükkânını boşalttırdı. Depozito ve eşyalardan " +
                                                Money.Format(back) + " geri aldın." + staff, true, "key");
            }

            if (!Property.IsMonday(State.day) || State.day <= 1) return;
            for (int i = 0; i < State.shops.Count; i++)
            {
                var shop = State.shops[i];
                if (shop.owned) continue;
                var rng = Rng.For(State.seed, State.day, Property.SaltWeekly + i);
                shop.weeklyRent = Money.RoundNice(shop.weeklyRent * (1 + rng.NextRange(Property.WeeklyRaiseMin, Property.WeeklyRaiseMax)));
                int weeks = (State.day - shop.leaseDay) / 7;
                if (shop.hikeRent > 0 || shop.evictionDay > 0) continue;
                if (weeks >= 2 && rng.Chance(Property.HikeChance))
                {
                    shop.hikeRent = Money.RoundNice(shop.weeklyRent * (1 + rng.NextRange(Property.HikeMin, Property.HikeMax)));
                    AddNews("EV SAHİBİ ZAM İSTİYOR", shop.landlord + " " + shop.District.Name + " dükkânı için haftalık " +
                                                     Money.Format(shop.hikeRent) + " istiyor. Pazara kadar cevap vermezsen kabul etmiş sayılırsın.",
                        true, "key");
                }
                else if (weeks >= Property.EvictionMinWeeks && State.shops.Count >= 2 && rng.Chance(Property.EvictionChance))
                {
                    shop.evictionDay = State.day + Property.NoticeDays;
                    AddNews("TAHLİYE İHTARI", shop.landlord + ": \"Dükkânı oğluma vereceğim.\" " + shop.District.Name +
                                              " dükkânını " + Property.NoticeDays + " gün içinde boşaltman gerekiyor. Satın alırsan kalırsın.",
                        true, "key");
                }
            }
        }

        // =====================================================================
        //  Elemanlar
        // =====================================================================

        /// <summary>Bu haftanın iş ilanları (Sarı Site).</summary>
        public List<Employee> Candidates
        {
            get
            {
                int week = Property.WeekOf(State.day);
                if (State.candidatesWeek != week)
                {
                    State.candidatesWeek = week;
                    State.candidates = Property.Candidates(State.seed, State.day, ref State.nextEmployeeId);
                }
                return State.candidates;
            }
        }

        public Employee TellerOf(ShopState shop) =>
            State.employees.Find(e => e.shop == shop.districtId && e.IsTeller);

        public Employee CleanerOf(ShopState shop) =>
            State.employees.Find(e => e.shop == shop.districtId && !e.IsTeller);

        public Employee FindEmployee(int id) => State.employees.Find(e => e.id == id);

        /// <summary>Elemanın şu anki (ya da ilk dükkândaki) günlük maaşı.</summary>
        public long WageOf(Employee e)
        {
            var shop = string.IsNullOrEmpty(e.shop) ? null : State.shops.Find(s => s.districtId == e.shop);
            return Property.Wage(e, shop != null ? shop.District : ActiveDistrict);
        }

        public long WageAt(Employee e, ShopState shop) => Property.Wage(e, shop.District);

        public long TotalWages
        {
            get
            {
                long sum = 0;
                foreach (var e in State.employees) sum += WageOf(e);
                return sum;
            }
        }

        /// <summary>İlandaki elemanı bir dükkâna işe al (o dükkândaki aynı görevdeki eleman boşa çıkar).</summary>
        public ActionResult Hire(int candidateId, int shopIndex)
        {
            var c = Candidates.Find(e => e.id == candidateId);
            if (c == null) return ActionResult.Fail("Bu ilan kalkmış.");
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            State.candidates.Remove(c);
            c.hiredDay = State.day;
            State.employees.Add(c);
            string replaced = Assign(c, shop);
            NotifyChanged();
            return ActionResult.Success(c.name + " " + shop.District.Name + " dükkânında " + Property.RoleName(c.Role).ToLowerInvariant() +
                                        " olarak başladı. Günlük " + Money.Format(WageOf(c)) + "." + replaced);
        }

        /// <summary>Elemanı başka dükkâna gönder.</summary>
        public ActionResult Transfer(int employeeId, int shopIndex)
        {
            var e = FindEmployee(employeeId);
            if (e == null) return ActionResult.Fail("Böyle bir eleman yok.");
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            if (e.shop == shop.districtId) return ActionResult.Success();
            string replaced = Assign(e, shop);
            NotifyChanged();
            return ActionResult.Success(e.name + " artık " + shop.District.Name + " dükkânında." + replaced);
        }

        private string Assign(Employee e, ShopState shop)
        {
            var old = e.IsTeller ? TellerOf(shop) : CleanerOf(shop);
            e.shop = shop.districtId;
            if (old == null || old == e) return "";
            old.shop = null;
            return " " + old.name + " boşta kaldı.";
        }

        public ActionResult Fire(int employeeId)
        {
            var e = FindEmployee(employeeId);
            if (e == null) return ActionResult.Fail("Böyle bir eleman yok.");
            State.employees.Remove(e);
            State.calls.RemoveAll(c => c.employeeId == e.id && c.Status == CallStatus.Pending);
            NotifyChanged();
            return ActionResult.Success(e.name + " ile yollarınızı ayırdınız.");
        }

        /// <summary>Şube bugün açık mı? (Sen oradaysan ya da tezgâhtar varsa.)</summary>
        public bool BranchOpen(ShopState shop) => shop == ActiveShop || TellerOf(shop) != null;

        /// <summary>Tezgâhtarlı bir şubenin ortalama günlük kârı (maaş hariç).</summary>
        public long ExpectedBranchProfit(ShopState shop)
        {
            var t = TellerOf(shop);
            if (t == null) return 0;
            return Money.RoundNice(BranchIncomeOf(shop) * Property.BranchProfitFactor * Property.Skill(t.stars)
                                   * Property.DirtCustomers(shop.dirt));
        }

        // =====================================================================
        //  Şube günü (akşam) ve aramalar
        // =====================================================================

        /// <summary>Bugün çalan, henüz cevap verilmemiş şube araması (aktif dükkânda sırası geldiyse).</summary>
        public BranchCall IncomingCall =>
            Phase == DayPhase.Open
                ? State.calls.Find(c => c.day == State.day && c.Status == CallStatus.Pending && c.atCustomer <= State.customerIndex)
                : null;

        public List<BranchCall> TodayCalls => State.calls.FindAll(c => c.day == State.day);

        public Employee CallerOf(BranchCall c) => FindEmployee(c.employeeId);

        /// <summary>Sabah: tezgâhtarlı şubelerden gün içinde gelecek büyük işler.</summary>
        private void PlanBranchCalls()
        {
            State.calls.RemoveAll(c => c.day < State.day - 3);
            for (int i = 0; i < State.shops.Count; i++)
            {
                if (i == State.activeShop) continue;
                var shop = State.shops[i];
                var t = TellerOf(shop);
                if (t == null) continue;
                var rng = Rng.For(State.seed, State.day, Property.SaltCalls + i * 13);
                if (!rng.Chance(Property.CallChance)) continue;
                var d = shop.District;
                int tier = Math.Max(0, d.MaxTier - (rng.Chance(0.3) ? 1 : 0));
                tier = Math.Min(tier, Math.Max(1, Upgrades.SecurityTierCap(shop.Level(UpgradeType.Guvenlik))));
                var models = Catalog.ModelsOfTier((WatchTier)tier);
                var model = rng.Pick(models);
                var cond = (WatchCondition)rng.WeightedIndex(Catalog.SellerConditionWeights);
                long value = Catalog.MarketValue(model, cond);
                var call = new BranchCall
                {
                    id = State.nextCallId++,
                    day = State.day,
                    shop = shop.districtId,
                    employeeId = t.id,
                    kind = (int)(rng.Chance(0.5) ? CallKind.Buy : CallKind.Sell),
                    modelId = model.Id,
                    atCustomer = rng.NextInt(1, Math.Max(2, State.customersToday)),
                };
                if (call.Kind == CallKind.Buy)
                {
                    call.fake = rng.Chance(Property.CallFakeChance);
                    call.trueValue = call.fake ? Fakes.FakeValue(model) : value;
                    call.price = Money.RoundNice(value * rng.NextRange(0.45, 1.1));
                    call.suspicious = call.fake ? rng.Chance(Property.SenseFake(t.stars)) : rng.Chance(0.05);
                }
                else
                {
                    call.trueValue = value;
                    call.price = Money.RoundNice(value * rng.NextRange(0.85, 1.5));
                }
                double noise = Property.Noise(t.stars);
                call.estimate = Money.RoundNice(value * Math.Max(0.3, 1 + (rng.NextDouble() * 2 - 1) * noise * 1.7));
                State.calls.Add(call);
            }
        }

        /// <summary>Telefonu aç ve kararı ver.</summary>
        public ActionResult AnswerCall(int callId, bool accept)
        {
            var c = State.calls.Find(x => x.id == callId);
            if (c == null || c.Status != CallStatus.Pending) return ActionResult.Fail("Bu arama bitti.");
            ResolveCall(c, accept, false);
            NotifyChanged();
            return ActionResult.Success(CallOutcome(c));
        }

        /// <summary>"Sen karar ver" — tezgâhtar kendi bildiğini okur.</summary>
        public ActionResult DelegateCall(int callId)
        {
            var c = State.calls.Find(x => x.id == callId);
            if (c == null || c.Status != CallStatus.Pending) return ActionResult.Fail("Bu arama bitti.");
            ResolveCall(c, EmployeeWouldAccept(c), true);
            NotifyChanged();
            return ActionResult.Success(CallOutcome(c));
        }

        private bool EmployeeWouldAccept(BranchCall c)
        {
            if (c.Kind == CallKind.Buy) return !c.suspicious && c.price < c.estimate * 0.9;
            return c.price > c.estimate;
        }

        private void ResolveCall(BranchCall c, bool accept, bool auto)
        {
            c.status = (int)(auto ? (accept ? CallStatus.AutoAccepted : CallStatus.AutoRejected)
                                  : (accept ? CallStatus.Accepted : CallStatus.Rejected));
            c.result = 0;
            c.repDelta = 0;
            if (accept)
            {
                if (c.Kind == CallKind.Buy)
                {
                    c.result = Money.RoundNice(c.trueValue * 0.95) - c.price;
                    if (c.fake) c.repDelta = -2;                        // taklit satan dükkân diye adın çıkar
                    else if (c.price < c.trueValue * 0.5) c.repDelta = -1; // adamı soydun, çarşıda konuşulur
                }
                else
                {
                    c.result = c.price - Money.RoundNice(c.trueValue * 0.85);
                    if (c.price > c.trueValue * 1.4) c.repDelta = -2;   // müşteriyi kazıkladın
                }
            }
            State.money += c.result;
            State.today.branchIncome += c.result;
            if (c.repDelta != 0) AddReputation(c.repDelta);
        }

        public static string CallOutcome(BranchCall c)
        {
            string who = c.Status == CallStatus.AutoAccepted || c.Status == CallStatus.AutoRejected ? "Tezgâhtar " : "";
            if (c.Status == CallStatus.Rejected || c.Status == CallStatus.AutoRejected)
                return who + "İş olmadı, müşteri gitti.";
            string money = c.result >= 0 ? "+" + Money.Format(c.result) : "-" + Money.Format(-c.result);
            string s = (c.Kind == CallKind.Buy ? "Saat alındı. " : "Saat satıldı. ") + "Sonuç: " + money + ".";
            if (c.fake) s += " Eyvah, saat TAKLİT çıktı!";
            if (c.repDelta < 0) s += " İtibar " + c.repDelta + ".";
            return who + s;
        }

        /// <summary>Akşam: şubeleri tezgâhtarlar işletir, maaşlar ödenir, kir birikir.</summary>
        private long RunBranches()
        {
            long total = 0;
            int repLoss = 0;
            // Cevapsız aramaları tezgâhtar kendisi karara bağlar.
            foreach (var c in State.calls)
                if (c.day == State.day && c.Status == CallStatus.Pending)
                {
                    ResolveCall(c, EmployeeWouldAccept(c), true);
                    if (c.repDelta < 0)
                        AddNews("ŞUBEDE YANLIŞ KARAR", "Telefonu açmadın, " + Districts.Get(c.shop).Name + " tezgâhtarı kendi karar verdi: " + CallOutcome(c), true, "phone");
                }

            for (int i = 0; i < State.shops.Count; i++)
            {
                var shop = State.shops[i];
                if (i == State.activeShop)
                {
                    shop.dirt = Property.ClampDirt(shop.dirt + Property.DirtPerCustomer * State.customersToday);
                    continue;
                }
                shop.branchDay = State.day;
                shop.branchNote = null;
                var t = TellerOf(shop);
                if (t == null)
                {
                    shop.branchCustomers = 0;
                    shop.branchProfit = 0;
                    shop.branchNote = "Kapalı: tezgâhtar yok";
                    continue;
                }
                var rng = Rng.For(State.seed, State.day, Property.SaltBranch + i * 17);
                int customers = rng.NextInt(Property.BranchCustomersMin, Property.BranchCustomersMax + 1);
                double clean = Property.DirtCustomers(shop.dirt);
                double perCustomer = BranchIncomeOf(shop) * Property.BranchProfitFactor / 3.5 * Property.Skill(t.stars) * clean;
                long profit = 0;
                for (int k = 0; k < customers; k++) profit += Money.RoundNice(perCustomer * rng.NextRange(0.6, 1.4));
                if (rng.Chance(Property.Mistake(t.stars)))
                {
                    long loss = Money.RoundNice(BranchIncomeOf(shop) * rng.NextRange(0.4, 1.0));
                    profit -= loss;
                    string what = rng.Pick(new[]
                    {
                        "taklit bir saati orijinal diye aldı",
                        "pahalı bir saati yok pahasına sattı",
                        "müşteriye ters cevap verdi, adam kavga edip gitti",
                        "kasayı açık unuttu, bir saat kayboldu",
                    });
                    shop.branchNote = t.name + " " + what + " (-" + Money.Format(loss) + ")";
                    if (repLoss < Property.MaxBranchRepLoss)
                    {
                        repLoss++;
                        AddReputation(-1);
                        shop.branchNote += ", itibar -1";
                    }
                    AddNews("ŞUBEDE YANLIŞ KARAR", shop.District.Name + ": " + shop.branchNote + ". Ana dükkânın adı da etkilendi.", true, "phone");
                }
                if (CleanerOf(shop) == null)
                    shop.dirt = Property.ClampDirt(shop.dirt + Property.DirtPerBranchCustomer * customers);
                shop.branchCustomers = customers;
                shop.branchProfit = profit;
                total += profit;
            }

            // Temizlikçiler akşam her yeri pırıl pırıl yapar.
            foreach (var shop in State.shops)
                if (CleanerOf(shop) != null) shop.dirt = 0;

            // Pis dükkân: müşteriler şikâyet eder.
            if (ActiveShop.dirt >= Property.FilthyLevel)
            {
                AddReputation(-1);
                AddNews("MÜŞTERİLER ŞİKÂYETÇİ", ActiveDistrict.Name + " dükkânı çok pis! Müşteriler internette yorum yazdı. İtibar -1.", true, "warning");
            }
            return total;
        }

        // =====================================================================
        //  Temizlik
        // =====================================================================

        public int ActiveDirt => ActiveShop.dirt;

        /// <summary>Temizlik mini oyununun sonucu (0..1: silinen kir oranı).</summary>
        public ActionResult Clean(double score)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken temizlik olmaz.");
            if (ActiveShop.dirt <= 0) return ActionResult.Fail("Dükkân zaten pırıl pırıl.");
            score = Math.Max(0, Math.Min(1, score));
            int before = ActiveShop.dirt;
            ActiveShop.dirt = Property.ClampDirt((int)Math.Round(before * (1 - score)));
            NotifyChanged();
            return ActionResult.Success("Dükkân " + Property.DirtName(ActiveShop.dirt).ToLowerInvariant() +
                                        " oldu (kir %" + before + " → %" + ActiveShop.dirt + ").");
        }
    }
}
