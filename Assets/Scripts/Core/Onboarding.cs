using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// İlk günlerin küçük görevlerinden biri: ekranın altındaki şeritte kısa adıyla durur, el yolu gösterir.
    /// Yapılınca küçük bir harçlık verir. Hiçbiri zorunlu değildir; o an yapılamayan görev atlanır, sonra döner.
    /// </summary>
    public sealed class GuideQuest
    {
        public readonly string Id;
        public readonly int Day;       // en erken bu gün çıkar
        public readonly string Title;  // şeritte: birkaç kelime
        public readonly string Why;    // altında: neden (tek kısa cümle)
        public readonly string Icon;
        public readonly long Reward;

        /// <summary>Elin göstereceği yer işaretleri (Tutorial.Tag), hedefe en yakından en uzağa.</summary>
        public readonly string[] Path;

        internal readonly Func<ShopGame, bool> Done;
        private readonly Func<ShopGame, bool> _can; // null: her zaman yapılabilir

        internal GuideQuest(string id, int day, string title, string why, string icon, long reward, string[] path,
            Func<ShopGame, bool> done, Func<ShopGame, bool> can = null)
        {
            Id = id;
            Day = day;
            Title = title;
            Why = why;
            Icon = icon;
            Reward = reward;
            Path = path;
            Done = done;
            _can = can;
        }

        /// <summary>Görev şu an yapılabilir mi (temizlenecek kirli saat var mı gibi).</summary>
        public bool Can(ShopGame g) => _can == null || _can(g);
    }

    /// <summary>
    /// İlk günler rehberi: yeni oyunda ilk <see cref="Days"/> gün oyuncuyu dükkân, telefon, mobilyacı, toptancı, banka,
    /// reklam ajansı gibi her yere bir kez götürür. Günde iki üç küçük görev.
    /// </summary>
    public static class Onboarding
    {
        public const int Days = 5;

        /// <summary>Uğranınca biten görevlerin işaretleri (ekran açılınca ShopGame.GuideVisit ile bildirilir).</summary>
        public const string Supplier = "supplier", Bank = "bank", Auction = "auction", Calendar = "calendar",
            Ads = "ads", Security = "security", SariSite = "sarisite", Price = "price";

        public static readonly IReadOnlyList<GuideQuest> All = new List<GuideQuest>
        {
            // 1. gün: dükkân, vitrin, telefon
            new GuideQuest("open", 1, "Dükkânı aç", "Müşteriler kapıda", "shop", 100,
                new[] { "shop.open", "tab.0" }, g => g.Phase != DayPhase.Morning || g.State.day > 1),
            new GuideQuest("serve", 1, "2 müşteriyle ilgilen", "Pazarlık et, para kazan", "people", 100,
                new[] { "tab.0" }, g => g.State.stats.customersServed >= 2),
            new GuideQuest("price", 1, "Bir etiketi değiştir", "Vitrindeki fiyatı sen belirlersin", "tag", 100,
                new[] { "cab.plus", "cab.slot", "shop.cabinet", "tab.0" }, g => g.GuideMarked(Price), g => g.StockCount > 0),
            new GuideQuest("share", 1, "Saatgram'da saat paylaş", "Takipçi, yeni müşteri demek", "phone", 500,
                new[] { "post.scene", "post.watch", "social.share", "phone.social", "tab.2" }, g => g.State.lastPostDay > 0, g => g.StockCount > 0),

            // 2. gün: mobilyacı, toptancı
            new GuideQuest("furniture", 2, "Mobilyacıdan eşya al", "Eşyalar müşteri ve itibar getirir", "sofa", 200,
                new[] { "shop.buyitem", "map.furniture", "tab.1" }, g => g.State.shops.Exists(s => s.furniture.Count > 0 || s.goods.Count > RoomGoods.Starter.Length)),
            new GuideQuest("supplier", 2, "Toptancıya uğra", "Vitrinin boş kalmasın", "truck", 100,
                new[] { "map.supplier", "tab.1" }, g => g.GuideMarked(Supplier)),

            // 3. gün: tamir, banka, mezat
            new GuideQuest("repair", 3, "Kirli bir saati temizle", "Temiz saat daha pahalıya satılır", "sparkle", 200,
                new[] { "repair.self", "cab.repair", "cab.dirty", "shop.cabinet", "tab.0" },
                g => g.State.stats.repairsDone[Repairs.KindIndex(WatchDefect.Kirli)] > 0,
                g => g.State.inventory.Exists(w => Repairs.Has(w.defects, WatchDefect.Kirli))),
            new GuideQuest("bank", 3, "Zaman Bank'a bak", "Kredi çek, birikimini değerlendir", "bank", 100,
                new[] { "phone.bank", "tab.2" }, g => g.GuideMarked(Bank)),
            new GuideQuest("auction", 3, "Canlı Mezat'a gir", "Ucuza saat kapabilirsin", "gavel", 100,
                new[] { "phone.auction", "tab.2" }, g => g.GuideMarked(Auction)),

            // 4. gün: takvim, reklam
            new GuideQuest("calendar", 4, "Takvime bak", "Kira günü ve bayramlar orada", "calendar", 100,
                new[] { "phone.calendar", "tab.2" }, g => g.GuideMarked(Calendar)),
            new GuideQuest("ads", 4, "Reklam ajansına uğra", "Reklam müşteri getirir", "megaphone", 150,
                new[] { "map.ads", "tab.1" }, g => g.GuideMarked(Ads)),

            // 5. gün: güvenlik, Sarı Site
            new GuideQuest("security", 5, "Güvenlik şirketine uğra", "Pahalı saat güvenlik ister", "shield", 150,
                new[] { "map.security", "tab.1" }, g => g.GuideMarked(Security)),
            new GuideQuest("sarisite", 5, "Sarı Site'ye bak", "Eleman, dükkân, araba burada", "home", 300,
                new[] { "phone.sarisite", "tab.2" }, g => g.GuideMarked(SariSite)),
        };

        public static GuideQuest Get(string id)
        {
            foreach (var q in All) if (q.Id == id) return q;
            return null;
        }

        /// <summary>O gün çıkan görev sayısı.</summary>
        public static int CountOfDay(int day)
        {
            int n = 0;
            foreach (var q in All) if (q.Day == day) n++;
            return n;
        }
    }
}
