using System;
using System.Collections.Generic;
using System.Text;

namespace SaatOyunu.Core
{
    /// <summary>Bir iş emrinin maliyet dökümü (sipariş vermeden önce gösterilir).</summary>
    public sealed class CraftQuote
    {
        public int Count;
        public long PartsCost;        // eksik parçaların sipariş bedeli
        public long Labor;            // işçilik
        public long StockCost;        // kutudan kullanılan parçaların maliyeti (kasadan çıkmaz)
        public readonly int[] FromStock = new int[Crafting.PartCount];
        public readonly int[] ToBuy = new int[Crafting.PartCount];
        public string Problem;        // sipariş verilemiyorsa neden (yoksa null)

        public long Cash => PartsCost + Labor;
        public long UnitCost => Count > 0 ? (PartsCost + Labor + StockCost) / Count : 0;
        public bool Ok => Problem == null;
    }

    /// <summary>Saat yapımı: atölye (Bağdat Caddesi) ve fabrika (Nişantaşı), parça kutusu, söküm, kendi markan.</summary>
    public sealed partial class ShopGame
    {
        private const int SaltDismantle = 16000;

        public CraftSiteState Site(CraftSite site) => State.craftSites[(int)site];

        /// <summary>Kurulabilir mi (semtte dükkânın var) ya da zaten kurulu mu?</summary>
        public bool SiteUnlocked(CraftSite site) => Site(site).open || Owns(Crafting.SiteDistricts[(int)site]);

        public bool SiteOpen(CraftSite site) => Site(site).open;

        /// <summary>Herhangi bir yer kurulu mu (parça kutusu, söküm ve logo için)?</summary>
        public bool AnySiteOpen => Site(CraftSite.Atolye).open || Site(CraftSite.Fabrika).open;

        public long SiteOpenCost(CraftSite site) => Crafting.OpenCosts[(int)site];

        /// <summary>Kadrana basılan logo: verilmediyse dükkânının adı.</summary>
        public string CraftBrand
        {
            get
            {
                if (!string.IsNullOrEmpty(State.craftBrand)) return State.craftBrand;
                foreach (var shop in State.shops)
                    if (!string.IsNullOrEmpty(shop.name)) return Crafting.CleanBrand(shop.name) ?? ShopNames.Default;
                return ShopNames.Default;
            }
        }

        public int CraftFame => State.craftFame;

        public ActionResult SetCraftBrand(string brand)
        {
            string clean = Crafting.CleanBrand(brand);
            if (clean == null) return ActionResult.Fail("Logo boş olamaz.");
            if (clean == CraftBrand) return ActionResult.Fail("Logo zaten bu.");
            State.craftBrand = clean;
            NotifyChanged();
            return ActionResult.Success("Yeni logon: " + clean + ". Bundan sonra yapılan saatlerin kadranında bu yazacak.");
        }

        // =====================================================================
        //  Kurulum ve geliştirmeler
        // =====================================================================

        public ActionResult CanOpenSite(CraftSite site)
        {
            var s = Site(site);
            if (s.open) return ActionResult.Fail(Crafting.SiteName(site) + " zaten kurulu.");
            if (!Owns(Crafting.SiteDistricts[(int)site])) return ActionResult.Fail(Crafting.SiteName(site) + " için önce " + Crafting.SitePlace(site) + " dükkân açmalısın.");
            if (State.money < SiteOpenCost(site)) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(SiteOpenCost(site)) + ").");
            return ActionResult.Success();
        }

        public ActionResult OpenSite(CraftSite site)
        {
            var check = CanOpenSite(site);
            if (!check.Ok) return check;
            long cost = SiteOpenCost(site);
            State.money -= cost;
            State.today.invested += cost;
            var s = Site(site);
            s.open = true;
            s.openedDay = State.day;
            s.upgrades = new int[Crafting.UpgradesPerSite];
            NotifyChanged();
            return ActionResult.Success(site == CraftSite.Atolye
                ? "Atölye açıldı! Usta tezgâhın hazır: günde bir saat yapabilirsin."
                : "Fabrika açıldı! Bant hattı günde " + SiteCapacity(site) + " saat yapıyor.");
        }

        public int SiteCapacity(CraftSite site) => Crafting.Capacity(site, Site(site).Level(Crafting.UpBant));

