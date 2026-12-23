using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Sarı Site "Vasıta": araba alıp satma, prestij, ilk alış itibarı, kayıt ve rapor.</summary>
        private static void TestCars()
        {
            // Liste: 11 araba + 1 yat + 1 helikopter, ucuzdan pahalıya, prestij de artar; çizimi olan kimlikler tekil
            Check(Cars.All.Count == 13, "On üç vasıta: " + Cars.All.Count);
            Check(Cars.All.Count(c => c.IsBoat) == 1 && Cars.All.Count(c => c.IsHeli) == 1 && Cars.All[Cars.All.Count - 1].IsHeli,
                "Bir yat, bir helikopter (en pahalısı)");
            Check(Cars.All.Select(c => c.Id).Distinct().Count() == Cars.All.Count, "Araba kimlikleri tekil");
            for (int i = 1; i < Cars.All.Count; i++)
                Check(Cars.All[i].Price > Cars.All[i - 1].Price && Cars.All[i].Prestige > Cars.All[i - 1].Prestige,
                    "Arabalar sıralı: " + Cars.All[i].Id);
            Check(Cars.All.All(c => c.ResalePrice < c.Price && c.ResalePrice > 0), "İkinci el ucuz");
            // İlan sayfası: her vasıtanın 5 fotoğrafı ve haritadaki küçük resmi dosyada olmalı.
            string carRoot = OnboardingTests.Root();
            if (carRoot != null)
                foreach (var c in Cars.All)
                {
                    string art = System.IO.Path.Combine(carRoot, "Assets/Resources/Art");
                    Check(System.IO.File.Exists(System.IO.Path.Combine(art, "Cars/" + c.Id + ".png")), "Haritadaki araba resmi var: " + c.Id);
                    for (int i = 0; i < Cars.PhotoCount; i++)
                    {
                        string photo = System.IO.Path.Combine(art, c.Photo(i) + ".jpg");
                        Check(System.IO.File.Exists(photo) && System.IO.File.Exists(photo + ".meta"), "İlan fotoğrafı var: " + c.Photo(i));
                    }
                }
            // Diğer sekmeler: her semtin 6 dükkân fotoğrafı, 5 yıldız + 2 temizlikçi fotoğrafı (arka ve ön parça).
            if (carRoot != null)
            {
                var need = new List<string>();
                foreach (var d in Districts.All)
                    foreach (var k in new[] { "open", "closed", "evening", "empty", "inside", "night" }) need.Add(d.Id + "_" + k + ".jpg");
                foreach (var k in new[] { "t1", "t2", "t3", "t4", "t5", "c1", "c2" })
                {
                    need.Add("staff_" + k + ".jpg");
                    need.Add("staff_" + k + "_front.png");
                }
                foreach (var f in need)
                {
                    string file = System.IO.Path.Combine(carRoot, "Assets/Resources/Art/Site", f);
                    Check(System.IO.File.Exists(file) && System.IO.File.Exists(file + ".meta"), "Sarı Site resmi var: " + f);
                }
            }
            Check(Cars.RichChance(0) == 0 && Cars.RichChance(10_000) == Cars.MaxRichChance, "Zengin şansının sınırı");
            Check(Cars.RichChance(Cars.TotalPrestige(Cars.All.Select(c => c.Id))) <= Cars.MaxRichChance, "Tüm garaj sınırda");

            var g = ShopGame.NewGame(77);
            var cheap = Cars.All[0];
            var pricey = Cars.All[2];
            Check(!g.BuyCar(pricey.Id).Ok && g.State.cars.Count == 0, "Para yetmezse alınmaz");
            Check(!g.BuyCar("yok_boyle").Ok, "Olmayan ilan");

            g.DebugAddMoney(50_000_000);
            long offset = g.State.money - ReportBalance(g.State.today);
            long money = g.State.money;
            int rep = g.State.reputation;
            Check(g.BuyCar(cheap.Id).Ok, "Tofuş alındı");
            Check(g.State.money == money - cheap.Price, "Parası düştü");
            Check(g.State.reputation == rep + cheap.FirstBuyReputation, "İlk alışta itibar");
            Check(g.OwnsCar(cheap.Id) && g.CarPrestige == cheap.Prestige, "Garaj prestiji");
            Check(!g.BuyCar(cheap.Id).Ok, "Aynı araba iki kez alınmaz");
            Check(g.CarRichChance > 0, "Araba zengin şansı verir");

            Check(g.BuyCar(pricey.Id).Ok && g.CarPrestige == cheap.Prestige + pricey.Prestige, "İkinci araba prestiji toplar");
            Check(g.State.money - ReportBalance(g.State.today) == offset, "Rapor alışta tutar");

            // Sat: %75 geri gelir, prestij gider; tekrar alınca itibar gelmez
            money = g.State.money;
            Check(g.SellCar(pricey.Id).Ok, "Satıldı");
            Check(g.State.money == money + pricey.ResalePrice && !g.OwnsCar(pricey.Id), "Satış parası");
            Check(g.CarPrestige == cheap.Prestige, "Satınca prestij gider");
            Check(!g.SellCar(pricey.Id).Ok, "Olmayan araba satılmaz");
            Check(g.State.money - ReportBalance(g.State.today) == offset, "Rapor satışta tutar");
            rep = g.State.reputation;
            Check(g.CarReputationOnBuy(pricey) == 0, "Tekrar alışta itibar yazmaz");
            Check(g.BuyCar(pricey.Id).Ok && g.State.reputation == rep, "Sat-al ile itibar kasılmaz");

            // Kayıt
            var r = Reload(g);
            Check(r.OwnsCar(cheap.Id) && r.OwnsCar(pricey.Id) && r.CarPrestige == g.CarPrestige, "Arabalar kayıtta");
            Check(r.CarReputationOnBuy(pricey) == 0 && r.CarReputationOnBuy(Cars.All[1]) > 0, "Geçmiş kayıtta");

            // Bozuk / eski kayıt: tanımsız ve tekrarlı kimlikler temizlenir, haber gelir
            var st = r.State;
            st.cars.Add("ucan_araba");
            st.cars.Add(cheap.Id);
            st.carHistory = null;
            st.saveVersion = 15;
            st.day = 5;
            int news = st.news.Count;
            st.Normalize();
            Check(st.cars.Count == 2 && st.cars.Distinct().Count() == 2, "Garaj temizlendi");
            Check(st.carHistory.Contains(cheap.Id) && st.carHistory.Contains(pricey.Id), "Garajdakiler geçmişe yazılır");
            Check(st.news.Count > news && st.news.Exists(n => n.title.Contains("VASITA")) && st.news.Exists(n => n.title.Contains("ŞEHİR")), "Vasıta haberi");
            var old = new GameState { saveVersion = 15, cars = null, carHistory = null };
            old.Normalize();
            Check(old.cars != null && old.cars.Count == 0 && old.carHistory != null, "Eski kayıtta boş garaj");
        }
    }
}
