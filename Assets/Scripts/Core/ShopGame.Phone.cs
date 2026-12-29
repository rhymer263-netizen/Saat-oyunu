using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saat bakımı (temizlik, polisaj, tamir) ve telefondaki uygulamalar: sosyal medya, banka, canlı mezat.</summary>
    public sealed partial class ShopGame
    {
        private const int SaltSocial = 5;
        private const int SaltAuctionLots = 6;
        private const int SaltAuctionSell = 7;
        private const int SaltAuctionLotBase = 20;

        private AuctionSession _auction;

        /// <summary>Gün bittiyse (akşam raporu) para hareketi yapılmaz; rapor kapanmıştır.</summary>
        private ActionResult CheckBusinessHours()
        {
            return Phase == DayPhase.Evening
                ? ActionResult.Fail("Mesai bitti. Yarın sabah devam edebilirsin.")
                : ActionResult.Success();
        }

        /// <summary>Şu an pazarlığı süren saat mi? (Alıcı ona bakarken satılamaz, tamire verilemez.)</summary>
        private bool IsInNegotiation(WatchItem watch)
        {
            if (_current == null || !_current.IsOpen) return false;
            if (_current.IsPickup) return false; // saatini almaya gelen bekler: işini önünde bitirebilirsin
            var c = _current.Customer;
            return (c.Watch != null && c.Watch.id == watch.id) || (c.Wants != null && c.Wants.id == watch.id);
        }

        // =====================================================================
        //  Bakım: temizlik, pasta-polisaj, kayış değişimi, tamir
        // =====================================================================

        public static long RepairCost(WatchItem watch, WatchDefect defect) => Repairs.Cost(Repairs.Get(defect), watch.Model);

        /// <summary>Saatin bütün kusurlarının bakım bedeli.</summary>
        public static long RepairAllCost(WatchItem watch)
        {
            long sum = 0;
            foreach (var r in Repairs.All)
                if (watch.HasDefect(r.Defect)) sum += Repairs.Cost(r, watch.Model);
            return sum;
        }

        // ---- Atölye aletleri ----

        public bool HasTool(string toolId) => State.tools.Contains(toolId);

        /// <summary>Bu bakımı yapabilir misin? (Temizlik hep açık; diğerleri için aletin olmalı.)</summary>
        public bool CanDoRepair(WatchDefect defect)
        {
            var tool = Repairs.ToolFor(defect);
            return tool == null || HasTool(tool.Id);
        }

        /// <summary>Bu bakımdan şimdiye kadar kaç tane yapıldı (kendin ya da ustaya)?</summary>
        public int RepairsDone(WatchDefect defect)
        {
            int k = Repairs.KindIndex(defect);
            var done = State.stats.repairsDone;
            return k < 0 || done == null || k >= done.Length ? 0 : done[k];
        }

        /// <summary>Aletin tecrübe şartı tamam mı (satışa çıktı mı)?</summary>
        public bool ToolUnlocked(ToolDef tool)
        {
            if (tool == null) return false;
            foreach (var n in tool.Needs)
                if (RepairsDone(n.Defect) < n.Count) return false;
            return true;
        }

        /// <summary>"4 temizlik (2/4)" ya da "10 temizlik (10/10) ve 3 kayış değişimi (1/3)".</summary>
        public string ToolNeedText(ToolDef tool)
        {
            var parts = new List<string>();
            foreach (var n in tool.Needs)
                parts.Add(n.Count + " " + Repairs.CountName(n.Defect) + " (" + Math.Min(n.Count, RepairsDone(n.Defect)) + "/" + n.Count + ")");
            return string.Join(" ve ", parts);
        }

        /// <summary>Aleti alabilir misin? (tecrübe şartı ve para)</summary>
        public ActionResult CanBuyTool(string toolId)
        {
            var tool = Repairs.GetTool(toolId);
            if (tool == null) return ActionResult.Fail("Böyle bir alet yok.");
            if (HasTool(toolId)) return ActionResult.Fail("Bu alet zaten atölyende.");
            if (!ToolUnlocked(tool))
                return ActionResult.Fail(tool.Name + " henüz kilitli. Önce " + ToolNeedText(tool) + " yap.");
            if (State.money < tool.Cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(tool.Cost) + ").");
            return ActionResult.Success();
        }

        public ActionResult BuyTool(string toolId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var check = CanBuyTool(toolId);
            if (!check.Ok) return check;
            var tool = Repairs.GetTool(toolId);
            State.money -= tool.Cost;
            State.today.invested += tool.Cost;
            State.tools.Add(tool.Id);
            NotifyChanged();
            return ActionResult.Success(tool.Name + " atölyene geldi! Artık " + Repairs.Get(tool.Defect).Name.ToLowerInvariant() +
                                        " yapabilirsin.");
        }

        /// <summary>Saatin şu an yapılabilen (aleti olan) kusurları.</summary>
        public int RepairableMask(WatchItem watch)
        {
            int mask = 0;
            foreach (var r in Repairs.All)
                if (watch.HasDefect(r.Defect) && CanDoRepair(r.Defect)) mask |= (int)r.Defect;
            return mask;
        }

        /// <summary>Yapılabilen bakımların toplam bedeli.</summary>
        public long RepairableCost(WatchItem watch)
        {
            long sum = 0;
            int mask = RepairableMask(watch);
            foreach (var r in Repairs.All)
                if (Repairs.Has(mask, r.Defect)) sum += Repairs.Cost(r, watch.Model);
            return sum;
        }

        // ---------------------------------------------------------------------
        //  Atölye malzemesi (toptancıdan)
        // ---------------------------------------------------------------------

        public int SupplyCount(WatchDefect defect, int grade)
        {
            int slot = Repairs.SupplySlot(defect, grade);
            return slot < 0 || slot >= State.supplies.Length ? 0 : State.supplies[slot];
        }

        /// <summary>Bu saatin bu bakımı için stokta kaç malzeme var (saatin sınıfına uygun kalitede).</summary>
        public int SuppliesFor(WatchItem watch, WatchDefect defect) => SupplyCount(defect, Repairs.SupplyGrade(watch.Model));

        public ActionResult CanBuySupply(WatchDefect defect, int grade, int count)
        {
            if (Repairs.KindIndex(defect) < 0 || grade < 0 || grade >= Repairs.SupplyGrades || count <= 0)
                return ActionResult.Fail("Böyle bir malzeme yok.");
            long cost = Repairs.SupplyPrice(defect, grade) * count;
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            return ActionResult.Success();
        }

        /// <summary>Toptancıdan malzeme al (parası günün bakım giderine yazılır).</summary>
        public ActionResult BuySupply(WatchDefect defect, int grade, int count)
        {
            var check = CanBuySupply(defect, grade, count);
            if (!check.Ok) return check;
            long cost = Repairs.SupplyPrice(defect, grade) * count;
            State.money -= cost;
            State.today.repairs += cost;
            State.supplies[Repairs.SupplySlot(defect, grade)] += count;
            NotifyChanged();
            return ActionResult.Success(count + " adet " + Repairs.SupplyGradeName(grade).ToLowerInvariant() + " " +
                                        Repairs.SupplyName(defect).ToLowerInvariant() + " atölyene geldi.");
        }

        /// <summary>Sepetteki malzemenin tutarı (adetler Repairs.SupplySlot sırasında).</summary>
        public static long BasketCost(int[] counts)
        {
            long cost = 0;
            for (int i = 0; i < Repairs.SupplySlots && i < counts.Length; i++)
                if (counts[i] > 0) cost += Repairs.SupplyPrice(Repairs.All[i / Repairs.SupplyGrades].Defect, i % Repairs.SupplyGrades) * counts[i];
            return cost;
        }

        /// <summary>Toptancının kasası: sepetteki bütün malzemeyi tek seferde al.</summary>
        public ActionResult BuySupplies(int[] counts)
        {
            int count = 0;
            foreach (int n in counts) count += Math.Max(0, n);
            if (count == 0) return ActionResult.Fail("Sepet boş: raftan bir şey al.");
            long cost = BasketCost(counts);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            for (int i = 0; i < Repairs.SupplySlots && i < counts.Length; i++) State.supplies[i] += Math.Max(0, counts[i]);
            State.money -= cost;
            State.today.repairs += cost;
            NotifyChanged();
            return ActionResult.Success(count + " parça malzeme atölyene geldi.");
        }

        /// <summary>Bu malzeme hangi kusurlu saatlerin bakımında kullanılır (aleti olan bakımlar)?</summary>
        public int WatchesNeeding(WatchDefect defect, int grade)
        {
            if (!CanDoRepair(defect)) return 0;
            int n = 0;
            foreach (var w in State.inventory)
                if (w.HasDefect(defect) && Repairs.SupplyGrade(w.Model) == grade) n++;
            // Servis rafındaki müşteri saatleri ve dedenin saati de atölyede bekliyor.
            foreach (var j in ServiceShelf)
                if (Repairs.Has(j.Remaining, defect) && Repairs.SupplyGrade(j.Model) == grade) n++;
            var h = State.heirloom;
            if (h != null && h.HasDefect(defect) && Repairs.SupplyGrade(h.Model) == grade) n++;
            return n;
        }

        /// <summary>
        /// Vitrindeki kusurlu saatlerin hepsini kendin yapmak için eksik kalan malzemeler (stoktakiler düşülür;
        /// aleti olmayan bakımlar sayılmaz). Sıra: bakım, sonra kalite.
        /// </summary>
        public List<SupplyNeed> MissingSupplies()
        {
            var list = new List<SupplyNeed>();
            foreach (var r in Repairs.All)
                for (int grade = 0; grade < Repairs.SupplyGrades; grade++)
                {
                    int missing = WatchesNeeding(r.Defect, grade) - SupplyCount(r.Defect, grade);
                    if (missing > 0) list.Add(new SupplyNeed(r.Defect, grade, missing));
                }
            return list;
        }

        /// <summary>Eksik malzemelerin toptancıdaki toplam fiyatı.</summary>
        public long MissingSuppliesCost()
        {
            long sum = 0;
            foreach (var n in MissingSupplies()) sum += n.Cost;
            return sum;
        }

        /// <summary>Eksik malzemelerin hepsini tek seferde al (para yetmezse hiçbiri alınmaz).</summary>
        public ActionResult BuyMissingSupplies()
        {
            var needs = MissingSupplies();
            if (needs.Count == 0) return ActionResult.Fail("Eksik malzeme yok: vitrindeki bütün bakımlara yetiyor.");
            long cost = 0;
            int count = 0;
            foreach (var n in needs)
            {
                cost += n.Cost;
                count += n.Count;
            }
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            foreach (var n in needs) State.supplies[Repairs.SupplySlot(n.Defect, n.Grade)] += n.Count;
            State.money -= cost;
            State.today.repairs += cost;
            NotifyChanged();
            return ActionResult.Success(count + " adet malzeme atölyene geldi. Vitrindeki bütün bakımlara yeter!");
        }

        /// <summary>
        /// Bakıma başlanabilir mi? selfMade: kendin yapacaksın (mini oyun): malzeme gerekir. Değilse ustaya
        /// verilir: para gerekir.
        /// </summary>
        public ActionResult CanRepair(int watchId, WatchDefect defect, bool selfMade = false)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var watch = FindWorkbenchWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            var def = Repairs.Get(defect);
            if (def == null || !watch.HasDefect(defect)) return ActionResult.Fail("Bu saatin öyle bir derdi yok.");
            if (!CanDoRepair(defect))
                return ActionResult.Fail(def.Name + " için atölyende " + Repairs.ToolFor(defect).Name + " olmalı.");
            if (IsInNegotiation(watch)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            if (selfMade)
            {
                if (SuppliesFor(watch, defect) <= 0)
                    return ActionResult.Fail("Atölyede " + Repairs.SupplyGradeName(Repairs.SupplyGrade(watch.Model)).ToLowerInvariant() +
                                             " " + Repairs.SupplyName(defect).ToLowerInvariant() + " kalmadı. Toptancıdan al.");
                return ActionResult.Success();
            }
            long cost = Repairs.Cost(def, watch.Model);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");
            return ActionResult.Success();
        }

        /// <summary>
        /// Saatin bir kusurunu gider (ör. temizlik). score: mini oyun puanı (0-1): kendin yaptın, stoktan bir
        /// malzeme harcanır. Repairs.MasterScore ise ustaya verilmiştir: parası ödenir (bonussuz). İyi iş değere
        /// ustalık bonusu ekler; bozuk saatte kötü iş tamiri tutturamaz (malzeme yine gider).
        /// </summary>
        public ActionResult Repair(int watchId, WatchDefect defect, double score = Repairs.MasterScore)
        {
            bool selfMade = score >= 0;
            var check = CanRepair(watchId, defect, selfMade);
            if (!check.Ok) return check;
            var watch = FindWorkbenchWatch(watchId);
            var def = Repairs.Get(defect);
            var grade = Repairs.Grade(defect, score);
            string message = score < 0 ? def.Name + " bitti!" : Repairs.GradeName(grade) + "!";
            if (selfMade)
            {
                int g = Repairs.SupplyGrade(watch.Model);
                State.supplies[Repairs.SupplySlot(defect, g)]--;
                return DoRepair(watch, (int)defect, 0, message, grade, Repairs.SupplyPrice(defect, g));
            }
            return DoRepair(watch, (int)defect, Repairs.Cost(def, watch.Model), message, grade);
        }

        /// <summary>Saatin aleti olan bütün kusurlarını ustaya verip bir seferde gider (bonussuz).</summary>
        public ActionResult RepairAll(int watchId)
        {
            var watch = FindWorkbenchWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            if (watch.defects == 0) return ActionResult.Fail("Saat zaten tertemiz.");
            int mask = RepairableMask(watch);
            if (mask == 0) return ActionResult.Fail("Bu kusurlar için atölyende alet yok.");
            string message = mask == watch.defects ? "Bakım bitti, saat ilk günkü gibi!" : "Aletin olan bakımlar bitti.";
            return DoRepair(watch, mask, RepairableCost(watch), message, RepairGrade.Ok);
        }

        private ActionResult DoRepair(WatchItem watch, int mask, long cost, string message, RepairGrade grade, long supplyCost = 0)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (IsInNegotiation(watch)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");

            long before = watch.MarketValue;
            State.money -= cost;
            State.today.repairs += cost;
            // bakım masrafı (ya da harcanan malzemenin değeri) saatin maliyetine eklenir (kâr doğru hesaplansın)
            watch.purchasePrice += cost + supplyCost;
            if (grade == RepairGrade.Failed)
            {
                NotifyChanged();
                return ActionResult.Fail(supplyCost > 0
                    ? "Tamir tutmadı, saat hâlâ çalışmıyor. Parça kiti boşa gitti, bir daha dene."
                    : "Tamir tutmadı, saat hâlâ çalışmıyor. Parça parası gitti, bir daha dene.");
            }

            watch.defects &= ~mask;
            if (grade == RepairGrade.Perfect) State.stats.perfectRepairs++;
            // Tecrübe: yapılan bakımları say, yeni açılan aleti haber ver
            var lockedBefore = new List<ToolDef>();
            foreach (var t in Repairs.Tools)
                if (!HasTool(t.Id) && !ToolUnlocked(t)) lockedBefore.Add(t);
            foreach (var r in Repairs.All)
                if (Repairs.Has(mask, r.Defect)) State.stats.repairsDone[Repairs.KindIndex(r.Defect)]++;
            int bonus = Repairs.CraftBonus(grade);
            int craftBefore = watch.craft;
            watch.craft = Math.Min(Repairs.MaxCraft, watch.craft + bonus);
            long after = watch.MarketValue;
            bool inStock = FindWatch(watch.id) == watch;
            if (inStock && before > 0 && after != before)
                watch.listPrice = Math.Max(PriceStep(watch), Money.RoundNice(watch.listPrice * (double)after / before));

            var job = inStock ? null : ServiceJobOf(watch.id);
            bool heirloom = !inStock && State.heirloom == watch;
            if (heirloom) HeirloomRepaired();
            NotifyChanged();
            if (watch.craft > craftBefore) message += " Ustalık bonusu +%" + (watch.craft - craftBefore) + ".";
            if (job != null)
                message += job.Ready ? " Müşterinin saati teslime hazır!" : " Kalan iş: " + Repairs.Names(job.Remaining).ToLowerInvariant() + ".";
            else if (heirloom)
                message += watch.defects == 0 ? " Dedenin saati yeniden çalışıyor!" : " Dedenin saatinde kalan: " +
                                                                                       Repairs.Names(watch.defects).ToLowerInvariant() + ".";
            else
                message += " Değeri " + Money.Format(before) + " → " + Money.Format(after);
            foreach (var t in lockedBefore)
                if (ToolUnlocked(t))
                {
                    AddNews("YENİ ALET AÇILDI", t.Name + " artık toptancıda satışta! Alınca " + Repairs.CountName(t.Defect) +
                                                " yapabilirsin.", false, t.Icon);
                    message += "  Yeni alet açıldı: " + t.Name + " (toptancıda)!";
                    NotifyChanged();
                }
            return ActionResult.Success(message);
        }

        // =====================================================================
        //  Sosyal medya
        // =====================================================================

        public bool PostedToday => State.lastPostDay == State.day;

        /// <summary>Vitrindeki bir saatin fotoğrafını paylaş (günde bir gönderi).</summary>
        /// <summary>Bugün fotoğraf çekebileceğin yerler (bilek her zaman; gerisi günden, havaya göre).</summary>
        public List<PostScene> TodayPostScenes => PostScenes.Daily(State.seed, State.day, TodayWeather, State.inventory.Count);

        /// <summary>Saatin bugünkü sahnelerden hangisine en çok yakıştığı.</summary>
        public PostScene BestSceneFor(WatchItem watch)
        {
            var best = PostScene.Bilek;
            int bestFit = -1;
            foreach (var s in TodayPostScenes)
            {
                int fit = PostScenes.Fit(s, watch.Model, watch.defects, watch.box);
                if (fit > bestFit) { best = s; bestFit = fit; }
            }
            return best;
        }

        /// <summary>Saati paylaş (sahne verilmezse en çok yakıştığı yerde çekilir).</summary>
        public ActionResult PostWatch(int watchId) => PostWatch(watchId, -1);

        /// <summary>Koleksiyon tepsisinde saatin yanına dizilen öteki saatler (vitrinden en çok 3 tane, model kimlikleri).</summary>
        public List<string> TrayExtras(WatchItem watch)
        {
            var others = new List<string>();
            foreach (var w in State.inventory)
                if (w != watch && others.Count < 3) others.Add(w.modelId);
            return others;
        }

        /// <summary>Vitrindeki bir saatin fotoğrafını bugünkü sahnelerden birinde çekip Saatgram'da paylaş.</summary>
        public ActionResult PostWatch(int watchId, int scene)
        {
            if (PostedToday) return ActionResult.Fail("Bugün zaten paylaştın. Takipçiler yarın yeni gönderi bekler.");
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            var options = TodayPostScenes;
            var where = scene < 0 ? BestSceneFor(watch) : (PostScene)scene;
            if (!options.Contains(where)) return ActionResult.Fail("Bugün orada fotoğraf çekemezsin.");

            var rng = Rng.For(State.seed, State.day, SaltSocial);
            int gained = SocialMedia.PostGain(rng, watch, State.followers, where);
            var post = new SocialPost
            {
                day = State.day,
                modelId = watch.modelId,
                condition = watch.condition,
                defects = watch.defects,
                scene = (int)where,
                gained = gained,
                likes = SocialMedia.PostLikes(rng, gained, State.followers),
                caption = PostScenes.Caption(rng, where, watch.Model),
                watchId = watch.id,
            };
            if (where == PostScene.Tepsi) post.extras = string.Join(",", TrayExtras(watch));
            State.lastPostDay = State.day;
            State.posts.Insert(0, post);
            if (State.posts.Count > SocialMedia.MaxStoredPosts) State.posts.RemoveRange(SocialMedia.MaxStoredPosts, State.posts.Count - SocialMedia.MaxStoredPosts);
            NotifyChanged();
            int fit = PostScenes.Fit(where, watch.Model, watch.defects, watch.box);
            return ActionResult.Success(PostScenes.Name(where) + " fotoğrafı paylaşıldı!" +
                                        (fit >= 2 ? " Saat bu karede çok yakıştı." : fit <= 0 ? " Saat bu kareye pek uymadı." : "") +
                                        " Kaç beğeni aldığını yarın göreceksin.");
        }

        /// <summary>Henüz sonucu görülmemiş (dün akşamdan beri belli olan) gönderiler.</summary>
        public List<SocialPost> UnseenPostResults
        {
            get
            {
                var list = new List<SocialPost>();
                foreach (var p in State.posts)
                    if (p.revealed && !p.seen) list.Add(p);
                return list;
            }
        }

        /// <summary>Oyuncu Saatgram'ı açtı: yeni sonuçlar görüldü.</summary>
        public void MarkPostResultsSeen()
        {
            bool any = false;
            foreach (var p in State.posts)
            {
                if (!p.revealed || p.seen) continue;
                p.seen = true;
                any = true;
            }
            if (any) NotifyChanged();
        }

        /// <summary>Gece boyunca gönderiler beğeni toplar: ertesi sabah sonuç belli olur, takipçiler eklenir.</summary>
        private void RevealPosts()
        {
            foreach (var p in State.posts)
            {
                if (p.revealed || p.day >= State.day) continue;
                p.revealed = true;
                State.followers += p.gained;
            }
        }

        // =====================================================================
        //  Banka
        // =====================================================================

        /// <summary>Servet: kasa + vadeli hesap - kredi borcu.</summary>
        public long Wealth => State.money + State.bankSavings - State.bankDebt;

        public const int WealthDays = 30;

        private void LogWealth()
        {
            State.wealthLog.Add(Wealth);
            if (State.wealthLog.Count > WealthDays) State.wealthLog.RemoveAt(0);
        }

        public long LoanLimit => Bank.LoanLimit(State);

        /// <summary>Daha çekilebilecek kredi.</summary>
        public long LoanAvailable => BorrowBlock != null ? 0 : Math.Max(0, LoanLimit - State.bankDebt);

        public ActionResult Borrow(long amount)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (amount <= 0) return ActionResult.Fail("Geçersiz tutar.");
            string why = BorrowBlock;
            if (why != null) return ActionResult.Fail(why);
            if (amount > LoanAvailable) return ActionResult.Fail("Kredi limitin yetmiyor (" + Money.Format(LoanAvailable) + ").");
            State.loanDay = State.day;
            State.bankDebt += amount;
            State.money += amount;
            State.today.bank += amount;
            NotifyChanged();
            return ActionResult.Success(Money.Format(amount) + " kredi kasana geçti. Günlük faiz %1.");
        }

        public ActionResult Repay(long amount)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (State.bankDebt <= 0) return ActionResult.Fail("Kredi borcun yok.");
            amount = Math.Min(amount, State.bankDebt);
            if (amount <= 0) return ActionResult.Fail("Geçersiz tutar.");
            if (State.money < amount) return ActionResult.Fail("Kasada yeterli para yok.");
            State.bankDebt -= amount;
            State.money -= amount;
            State.today.bank -= amount;
            if (State.bankDebt == 0) LoanClosed();
            NotifyChanged();
            return ActionResult.Success(State.bankDebt == 0
                ? "Borcun bitti, tebrikler! Yeni kredi " + Bank.LoanCooldownDays + " gün sonra çekilebilir."
                : Money.Format(amount) + " ödendi.");
        }

        public ActionResult Deposit(long amount)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (amount <= 0) return ActionResult.Fail("Geçersiz tutar.");
            if (State.money < amount) return ActionResult.Fail("Kasada yeterli para yok.");
            State.bankSavings += amount;
            State.money -= amount;
            State.today.bank -= amount;
            NotifyChanged();
            return ActionResult.Success(Money.Format(amount) + " vadeli hesaba yatırıldı.");
        }

        public ActionResult Withdraw(long amount)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            amount = Math.Min(amount, State.bankSavings);
            if (amount <= 0) return ActionResult.Fail("Hesabında para yok.");
            State.bankSavings -= amount;
            State.money += amount;
            State.today.bank += amount;
            NotifyChanged();
            return ActionResult.Success(Money.Format(amount) + " kasana geçti.");
        }

        // =====================================================================
        //  Canlı mezat
        // =====================================================================

        /// <summary>Süren (ya da sonucu gösterilen) açık artırma; yoksa null.</summary>
        public AuctionSession Auction => _auction;

        public bool SoldAtAuctionToday => State.lastAuctionSellDay == State.day;

        private void EnsureAuctionLots()
        {
            if (State.auctionDay == State.day && State.auctionLots.Count > 0) return;
            var rng = Rng.For(State.seed, State.day, SaltAuctionLots);
            State.auctionLots = Auctions.Generate(rng, ActiveDistrict.TierWeights, MaxTradeTier);
            AddStolenLots(); // senden çalınan saat bugün satışa çıktıysa
            AddHeirloomLot(); // dedenin saati bugün mezattaysa
            State.auctionDay = State.day;
            _auction = null;
        }

        /// <summary>Bir saatin açık artırmasına katıl. Rakipler hemen açılış fiyatını verir.</summary>
        public ActionResult StartAuction(int lotIndex)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (_own != null && !_own.Finished) return ActionResult.Fail("Önce müzayedeni bitir.");
            if (lotIndex < 0 || lotIndex >= State.auctionLots.Count) return ActionResult.Fail("Böyle bir saat yok.");
            var lot = State.auctionLots[lotIndex];
            if (lot.Done) return ActionResult.Fail("Bu saatin mezatı bitti.");
            if (_auction != null && !_auction.Finished)
            {
                if (!_auction.Hall && _auction.LotIndex == lotIndex) return ActionResult.Success();
                return ActionResult.Fail("Önce süren mezatı bitir.");
            }

            var rng = Rng.For(State.seed, State.day, SaltAuctionLotBase + lotIndex);
            double lo = 0.65, hi = 1.1;
            if (lot.IsBox) MysteryBoxes.RivalRange(lot.box, out lo, out hi); // içini bilmeyen rakipler kutuya temkinli girer
            if (lot.heirloom)
            {
                // Seri numaralı, hikâyeli vintage parça: koleksiyonerler değerinin üstüne çıkar.
                lo = Heirloom.RivalMin;
                hi = Heirloom.RivalMax;
            }
            double fx = lot.IsBox ? 1.0 : FxMultiplier(lot.Model); // rakipler de bugünkü kuru bilir
            long rivalMax = Money.RoundNice(lot.MarketValue * fx * rng.NextRange(lo, hi));
            if (!lot.IsBox && lot.stolenId <= 0) rivalMax = Margins.NotTooCheap(rivalMax, Money.RoundNice(lot.MarketValue * fx), lot.Model);
            if (lot.stolenId > 0) rivalMax = Money.RoundNice(rivalMax * 0.85); // çalıntı olduğu sezilen saate az kişi girer
            var a = new AuctionSession(lotIndex, lot, rng, Math.Max(rivalMax, lot.startPrice));
            a.Rivals.AddRange(Auctions.MakeRivals(rng, a.RivalMax, lot.startPrice));
            a.Viewers = 12 + lot.seller * 5 + rng.NextInt(0, 30);
            // Açılışı son saniyeci olmayan bir rakip yapar.
            var opener = a.Rivals.FindAll(r => r.Style != RivalStyle.SonSaniye);
            a.Add(rng.Pick(opener).Name, lot.startPrice, false);
            if (rng.Chance(0.6)) a.Say(rng.Pick(Auctions.Watchers), lot.IsBox ? "Kutu mezatı başladı, bakalım kim cesur!" : "Mezat başladı, iyi şanslar!");
            _auction = a;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Oyuncu bir sonraki fiyatı verir.</summary>
        public ActionResult AuctionBid()
        {
            var a = _auction;
            if (a == null || a.Finished) return ActionResult.Fail("Süren bir mezat yok.");
            if (a.PlayerLeads) return ActionResult.Fail("En yüksek teklif zaten senin.");
            long bid = a.NextBid;
            var check = CanBidOn(a.Lot, bid);
            if (!check.Ok) return check;
            Auctions.Comment(a, a.Add(Auctions.PlayerName, bid, true));
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>
        /// Rakiplerden biri teklifi artırır: önde sen olsan da başka bir rakip olsa da (rakipler kendi aralarında da
        /// yarışır). Önde olan rakip kendine teklif vermez; sınırına yaklaşan tereddüt eder, bazen çekilir; agresif
        /// olan bazen birkaç adım birden atlar. Son saniyeciler burada değil <see cref="AuctionSnipe"/> ile girer.
        /// Teklif geldiyse true; false ise şu fiyata artık kimse (son saniyeciler dışında) artırmaz.
        /// </summary>
        public bool AuctionRivalTurn()
        {
            var a = _auction;
            if (a == null || a.Finished) return false;
            var rng = a.Rng;
            while (true)
            {
                long next = a.Price + a.Step;
                var candidates = a.Rivals.FindAll(r => !r.Out && r.Max >= next && (a.PlayerLeads || r.Name != a.Leader) &&
                                                       (r.Style != RivalStyle.SonSaniye || r.Revealed));
                if (candidates.Count == 0) return false;
                var weights = new int[candidates.Count];
                for (int i = 0; i < candidates.Count; i++) weights[i] = candidates[i].Style == RivalStyle.Agresif ? 3 : 2;
                var r = candidates[rng.WeightedIndex(weights)];
                // Sınırına yaklaştıkça tereddüt eder: kimi zaman çekilir.
                double room = (double)(r.Max - next) / Math.Max(1, r.Max);
                if (room < Auctions.HesitateRoom && rng.Chance(Auctions.HesitateQuit))
                {
                    r.Out = true;
                    Auctions.Comment(a, null, r.Name);
                    continue;
                }
                int steps;
                long amount = RivalAmount(a, r, false, out steps);
                var bid = a.Add(r.Name, amount, false);
                bid.Jump = steps;
                Auctions.Comment(a, bid);
                NotifyChanged();
                return true;
            }
        }

        /// <summary>
        /// Süre bitmek üzere: pusudaki son saniyeci rakip girer (en çok iki kez). Teklif geldiyse true (arayüz süreyi uzatır).
        /// </summary>
        public bool AuctionSnipe()
        {
            var a = _auction;
            if (a == null || a.Finished) return false;
            var rng = a.Rng;
            long next = a.Price + a.Step;
            var snipers = a.Rivals.FindAll(r => !r.Out && r.Style == RivalStyle.SonSaniye && r.Snipes < Auctions.MaxSnipes &&
                                                r.Max >= next && (a.PlayerLeads || r.Name != a.Leader));
            if (snipers.Count == 0 || !rng.Chance(0.8)) return false;
            var s = rng.Pick(snipers);
            s.Snipes++;
            s.Revealed = true;
            int steps;
            long amount = RivalAmount(a, s, true, out steps);
            var bid = a.Add(s.Name, amount, false);
            bid.Jump = steps;
            bid.Snipe = true;
            Auctions.Comment(a, bid);
            NotifyChanged();
            return true;
        }

        /// <summary>Rakibin vereceği fiyat: çoğu zaman bir adım; agresifler (ve fiyat daha düşükken herkes) bazen atlar.</summary>
        private static long RivalAmount(AuctionSession a, AuctionRival r, bool snipe, out int steps)
        {
            var rng = a.Rng;
            int room = (int)Math.Min(8, (r.Max - a.Price) / Math.Max(1, a.Step));
            steps = 1;
            if (room >= 2)
            {
                double along = (double)a.Price / Math.Max(1, r.Max);
                if (r.Style == RivalStyle.Agresif && rng.Chance(along < 0.6 ? 0.5 : 0.25)) steps = rng.NextInt(2, Math.Min(4, room) + 1);
                else if (snipe && rng.Chance(0.5)) steps = 2;
                else if (along < 0.5 && rng.Chance(0.3)) steps = 2;
            }
            return a.Price + a.Step * steps;
        }

        /// <summary>Süre bitti: en yüksek teklif kazanır. Oyuncu kazandıysa saat vitrine gelir.</summary>
        public ActionResult AuctionClose()
        {
            var a = _auction;
            if (a == null || a.Finished) return ActionResult.Fail("Süren bir mezat yok.");
            var lot = a.Lot;
            a.Finished = true;

            if (a.PlayerLeads)
            {
                var check = Phase == DayPhase.Evening ? CheckBusinessHours() : CanBidOn(lot, a.Price);
                if (!check.Ok)
                {
                    lot.result = 2;
                    lot.winner = a.Bids.Count >= 2 ? a.Bids[a.Bids.Count - 2].Name : "başka biri";
                    lot.finalPrice = a.Bids.Count >= 2 ? a.Bids[a.Bids.Count - 2].Amount : a.Price;
                    a.ResultText = "Ödeyemedin! Saat " + lot.winner + " kullanıcısına kaldı. " + check.Message;
                    AddReputation(-1);
                    if (lot.heirloom) LoseHeirloomLot(lot);
                    NotifyChanged();
                    return ActionResult.Fail(a.ResultText);
                }

                long price = a.Price;
                if (lot.IsBox) return OpenBox(a, lot, price);
                if (lot.heirloom) return WinHeirloom(a, lot, price);
                var model = lot.Model;
                State.money -= price;
                var stolen = FindStolen(lot.stolenId);
                if (stolen != null && stolen.result == 0)
                {
                    // Senin çalınan saatin: seri numarası, bakımı, belgesi aynen geri gelir.
                    var w = stolen.watch;
                    w.id = State.nextWatchId++;
                    w.purchasePrice = price;
                    w.acquiredDay = State.day;
                    State.inventory.Add(w);
                    stolen.result = 1;
                }
                else
                {
                    State.inventory.Add(new WatchItem
                    {
                        id = State.nextWatchId++,
                        modelId = lot.modelId,
                        condition = lot.condition,
                        defects = lot.defects,
                        purchasePrice = price,
                        listPrice = Money.RoundNice(lot.MarketValue * FxMultiplier(lot.Model) * DefaultMarkup),
                        acquiredDay = State.day,
                        // Salonun saatleri ekspertizli; kutusu, belgesi ve hikâyesiyle gelir.
                        verified = a.Hall,
                        box = lot.fullBox,
                        papers = lot.papers,
                        fame = lot.fame,
                        fameNote = lot.fame > 0 ? lot.story : null,
                    });
                    if (a.Hall)
                    {
                        State.stats.hallWins++;
                        if (lot.fame > 0) AddReputation(2);
                    }
                }
                State.today.bought++;
                State.today.spent += price;
                State.stats.watchesBought++;
                lot.result = 1;
                lot.finalPrice = price;
                lot.winner = Auctions.PlayerName;
                a.PlayerWon = true;
                a.ResultText = stolen != null
                    ? "Çalınan saatin geri geldi! " + model.FullName + " " + Money.Format(price) + "'ye tekrar senin."
                    : "Kazandın! " + model.FullName + " " + Money.Format(price) + "'ye senin. Vitrine kondu.";
                NotifyChanged();
                return ActionResult.Success(a.ResultText);
            }

            lot.result = 2;
            lot.finalPrice = a.Price;
            lot.winner = a.Leader;
            var lost = FindStolen(lot.stolenId);
            if (lost != null && lost.result == 0) lost.result = 2;
            a.ResultText = "Mezatı " + a.Leader + " " + Money.Format(a.Price) + " ile kazandı.";
            if (lot.heirloom)
            {
                LoseHeirloomLot(lot);
                a.ResultText += " Dedenin saati onda... Belki ikna edersin: teklifi Zaman Mezat'ta.";
            }
            NotifyChanged();
            return ActionResult.Success(a.ResultText);
        }

        /// <summary>Mezat lotuna bu fiyatı verebilir mi? (Kutu için vitrinde bir boş yer yeter; çıkan saatler vitrini taşırabilir.)</summary>
        public ActionResult CanBidOn(AuctionLot lot, long price) =>
            lot != null && lot.IsBox ? CanBuyBox(price) : lot != null && lot.heirloom ? CanAffordHeirloom(price) : CanBuyWatch(price);

        private ActionResult CanBuyBox(long price)
        {
            var check = CanAfford(price);
            if (!check.Ok) return check;
            if (State.inventory.Count >= DisplayCapacity)
                return ActionResult.Fail("Vitrinde hiç boş yer yok: kutudan çıkacak saatler için önce bir saat sat.");
            return ActionResult.Success();
        }

        private ActionResult CanAfford(long price)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (State.money < price) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(price) + ").");
            return ActionResult.Success();
        }

        /// <summary>
        /// Kazanılan kutuyu aç: saatler vitrine (vitrin dolu olsa da girer; taşarsa önce satman gerekir), malzemeler
        /// atölyeye. Ödenen para eşyalara değerleri oranında paylaştırılır (saatlerin alış fiyatı). Kartlar arayüzde
        /// tek tek açılır (<see cref="RevealBoxItem"/>); sonuç hepsi açılınca yazılır.
        /// </summary>
        private ActionResult OpenBox(AuctionSession a, AuctionLot lot, long price)
        {
            var box = MysteryBoxes.Open(lot.box, lot.boxTier, lot.boxSeed);
            State.money -= price;
            State.today.spent += price;

            long total = Math.Max(1, box.Value);
            foreach (var item in box.Items)
            {
                if (!item.IsWatch)
                {
                    if (item.Supply >= 0 && item.Supply < State.supplies.Length) State.supplies[item.Supply] += item.Count;
                    continue;
                }
                var w = item.Watch;
                State.inventory.Add(new WatchItem
                {
                    id = State.nextWatchId++,
                    modelId = w.ModelId,
                    condition = (int)w.Condition,
                    defects = w.Defects,
                    purchasePrice = (long)Math.Round((double)price * item.Value / total),
                    listPrice = Money.RoundNice(Catalog.MarketValue(w.Model, w.Condition) * FxMultiplier(w.Model) * DefaultMarkup),
                    acquiredDay = State.day,
                });
                State.today.bought++;
                State.stats.watchesBought++;
            }

            lot.result = 1;
            lot.finalPrice = price;
            lot.winner = Auctions.PlayerName;
            a.PlayerWon = true;
            a.Opened = box;
            a.Revealed = 0;
            a.ResultText = "Kutu senin! Kartlara dokunup tek tek aç.";
            NotifyChanged();
            return ActionResult.Success("Kutu senin! Bakalım içinden ne çıkacak...");
        }

        /// <summary>Kazanılan kutudan sıradaki kartı aç (en değerlisi en sonda).</summary>
        public ActionResult RevealBoxItem()
        {
            var a = _auction;
            if (a == null || a.Opened == null) return ActionResult.Fail("Açılacak kutu yok.");
            if (a.AllRevealed) return ActionResult.Success();
            a.Revealed++;
            if (a.AllRevealed) a.ResultText = BoxVerdict(a);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Kutudaki kartların hepsini birden aç.</summary>
        public ActionResult RevealAllBoxItems()
        {
            var a = _auction;
            if (a == null || a.Opened == null) return ActionResult.Fail("Açılacak kutu yok.");
            if (!a.AllRevealed)
            {
                a.Revealed = a.Opened.Items.Count;
                a.ResultText = BoxVerdict(a);
                NotifyChanged();
            }
            return ActionResult.Success();
        }

        private string BoxVerdict(AuctionSession a)
        {
            var box = a.Opened;
            long value = box.Value;
            string text;
            if (box.BestRarity == BoxRarity.Efsane && value >= a.Price * 2) text = "İnanılmaz! Kutudan efsane bir parça çıktı!";
            else if (value >= a.Price * 1.3) text = "Harika! Kutu çok kârlı çıktı.";
            else if (value >= a.Price) text = "Kutu kârlı çıktı.";
            else if (value * 10 >= a.Price * 7) text = "Az farkla zarar: kutu ödediğinden biraz az çıktı.";
            else text = "Bu sefer şans yüzüne gülmedi.";
            if (State.inventory.Count > DisplayCapacity)
                text += " Vitrin taştı (" + State.inventory.Count + "/" + DisplayCapacity + "): yeni saat almadan önce biraz sat.";
            return text;
        }

        /// <summary>Sonucu gösterilen mezatı kapat (listeye dön).</summary>
        public void AuctionDismiss()
        {
            if (_auction != null && _auction.Finished)
            {
                if (!_auction.AllRevealed) RevealAllBoxItems();
                _auction = null;
            }
        }

        /// <summary>Bir saati mezatta satmanın tahmini aralığı (komisyon düşülmeden).</summary>
        public static void AuctionSaleRange(WatchItem watch, out long min, out long max)
        {
            min = Money.RoundNice(watch.MarketValue * 0.75);
            max = Money.RoundNice(watch.MarketValue * 1.35);
        }

        /// <summary>Mezatta satış aralığı, bugünkü trend ve kur dahil.</summary>
        public void AuctionSaleRangeToday(WatchItem watch, out long min, out long max)
        {
            AuctionSaleRange(watch, out min, out max);
            double t = watch.KnownFake ? 1.0 : PriceFactor(watch.Model);
            min = Money.RoundNice(min * t);
            max = Money.RoundNice(max * t);
        }

        public const string AuctionBrokenText = "Mezat bozuk saat kabul etmiyor. Önce tamir ettir.";

        /// <summary>Vitrindeki bir saati mezata koy (günde bir). Teklifler toplanır, en yükseğe satılır (%10 komisyon).</summary>
        public ActionResult SellAtAuction(int watchId, out AuctionSale sale)
        {
            sale = null;
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (SoldAtAuctionToday) return ActionResult.Fail("Bugün zaten mezatta saat sattın. Yarın yine gel.");
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            if (IsInNegotiation(watch)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            if (watch.IsBroken) return ActionResult.Fail(AuctionBrokenText);
            if (IsWanted(watch))
                return ActionResult.Fail("Bu saatin seri numarası polisin kayıp mal ilanında! Mezat kabul etmiyor.");

            var rng = Rng.For(State.seed, State.day, SaltAuctionSell);
            long value = watch.TrueValue; // mezat ekspertizi taklidi her zaman yakalar
            if (!watch.fake) value = Money.RoundNice(value * PriceFactor(watch.Model));
            long final = Math.Max(10, Money.RoundNice(value * rng.NextRange(0.75, 1.35)));
            long price = Math.Max(10, Money.RoundNice(value * rng.NextRange(0.3, 0.45)));
            if (price >= final) price = Math.Max(10, final / 2);

            sale = new AuctionSale { ModelName = watch.Model.FullName, ModelId = watch.modelId };
            string last = null;
            int bids = rng.NextInt(4, 9);
            for (int i = 0; i < bids; i++)
            {
                long amount = i == bids - 1 ? final : Money.RoundNice(price + (final - price) * (i + 1.0) / bids * rng.NextRange(0.85, 1.0));
                if (sale.Bids.Count > 0 && amount <= sale.Bids[sale.Bids.Count - 1].Amount)
                    amount = sale.Bids[sale.Bids.Count - 1].Amount + Auctions.Step(value);
                if (i == bids - 1) amount = Math.Max(amount, final);
                last = Auctions.RivalName(rng, last);
                sale.Bids.Add(new AuctionBid { Name = last, Amount = amount });
            }
            final = sale.Bids[sale.Bids.Count - 1].Amount;

            sale.FinalPrice = final;
            sale.Commission = Auctions.Commission(final);
            sale.Net = final - sale.Commission;
            sale.Profit = sale.Net - watch.purchasePrice;
            sale.Winner = last;
            if (watch.fake)
            {
                sale.Fake = true;
                if (!watch.fakeKnown) AddReputation(-1); // sahteyi mezata koydun
                watch.fakeKnown = true;
            }

            State.money += sale.Net;
            State.inventory.Remove(watch);
            RecordSold(watch);
            Garnish(sale.Net);
            State.lastAuctionSellDay = State.day;
            State.today.sold++;
            State.today.revenue += sale.Net;
            State.today.profit += sale.Profit;
            State.stats.watchesSold++;
            State.stats.totalRevenue += sale.Net;
            State.stats.totalProfit += sale.Profit;
            if (sale.Net > State.stats.bestSale) State.stats.bestSale = sale.Net;
            NotifyChanged();
            return ActionResult.Success(sale.ModelName + " mezatta " + Money.Format(final) + "'ye satıldı. Kasaya " +
                                        Money.Format(sale.Net) + " (komisyon " + Money.Format(sale.Commission) + ").");
        }

        /// <summary>Bugünün mezat listesi.</summary>
        public IReadOnlyList<AuctionLot> AuctionLots => State.auctionLots;
    }
}