        public long CraftUpgradeCost(CraftSite site, int upgrade)
        {
            var def = Crafting.UpgradesOf(site)[upgrade];
            int level = Site(site).Level(upgrade);
            return level < def.MaxLevel ? def.Costs[level] : 0;
        }

        public ActionResult BuyCraftUpgrade(CraftSite site, int upgrade)
        {
            var s = Site(site);
            if (!s.open) return ActionResult.Fail("Önce " + Crafting.SiteName(site).ToLowerInvariant() + " kurulmalı.");
            var defs = Crafting.UpgradesOf(site);
            if (upgrade < 0 || upgrade >= defs.Length) return ActionResult.Fail("Böyle bir geliştirme yok.");
            var def = defs[upgrade];
            int level = s.Level(upgrade);
            if (level >= def.MaxLevel) return ActionResult.Fail(def.Name + " zaten en üst seviyede.");
            long cost = def.Costs[level];
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            State.money -= cost;
            State.today.invested += cost;
            s.upgrades[upgrade] = level + 1;
            NotifyChanged();
            return ActionResult.Success(def.Name + " seviye " + (level + 1) + " oldu!");
        }

        // =====================================================================
        //  Değer ve parça fiyatları
        // =====================================================================

        /// <summary>Fabrikadaki toplu alım indirimi (atölyenin siparişlerine de geçer).</summary>
        public int BulkLevel => SiteOpen(CraftSite.Fabrika) ? Site(CraftSite.Fabrika).Level(Crafting.UpToplu) : 0;

        public long PartPrice(WatchModel donor, PartKind kind) => Crafting.BuyPrice(donor, kind, BulkLevel);

        /// <summary>Parçası sipariş edilebilir mi: bayi kataloğunda açık (bir tanesini satmışsın) ve lüks değil.</summary>
        public bool CanBuyPart(WatchModel donor) => Crafting.CanBuy(donor) && Dealer.Sells(donor) && HasSold(donor.Id);

        /// <summary>Parça neden sipariş edilemiyor (edilebiliyorsa null).</summary>
        public string PartBuyProblem(WatchModel donor)
        {
            if (donor == null) return "Parça bulunamadı.";
            if (CanBuyPart(donor)) return null;
            if (donor.Tier >= WatchTier.Luks) return "lüks parça satılmaz, ancak saat sökerek çıkar";
            if (!Dealer.Sells(donor)) return "markasız saatin parçası satılmaz, ancak saat sökerek çıkar";
            return "bayi dergisinde açık değil (önce bir tanesini sat)";
        }

        public int LogoLevel => SiteOpen(CraftSite.Atolye) ? Site(CraftSite.Atolye).Level(Crafting.UpLogo) : 0;

        /// <summary>Bugün bu yerde yapılan saatin değeri (parçaların sıfır fiyatının yüzdesi).</summary>
        public int ValuePercentAt(CraftSite site)
        {
            int quality = Crafting.QualityPercent(site, Site(site).Level(site == CraftSite.Fabrika ? Crafting.UpKalite : Crafting.UpUsta));
            return Crafting.ValuePercent(State.craftFame, quality, LogoLevel);
        }

        /// <summary>Bu tasarım burada yapılırsa: parçaları birbirine yakışıyorsa (Harmony) biraz daha değerli olur.</summary>
        public int ValuePercentAt(CraftSite site, string[] parts) => ValuePercentAt(site) + (Harmony.Rate(parts)?.Bonus ?? 0);

        /// <summary>Tasarımın bu yerde yapılırsa nasıl bir saat olacağı (önizleme; adı verilmezse sıradaki tasarım adı).</summary>
        public WatchModel PreviewModel(CraftSite site, string[] parts, string name = null)
        {
            if (!Crafting.ValidParts(parts)) return null;
            return Catalog.Get(Crafting.BuildId(parts, ValuePercentAt(site, parts), CraftBrand, name ?? NextDesignName(site, parts)));
        }

        /// <summary>Aynı parçalarla kaydedilmiş tasarım (yoksa null).</summary>
        public CraftDesign FindDesign(string[] parts)
        {
            if (parts == null) return null;
            return State.designs.Find(d => SameParts(d.parts, parts));
        }

