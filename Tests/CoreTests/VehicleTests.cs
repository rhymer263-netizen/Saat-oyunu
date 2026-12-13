using System;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Vasıtaların işleri: park, müşteri yorumu, yat partisi, yattaki vitrin, Cenevre fuarı.</summary>
        private static void TestVehicleJobs()
        {
            var ferari = Cars.Get("ferari_f12");
            var meybah = Cars.Get("mersedis_s680");
            var yat = Cars.Get("sansiker_75");
            var heli = Cars.Get("agustos_av109");

            // ---------------- Park
            var g = ShopGame.NewGame(91);
            g.DebugAddMoney(200_000_000);
            Check(!g.ParkCar(ferari.Id, 0).Ok, "Olmayan araba park edilmez");
            Check(g.BuyCar(ferari.Id).Ok && g.ParkRichChance == 0, "Garajdaki araba kapıya etki etmez");
            Check(g.ParkCar(ferari.Id, 0).Ok && ShopGame.ParkedCarAt(g.ActiveShop) == ferari, "Kapıya park edildi");
            Check(Math.Abs(g.ParkRichChance - Vehicles.ParkRichChance(ferari)) < 1e-9 && g.ParkRichChance > 0.04, "Park zengin müşteri şansı");
            Check(!g.ParkCar(ferari.Id, 0).Ok && !g.ParkCar(ferari.Id, 7).Ok, "Aynı yere ya da olmayan dükkâna park olmaz");
            Check(g.BuyCar(yat.Id).Ok && !g.ParkCar(yat.Id, 0).Ok, "Yat kapıya park edilmez");
            var r = Reload(g);
            Check(ShopGame.ParkedCarAt(r.ActiveShop) == ferari, "Park kayıtta");
            r.State.shops[0].parkedCar = heli.Id;
            r.State.Normalize();
            Check(r.State.shops[0].parkedCar == null, "Geçersiz park kayıtta temizlenir");
            Check(g.UnparkCar(ferari.Id).Ok && g.ParkRichChance == 0 && !g.UnparkCar(ferari.Id).Ok, "Garaja çekildi");
            Check(g.ParkCar(ferari.Id, 0).Ok && g.SellCar(ferari.Id).Ok && ShopGame.ParkedCarAt(g.ActiveShop) == null,
                "Satılan araba kapıdan kalkar");

            // ---------------- Müşteri yorumu: kapıda Meybah varken müşterilerin bir kısmı laf atar
            var c = ShopGame.NewGame(95);
            c.DebugAddMoney(100_000_000);
            c.BuyCar(meybah.Id);
            c.ParkCar(meybah.Id, 0);
            int total = 0, remarks = 0;
            bool lineOk = true;
            for (int d = 0; d < 20; d++)
            {
                c.StartDay();
                int guard = 0;
                while (c.Phase == DayPhase.Open && guard++ < 500)
                {
                    var n = c.Current;
                    if (n != null && n.IsOpen)
                    {
                        total++;
                        if (n.Customer.Vehicle != null)
                        {
                            remarks++;
                            if (n.Customer.Vehicle != meybah) lineOk = false;
                            if (!n.TryOn && !n.Line.Contains("Meybah")) lineOk = false;
                        }
                        c.Reject();
                    }
                    else if (!c.NextCustomer().Ok) break;
                }
                if (c.Phase == DayPhase.Open) c.CloseDay();
                c.AdvanceToNextDay();
            }
            Check(remarks > 0 && remarks < total * 0.6, "Müşterilerin bir kısmı arabaya laf atar: " + remarks + "/" + total);
            Check(lineOk, "Laf müşterinin cümlesinde, doğru arabayla");
            Check(Vehicles.RemarkWillingness(meybah) > Vehicles.RemarkWillingness(Cars.Get("tofus_sahin")) &&
                  Vehicles.RemarkWillingness(heli) <= Vehicles.MaxRemarkWillingness && Vehicles.RemarkAsk(heli) <= Vehicles.MaxRemarkAsk,
                "Laf etkisi prestijle artar, sınırlı");

            // ---------------- Yat partisi
            var p = ShopGame.NewGame(92);
            var twin = ShopGame.NewGame(92);
            foreach (var x in new[] { p, twin })
            {
                x.DebugAddMoney(100_000_000);
            }
            Check(!p.ThrowParty().Ok, "Yatsız parti olmaz");
            p.BuyCar(yat.Id);
            twin.BuyCar(yat.Id);
            long money = p.State.money;
            int rep = p.State.reputation;
            Check(p.ThrowParty().Ok && p.State.money == money - Vehicles.PartyCost && p.State.reputation == rep + Vehicles.PartyReputation,
                "Parti verildi: para gitti, itibar geldi");
            Check(!p.ThrowParty().Ok && p.PartyWait == Vehicles.PartyCooldown, "Parti haftada bir");
            twin.DebugAddReputation(Vehicles.PartyReputation);
            twin.DebugAddMoney(-Vehicles.PartyCost);
            SkipDay(p);
            SkipDay(twin);
            Check(p.PartyToday && !twin.PartyToday, "Ertesi gün partinin etkisi");
            p.StartDay();
            twin.StartDay();
            Check(p.State.customersToday == twin.State.customersToday + Vehicles.PartyExtraCustomers, "Partiden sonra fazladan müşteri");
            if (p.State.inventory.Count > 0)
            {
                if (p.Current != null && p.Current.IsOpen) p.Reject();
                p.NextCustomer();
                Check(p.Current != null && p.Current.Customer.Celebrity != null, "Partide tanışılan ünlü uğrar");
            }
            SkipDay(p);
            Check(!p.PartyToday, "Parti etkisi bir gün sürer");

            // ---------------- Yattaki vitrin (Bodrum sezonu)
            var y = ShopGame.NewGame(93);
            y.DebugAddMoney(100_000_000);
            Check(y.State.inventory.Count >= 2, "Başlangıçta tezgâhta saat var");
            int wid = y.State.inventory[0].id;
            Check(!y.SendToYacht(wid).Ok, "Yatsız vitrin olmaz");
            y.BuyCar(yat.Id);
            Check(y.SendToYacht(wid).Ok && y.State.yachtStock.Count == 1 && y.State.inventory.All(w => w.id != wid), "Saat yata kondu");
            Check(!y.SellCar(yat.Id).Ok, "Yatta saat varken yat satılmaz");
            var ry = Reload(y);
            Check(ry.State.yachtStock.Count == 1 && ry.State.nextWatchId > wid, "Yattaki vitrin kayıtta");
            Check(y.BringFromYacht(wid).Ok && y.State.yachtStock.Count == 0 && !y.BringFromYacht(wid).Ok, "Saat yattan indi");

            // Sezon dışı (Şubat): satılmaz
            y.State.day = Calendar.FirstDayOfMonth(0) + 1;
            Check(!Vehicles.IsBodrumSeason(y.State.day), "Şubat sezon dışı");
            foreach (var w in y.State.inventory.Where(w => !w.IsBroken && !w.fake).Take(Vehicles.YachtCapacity).ToList()) y.SendToYacht(w.id);
            int onYacht = y.State.yachtStock.Count;
            Check(onYacht > 0 && !y.SendToYacht(-1).Ok, "Yattaki vitrin dolu ya da saat yok");
            for (int d = 0; d < 5; d++) SkipDay(y);
            Check(y.State.yachtStock.Count == onYacht && y.State.yachtLog.Count == 0, "Sezon dışında turist yok");

            // Haziran: turistler alır, rapor tutar
            y.State.day = Calendar.FirstDayOfMonth(4) + 1;
            Check(Vehicles.IsBodrumSeason(y.State.day) && Calendar.MonthName(y.State.day) == "Haziran", "Haziran sezonda");
            bool balanced = true;
            long before = y.State.money;
            for (int d = 0; d < 15 && y.State.yachtStock.Count > 0; d++)
            {
                y.StartDay();
                long offset = y.State.money - ReportBalance(y.State.today);
                int guard = 0;
                while (y.Phase == DayPhase.Open && guard++ < 500)
                {
                    var n = y.Current;
                    if (n != null && n.IsOpen) y.Reject();
                    else if (!y.NextCustomer().Ok) break;
                }
                if (y.Phase == DayPhase.Open) y.CloseDay();
                // kira ve maaş gün sonunda düşer: dengeyi onlarsız ölç
                if (y.State.money - ReportBalance(y.State.today) != offset) balanced = false;
                y.AdvanceToNextDay();
            }
            Check(y.State.yachtStock.Count < onYacht && y.State.yachtLog.Count > 0, "Sezonda yattaki saatler satılır: " + y.State.yachtLog.Count);
            Check(balanced, "Yat satışları rapora yazılır");

            // ---------------- Cenevre fuarı (helikopter, cumartesi)
            var h = ShopGame.NewGame(94);
            h.DebugAddMoney(300_000_000);
            Check(!h.FlyToGeneva().Ok, "Helikoptersiz Cenevre yok");
            h.BuyCar(heli.Id);
            if (Vehicles.IsGenevaDay(h.State.day)) SkipDay(h);
            Check(!h.GenevaToday && !h.FlyToGeneva().Ok, "Cumartesi dışında uçulmaz");
            for (int d = 0; d < 7 && !Vehicles.IsGenevaDay(h.State.day); d++) SkipDay(h);
            Check(h.GenevaToday && !h.AtGeneva, "Cumartesi Cenevre günü");
            money = h.State.money;
            Check(h.FlyToGeneva().Ok && h.AtGeneva && h.State.money == money - Vehicles.GenevaFuel, "Cenevre'ye uçuldu");
            var offers = h.State.genevaOffers;
            Check(offers.Count == Vehicles.GenevaOffers && offers.All(o => o.Model.Tier >= WatchTier.Luks), "Fuarda lüks saatler");
            Check(!h.FlyToGeneva().Ok, "Aynı gün iki kez uçulmaz");
            h.State.inventory.Clear();
            var first = offers[0];
            Check(h.BuyGenevaOffer(0).Ok && first.sold && h.State.inventory.Any(w => w.modelId == first.modelId), "Cenevre'den saat alındı");
            Check(!h.BuyGenevaOffer(0).Ok && !h.BuyGenevaOffer(99).Ok, "Satılan ya da olmayan saat alınmaz");
            var rh = Reload(h);
            Check(rh.AtGeneva && rh.State.genevaOffers.Count == Vehicles.GenevaOffers && rh.State.genevaOffers[0].sold, "Fuar kayıtta");
            SkipDay(h);
            Check(!h.AtGeneva && !h.BuyGenevaOffer(1).Ok, "Ertesi gün fuar bitti");
        }
    }
}
