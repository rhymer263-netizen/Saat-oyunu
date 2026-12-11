using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Dedenin kayıp saati görevinin adımları.</summary>
    public enum HeirloomStep
    {
        None = 0,      // henüz başlamadı
        Notebook = 1,  // dedenin defteri bulundu, Rahmi Usta'dan haber bekleniyor
        Flea = 2,      // bit pazarında Kerem'e sorulacak
        Fair = 3,      // fuarda Rüştü Bey'e sorulacak
        Auction = 4,   // saat mezata düşecek (heirloomDay)
        Buyer = 5,     // mezat kaçtı: saati alan kişiden geri satın alınacak
        Repair = 6,    // saat elde: atölyede bakımı yapılacak
        Done = 7,      // saat onarıldı, müze duvarının başköşesinde
    }

    /// <summary>
    /// Dedenin kayıp saati: dükkân deden Nihat Usta'dan kalma; onun ay fazlı Shortines'i yıllar önce zor günde
    /// satılmış. İpuçları eski kalfası Rahmi Usta, bit pazarındaki Kerem ve fuardaki koleksiyoner Rüştü Bey üzerinden
    /// gelir; saat sonunda mezata düşer. Bulunan saat atölyede onarılınca müze duvarına asılır ve hikâye biter (oyun
    /// sürer).
    /// </summary>
    public static class Heirloom
    {
        public const string ModelId = "t3_shortines_ayfazi";
        public const string Serial = "NT-1962-0417";
        public const string Engraving = "N.T. 17.04.1962 · Zaman sabredenindir";
        public const string Grandfather = "Nihat Usta";

        public const int NotebookDay = 4;       // defter bu gün bulunur
        public const int RahmiDelay = 3;        // defterden kaç gün sonra Rahmi Usta uğrar
        public const int AuctionDelayMin = 2, AuctionDelayMax = 4;
        public const double StartRate = 0.3;    // mezatta açılış: değerin %30'u
        public const double RivalMin = 1.1, RivalMax = 1.4;
        public const double BuyerPremium = 1.5; // mezatı kaçırırsan saati alan bu kadar ister
        public const int Reputation = 20;
        public const int Prestige = 12;         // müze duvarında başköşe

        public const WatchCondition Condition = WatchCondition.Yipranmis;
        public const int Defects = (int)(WatchDefect.Bozuk | WatchDefect.Kirli | WatchDefect.Cizik);

        public static WatchModel Model => Catalog.Get(ModelId);

        /// <summary>Mezattaki hâliyle değeri (bozuk, kirli, çizik).</summary>
        public static long LotValue => Catalog.MarketValue(Model, Condition, Defects);

        /// <summary>Dedenin saati (yeni bir kopya; id verilmez).</summary>
        public static WatchItem MakeWatch(int day, long price) => new WatchItem
        {
            modelId = ModelId,
            condition = (int)Condition,
            defects = Defects,
            purchasePrice = price,
            acquiredDay = day,
            serial = Serial,
            verified = true,
        };

        // =====================================================================
        //  Haberler ve günlük
        // =====================================================================

        public const string NotebookTitle = "DEDENİN DEFTERİ";
        public const string NotebookBody =
            "Arka odadaki tozlu çekmecede deden Nihat Usta'nın deri kaplı defterini buldun. Son sayfada titrek bir yazı var: " +
            "\"Ay fazlı Shortines'imi 94 kışında, en darda kaldığım gün elden çıkardım. Seri no " + Serial +
            ". Bir gün geri alacağım.\" Alamamış... Belki sen bulursun. Defterde eski kalfası Rahmi Usta'nın adı da geçiyor.";

        public const string RahmiTitle = "RAHMİ USTA UĞRADI";
        public const string RahmiBody =
            "Dedenin eski kalfası Rahmi Usta dükkâna uğradı, defteri görünce gözleri doldu: \"O saati Sahaf Nuri almıştı. " +
            "Nuri rahmetli oldu ama torunu Kerem bit pazarında tezgâh açıyor. Ona sor, belki bir iz vardır.\"";

        public const string FleaName = "Kerem";
        public const string FleaRole = "Sahaf Nuri'nin torunu";
        public const string FleaPrompt =
            "Tezgâhında eski kitaplar ve plaklar var. Dedenin saatini, Sahaf Nuri'yi sorabilirsin.";
        public const string FleaAnswer =
            "Kerem dedesinin kayıt defterini karıştırdı: \"Buldum! Dedem o saati 2003'te saat fuarında Rüştü Bey'e satmış. " +
            "Rüştü Bey hâlâ her fuarda Koleksiyoner Masası'nda oturur, ona sor.\"";

        public const string FairName = "Rüştü Bey";
        public const string FairRole = "emekli koleksiyoner";
        public const string FairPrompt =
            "Koleksiyoner Masası'nın başında, elinde büyüteç, kırk yıllık koleksiyoner. Dedenin saatini sorabilirsin.";

        public static string FairAnswer(int auctionDay) =>
            "Rüştü Bey saati hemen hatırladı: \"Ah, o ay fazı! Geçen kış paraya sıkışınca bir mezatçıya verdim, çok pişmanım. " +
            "Duyduğuma göre " + Calendar.DateText(auctionDay) + " günü Zaman Mezat'ta satışa çıkacak. Seri numarası " + Serial +
            ". Çalışmıyor ama aslı sağlam, kaçırma!\"";

        public static string AuctionNewsBody =>
            "Zaman Mezat'ta bugün seri numarası " + Serial + " olan ay fazlı bir Shortines var: dedenin saati! Telefondan mezatı aç, " +
            "kaçırma.";

        public static string BuyerBody(string buyer, long price) =>
            "Dedenin saatini mezatta " + buyer + " aldı. Hikâyeyi duyunca yumuşadı: \"Dedenin hatırına " + Money.Format(price) +
            "'ye sana veririm.\" Teklif Zaman Mezat'ta duruyor.";

        public const string WonText =
            "Dedenin saati yıllar sonra yuvasına döndü! Ama çalışmıyor, kadranı kirli, camı çizik. Vitrin'deki DEDENİN SAATİ kartından " +
            "bakıma al, onu eski günlerine döndür.";

        public const string DoneTitle = "DEDENİN SAATİ YUVASINDA";

        public static string DoneBody =>
            "Nihat Usta'nın ay fazlı Shortines'i yeniden tıkırdıyor. Müze duvarının başköşesine astın; çarşı bu hikâyeyi konuşuyor. " +
            "İtibar +" + Reputation + ".";

        public const string EndingTitle = "Dedenin Saati";

        public static readonly string[] EndingParagraphs =
        {
            "Arka kapağı kapattığında tik takları bütün dükkâna yayıldı. Kapağın içindeki kazıma yıllar sonra yine ışığa çıktı: \"" +
            Engraving + "\"",
            "O akşam Rahmi Usta, Kerem ve Rüştü Bey dükkâna geldi. Çay demlendi, Nihat Usta'nın hikâyeleri bir bir anlatıldı. " +
            "Saat artık müze duvarının başköşesinde; satılık değil.",
            "Dedenin dükkânı yine çarşının en güvenilir saatçisi. Hikâye burada bitiyor ama dükkân açık: oyuna devam edebilirsin.",
        };

        /// <summary>Görevin günlükteki adımları (tamamlananlar ve şu anki).</summary>
        public static List<string> Journal(HeirloomStep step)
        {
            var list = new List<string>();
            if (step >= HeirloomStep.Notebook) list.Add("Dedenin defterini buldun: ay fazlı Shortines'ini (" + Serial + ") 94 kışında satmış.");
            if (step >= HeirloomStep.Flea) list.Add("Rahmi Usta: saati Sahaf Nuri almış; torunu Kerem bit pazarında.");
            if (step >= HeirloomStep.Fair) list.Add("Kerem: Nuri saati 2003'te fuarda koleksiyoner Rüştü Bey'e satmış.");
            if (step >= HeirloomStep.Auction) list.Add("Rüştü Bey: saati bir mezatçıya vermiş; Zaman Mezat'ta satışa çıkacak.");
            if (step >= HeirloomStep.Repair) list.Add("Dedenin saati elinde!");
            if (step >= HeirloomStep.Done) list.Add("Saat onarıldı ve müze duvarının başköşesinde.");
            return list;
        }

        public static string StepTitle(HeirloomStep step)
        {
            switch (step)
            {
                case HeirloomStep.Notebook: return "Rahmi Usta'dan haber bekle";
                case HeirloomStep.Flea: return "Bit pazarında Kerem'e sor";
                case HeirloomStep.Fair: return "Fuarda Rüştü Bey'e sor";
                case HeirloomStep.Auction: return "Mezatta dedenin saatini al";
                case HeirloomStep.Buyer: return "Saati alan kişiden geri al";
                case HeirloomStep.Repair: return "Atölyede saati onar";
                case HeirloomStep.Done: return "Dedenin saati yuvasında";
                default: return "";
            }
        }
    }
}