        private static bool SameParts(string[] a, string[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private string NextDesignName(CraftSite site, string[] parts)
        {
            var d = FindDesign(parts);
            return d != null ? d.name : Crafting.DesignName(site, State.nextDesignNo);
        }

        // =====================================================================
        //  Parça kutusu
        // =====================================================================

        public int PartsInStock(PartKind kind, string modelId)
        {
            var p = State.parts.Find(x => x.kind == (int)kind && x.modelId == modelId);
            return p != null ? p.count : 0;
        }

        public int TotalParts
        {
            get
            {
                int n = 0;
                foreach (var p in State.parts) n += p.count;
                return n;
            }
        }

        private void AddPart(PartKind kind, string modelId, int count, long cost)
        {
            if (count <= 0) return;
            var p = State.parts.Find(x => x.kind == (int)kind && x.modelId == modelId);
            if (p == null) State.parts.Add(new PartStock { kind = (int)kind, modelId = modelId, count = count, cost = cost });
            else
            {
                p.count += count;
                p.cost += cost;
            }
        }

        /// <summary>Kutudan parça alır; alınanların maliyetini döndürür.</summary>
        private long TakePart(PartKind kind, string modelId, int count)
        {
            var p = State.parts.Find(x => x.kind == (int)kind && x.modelId == modelId);
            if (p == null || count <= 0) return 0;
            count = Math.Min(count, p.count);
            long cost = p.count == count ? p.cost : p.cost * count / p.count;
            p.count -= count;
            p.cost -= cost;
            if (p.count <= 0) State.parts.Remove(p);
            return cost;
        }

        // =====================================================================
        //  Söküm: vitrindeki bir saati parçalarına ayır
        // =====================================================================

        public ActionResult CanDismantle(WatchItem w)
        {
            if (!SiteOpen(CraftSite.Atolye)) return ActionResult.Fail("Saat sökmek için atölye gerekir.");
            if (w == null || !State.inventory.Contains(w)) return ActionResult.Fail("Bu saat tezgâhta değil.");
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken saat sökemezsin.");
            if (Crafting.IsCustom(w.Model)) return ActionResult.Fail("Kendi yaptığın saati sökmeye kıyamazsın.");
            if (!Crafting.CanDonate(w.Model)) return ActionResult.Fail("Bu saat söküme uygun değil (dijital, kare ya da özel kasalı).");
            if (w.KnownFake) return ActionResult.Fail("Taklidin parçaları işe yaramaz.");
            return ActionResult.Success();
        }

        /// <summary>
        /// Saati söker: kasası, bezeli, kadranı, akrep-yelkovanı ve kayışı parça kutusuna girer. Yıpranmış saatte bazı
        /// parçalar kırılabilir. Taklitse sökmeye başlarken anlaşılır, saat bozulmadan geri konur.
        /// </summary>
        public ActionResult Dismantle(int watchId, double score = -1.0)
        {
            var kept = new List<PartKind>();
            return Dismantle(watchId, Crafting.CareFactor(score), kept);
        }

        private ActionResult Dismantle(int watchId, double care, List<PartKind> kept)
        {
            var w = FindWatch(watchId);
            var check = CanDismantle(w);
            if (!check.Ok) return check;
            if (w.fake)
            {
                RevealFake(w);
                NotifyChanged();
                return ActionResult.Fail("Arka kapağı açınca anladın: bu saat taklit! Parçaları işe yaramaz, saati geri koydun.");
            }

            var rng = Rng.For(State.seed, State.day, SaltDismantle + w.id);
            int tool = Site(CraftSite.Atolye).Level(Crafting.UpSokum);
            var broken = new List<string>();
            double keptShare = 0;
            for (int i = 0; i < Crafting.PartCount; i++)
            {
                var kind = (PartKind)i;
                double p = Crafting.BreakChance(w.Condition, w.defects, kind, tool);
                bool breaks = rng.Chance(p >= 1.0 ? 1.0 : p * care);
                if (breaks) broken.Add(Crafting.PartName(kind).ToLowerInvariant());
                else
                {
                    kept.Add(kind);
                    keptShare += Crafting.Shares[i];
                }
            }
            // Saatin maliyeti sağlam çıkan parçalara paylaştırılır.
            long cost = Math.Max(0, w.purchasePrice);
            long given = 0;
            for (int k = 0; k < kept.Count; k++)
            {
                long c = k == kept.Count - 1 ? cost - given : (long)(cost * Crafting.Shares[(int)kept[k]] / keptShare);
                given += c;
                AddPart(kept[k], w.modelId, 1, c);
            }
            State.inventory.Remove(w);
            NotifyChanged();

            var sb = new StringBuilder(w.Model.FullName + " söküldü: ");
            if (kept.Count == 0) sb.Append("ne yazık ki hiçbir parçası sağlam çıkmadı.");
            else
            {
                var names = new List<string>();
                foreach (var k in kept) names.Add(Crafting.PartName(k).ToLowerInvariant());
                sb.Append(string.Join(", ", names)).Append(" parça kutusuna girdi.");
                if (broken.Count > 0) sb.Append(" Kırılan: ").Append(string.Join(", ", broken)).Append('.');
            }
            return ActionResult.Success(sb.ToString());
        }

        // ---- Söküm makinesi ----

        /// <summary>Makineye atılan bir saatin sonucu (makinenin sahnesi bunu gösterir).</summary>
        public sealed class MachineResult
        {
            public WatchModel Model;
            public bool Fake;
            public List<PartKind> Kept = new List<PartKind>();
        }

        public bool HasDismantler => State.dismantler;

        /// <summary>Makine bugün kaç saat daha söker?</summary>
        public int DismantlerLeft => !State.dismantler ? 0 : State.dismantlerDay == State.day
            ? Math.Max(0, Crafting.MachinePerDay - State.dismantlerUsed) : Crafting.MachinePerDay;

        public ActionResult BuyDismantler()
        {
            if (!SiteOpen(CraftSite.Atolye)) return ActionResult.Fail("Önce atölye kurulmalı.");
            if (State.dismantler) return ActionResult.Fail("Makine zaten atölyede.");
            if (State.money < Crafting.MachineCost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(Crafting.MachineCost) + ").");
            State.money -= Crafting.MachineCost;
            State.today.invested += Crafting.MachineCost;
            State.dismantler = true;
            NotifyChanged();
            return ActionResult.Success(Crafting.MachineName + " atölyeye kuruldu! Günde " + Crafting.MachinePerDay + " saati kendi söker.");
        }

        /// <summary>Seçilen saatleri makine söker. Taklidi anlar ve geri verir (günlük hakkından düşmez).</summary>
        public ActionResult RunDismantler(IList<int> watchIds, List<MachineResult> results)
        {
            if (!State.dismantler) return ActionResult.Fail("Söküm makinen yok.");
            if (watchIds == null || watchIds.Count == 0) return ActionResult.Fail("Makineye atılacak saati seç.");
            int left = DismantlerLeft;
            if (left <= 0) return ActionResult.Fail("Makine bugünlük doldu, yarın yine çalışır.");
            if (watchIds.Count > left) return ActionResult.Fail("Makine bugün en fazla " + left + " saat daha söker.");
            foreach (int id in watchIds)
            {
                var check = CanDismantle(FindWatch(id));
                if (!check.Ok) return check;
            }
            if (State.dismantlerDay != State.day) { State.dismantlerDay = State.day; State.dismantlerUsed = 0; }
            int parts = 0, done = 0, fakes = 0;
            foreach (int id in watchIds)
            {
                var w = FindWatch(id);
                if (w == null) continue; // aynı saat iki kez verildi
                var r = new MachineResult { Model = w.Model, Fake = w.fake };
                Dismantle(id, 1.0, r.Kept);
                if (r.Fake) fakes++;
                else { done++; State.dismantlerUsed++; }
                parts += r.Kept.Count;
                results?.Add(r);
            }
            NotifyChanged();
            string text = done > 0 ? done + " saat söküldü, " + parts + " parça kutuya girdi." : "";
            if (fakes > 0) text += (text.Length > 0 ? " " : "") + fakes + " saat taklit çıktı, makine geri verdi.";
            return ActionResult.Success(text);
        }

        // =====================================================================
        //  İş emri
        // =====================================================================

        public int MaxOrderCount(CraftSite site)
        {
            var s = Site(site);
            return Math.Max(0, Crafting.QueueCapacity[(int)site] - s.Queued);
        }

        /// <summary>Bu tasarımdan count saat yapmanın dökümü: kutudaki parçalar önce kullanılır, eksikler sipariş edilir.</summary>
        public CraftQuote Quote(CraftSite site, string[] parts, int count, bool rush = false)
        {
            var q = new CraftQuote { Count = Math.Max(0, count) };
            var s = Site(site);
            if (!s.open) { q.Problem = Crafting.SiteName(site) + " kurulu değil."; return q; }
            if (!Crafting.ValidParts(parts)) { q.Problem = "Her parça için bir saat seç."; return q; }
            var made = PreviewModel(site, parts);
            if (made != null && !Crafting.CanMakeAt(site, made.Tier))
            {
                q.Problem = Catalog.TierName(made.Tier) + " sınıfı saat atölyede yapılamaz: fabrikada yapılır (Nişantaşı).";
                return q;
            }
            if (count <= 0) { q.Problem = "En az bir saat."; return q; }
            if (!rush && count > MaxOrderCount(site)) // toplu sipariş sıraya bakmaz
            {
                q.Problem = MaxOrderCount(site) == 0 ? "Sıra dolu: önce bekleyen işler bitsin." : "Sıraya en fazla " + MaxOrderCount(site) + " saat daha girer.";
                return q;
            }
            for (int i = 0; i < Crafting.PartCount; i++)
            {
                var kind = (PartKind)i;
                var donor = Catalog.Get(parts[i]);
                int have = PartsInStock(kind, parts[i]);
                q.FromStock[i] = Math.Min(have, count);
                q.ToBuy[i] = count - q.FromStock[i];
                if (q.FromStock[i] > 0)
                {
                    var p = State.parts.Find(x => x.kind == i && x.modelId == parts[i]);
                    q.StockCost += p.count == q.FromStock[i] ? p.cost : p.cost * q.FromStock[i] / p.count;
                }
                if (q.ToBuy[i] > 0)
                {
                    if (!CanBuyPart(donor))
                    {
                        if (q.Problem == null)
                            q.Problem = donor.FullName + " " + Crafting.PartName(kind).ToLowerInvariant() + " sipariş edilemez: " + PartBuyProblem(donor) +
                                        (q.FromStock[i] > 0 ? ". Kutuda sadece " + q.FromStock[i] + " tane var." : ".");
                        continue;
                    }
                    q.PartsCost += PartPrice(donor, kind) * q.ToBuy[i];
                }
            }
            q.Labor = Crafting.LaborCosts[(int)site] * count;
            if (q.Problem == null && State.money < q.Cash) q.Problem = "Yeterli paran yok (" + Money.Format(q.Cash) + ").";
            return q;
        }

        /// <summary>İş emri ver: parçalar kutudan alınır / sipariş edilir, işçilik peşin ödenir. Saatler her gece yapılır.</summary>
        public ActionResult OrderCraft(CraftSite site, string[] parts, int count, bool rush = false, int bonus = 0, string name = null)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Önce içerideki müşteriyle işini bitir.");
            var q = Quote(site, parts, count, rush);
            if (!q.Ok) return ActionResult.Fail(q.Problem);

            var design = PayForCraft(site, parts, q, name);
            var copy = design.parts;
            var s = Site(site);
            s.queue.Insert(rush ? 0 : s.queue.Count, new CraftOrder
            {
                name = design.name, brand = CraftBrand, parts = (string[])copy.Clone(), count = count, unitCost = q.UnitCost, day = State.day,
                bonus = Math.Max(0, Math.Min(6, bonus)),
            });
            NotifyChanged();
            int perDay = SiteCapacity(site);
            int days = (s.Queued + perDay - 1) / perDay;
            return ActionResult.Success(design.name + ": " + count + " saat sıraya girdi. " +
                                        (days <= 1 ? "Bu gece yapılır, yarın sabah hazır." : "Hepsi yaklaşık " + days + " gecede biter."));
        }

        /// <summary>Parçaları kutudan alır, bedeli öder, tasarımı kaydeder (ya da başa alır).</summary>
        private CraftDesign PayForCraft(CraftSite site, string[] parts, CraftQuote q, string name)
        {
            var copy = (string[])parts.Clone();
            for (int i = 0; i < Crafting.PartCount; i++) TakePart((PartKind)i, copy[i], q.FromStock[i]);
            State.money -= q.Cash;
            State.today.spent += q.PartsCost;
            State.today.other -= q.Labor;
            State.today.craftCost += q.Cash;
            var design = FindDesign(copy);
            if (design == null)
            {
                design = new CraftDesign { name = Crafting.DesignName(site, State.nextDesignNo++), parts = copy };
                State.designs.Insert(0, design);
                if (State.designs.Count > Crafting.MaxDesigns) State.designs.RemoveAt(State.designs.Count - 1);
            }
            else
            {
                State.designs.Remove(design);
                State.designs.Insert(0, design);
            }
            if (!string.IsNullOrWhiteSpace(name)) design.name = Crafting.CleanName(name);
            return design;
        }

        /// <summary>Atölyede saati kendi elinle toplayabilir misin? Günde bir; o gece usta ayrıca saat yapmaz.</summary>
        public ActionResult CanAssemble(string[] parts)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Önce içerideki müşteriyle işini bitir.");
            var s = Site(CraftSite.Atolye);
            if (s.open && s.handDay == State.day) return ActionResult.Fail("Bugün bir saat topladın, gözlerin yoruldu. Yarın yine toplarsın.");
            if (s.output.Count >= Crafting.OutputCapacity[(int)CraftSite.Atolye]) return ActionResult.Fail("Depo dolu: önce hazır saatleri vitrine al.");
            var q = Quote(CraftSite.Atolye, parts, 1, true);
            return q.Ok ? ActionResult.Success() : ActionResult.Fail(q.Problem);
        }

