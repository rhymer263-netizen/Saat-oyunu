using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum WatchFaceBlockKind
    {
        Lug,
        Ear,
        Button,
    }

    public enum WatchFaceCrownKind
    {
        Crown,
        Guard,
        Pusher,
        Screwpush,
        Cabochon,
    }

    public enum WatchFaceStrapKind
    {
        Leather,
        Rubber,
        Bracelet,
        Nato,
        Mesh,
    }

    /// <summary>Kasanın malzemesi: 3D'de parlaklığı ve metalliği belirler.</summary>
    public enum WatchFaceFinish
    {
        Metal,
        Matte,
        Plastic,
        Wood,
    }

    /// <summary>
    /// Kulbun üstten görünüşü (SVG birimi, kasanın merkezinden): iç kenarı Inner'da düz iner; dış kenarı From'dan To'ya
    /// (kasadan ucuna) eşit aralıklı Widths genişlikleriyle kıvrılır. Dört kulp birbirinin aynasıdır.
    /// </summary>
    public sealed class WatchFaceLug
    {
        public readonly float Inner, From, To, Facet;
        public readonly float[] Widths;

        public WatchFaceLug(float inner, float from, float to, float facet, float[] widths)
        {
            Inner = inner;
            From = from;
            To = to;
            Facet = facet;
            Widths = widths;
        }

        /// <summary>Kasadan ucuna doğru t (0..1) yerindeki genişlik.</summary>
        public float WidthAt(float t)
        {
            float f = Math.Max(0f, Math.Min(1f, t)) * (Widths.Length - 1);
            int i = Math.Min(Widths.Length - 2, (int)f);
            return Widths[i] + (Widths[i + 1] - Widths[i]) * (f - i);
        }
    }

    /// <summary>Kadrandaki bir yazının yeri (SVG biriminde; x ortası, y taban çizgisi) ve biçimi.</summary>
    public sealed class WatchFaceLabel
    {
        public readonly float X, Y, Size;
        public readonly uint Color;
        public readonly bool Bold, Italic, Serif;
        public readonly string Text;

        public WatchFaceLabel(float x, float y, float size, uint color, bool bold, bool italic, bool serif, string text)
        {
            X = x;
            Y = y;
            Size = size;
            Color = color;
            Bold = bold;
            Italic = italic;
            Serif = serif;
            Text = text;
        }
    }

    /// <summary>Kasanın yanındaki kutu biçimli parça (kulp, kulak, dijital düğme): üstten görünüşteki dikdörtgeni.</summary>
    public sealed class WatchFaceBlock
    {
        public readonly WatchFaceBlockKind Kind;
        public readonly float X, Y, W, H;

        public WatchFaceBlock(WatchFaceBlockKind kind, float x, float y, float w, float h)
        {
            Kind = kind;
            X = x;
            Y = y;
            W = w;
            H = h;
        }
    }

    /// <summary>Kurma kolu, düğme ya da siper: kasanın kenarında, saat 12'den saat yönünde Deg derecede.</summary>
    public sealed class WatchFaceCrown
    {
        public readonly WatchFaceCrownKind Kind;
        public readonly float Deg, Size, Len;

        public WatchFaceCrown(WatchFaceCrownKind kind, float deg, float size, float len)
        {
            Kind = kind;
            Deg = deg;
            Size = size;
            Len = len;
        }
    }

    /// <summary>Kayış türü ve desen parçası (SVG'de üst kayışın tekrar eden bölgesi).</summary>
    public sealed class WatchFaceStrap
    {
        public readonly WatchFaceStrapKind Kind;
        public readonly float X0, X1, Y0, Y1;

        public WatchFaceStrap(WatchFaceStrapKind kind, float x0, float x1, float y0, float y1)
        {
            Kind = kind;
            X0 = x0;
            X1 = x1;
            Y0 = y0;
            Y1 = y1;
        }
    }

    /// <summary>
    /// Bir saat modelinin 3D ölçüleri. Saat çiziminden (Tools/ArtGen) üretilir, böylece 3D model çizimle aynı
    /// kasa/çerçeve/kadran hatlarına, kurma kollarına ve yazı yerlerine sahip olur. Ölçüler çizimin SVG biriminde:
    /// kasanın merkezi (200, 280), yuvarlak kasanın yarıçapı 142. Hatlar kutupsal tablodur: CaseR[k], saat 12'den saat
    /// yönünde k * 360 / N derecedeki yarıçap.
    /// </summary>
    public sealed class WatchFace
    {
        public const float CenterX = 200f;
        public const float CenterY = 280f;
        /// <summary>1 dünya birimi = 142 SVG birimi (yuvarlak kasanın yarıçapı).</summary>
        public const float Unit = 142f;

        public string Id;
        public bool Digital;
        public float[] CaseR, BezelR, DialR;
        /// <summary>Çerçevenin kasanın üstünden yüksekliği (dünya birimi).</summary>
        public float BezelHeight;
        public WatchFaceBlock[] Blocks;
        public WatchFaceCrown[] Crowns;
        /// <summary>Kıvrımlı kulpların kesiti; kulpsuz ya da düz kulplu kasada null.</summary>
        public WatchFaceLug Lug;
        public WatchFaceFinish Finish;
        public WatchFaceStrap Strap;
        public WatchFaceLabel Brand, Date, Lcd;
        /// <summary>x, y, r (SVG) ya da null.</summary>
        public float[] Tourbillon;
        /// <summary>x, y, w, h (SVG) ya da null.</summary>
        public float[] Cyclops;
        public bool Hands, GmtHand, SecondHand;
        /// <summary>Kabarık indeks dokusu (_marks) var mı?</summary>
        public bool Marks;

        /// <summary>Tablodan verilen açıdaki yarıçap (SVG birimi), doğrusal ara değerle.</summary>
        public static float RadiusAt(float[] table, float deg)
        {
            if (table == null || table.Length == 0) return 0f;
            int n = table.Length;
            float t = deg / 360f * n;
            t %= n;
            if (t < 0f) t += n;
            int i = (int)Math.Floor(t);
            float f = t - i;
            float a = table[i % n], b = table[(i + 1) % n];
            return a + (b - a) * f;
        }
    }

    /// <summary>Modellerin 3D ölçüleri (WatchFaces.Generated.cs çizim aracından üretilir).</summary>
    public static partial class WatchFaces
    {
        private static Dictionary<string, WatchFace> _all;

        static partial void Fill();

        private static void Add(WatchFace face) => _all[face.Id] = face;

        private static void Ensure()
        {
            if (_all != null) return;
            _all = new Dictionary<string, WatchFace>();
            Fill();
        }

        /// <summary>Modelin ölçüleri; çizimi üretilmemiş model için null.</summary>
        public static WatchFace Get(string modelId)
        {
            Ensure();
            WatchFace f;
            return modelId != null && _all.TryGetValue(modelId, out f) ? f : null;
        }

        public static int Count
        {
            get
            {
                Ensure();
                return _all.Count;
            }
        }
    }
}
