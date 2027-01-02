using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SaatOyunu.App;
using SaatOyunu.Core;
using SaatOyunu.Views;
using UnityEngine;
using UnityEngine.UI;
using Place = SaatOyunu.Views.GameUI.Place;

namespace SaatOyunu.Tests
{
    /// <summary>
    /// Oyunun ekran görüntülerini alır: her sahne oyunu gereken güne getirir, ekrana gider, düğmelere "dokunur".
    /// Kullanım: dotnet run -c Release -- çıktı_klasörü [--genislik 1080] [--ekran 1080x2340] [sahne adları...]
    /// </summary>
    internal static class ScreenPreview
    {
        private static GameUI _ui;
        private static string _out;
        private static int _width = 1080;
        private static ShopGame G => GameController.Instance.Game;

        private static int Main(string[] argv)
        {
            var args = argv.ToList();
            string Opt(string name)
            {
                int i = args.IndexOf(name);
                if (i < 0) return null;
                string v = args[i + 1];
                args.RemoveRange(i, 2);
                return v;
            }
            _width = int.Parse(Opt("--genislik") ?? "1080");
            var size = (Opt("--ekran") ?? "1080x2340").Split('x').Select(int.Parse).ToArray();
            UnityEngine.Screen.width = size[0];
            UnityEngine.Screen.height = size[1];
            UnityEngine.Screen.safeArea = size[1] > size[0] * 2 ? new Rect(0f, 50f, size[0], size[1] - 140f) : new Rect(0f, 0f, size[0], size[1]);
            _out = args.Count > 0 ? args[0] : ".";
            Directory.CreateDirectory(_out);
            string root = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(root, "Assets", "Resources"))) root = Path.GetDirectoryName(root);
            Lite.ArtRoot = Path.Combine(root, "Assets", "Resources");
            UnityEngine.Application.persistentDataPath = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "saat-ekran-" + Environment.ProcessId)).FullName;
            Tutorial.Enabled = false;

            var scenes = typeof(ScreenPreview).GetMethods(BindingFlags.Static | BindingFlags.NonPublic).Where(m => m.Name.StartsWith("Sahne_")).ToList();
            int bad = 0;
            new GameObject("SaatOyunu").AddComponent<GameController>();
            _ui = Object_.Find<GameUI>();
            foreach (var m in scenes)
            {
                string name = m.Name.Substring(6);
                if (args.Count > 1 && !args.Skip(1).Any(a => name.StartsWith(a, StringComparison.OrdinalIgnoreCase))) continue;
                try
                {
                    m.Invoke(null, null);
                }
                catch (TargetInvocationException e)
                {
                    bad++;
                    Console.WriteLine("HATA " + name + ": " + e.InnerException);
                }
            }
            Directory.Delete(UnityEngine.Application.persistentDataPath, true);
            return bad > 0 || Lite.Warnings > 0 ? 1 : 0;
        }

        // ------------------------------------------------------------------
        //  Yardımcılar

        private static class Object_
        {
            public static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
        }

        /// <summary>Oyunu verilen duruma getirir ve arayüzü ona bağlar.</summary>
        private static void Use(ShopGame g, Place place)
        {
            g.State.guideOn = false;
            foreach (var shop in g.State.shops) if (string.IsNullOrEmpty(shop.name)) shop.name = "Zaman Ustası";
            g.MarkNamePrompted();
            var c = GameController.Instance;
            typeof(GameController).GetMethod("SetGame", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c, new object[] { g });
            ((Action)typeof(GameController).GetField("GameReplaced", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(c))();
            _ui.GoTo(place);
            Lite.Frames(6f); // eski bildirimler kaybolsun
        }

        private static void Shot(string name)
        {
            Painter.Save(Path.Combine(_out, name + ".png"), _width);
            Console.WriteLine(name);
        }

        private static string TextOf(Component c) => string.Join(" ", c.GetComponentsInChildren<Text>().Select(t => t.text));

        /// <summary>Yazısında bu geçen ilk düğmeye dokunur.</summary>
        private static void Tap(string label, float wait = 1f, int nth = 0)
        {
            var b = _ui.GetComponentsInChildren<Button>().Where(x => TextOf(x).Contains(label)).Skip(nth).FirstOrDefault();
            if (b == null) throw new Exception("düğme yok: " + label);
            if (!b.interactable) throw new Exception("düğme kapalı: " + label);
            b.onClick.Invoke();
            Lite.Frames(wait);
        }

        /// <summary>Ekrandaki canlı sahne.</summary>
        private static T Play<T>() where T : MiniPlay => (T)_ui.GetComponentsInChildren<MiniStage>().First(x => x.Play is T).Play;

        /// <summary>Sahnenin (x,y) noktasına dokunur.</summary>
        private static void Poke(float x, float y, float wait = 1f)
        {
            var play = _ui.GetComponentsInChildren<MiniStage>().First().Play;
            play.PointerDown(x, y);
            play.PointerUp(x, y);
            Lite.Frames(wait);
        }

        private static bool Has(string label) => _ui.GetComponentsInChildren<Button>().Any(x => TextOf(x).Contains(label));

        /// <summary>Telefondaki uygulama simgesi (düğmenin kendisi yazısızdır).</summary>
        private static void OpenApp(string name)
        {
            var label = _ui.GetComponentsInChildren<Text>().First(t => t.text == name);
            label.transform.parent.GetComponentInChildren<Button>().onClick.Invoke();
            Lite.Frames(0.5f);
        }

        /// <summary>Ekrandaki en uzun listeyi kaydırır (0: baş, 1: son).</summary>
        private static void Scroll(float at)
        {
            var s = _ui.GetComponentsInChildren<ScrollRect>().Where(x => x.vertical).OrderByDescending(x => x.content.rect.height).FirstOrDefault();
            if (s == null) throw new Exception("liste yok");
            s.verticalNormalizedPosition = 1f - at;
            Lite.Frame(0.03f);
        }

        private static WatchItem Give(ShopGame g, string model, WatchCondition c = WatchCondition.CokIyi)
        {
            var w = new WatchItem { id = g.State.nextWatchId++, modelId = model, condition = (int)c, acquiredDay = g.State.day };
            w.purchasePrice = Math.Max(10, w.MarketValue / 2);
            w.listPrice = Math.Max(20, w.MarketValue);
            g.State.inventory.Add(w);
            return w;
        }

        private static void Fill(ShopGame g, params WatchTier[] tiers)
        {
            g.State.inventory.Clear();
            int i = 0;
            foreach (var t in tiers)
            {
                var models = Catalog.ModelsOfTier(t).Where(m => !m.Id.StartsWith("ozel")).ToList();
                Give(g, models[(i++ * 5 + 1) % models.Count].Id);
            }
        }

        private static void PassDay(ShopGame g)
        {
            ToEvening(g);
            g.AdvanceToNextDay();
        }

        private static void ToEvening(ShopGame g)
        {
            g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 500)
            {
                if (g.PendingChase != null) g.FinishChase(true);
                var n = g.Current;
                if (n != null && n.IsOpen) { if (!g.Reject().Ok && !g.ReturnServiceUnfinished().Ok) g.TakeBackWatch(); }
                else if (!g.NextCustomer().Ok) break;
            }
            if (g.Phase == DayPhase.Open) g.CloseDay();
        }

        private static bool Until(ShopGame g, Func<bool> when, int days = 90)
        {
            for (int i = 0; i < days; i++)
            {
                if (when()) return true;
                PassDay(g);
            }
            return when();
        }

        private static ShopGame Rich(int seed, bool factory, bool craft = true)
        {
            var g = ShopGame.NewGame(seed);
            g.DebugAddMoney(factory ? 90_000_000 : 6_000_000);
            g.DebugAddReputation(1350);
            foreach (var id in factory ? new[] { "carsi", "kadikoy", "bagdat", "nisantasi" } : new[] { "carsi", "kadikoy", "bagdat" }) g.RentShop(id);
            g.SwitchActiveShop(g.IndexOfShop(factory ? "nisantasi" : "bagdat"));
            if (craft) g.OpenSite(CraftSite.Atolye);
            if (factory) g.OpenSite(CraftSite.Fabrika);
            return g;
        }

        private static string[] Parts(ShopGame g)
        {
            foreach (var id in WatchParts.Donors) if (!g.State.soldModels.Contains(id)) g.State.soldModels.Add(id);
            var d = WatchParts.Donors.Select(Catalog.Get).Where(m => g.CanBuyPart(m) && m.Tier == WatchTier.OrtaSegment).OrderBy(m => m.BasePrice).First();
            return Enumerable.Repeat(d.Id, Crafting.PartCount).ToArray();
        }

        // ------------------------------------------------------------------
        //  Sahneler (adları dosya adıdır)

        private static void Sahne_dukkan()
        {
            var g = Rich(5, false, false);
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.Premium, WatchTier.Ekonomik, WatchTier.OrtaSegment);
            Use(g, Place.Shop);
            Shot("dukkan");
        }

        private static void Sahne_saatgram_alis()
        {
            // Akışta satılık gönderi ve satıcıyla yazışma
            for (int seed = 1; seed < 80; seed++)
            {
                var g = Rich(seed * 313, false, false);
                Fill(g, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.OrtaSegment);
                if (!Until(g, () => g.SocialListing != null && g.SocialListing.day == g.State.day && !g.SocialListing.watch.fake && g.SocialListing.watch.Model.Tier >= WatchTier.OrtaSegment, 25)) continue;
                while (g.State.inventory.Count > 3) g.State.inventory.RemoveAt(3);
                Use(g, Place.Phone);
                Shot("saatgram_alis_0_telefon");
                OpenApp("Saatgram");
                Shot("saatgram_alis_1_akis");
                Scroll(0.12f);
                Shot("saatgram_alis_1_akis_alt");
                Tap("MESAJ AT", 0.3f);
                Shot("saatgram_alis_2_yaziyor");
                Lite.Frames(2f);
                Tap(SocialTrade.AskLabels[(int)SocialAsk.Kadran], 2.5f);
                Shot("saatgram_alis_3_kadran");
                Tap(SocialTrade.AskLabels[(int)SocialAsk.Seri], 2.5f);
                Shot("saatgram_alis_4_seri");
                Tap("AL  ·", 3f);
                Shot("saatgram_alis_5_anlasma");
                return;
            }
            throw new Exception("satılık gönderi çıkmadı");
        }

        private static void Sahne_saatgram_satis()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var g = Rich(seed * 71, false, false);
                Fill(g, WatchTier.Premium, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.OrtaSegment);
                var w = g.State.inventory[0];
                SocialDeal deal = null;
                for (int d = 0; d < 12 && deal == null; d++)
                {
                    if (g.FindWatch(w.id) == null) break;
                    g.PostWatch(w.id);
                    PassDay(g);
                    deal = g.State.socialDeals.Find(x => !x.IsBuy && x.Talking && x.watchId == w.id);
                }
                if (deal == null) continue;
                Use(g, Place.Phone);
                _ui.Phone.OpenMessages();
                Lite.Frames(0.5f);
                Shot("saatgram_satis_1_kutu");
                Tap("@" + deal.who, 1f);
                Tap(Money.Format(g.SocialPrices(deal)[0]), 2.5f);
                Shot("saatgram_satis_2_pazarlik");
                return;
            }
            throw new Exception("alıcı çıkmadı");
        }

        private static void Sahne_kisa_filmler()
        {
            var g = Rich(97, false, false);
            Use(g, Place.Shop);
            foreach (var id in new[] { "sell", "furniture" })
            {
                var card = ClipCard.Open(((Component)_ui).transform, Clips.Get(id), "BENİ OYNAT", null);
                Lite.Frames(1f);
                Shot("kisa_film_" + id + "_1");
                Lite.Frames(3.6f);
                Shot("kisa_film_" + id + "_2");
                UnityEngine.Object.Destroy(card.gameObject);
                Lite.Frames(0.1f);
            }
        }

        private static void Sahne_film()
        {
            var g = Rich(97, false, false);
            if (!Until(g, () => { if (g.State.inventory.Count < 4) Fill(g, WatchTier.Premium, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.Luks); return g.FilmOffer != null; })) throw new Exception("film gelmedi");
            Use(g, Place.Shop);
            Shot("film_seti");
        }

        private static void Sahne_toplu()
        {
            var g = Rich(41, false);
            g.OrderCraft(CraftSite.Atolye, Parts(g), 1);
            if (!Until(g, () => g.BulkOffer != null)) throw new Exception("sipariş gelmedi");
            Use(g, Place.Shop);
            Shot("toplu_siparis_1_teklif");
            g.AcceptBulk();
            g.OrderForBulk();
            PassDay(g);
            PassDay(g);
            Use(g, Place.Workshop);
            Shot("toplu_siparis_2_atolye");
        }

        private static ShopGame Sunday(int seed)
        {
            var g = Rich(seed, true);
            Until(g, () => g.HallOpen && g.State.day > 6);
            Fill(g, WatchTier.Luks, WatchTier.Premium, WatchTier.Luks, WatchTier.Premium, WatchTier.Luks);
            g.State.inventory[2].fame = 22;
            g.State.inventory[2].fameNote = "Kordon dizisinde başrolün kolundaydı.";
            return g;
        }

        private static void Sahne_harita()
        {
            var g = Sunday(131);
            g.State.tower.stage = (int)TowerStage.Done;
            Use(g, Place.Map);
            Shot("harita");
            // En kalabalık hâli: fuar kurulu, her kapıda araba (fuar ile bit pazarı aynı güne gelmez)
            var cars = Cars.All.Where(c => c.Kind == VehicleKind.Car).ToList();
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                g.State.cars.Add(cars[i].Id);
                g.State.shops[i].parkedCar = cars[i].Id;
                g.State.employees.Add(new Employee { id = 900 + i, name = "Kemal", role = (int)EmployeeRole.Tezgahtar, shop = g.State.shops[i].districtId, stars = 4, look = 12 });
            }
            for (int d = 0; d < 400 && !g.FairOpen; d++) g.State.day++;
            Use(g, Place.Map);
            Shot("harita_dolu");
        }

        private static void Sahne_salon()
        {
            var g = Sunday(131);
            Use(g, Place.AuctionHall);
            Shot("mezat_salonu_1_giris");
            Scroll(0.62f);
            Shot("mezat_salonu_2_yildiz");
            Scroll(1f);
            Shot("mezat_salonu_3_kendi");
            Scroll(0f);
            Tap("SALONA GEÇ", 6f, 4);
            Shot("mezat_salonu_4_canli");
            for (int i = 0; i < 40 && !g.Auction.Finished; i++)
            {
                if (Has("PANKART KALDIR") && !g.Auction.PlayerLeads) Tap("PANKART KALDIR", 0.1f);
                Lite.Frames(1f);
                if (g.Auction.PlayerLeads && i > 3) { Shot("mezat_salonu_5_teklif"); break; }
            }
            Lite.Frames(14f);
            Shot("mezat_salonu_6_sonuc");
        }

        private static void Sahne_muzayede()
        {
            var g = Sunday(131);
            Use(g, Place.AuctionHall);
            Scroll(1f);
            Tap("MÜZAYEDE DÜZENLE", 0.5f);
            foreach (var w in g.State.inventory.Take(4).ToList()) Tap(w.Model.Name, 0.2f);
            Shot("kendi_muzayeden_1_secim");
            Tap("BAŞLAT", 7.4f);
            Shot("kendi_muzayeden_2_kursu");
            for (int lot = 0; lot < 4; lot++)
            {
                Lite.Frames(6f);
                Tap("SAT!", 1f);
                if (lot == 0) Shot("kendi_muzayeden_3_satildi");
                Tap(lot == 3 ? "MÜZAYEDEYİ KAPAT" : "SIRADAKİ SAAT", 1f);
            }
            Shot("kendi_muzayeden_4_sonuc");
        }

        private static void Sahne_telefon_mezat()
        {
            var g = Rich(9, false, false);
            PassDay(g);
            Fill(g, WatchTier.Premium, WatchTier.OrtaSegment);
            Use(g, Place.Phone);
            OpenApp("Canlı Mezat");
            Shot("telefon_mezat_1_liste");
            Tap("MEZATA KATIL", 7f);
            Shot("telefon_mezat_2_yayin");
        }

        /// <summary>Bakım, temizlik ve kovalamaca mini oyunları (açılış ve oynarken).</summary>
        private static void Sahne_emlak()
        {
            var g = Rich(5, true, false);
            g.Site(CraftSite.Fabrika).open = false; // semtinde dükkân var, kendisi satılık
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium);
            Use(g, Place.Phone);
            OpenApp("Sarı Site");
            Tap("Emlak");
            Shot("emlak_1_liste");
            Tap("Saat fabrikası");
            Shot("emlak_2_fabrika");
            Scroll(1f);
            Shot("emlak_2_fabrika_alt");
            Tap("Satın al");
            Shot("emlak_3_fabrikan");
            Scroll(1f);
            Shot("emlak_3_fabrikan_alt");
            Home();
        }

        private static void Sahne_emlak_kilitli()
        {
            var g = ShopGame.NewGame(9);
            g.DebugAddMoney(400_000);
            Fill(g, WatchTier.Ekonomik);
            Use(g, Place.Phone);
            OpenApp("Sarı Site");
            Tap("Emlak");
            Scroll(1f);
            Shot("emlak_4_kilitli_liste");
            Tap("Saat atölyesi");
            Scroll(1f);
            Shot("emlak_5_kilitli");
            Tap("dükkânına bak");
            Shot("emlak_6_bagdat");
            Home();
        }

        private static void Sahne_emlak_benim()
        {
            var g = Rich(5, true);
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium);
            g.OrderCraft(CraftSite.Atolye, Parts(g), 1);
            Use(g, Place.Phone);
            OpenApp("Sarı Site");
            Tap("Mülklerim");
            Shot("mulk_1_hepsi");
            Scroll(1f);
            Shot("emlak_7_dukkanlarim");
            Tap("Atölyen");
            Scroll(1f);
            Shot("emlak_8_atolyen");
            Tap("Atölyeye git");
            Shot("emlak_9_atolye");
            Use(g, Place.Phone);
            Home();
        }

        /// <summary>Telefonun ana ekranı: ilk gün, sıradan gün, kalabalık gün, akşam.</summary>
        private static void Sahne_telefon_ana()
        {
            Use(ShopGame.NewGame(3), Place.Phone);
            Shot("telefon_ana_1_ilkgun");
            foreach (var (name, days) in new[] { ("telefon_ana_2", 5), ("telefon_ana_3_kalabalik", 40) })
            {
                var g = PhoneGame(days);
                Use(g, Place.Phone);
                Shot(name);
                if (days != 40) continue;
                ToEvening(g);
                Use(g, Place.Phone);
                Shot("telefon_ana_4_aksam");
            }
        }

        private static ShopGame PhoneGame(int day)
        {
            var g = Rich(5, false);
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.OrtaSegment, WatchTier.Luks);
            while (g.State.day < day)
            {
                if (!g.PostedToday && g.State.inventory.Count > 0) g.PostWatch(g.State.inventory[g.State.day % g.State.inventory.Count].id, (int)g.TodayPostScenes[0]);
                PassDay(g);
            }
            return g;
        }

        /// <summary>Saatgram, Canlı Mezat ve Rozetler sayfaları.</summary>
        private static void Sahne_telefon_uygulama()
        {
            var g = PhoneGame(16);
            while (g.VisibleTrends.Count == 0) PassDay(g); // gündem haberi olan bir gün
            Use(g, Place.Phone);
            OpenApp("Saatgram");
            Shot("telefon_uygulama_1_saatgram");
            for (int i = 1; i <= 3; i++)
            {
                Scroll(i * 0.12f);
                Shot("telefon_uygulama_1_saatgram_" + i);
            }
            Tap("Paylaş");
            Shot("telefon_uygulama_1_saatgram_paylas");
            Tap("Profil");
            Shot("telefon_uygulama_1_saatgram_profil");
            Tap("Mesajlar");
            Shot("telefon_uygulama_1_saatgram_mesaj");
            Home();
            OpenApp("Canlı Mezat");
            Shot("telefon_uygulama_2_mezat");
            Tap("Saatini sat");
            Shot("telefon_uygulama_2_mezat_sat");
            Home();
            OpenApp("Rozetler");
            Shot("telefon_uygulama_3_rozet");
            Scroll(0.4f);
            Shot("telefon_uygulama_3_rozet_orta");
            Tap("Hırsız Avcısı");
            Shot("telefon_uygulama_3_rozet_madalya");
            Tap("Kapat");
            Home();
        }

        private static void Sahne_takvim()
        {
            foreach (var (name, days) in new[] { ("takvim_1", 5), ("takvim_2_gec", 40) })
            {
                var g = Rich(5, false);
                Fill(g, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.OrtaSegment);
                while (g.State.day < days) PassDay(g);
                Use(g, Place.Phone);
                OpenApp("Takvim");
                Shot(name);
                Tap("14");
                Shot(name + "_gun");
                Scroll(1f);
                Shot(name + "_alt");
                Tap("Etkinlikler");
                Shot(name + "_etkinlik");
                Scroll(0.5f);
                Shot(name + "_etkinlik_orta");
                Scroll(1f);
                Shot(name + "_etkinlik_alt");
                Tap("Haberler");
                Shot(name + "_haber");
                Home();
            }
        }

        private static void Sahne_banka()
        {
            var g = Rich(5, false);
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.Luks, WatchTier.OrtaSegment);
            while (g.State.day < 14)
            {
                if (g.State.day == 6) g.Deposit(400_000);
                PassDay(g);
            }
            Use(g, Place.Phone);
            OpenApp("Zaman Bank");
            Shot("banka_1_hesap");
            Scroll(1f);
            Shot("banka_1_hesap_alt");
            Tap("Döviz");
            Shot("banka_2_doviz");
            Tap("Yen");
            Scroll(1f);
            Shot("banka_2_doviz_alt");
            Tap("Kredi");
            Shot("banka_3_kredi");
            Tap("Sigorta");
            Shot("banka_4_sigorta");
            Scroll(1f);
            Shot("banka_4_sigorta_alt");
            g.InsureWatch(g.State.inventory[0].id);
            g.Borrow(g.LoanLimit / 2);
            for (int i = 0; i < 8; i++) PassDay(g);
            Use(g, Place.Phone);
            Tap("Kredi");
            Shot("banka_5_borc");
            for (int i = 0; i < 2; i++) PassDay(g);
            Use(g, Place.Phone);
            Shot("banka_5_borc_gecikti");
            Home();
        }

        private static void Sahne_mulk()
        {
            var g = Rich(5, true);
            foreach (var id in new[] { "tofus_sahin", "bmv_z4" }) g.BuyCar(id);
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium);
            Use(g, Place.Phone);
            OpenApp("Sarı Site");
            Tap("Mülklerim");
            Scroll(1f);
            Shot("mulk_2_alt");
            g.DebugAddMoney(200_000_000);
            foreach (var id in new[] { "ferari_f12", "mersedis_s680", "sansiker_75", "agustos_av109", "folks_pasat" }) g.BuyCar(id);
            g.ParkCar("ferari_f12", g.State.activeShop);
            _ui.RefreshNow();
            Tap("Vasıta", 1f, 1); // sekme değil, listenin süzgeci
            Shot("mulk_3_vasita");
            Tap("Ferari");
            Scroll(1f);
            Shot("mulk_4_ferari");
            Tap("Mülklerim", 1f, 0);
            Tap("Hepsi");
            Shot("mulk_5_hepsi");
            Home();
        }

        /// <summary>Telefonu ana ekranına döndürür (sonraki sahne uygulamayı simgesinden açabilsin).</summary>
        private static void Home()
        {
            _ui.GetComponentsInChildren<Button>().First(b => b.name == "HomeBar").onClick.Invoke();
            Lite.Frames(0.3f);
        }

        private static void Sahne_mini()
        {
            var g = Rich(5, false);
            Fill(g, WatchTier.Luks, WatchTier.Premium, WatchTier.OrtaSegment);
            Use(g, Place.Shop);
            var w = Give(g, "t5_hublo_morsafir");
            void Bakim(WatchDefect d, string name, float x, float y, float hold)
            {
                w.defects = (int)d;
                RepairMinigame.Open(_ui.OverlayLayer, w, d, score => ActionResult.Success(), null);
                Lite.Frames(0.8f);
                Shot(name);
                var stage = _ui.GetComponentsInChildren<MiniStage>().LastOrDefault();
                if (stage != null && hold > 0f)
                {
                    stage.Play.PointerDown(x, y);
                    Lite.Frames(hold);
                    Shot(name + "_oynarken");
                    stage.Play.PointerUp(x, y);
                }
                Tap("VAZGEÇ");
            }
            Bakim(WatchDefect.Cizik, "mini_polisaj", 0f, 200f, 1.2f);
            Bakim(WatchDefect.Kirli, "mini_temizlik", 0f, 0f, 0f);
            Bakim(WatchDefect.Bozuk, "mini_tamir", 0f, 0f, 0f);
            Bakim(WatchDefect.KayisEski, "mini_kayis", 0f, 0f, 0f);
            CleaningMinigame.Open(_ui.OverlayLayer, 80, g.State.inventory, score => ActionResult.Success(), null);
            Lite.Frames(0.8f);
            Shot("mini_dukkan");
            Tap("YETER");
            ChaseMinigame.Open(_ui.OverlayLayer, w, false, 0.0, ok => ActionResult.Success(), null, true);
            Lite.Frames(4f);
            Shot("mini_kovalamaca");
        }

        /// <summary>Kayış değişimi baştan sona: farklı ende ve türde kayışlar, bir de atölye saati.</summary>
        /// <summary>
        /// Ultra lüks saatin 3D penceresi: gösteri düğmesi, gösteri sırasındaki yazı, bozuk ve pilli taklit. Saatin resmi
        /// GOSTERI_RESIM klasöründen gelir (&lt;saniye&gt;.png; show.js --bare 1).
        /// </summary>
        private static void Sahne_gosteri()
        {
            var g = Rich(5, false);
            Use(g, Place.Shop);
            string dir = Environment.GetEnvironmentVariable("GOSTERI_RESIM") ?? "";
            void Picture(string name)
            {
                string f = Path.Combine(dir, name + ".png");
                if (File.Exists(f)) RenderTexture.Show(f);
            }
            void Press(string label) => _ui.GetComponentsInChildren<Button>().Last(b => b.GetComponentsInChildren<Text>().Any(t => t.text == label)).onClick.Invoke();
            void Close() { Press("Kapat"); Lite.Frames(0.3f); }

            var w = Give(g, "t5_yakup_opera");
            w.defects = 0;
            Picture("0");
            Watch3DViewer.Open(_ui.OverlayLayer, w);
            Lite.Frames(0.8f);
            Shot("gosteri_1_dugme");
            Press("Piyanoyu Çal");
            Lite.Frames(4f);
            Picture("4");
            Shot("gosteri_2_caliyor");
            if (Watch3D.Pose == null || Music.Duck > 0f) throw new Exception("Gösteri başlamadı");
            Press("Durdur");
            Lite.Frames(0.7f);
            if (Watch3D.Pose != null || Music.Duck < 1f) throw new Exception("Gösteri durmadı");
            Close();

            // Sonuna kadar: rulette top son sayıda kalır
            Watch3DViewer.Open(_ui.OverlayLayer, Catalog.Get("t5_yakup_kumarhane"), WatchCondition.Sifir, 0, 3);
            Lite.Frames(0.5f);
            Press("Ruleti Çevir");
            Lite.Frames(13f);
            if (Watch3D.Pose == null || Watch3D.Pose.Caption == null) throw new Exception("Rulet sayısı kalmadı");
            Close();

            // Bozuk saat çalışmaz; pilli taklit yarıda takılır
            w.defects = (int)WatchDefect.Bozuk;
            Watch3DViewer.Open(_ui.OverlayLayer, w);
            Lite.Frames(0.5f);
            Press("Piyanoyu Çal");
            Lite.Frames(0.3f);
            if (Watch3D.Pose != null) throw new Exception("Bozuk saat çaldı");
            Shot("gosteri_3_bozuk");
            Close();
            Watch3DViewer.Open(_ui.OverlayLayer, Catalog.Get("t5_sekio_kodo"), WatchCondition.Iyi, 0, 3, null, false);
            Lite.Frames(0.5f);
            Press("Kalbini Dinle");
            Lite.Frames(4.4f);
            Shot("gosteri_4_taklit");
            Lite.Frames(3f);
            if (Watch3D.Pose != null) throw new Exception("Takılan gösteri kapanmadı");
            Close();

            // Ultra lüks olmayanda düğme yok
            Watch3DViewer.Open(_ui.OverlayLayer, Catalog.Get("t4_roler_gunluk"), WatchCondition.Sifir, 0, 3);
            Lite.Frames(0.5f);
            Shot("gosteri_5_normal");
        }

        private static void Sahne_kayis()
        {
            var g = Rich(5, false);
            Use(g, Place.Shop);
            string custom = Crafting.BuildId(new[] { "t2_mango_dalgic65", "t1_sekio_besli", "t2_sekio_kokteyl", "t1_sekio_besli", "t0_kadin" }, 100, "KEMAL", "Deneme");
            var field = typeof(RepairMinigame).GetField("_strap", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (string id in new[] { "t0_kadin", "t2_hamilten_haki", "t4_roler_gunluk", "t3_tagg_monako", "t1_sekio_besli", custom })
            {
                var w = Give(g, id);
                w.defects = (int)WatchDefect.KayisEski;
                RepairMinigame.Open(_ui.OverlayLayer, w, WatchDefect.KayisEski, score => ActionResult.Success("Kayış değişti."), null);
                Lite.Frames(0.6f);
                var strap = (StrapGame)field.GetValue(_ui.GetComponentsInChildren<RepairMinigame>().Last());
                string name = "kayis_" + (id == custom ? "atolye" : id);
                Shot(name + "_1");
                // Öğreticinin gösterdiği hareketleri yapar
                for (int i = 0; i < 20 && !strap.Done; i++)
                {
                    var move = strap.Guide(null);
                    if (move == null || move == TutorialMove.Wait) { Lite.Frames(0.3f); continue; }
                    strap.Down(move.From);
                    for (int k = 1; k <= 10; k++) strap.Drag(Vector2.Lerp(move.From, move.To, k / 10f), Vector2.zero);
                    strap.Up(move.To);
                    Lite.Frames(0.1f);
                    if (i == 3) { Lite.Frames(1.6f); Shot(name + "_2"); }
                    if (i == 5) Shot(name + "_3");
                }
                Shot(name + "_4");
                Lite.Frames(2f);
                foreach (string b in new[] { "TAMAM", "VAZGEÇ" }) if (Has(b)) { Tap(b, 0.5f); break; }
            }
        }

        /// <summary>Dört arıza: bakım penceresi ve tamir oyunları.</summary>
        private static void Sahne_ariza()
        {
            var g = Rich(5, false);
            Use(g, Place.Shop);
            foreach (FaultKind f in Enum.GetValues(typeof(FaultKind)))
            {
                var w = Give(g, f == FaultKind.Pil || f == FaultKind.Devre ? "t0_klasik" : "t4_roler_gunluk");
                w.defects = (int)WatchDefect.Bozuk;
                for (int i = 0; Faults.Of(w) != f && i < 200; i++) w.serial = "SN" + (4711 + i * 37);
                RepairWorkshop.Open(_ui, w.id, Place.Shop);
                Lite.Frames(0.6f);
                Shot("ariza_" + (int)f + "_pencere");
                Tap("Kapat", 0.3f);
                RepairMinigame.Open(_ui.OverlayLayer, w, WatchDefect.Bozuk, score => ActionResult.Success("Saat çalıştı."), null);
                Lite.Frames(0.8f);
                Shot("ariza_" + (int)f + "_oyun");
                Tap("VAZGEÇ", 0.3f);
            }
        }

        /// <summary>Atölye: tasarım masası, elle toplama, söküm ve söküm makinesi.</summary>
        private static void Sahne_tasarim()
        {
            var g = Rich(41, false);
            Parts(g);
            Fill(g, WatchTier.OrtaSegment, WatchTier.Premium, WatchTier.OrtaSegment, WatchTier.Luks, WatchTier.Ekonomik, WatchTier.OrtaSegment);
            g.State.phase = (int)DayPhase.Morning;
            g.SetCraftBrand("KEMAL USTA");
            Use(g, Place.Workshop);
            Lite.Frames(1f);
            Shot("tasarim_1_atolye");
            Tap("YENİ SAAT TASARLA", 1.6f);
            Shot("tasarim_2_masa");
            var d = Play<MiniDesigner>();
            d.Shuffle();
            Lite.Frames(0.8f);
            Shot("tasarim_3_zar");
            Lite.Frames(1.6f);
            d.Open((int)PartKind.Kayis);
            Lite.Frames(1.2f);
            Shot("tasarim_4_kayis");
            d.Show(MiniDesigner.View.Bilek);
            Lite.Frames(1.2f);
            Shot("tasarim_4b_bilek");
            d.Show(MiniDesigner.View.Parca);
            Lite.Frames(1.2f);
            Shot("tasarim_4c_parca");
            d.Rename();
            Lite.Frames(0.5f);
            Shot("tasarim_4d_ad");
            Tap("Vazgeç");
            Tap("KENDİN TOPLA");
            Shot("tasarim_5_topla");
            Bitir(0.95);
            Shot("tasarim_6_sonuc");
            Tap("TAMAM");
            Tap("MAKİNEYİ AL");
            Tap("SAAT AT", 0.5f);
            foreach (var b in _ui.GetComponentsInChildren<Button>().Where(x => x.name == "Feed").Take(3).ToList()) b.onClick.Invoke();
            Lite.Frames(0.4f);
            Shot("tasarim_7_sec");
            Tap("MAKİNEYE AT", 1.4f);
            Shot("tasarim_8_makine");
            var m = Play<MiniDismantler>();
            void Lever()
            {
                for (int i = 0; i < 90 && !m.Ready; i++) Lite.Frames(0.1f);
                var k = m.KnobPos;
                m.PointerDown(k.X, k.Y);
                m.PointerMove(k.X, k.Y + 420f);
                m.PointerUp(k.X, k.Y + 420f);
            }
            Lever();
            Lite.Frames(0.62f);
            Shot("tasarim_8b_tara");
            Lite.Frames(0.68f);
            Shot("tasarim_9_makine");
            Lite.Frames(2f);
            for (int i = 0; i < 2; i++) { Lever(); Lite.Frames(3f); }
            Lite.Frames(3f);
            Tap("SÖK", 0.4f, 0);
            Tap("Sök", 0.9f, 0);
            Shot("tasarim_a_sokum");
        }

        /// <summary>Fabrikada tasarım masası (adet seçimiyle).</summary>
        private static void Sahne_tasarimfab()
        {
            var g = Rich(41, true);
            Parts(g);
            g.State.phase = (int)DayPhase.Morning;
            Use(g, Place.Factory);
            Tap("YENİ SAAT TASARLA", 1.6f);
            Shot("tasarimfab_1");
            Tap("+5", 0.3f);
            Shot("tasarimfab_2");
        }

        /// <summary>Açık puanlı sahneyi verilen puanla bitirir.</summary>
        private static void Bitir(double score)
        {
            var play = _ui.GetComponentsInChildren<MiniStage>().Last().Play;
            typeof(MiniPlay).GetMethod("Finish", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(play, new object[] { score, "Usta işi! Tek hata yok." });
            Lite.Frames(1.2f);
        }

        /// <summary>Verilen takvim gününün sabahı, oturmuş bir dükkânla.</summary>
        private static ShopGame Morning(int seed, int day)
        {
            var g = Rich(seed, false, false);
            Fill(g, WatchTier.Premium, WatchTier.OrtaSegment, WatchTier.Luks);
            g.State.day = day;
            g.State.phase = (int)DayPhase.Morning;
            return g;
        }

        /// <summary>Açık tamir oyununu verilen puanla bitirir (oynanmış gibi).</summary>
        private static void Puanla(double score, float wait = 1f)
        {
            var mg = _ui.GetComponentsInChildren<RepairMinigame>().First();
            typeof(RepairMinigame).GetMethod("Finish", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mg, new object[] { score, "" });
            Lite.Frames(wait);
        }

        private static void Sahne_kupa()
        {
            var g = Morning(13, Calendar.CompetitionDay(13, 1));
            Use(g, Place.Shop);
            Shot("kupa_0_sabah");
            Tap("SALONA GİT", 1.5f);
            Shot("kupa_1_katil");
            Tap("KATIL", 1.2f);
            Shot("kupa_2_ceyrek");
            Tap("MAÇA BAŞLA", 6f);
            Shot("kupa_3_mac");
            Puanla(0.93);
            Shot("kupa_4_mac_sonu");
            Tap("TAMAM", 5f);
            Shot("kupa_5_gecti");
            Tap("SIRADAKİ TUR", 1.5f);
            Shot("kupa_6_yari");
            Tap("MAÇA BAŞLA", 2f);
            Puanla(0.96);
            Tap("TAMAM", 5f);
            Tap("SIRADAKİ TUR", 1.5f);
            Shot("kupa_7_final");
            Tap("MAÇA BAŞLA", 2f);
            Puanla(0.99);
            Shot("kupa_8_final_sonu");
            Tap("TAMAM", 6f);
            Shot("kupa_9_sampiyon");
            Tap("KUPA TÖRENİ", 3.5f);
            Shot("kupa_a_toren");
            Tap("DÜKKÂNA DÖN", 1f);
            Shot("kupa_b_dukkan");
        }

        private static void Sahne_kupb()
        {
            var g = Morning(17, Calendar.CompetitionDay(17, 1));
            Use(g, Place.Contest);
            Tap("KATIL", 1.2f);
            Tap("MAÇA BAŞLA", 2f);
            Puanla(0.95);
            Tap("TAMAM", 5f);
            Tap("SIRADAKİ TUR", 1.5f);
            Tap("MAÇA BAŞLA", 2f);
            Puanla(0.2);
            Tap("TAMAM", 6f);
            Shot("kupb_1_elendi");
            Tap("KUPA TÖRENİ", 3.5f);
            Shot("kupb_2_toren");
            Tap("DÜKKÂNA DÖN", 1f);
            _ui.GoTo(Place.Contest);
            Lite.Frames(1.5f);
            Shot("kupb_3_bitti");
            var h = Morning(18, Calendar.CompetitionDay(18, 1));
            Use(h, Place.Contest);
            Tap("KATIL", 1.2f);
            Tap("MAÇA BAŞLA", 2f);
            Puanla(0.1);
            Tap("TAMAM", 6f);
            Shot("kupb_4_ceyrek_elendi");
            Tap("KUPA TÖRENİ", 3.5f);
            Shot("kupb_5_toren");
        }

        private static void Sahne_usta()
        {
            var g = Morning(11, Calendar.MasterVisitDay(11, 1));
            g.State.examsPassed = 2;
            g.State.rareTools.Add("lup");
            g.State.rareTools.Add("altin_tornavida");
            Use(g, Place.Shop);
            Shot("usta_0_sabah");
            Tap("TEZGÂHA GEÇ", 1.5f);
            Shot("usta_1_teshis");
            Tap(Contests.LookNames[0], 1.1f);
            Shot("usta_2_dinle");
            Lite.Frames(2f);
            Tap(Contests.LookNames[1], 1.1f);
            Shot("usta_3_isik");
            Lite.Frames(2f);
            WatchDefect d;
            g.ExamWatch(out d);
            g.ExamDiagnose(d);
            Lite.Frames(1f);
            Shot("usta_4_bildin");
            Tap("TAMİRE BAŞLA", 2f);
            Shot("usta_5_tamir");
            Puanla(1.0);
            Shot("usta_6_puan");
            Tap("TAMAM", 0.7f);
            Shot("usta_7_muhur");
            Lite.Frames(2.5f);
            Shot("usta_8_hediye");
            Tap("DÜKKÂNA DÖN", 1f);
            Shot("usta_9_dukkan");
        }

        private static void Sahne_ustb()
        {
            var g = Morning(12, Calendar.MasterVisitDay(12, 1));
            Use(g, Place.Master);
            Lite.Frames(1f);
            Shot("ustb_1_teshis");
            WatchDefect d;
            g.ExamWatch(out d);
            string[] names = { "Kir tutmuş", "Camı çizilmiş", "Kayışı bitmiş", "Makinesi bozuk" };
            Tap(names[d == WatchDefect.Kirli ? 3 : 0], 1.2f);
            Shot("ustb_2_yanlis");
            Tap("TAMİRE BAŞLA", 2f);
            Puanla(0.3);
            Tap("TAMAM", 1.2f);
            Shot("ustb_3_gelecek_ay");
            _ui.GoTo(Place.Shop);
            Lite.Frames(1f);
            _ui.GoTo(Place.Master);
            Lite.Frames(1.5f);
            Shot("ustb_4_kapali");
        }

        /// <summary>Oyun tohumu eksiyken de ustanın tezgâhı açılır (telefonda boş kalmıştı).</summary>
        private static void Sahne_ustc()
        {
            var g = Morning(-12, Calendar.MasterVisitDay(-12, 0));
            Use(g, Place.Shop);
            Tap("TEZGÂHA GEÇ", 1.5f);
            Shot("ustc_1_eksi_tohum");
        }

        /// <summary>Her dükkânda kendi müziği çalar; menüde ve akşam sakin parça (resim çekmez, yazıyla bildirir).</summary>
        private static void Sahne_muzik()
        {
            var g = Rich(3, true);
            void Expect(string where, MusicTrack track)
            {
                Lite.Frames(2f);
                var playing = UnityEngine.Object.FindAnyObjectByType<MusicPlayer>().GetComponents<AudioSource>().Where(s => s.isPlaying).Select(s => s.clip.name).ToList();
                bool ok = playing.Count == 1 && playing[0] == MusicTracks.File(track);
                Console.WriteLine($"  müzik {where}: {string.Join(", ", playing)} {(ok ? "tamam" : "YANLIŞ, beklenen " + MusicTracks.File(track))}");
                if (!ok) throw new Exception("müzik yanlış: " + where);
            }
            Use(g, Place.Menu);
            Expect("menü", MusicTrack.Menu);
            foreach (var d in Districts.All)
            {
                g.SwitchActiveShop(g.IndexOfShop(d.Id));
                Use(g, Place.Shop);
                Expect(d.Name, MusicTracks.ForDistrict(d.Id));
            }
            g.State.phase = (int)DayPhase.Evening;
            Use(g, Place.Shop);
            Expect("akşam", MusicTrack.Menu);
        }

        private static void Sahne_yayin()
        {
            var g = Morning(11, Calendar.ShowDay(11, 1));
            Use(g, Place.Shop);
            Shot("yayin_0_sabah");
            Tap("STÜDYOYA GİT", 1.5f);
            Shot("yayin_1_giris");
            Tap("YAYINA ÇIK", 1.2f);
            Shot("yayin_2_tur");
            Tap("USTAYI ARA", 0.8f);
            Shot("yayin_3_usta");
            Tap("FİYATI SÖYLE", 1.2f);
            Shot("yayin_4_acilis");
            Lite.Frames(3f);
            Shot("yayin_5_sonuc");
            Tap("SIRADAKİ SAAT", 0.3f);
            Shot("yayin_6_yeni");
            var screen = _ui.GetComponentsInChildren<MiniStage>().Last();
            for (int i = 1; i < PriceShow.Rounds; i++)
            {
                // Doğru fiyata sürükle
                var show = (MiniShow)screen.Play;
                var round = g.ShowRounds[i];
                for (int k = 0; k < 900 && Math.Abs(show.Price - round.Value) > round.Value * 0.02; k++) show.Nudge(show.Price < round.Value ? 1 : -1);
                Lite.Frames(0.4f);
                if (i == 4) Shot("yayin_7_son_saat");
                Tap("FİYATI SÖYLE", 4.2f);
                if (i == 4) Shot("yayin_8_isabet");
                Tap(i < 4 ? "SIRADAKİ SAAT" : "SONUÇLAR", 1.5f);
                if (i < 4) screen = _ui.GetComponentsInChildren<MiniStage>().Last();
            }
            Shot("yayin_9_final");
            Tap("DÜKKÂNA DÖN", 1f);
            Shot("yayin_a_dukkan");
        }

        private static void Sahne_marka()
        {
            var g = Morning(12, Calendar.BrandDay(12, 1));
            Use(g, Place.Shop);
            Shot("marka_0_sabah");
            Tap("STÜDYOYA GİT", 1.5f);
            Shot("marka_1_giris");
            Tap("YAYINA ÇIK", 1.2f);
            Shot("marka_2_karalti");
            Tap("KADRANI GÖR", 1f);
            Shot("marka_3_kadran");
            Tap("USTAYI ARA", 0.8f);
            Shot("marka_4_usta");
            Tap("MODELİ GÖR", 1f);
            Shot("marka_5_ad");
            string Dogru() => Crafting.UpperTr(g.BrandRounds[g.BrandRoundIndex].Model.Brand);
            Tap(Dogru(), 2.1f);
            Shot("marka_6_aciliyor");
            Lite.Frames(2.2f);
            Shot("marka_7_sonuc");
            Tap("SIRADAKİ SAAT", 1.2f);
            var r = g.BrandRounds[1];
            Tap(Crafting.UpperTr(r.Choices[(r.Answer + 1) % 4]), 4.2f);
            Shot("marka_8_yanlis");
            for (int i = 2; i < BrandShow.Rounds; i++)
            {
                Tap("SIRADAKİ SAAT", 1.2f);
                Tap("KADRANI GÖR", 1f);
                if (i > 2) Shot("marka_9_tur" + (i + 1));
                Tap(Dogru(), 4.2f);
            }
            Tap("SONUÇLAR", 1.5f);
            Shot("marka_a_final");
        }

        private static void Sahne_takvimetkinlik()
        {
            foreach (int day in new[] { Calendar.CompetitionDay(13, 1), Calendar.MasterVisitDay(13, 1), Calendar.ShowDay(13, 1), Calendar.BrandDay(13, 1) })
            {
                var g = Morning(13, day);
                Use(g, Place.Phone);
                OpenApp("Takvim");
                Lite.Frames(1f);
                Shot("takvimetkinlik_" + day);
                Home();
            }
        }

        // ------------------------------------------------------------------
        //  Haritadaki mekânlar

        private static void Sahne_mekan_mobilya()
        {
            var g = Morning(11, 30);
            g.ActiveShop.furniture.AddRange(new[] { "semaver", "bitki" });
            g.ActiveShop.upgrades[(int)UpgradeType.Vitrin] = 3;
            Use(g, Place.Furniture);
            Lite.Frames(1.5f);
            Shot("mobilya_1");
            g.State.money = 5_000_000;
            Tap("AL  ·", 0.9f);
            Shot("mobilya_2_paket");
            Lite.Frames(2.5f);
            Tap("DÜKKÂNDA GÖR", 0.6f);
            Shot("mobilya_3_dukkanda");
            Tap("Mobilyacı", 1f);
            Tap("MOBİLYA", 1.5f);
            Tap("AL  ·", 3f);
            Shot("mobilya_4_renkli");
            var room = Play<MiniShowroom>();
            foreach (string id in new[] { "halim", "ayakli", "terazi" })
            {
                room.Select(id, true);
                room.Picked(id);
                Lite.Frames(2f);
                Shot("mobilya_5_" + id);
            }
            Tap("Etkileri gör", 1f);
            Shot("mobilya_6_etkiler");
            Tap("Kapat", 1f);
            Tap("DUVAR ZEMİN", 1f);
            Shot("mobilya_7_duvar");
            Tap("Mobilyacı", 1f);
            Tap("VİTRİN", 1f);
            Shot("mobilya_8_vitrin");
            Tap("CAM", 1f);
            Shot("mobilya_9_cam");
        }

        // ------------------------------------------------------------------
        //  Dükkânın içi

        /// <summary>Dükkânı semtin hazır düzeniyle doldurur.</summary>
        private static ShopGame Furnished(int seed, int day, string district, bool full = true)
        {
            var g = Morning(seed, day);
            var shop = g.ActiveShop;
            shop.districtId = district;
            shop.name = "Zaman Ustası";
            shop.furniture = Furniture.ForDistrict(district).Select(f => f.Id).ToList();
            shop.goods.Clear();
            if (full)
                foreach (string part in RoomPlan.Presets[Array.IndexOf(RoomPlan.Districts, district)].Split(';'))
                {
                    var good = RoomGoods.Get(part.Split(' ')[0]);
                    if (good.District == null) shop.goods.Add(good.Id);
                }
            else shop.furniture.Clear();
            shop.room = null;
            return g;
        }

        private static void Until(ShopGame g, Func<Negotiation, bool> want)
        {
            for (int i = 0; i < 400; i++)
            {
                if (g.Current != null && g.Current.IsOpen)
                {
                    if (want(g.Current)) return;
                    if (!g.Reject().Ok && !g.ReturnServiceUnfinished().Ok) g.TakeBackWatch();
                }
                else if (!g.NextCustomer().Ok)
                {
                    g.CloseDay();
                    g.AdvanceToNextDay();
                    g.StartDay();
                }
                if (g.PendingChase != null) g.FinishChase(true);
            }
            throw new Exception("aranan müşteri gelmedi");
        }

        private static void Sahne_oda_sabah()
        {
            foreach (string d in RoomPlan.Districts)
            {
                var g = Furnished(11, 30, d);
                Use(g, Place.Shop);
                Shot("oda_sabah_" + d);
            }
        }

        private static void Sahne_oda_ilk()
        {
            // Yeni oyunun ilk günü ve soygun kaydı
            var g = ShopGame.NewGame(5);
            Use(g, Place.Shop);
            Shot("oda_ilk_1");
            g.StartDay();
            Until(g, n => n.PlayerBuys);
            Use(g, Place.Shop);
            Shot("oda_ilk_2");
        }

        private static void Sahne_oda_musteri()
        {
            foreach (string d in RoomPlan.Districts)
            {
                var g = Furnished(11, 30, d);
                g.State.trophies.Add(new Trophy { day = 13, place = 1 });
                g.State.trophies.Add(new Trophy { day = 41, place = 2 });
                g.StartDay();
                int k = Array.IndexOf(RoomPlan.Districts, d);
                Until(g, n => k % 2 == 0 ? n.PlayerBuys && !n.IsTrade : n.IsTrade || k == 3 && !n.PlayerBuys && !n.Browsing && n.Customer.Watch != null);
                Use(g, Place.Shop);
                Shot("oda_musteri_" + d);
            }
        }

        private static void Sahne_oda_aksam()
        {
            var g = Furnished(11, 30, "kadikoy");
            ToEvening(g);
            g.State.knock = new KnockState();
            Use(g, Place.Shop);
            Shot("oda_aksam_1_fis");
            Use(g, Place.Phone);
            Shot("oda_aksam_2_telefon");
            g = Furnished(11, 30, "nisantasi");
            Use(g, Place.Cabinet);
            Shot("oda_aksam_3_dolap");
            Use(g, Place.Collection);
            Shot("oda_aksam_4_koleksiyon");
            Use(g, Place.Menu);
            Shot("oda_aksam_5_menu");
        }

        private static void Sahne_oda_kamera()
        {
            var g = Furnished(11, 30, "carsi");
            g.State.robbery = new RobberyReport { day = g.State.day, shop = "carsi", minute = 190, camera = 2, value = 40_000, taken = { g.State.inventory[0] }, leftIds = g.State.inventory.Skip(1).Select(w => w.id).ToList() };
            Use(g, Place.Shop);
            Lite.Frames(4f);
            Tap("TEKRAR İZLE", 1.6f);
            Shot("oda_kamera_1");
            Lite.Frames(2f);
            Shot("oda_kamera_2");
        }

        private static void Sahne_oda_dose()
        {
            var g = Furnished(11, 30, "mahalle", false);
            g.ActiveShop.goods.AddRange(RoomGoods.Starter);
            Use(g, Place.Shop);
            Tap("Döşe", 1f);
            Shot("oda_dose_1");
            var room = Play<MiniRoom>();
            room.Show("berjer", 1);
            Lite.Frames(1f);
            Shot("oda_dose_2_dene");
            g = Furnished(11, 30, "bagdat");
            Use(g, Place.Shop);
            Tap("Döşe", 1f);
            Shot("oda_dose_3");
            Play<MiniRoom>().Open(MiniRoom.Oda);
            Lite.Frames(0.6f);
            Shot("oda_dose_4_oda");
            Play<MiniRoom>().Open(MiniRoom.Koseler);
            Lite.Frames(0.6f);
            Shot("oda_dose_5_koseler");
        }

        /// <summary>Beş semtin mobilyacısı, mağazanın iki ucu.</summary>
        private static void Sahne_mekan_magaza()
        {
            foreach (var d in Districts.All)
            {
                var g = Morning(11, 30);
                g.State.money = 50_000_000;
                g.ActiveShop.districtId = d.Id;
                g.ActiveShop.furniture.Clear();
                Use(g, Place.Furniture);
                Lite.Frames(1.5f);
                Shot("magaza_" + d.Id + "_1");
                Tap("AL  ·", 3f);
                var room = Play<MiniShowroom>();
                room.Select(room.Order.Last(), true);
                Lite.Frames(2f);
                Shot("magaza_" + d.Id + "_2");
            }
        }

        private static void Sahne_mekan_toptanci()
        {
            var g = Morning(12, 30);
            Use(g, Place.Supplier);
            Lite.Frames(1.5f);
            Shot("toptanci_1");
            Poke(240f, -150f, 0.6f);
            Tap("RAFTAN AL", 0.8f);
            Shot("toptanci_2_alis");
            Lite.Frames(1f);
            Shot("toptanci_3_araba");
        }

        private static void Sahne_mekan_atolye()
        {
            var g = Morning(12, 30);
            SupplierScreen.CurrentTab = SupplierScreen.Tab.Workshop;
            Use(g, Place.Supplier);
            Lite.Frames(1.5f);
            Shot("atolye_1");
            var p = Play<MiniSupply>();
            for (int i = 0; i < 4; i++) p.Picked(i % 3 + 5 * (i % 2 * 2));
            Lite.Frames(0.25f);
            Shot("atolye_2_sepet");
            Lite.Frames(1f);
            Tap("KASADA ÖDE", 0.3f);
            Shot("atolye_3_odeme");
            SupplierScreen.CurrentTab = SupplierScreen.Tab.Watches;
        }

        private static ShopGame DergiGunu()
        {
            var g = Morning(12, 30);
            int k = 0;
            foreach (var m in Catalog.Models) if (Dealer.Sells(m) && k++ % 5 != 3 && (int)m.Tier <= 2 + k % 2 && !g.HasSold(m.Id)) g.State.soldModels.Add(m.Id);
            g.State.stats.watchesSold = 214;
            g.State.stats.bestSale = 640_000;
            g.State.stats.fakesCaught = 9;
            SupplierScreen.CurrentTab = SupplierScreen.Tab.Dealer;
            return g;
        }

        /// <summary>Bayi dergisi: kapak, sayfa çevirme, içindekiler, sipariş.</summary>
        private static void Sahne_dergi_a()
        {
            var g = DergiGunu();
            g.State.shops[0].name = "Zaman Ustası";
            Use(g, Place.Supplier);
            Lite.Frames(1.6f);
            Shot("dergi_01_kapak");
            var p = Play<MiniMagazine>();
            p.PointerDown(400f, 100f);
            for (int i = 1; i <= 8; i++) p.PointerMove(400f - i * 32f, 100f);
            Lite.Frames(0.05f);
            Shot("dergi_02_cevirme");
            p.PointerUp(144f, 100f);
            Lite.Frames(0.3f);
            Shot("dergi_02b_cevirme");
            Lite.Frames(1f);
            Shot("dergi_03_icindekiler");
            p = Play<MiniMagazine>();
            p.Show(Catalog.Models.First(m => m.Brand == "Sekio" && g.HasSold(m.Id)));
            p.Changed();
            Lite.Frames(1.4f);
            Shot("dergi_04_sekio");
            Tap("SİPARİŞ VER", 0.12f);
            Lite.Frames(1f);
            Shot("dergi_05_siparis");
            p = Play<MiniMagazine>();
            p.TurnTo(p.PageOf(MagazinePageKind.Slip));
            p.Changed();
            Lite.Frames(1.4f);
            Shot("dergi_06_fis");
            p = Play<MiniMagazine>();
            p.TurnTo(0);
            p.Changed();
            Lite.Frames(1.4f);
            Tap("AÇIK MODELLERİM", 0.8f);
            Shot("dergi_07_modeller");
        }

        private static void DergiSayfalari(int from, int to)
        {
            var g = DergiGunu();
            Use(g, Place.Supplier);
            Lite.Frames(0.6f);
            for (int i = from; i < to && i < Play<MiniMagazine>().Pages.Count; i++)
            {
                var p = Play<MiniMagazine>();
                p.TurnTo(i);
                p.Changed();
                Lite.Frames(1.2f);
                Shot("sayfa_" + (i + 1).ToString("00"));
            }
        }

        private static void Sahne_dergi_b() => DergiSayfalari(2, 8);
        private static void Sahne_dergi_c() => DergiSayfalari(8, 14);
        private static void Sahne_dergi_d() => DergiSayfalari(14, 20);
        private static void Sahne_dergi_e() => DergiSayfalari(20, 28);

        /// <summary>Bakımdan toptancıya: malzeme sepette bekler, ödeyince aynı saate dönülür. Bir de yeni oyuncunun hâli.</summary>
        private static void Sahne_mekan_donus()
        {
            var g = Morning(12, 30);
            foreach (var tool in Repairs.Tools) if (!g.HasTool(tool.Id)) g.State.tools.Add(tool.Id);
            var w = g.State.inventory[0];
            w.defects = (int)WatchDefect.Cizik;
            g.State.inventory[1].defects = (int)(WatchDefect.Kirli | WatchDefect.Bozuk);
            Use(g, Place.Cabinet);
            SupplierScreen.OpenForRepair(_ui, WatchDefect.Cizik, (int)w.Model.Tier, w.id, Place.Cabinet);
            Lite.Frames(1.2f);
            Shot("donus_1_sepet");
            Tap("EKSİKLERİ KOY", 0.9f);
            Shot("donus_2_eksikler");
            Tap("KASADA ÖDE", 1.4f);
            Shot("donus_3_odendi");
            Tap("BAKIMA DÖN", 1f);
            Shot("donus_4_bakim");
            SupplierScreen.CurrentTab = SupplierScreen.Tab.Watches;
        }

        private static void Sahne_mekan_reklam()
        {
            var g = Morning(13, 30);
            g.ActiveShop.name = "Zaman Ustası";
            Use(g, Place.Ads);
            Lite.Frames(1.5f);
            Shot("reklam_1");
            Tap("GAZETE", 1.2f);
            Shot("reklam_2_gazete");
            Tap("RADYO", 1.2f);
            Shot("reklam_3_radyo");
            Tap("FENOMEN", 1.2f);
            Shot("reklam_4_fenomen");
            Tap("YAYINLA", 0.5f);
            Shot("reklam_5_yayin");
        }

        private static void Sahne_mekan_kalici()
        {
            var g = Morning(13, 30);
            g.ActiveShop.name = "Zaman Ustası";
            Use(g, Place.Ads);
            Tap("KALICI", 1.2f);
            Shot("kalici_1");
            for (int i = 0; i < 4 && Has("SATIN AL"); i++) Tap("SATIN AL", 1f);
            Shot("kalici_2");
            while (Has("SATIN AL")) Tap("SATIN AL", 1f);
            Lite.Frames(3f);
            Shot("kalici_3");
        }

        private static void Sahne_mekan_guvenlik()
        {
            var g = Morning(14, 30);
            g.ActiveShop.name = "Zaman Ustası";
            Use(g, Place.Security);
            for (int level = 0; level < 4; level++)
            {
                g.ActiveShop.upgrades[(int)UpgradeType.Guvenlik] = level;
                Use(g, Place.Map);
                Use(g, Place.Security);
                Lite.Frames(1.2f);
                Shot("guvenlik_" + level + "_a");
                Tap("HIRSIZ DENEMESİ", 2.05f);
                Shot("guvenlik_" + level + "_b");
                Lite.Frames(level == 0 ? 2.6f : level < 3 ? 1.9f : 1.3f);
                Shot("guvenlik_" + level + "_c");
            }
        }

        private static void Sahne_kule()
        {
            var g = Rich(29, true);
            if (!Until(g, () => g.MayorVisitToday, 20)) throw new Exception("başkan gelmedi");
            Fill(g, WatchTier.Luks, WatchTier.Premium, WatchTier.Luks, WatchTier.Premium);
            Use(g, Place.Shop);
            Shot("kule_1_baskan");
            g.AcceptTower();
            var picks = new[] { 1, 1, 2, 2, 1, 1 };
            for (int i = 0; i < picks.Length; i++) g.SetTowerPart((TowerPart)i, picks[i]);
            g.SetTowerName("Koca Saat");
            Use(g, Place.Tower);
            Shot("kule_2_tasarim");
            var studio = Play<MiniTowerDesigner>();
            void Card(TowerPart part, int option, float wait)
            {
                studio.Open(part);
                Lite.Frames(0.7f);
                studio.Choose(option);
                Lite.Frames(wait);
            }
            Card(TowerPart.Cati, 3, 0.18f);
            Shot("kule_2_tasarim_cati");
            Card(TowerPart.Kadran, 1, 1.4f);
            Shot("kule_2_tasarim_kadran");
            Card(TowerPart.Susleme, 2, 1.2f);
            Shot("kule_2_tasarim_sus");
            Card(TowerPart.Susleme, 1, 0.5f);
            Card(TowerPart.Renk, 1, 1f);
            Shot("kule_2_tasarim_renk");
            foreach (var (body, color) in new[] { (0, 1), (2, 2), (3, 4), (1, 1) })
            {
                Card(TowerPart.Govde, body, 1f);
                Card(TowerPart.Renk, color, 1f);
                Shot("kule_2_tasarim_renk" + body);
            }
            Card(TowerPart.Cephe, 1, 1.2f);
            Shot("kule_2_tasarim_cephe");
            Card(TowerPart.Isik, 2, 1.6f);
            Shot("kule_2_tasarim_isik");
            Card(TowerPart.Meydan, 3, 4.2f);
            Shot("kule_2_tasarim_meydan");
            Card(TowerPart.Meydan, 1, 1f);
            Card(TowerPart.Melodi, 3, 1.2f);
            Shot("kule_2_tasarim_beste");
            Tap("BIRAK", 0.3f);
            Card(TowerPart.Melodi, 1, 0.9f);
            Shot("kule_2_tasarim_melodi");
            Card(TowerPart.Kadran, 2, 1f);
            Card(TowerPart.Cati, 2, 1f);
            Card(TowerPart.Govde, 1, 1f);
            Shot("kule_2_tasarim_govde");
            g.ApproveTower();
            Use(g, Place.Tower);
            Shot("kule_3_atolye");
            Tap("ÇANI DÖK", 0.5f);
            var game = Object_.Find<SceneGame>();
            var finger = new UnityEngine.EventSystems.PointerEventData(null) { pointerId = 0, position = new Vector2(540f, 900f) };
            game.OnPointerDown(finger);
            Lite.Frames(3.2f);
            Shot("kule_4_can");
            game.OnPointerUp(finger);
            Tap("BIRAK", 0.3f);
            g.FinishTowerJob(TowerJob.Can, 3);
            Use(g, Place.Tower);
            Tap("BİRLEŞTİR", 0.8f);
            Shot("kule_5_kadran");
            Tap("BIRAK", 0.3f);
            g.FinishTowerJob(TowerJob.Kadran, 2);
            Use(g, Place.Tower);
            Shot("kule_6_vinc_yolda");
            Use(g, Place.Map);
            Shot("kule_harita_1");
            PassDay(g);
            Use(g, Place.Tower);
            Shot("kule_6_vinc");
            Tap("KULEYİ DİZ", 1.4f);
            Shot("kule_7_diz");
            Tap("BIRAK", 0.3f);
            g.FinishTowerJob(TowerJob.Insaat, 3);
            Use(g, Place.Tower);
            Shot("kule_8_dikildi");
            Tap("MAKİNEYİ KUR", 1f);
            Shot("kule_9_makine");
            Tap("BIRAK", 0.3f);
            g.FinishTowerJob(TowerJob.Makine, 3);
            Use(g, Place.Tower);
            Shot("kule_a_ortulu");
            Use(g, Place.Map);
            Shot("kule_harita_2");
            Until(g, () => g.Tower.Stage == TowerStage.Opening);
            Use(g, Place.Tower);
            Shot("kule_b_acilis");
            g.OpenTower();
            Use(g, Place.Tower);
            Shot("kule_c_bitti");
            Tap("KULEYİ SÜSLE", 0.8f);
            Shot("kule_d_susle");
            studio = Play<MiniTowerDesigner>();
            Card(TowerPart.Cephe, 4, 1.2f);
            Shot("kule_d_susle_cephe");
            Tap("Vazgeç", 0.5f);
            Use(g, Place.Map);
            Shot("kule_harita_3");
        }

        // ------------------------------------------------------------------
        //  Sürprizler: elektrik kesintisi, deli müşteri, gece kapısı

        /// <summary>Takvim yaprağında istenen olayların olduğu sabah (eşyalı dükkânda).</summary>
        private static ShopGame CalendarDay(string district, Func<List<DayItem>, bool> want)
        {
            for (int seed = 40; seed < 90; seed++)
            {
                var g = Furnished(seed, 23, district);
                g.State.news.Clear();
                for (int day = 20; day < 110; day++)
                {
                    g.State.day = day;
                    if (!g.MasterVisitToday && want(DayPages.For(g)))
                    {
                        g.State.lastReport = new DayReport { day = day - 1, moneyStart = 100000, moneyEnd = 148500 };
                        return g;
                    }
                }
            }
            throw new Exception("böyle bir gün yok");
        }

        private static void Takvim(string name, string district, Func<List<DayItem>, bool> want, bool tear = false, bool open = false)
        {
            var g = CalendarDay(district, want);
            Use(g, Place.Map);
            typeof(DayCalendar).GetField("_tornKey", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            _ui.GoTo(Place.Shop);
            if (tear)
                for (int i = 0; i < 4; i++)
                {
                    Lite.Frames(i == 0 ? 0.3f : 0.38f);
                    Shot(name + "_kopus" + i);
                }
            Lite.Frames(4f);
            Shot(name);
            if (!open) return;
            DayCalendar.Open(_ui, 0);
            Lite.Frames(1f);
            Shot(name + "_acik");
            _ui.GetComponentsInChildren<Button>().Last(b => TextOf(b).Contains(DayPages.For(g)[1].Title)).onClick.Invoke();
            Lite.Frames(1f);
            Shot(name + "_acik2");
            _ui.GetComponentsInChildren<Button>().Last(b => TextOf(b).Contains("TAMAM")).onClick.Invoke();
            Lite.Frames(0.5f);
            g.StartDay();
            Use(g, Place.Shop);
            Shot(name + "_dukkan_acik");
        }

        private static void Sahne_takvim_a() => Takvim("takvim_a_sakin", "mahalle", i => i[0].Id == DayPages.AdviceId, true);
        private static void Sahne_takvim_b() => Takvim("takvim_b_tek", "carsi", i => i.Count == 1 && i[0].Id == "turist");
        private static void Sahne_takvim_c() => Takvim("takvim_c_cakisma", "kadikoy", i => i.Count == 3 && i[0].Id == "fuar" && i[1].Id == "maas", false, true);
        private static void Sahne_takvim_d() => Takvim("takvim_d_kalabalik", "bagdat", i => i.Count >= 5, false, true);
        private static void Sahne_takvim_e() => Takvim("takvim_e_iki", "nisantasi", i => i.Count == 2 && i[0].Id == "mac");

        /// <summary>Her şeyin üst üste geldiği gün: pencere kısa ekrana da sığmalı.</summary>
        private static void Sahne_takvim_f()
        {
            var g = CalendarDay("mahalle", i => i.Count >= 5);
            int day = g.State.day;
            g.State.news.Add(new NewsItem { day = day, title = "DÜKKÂNA HIRSIZ GİRDİ!", body = "Hırsız 2 saat götürdü: Emektar ve Halı Saha. Güvenlik şirketi haritada.", bad = true, icon = "mask" });
            g.State.news.Add(new NewsItem { day = day, title = "BAYİDEN SAAT GELDİ", body = "Siparişin sıfır, kutulu ve garanti belgeli olarak vitrine kondu.", icon = "truck" });
            g.State.orders.Add(new CollectorOrder { name = "Nazım Bey", status = (int)OrderStatus.Accepted, offeredDay = day, days = 1, minTier = (int)WatchTier.Luks, minCondition = 2 });
            g.State.trends.Add(new TrendState { category = 0, announceDay = day, startDay = day + 1, endDay = day + 3, percent = 60 });
            Use(g, Place.Shop);
            Lite.Frames(3f);
            Shot("takvim_f_her_sey");
            DayCalendar.Open(_ui, 0);
            Lite.Frames(1f);
            Shot("takvim_f_her_sey_acik");
        }

        private static void Sahne_takvim_misafir()
        {
            var g = Furnished(13, 23, "nisantasi");
            g.State.day = Calendar.CompetitionDay(13, 1);
            g.State.bankDebt = 500000;
            g.State.collectorDay = g.State.day;
            Use(g, Place.Shop);
            Shot("takvim_misafir");
        }

        private static void Sahne_kesinti()
        {
            var g = Morning(52, 23);
            g.CheatPowerCut();
            Use(g, Place.Shop);
            Shot("kesinti_1_sabah");
            g.StartDay();
            Until(g, n => n.PlayerBuys && !n.IsTrade && Fakes.CanBeFaked(n.Customer.Watch.Model));
            g.Current.Customer.Watch.fake = true;
            g.Current.Customer.Watch.fakeTells = 7;
            Use(g, Place.Shop);
            Shot("kesinti_2_satici");
            g.InspectCurrent(FakeCheck.Dial);
            g.InspectCurrent(FakeCheck.Movement);
            FakeInspector.OpenForDeal(_ui);
            Lite.Frames(1f);
            Shot("kesinti_3_fener");
            var light = _ui.GetComponentsInChildren<Lantern>().First(l => l.GetComponent<RawImage>().raycastTarget);
            light.MoveTo(new Vector2(-20f, 20f));
            Lite.Frames(1f);
            Shot("kesinti_4_fener_kadranda");
            Tap("Kapat", 1f);
            Use(g, Place.Cabinet);
            Shot("kesinti_5_vitrin");
        }

        private static void Sahne_deli()
        {
            var g = Morning(52, 24);
            g.StartDay();
            g.CheatOddball();
            Until(g, n => n.IsVisit);
            foreach (var id in Oddballs.All.Select(o => o.Id))
            {
                g.State.oddId = id;
                var copy = Copy(g);
                Use(copy, Place.Shop);
                Shot("deli_" + id + "_1");
                Tap(copy.Current.Odd.Replies[id.Length % 2].Label, 1f);
                if (id == "riza1" || id == "kum" || id == "fenomen") Shot("deli_" + id + "_2");
            }
        }

        /// <summary>Oyunun kaydından yeni bir oyun.</summary>
        private static ShopGame Copy(ShopGame g) => new ShopGame(System.Text.Json.JsonSerializer.Deserialize<GameState>(
            System.Text.Json.JsonSerializer.Serialize(g.State, Fields), Fields));

        private static readonly System.Text.Json.JsonSerializerOptions Fields = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

        private static ShopGame Knock(KnockKind kind, int skip = 0)
        {
            for (int day = 20; day < 600; day++)
            {
                var g = Morning(31, day);
                g.StartDay();
                while (g.Phase == DayPhase.Open)
                {
                    if (g.Current != null && g.Current.IsOpen) g.Reject();
                    else if (!g.NextCustomer().Ok) g.CloseDay();
                }
                g.State.knock = new KnockState();
                g.State.nextKnockDay = 0;
                g.CheatKnock();
                if (g.KnockPending && g.State.knock.Kind == kind && g.State.knock.signs != 0 && skip-- <= 0) return g;
            }
            throw new Exception("kapı çalmadı: " + kind);
        }

        private static void Gece(KnockKind kind, int question, string act, int skip = 0)
        {
            string name = "gece_" + kind + "_";
            var g = Knock(kind, skip);
            Use(g, Place.Shop);
            Shot(name + "1");
            Tap(question == 1 ? "KİMSİN" : "SAATİ GÖSTER", 1.2f);
            Shot(name + "2");
            Tap(act == "AÇMA" ? "AÇMA" : "KAPIYI AÇ", kind == KnockKind.Robber ? 1.1f : 1.6f);
            Shot(name + "3");
            if (act == null || act == "AÇMA" || !g.KnockPending) { Tap("HESABI KAPAT", 0.5f); Shot(name + "5_fis"); return; }
            if (act == "PAZARLIK ET") { Tap(act, 1f); Shot(name + "4"); if (!g.KnockPending) return; act = "AL"; }
            var b = _ui.GetComponentsInChildren<Button>().First(x => TextOf(x).StartsWith(act));
            b.onClick.Invoke();
            Lite.Frames(1.6f);
            Shot(name + "5");
        }

        private static void Sahne_gece_a() => Gece(KnockKind.Bargain, 1, "PAZARLIK ET");
        private static void Sahne_gece_b() => Gece(KnockKind.Treasure, 2, "AL");
        private static void Sahne_gece_c() => Gece(KnockKind.Stolen, 1, "İSTEMEM");
        private static void Sahne_gece_d() => Gece(KnockKind.Fake, 2, "AL");
        private static void Sahne_gece_e() => Gece(KnockKind.Robber, 1, null);
        private static void Sahne_gece_f() => Gece(KnockKind.Finder, 2, null);
        private static void Sahne_gece_g() => Gece(KnockKind.Riza, 1, null);
        private static void Sahne_gece_h() => Gece(KnockKind.Robber, 2, "AÇMA", 2);
    }
}