        /// <summary>Elle toplanan saat hemen biter ve atölyenin deposuna girer; iyi toplama değerini artırır.</summary>
        public ActionResult AssembleCraft(string[] parts, double score, string name = null)
        {
            var check = CanAssemble(parts);
            if (!check.Ok) return check;
            var q = Quote(CraftSite.Atolye, parts, 1, true);
            var design = PayForCraft(CraftSite.Atolye, parts, q, name);
            var s = Site(CraftSite.Atolye);
            int bonus = Crafting.HandBonus(score);
            var w = MakeCrafted(design.parts, ValuePercentAt(CraftSite.Atolye, design.parts) + bonus, CraftBrand, design.name, q.UnitCost);
            s.output.Add(w);
            s.handDay = State.day;
            s.made++;
            design.made++;
            State.today.crafted++;
            NotifyChanged();
            return ActionResult.Success(design.name + " hazır, değeri " + Money.Format(w.MarketValue) + "." + (bonus > 0 ? " El işçiliğin değerine +%" + bonus + " kattı." : ""));
        }

        /// <summary>Yeni yapılmış saat: sıfır, kutulu, belgeli.</summary>
        private WatchItem MakeCrafted(string[] parts, int valuePercent, string brand, string name, long cost)
        {
            string id = Crafting.BuildId(parts, valuePercent, brand, name);
            var model = Catalog.Get(id);
            if (model == null) return null;
            var w = new WatchItem
            {
                id = State.nextWatchId++,
                modelId = id,
                condition = (int)WatchCondition.Sifir,
                purchasePrice = cost,
                acquiredDay = State.day,
                box = true,
                papers = true,
                serial = Fakes.MakeSerial(model, State.seed ^ (State.nextWatchId * 7919)),
            };
            w.listPrice = DefaultListPrice(w);
            return w;
        }

