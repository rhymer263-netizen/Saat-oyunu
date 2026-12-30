using System;
using System.Collections.Generic;
using System.Globalization;

namespace SaatOyunu.Core
{
    /// <summary>Odadaki bir eşya.</summary>
    public sealed class RoomItem
    {
        public RoomGood Good;
        public int Color;
        public float X, Y;
        public bool Flip;
        public int Size;         // duvardakiler: 0 büyük, 1 orta, 2 küçük
        public bool Trial;       // henüz alınmadı, yerinde deneniyor
        public float Pop = 9f;   // yerine konma animasyonu (kayda girmez)
    }

    /// <summary>
    /// Bir dükkânın yerleşimi: hangi eşya nerede. Neyin nereye sığdığını, hangi köşelerin kurulduğunu ve şıklığı hesaplar.
    /// Oda birimleri: ortası 0, zeminin duvarla birleştiği çizgi 0, yukarısı eksi. Kayıtta kısa bir yazı olarak durur.
    /// </summary>
    public sealed class RoomPlan
    {
        public const float Back = 484f, Ceil = -900f, Depth = 305f;   // arka duvarın yarısı, tavan, en öndeki yer
        private const float LampEnd = -668f;                          // tavandan sarkanlar odanın önünde asılı: kapının üstündeki tabelayı örtmezler
        public const float CounterBase = 356f;                        // tezgâhın üstündeki eşyanın dibi
        /// <summary>Her dolu yıldız zengin müşteri şansına bu kadar ekler.</summary>
        public const double RichPerStar = 0.01;
        private const string Empty = "-";

        public static readonly string[] Districts = { "mahalle", "carsi", "kadikoy", "bagdat", "nisantasi" };
        /// <summary>Kapı boşluğu: sol, üst, genişlik, pervazın payı.</summary>
        private static readonly float[][] Doors =
        {
            new[] { -117.5f, -522f, 235f, 26f }, new[] { -132.5f, -530f, 265f, 24f }, new[] { -127.5f, -510f, 255f, 18f }, new[] { -143.5f, -525f, 287f, 15f }, new[] { -124.7f, -550f, 249.4f, 25f },
        };

        /// <summary>Hazır düzen: eşya renk x y çevrik [boy]. Eşyalar kendiliğinden yerleşirken önce buradaki yerlerine gider.</summary>
        public static readonly string[] Presets =
        {
            "halim 0 -10 250 0;ayakli 0 -425 30 0;guguklu 0 -285 -440 0;kedi 0 -165 235 0;bitki 0 -455 215 0;berjer 1 345 240 1;semaver 0 225 70 0;zeytin 0 440 30 0;raf 0 325 -720 0;afis 0 285 -480 0;aplik 0 430 -470 0;kanarya 0 -420 0 0;sarkit 0 0 0 0;yazarkasa 0 -400 0 0;vazo 0 -215 0 0;tavla 0 330 130 0;kasa 0 -255 90 0;sandalye 0 -330 90 0",
            "halim 0 0 245 0;dolap 0 -415 35 0;sandik 0 -430 255 0;aplik 0 -245 -470 0;ayna 0 285 -450 0;aplik 0 435 -440 0;hali 0 320 -725 0;kanepe 2 330 215 0;cekmece 0 370 35 0;sedef_sehpa 0 -215 175 0;fener 0 -345 0 0;terazi 0 -390 0 0;vazo 0 -190 0 0;ekspertiz 0 375 45 0;cini 0 -350 -700 0;bakir_tabela 0 -430 -380 0",
            "halim 2 0 250 0;tuval 0 -320 -425 0;espresso 0 -430 45 0;sandalye 2 -250 60 0;tabela 0 255 -390 0;istasyon 3 420 -440 0;gramofon 0 440 60 0;berjer 1 330 245 1;boga 0 -430 270 0;sarkit 3 -320 0 0;sarkit 3 0 0 0;sarkit 3 320 0 0;banker 1 -400 0 0;yazarkasa 2 -190 0 0;vapur 0 -325 -700 0;sifreli_kasa 0 390 -680 0",
            "manzara 0 -325 -650 0;sertifika 0 -325 -430 0;zeytin 1 -455 40 0;kanepe 3 -300 220 0;akvaryum 0 435 35 0;ayna 0 285 -560 0;sehpa 3 215 130 0;koltuk 0 380 265 0;halim 3 0 255 0;pervane 1 0 0 0;sarmasik 2 440 0 0;fanus 0 -420 0 0;vazo 2 -240 0 0;dis_vitrin 0 -430 30 0;makaron 0 260 60 0;parmak_kasa 0 -240 100 0",
            "halim 0 0 255 0;bust 0 -440 40 0;portre 0 -295 -560 0;berjer 0 -385 250 0;lambader 3 -235 90 0;ayna 0 285 -580 0;ayakli 2 440 30 0;piyano 0 330 190 0;sandalye 2 128 242 1;avize 0 0 0 0;aplik 0 430 -640 0;fanus 0 -420 0 0;banker 2 -230 0 0;kordon 0 235 60 0;kurma_dolabi 0 320 -700 0;buyuk_kasa 0 390 -400 0",
        };

