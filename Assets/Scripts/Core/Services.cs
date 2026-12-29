using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Servis rafındaki bir iş: müşterinin bakıma bıraktığı kendi saati. Saat vitrine girmez, satılamaz; istenen bakımlar
    /// bitince müşteri söz verilen gün gelip saatini alır, ücreti o zaman öder.
    /// </summary>
    [Serializable]
    public class ServiceJob
    {
        public int id;
        public WatchItem watch;     // müşterinin saati (servis rafında; id'si vitrindeki saatlerle çakışmaz)
        public int work;            // istenen bakımlar (WatchDefect bayrakları)
        public long fee;            // anlaşılan ücret (teslimde ödenir)
        public int dayIn;           // bırakıldığı gün
        public int dueDay;          // söz verilen teslim günü
        public string shop;         // bırakıldığı dükkân (semt kimliği): müşteri oraya gelir
        public string name;
        public bool female;
        public int look;
        public int tier;
        public int delays;          // kaç kez ertelendi (her seferinde müşteri söylenir)
        public int pickupDay;       // almaya geleceği gün (o günün müşteri sırası: pickupSlot)
        public int pickupSlot = -1;
        // Teslimden sonra, müşteri tezgâhtan ayrılana kadar (kayıttan dönünce aynı müşteri gelsin diye):
        public long paid;           // teslimde ödenen (bahşiş dahil)
        public long tip;
        public bool upsold;         // "yenisine bakar mısınız?"a evet dedi: vitrinden saat göstermeni bekliyor

        /// <summary>İstenen bakımların hepsi bitti mi?</summary>
        public bool Ready => watch != null && (watch.defects & work) == 0;

        /// <summary>Daha yapılmamış bakımlar.</summary>
        public int Remaining => watch != null ? watch.defects & work : 0;

        public WatchModel Model => watch != null ? watch.Model : null;
    }

    /// <summary>Servis müşterisinin bu ziyareti: saatini bakıma bırakmaya mı geldi, almaya mı?</summary>
    public sealed class ServiceVisit
    {
        /// <summary>Saatini almaya geldi (değilse bakıma bırakmaya).</summary>
        public bool Pickup;
        /// <summary>Almaya gelince: işin kendisi. Bırakınca: anlaşmadan sonra açılan iş.</summary>
        public ServiceJob Job;
        /// <summary>İstenen bakımlar (WatchDefect bayrakları).</summary>
        public int Work;
        /// <summary>Bırakırken: kaç gün sonra alacak.</summary>
        public int DueDays;
        /// <summary>İşi ustaya verirsen tutacak para.</summary>
        public long MasterCost;
        /// <summary>İşi kendin yaparsan harcanacak malzemenin değeri.</summary>
        public long SelfCost;
        /// <summary>Almaya gelince: saat teslim edildi (şimdi yenisi önerilebilir).</summary>
        public bool Delivered;
        /// <summary>Teslimde ödenen (bahşiş dahil).</summary>
        public long Paid;
        public long Tip;
        /// <summary>"Yenisine bakar mısınız?" dendi mi (bir kez).</summary>
        public bool Offered;
    }

    /// <summary>
    /// Servis tezgâhı: bazı müşteriler saat almaya ya da satmaya değil, kendi saatini bakıma getirmeye gelir (temizlik,
    /// pasta-polisaj, kayış, tamir). Ücreti pazarlıkla belirlenir, saat servis rafında bekler, işi mini oyunlarla
    /// kendin yaparsın (ya da ustaya verirsin). Müşteri söz verilen gün gelir: hazırsa ücreti öder, değilse söylenir.
    /// Haftada iki üç kez gelen küçük bir gelir.
    /// </summary>
    public static class Services
    {
        public const int FirstDay = 3;
        /// <summary>Haftada kaç servis müşterisi gelir (o haftanın 2 ya da 3 günü, günde bir kişi).</summary>
        public const int WeekMin = 2, WeekMax = 3;
        private const int SaltWeek = 12500;

        /// <summary>
        /// Bu gün servis günü mü ve öyleyse günün kaçıncı müşterisi saatini bakıma getirir (değilse -1)? Oyunun
        /// tohumundan hesaplanır: kayıttan dönünce değişmez.
        /// </summary>
        public static int VisitSlot(int seed, int day, int customers)
        {
            if (day < FirstDay || customers <= 0) return -1;
            var rng = Rng.For(seed, Property.WeekOf(day), SaltWeek);
            int left = rng.NextInt(WeekMin, WeekMax + 1), today = (day - 1) % 7;
            for (int d = 0; d < 7; d++)
            {
                bool visit = rng.NextInt(0, 7 - d) < left;
                if (visit) left--;
                if (d == today) return visit ? Rng.For(seed, day, SaltWeek + 1).NextInt(0, customers) : -1;
            }
            return -1;
        }

        /// <summary>Servis rafı: bir dükkânda aynı anda bekleyebilecek saat (saatçi tezgâhı rafı büyütür).</summary>
        public const int ShelfCapacity = 4;
        public const int BenchShelfBonus = 2;

        /// <summary>Adil ücret: usta bedelinin bu katı (küçük bir kazanç; asıl para saat alım satımında) (en az iş başına taban ücret).</summary>
        public const double FeeRate = 1.25;
        /// <summary>Tarife (pazarlıkta istenebilecek en yüksek): adil ücretin bu katı.</summary>
        public const double TariffRate = 1.2;
        /// <summary>Müşterinin gözden çıkardığı en yüksek ücret: adil ücretin bu aralıkta bir katı.</summary>
        public const double ReserveMin = 0.9, ReserveMax = 1.15;
        /// <summary>Bakım başına taban ücret (Repairs.All sırasıyla: temizlik, pasta-polisaj, kayış, tamir).</summary>
        private static readonly long[] MinFees = { 50, 80, 95, 120 };
        /// <summary>Hangi bakımın ne sıklıkla istendiği (Repairs.All sırasıyla).</summary>
        private static readonly int[] WorkWeights = { 40, 22, 25, 13 };
        public const double SecondWorkChance = 0.3;

        /// <summary>Gecikmede müşterinin ücretten kestiği.</summary>
        public const double LateDiscount = 0.2;
        /// <summary>Müşteri en çok bu kadar kez "yarına kalsın"a razı olur.</summary>
        public const int MaxDelays = 2;
        /// <summary>Kapalı dükkâna bu kadar kez gelen müşteri saatini almaktan vazgeçmez ama bir daha gelmez.</summary>
        public const int MaxClosedVisits = 3;
        public const int LateReputation = 1;
        public const int ReturnReputation = 2;
        public const int OnTimeReputation = 1;

        /// <summary>Ustalık bonusu bu kadar ve üstüyse müşteri bahşiş bırakır.</summary>
        public const int TipCraft = 4;
        public const double TipShare = 0.1;

        /// <summary>"Yenisine bakar mısınız?" önerisinin tutma ihtimali (saati eskiyse daha çok).</summary>
        public const double UpsellBase = 0.3;
        public const double UpsellWorn = 0.25;
        public const double UpsellBroken = 0.1;

        public static int Capacity(bool hasBench) => ShelfCapacity + (hasBench ? BenchShelfBonus : 0);

        private static long MinFee(WatchDefect d)
        {
            int k = Repairs.KindIndex(d);
            return k >= 0 && k < MinFees.Length ? MinFees[k] : 100;
        }

        /// <summary>Bu işin adil ücreti (ustaya verilecek paranın 1,25 katı; iş başına bir taban ücretle).</summary>
        public static long FairFee(int work, WatchModel model)
        {
            if (model == null) return 0;
            long sum = 0;
            foreach (var r in Repairs.All)
                if (Repairs.Has(work, r.Defect))
                    sum += Math.Max(MinFee(r.Defect), Money.RoundNice(Repairs.Cost(r, model) * FeeRate));
            return sum;
        }

        /// <summary>Dükkânın tarifesi: pazarlıkta istenebilecek en yüksek ücret.</summary>
        public static long Tariff(long fair) => Money.RoundNice(fair * TariffRate);

        /// <summary>İşi ustaya vermenin bedeli.</summary>
        public static long MasterCost(int work, WatchModel model)
        {
            if (model == null) return 0;
            long sum = 0;
            foreach (var r in Repairs.All)
                if (Repairs.Has(work, r.Defect)) sum += Repairs.Cost(r, model);
            return sum;
        }

        /// <summary>İşi kendin yaparsan harcanan malzemelerin değeri.</summary>
        public static long SelfCost(int work, WatchModel model)
        {
            if (model == null) return 0;
            long sum = 0;
            int grade = Repairs.SupplyGrade(model);
            foreach (var r in Repairs.All)
                if (Repairs.Has(work, r.Defect)) sum += Repairs.SupplyPrice(r.Defect, grade);
            return sum;
        }

        /// <summary>
        /// Müşterinin istediği bakımlar: yapabildiklerin arasından bir (bazen iki) tane. canDo: o bakımın aleti var mı.
        /// Hiçbiri yapılamıyorsa 0.
        /// </summary>
        public static int RollWork(Rng rng, Func<WatchDefect, bool> canDo)
        {
            var defs = new List<WatchDefect>();
            var weights = new List<int>();
            for (int i = 0; i < Repairs.All.Count; i++)
            {
                var d = Repairs.All[i].Defect;
                if (!canDo(d)) continue;
                defs.Add(d);
                weights.Add(i < WorkWeights.Length ? WorkWeights[i] : 10);
            }
            if (defs.Count == 0) return 0;
            int first = rng.WeightedIndex(weights.ToArray());
            int work = (int)defs[first];
            if (defs.Count > 1 && rng.Chance(SecondWorkChance))
            {
                weights[first] = 0;
                int second = rng.WeightedIndex(weights.ToArray());
                work |= (int)defs[second];
            }
            return work;
        }

        /// <summary>Müşterinin saatinin durumu: sıfır değil (yıllardır kullanıyor).</summary>
        public static readonly int[] ConditionWeights = { 6, 26, 44, 24, 0 };

        /// <summary>Ne kadar sonra almak istediği (tamirde en az iki gün).</summary>
        public static int RollDueDays(Rng rng, int work)
        {
            int days = rng.NextInt(1, 4);
            if (Repairs.Has(work, WatchDefect.Bozuk)) days = Math.Max(2, days);
            return days;
        }

        /// <summary>Bakımın müşteri ağzından adı: "temizlik", "camın parlatılması"...</summary>
        public static string WorkText(int work)
        {
            var parts = new List<string>();
            foreach (var r in Repairs.All)
                if (Repairs.Has(work, r.Defect)) parts.Add(WorkPhrase(r.Defect));
            if (parts.Count == 0) return "bakım";
            if (parts.Count == 1) return parts[0];
            return string.Join(", ", parts.GetRange(0, parts.Count - 1).ToArray()) + " ve " + parts[parts.Count - 1];
        }

        private static string WorkPhrase(WatchDefect d)
        {
            switch (d)
            {
                case WatchDefect.Kirli: return "temizlik";
                case WatchDefect.Cizik: return "pasta-polisaj";
                case WatchDefect.KayisEski: return "kayış değişimi";
                case WatchDefect.Bozuk: return "tamir";
                default: return "bakım";
            }
        }

        /// <summary>"yarın", "2 gün sonra" (teslim günü için).</summary>
        public static string DueText(int dueDay, int today)
        {
            int d = dueDay - today;
            if (d <= 0) return "bugün";
            if (d == 1) return "yarın";
            return d + " gün sonra (" + DayEvents.WeekdayName(dueDay) + ")";
        }

        // ------------------------------------------------------------------
        //  Konuşmalar ({0}: ücret, {1}: saatin adı, {2}: ne zaman)
        // ------------------------------------------------------------------

        private static readonly string[] DirtyOpenings =
        {
            "Saatim çok kirlendi, kayışın arası kapkara. Bir temizlik yapar mısınız? {0} veririm.",
            "Bu {1} yıllardır hiç bakım görmedi. Güzelce temizlenir mi? {0} olur mu?",
            "Camın içi buğulanmış gibi, her yeri toz. Bir bakım lazım. {0} diyorum.",
        };

        private static readonly string[] ScratchOpenings =
        {
            "Camı ve kasası çizik içinde kaldı. Polisajla toparlanır mı? {0} veririm.",
            "Kapıya çarptım, kasa çizildi. Eski parlaklığına döner mi usta? {0} olur mu?",
            "Bu çizikler canımı sıkıyor. Bir pasta-polisaj yapar mısınız? {0} düşündüm.",
        };

        private static readonly string[] StrapOpenings =
        {
            "Kayışı dağıldı, deri lime lime. Yenisini takar mısınız? {0} veririm.",
            "Kordonun pimi gevşedi, iki kere düşürdüm. Kayışı değişsin. {0} yeter mi?",
            "Kayış terden çürüdü usta. Yenisi takılır mı? {0} diyorum.",
        };

        private static readonly string[] BrokenOpenings =
        {
            "Saatim durdu usta. Babamın hatırası, tamir edebilir misiniz? {0} veririm.",
            "Bu {1} bir sabah çalışmayı bıraktı. Pil değil, baktırdım. Tamir olur mu? {0} düşündüm.",
            "Saat geri kalıyor, sonra da tamamen durdu. Makineye bakar mısınız? {0} olur mu?",
        };

        private static readonly string[] DueLines =
        {
            " {2} uğrar alırım.",
            " {2} alabilir miyim?",
            " Acelem yok, {2} gelirim.",
        };

        private static readonly string[] DropDeal =
        {
            "Tamam usta, emanetiniz olsun. {2} gelirim.",
            "Anlaştık! Fişimi aldım, {2} uğrarım.",
            "Size güveniyorum. {2} görüşürüz!",
        };

        private static readonly string[] ReadyGreetings =
        {
            "Merhaba usta, saatimi almaya geldim. Hazır mı?",
            "Selamlar! Bugün teslim demiştiniz, saatim hazır mı?",
            "Geldim usta! Merakla bekliyorum, nasıl oldu?",
        };

        private static readonly string[] LateGreetings =
        {
            "Yine geldim usta. Bu sefer hazırdır umarım?",
            "Dün de gelmiştim... Saatim hazır mı artık?",
            "Bakın, bu kaçıncı gelişim. Saatimi alabilecek miyim?",
        };

        private static readonly string[] DeliveredLines =
        {
            "Eline sağlık usta, pırıl pırıl olmuş!",
            "Vay be, ilk günkü gibi! Teşekkürler.",
            "Harika olmuş, bundan sonra hep size getiririm.",
        };

        private static readonly string[] TipLines =
        {
            "Bu ne güzellik! Şu da çayınıza olsun usta.",
            "İnanamıyorum, sıfır gibi olmuş! Üstü kalsın.",
            "Ellerinize sağlık, hak ettiniz. Bahşişiniz de benden!",
        };

        private static readonly string[] UpsellYes =
        {
            "Aslında... evet, bu saat de yaşlandı. Bir bakayım, neler var?",
            "Hı, olabilir! Uzun zamandır yenisini düşünüyordum.",
            "Teklif fena değil. Göster bakalım vitrinde neler var.",
        };

        private static readonly string[] UpsellNo =
        {
            "Yok usta, bu saat daha beni gömer!",
            "Sağ olun, bu saati bırakamam. Babadan kalma.",
            "Şimdilik bu yeter, belki başka sefere.",
        };

        private static readonly string[] Goodbyes =
        {
            "Hayırlı işler usta, yine gelirim!",
            "Görüşmek üzere, kolay gelsin!",
            "Sağ olun, iyi günler!",
        };

        private static readonly string[] PostponeLines =
        {
            "Of... Peki, yarın gelirim. Ama ücretten biraz kırarsınız artık.",
            "Hazır değil mi? Bu işler böyle olmaz usta. Yarın son kez geliyorum!",
            "Söz vermiştiniz ama... Neyse, yarına. İndirim yaparsınız herhalde.",
        };

        private static readonly string[] ReturnLines =
        {
            "Bu kadar beklettiniz, hiçbir şey yapılmamış! Verin saatimi, başka yere götüreceğim.",
            "Ne zaman gelsem hazır değil. Saatimi geri alıyorum!",
            "Yazık, size güvenmiştim. Saatimi verin de gideyim.",
        };

        private static readonly string[] AngryLines =
        {
            "Bu son! Bir daha ertelemem, saatimi ya hazır ya olduğu gibi verin.",
            "Artık sabrım kalmadı usta. Ya şimdi ya hiç!",
        };

        private static readonly string[] CounterLines =
        {
            "Biraz tuzlu geldi usta. {0} olsun.",
            "Çarşıdaki usta daha ucuza yapıyordu. {0} olmaz mı?",
            "Peki, biraz çıkayım: {0}.",
            "Bir bakım için çok değil mi? {0} vereyim.",
        };

        private static readonly string[] InsultedLines =
        {
            "O paraya yeni saat alırım! {0}.",
            "Usta, altın mı kaplayacaksınız? {0}, o kadar.",
            "Bu fiyat bakım değil, soygun! {0} veririm.",
        };

        private static readonly string[] HalfwayLines =
        {
            "Ortası olsun: {0}, hemen bırakayım.",
            "{0} derseniz saat sizde.",
            "Hadi {0}'de buluşalım, iş bitsin.",
        };

        private static readonly string[] CeilingLines =
        {
            "Bakıma bundan fazlasını veremem: {0}.",
            "Son sözüm {0}.",
        };

        private static readonly string[] LeaveLines =
        {
            "Bu fiyata başka yere götürürüm, kusura bakmayın.",
            "Saatimi alıp gidiyorum, iyi günler.",
            "Pazarlıktan yoruldum, başka saatçi bulurum.",
        };

        private static readonly string[] RejectedLines =
        {
            "Peki, başka bir saatçiye götürürüm.",
            "Yapmıyorsanız bir bildiğiniz vardır. İyi günler.",
        };

        /// <summary>Servis pazarlığında söylenenler (alıcı satırlarının yerine); bu türde özel satır yoksa null.</summary>
        public static IReadOnlyList<string> Lines(LineKind kind)
        {
            switch (kind)
            {
                case LineKind.BuyerCounter: return CounterLines;
                case LineKind.BuyerInsulted: return InsultedLines;
                case LineKind.BuyerHalfway: return HalfwayLines;
                case LineKind.BuyerCeiling: return CeilingLines;
                case LineKind.BuyerLeaves: return LeaveLines;
                case LineKind.BuyerRejected: return RejectedLines;
                default: return null;
            }
        }

        public static string Opening(Rng talk, int work, long fee, string watch, int dueDay, int today)
        {
            string[] pool = Repairs.Has(work, WatchDefect.Bozuk) ? BrokenOpenings
                : Repairs.Has(work, WatchDefect.Cizik) ? ScratchOpenings
                : Repairs.Has(work, WatchDefect.KayisEski) ? StrapOpenings
                : DirtyOpenings;
            string line = string.Format(talk.Pick(pool), Money.Format(fee), watch ?? "");
            return line + string.Format(talk.Pick(DueLines), "", "", DueWords(dueDay, today));
        }

        /// <summary>Müşterinin ağzından teslim günü: "yarın", "iki gün sonra", "cuma günü".</summary>
        private static string DueWords(int dueDay, int today)
        {
            int d = dueDay - today;
            if (d <= 1) return "yarın";
            if (d == 2) return "iki gün sonra";
            return DayEvents.WeekdayName(dueDay).ToLowerInvariant() + " günü";
        }

        public static string DropDealLine(Rng talk, int dueDay, int today) =>
            string.Format(talk.Pick(DropDeal), "", "", DueWords(dueDay, today));

        public static string Greeting(Rng talk, ServiceJob job) =>
            job.delays >= MaxDelays ? talk.Pick(AngryLines) : job.delays > 0 ? talk.Pick(LateGreetings) : talk.Pick(ReadyGreetings);

        public static string DeliveredLine(Rng talk, bool tip) => talk.Pick(tip ? TipLines : DeliveredLines);
        public static string UpsellYesLine(Rng talk) => talk.Pick(UpsellYes);
        public static string UpsellNoLine(Rng talk) => talk.Pick(UpsellNo);
        public static string GoodbyeLine(Rng talk) => talk.Pick(Goodbyes);
        public static string PostponeLine(Rng talk) => talk.Pick(PostponeLines);
        public static string ReturnLine(Rng talk) => talk.Pick(ReturnLines);

        /// <summary>Müşteri teslimden sonra yeni saate bakmaya razı olur mu (saati eskiyse, tamir gördüyse daha çok)?</summary>
        public static double UpsellChance(ServiceJob job)
        {
            if (job == null || job.watch == null) return 0;
            double c = UpsellBase;
            if (job.watch.Condition <= WatchCondition.Yipranmis) c += UpsellWorn;
            if (Repairs.Has(job.work, WatchDefect.Bozuk)) c += UpsellBroken;
            return Math.Min(0.8, c);
        }
    }
}
