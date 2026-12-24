using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Saatgram: Akış (hikâyeler, beğeniler, gündem, gönderiler), Paylaş (bugünün fotoğrafı), Mesajlar
    // (PhoneScreen.Messages.cs) ve Profil. Gündem resimleri ve hikâye halkası Art/Phone, çekim yerleri Art/Saatgram.
    public sealed partial class PhoneScreen
    {
        private enum SocialTab
        {
            Feed,
            Share,
            Inbox,
            Profile,
        }

        private const int StoryCount = 5;
        private const float StorySize = 148f;
        private const float BannerAspect = 1000f / 420f;
        private const int ShareColumns = 3;
        private const int ResultPhotos = 3;
        private static readonly Color Pink = Theme.Hex(0xE0457B);
        private static readonly Color PinkSoft = Theme.Hex(0xFFC4DC);

        private SocialTab _social = SocialTab.Feed;
        private readonly HashSet<string> _liked = new HashSet<string>(); // beğendiğin gönderiler (kaydedilmez)

        /// <summary>Saatgram'ın Paylaş sayfasını açar (ana ekrandaki hatırlatma).</summary>
        private void OpenShare()
        {
            Open(App.Social);
            GoSocial(SocialTab.Share);
        }

        private void GoSocial(SocialTab tab)
        {
            _social = tab;
            Ui.RefreshNow();
        }

        private bool CanShare => !Game.PostedToday && Game.State.inventory.Count > 0;

        private void BuildSocial(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var chat = _chatId != 0 ? g.FindSocialDeal(_chatId) : null;
            if (chat != null)
            {
                BuildChat(host, area, chat);
                return;
            }
            _chatId = 0;

            RectTransform tabs;
            var page = TabBar(area, AppShade(App.Social), out tabs);
            SocialTabButton(tabs, SocialTab.Feed, "Akış", "home", g.UnseenPostResults.Count + g.UnseenTrends > 0);
            Tutorial.Tag(SocialTabButton(tabs, SocialTab.Share, "Paylaş", "camera", CanShare), "social.share");
            SocialTabButton(tabs, SocialTab.Inbox, "Mesajlar", "chat", g.SocialUnread > 0);
            SocialTabButton(tabs, SocialTab.Profile, "Profil", "people", false);

            switch (_social)
            {
                case SocialTab.Share: BuildShare(host, page); break;
                case SocialTab.Inbox: BuildInbox(host, page); break;
                case SocialTab.Profile: BuildProfile(host, page); break;
                default: BuildFeed(host, page); break;
            }
            Tutorial.Offer("saatgram"); // kısa film: paylaş, beğeni topla, müşteri gelsin
        }

        private Button SocialTabButton(RectTransform tabs, SocialTab tab, string label, string icon, bool dot)
        {
            bool on = _social == tab;
            return TabButton(tabs, on, label, icon, PinkSoft, Color.white, Theme.Hex(0xB02A68), dot && !on, () => GoSocial(tab));
        }

        // ------------------------------------------------------------------
        //  Akış
        // ------------------------------------------------------------------

        private void BuildFeed(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var list = host.MakeScrollIn(area, 22f, 40f, 22f, 26);

            // Gece gelen beğeniler: Saatgram açılınca bir kez gösterilir.
            var unseen = g.UnseenPostResults;
            if (unseen.Count > 0)
            {
                foreach (var p in unseen) _freshPosts.Add(p.day);
                g.MarkPostResultsSeen();
            }
            Stories(list);
            if (_freshPosts.Count > 0) Results(list);
            var trends = g.VisibleTrends;
            if (trends.Count > 0)
            {
                foreach (var t in trends) TrendCard(host, list, t);
                g.MarkTrendsSeen();
            }
            ListingPost(list, PostPhotoHeight);
            Feed(list);
        }

        /// <summary>Tepedeki yuvarlak hikâyeler: sen, satılık saat ve başkalarının gönderileri; dokununca gönderi açılır.</summary>
        private void Stories(RectTransform list)
        {
            var g = Game;
            var row = UIKit.MakeRow(list, 6f, true, TextAnchor.UpperCenter);

            // Sen: bugün paylaşmadıysan "+" ile Paylaş sayfası, paylaştıysan gönderin
            var mine = OwnPostOn(g.State.day);
            var own = Story(row, mine != null ? "Hikâyen" : "Paylaş", mine == null, () =>
            {
                if (mine != null) ShowPost(mine);
                else GoSocial(SocialTab.Share);
            });
            var ownView = mine != null ? OwnView(mine) : null;
            if (ownView != null) StoryPhoto(own, ownView);
            else
            {
                var ic = UIKit.MakeIcon(own, "camera", StorySize * 0.42f, Theme.OnGold);
                UIKit.Place(ic.rectTransform, StorySize * 0.42f, StorySize * 0.42f);
                own.GetComponent<Image>().color = Theme.Gold;
            }

            int left = StoryCount - 1;
            var sale = g.SocialListing;
            if (sale != null && sale.Model != null)
            {
                left--;
                StoryPhoto(Story(row, sale.who, false, () => ShowListing()), ListingView(sale));
            }
            foreach (var p in SocialMedia.Feed(g.State.seed, g.State.day, FeedToday, g.TodayWeather, 0))
            {
                var v = FeedView(p);
                if (v == null || left-- <= 0) continue;
                StoryPhoto(Story(row, v.Author, false, () => ShowView("@" + v.Author, v)), v);
            }
        }

        private static RectTransform Story(RectTransform row, string name, bool plus, Action open)
        {
            var cell = UIKit.MakeImage(row, null, new Color(0f, 0f, 0f, 0f), "Story");
            UIKit.SetLayout(cell.gameObject, minHeight: StorySize + 46f, preferredWidth: 0f, preferredHeight: StorySize + 46f, flexibleWidth: 1f);
            UIKit.AddButton(cell, open);
            var ring = UIKit.MakeArt(cell.transform, "Phone/hikaye", "Ring");
            UIKit.PlaceTop(ring.rectTransform, 0f, 0f, StorySize, StorySize);
            var disc = UIKit.MakeCircle(cell.transform, CardDark, "Disc");
            UIKit.PlaceTop(disc.rectTransform, 0f, 13f, StorySize - 26f, StorySize - 26f);
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (plus)
            {
                var dot = UIKit.MakeCircle(cell.transform, Pink, "Plus");
                UIKit.PlaceTop(dot.rectTransform, StorySize * 0.36f, StorySize - 52f, 50f, 50f);
                UIKit.Place(UIKit.MakeIcon(dot.transform, "plus", 30f, Color.white).rectTransform, 30f, 30f);
            }
            var label = UIKit.MakeLabel(cell.transform, name.Length > 12 ? name.Substring(0, 11) + "…" : name, 23, Theme.TextSoft, TextAnchor.MiddleCenter);
            UIKit.PlaceTop(label.rectTransform, 0f, StorySize + 6f, 190f, 34f);
            return disc.rectTransform;
        }

        private static void StoryPhoto(RectTransform disc, PostView v)
        {
            var photo = PostPhoto.Create(disc, v.Scene, v.Model, v.Defects, v.Extras);
            UIKit.Stretch(photo);
        }

        private void ShowView(string title, PostView v)
        {
            var modal = Modal.Open(Ui.OverlayLayer, title);
            PostCard(modal.Body, v, ModalPhotoHeight);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, null, 96f, 32);
        }

        /// <summary>Gece gelen beğeniler: son gönderilerin fotoğrafları ve kazanılan takipçi.</summary>
        private void Results(RectTransform list)
        {
            var g = Game;
            int likes = 0, gained = 0;
            var fresh = new List<SocialPost>();
            foreach (var post in g.State.posts)
            {
                if (!_freshPosts.Contains(post.day) || Catalog.Get(post.modelId) == null) continue;
                fresh.Add(post);
                likes += post.likes;
                gained += post.gained;
            }
            if (fresh.Count == 0) return;
            var card = UIKit.MakeCard(list, Theme.Hex(0xA32A66), 24, 18f, false);
            var head = UIKit.MakeRow(card, 18f);
            UIKit.MakeIcon(head, "heart", 84f, Color.white);
            var col = UIKit.MakeColumn(head, 0f);
            UIKit.MakeBold(col, Digits(likes) + " beğeni aldın!", 42, Color.white);
            UIKit.MakeBold(col, "+" + Digits(gained) + " takipçi" + (fresh.Count > ResultPhotos ? ", " + fresh.Count + " gönderiden" : ""), 28, PinkSoft);
            var row = PhotoRow(card);
            for (int i = 0; i < fresh.Count && i < ResultPhotos; i++) GridPhoto(row, fresh[i]);
            FillRow(row, Mathf.Min(fresh.Count, ResultPhotos), ResultPhotos);
        }

        /// <summary>Gündem haberi: hangi tarz saatin fiyatı fırladı, ne kadar sürecek, vitrinde kaç tane var.</summary>
        private void TrendCard(ScreenHost host, RectTransform list, TrendState t)
        {
            var g = Game;
            bool rumor = t.Rumor(g.State.day);
            float width = AdCardWidth(host), height = width / BannerAspect;
            RectTransform photo;
            Image card;
            var body = PhotoCard(list, height, out photo, out card);
            CoverPhoto(UIKit.MakeArt(photo, rumor ? "Phone/soylenti" : "Phone/trend", "Banner"), 0.5f, BannerAspect);
            AdTag(photo, rumor ? "SÖYLENTİ" : "GÜNDEM", new Color(0f, 0f, 0f, 0.38f), Color.white, rumor ? "chat" : "arrowup");

            var percent = UIKit.MakeBold(photo, "+%" + t.percent, 104, Color.white);
            UIKit.AddShadow(percent, new Color(0f, 0f, 0f, 0.35f), 4f);
            UIKit.Set(percent.rectTransform, Vector2.zero, Vector2.zero, new Vector2(30f, 80f), new Vector2(520f, 124f));
            var name = UIKit.MakeBold(photo, Trends.Name(t.Category), 36, Color.white);
            UIKit.AddShadow(name, new Color(0f, 0f, 0f, 0.35f), 3f);
            UIKit.Set(name.rectTransform, Vector2.zero, Vector2.zero, new Vector2(34f, 28f), new Vector2(560f, 52f));

            // Dairenin içinde o tarzdan bir saat (vitrinindeki varsa o)
            var mine = g.WatchesIn(t.Category);
            var star = mine.Count > 0 ? mine[0].Model : TrendModel(t);
            if (star != null)
            {
                float h = height * 0.86f, w = h / WatchIcon.Aspect;
                var pic = WatchIcon.Create(photo, star, w, mine.Count > 0 ? mine[0].defects : 0);
                UIKit.Set(pic, new Vector2(0.76f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            }

            Wrapped(body, Trends.Headline(t), 28, Theme.Text);
            int days = t.endDay - t.startDay + 1;
            AdPair(body, rumor ? "Başlangıcı" : "Süresi", rumor ? "Yarın, " + days + " gün" : t.endDay == g.State.day ? "Sadece bugün!" : "Bugün ve yarın", Theme.Text,
                "Vitrininde", mine.Count == 0 ? "Hiç yok" : mine.Count + " saat", mine.Count > 0 ? Theme.PositiveText : Theme.TextSoft);
            string tip = mine.Count == 0 ? (rumor ? "Bugün bulursan yarın kârlı satarsın." : "Satıcılar da trendi duydu, biraz pahalı ister.")
                : rumor ? "Satma, yarını bekle!" : "Alıcılar bunlar için daha çok verir, etiketi yükselt!";
            Wrapped(body, tip, 25, mine.Count == 0 ? Theme.TextMuted : rumor ? Theme.Warning : Theme.PositiveText);
        }

        private WatchModel TrendModel(TrendState t)
        {
            var fits = new List<WatchModel>();
            foreach (var m in Catalog.Models)
                if ((int)m.Tier <= Game.MaxTradeTier && Trends.Matches(m, t.Category)) fits.Add(m);
            return fits.Count == 0 ? null : fits[(t.startDay * 7 + t.headline) % fits.Count];
        }

        // ------------------------------------------------------------------
        //  Paylaş
        // ------------------------------------------------------------------

        private void BuildShare(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var list = host.MakeScrollIn(area, 22f, 40f, 20f, 26);
            if (g.PostedToday)
            {
                AdStrip(list, "Bugünkü gönderin yayında. Beğenileri yarın sabah belli olur.", Theme.Hex(0x2E7D5B), "check");
                var today = OwnPostOn(g.State.day);
                if (today != null) PostCard(list, OwnView(today), PostPhotoHeight);
                return;
            }
            if (g.State.inventory.Count == 0)
            {
                IconLine(Card(list), "camera", Pink, "Paylaşacak saatin yok", "Önce vitrine bir saat koy, sonra fotoğrafını çek.");
                return;
            }

            AdHeading(list, "Bugünkü çekim yerleri");
            var scenes = g.TodayPostScenes;
            RectTransform row = null;
            int columns = scenes.Count == 4 ? 4 : ShareColumns; // dört yer tek sıraya sığar
            for (int i = 0; i < scenes.Count; i++)
            {
                if (i % columns == 0) row = UIKit.MakeRow(list, 12f, true);
                SceneChip(row, scenes[i]);
            }
            FillRow(row, scenes.Count, columns);

            AdHeading(list, "Hangi saati çekelim?");
            var watches = g.State.inventory;
            for (int i = 0; i < watches.Count; i++)
            {
                if (i % ShareColumns == 0) row = UIKit.MakeRow(list, 12f, true);
                var pick = ShareTile(row, watches[i]);
                if (i == 0) Tutorial.Tag(pick, "post.watch"); // öğreticinin eli ilk saati gösterir
            }
            FillRow(row, watches.Count, ShareColumns);
        }

        /// <summary>Çekim yerinin küçük resmi ve adı.</summary>
        private static void SceneChip(RectTransform row, PostScene scene)
        {
            var frame = UIKit.MakePanel(row, CardDark, 24f, "Scene");
            UIKit.SetLayout(frame.gameObject, minHeight: 168f, preferredWidth: 0f, preferredHeight: 168f, flexibleWidth: 1f);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            CoverPhoto(UIKit.MakeArt(frame.transform, "Saatgram/" + PostScenes.Id(scene), "Photo"), 0.5f, SceneAspect43);
            UIKit.MakeShadeOverlay(frame.transform, new Color(0f, 0f, 0f, 0.8f)).raycastTarget = false;
            var name = UIKit.MakeBold(frame.transform, PostScenes.Name(scene), 24, Color.white, TextAnchor.LowerCenter);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Stretch(name.rectTransform, 6f, 6f, 0f, 10f);
        }

        private Button ShareTile(RectTransform row, WatchItem w)
        {
            const float height = 330f;
            var tile = UIKit.MakePanel(row, CardDark, 26f, "Tile");
            UIKit.SetLayout(tile.gameObject, minHeight: height, preferredWidth: 0f, preferredHeight: height, flexibleWidth: 1f);
            var pic = WatchIcon.Create(tile.transform, w.Model, 152f, w.defects);
            UIKit.Set(pic, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(152f, 152f * WatchIcon.Aspect));
            var name = UIKit.MakeBold(tile.transform, w.Model.Name, 24, Theme.Text, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.DockBottom(name.rectTransform, 74f, 12f);
            name.rectTransform.offsetMin += new Vector2(12f, 0f);
            name.rectTransform.offsetMax -= new Vector2(12f, 0f);
            bool trend = Game.IsTrending(w);
            if (trend || w.box)
            {
                var tag = UIKit.MakeTag(tile.transform, trend ? "TREND" : "KUTULU", trend ? Theme.Positive : Theme.Hex(0x7A5230), Color.white, 18, 34f);
                UIKit.FitContent(tag.gameObject, true, false);
                UIKit.Set(tag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(0f, 34f));
            }
            var cam = UIKit.MakeCircle(tile.transform, Pink, "Camera");
            UIKit.Set(cam.rectTransform, Vector2.one, Vector2.one, new Vector2(-12f, -12f), new Vector2(54f, 54f));
            UIKit.Place(UIKit.MakeIcon(cam.transform, "camera", 32f, Color.white).rectTransform, 32f, 32f);
            return UIKit.AddButton(tile, () => AskPostScene(w));
        }

        /// <summary>Son satırı boş hücrelerle doldurur (öğeler aynı boyda kalsın).</summary>
        private static void FillRow(RectTransform row, int count, int columns)
        {
            if (row == null) return;
            for (int i = count % columns; i != 0 && i < columns; i++) UIKit.EqualWidth(UIKit.MakeRect("Empty", row));
        }

        // ------------------------------------------------------------------
        //  Profil
        // ------------------------------------------------------------------

        private void BuildProfile(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var s = g.State;
            var list = host.MakeScrollIn(area, 0f, 40f, 18f, 0);

            // Kapak: dükkânının bugünkü hâli; altına taşan profil resmi
            float width = PhotoWidth(host);
            var cover = PhotoFrame(list, width * 0.42f);
            var img = UIKit.MakeArt(cover, ShopPhoto(g.ActiveShop, g.Phase == DayPhase.Evening), "Photo");
            CoverPhoto(img, ShopPhotoKeep);
            SignName(img.rectTransform, g.ActiveShop, width);

            var body = AdBody(list);
            var top = UIKit.MakeRow(body, 22f);
            var ring = UIKit.MakeRect("Avatar", top);
            UIKit.FixedSize(ring.gameObject, 170f, 170f);
            var art = UIKit.MakeArt(ring, "Phone/hikaye", "Ring");
            UIKit.Stretch(art.rectTransform);
            var disc = UIKit.MakeCircle(ring, Theme.Gold, "Disc");
            UIKit.Stretch(disc.rectTransform, 14f, 14f, 14f, 14f);
            UIKit.Place(UIKit.MakeIcon(disc.transform, "watch", 84f, Theme.OnGold).rectTransform, 84f, 84f);
            var col = UIKit.MakeColumn(top, 4f);
            UIKit.MakeBold(col, ShopNames.Label(g.ActiveShop), 38, Color.white).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(col, "@" + Handle(), 27, PinkSoft);
            Wrapped(col, "Saat alır, satar, tamir ederiz. " + g.ActiveDistrict.Name + " dükkânımıza bekleriz!", 25, Theme.TextMuted);

            var stats = AdStats(body);
            AdStat(stats, "camera", s.posts.Count.ToString(), "gönderi");
            AdStat(stats, "people", Digits(s.followers), "takipçi");
            AdStat(stats, "shop", "+" + g.SocialCustomers, "müşteri/gün", g.SocialCustomers > 0 ? Theme.PositiveText : Theme.Text);

            var goal = Card(body, 24, 12f);
            if (g.SocialCustomers < SocialMedia.MaxCustomers)
            {
                int per = SocialMedia.FollowersPerCustomer;
                UIKit.MakeBold(goal, "Yeni müşteriye " + Digits(per - s.followers % per) + " takipçi kaldı", 29, Theme.Text);
                Progress(goal, (float)(s.followers % per) / per, Pink);
                UIKit.MakeLabel(goal, "Her " + per + " takipçi, günde 1 müşteri daha demek.", 24, Theme.TextMuted);
            }
            else UIKit.MakeBold(goal, "Takipçilerin günde +" + SocialMedia.MaxCustomers + " müşteri getiriyor. Bundan fazlası yok!", 27, Theme.PositiveText)
                .horizontalOverflow = HorizontalWrapMode.Wrap;

            AdHeading(body, "Gönderilerin");
            if (s.posts.Count > 0) ProfileGrid(body);
            else
            {
                AdNote(body, "Henüz bir şey paylaşmadın. İlk fotoğrafını çek, takipçiler gelmeye başlasın.");
                UIKit.MakeButton(body, "İLK GÖNDERİNİ PAYLAŞ", ButtonStyle.Gold, () => GoSocial(SocialTab.Share), "camera", 104f, 34);
            }
        }

        private string Handle()
        {
            return "saatci." + Game.ActiveShop.districtId;
        }

        // ------------------------------------------------------------------
        //  Gönderiler
        // ------------------------------------------------------------------

        // Saatgram gönderileri
        private const float PostPhotoHeight = 675f;  // telefondaki kart 900 birim genişliğinde, fotoğraf 4:3
        private const float ModalPhotoHeight = 600f; // açılır penceredeki kart biraz daha dar
        private const float ScenePhotoHeight = 300f; // sahne seçimindeki küçük fotoğraflar
        private const float SceneAspect43 = 4f / 3f;  // Art/Saatgram arka planları
        private const float GridCell = 266f;         // profildeki kare fotoğraflar
        private const int FeedToday = 6;
        private const int FeedYesterday = 3;
        private static readonly Color HeartColor = Theme.Hex(0xE0457B);
        private static readonly Color[] AvatarColors =
        {
            Theme.Hex(0x3F7CAC), Theme.Hex(0x8E5BB5), Theme.Hex(0x2E8B6E), Theme.Hex(0xC0563B), Theme.Hex(0xB08A2E),
            Theme.Hex(0x5A6B7A), Theme.Hex(0xA6466B),
        };

        /// <summary>Akıştaki bir gönderi (başkasının ya da senin).</summary>
        private sealed class PostView
        {
            public string Author, When, Caption, Likes, CommentAuthor, Comment;
            public string LikeKey;  // başkasının gönderisi: kalbe dokununca beğenilir
            public int LikeCount;
            public PostScene Scene;
            public WatchModel Model;
            public int Defects, Look, Comments;
            public IList<string> Extras;
            public bool Mine, Shop, Fresh, Sale;
        }

        /// <summary>Akış: bugünün ve dünün gönderileri (başkalarının; senin o günkü gönderin de araya girer).</summary>
        private void Feed(RectTransform list)
        {
            var g = Game;
            int day = g.State.day;
            FeedDay(list, SocialMedia.Feed(g.State.seed, day, FeedToday, g.TodayWeather, 0), OwnPostOn(day));
            if (day > 1)
                FeedDay(list, SocialMedia.Feed(g.State.seed, day - 1, FeedYesterday, g.WeatherOn(day - 1), 1), OwnPostOn(day - 1));
        }

        private void FeedDay(RectTransform list, List<FeedPost> posts, SocialPost mine)
        {
            const int at = 1; // senin gönderin ikinci sırada
            bool placed = false;
            for (int i = 0; i < posts.Count; i++)
            {
                if (i == at && mine != null)
                {
                    PostCard(list, OwnView(mine), PostPhotoHeight);
                    placed = true;
                }
                PostCard(list, FeedView(posts[i]), PostPhotoHeight);
            }
            if (!placed && mine != null) PostCard(list, OwnView(mine), PostPhotoHeight);
        }

        private SocialPost OwnPostOn(int day)
        {
            foreach (var p in Game.State.posts)
                if (p.day == day) return p;
            return null;
        }

        private static string Ago(int days) => days <= 0 ? "bugün" : days == 1 ? "dün" : days + " gün önce";

        private PostView FeedView(FeedPost p)
        {
            int day = Game.State.day;
            var model = Catalog.Get(p.ModelId);
            if (model == null) return null;
            return new PostView
            {
                Author = p.Author,
                When = Ago(p.DaysAgo),
                Caption = p.Text,
                LikeCount = p.Likes,
                LikeKey = p.Author + "|" + (day - p.DaysAgo) + "|" + p.ModelId,
                CommentAuthor = p.CommentAuthor,
                Comment = p.Comment,
                Comments = p.Comment == null ? 0 : 1 + p.Likes / 60,
                Scene = p.Scene,
                Model = model,
                Look = p.Look,
                Extras = Others(p),
                Shop = p.Shop,
            };
        }

        /// <summary>Tepsideki öteki saatler: her modelden bir tane.</summary>
        private static List<string> Others(FeedPost p)
        {
            var list = new List<string>();
            foreach (string id in p.Extras)
                if (id != p.ModelId && !list.Contains(id)) list.Add(id);
            return list;
        }

        private PostView OwnView(SocialPost post)
        {
            var g = Game;
            var model = Catalog.Get(post.modelId);
            if (model == null) return null;
            var v = new PostView
            {
                Author = Handle(),
                When = Ago(g.State.day - post.day),
                Caption = post.caption,
                Likes = post.revealed
                    ? Digits(post.likes) + " beğeni  ·  +" + Digits(post.gained) + " takipçi"
                    : "Beğeniler yarın belli olacak…",
                Scene = SceneOf(post),
                Model = model,
                Defects = post.defects,
                Extras = ExtrasOf(post),
                Mine = true,
                Fresh = _freshPosts.Contains(post.day),
            };
            if (post.revealed)
            {
                SocialMedia.OwnComment(g.State.seed, post.day, out v.CommentAuthor, out v.Comment);
                v.Comments = 1 + post.likes / 60;
            }
            return v;
        }

        private static PostScene SceneOf(SocialPost post) =>
            PostScenes.IsValid(post.scene) ? (PostScene)post.scene : PostScene.Vitrin;

        private static IList<string> ExtrasOf(SocialPost post) =>
            string.IsNullOrEmpty(post.extras) ? null : post.extras.Split(',');

        /// <summary>Gönderi kartı: hesap ve çekim yeri, fotoğraf, beğeniler, saatin adı, açıklama ve ilk yorum. Dönen sütun fotoğrafın altıdır.</summary>
        private RectTransform PostCard(RectTransform parent, PostView v, float photoHeight)
        {
            if (v == null) return null;
            var card = Card(parent, 0, 0f);
            var head = UIKit.MakeRow(card, 16f);
            head.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 18, 14);
            Avatar(head, v);
            var names = UIKit.MakeColumn(head, 2f, 1f);
            var nameRow = UIKit.MakeRow(names, 10f);
            UIKit.MakeBold(nameRow, "@" + v.Author, 28, Theme.Text);
            if (v.Mine) UIKit.MakeTag(nameRow, "SEN", Theme.Gold, Theme.OnGold, 18, 34f);
            else if (v.Shop) UIKit.MakeTag(nameRow, "DÜKKÂN", AppColors[(int)App.Social], Theme.Text, 18, 34f);
            if (v.Fresh) UIKit.MakeTag(nameRow, "YENİ", Theme.Positive, Theme.Text, 18, 34f);
            if (v.Sale) UIKit.MakeTag(nameRow, "SATILIK", Theme.Positive, Theme.Text, 18, 34f, "tag");
            UIKit.MakeLabel(names, PostScenes.Name(v.Scene), 22, Theme.TextMuted);
            UIKit.MakeLabel(head, v.When, 22, Theme.TextMuted, TextAnchor.MiddleRight);

            var photo = PostPhoto.Create(card, v.Scene, v.Model, v.Defects, v.Extras);
            UIKit.SetLayout(photo.gameObject, minHeight: photoHeight, preferredHeight: photoHeight);

            var body = UIKit.MakeColumn(card, 8f);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(24, 24, 14, 24);
            var bar = UIKit.MakeRow(body, 10f);
            Hearts(bar, v);
            if (v.Comments > 0)
            {
                var gap = UIKit.MakeRect("Gap", bar);
                UIKit.FixedSize(gap.gameObject, 12f, 10f);
                UIKit.MakeIcon(bar, "chat", 32f, Theme.TextSoft);
                UIKit.MakeBold(bar, Digits(v.Comments), 26, Theme.TextSoft);
            }
            var fill = UIKit.MakeRect("Fill", bar);
            UIKit.SetLayout(fill.gameObject, flexibleWidth: 1f);
            UIKit.MakeTag(bar, v.Model.FullName, Theme.Shade, Theme.TextSoft, 20, 42f, "watch");
            var caption = UIKit.MakeLabel(body, Rich(v.Author, v.Caption), 26, Theme.TextSoft);
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!string.IsNullOrEmpty(v.Comment))
            {
                if (v.Comments > 1) UIKit.MakeLabel(body, Digits(v.Comments) + " yorumun tümünü gör", 22, Theme.TextDim);
                var comment = UIKit.MakeLabel(body, Rich(v.CommentAuthor, v.Comment), 24, Theme.TextMuted);
                comment.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            return body;
        }

        /// <summary>Kalp ve beğeni sayısı. Başkasının gönderisinde kalbe dokununca beğenirsin (yalnız süs).</summary>
        private void Hearts(RectTransform bar, PostView v)
        {
            bool canLike = v.LikeKey != null;
            var hit = UIKit.MakeImage(bar, null, new Color(0f, 0f, 0f, 0f), "Likes");
            UIKit.HStack(hit.gameObject, 12f, 0, TextAnchor.MiddleLeft).padding = new RectOffset(0, 14, 10, 10);
            var heart = UIKit.MakeIcon(hit.transform, "heart", 44f, HeartColor);
            var count = UIKit.MakeBold(hit.transform, v.Likes, 28, Theme.Text);
            if (!canLike) return;
            Action show = () =>
            {
                bool liked = _liked.Contains(v.LikeKey);
                heart.color = liked ? HeartColor : new Color(1f, 1f, 1f, 0.55f);
                count.text = Digits(v.LikeCount + (liked ? 1 : 0)) + " beğeni";
            };
            show();
            UIKit.AddButton(hit, () =>
            {
                if (!_liked.Remove(v.LikeKey)) _liked.Add(v.LikeKey);
                show();
            });
        }

        private static void Avatar(Transform row, PostView v)
        {
            var color = v.Mine ? Theme.Gold
                : v.Shop ? AppColors[(int)App.Social]
                : AvatarColors[(v.Look & 0x7fffffff) % AvatarColors.Length];
            var av = UIKit.MakeCircle(row, color, "Avatar");
            UIKit.FixedSize(av.gameObject, 68f, 68f);
            if (v.Mine || v.Shop)
            {
                var ic = UIKit.MakeIcon(av.transform, v.Mine ? "watch" : "shop", 38f, v.Mine ? Theme.OnGold : Theme.Text);
                UIKit.Place(ic.rectTransform, 38f, 38f);
                return;
            }
            var letter = UIKit.MakeBold(av.transform, UIKit.UpperTr(v.Author.Substring(0, 1)), 32, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(letter.rectTransform);
        }

        /// <summary>"kullanıcı yazı #etiket": kullanıcı adı kalın, etiketler mavi.</summary>
        private static string Rich(string author, string text)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(author).Append("</b> ");
            var words = (text ?? "").Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                var w = words[i];
                if (w.Length > 1 && (w[0] == '#' || w[0] == '@')) sb.Append("<color=#7FB2FF>").Append(w).Append("</color>");
                else sb.Append(w);
            }
            return sb.ToString();
        }

        /// <summary>Profildeki gönderi ızgarası (3 sütun, en yenisi başta); dokununca gönderi büyür.</summary>
        private void ProfileGrid(RectTransform list)
        {
            RectTransform row = null;
            int shown = 0;
            foreach (var post in Game.State.posts)
            {
                if (Catalog.Get(post.modelId) == null) continue;
                if (shown++ % ResultPhotos == 0) row = PhotoRow(list);
                GridPhoto(row, post);
            }
            FillRow(row, shown, ResultPhotos);
        }

        private static RectTransform PhotoRow(RectTransform parent)
        {
            var row = UIKit.MakeRow(parent, 8f, true);
            UIKit.SetLayout(row.gameObject, minHeight: GridCell, preferredHeight: GridCell);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            return row;
        }

        private void GridPhoto(RectTransform row, SocialPost post)
        {
            var photo = PostPhoto.Create(row, SceneOf(post), Catalog.Get(post.modelId), post.defects, ExtrasOf(post));
            UIKit.SetLayout(photo.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: GridCell);
            var chip = UIKit.MakeTag(photo, post.revealed ? Digits(post.likes) : "yarın", new Color(0f, 0f, 0f, 0.62f), Theme.Text, 20, 38f,
                post.revealed ? "heart" : "clock");
            UIKit.FitContent(chip.gameObject, true, false);
            UIKit.Set(chip, Vector2.zero, Vector2.zero, new Vector2(10f, 10f), new Vector2(0f, 38f));
            if (_freshPosts.Contains(post.day))
            {
                var fresh = UIKit.MakeTag(photo, "YENİ", Theme.Positive, Theme.Text, 18, 34f);
                UIKit.FitContent(fresh.gameObject, true, false);
                UIKit.Set(fresh, Vector2.one, Vector2.one, new Vector2(-10f, -10f), new Vector2(0f, 34f));
            }
            UIKit.AddButton(photo.GetComponent<Image>(), () => ShowPost(post));
        }

        private void ShowPost(SocialPost post)
        {
            ShowView("Gönderin", OwnView(post));
        }

        /// <summary>Saati nerede çekelim? Bugünkü yerler, saatle birlikte küçük fotoğrafları ve saate ne kadar yakıştıkları.</summary>
        private void AskPostScene(WatchItem watch)
        {
            var g = Game;
            var modal = Modal.Open(Ui.OverlayLayer, "Nerede çekelim?");
            var info = UIKit.MakeLabel(modal.Body, watch.Model.FullName + ". Saate yakışan yer daha çok beğeni getirir.", 28,
                Theme.TextSoft, TextAnchor.MiddleCenter);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            var extras = g.TrayExtras(watch);
            var scenes = g.TodayPostScenes;
            RectTransform row = null;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = UIKit.MakeRow(modal.Body, 18f, true);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                var scene = scenes[i];
                int fit = PostScenes.Fit(scene, watch.Model, watch.defects, watch.box);
                var tile = UIKit.MakeCard(row, CardDark, 10, 6f, false);
                UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                var photo = PostPhoto.Create(tile, scene, watch.Model, watch.defects, extras);
                UIKit.SetLayout(photo.gameObject, minHeight: ScenePhotoHeight, preferredHeight: ScenePhotoHeight);
                UIKit.MakeBold(tile, PostScenes.Name(scene), 28, Theme.Text, TextAnchor.MiddleCenter);
                var color = fit >= 2 ? Theme.PositiveText : fit <= 0 ? Theme.NegativeText : Theme.TextMuted;
                var why = UIKit.MakeLabel(tile, FitNote(scene, fit, watch), 22, color, TextAnchor.MiddleCenter);
                why.horizontalOverflow = HorizontalWrapMode.Wrap;
                var chosen = scene;
                var pick = UIKit.AddButton(tile.GetComponent<Image>(), () =>
                {
                    modal.Close();
                    Ui.Report(g.PostWatch(watch.id, (int)chosen));
                });
                if (i == 0) Tutorial.Tag(pick, "post.scene");
            }
            if (row != null && scenes.Count % 2 == 1)
            {
                var spacer = UIKit.MakeRect("Empty", row);
                UIKit.SetLayout(spacer.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
            UIKit.MakeButton(modal.Body, "Vazgeç", ButtonStyle.Dark, modal.Close, null, 90f, 30);
        }

        /// <summary>Sahnenin bu saate uyumu, nedeniyle birlikte.</summary>
        private static string FitNote(PostScene scene, int fit, WatchItem watch)
        {
            if (scene == PostScene.KutuAcilisi && !watch.box) return "Kutusu yok: -%25 beğeni";
            if (scene == PostScene.Tezgah && watch.defects != 0) return "Restorasyon: kusur cezası yok, +%35";
            if (scene == PostScene.Makro && watch.defects != 0) return "Yakın planda kusurlar belli olur";
            return PostScenes.FitText(fit);
        }
    }
}