        /// <summary>Henüz başlanmamış işi iptal eder: parçalar kutuya döner, kalan işçilik geri ödenir.</summary>
        public ActionResult CancelCraftOrder(CraftSite site, int index)
        {
            var s = Site(site);
            if (index < 0 || index >= s.queue.Count) return ActionResult.Fail("İş bulunamadı.");
            var o = s.queue[index];
            int left = o.Left;
            long labor = Crafting.LaborCosts[(int)site] * left;
            long partsCost = Math.Max(0, o.unitCost * left - labor);
            for (int i = 0; i < Crafting.PartCount; i++)
                AddPart((PartKind)i, o.parts[i], left, i == Crafting.PartCount - 1
                    ? partsCost - partsCost / Crafting.PartCount * (Crafting.PartCount - 1)
                    : partsCost / Crafting.PartCount);
            State.money += labor;
            State.today.other += labor;
            State.today.craftCost = Math.Max(0, State.today.craftCost - labor);
            s.queue.RemoveAt(index);
            NotifyChanged();
            return ActionResult.Success(o.name + " iptal edildi: " + left + " takım parça kutuya döndü, işçilik geri ödendi.");
        }

        /// <summary>Gece: her yer kapasitesi kadar saat yapar (depo doluysa bekler).</summary>
        private void RunCraftSites()
        {
            foreach (var s in State.craftSites)
            {
                s.madeLastNight = 0;
                if (!s.open) continue;
                var site = s.Site;
                int capacity = SiteCapacity(site);
                if (site == CraftSite.Atolye && s.handDay == State.day) capacity--; // bugünkü saati sen topladın
                int room = Crafting.OutputCapacity[(int)site] - s.output.Count;
                var bulk = ActiveBulk;
                while (capacity > 0 && s.queue.Count > 0)
                {
                    var o = s.queue[0];
                    // Toplu siparişin saatleri doğrudan koliye konur: depo dolu olsa da yapılır.
                    bool pack = bulk != null && bulk.packed.Count < bulk.count && SameParts(o.parts, bulk.parts);
                    if (!pack && room <= 0) break;
                    var w = MakeCrafted(o.parts, ValuePercentAt(site, o.parts) + o.bonus, o.brand, o.name, o.unitCost);
                    if (w == null)
                    {
                        s.queue.RemoveAt(0);
                        continue;
                    }
                    if (pack) bulk.packed.Add(w); else { s.output.Add(w); room--; }
                    o.done++;
                    s.made++;
                    s.madeLastNight++;
                    State.today.crafted++;
                    capacity--;
                    var design = FindDesign(o.parts);
                    if (design != null) design.made++;
                    if (o.done >= o.count) s.queue.RemoveAt(0);
                }
            }
        }

