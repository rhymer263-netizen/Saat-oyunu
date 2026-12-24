using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Sahnelerde görünen insanlar: müşteri çizimlerinin aynı katmanları (yüzü bize dönük) ya da arkadan görünüş (mezat
    /// salonunda önümüzde oturanlar). Katmanların yeri Views/ArtManifest'ten gelir.
    /// </summary>
    public sealed class MiniPerson
    {
        public struct Part
        {
            public int Tint;
            public float X, Y, W, H;
        }

        public const float CanvasW = 720f, CanvasH = 864f;

        /// <summary>Müşteri katmanlarının yerleri (ekran kurulurken doldurulur; testlerde dosyadan okunur).</summary>
        public static readonly Dictionary<string, Part> Parts = new Dictionary<string, Part>();

        private static readonly HashSet<string> FacialHair = new HashSet<string> { "mustache", "beard", "stubble", "goatee", "longbeard" };

        public readonly CustomerStyle Style;
        public readonly bool Female;
        private readonly Dictionary<string, List<string>> _layers = new Dictionary<string, List<string>>();

        public MiniPerson(int look, bool female, int tier, Persona persona = Persona.Siradan)
        {
            Female = female;
            Style = CustomerStyle.For(look, female, tier, persona);
        }

        /// <summary>Göğüsten yukarısı; (x,y) alt ortası, w çizimin genişliği.</summary>
        public void Bust(MiniDraw d, float x, float y, float w, string expression, bool blink = false, float alpha = 1f, float rot = 0f)
        {
            if (!_layers.TryGetValue(expression, out var layers)) _layers[expression] = layers = Style.Layers(expression);
            float k = w / CanvasW;
            bool closed = blink || expression == "bigsmile";
            d.Save();
            d.Translate(x, y);
            if (rot != 0f) d.Rotate(rot);
            d.Alpha *= alpha;
            foreach (string name in layers)
            {
                if (!Parts.TryGetValue(name, out var p)) continue;
                if (name == "eyes_open" || name.StartsWith("lids_", StringComparison.Ordinal)) { if (closed) continue; }
                else if (name == "eyes_closed" && !closed) continue;
                uint c = FacialHair.Contains(name) ? Style.FacialHair : Style.ColorOf(p.Tint);
                d.Part("Customer/" + name, 0f, 0f, 1f, 1f, (p.X - CanvasW / 2f) * k, (p.Y - CanvasH) * k, p.W * k, p.H * k, MiniDraw.Rgb((int)c));
            }
            d.Restore();
        }

        // Yüzün ve kıyafetin içindeki çizgiler karaltıda görünmez; dış hatları veren katmanlar kalır.
        private static readonly string[] Outline =
        {
            "body", "neck", "head", "ears", "hair", "cap", "beanie", "beret", "flatcap", "sunhat", "headscarf", "headphones", "hoodie_hood", "beard", "longbeard",
        };

        private static bool InOutline(string layer)
        {
            foreach (string part in Outline)
                if (layer.StartsWith(part, StringComparison.Ordinal) && !layer.EndsWith("_shine", StringComparison.Ordinal) && !layer.EndsWith("_dots", StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Karaltısı: aynı büstün dış hatları tek renkte (yüzü seçilmez).</summary>
        public void Shade(MiniDraw d, float x, float y, float w, uint color)
        {
            if (!_layers.TryGetValue("neutral", out var layers)) _layers["neutral"] = layers = Style.Layers("neutral");
            float k = w / CanvasW;
            foreach (string name in layers)
            {
                if (!InOutline(name) || !Parts.TryGetValue(name, out var p)) continue;
                d.Part("Customer/" + name, 0f, 0f, 1f, 1f, x + (p.X - CanvasW / 2f) * k, y + (p.Y - CanvasH) * k, p.W * k, p.H * k, color);
            }
        }

        private static uint C(int rgb, float a = 1f) => MiniDraw.Rgb(rgb, a);

        private static int Dim(uint rgb, float k)
        {
            int r = (int)(((rgb >> 16) & 255) * k), g = (int)(((rgb >> 8) & 255) * k), b = (int)((rgb & 255) * k);
            return (Math.Min(255, r) << 16) | (Math.Min(255, g) << 8) | Math.Min(255, b);
        }

        /// <summary>Arkadan görünüş: omuzlar ve saç; (x,y) omuzların alt ortası.</summary>
        public void Back(MiniDraw d, float x, float y, float s)
        {
            int cloth = (int)Style.Cloth, hair = Style.HairStyle == "bald" ? Dim(Style.Skin, 0.97f) : (int)Style.Hair;
            bool cap = Style.Hat != "none";
            d.Save();
            d.Translate(x, y);
            d.Scale(s, s);
            // Omuzlar
            d.Box(-118f, -128f, 236f, 190f, 74f, C(cloth));
            d.Box(-118f, -128f, 60f, 190f, 30f, C(0xFFFFFF, 0.08f));
            d.Box(46f, -122f, 72f, 180f, 36f, C(0x000000, 0.16f));
            d.Zig(4f, C(0x000000, 0.18f), 0f, -112f, 0f, 60f);
            // Boyun, yaka
            d.Box(-32f, -168f, 64f, 60f, 18f, C(Dim(Style.Skin, 0.86f)));
            d.Box(-46f, -134f, 92f, 26f, 13f, C(Dim(Style.Cloth, 0.8f)));
            // Kulaklar ve baş
            d.Disc(-60f, -208f, 14f, C(Dim(Style.Skin, 0.94f)));
            d.Disc(60f, -208f, 14f, C(Dim(Style.Skin, 0.9f)));
            bool longHair = Female || Style.HairStyle == "long" || Style.HairStyle == "wavy";
            if (longHair) d.Box(-66f, -276f, 132f, 172f, 58f, C(hair));
            else d.Box(-58f, -272f, 116f, 122f, 54f, C(hair));
            if (Style.HairStyle == "bun") d.Disc(0f, -288f, 34f, C(hair));
            if (!cap) d.Arc(-4f, -214f, 44f, 9f, MathF.PI * 1.1f, MathF.PI * 1.6f, C(0xFFFFFF, 0.14f), true);
            else
            {
                d.Box(-64f, -286f, 128f, 66f, 40f, C((int)Style.CapColor));
                d.Box(-66f, -236f, 132f, 14f, 7f, C(Dim(Style.CapColor, 0.8f)));
            }
            d.Restore();
        }
    }
}