        private static readonly float[] Sizes = { 1f, 0.84f, 0.7f };
        public static readonly string[] SizeNames = { "Büyük boy", "Orta boy", "Küçük boy" };

        public readonly string District;
        public readonly int Index;
        private readonly float[] _door;
        public readonly List<RoomItem> Items = new List<RoomItem>();
        /// <summary>Kurulu köşeler (RoomGoods.Nooks sırası).</summary>
        public readonly List<int> Nooks = new List<int>();
        /// <summary>Kapının önünde eşya var mı?</summary>
        public bool Blocked { get; private set; }
        /// <summary>Dükkânın şıklığı 0-100.</summary>
        public float Style { get; private set; }
        public int Stars => (int)(Style / 20f + 0.001f);

        public RoomPlan(string district)
        {
            Index = Math.Max(0, Array.IndexOf(Districts, district));
            District = Districts[Index];
            _door = Doors[Index];
        }

        public float DoorLeft => _door[0];
        public float DoorTop => _door[1];
        public float DoorWidth => _door[2];
        public float DoorTrim => _door[3];
        /// <summary>Pervazın üstü.</summary>
        public float DoorCap => Index == 0 ? 40f : _door[3] + 4f;

        // ------------------------------------------------------------------
        //  Kayıt

        /// <summary>Dükkânın yerleşimi; hiç düzenlenmediyse eşyaları kendiliğinden dizer. trophies: kupa rafı da dursun.</summary>
        public static RoomPlan Load(ShopState shop, bool trophies = false)
        {
            var p = new RoomPlan(shop.districtId);
            if (string.IsNullOrEmpty(shop.room)) p.Arrange(shop);
            else p.Read(shop.room, shop);
            p.Hang(RoomGoods.Sign, 0f, p.DoorTop - p.DoorCap - 54f);
            if (trophies) p.Hang(RoomGoods.Shelf, -350f, -790f);
            else p.Items.RemoveAll(i => i.Good.Id == RoomGoods.Shelf);
            p.Recount();
            return p;
        }

        private void Hang(string id, float x, float y)
        {
            if (Items.Exists(i => i.Good.Id == id)) return;
            var q = new RoomItem { Good = RoomGoods.Get(id) };
            if (Settle(q, x, y, 1e9f)) Items.Add(q);
        }

        /// <summary>Yazıdan kurar. shop verilirse sahip olunmayan eşyalar atlanır.</summary>
        public void Read(string text, ShopState shop = null)
        {
            Items.Clear();
            foreach (string part in text.Split(';'))
            {
                var item = Parse(part);
                if (item == null || Count(item.Good.Id) >= (shop == null ? item.Good.Max : Math.Min(item.Good.Max, shop.Owns(item.Good)))) continue;
                Keep(item);
                Items.Add(item);
            }
        }

        private static RoomItem Parse(string part)
        {
            var f = part.Split(' ');
            var g = f.Length < 5 ? null : RoomGoods.Get(f[0]);
            if (g == null) return null;
            var item = new RoomItem { Good = g, Flip = f[4] == "1" };
            int.TryParse(f[1], out item.Color);
            if (item.Color < 0 || g.ColorNames == null || item.Color >= g.ColorNames.Length) item.Color = 0;
            item.X = Number(f[2]);
            item.Y = Number(f[3]);
            if (f.Length > 5) int.TryParse(f[5], out item.Size);
            if (item.Size < 0 || item.Size >= Sizes.Length || g.Kind != RoomKind.Wall) item.Size = 0;
            return item;
        }

        private static float Number(string s) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && MathF.Abs(v) < 2000f ? v : 0f;