        // =====================================================================
        //  Teslim alma
        // =====================================================================

        public ActionResult TakeCrafted(CraftSite site, int watchId)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken kurye çağıramazsın.");
            var s = Site(site);
            var w = s.output.Find(x => x.id == watchId);
            if (w == null) return ActionResult.Fail("Bu saat depoda değil.");
            if (State.inventory.Count >= DisplayCapacity)
                return ActionResult.Fail("Tezgâhın dolu (" + State.inventory.Count + "/" + DisplayCapacity + ").");
            s.output.Remove(w);
            State.inventory.Add(w);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " kuryeyle " + ActiveDistrict.Name + " vitrinine geldi.");
        }

        /// <summary>Depodaki saatleri dağıtır: önce bugünkü vitrine, sonra tezgâhtarı olan şubelere (yer kaldıkça).</summary>
        public ActionResult DistributeCrafted(CraftSite site)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken kurye çağıramazsın.");
            var s = Site(site);
            if (s.output.Count == 0) return ActionResult.Fail("Depo boş.");
            int here = 0, away = 0;
            while (s.output.Count > 0 && State.inventory.Count < DisplayCapacity)
            {
                State.inventory.Add(s.output[0]);
                s.output.RemoveAt(0);
                here++;
            }
            for (int i = 0; i < State.shops.Count && s.output.Count > 0; i++)
            {
                if (i == State.activeShop) continue;
                var shop = State.shops[i];
                if (TellerOf(shop) == null) continue;
                var stock = StockOf(shop);
                while (s.output.Count > 0 && stock.Count < CapacityOf(shop))
                {
                    stock.Add(s.output[0]);
                    s.output.RemoveAt(0);
                    away++;
                }
            }
            NotifyChanged();
            if (here + away == 0) return ActionResult.Fail("Vitrinlerde yer yok.");
            string text = here > 0 ? here + " saat buradaki vitrine" : "";
            if (away > 0) text += (text.Length > 0 ? ", " : "") + away + " saat şubelere";
            return ActionResult.Success(text + " gitti." + (s.output.Count > 0 ? " Depoda " + s.output.Count + " saat kaldı." : ""));
        }

        /// <summary>Kendi saatin satıldı: markan duyulur.</summary>
        private void NoteCustomSold(WatchItem w)
        {
            if (w == null || !Crafting.IsCustom(w.modelId)) return;
            State.craftSold++;
            int gain = 1 + (LogoLevel >= 2 ? 1 : 0);
            State.craftFame = Math.Min(Crafting.MaxFame, State.craftFame + gain);
        }
    }
}
