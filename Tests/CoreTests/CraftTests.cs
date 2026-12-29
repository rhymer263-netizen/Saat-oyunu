using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Lüks olmayan, parçası satılan dört farklı bağışçı (kasa, bezel, kadran, ibre, kayış için).</summary>
        private static string[] SampleParts()
        {
            var buyable = WatchParts.Donors.Select(Catalog.Get)
                .Where(m => Crafting.CanBuy(m) && Dealer.Sells(m) && m.Tier <= WatchTier.OrtaSegment).OrderBy(m => m.BasePrice).ToList();
            return new[] { buyable[0].Id, buyable[1].Id, buyable[2].Id, buyable[3].Id, buyable[0].Id };
        }

        /// <summary>Bağdat ve Nişantaşı'nda dükkânı olan zengin oyun.</summary>
        private static ShopGame CraftGame(int seed)
        {
            var g = ShopGame.NewGame(seed);
            g.DebugAddMoney(50_000_000);
            g.State.reputation = 50_000;
            Check(g.OpenNewShop(Crafting.AtolyeDistrict).Ok, "Bağdat'ta dükkân açılmalı");
            Check(g.OpenNewShop(Crafting.FabrikaDistrict).Ok, "Nişantaşı'nda dükkân açılmalı");
            g.State.soldModels.AddRange(WatchParts.Donors);   // bayi kataloğunda hepsi açık
            return g;
        }

        private static long ReportBalance(DayReport r) =>
            r.moneyStart + r.revenue - r.spent - r.invested - r.rent + r.branchIncome
            - r.repairs + r.bank + r.other - r.wages + r.collection + r.service;

        private static void TestCraftModels()
        {
            Check(WatchParts.Donors.Count >= 60, "Parça bağışçısı modeller: " + WatchParts.Donors.Count);
            Check(WatchParts.Donors.All(id => Catalog.Get(id) != null && Crafting.CanDonate(Catalog.Get(id))), "Bağışçılar katalogda");
            Check(Catalog.Models.Where(m => !Crafting.CanDonate(m)).All(m => !WatchParts.Has(m.Id)), "Çizimi olmayan saat parça vermez");
            Check(Math.Abs(Crafting.Shares.Sum() - 1.0) < 1e-9, "Parça payları toplamı 1");
            Check(WatchParts.Layers.Length == WatchParts.Crops.Length, "Her katmanın kırpma alanı var");

            var parts = SampleParts();
            string id = Crafting.BuildId(parts, 80, "ali|veli", "Bağdat No.1");
            Check(Crafting.IsCustom(id), "Kendi saat kimliği");
            var m = Catalog.Get(id);
            Check(m != null && m.Brand == "ALİVELİ" && m.Name == "Bağdat No.1", "Kimlikten model: " + (m == null ? "null" : m.FullName));
            Check(ReferenceEquals(m, Catalog.Get(id)), "Model önbellekten gelir");
            Check(!Catalog.Models.Contains(m) && !Catalog.ModelsOfTier(m.Tier).Contains(m), "Kendi saat rastgele üretime girmez");
            double raw = parts.Select((p, i) => Catalog.Get(p).BasePrice * Crafting.Shares[i]).Sum();
            Check(m.BasePrice == Math.Max(50, Money.RoundNice(raw * 0.8)), "Fiyat parçaların yüzdesi: " + m.BasePrice + " / " + raw);
            double tier = parts.Select((p, i) => (int)Catalog.Get(p).Tier * Crafting.Shares[i]).Sum();
            Check(Math.Abs((int)m.Tier - tier) <= 0.5 + 1e-9, "Sınıf parçaların ağırlıklı ortalaması");
            Check(m.Style.Shape == CaseShape.Round && !m.Style.Digital, "Kendi saat yuvarlak ve analog");
            Check(m.Style.CaseColor == Catalog.Get(parts[0]).Style.CaseColor && m.Style.DialColor == Catalog.Get(parts[2]).Style.DialColor
                  && m.Style.StrapColor == Catalog.Get(parts[4]).Style.StrapColor && m.Style.Bezel == Catalog.Get(parts[1]).Style.Bezel,
                "Renkler kendi parçasından");
            foreach (string f in m.Style.Features.Split(',').Where(x => x.Length > 0))
            {
                int slot = (int)Crafting.FeatureSlot(f);
                Check(Catalog.Get(parts[slot]).Style.Features.Split(',').Select(x => x.Trim()).Contains(f), "Özellik doğru parçadan: " + f);
            }
            Check(Fx.Of(m) == null, "Kendi saat yerli üretim (kur etkilemez)");

            // Bozuk kimlikler
            Check(Catalog.Get("oz|") == null && Catalog.Get("oz|a|b|c|d|e|80|X|Y") == null, "Bozuk kimlik");
            Check(Catalog.Get(id.Replace("|80|", "|0|")) == null && Catalog.Get(id.Replace("|80|", "|abc|")) == null, "Geçersiz değer yüzdesi");
            Check(Catalog.Get(Crafting.BuildId(parts, 80, "X", "Y") + "|fazla") == null, "Fazla alan");
            var custom = new[] { id, parts[1], parts[2], parts[3], parts[4] };
            Check(!Crafting.ValidParts(custom) && !Crafting.CanDonate(m), "Kendi saat parça vermez");
            var lux = WatchParts.Donors.Select(Catalog.Get).FirstOrDefault(x => x.Tier == WatchTier.Luks);
            if (lux != null) Check(Crafting.CanDonate(lux) && !Crafting.CanBuy(lux), "Lüks parça satın alınmaz");

            // Marka adı
            Check(Crafting.CleanBrand("  saatçi  ") == "SAATÇİ" && Crafting.CleanBrand("") == null && Crafting.CleanBrand(" | ") == null, "Logo temizlenir");
            Check(Crafting.CleanBrand(new string('a', 40)).Length == Crafting.MaxBrandLength, "Logo kısaltılır");

            // Söküm kırılma olasılıkları
            Check(Crafting.BreakChance(WatchCondition.Sifir, 0, PartKind.Kasa, 0) == 0, "Sıfır saatte parça kırılmaz");
            Check(Crafting.BreakChance(WatchCondition.Hasarli, 0, PartKind.Kasa, 0) > Crafting.BreakChance(WatchCondition.Iyi, 0, PartKind.Kasa, 0), "Kötü saat daha riskli");
            Check(Crafting.BreakChance(WatchCondition.Iyi, (int)WatchDefect.KayisEski, PartKind.Kayis, 2) >= 1, "Eski kayış hep kopar");
            Check(Crafting.BreakChance(WatchCondition.Hasarli, (int)WatchDefect.Cizik, PartKind.Bezel, 2) == 0, "En iyi aletle kırılmaz");
            Check(Crafting.BreakChance(WatchCondition.Hasarli, 0, PartKind.Kadran, 1) < Crafting.BreakChance(WatchCondition.Hasarli, 0, PartKind.Kadran, 0), "Alet riski azaltır");

            // Kapasite ve değer
            Check(Crafting.Capacity(CraftSite.Atolye, 3) == 1, "Atölye günde 1 saat");
            Check(Crafting.Capacity(CraftSite.Fabrika, 0) == 3 && Crafting.Capacity(CraftSite.Fabrika, 1) == 5, "Fabrika 3, bantla 5");
            Check(Crafting.ValuePercent(100, 15, 3) > Crafting.ValuePercent(0, 0, 0), "Ün ve kalite değeri artırır");
        }

        private static void TestCraftSites()
        {
            var g = ShopGame.NewGame(77);
            g.DebugAddMoney(10_000_000);
            Check(!g.SiteUnlocked(CraftSite.Atolye) && !g.CanOpenSite(CraftSite.Atolye).Ok, "Bağdat'ta dükkân yokken atölye kurulmaz");
            Check(!g.Quote(CraftSite.Atolye, SampleParts(), 1).Ok, "Kurulmadan iş verilmez");
            Check(g.CanOpenSite(CraftSite.Atolye).Message.Contains("Bağdat Caddesi'nde") && g.CanOpenSite(CraftSite.Fabrika).Message.Contains("Nişantaşı'nda"), "Kurulacağı semt doğru ekle yazılır");
            string root = OnboardingTests.Root();
            if (root != null)
                foreach (string site in new[] { "atolye", "fabrika" })
                    foreach (string photo in new[] { "empty", "inside", "night", "open", "evening", "work" })
                        Check(System.IO.File.Exists(System.IO.Path.Combine(root, "Assets", "Resources", "Art", "Site", site + "_" + photo + ".jpg")), "Sarı Site fotoğrafı yok: " + site + "_" + photo);

            g = CraftGame(78);
            Check(g.SiteUnlocked(CraftSite.Atolye) && g.SiteUnlocked(CraftSite.Fabrika), "Dükkânla yer açılabilir");
            long money = g.State.money, invested = g.State.today.invested;
            Check(g.OpenSite(CraftSite.Atolye).Ok && g.OpenSite(CraftSite.Fabrika).Ok, "Atölye ve fabrika kuruldu");
            Check(g.State.money == money - Crafting.OpenCosts.Sum() && g.State.today.invested == invested + Crafting.OpenCosts.Sum(), "Kurulum yatırım sayılır");
            Check(!g.OpenSite(CraftSite.Atolye).Ok, "İki kez kurulmaz");
            Check(g.SiteCapacity(CraftSite.Fabrika) == 3, "Fabrika başta 3");
            Check(g.BuyCraftUpgrade(CraftSite.Fabrika, Crafting.UpBant).Ok && g.SiteCapacity(CraftSite.Fabrika) == 5, "Bant geliştirmesi");
            var parts = SampleParts();
            var pricey = WatchParts.Donors.Select(Catalog.Get).Where(Crafting.CanBuy).OrderByDescending(m => m.BasePrice).First();
            long before = g.PartPrice(pricey, PartKind.Kasa);
            Check(g.BuyCraftUpgrade(CraftSite.Fabrika, Crafting.UpToplu).Ok && g.PartPrice(pricey, PartKind.Kasa) < before, "Toplu alım parçayı ucuzlatır");
            int value = g.ValuePercentAt(CraftSite.Atolye);
            Check(g.BuyCraftUpgrade(CraftSite.Atolye, Crafting.UpUsta).Ok && g.ValuePercentAt(CraftSite.Atolye) > value, "Usta değeri artırır");
            for (int i = 0; i < 10; i++) g.BuyCraftUpgrade(CraftSite.Atolye, Crafting.UpSokum);
            Check(g.Site(CraftSite.Atolye).Level(Crafting.UpSokum) == Crafting.AtolyeUpgrades[Crafting.UpSokum].MaxLevel, "Geliştirme üst sınırda durur");

            // Logo
            Check(g.SetCraftBrand("zaman").Ok && g.CraftBrand == "ZAMAN", "Logo değişti");
            Check(!g.SetCraftBrand("  ").Ok && g.CraftBrand == "ZAMAN", "Boş logo olmaz");

            // İş emri: parasal kayıt
            g.StartDay();
            while (g.Phase == DayPhase.Open && g.Current != null && g.Current.IsOpen) g.Reject();
            // (DebugAddMoney rapora yazılmaz: kasa ile rapor arasındaki fark sabit kalmalı)
            long offset = g.State.money - ReportBalance(g.State.today);
            var q = g.Quote(CraftSite.Atolye, parts, 2);
            Check(q.Ok && q.FromStock.Sum() == 0 && q.ToBuy.All(n => n == 2) && q.Labor == 2 * Crafting.LaborCosts[0], "Teklif: hepsi sipariş");
            money = g.State.money;
            var order = g.OrderCraft(CraftSite.Atolye, parts, 2);
            Check(order.Ok, "İş emri: " + order.Message);
            Check(g.State.money == money - q.Cash && g.State.today.craftCost == q.Cash, "İş emri kasadan düştü");
            Check(g.State.money - ReportBalance(g.State.today) == offset, "Rapor iş emrinden sonra tutar");
            Check(g.State.designs.Count == 1 && g.State.designs[0].name == "Bağdat No.1", "Tasarım kaydedildi");
            Check(g.Site(CraftSite.Atolye).Queued == 2, "İki saat sırada");
            Check(!g.OrderCraft(CraftSite.Atolye, parts, Crafting.QueueCapacity[0]).Ok, "Sıra sınırı");
            Check(g.OrderCraft(CraftSite.Fabrika, parts, 7).Ok && g.State.designs.Count == 1, "Aynı tasarım tekrar kaydedilmez");

            // İptal: parçalar kutuya, işçilik geri
            Check(g.OrderCraft(CraftSite.Atolye, parts, 1).Ok, "Üçüncü saat");
            money = g.State.money;
            var cancel = g.CancelCraftOrder(CraftSite.Atolye, 1);
            Check(cancel.Ok && g.State.money == money + Crafting.LaborCosts[0], "İptalde işçilik döner");
            Check(Enumerable.Range(0, Crafting.PartCount).All(i => g.PartsInStock((PartKind)i, parts[i]) >= 1), "İptalde parçalar kutuya döner");
            Check(g.State.money - ReportBalance(g.State.today) == offset, "Rapor iptalden sonra tutar");
            var q2 = g.Quote(CraftSite.Atolye, parts, 1);
            Check(q2.Ok && q2.ToBuy.Sum() == 0 && q2.PartsCost == 0 && q2.StockCost > 0, "Kutudaki parça önce kullanılır");

            // Gece üretimi
            while (g.Phase == DayPhase.Open) { if (g.Current != null && g.Current.IsOpen) g.Reject(); else if (g.Current == null) g.CloseDay(); else g.NextCustomer(); }
            Check(g.State.money - ReportBalance(g.State.today) == offset, "Gün sonu raporu tutar");
            var atolye = g.Site(CraftSite.Atolye);
            var fabrika = g.Site(CraftSite.Fabrika);
            Check(atolye.output.Count == 1 && atolye.madeLastNight == 1 && atolye.Queued == 1, "Atölye bir gecede 1 saat yapar");
            Check(fabrika.output.Count == 5 && fabrika.Queued == 2, "Fabrika bantla 5 saat yapar");
            Check(g.State.today.crafted == 6, "Raporda yapılan saat");
            var made = atolye.output[0];
            Check(Crafting.IsCustom(made.Model) && made.Model.Brand == "ZAMAN" && made.Condition == WatchCondition.Sifir && made.box && made.papers,
                "Yapılan saat sıfır, tam takım, logolu");
            Check(made.purchasePrice == q.UnitCost && made.listPrice > 0, "Maliyet saate yazılır");
            Check(g.State.designs[0].made == 6, "Tasarımın yapılan sayısı");

            // Kayıt
            g = Reload(g);
            Check(g.Site(CraftSite.Atolye).open && g.Site(CraftSite.Fabrika).Level(Crafting.UpBant) == 1 && g.Site(CraftSite.Atolye).output.Count == 1
                  && g.Site(CraftSite.Fabrika).Queued == 2 && g.CraftBrand == "ZAMAN" && g.State.designs.Count == 1, "Atölye kayıtta kalır");
            Check(g.Site(CraftSite.Atolye).output[0].Model != null, "Kendi saat kayıttan yüklenir");

            // Teslim alma ve dağıtma
            Check(g.AdvanceToNextDay().Ok, "Sonraki gün");
            g.StartDay();
            while (g.Phase == DayPhase.Open && g.Current != null && g.Current.IsOpen) g.Reject();
            g.State.inventory.Clear();
            int id = g.Site(CraftSite.Atolye).output[0].id;
            Check(g.TakeCrafted(CraftSite.Atolye, id).Ok && g.FindWatch(id) != null && g.Site(CraftSite.Atolye).output.Count == 0, "Saat vitrine geldi");
            Check(!g.TakeCrafted(CraftSite.Atolye, id).Ok, "İki kez alınmaz");
            int waiting = g.Site(CraftSite.Fabrika).output.Count;
            Check(g.DistributeCrafted(CraftSite.Fabrika).Ok && g.Site(CraftSite.Fabrika).output.Count == 0 && g.State.inventory.Count == 1 + waiting, "Hepsini dağıt");
            Check(!g.DistributeCrafted(CraftSite.Fabrika).Ok, "Boş depo");

            // Depo dolunca üretim durur
            var full = CraftGame(79);
            full.OpenSite(CraftSite.Fabrika);
            for (int i = 0; i < 12; i++)
                full.Site(CraftSite.Fabrika).output.Add(new WatchItem { id = full.State.nextWatchId++, modelId = parts[0], condition = 4 });
            for (int i = 0; i < Crafting.OutputCapacity[1] - 12; i++)
                full.Site(CraftSite.Fabrika).output.Add(new WatchItem { id = full.State.nextWatchId++, modelId = parts[1], condition = 4 });
            Check(full.OrderCraft(CraftSite.Fabrika, parts, 3).Ok, "İş emri");
            full.StartDay();
            while (full.Phase == DayPhase.Open) { if (full.Current != null && full.Current.IsOpen) full.Reject(); else if (full.Current == null) full.CloseDay(); else full.NextCustomer(); }
            Check(full.Site(CraftSite.Fabrika).madeLastNight == 0 && full.Site(CraftSite.Fabrika).Queued == 3, "Depo doluyken üretim bekler");
        }

        /// <summary>Elle toplama: saat hemen biter, iyi iş değer katar, günde bir; o gece usta ayrıca yapmaz.</summary>
        private static void TestCraftByHand()
        {
            var g = CraftGame(81);
            var parts = SampleParts();
            Check(!g.CanAssemble(parts).Ok, "Atölye yokken toplanmaz");
            g.OpenSite(CraftSite.Atolye);
            g.State.phase = (int)DayPhase.Morning;
            var site = g.Site(CraftSite.Atolye);
            var q = g.Quote(CraftSite.Atolye, parts, 1, true);
            long money = g.State.money;
            var r = g.AssembleCraft(parts, 0.95);
            Check(r.Ok && site.output.Count == 1, "Elle toplanan saat hemen depoda: " + r.Message);
            Check(g.State.money == money - q.Cash, "Bedeli ödendi");
            var made = Crafting.Parse(site.output[0].modelId);
            Check(made != null && made.ValuePercent == g.ValuePercentAt(CraftSite.Atolye, parts) + 6, "İyi işçilik +6 puan");
            Check(!g.AssembleCraft(parts, 1.0).Ok && site.output.Count == 1, "Günde bir saat toplanır");
            Check(g.OrderCraft(CraftSite.Atolye, parts, 1).Ok, "Ustaya da iş verilebilir");
            var run = typeof(ShopGame).GetMethod("RunCraftSites", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            run.Invoke(g, null);
            Check(site.output.Count == 1 && site.Queued == 1, "Elle toplanan günün gecesi usta saat yapmaz");
            g.State.day++;
            run.Invoke(g, null);
            Check(site.output.Count == 2 && site.Queued == 0, "Ertesi gece usta işini yapar");
            g.State.day++;
            Check(g.AssembleCraft(parts, 0.1).Ok && Crafting.Parse(site.output[2].modelId).ValuePercent == g.ValuePercentAt(CraftSite.Atolye, parts), "Kötü iş değer katmaz");

            // Fabrikada iyi numune bütün partiye yansır ve kayıtta kalır
            site.queue.Add(new CraftOrder { parts = parts, count = 2, brand = "BEN", name = "Bir", bonus = 99 });
            g.State.Normalize();
            Check(g.Site(CraftSite.Atolye).queue[0].bonus == 6, "Kayıttaki bozuk işçilik puanı düzelir");
        }

        /// <summary>Uyum puanı: kopya cezalı, yakışan parçalar yıldız ve değer kazandırır; aynı parçalar hep aynı notu alır. Ad verilebilir.</summary>
        private static void TestCraftHarmony()
        {
            Check(Harmony.Of(0xC0C6CC) == Tint.Celik && Harmony.Of(0x202124) == Tint.Siyah && Harmony.Of(0xF6F4EC) == Tint.Beyaz && Harmony.Of(0xE0B040) == Tint.Altin &&
                  Harmony.Of(0x6B4226) == Tint.Kahve && Harmony.Of(0xC02020) == Tint.Kirmizi && Harmony.Of(0x2F7D3F) == Tint.Yesil && Harmony.Of(0x1F4FA0) == Tint.Mavi &&
                  Harmony.Of(0x7A3FC0) == Tint.Mor && Harmony.Of(0xDFA090) == Tint.Gul, "Renk aileleri");
            var donors = WatchParts.Donors.ToList();
            var r = new Random(7);
            var stars = new int[6];
            for (int i = 0; i < 4000; i++)
            {
                var p = Enumerable.Range(0, Crafting.PartCount).Select(_ => donors[r.Next(donors.Count)]).ToArray();
                var n = Harmony.Rate(p);
                stars[n.Stars]++;
                if (n.Score < 0 || n.Score > 100 || n.Bonus < 0 || n.Bonus > Harmony.MaxBonus || string.IsNullOrEmpty(n.Comment)) Check(false, "Bozuk not: " + n.Score + " " + n.Comment);
                if (n.Comment.Length > 60) Check(false, "Ustanın sözü balona sığmaz: " + n.Comment);
            }
            Check(stars[1] > 200 && stars[2] > 200 && stars[3] > 200 && stars[4] > 80 && stars[5] > 4 && stars[5] < 400, "Yıldızlar dağılıyor: " + string.Join(" ", stars));
            foreach (string id in donors)
            {
                var n = Harmony.Rate(Enumerable.Repeat(id, Crafting.PartCount).ToArray());
                if (n.Stars > 1 || n.Bonus > 0) Check(false, id + ": kopya saat yıldız almamalı");
            }
            Check(Harmony.Rate(null) == null && Harmony.Rate(new[] { "yok", "a", "b", "c", "d" }) == null, "Geçersiz parça not almaz");

            var g = CraftGame(84);
            g.OpenSite(CraftSite.Atolye);
            g.State.phase = (int)DayPhase.Morning;
            var parts = SampleParts();
            int bonus = Harmony.Rate(parts).Bonus;
            Check(g.PreviewModel(CraftSite.Atolye, parts).BasePrice > 0 && Crafting.Parse(g.PreviewModel(CraftSite.Atolye, parts).Id).ValuePercent == g.ValuePercentAt(CraftSite.Atolye) + bonus, "Uyum değere eklendi");
            Check(g.AssembleCraft(parts, 0.5, "Boğaz|Mavisi").Ok && g.State.designs[0].name == "BoğazMavisi", "Verilen ad temizlenip yazıldı: " + g.State.designs[0].name);
            Check(g.OrderCraft(CraftSite.Atolye, parts, 1, false, 0, "  ").Ok && g.State.designs[0].name == "BoğazMavisi", "Boş ad eskisini silmez");
            Check(g.PreviewModel(CraftSite.Atolye, parts).Name == "BoğazMavisi", "Tasarım adıyla açılır");
        }

        /// <summary>Söküm makinesi: bir kez alınır, günde beş saat söker, taklidi geri verir.</summary>
        private static void TestCraftMachine()
        {
            var g = CraftGame(82);
            Check(!g.BuyDismantler().Ok, "Atölye yokken makine alınmaz");
            g.OpenSite(CraftSite.Atolye);
            g.State.phase = (int)DayPhase.Morning;
            g.State.inventory.Clear();
            var donor = Catalog.Get(SampleParts()[2]);
            var first = AddModelWatch(g, donor, WatchCondition.Sifir);
            Check(!g.RunDismantler(new[] { first.id }, null).Ok, "Makine yokken çalışmaz");
            g.State.money = Crafting.MachineCost + 5_000;
            Check(g.BuyDismantler().Ok && g.State.money == 5_000 && g.HasDismantler, "Makine alındı");
            Check(!g.BuyDismantler().Ok, "İkinci makine yok");
            var fake = AddModelWatch(g, donor, WatchCondition.Sifir);
            fake.fake = true;
            var results = new List<ShopGame.MachineResult>();
            var r = g.RunDismantler(new[] { first.id, fake.id }, results);
            Check(r.Ok && results.Count == 2 && results[0].Kept.Count == Crafting.PartCount && results[1].Fake, "Biri söküldü, taklit anlaşıldı: " + r.Message);
            Check(g.FindWatch(first.id) == null && g.FindWatch(fake.id) != null && fake.fakeKnown, "Taklit geri geldi");
            Check(g.DismantlerLeft == Crafting.MachinePerDay - 1, "Taklit haktan düşmez");
            var many = Enumerable.Range(0, 5).Select(i => AddModelWatch(g, donor, WatchCondition.Iyi).id).ToArray();
            Check(!g.RunDismantler(many, null).Ok && many.All(id => g.FindWatch(id) != null), "Günlük hakkı aşan seçim hiç sökülmez");
            Check(g.RunDismantler(many.Take(4).ToArray(), null).Ok && g.DismantlerLeft == 0, "Hak doldu");
            g.State.day++;
            Check(g.DismantlerLeft == Crafting.MachinePerDay, "Ertesi gün yine çalışır");

            // Özenli elle söküm daha az kırar
            int Kept(double score)
            {
                var h = CraftGame(83);
                h.OpenSite(CraftSite.Atolye);
                h.State.phase = (int)DayPhase.Morning;
                h.State.inventory.Clear();
                int before = h.State.parts.Sum(p => p.count);
                for (int i = 0; i < 60; i++) h.Dismantle(AddModelWatch(h, donor, WatchCondition.Hasarli).id, score);
                return h.State.parts.Sum(p => p.count) - before;
            }
            int good = Kept(1.0), plain = Kept(-1.0);
            Check(good > plain + 15, "Özenli söküm: " + good + " parça, ustasız: " + plain);
        }

        /// <summary>Bozuk saatin arızası: pilli ile mekanik ayrı, dört çeşidi de çıkar, aynı saatte değişmez.</summary>
        private static void TestFaults()
        {
            var seen = new Dictionary<FaultKind, int>();
            foreach (var m in Catalog.Models)
                for (int i = 0; i < 12; i++)
                {
                    var w = new WatchItem { id = i * 31 + 7, modelId = m.Id, serial = "S" + (i * 7919 + 13) };
                    var f = Faults.Of(w);
                    seen[f] = seen.TryGetValue(f, out int n) ? n + 1 : 1;
                    bool quartz = f == FaultKind.Pil || f == FaultKind.Devre;
                    if (quartz != Faults.IsQuartz(m)) Check(false, m.Id + ": arızası makinesine uymuyor");
                    if (Faults.Of(w) != f || Faults.Name(f).Length == 0) Check(false, m.Id + ": arıza değişti");
                }
            Check(seen.Count == 4 && seen.Values.All(n => n > 60), "Dört arıza da çıkıyor: " + string.Join(", ", seen.Select(x => x.Key + " " + x.Value)));
        }

        private static void TestCraftDismantle()
        {
            var g = CraftGame(80);
            g.State.inventory.Clear();
            var donor = Catalog.Get(SampleParts()[2]);
            var w = AddModelWatch(g, donor, WatchCondition.Sifir);
            w.purchasePrice = 1000;
            Check(!g.CanDismantle(w).Ok, "Atölye yokken sökülmez");
            g.OpenSite(CraftSite.Atolye);
            var r = g.Dismantle(w.id);
            Check(r.Ok && g.FindWatch(w.id) == null, "Söküldü: " + r.Message);
            Check(Enumerable.Range(0, Crafting.PartCount).All(i => g.PartsInStock((PartKind)i, donor.Id) == 1), "Sıfır saatin bütün parçaları sağlam");
            Check(g.State.parts.Sum(p => p.cost) == 1000, "Maliyet parçalara dağıtıldı");

            var worn = AddModelWatch(g, donor, WatchCondition.Iyi);
            worn.defects = (int)WatchDefect.KayisEski;
            Check(g.Dismantle(worn.id).Ok && g.PartsInStock(PartKind.Kayis, donor.Id) == 1, "Eski kayış kopar");

            var fake = AddModelWatch(g, donor, WatchCondition.Sifir);
            fake.fake = true;
            var rf = g.Dismantle(fake.id);
            Check(!rf.Ok && fake.fakeKnown && g.FindWatch(fake.id) != null, "Taklit söküm sırasında anlaşılır");
            Check(!g.CanDismantle(fake).Ok, "Bilinen taklit sökülmez");

            // Bir sürü kötü saat: kimi parçalar kırılır ama hepsi değil
            int kept = 0, total = 0;
            for (int i = 0; i < 40; i++)
            {
                var bad = AddModelWatch(g, donor, WatchCondition.Hasarli);
                int before = g.State.parts.Sum(p => p.count);
                Check(g.Dismantle(bad.id).Ok, "Kötü saat söküldü");
                kept += g.State.parts.Sum(p => p.count) - before;
                total += Crafting.PartCount;
            }
            Check(kept > total / 4 && kept < total, "Kötü saatte bazı parçalar kırılır: " + kept + "/" + total);

            var mine = AddModelWatch(g, Catalog.Get(Crafting.BuildId(SampleParts(), 80, "BEN", "Bir")), WatchCondition.Sifir);
            Check(!g.CanDismantle(mine).Ok, "Kendi saatin sökülmez");

            // Lüks parça: sadece kutudan
            var lux = WatchParts.Donors.Select(Catalog.Get).FirstOrDefault(x => x.Tier == WatchTier.Luks);
            if (lux != null)
            {
                var parts = SampleParts();
                parts[(int)PartKind.Bezel] = lux.Id;
                var q = g.Quote(CraftSite.Atolye, parts, 1);
                Check(!q.Ok && q.Problem.Contains("lüks"), "Lüks bezel satın alınmaz");
                var lw = AddModelWatch(g, lux, WatchCondition.Sifir);
                Check(g.Dismantle(lw.id).Ok && g.Quote(CraftSite.Atolye, parts, 1).Ok, "Sökülen lüks bezel kullanılır");
                var made = g.PreviewModel(CraftSite.Atolye, parts);
                Check(made != null && made.BasePrice > g.PreviewModel(CraftSite.Atolye, SampleParts()).BasePrice, "Lüks parça değeri artırır");
            }
        }

        /// <summary>Parça yalnızca bayi kataloğunda açık saatten alınır; mor (Premium) ve üstü saat yalnızca fabrikada yapılır.</summary>
        private static void TestCraftRules()
        {
            var g = CraftGame(82);
            g.State.soldModels.Clear();
            g.OpenSite(CraftSite.Atolye);
            g.OpenSite(CraftSite.Fabrika);
            var parts = SampleParts();
            var donor = Catalog.Get(parts[0]);
            Check(!g.CanBuyPart(donor) && g.PartBuyProblem(donor).Contains("bayi"), "Bayide kapalı saatin parçası alınmaz");
            var q = g.Quote(CraftSite.Atolye, parts, 1);
            Check(!q.Ok && q.Problem.Contains("bayi"), "Kapalı parçayla iş verilmez: " + q.Problem);
            foreach (var id in parts.Distinct()) g.State.soldModels.Add(id);
            Check(g.CanBuyPart(donor) && g.Quote(CraftSite.Atolye, parts, 1).Ok, "Bir kez satılan saatin parçası alınır");

            var plain = WatchParts.Donors.Select(Catalog.Get).FirstOrDefault(m => !m.IsBranded && Crafting.CanBuy(m));
            if (plain != null)
            {
                g.State.soldModels.Add(plain.Id);
                Check(!g.CanBuyPart(plain) && g.PartBuyProblem(plain).Contains("markasız"), "Markasız saatin parçası bayide yok");
            }
            var lux = WatchParts.Donors.Select(Catalog.Get).FirstOrDefault(m => m.Tier == WatchTier.Luks);
            if (lux != null)
            {
                g.State.soldModels.Add(lux.Id);
                Check(!g.CanBuyPart(lux), "Lüks parça açık olsa da satılmaz");
            }

            // Kapalı saatin parçası sökerek çıkar
            var closed = WatchParts.Donors.Select(Catalog.Get).First(m => Crafting.CanBuy(m) && Dealer.Sells(m) && !g.HasSold(m.Id) && m.Tier <= WatchTier.OrtaSegment);
            g.State.inventory.Clear();
            var w = AddModelWatch(g, closed, WatchCondition.Sifir);
            Check(g.Dismantle(w.id).Ok, "Kapalı saat söküldü");
            var mixed = (string[])parts.Clone();
            mixed[(int)PartKind.Kadran] = closed.Id;
            Check(g.Quote(CraftSite.Atolye, mixed, 1).Ok && !g.Quote(CraftSite.Fabrika, mixed, 2).Ok, "Kutudaki parça kadar yapılır");

            // Mor (Premium) saat: atölyede değil, fabrikada
            Check(Crafting.CanMakeAt(CraftSite.Atolye, WatchTier.OrtaSegment) && !Crafting.CanMakeAt(CraftSite.Atolye, WatchTier.Premium)
                  && !Crafting.CanMakeAt(CraftSite.Atolye, WatchTier.Luks) && Crafting.CanMakeAt(CraftSite.Fabrika, WatchTier.Premium)
                  && Crafting.CanMakeAt(CraftSite.Fabrika, WatchTier.Luks), "Sınıf kuralı");
            var premium = WatchParts.Donors.Select(Catalog.Get).Where(m => m.Tier == WatchTier.Premium && Dealer.Sells(m)).ToList();
            Check(premium.Count > 0, "Premium bağışçı var");
            if (premium.Count > 0)
            {
                var pp = Enumerable.Range(0, Crafting.PartCount).Select(i => premium[i % premium.Count].Id).ToArray();
                foreach (var id in pp) g.State.soldModels.Add(id);
                Check(g.PreviewModel(CraftSite.Fabrika, pp).Tier == WatchTier.Premium, "Premium parçalardan mor saat");
                var qa = g.Quote(CraftSite.Atolye, pp, 1);
                Check(!qa.Ok && qa.Problem.Contains("fabrika"), "Mor saat atölyede yapılmaz: " + qa.Problem);
                Check(!g.OrderCraft(CraftSite.Atolye, pp, 1).Ok, "Atölyeye mor saat işi verilmez");
                Check(g.OrderCraft(CraftSite.Fabrika, pp, 1).Ok, "Fabrikada mor saat yapılır");
            }
        }

        private static void TestCraftFameAndNormalize()
        {
            var g = CraftGame(81);
            g.OpenSite(CraftSite.Atolye);
            var w = AddModelWatch(g, Catalog.Get(Crafting.BuildId(SampleParts(), 80, "BEN", "Bir")), WatchCondition.Sifir);
            var note = typeof(ShopGame).GetMethod("RecordSold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            int fame = g.CraftFame;
            note.Invoke(g, new object[] { w });
            Check(g.State.craftSold == 1 && g.CraftFame == fame + 1, "Satış ün getirir");
            Check(!g.State.soldModels.Contains(w.modelId), "Kendi saat satış defterine girmez");
            Check(Achievements.Newly(g.State).Any(a => a.Id == "kendi_saatim"), "İlk kendi saatini satınca rozet");
            g.State.craftFame = 500;
            Check(Achievements.Newly(g.State).Any(a => a.Id == "marka"), "Marka rozeti");

            // Bozuk kayıt temizlenir
            var s = g.State;
            s.craftSites.Add(null);
            s.craftSites[0].upgrades = new[] { 99, -3 };
            s.craftSites[1].open = false;
            s.craftSites[1].upgrades = new[] { 2, 2, 2 };
            s.craftSites[0].queue.Add(new CraftOrder { parts = new[] { "yok", "x", "y", "z", "t" }, count = 1 });
            s.craftSites[0].queue.Add(null);
            s.craftSites[0].output.Add(new WatchItem { id = 99_999, modelId = "oz|bozuk" });
            s.parts.Add(new PartStock { kind = 9, modelId = SampleParts()[0], count = 1 });
            s.parts.Add(new PartStock { kind = 0, modelId = "yok", count = 1 });
            s.parts.Add(new PartStock { kind = 0, modelId = SampleParts()[0], count = 2, cost = 10 });
            s.parts.Add(new PartStock { kind = 0, modelId = SampleParts()[0], count = 1, cost = -5 });
            for (int i = 0; i < 20; i++) s.designs.Add(new CraftDesign { name = "", parts = SampleParts() });
            s.designs.Add(new CraftDesign { name = "x", parts = new[] { "a" } });
            s.craftBrand = " | ";
            s.nextDesignNo = -1;
            s.Normalize();
            Check(s.craftSites.Count == 2 && s.craftSites.All(x => x != null), "İki yer");
            Check(s.craftSites[0].Level(0) == Crafting.AtolyeUpgrades[0].MaxLevel && s.craftSites[0].Level(1) == 0, "Seviye sınırlanır");
            Check(s.craftSites[1].upgrades.All(x => x == 0), "Kurulmamış yerin geliştirmesi olmaz");
            Check(s.craftSites[0].queue.Count == 0 && s.craftSites[0].output.Count == 0, "Bozuk iş ve saat atılır");
            Check(s.parts.Count == 1 && s.parts[0].count == 3 && s.parts[0].cost == 10, "Parçalar birleşir");
            Check(s.designs.Count == Crafting.MaxDesigns && s.designs.All(d => d.name.Length > 0), "Tasarımlar kırpılır");
            Check(s.craftBrand == null && s.nextDesignNo == 1, "Logo ve sayaç düzelir");

            // Eski kayıtta atölye yok: boş gelir
            var old = new GameState();
            old.craftSites = null;
            old.parts = null;
            old.designs = null;
            old.Normalize();
            Check(old.craftSites.Count == 2 && !old.craftSites[0].open && old.parts.Count == 0 && old.designs.Count == 0, "Eski kayıt");
        }
    }
}