        /// <summary>Kayda yazılan hâli (denenen, alınmamış eşyalar girmez).</summary>
        public string Write()
        {
            var s = new System.Text.StringBuilder();
            foreach (var p in Items)
            {
                if (p.Trial) continue;
                if (s.Length > 0) s.Append(';');
                s.Append(p.Good.Id).Append(' ').Append(p.Color).Append(' ').Append((int)MathF.Round(p.X)).Append(' ').Append((int)MathF.Round(p.Y)).Append(' ').Append(p.Flip ? 1 : 0);
                if (p.Size > 0) s.Append(' ').Append(p.Size);
            }
            return s.Length > 0 ? s.ToString() : Empty;
        }

        // ------------------------------------------------------------------
        //  Kendiliğinden dizme

        /// <summary>Sahip olunan bütün eşyaları, semtin hazır düzenindeki yerlerine dizer; sığmayan depoda kalır.</summary>
        public void Arrange(ShopState shop)
        {
            Items.Clear();
            Hang(RoomGoods.Sign, 0f, DoorTop - DoorCap - 54f);
            for (int pass = 0; pass < 2; pass++) // önce semtin kendi eşyaları
                foreach (var g in RoomGoods.All)
                {
                    if (g.Fixed || (g.District == District) != (pass == 0)) continue;
                    for (int i = Math.Min(g.Max, shop.Owns(g)); i > 0; i--) Put(g);
                }
        }

        /// <summary>Eşyayı yakışacağı yere koyar. Yer yoksa null.</summary>
        public RoomItem Put(RoomGood g, int color = -1)
        {
            var item = new RoomItem { Good = g, Color = Math.Max(0, color) };
            int skip = Count(g.Id);
            foreach (string part in Presets[Index].Split(';'))
            {
                if (!part.StartsWith(g.Id + " ", StringComparison.Ordinal) || skip-- > 0) continue;
                var spot = Parse(part);
                if (color < 0) item.Color = spot.Color;
                item.Flip = spot.Flip;
                if (g.Kind == RoomKind.Rug || Settle(item, spot.X, spot.Y, 1e9f, true)) return Add(item, spot);
                return null;
            }
            float side = Left(g.Kind) ? -1f : 1f;
            var at = new RoomItem
            {
                X = g.Kind == RoomKind.Counter ? -380f : g.Kind == RoomKind.Rug ? 0f : side * (g.H > 400f && g.Kind == RoomKind.Floor ? 430f : 330f),
                Y = g.Kind == RoomKind.Wall ? -590f : g.Kind == RoomKind.Floor ? (g.H > 400f ? 36f : 170f) : g.Kind == RoomKind.Rug ? 250f : 0f,
            };
            return g.Kind == RoomKind.Rug || Settle(item, at.X, at.Y, 1e9f, true) ? Add(item, at) : null;
        }

        private RoomItem Add(RoomItem item, RoomItem spot)
        {
            if (item.Good.Kind == RoomKind.Rug)
            {
                item.X = spot.X;
                item.Y = spot.Y;
                Keep(item);
            }
            Items.Add(item);
            return item;
        }

        /// <summary>Bu cinsten eşyanın soldaki yanı daha mı boş?</summary>
        private bool Left(RoomKind kind)
        {
            float sum = 0f;
            foreach (var p in Items) if (p.Good.Kind == kind && !p.Good.Fixed) sum += MathF.Sign(p.X) * p.Good.W;
            return sum >= 0f;
        }

        // ------------------------------------------------------------------
        //  Ölçüler

        private static float K(float depth) => 0.8f + 0.2f * depth / Depth;   // derinliğe göre boy

        public static float ScaleOf(RoomItem p) => p.Good.Kind == RoomKind.Wall ? Sizes[p.Size] : p.Good.Kind == RoomKind.Floor ? K(p.Y) : p.Good.Kind == RoomKind.Rug ? 0.72f + 0.5f * p.Y / Depth : 1f;

        /// <summary>Eşyanın odadaki kutusu.</summary>
        public static void Bounds(RoomItem p, out float x0, out float y0, out float x1, out float y1)
        {
            float k = ScaleOf(p), w = p.Good.W * k, h = p.Good.H * k;
            x0 = p.X - w / 2f;
            x1 = p.X + w / 2f;
            switch (p.Good.Kind)
            {
                case RoomKind.Ceiling: y0 = MathF.Min(Ceil + 2f, LampEnd - h); break;
                case RoomKind.Counter: y0 = CounterBase - h; break;
                case RoomKind.Wall:
                case RoomKind.Rug: y0 = p.Y - h / 2f; break;
                default: y0 = p.Y - h; break;
            }
            y1 = y0 + h;
        }

