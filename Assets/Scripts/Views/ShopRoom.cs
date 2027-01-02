using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Dükkânın içi (Core/Mini/MiniInterior) ekranların arkasında: dükkân ekranında canlı, listelerin ve kamera kaydının
    /// arkasında durağan ve karartılmış.
    /// </summary>
    public static class ShopRoom
    {
        private const float MinHeight = 700f, MaxHeight = 2900f;

        /// <summary>Canlı sahne: sokaktan insanlar geçer, sarkaçlar sallanır, müşteri gelince kapı açılır.</summary>
        public static void Live(RectTransform root, MiniInterior room)
        {
            var host = MiniHost.Create(Area(root), room, MiniPlay.AreaWidth, MinHeight, MaxHeight, false);
            host.Every = 1f / 24f; // arkadaki sahne oyunu yormasın
            host.CatchUp = true;
        }

        /// <summary>Durağan sahne; brightness &lt; 1 ise karartılır.</summary>
        public static void Still(RectTransform root, MiniInterior room, float brightness = 1f)
        {
            MiniHost.LoadPeople();
            room.Snap();
            MiniStage.Create(Area(root), room, MiniPlay.AreaWidth, MinHeight, MaxHeight);
            if (brightness >= 1f) return;
            var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 1f - brightness), "Dim");
            UIKit.Stretch(dim.rectTransform);
        }

        /// <summary>Bugünkü hâliyle dükkânın durağan, karartılmış görüntüsü (telefon, vitrin dolabı, koleksiyon).</summary>
        public static void Behind(RectTransform root, ShopGame g, float brightness)
        {
            Still(root, new MiniInterior(g.ActiveShop, g.State.trophies, g.State.day)
            {
                ShowCounter = true, Base = 260f, Weather = g.TodayWeather, PowerCut = g.PowerCutToday, Dusk = DuskOf(g), Hour = HourOf(g),
                Closed = g.Phase != DayPhase.Open,
            }, brightness);
        }

        /// <summary>Duvardaki saatlerin gösterdiği saat: sabah 09:40, müşteriler geldikçe ilerler, akşam 20:10.</summary>
        public static float HourOf(ShopGame g)
        {
            if (g.Phase == DayPhase.Morning) return 9.67f;
            if (g.Phase == DayPhase.Evening) return 20.17f;
            return 10f + 9f * Mathf.Clamp01(g.State.customerIndex / (float)Mathf.Max(1, g.State.customersToday));
        }

        /// <summary>Gün ilerledikçe sokak kararır: son müşterilerde alacakaranlık, akşam fişinde gece.</summary>
        public static float DuskOf(ShopGame g)
        {
            if (g.Phase == DayPhase.Evening) return 1f;
            return Mathf.Clamp01((HourOf(g) - 16f) / 3f) * 0.6f;
        }

        /// <summary>Tezgâhın üstüne konmuş eşyalar. busyLeft: tezgâhın solunda başka şey duruyor (fener, takas saati, çanta).</summary>
        public static void CounterGoods(RectTransform root, RoomPlan plan, float counterTop, bool busyLeft = false)
        {
            foreach (var p in plan.Items)
            {
                if (p.Good.Kind != RoomKind.Counter || p.Trial || busyLeft && p.X < -150f) continue;
                var img = UIKit.MakeArt(root, p.Good.ArtOf(p.Color), p.Good.Id);
                img.raycastTarget = false;
                UIKit.PlaceBottom(img.rectTransform, p.X, counterTop - (RoomPlan.CounterBase - 330f), p.Good.W, p.Good.H);
                if (p.Flip) img.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private static RectTransform Area(RectTransform root)
        {
            var area = UIKit.MakeRect("Room", root);
            UIKit.Stretch(area);
            return area;
        }
    }
}
