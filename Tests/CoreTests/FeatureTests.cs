using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Kutu ve belge, yetkili bayi, koleksiyon (müze duvarı) ve müzik testleri.</summary>
    public static partial class Program
    {
        private static WatchModel BrandedModel(WatchTier tier) => Catalog.ModelsOfTier(tier).First(m => m.IsBranded);
        private static WatchModel PlainModel => Catalog.Models.First(m => !m.IsBranded);

        /// <summary>Vitrine belli bir modelden saat koyar.</summary>
        private static WatchItem AddModelWatch(ShopGame g, WatchModel model, WatchCondition c = WatchCondition.CokIyi,
            bool box = false, bool papers = false)
        {
            var w = new WatchItem
            {
                id = g.State.nextWatchId++, modelId = model.Id, condition = (int)c, purchasePrice = 100,
                acquiredDay = g.State.day, serial = Fakes.MakeSerial(model, g.State.nextWatchId), box = box, papers = papers,
            };
            w.listPrice = Money.RoundNice(w.MarketValue * ShopGame.DefaultMarkup);
            g.State.inventory.Add(w);
            return w;
        }

        /// <summary>Dükkânı açar, herkesi reddeder ve akşama getirir (günü geçirmez).</summary>
        private static void CloseToEvening(ShopGame g)
        {
            if (g.Phase == DayPhase.Morning) g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 500)
            {
                var n = g.Current;
                if (n != null && n.IsOpen) g.Reject();
                else if (!g.NextCustomer().Ok) break;
            }
            if (g.Phase == DayPhase.Open) g.CloseDay();
        }

        // ------------------------------------------------------------------
        //  Kutu ve belge
        // ------------------------------------------------------------------

        private static void TestFullSet()
        {
            var eko = BrandedModel(WatchTier.Ekonomik);
            var lux = BrandedModel(WatchTier.Luks);
            var plain = PlainModel;

            Check(FullSet.Multiplier(plain, true, true) == 1.0 && FullSet.Value(plain, WatchCondition.Iyi, 0, true, true) ==
                  Catalog.MarketValue(plain, WatchCondition.Iyi, 0), "Markasız saatte kutu/belge değeri değiştirmez");
            Check(FullSet.Multiplier(lux, true, true) > FullSet.Multiplier(lux, false, true)
                  && FullSet.Multiplier(lux, false, true) > FullSet.Multiplier(lux, true, false)
                  && FullSet.Multiplier(lux, true, false) > 1.0, "Tam takım > belgeli > kutulu > çıplak");
            Check(Math.Abs(FullSet.Multiplier(lux, true, true) - (1 + FullSet.BoxBonus(lux) + FullSet.PapersBonus(lux) + FullSet.SetBonus)) < 1e-9,
                "Tam takım bonusu kutu + belge + takım");
            Check(FullSet.Multiplier(lux, true, true) > FullSet.Multiplier(eko, true, true), "Lüks saatte tam takımın payı büyük");

            var w = new WatchItem { modelId = lux.Id, condition = (int)WatchCondition.CokIyi };
            long bare = w.MarketValue;
            w.box = true;
            long boxed = w.MarketValue;
            w.papers = true;
            long full = w.MarketValue;
            Check(bare < boxed && boxed < full && w.FullSetComplete, "Kutu ve belge saatin değerini artırır");
            Check(full == FullSet.Value(lux, WatchCondition.CokIyi, 0, true, true), "Saat değeri FullSet.Value ile aynı");
            w.defects = (int)WatchDefect.Cizik;
            Check(w.RepairedValue == full && w.MarketValue < full, "Tamir sonrası değer kutu/belgeyi korur");
            w.fake = true;
            w.fakeKnown = true;
            Check(w.MarketValue == Fakes.FakeValue(lux), "Sahte olduğu bilinen saate kutu değer katmaz");

            // Zar: sıfır saat çoğunlukla kutulu gelir, çalıntı belgesiz, markasız hiç
            var rng = new Rng(123);
            int boxNew = 0, papersNew = 0, boxDamaged = 0, hotPapers = 0, plainAny = 0, fakeBox = 0;
            const int rolls = 4000;
            for (int i = 0; i < rolls; i++)
            {
                FullSet.Roll(rng, lux, WatchCondition.Sifir, false, false, out bool b, out bool p);
                if (b) boxNew++;
                if (p) papersNew++;
                FullSet.Roll(rng, lux, WatchCondition.Hasarli, false, false, out b, out p);
                if (b) boxDamaged++;
                FullSet.Roll(rng, lux, WatchCondition.Sifir, false, true, out b, out p);
                if (p) hotPapers++;
                FullSet.Roll(rng, plain, WatchCondition.Sifir, false, false, out b, out p);
                if (b || p) plainAny++;
                FullSet.Roll(rng, lux, WatchCondition.Hasarli, true, false, out b, out p);
                if (b) fakeBox++;
            }
            Check(boxNew > rolls * 0.75 && boxDamaged < rolls * 0.15, $"Sıfır saat çoğunlukla kutulu ({boxNew}), hasarlı nadiren ({boxDamaged})");
            Check(papersNew < boxNew, "Belge kutudan nadir");
            Check(hotPapers == 0, "Çalıntı malın belgesi olmaz");
            Check(plainAny == 0, "Markasız saatte kutu/belge yok");
            Check(fakeBox > boxDamaged * 2, "Taklitçi kutusunu da basar (hasarlı görünse bile)");

            Check(FullSet.Label(true, true).StartsWith("Tam takım") && FullSet.Label(false, false).StartsWith("Kutusuz"), "Etiket yazısı");
            Check(FullSet.BonusText(lux, true, true) == "+%" + Math.Round((FullSet.Multiplier(lux, true, true) - 1) * 100), "Bonus yazısı: " + FullSet.BonusText(lux, true, true));
            Check(FullSet.SpareBoxPrice(plain) == 0 && FullSet.SpareBoxPrice(eko) >= 50 && FullSet.SpareBoxPrice(lux) > FullSet.SpareBoxPrice(eko),
                "Kutu fiyatı modele göre");

            // Gelen satıcıların saatleri: markalılarda kutu/belge karışık, markasızda hiç
            int branded = 0, withBox = 0, withPapers = 0, plainBox = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int d = 0; d < 10; d++)
                {
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 500)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            var cw = n.PlayerBuys ? n.Customer.Watch : null;
                            if (cw != null && !cw.Model.IsBranded && (cw.box || cw.papers)) plainBox++;
                            if (cw != null && cw.Model.IsBranded)
                            {
                                branded++;
                                if (cw.box) withBox++;
                                if (cw.papers) withPapers++;
                                Check(!cw.hot || !cw.papers, "Çalıntı saat belgesiz gelir");
                            }
                            g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Open) g.CloseDay();
                    g.AdvanceToNextDay();
                }
            }
            Check(branded > 30 && withBox > 0 && withBox < branded && withPapers > 0 && withPapers < withBox,
                $"Satıcıların markalı saatleri karışık gelir ({withBox} kutulu, {withPapers} belgeli / {branded})");
            Check(plainBox == 0, "Markasız saat kutusuz gelir");

            // Toptancı malı: sıfır ve kutulu ama belgesiz
            var s = ShopGame.NewGame(4);
            s.DebugAddMoney(1_000_000);
            int idx = s.State.supplierOffers.FindIndex(o => o.Model.IsBranded);
            Check(idx >= 0, "Toptancıda markalı saat var");
            if (idx >= 0)
            {
                Check(s.BuySupplierOffer(idx).Ok, "Toptancıdan alındı");
                var bought = s.State.inventory.Last();
                Check(bought.Condition == WatchCondition.Sifir && bought.box && !bought.papers, "Toptancı malı kutulu, belgesiz");
            }
        }

        /// <summary>Kayıp kutu Sarı Site'den alınır: değer ve etiket artar, parası bakım giderine yazılır.</summary>
        private static void TestSpareBox()
        {
            var g = ShopGame.NewGame(5);
            g.DebugAddMoney(1_000_000);
            var model = BrandedModel(WatchTier.OrtaSegment);
            var w = AddModelWatch(g, model, WatchCondition.CokIyi, false, true);
            long price = FullSet.SpareBoxPrice(model);
            long money = g.State.money, list = w.listPrice, value = w.MarketValue, paid = w.purchasePrice, repairs = g.State.today.repairs;
            var r = g.BuySpareBox(w.id);
            Check(r.Ok && w.box && w.FullSetComplete, "Kutu alındı: " + r.Message);
            Check(g.State.money == money - price && g.State.today.repairs == repairs + price && w.purchasePrice == paid + price,
                "Kutunun parası kasadan çıkar, maliyete eklenir");
            Check(w.MarketValue > value && w.listPrice > list, "Değer ve etiket arttı");
            Check(w.MarketValue - value > price, $"Kutu fiyatından fazla değer katar ({w.MarketValue - value} > {price})");
            Check(r.Message.Contains("tam takım"), "Tam takım oldu mesajı");
            Check(!g.BuySpareBox(w.id).Ok, "İkinci kutu alınmaz");
            Check(!g.CanBuySpareBox(AddModelWatch(g, PlainModel)).Ok, "Markasız saate kutu aranmaz");
            var fake = AddModelWatch(g, model);
            fake.fake = fake.fakeKnown = true;
            Check(!g.CanBuySpareBox(fake).Ok, "Sahte saate kutu alınmaz");
            var other = AddModelWatch(g, model);
            long keep = g.State.money;
            g.State.money = 10;
            Check(!g.CanBuySpareBox(other).Ok, "Para yetmezse alınmaz");
            g.State.money = keep;
            g.State.inventory.RemoveAll(x => x.KnownFake);
            CloseToEvening(g);
            Check(!g.BuySpareBox(other.id).Ok && !other.box, "Akşam Sarı Site kapalı");
        }

        // ------------------------------------------------------------------
        //  Yetkili bayi
        // ------------------------------------------------------------------

        private static void TestDealer()
        {
            var eko = BrandedModel(WatchTier.Ekonomik);
            var prem = BrandedModel(WatchTier.Premium);
            var lux = BrandedModel(WatchTier.Luks);

            Check(!Dealer.Sells(PlainModel) && Dealer.Sells(eko), "Bayi sadece markalı saat satar");
            foreach (var m in new[] { eko, prem, lux })
            {
                long nv = Dealer.NewValue(m), p0 = Dealer.Price(m, 0);
                Check(p0 < nv && p0 >= nv * 0.9, $"{m.FullName}: bayi fiyatı sıfır tam takım değerinin biraz altında ({p0} / {nv})");
                Check(Dealer.Price(m, Dealer.MaxLoyalty) < p0 && Dealer.Price(m, 99) == Dealer.Price(m, Dealer.MaxLoyalty),
                    "Sadakat indirimi (sınırlı)");
            }
            Check(Dealer.Days(eko, 0) == 1 && Dealer.Days(prem, 0) == 2 && Dealer.Days(lux, 0) == Dealer.LuxuryWaitDays,
                "Teslim süreleri");
            Check(Dealer.Days(lux, Dealer.MaxLoyalty) < Dealer.Days(lux, 0) && Dealer.Days(lux, 99) >= 2, "Sadakat bekleme listesini kısaltır");
            Check(Dealer.OnWaitlist(lux) && !Dealer.OnWaitlist(prem), "Lüks saat bekleme listesinde");

            // Satılmamış model kilitli; gerçek bir satış modeli açar
            var sale = FindCustomer(n => !n.PlayerBuys && !n.IsService && n.Customer.Watch != null && n.Customer.Watch.Model.IsBranded, x =>
            {
                if (x.State.inventory.Any(w => w.Model.IsBranded)) return;
                var bw = AddModelWatch(x, BrandedModel(WatchTier.Ekonomik));
                bw.listPrice = Money.RoundNice(bw.MarketValue * 0.9);
            }, 60, 10);
            Check(sale != null, "Markalı saate alıcı geldi");
            if (sale != null)
            {
                var sold = sale.Current.Customer.Watch;
                Check(!sale.HasSold(sold.modelId) && !sale.CanOrderFromDealer(sold.Model).Ok, "Satılmamış model bayide kilitli");
                var acc = sale.AcceptOffer();
                Check(acc.Ok && sale.Current.State == DealState.Deal, "Satış oldu");
                Check(sale.HasSold(sold.modelId) && sale.DealerModels.Any(m => m.Id == sold.modelId), "Satılan model bayide açıldı");
            }

            var g = ShopGame.NewGame(8);
            g.DebugAddMoney(50_000_000);
            Check(g.State.soldModels.Count == 0 && g.DealerModels.Count == 0, "Yeni oyunda bayi listesi boş");
            Check(!g.OrderFromDealer(eko.Id).Ok, "Satılmamış model sipariş edilmez");
            g.State.soldModels.AddRange(new[] { lux.Id, eko.Id, prem.Id, PlainModel.Id });
            var models = g.DealerModels;
            Check(models.Count == 3 && models.All(m => m.IsBranded) && models[0].Id == eko.Id && models[2].Id == lux.Id,
                "Bayi listesi: satılmış markalı modeller, sınıfa göre");

            long money = g.State.money, spent = g.State.today.spent;
            long price = Dealer.Price(eko, 0);
            var r = g.OrderFromDealer(eko.Id);
            Check(r.Ok, "Sipariş verildi: " + r.Message);
            var ekoOrder = g.State.dealerOrders.Last();
            Check(g.State.money == money - price && g.State.today.spent == spent + price && ekoOrder.price == price,
                "Para peşin ödenir");
            Check(ekoOrder.arriveDay == g.State.day + 1 && ekoOrder.Status == DealerOrderStatus.OnTheWay, "Yarın gelir");
            Check(g.OrderFromDealer(prem.Id).Ok && g.OrderFromDealer(lux.Id).Ok, "Üç sipariş");
            Check(!g.CanOrderFromDealer(eko).Ok && g.OpenDealerOrders.Count == Dealer.MaxOpenOrders, "En fazla üç açık sipariş");
            var premOrder = g.State.dealerOrders.First(o => o.modelId == prem.Id);
            var luxOrder = g.State.dealerOrders.First(o => o.modelId == lux.Id);
            Check(luxOrder.arriveDay == g.State.day + Dealer.LuxuryWaitDays, "Lüks saat bekleme listesinde");

            money = g.State.money;
            long refund = Dealer.CancelRefund(luxOrder);
            Check(refund < luxOrder.price && refund >= luxOrder.price * 0.85, "İptalde kesinti var");
            Check(g.CancelDealerOrder(luxOrder.id).Ok && luxOrder.Status == DealerOrderStatus.Cancelled && g.State.money == money + refund,
                "İptal: para kesintiyle geri gelir");
            Check(!g.CancelDealerOrder(luxOrder.id).Ok, "İki kez iptal edilmez");

            // Ertesi sabah: vitrine sıfır, kutulu, belgeli, orijinal saat gelir
            g.State.inventory.Clear();
            SkipDay(g);
            var w = g.State.inventory.FirstOrDefault(x => x.modelId == eko.Id);
            Check(w != null && ekoOrder.Status == DealerOrderStatus.Delivered, "Bayi siparişi geldi");
            if (w != null)
            {
                Check(w.Condition == WatchCondition.Sifir && w.defects == 0 && w.box && w.papers && w.verified && !w.fake && !w.hot,
                    "Bayi malı sıfır, tam takım, orijinal");
                Check(w.purchasePrice == price && w.listPrice > price, "Alış fiyatı bayi fiyatı");
                Check(w.MarketValue > price && w.MarketValue < price * 1.12, $"Bayi malında kâr payı düşük ({w.MarketValue} / {price})");
            }
            Check(g.TodayNews.Any(n => n.title == "BAYİDEN SAAT GELDİ"), "Sabah haberi");
            // (Bayi fiyatı kuru da izler: sadakat indirimini kurdan ayrı ölç.)
            Check(g.State.stats.dealerOrders == 1 && g.DealerLoyalty(eko.Brand) == 1 && Dealer.Price(eko, 1) < price
                  && g.DealerPrice(eko) == Money.RoundNice(Dealer.Price(eko, 1) * g.FxMultiplier(eko)), "Sadakat arttı");

            // Vitrin doluyken gelen sipariş bayide bekler
            while (!g.InventoryFull) AddWatch(g, WatchTier.Markasiz);
            SkipDay(g);
            Check(premOrder.Status == DealerOrderStatus.Ready && g.ReadyDealerOrders == 1, "Vitrin doluyken sipariş bayide bekler");
            Check(g.TodayNews.Any(n => n.title == "BAYİ SİPARİŞİ BEKLİYOR"), "Bekleyen sipariş haberi");
            Check(!g.CancelDealerOrder(premOrder.id).Ok, "Gelen sipariş iptal edilmez");
            Check(!g.ClaimDealerOrder(premOrder.id).Ok, "Vitrin doluyken teslim alınmaz");
            int countBefore = g.State.inventory.Count;
            g.State.inventory.RemoveAt(g.State.inventory.Count - 1);
            var claim = g.ClaimDealerOrder(premOrder.id);
            Check(claim.Ok && premOrder.Status == DealerOrderStatus.Delivered && g.State.inventory.Count == countBefore
                  && g.State.inventory.Any(x => x.modelId == prem.Id), "Yer açınca teslim alındı: " + claim.Message);
            Check(g.State.stats.dealerOrders == 2 && g.ReadyDealerOrders == 0, "İkinci teslim sayıldı");

            // Kayıt/yükleme
            Check(g.OrderFromDealer(eko.Id).Ok, "Yeni sipariş");
            var re = Reload(g);
            Check(re.State.dealerOrders.Count == g.State.dealerOrders.Count && re.OpenDealerOrders.Count == 1
                  && re.State.soldModels.Count == g.State.soldModels.Count && re.DealerLoyalty(eko.Brand) == 1
                  && re.State.nextDealerOrderId == g.State.nextDealerOrderId, "Bayi bilgisi kayıtta kalır");

            // Eski siparişler birikmez
            for (int i = 0; i < 20; i++)
            {
                var open = g.OpenDealerOrders.FirstOrDefault(o => o.Status == DealerOrderStatus.OnTheWay);
                if (open != null) g.CancelDealerOrder(open.id);
                g.OrderFromDealer(eko.Id);
            }
            Check(g.State.dealerOrders.Count <= 12 && g.OpenDealerOrders.Count == 1, "Bitmiş siparişler listeden atılır");

            CloseToEvening(g);
            Check(!g.OrderFromDealer(eko.Id).Ok, "Akşam bayi sipariş almaz");
        }

        // ------------------------------------------------------------------
        //  Koleksiyon (müze duvarı)
        // ------------------------------------------------------------------

        private static void TestCollection()
        {
            Check(Collection.Capacity(0) == Collection.BaseSlots && Collection.Capacity(Collection.ReputationPerSlot) == Collection.BaseSlots + 1
                  && Collection.Capacity(1_000_000) == Collection.MaxSlots && Collection.Capacity(-50) == Collection.BaseSlots, "Koleksiyon yeri itibarla artar");
            Check(Collection.NextSlotReputation(0) == Collection.ReputationPerSlot && Collection.NextSlotReputation(1_000_000) == -1,
                "Bir sonraki yer için gereken itibar");
            Check(Collection.Sets.Select(s => s.Id).Distinct().Count() == Collection.Sets.Count, "Set kimlikleri tekil");
            Check(Collection.Sets.All(s => s.Needed >= 2 && s.Name.Length > 0 && s.Description.Length > 0), "Setler tanımlı");
            Check(Collection.RichChance(0) == 0 && Collection.RichChance(10_000) == Collection.RichMax, "Prestij zengin müşteri getirir (sınırlı)");

            var g = ShopGame.NewGame(12);
            g.DebugAddMoney(1_000_000);
            g.State.inventory.Clear();
            g.State.reputation = 0;
            Check(g.CollectionCapacity == Collection.BaseSlots && g.CollectionIncome == 0 && g.CollectionPrestige == 0, "Boş koleksiyon");

            var lux = AddModelWatch(g, BrandedModel(WatchTier.Luks), WatchCondition.Sifir, true, true);
            Check(Collection.Prestige(lux) == 8 + 2 + 1, "Prestij: sınıf + tam takım + sıfır");
            var plain = AddModelWatch(g, PlainModel);
            Check(Collection.Prestige(plain) == 1, "Markasız saat prestiji");

            int collected = g.State.stats.collected;
            var r = g.AddToCollection(lux.id);
            Check(r.Ok && g.FindCollected(lux.id) == lux && g.FindWatch(lux.id) == null && g.State.stats.collected == collected + 1,
                "Saat koleksiyona kaldırıldı: " + r.Message);
            Check(g.CollectionPrestige == Collection.Prestige(lux) && g.CollectionIncome == Money.RoundNice(lux.MarketValue * Collection.DailyIncomeRate),
                "Prestij ve günlük gelir");

            var broken = AddModelWatch(g, BrandedModel(WatchTier.Ekonomik));
            broken.defects = (int)WatchDefect.Bozuk;
            Check(!g.AddToCollection(broken.id).Ok, "Bozuk saat sergilenmez");
            var known = AddModelWatch(g, BrandedModel(WatchTier.Ekonomik));
            known.fake = known.fakeKnown = true;
            Check(!g.AddToCollection(known.id).Ok, "Sahte olduğu bilinen saat konmaz");
            var wanted = AddModelWatch(g, BrandedModel(WatchTier.Ekonomik));
            wanted.hot = true;
            wanted.hotNoticeDay = g.State.day;
            Check(!g.AddToCollection(wanted.id).Ok, "Polisin aradığı saat saklanmaz");
            g.State.inventory.RemoveAll(x => x == broken || x == known || x == wanted);

            // Sınıf merdiveni: her sınıftan bir saat (markasız zaten var: lüks + markasız + 3 sınıf)
            Check(g.AddToCollection(plain.id).Ok, "Markasız saat eklendi");
            var ladder = Collection.GetSet("merdiven");
            Check(Collection.Progress(ladder, g.State.collection) == 2 && !Collection.Complete(ladder, g.State.collection), "Merdiven 2/5");
            var e1 = AddModelWatch(g, BrandedModel(WatchTier.Ekonomik));
            var e2 = AddModelWatch(g, BrandedModel(WatchTier.OrtaSegment));
            Check(g.AddToCollection(e1.id).Ok && g.AddToCollection(e2.id).Ok, "İki saat daha");
            Check(g.CollectionFull, "Dört yer doldu");
            var p = AddModelWatch(g, BrandedModel(WatchTier.Premium));
            var full = g.AddToCollection(p.id);
            Check(!full.Ok && full.Message.Contains("tibar"), "Koleksiyon dolu: " + full.Message);

            g.State.reputation = Collection.ReputationPerSlot;
            long money = g.State.money, other = g.State.today.other;
            int rep = g.State.reputation;
            long reward = Collection.SetReward(ladder, g.State.collection.Concat(new[] { p }).ToList());
            var done = g.AddToCollection(p.id);
            Check(done.Ok && done.Message.Contains("SET TAMAM") && Collection.Complete(ladder, g.State.collection), "Merdiven tamam: " + done.Message);
            Check(g.State.collectionSets.Contains("merdiven") && g.State.money == money + reward && g.State.today.other == other + reward
                  && g.State.reputation >= rep + ladder.Reputation, "Set ödülü: para ve itibar");
            Check(reward == Money.RoundNice(g.State.collection.Sum(x => x.MarketValue) * Collection.SetRewardRate), "Ödül setteki saatlerin %5'i");
            Check(g.CollectionPrestige == g.State.collection.Sum(Collection.Prestige) + Collection.SetPrestige, "Tamam set prestiji");
            Check(Collection.DailyIncome(g.State.collection) ==
                  Money.RoundNice(Collection.TotalValue(g.State.collection) * Collection.DailyIncomeRate * (1 + Collection.SetIncomeBonus)),
                "Tamam set geliri artırır");

            // Vitrine geri al ve yeniden koy: ödül ikinci kez gelmez
            Check(g.RemoveFromCollection(p.id).Ok && g.FindWatch(p.id) == p && g.FindCollected(p.id) == null, "Vitrine geri alındı");
            money = g.State.money;
            var again = g.AddToCollection(p.id);
            Check(again.Ok && !again.Message.Contains("SET TAMAM") && g.State.money == money, "Set ödülü bir kez verilir");
            while (!g.InventoryFull) AddWatch(g, WatchTier.Markasiz);
            Check(!g.RemoveFromCollection(p.id).Ok, "Vitrin doluyken geri alınmaz");
            g.State.inventory.Clear();

            // Akşam: bilet geliri kasaya ve rapora
            long income = g.CollectionIncome;
            CloseToEvening(g);
            Check(g.State.today.collection == income && income > 0, "Akşam ziyaretçi geliri");
            Check(!g.AddToCollection(p.id).Ok && !g.RemoveFromCollection(p.id).Ok, "Akşam koleksiyon değişmez");
            // Kayıt/yükleme
            var re = Reload(g);
            Check(re.State.collection.Count == g.State.collection.Count && re.State.collectionSets.SequenceEqual(g.State.collectionSets)
                  && re.CollectionPrestige == g.CollectionPrestige, "Koleksiyon kayıtta kalır");

            // Koleksiyondaki taklit: meraklı biri fark edebilir
            ShopGame spotted = null;
            WatchItem fakeW = null;
            for (int seed = 1; seed <= 400 && spotted == null; seed++)
            {
                var f = ShopGame.NewGame(seed);
                f.State.reputation = 50;
                var fw = AddModelWatch(f, BrandedModel(WatchTier.Premium), WatchCondition.CokIyi, true, true);
                fw.fake = true;
                if (!f.AddToCollection(fw.id).Ok) continue;
                CloseToEvening(f);
                if (fw.fakeKnown) { spotted = f; fakeW = fw; }
            }
            Check(spotted != null, "Koleksiyondaki taklit fark edildi");
            if (spotted != null)
            {
                Check(spotted.FindCollected(fakeW.id) == null && spotted.FindWatch(fakeW.id) == fakeW, "Taklit duvardan indirildi, vitrine kondu");
                Check(spotted.State.reputation < 50, "İtibar düştü");
                Check(spotted.State.news.Any(n => n.title == "KOLEKSİYONDA SAHTE!"), "Haber çıktı");
            }

            // Polis koleksiyondaki çalıntı saati de bulur
            ShopGame raided = null;
            for (int seed = 1; seed <= 200 && raided == null; seed++)
            {
                var f = ShopGame.NewGame(seed);
                var hw = AddModelWatch(f, BrandedModel(WatchTier.Ekonomik));
                hw.hot = true;
                f.State.inventory.Remove(hw);
                f.State.collection.Add(hw);
                hw.hotNoticeDay = f.State.day;
                f.State.phase = (int)DayPhase.Evening;
                f.AdvanceToNextDay();
                if (!f.State.collection.Contains(hw)) raided = f;
            }
            Check(raided != null && raided.TodayNews.Any(n => n.title == "POLİS BASKINI!" && n.body.Contains("koleksiyonundaki")),
                "Polis koleksiyondaki çalıntıya el koyar");
        }

        // ------------------------------------------------------------------
        //  Müzik
        // ------------------------------------------------------------------

        private static void TestMusic()
        {
            // Her dükkânın kendi parçası var: hiçbiri başka semtle, menüyle ya da kovalamacayla ortak değil
            var used = new HashSet<MusicTrack> { MusicTrack.Menu, MusicTrack.Chase };
            foreach (var d in Districts.All)
                Check(used.Add(MusicTracks.ForDistrict(d.Id)), d.Name + ": dükkânın kendine ait müziği var");
            Check(used.Count == Enum.GetValues(typeof(MusicTrack)).Length, "Kullanılmayan müzik parçası yok");
            Check(MusicTracks.ForDistrict(null) == MusicTrack.Mahalle && MusicTracks.ForDistrict("yok") == MusicTrack.Mahalle, "Bilinmeyen semtte ilk dükkânın müziği");

            string root = System.IO.Directory.GetCurrentDirectory();
            while (root != null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "Assets", "Resources"))) root = System.IO.Path.GetDirectoryName(root);
            Check(root != null, "Müzik: proje klasörü bulundu");
            if (root == null) return;
            var files = new HashSet<string>();
            foreach (MusicTrack t in Enum.GetValues(typeof(MusicTrack)))
            {
                string file = System.IO.Path.Combine(root, "Assets", "Resources", MusicTracks.File(t).Replace('/', System.IO.Path.DirectorySeparatorChar) + ".ogg");
                Check(files.Add(file), $"{t}: dosyası başka parçayla ortak değil");
                Check(System.IO.File.Exists(file) && System.IO.File.Exists(file + ".meta"), $"{t}: müzik dosyası var ({file})");
                if (!System.IO.File.Exists(file)) continue;
                var data = System.IO.File.ReadAllBytes(file);
                double seconds = OggSeconds(data, out int channels, out int rate);
                Check(channels == 2 && rate == 44100, $"{t}: stereo, 44100 Hz ({channels} / {rate})");
                Check(seconds >= 60 && seconds <= 150, $"{t}: süre makul ({seconds:0.0} sn)");
                Check(data.Length < 3_000_000, $"{t}: dosya boyutu ({data.Length / 1024} KB)");
            }
        }

        /// <summary>Ogg Vorbis dosyasının süresi: son sayfanın örnek sayacı / örnekleme hızı.</summary>
        private static double OggSeconds(byte[] d, out int channels, out int rate)
        {
            channels = 0;
            rate = 1;
            for (int i = 0; i + 16 < d.Length && i < 200; i++)
                if (d[i] == 1 && d[i + 1] == 'v' && d[i + 2] == 'o' && d[i + 3] == 'r' && d[i + 4] == 'b' && d[i + 5] == 'i' && d[i + 6] == 's')
                {
                    channels = d[i + 11];
                    rate = BitConverter.ToInt32(d, i + 12);
                    break;
                }
            for (int i = d.Length - 27; i >= 0; i--)
                if (d[i] == 'O' && d[i + 1] == 'g' && d[i + 2] == 'g' && d[i + 3] == 'S')
                    return BitConverter.ToInt64(d, i + 6) / (double)rate;
            return 0;
        }
    }
}