        /// <summary>Eşyayı odanın sınırları içine çeker.</summary>
        public static void Keep(RoomItem p)
        {
            var g = p.Good;
            float k = ScaleOf(p), hw = g.W * k / 2f, hh = g.H * k / 2f;
            switch (g.Kind)
            {
                case RoomKind.Wall:
                    p.X = Clamp(p.X, -Back + hw + 4f, Back - hw - 4f);
                    p.Y = Clamp(p.Y, Ceil + 42f + hh, -8f - hh);
                    break;
                case RoomKind.Ceiling:
                    p.X = Clamp(p.X, -Back + hw, Back - hw);
                    p.Y = 0f;
                    break;
                case RoomKind.Counter:
                    p.X = Clamp(p.X, -526f + hw, 526f - hw);
                    p.Y = 0f;
                    break;
                case RoomKind.Rug:
                    p.Y = Clamp(p.Y, 60f, 262f);
                    p.X = Clamp(p.X, -330f, 330f);
                    break;
                default:
                    p.Y = Clamp(p.Y, 24f, Depth);
                    hw = g.W * K(p.Y) / 2f;
                    float side = MathF.Min(540f, Back * (1f + p.Y / 540f));
                    p.X = Clamp(p.X, -side + hw * 0.86f, side - hw * 0.86f);
                    break;
            }
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        /// <summary>Burada durabilir mi?</summary>
        public bool Fits(RoomItem p)
        {
            Bounds(p, out float ax0, out float ay0, out float ax1, out float ay1);
            if (p.Good.Kind == RoomKind.Rug) return true;
            if (p.Good.Kind == RoomKind.Wall && ax1 > _door[0] - _door[3] && ax0 < _door[0] + _door[2] + _door[3] && ay1 > _door[1] - DoorCap) return false;
            if (p.Good.Kind == RoomKind.Counter && ax1 > 130f && ax0 < 396f) return false; // kadife yastığın yeri
            foreach (var q in Items)
            {
                if (q == p || q.Good.Kind != p.Good.Kind) continue;
                Bounds(q, out float bx0, out float by0, out float bx1, out float by1);
                float w = MathF.Min(ax1, bx1) - MathF.Max(ax0, bx0), h = MathF.Min(ay1, by1) - MathF.Max(ay0, by0);
                if (w <= 0f) continue;
                if (p.Good.Kind == RoomKind.Floor)
                {
                    // Yerde ayak izleri çarpışır; biri ötekinin önünde durabilir
                    float reach = MathF.Min(ax1 - ax0, bx1 - bx0);
                    if (w > reach * 0.3f && MathF.Abs(p.Y - q.Y) < 46f) return false;
                    continue;
                }
                if (h <= 0f) continue;
                float small = MathF.Min((ax1 - ax0) * (ay1 - ay0), (bx1 - bx0) * (by1 - by0));
                if (w * h > small * 0.1f) return false;
            }
            return true;
        }

        private static bool Blocks(RoomItem p) => p.Good.Kind == RoomKind.Floor && MathF.Abs(p.X) < 70f + p.Good.W * 0.18f;

        /// <summary>Verilen yere en yakın boş yeri bulur; yoksa false. clear: kapının önünü boş bırak.</summary>
        public bool Nearest(RoomItem p, float x, float y, bool clear = false)
        {
            bool wall = p.Good.Kind == RoomKind.Wall, floor = p.Good.Kind == RoomKind.Floor;
            p.X = x;
            p.Y = y;
            Keep(p);
            if (MiniVec.Dist(p.X, p.Y, x, y) < 4f && Fits(p) && !(clear && Blocks(p))) return true;
            float best = 1e9f, bx = 0f, by = 0f, deep = floor ? 1.6f : 1f;
            for (float cx = -500f; cx <= 500f; cx += 20f)
                for (int r = 0; r < (wall ? 42 : floor ? 15 : 1); r++)
                {
                    p.X = cx;
                    p.Y = wall ? -860f + r * 20f : floor ? 24f + r * 20f : 0f;
                    Keep(p);
                    float d = MiniVec.Dist(p.X, p.Y * deep, x, y * deep);
                    if (d < best && !(clear && Blocks(p)) && Fits(p)) { best = d; bx = p.X; by = p.Y; }
                }
            p.X = bx;
            p.Y = by;
            return best < 1e8f;
        }

        /// <summary>Yer arar; duvar eşyası kendi boyunda sığmıyorsa bir boy küçülür.</summary>
        public bool Settle(RoomItem p, float x, float y, float reach, bool clear = false)
        {
            int size = p.Size;
            for (; p.Size < (p.Good.Kind == RoomKind.Wall ? Sizes.Length : size + 1); p.Size++)
                if (Nearest(p, x, y, clear) && MiniVec.Dist(p.X, p.Y, x, y) <= reach) return true;
            p.Size = size;
            return false;
        }

        /// <summary>Duvar eşyasının boyunu değiştirir; büyürken sığmazsa yanındaki boşluğa kayar.</summary>
        public bool Resize(RoomItem p)
        {
            float x = p.X, y = p.Y;
            int was = p.Size;
            for (int k = 1; k < Sizes.Length; k++)
            {
                p.Size = (was + k) % Sizes.Length;
                p.X = x;
                p.Y = y;
                Keep(p);
                if (Fits(p) || Nearest(p, x, y) && MiniVec.Dist(p.X, p.Y, x, y) < 170f) return true;
            }
            p.Size = was;
            p.X = x;
            p.Y = y;
            return false;
        }

        /// <summary>Yerine sığmayan eşyalar (deneme için).</summary>
        public string Misfits()
        {
            string s = "";
            foreach (var p in Items) if (!Fits(p)) s += p.Good.Id + " ";
            return s;
        }

        // ------------------------------------------------------------------
        //  Köşeler ve şıklık

        public int Count(string id)
        {
            int n = 0;
            foreach (var p in Items) if (p.Good.Id == id) n++;
            return n;
        }

        /// <summary>Köşeleri, kapının önünü ve şıklığı yeniden hesaplar.</summary>
        public void Recount()
        {
            Nooks.Clear();
            for (int i = 0; i < RoomGoods.Nooks.Length; i++) if (Match(RoomGoods.Nooks[i], null)) Nooks.Add(i);
            Blocked = false;
            var kinds = new HashSet<string>();
            var fam = new Dictionary<char, int>();
            int most = 0;
            foreach (var p in Items)
            {
                if (p.Good.Fixed || p.Trial) continue;
                kinds.Add(p.Good.Id);
                if (Blocks(p)) Blocked = true;
                if (p.Good.Families.Length <= p.Color) continue;
                char f = p.Good.Families[p.Color];
                fam[f] = (fam.TryGetValue(f, out int n) ? n : 0) + 1;
                most = Math.Max(most, fam[f]);
            }
            Style = kinds.Count == 0 ? 0f : MathF.Min(46f, kinds.Count * 3.6f) + MathF.Min(36f, Nooks.Count * 12f) + (most >= 3 ? 10f : 0f) + (Blocked ? 0f : 8f);
        }

        /// <summary>Köşenin istediği eşyalar birbirine yakın mı? used: bulunanlar.</summary>
        public bool Match(RoomNook n, List<RoomItem> used)
        {
            var pick = new RoomItem[n.Needs.Length];
            bool Try(int k)
            {
                if (k == pick.Length)
                {
                    used?.AddRange(pick);
                    return true;
                }
                foreach (var p in Items)
                {
                    if (p.Trial || !p.Good.Is(n.Needs[k]) || Array.IndexOf(pick, p, 0, k) >= 0) continue;
                    bool near = true;
                    for (int j = 0; j < k && near; j++) near = MathF.Abs(p.X - pick[j].X) < 400f;
                    if (!near) continue;
                    pick[k] = p;
                    if (Try(k + 1)) return true;
                }
                return false;
            }
            return Try(0);
        }

        /// <summary>Yerleşimin kazandırdığı: kurulu köşeler ve şıklık yıldızları.</summary>
        public double Bonus(FurnitureEffect effect)
        {
            double sum = effect == FurnitureEffect.RichCustomers ? Stars * RichPerStar : 0;
            foreach (int i in Nooks) if (RoomGoods.Nooks[i].Effect == effect) sum += RoomGoods.Nooks[i].Value;
            return sum;
        }
    }
}
