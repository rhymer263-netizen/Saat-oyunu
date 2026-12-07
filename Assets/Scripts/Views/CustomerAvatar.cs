using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Müşteri çizimindeki bir katmanın hangi renkle boyandığı.</summary>
    public enum TintChannel
    {
        None = 0,   // kendi rengiyle (gözler, ağız, gözlük, parıltılar)
        Skin = 1,
        Hair = 2,
        Cloth = 3,
        Shirt = 4,
        Tie = 5,
        Cap = 6,
    }

    /// <summary>Müşteri çizimindeki bir katmanın yeri (720x864 tuvalde, sol üstten) ve boya kanalı.</summary>
    public readonly struct CustomerPartInfo
    {
        public readonly string Name;
        public readonly TintChannel Tint;
        public readonly float X, Y, Width, Height;

        public CustomerPartInfo(string name, TintChannel tint, float x, float y, float width, float height)
        {
            Name = name;
            Tint = tint;
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    public enum Expression
    {
        BigSmile = 0,
        Happy = 1,
        Neutral = 2,
        Annoyed = 3,
        Angry = 4,
    }

    /// <summary>
    /// Bir müşterinin görünüşü: ten, saç, kıyafet, aksesuar. Customer.Look tohumundan her seferinde
    /// aynı sonuç çıkar (kayıt dosyasına ek bilgi gerekmez). Pahalı saat müşterileri daha çok takım elbise giyer.
    /// </summary>
    public sealed class CustomerLook
    {
        private static readonly uint[] Skins = { 0xF1C8A5, 0xE8B992, 0xD9A47A, 0xC68A5E, 0x9C6644, 0x7A4A2E };
        private static readonly uint[] Hairs = { 0x1E1A18, 0x3B2A20, 0x5A3A26, 0x8A5A2B, 0xA0522D, 0xC9A45C };
        private static readonly uint[] Grays = { 0x8A8A8A, 0xC8C8C8 };
        private static readonly uint[] Cloths = { 0x3A4A6B, 0xB0485A, 0x5E6B3A, 0x2E7D8C, 0x2B2B33, 0x3F6E3F, 0x7A4A8C, 0x8C5A3C, 0xA83A32, 0x4A6FA5, 0x6B6B70 };
        private static readonly uint[] Suits = { 0x3A4A6B, 0x2B2B33, 0x6B6B70, 0x3F4F3A, 0x5A3E2E, 0x2E3A55 };
        private static readonly uint[] ShirtColors = { 0xF2EFE8, 0xE8DCC8, 0xCFE0F2, 0xF5E6E8 };
        private static readonly uint[] Ties = { 0x7A1F2B, 0x1F3A6B, 0x2E5E3A, 0x5E2B6B, 0xB03A2E, 0x333333 };
        private static readonly uint[] Caps = { 0xC0392B, 0x2E4A7A, 0x3F6E3F, 0x222222, 0xD9A21F };

        public Color Skin, Hair, Cloth, Shirt, TieColor, CapColor;
        public string HairStyle;   // short, sidepart, curly, bald, long, bun, cap
        public string Facial;      // none, mustache, beard, stubble
        public string Outfit;      // jacket, shirt, sweater, blouse, tshirt
        public bool Tie, Glasses, Earrings, Necklace;

        private uint _state;

        public static CustomerLook For(Customer customer)
        {
            return For(customer.Look, customer.Female, (int)customer.Tier);
        }

        public static CustomerLook For(int seed, bool female, int tier)
        {
            var l = new CustomerLook();
            l._state = unchecked((uint)seed * 2654435761u + 0x9E3779B9u);
            if (l._state == 0) l._state = 1;

            l.Skin = Theme.Hex(Skins[l.Next(Skins.Length)]);
            bool gray = l.Chance(female ? 10 : 18);
            l.Hair = Theme.Hex(gray ? Grays[l.Next(Grays.Length)] : Hairs[l.Next(Hairs.Length)]);
            bool formal = l.Chance(female ? 10 + tier * 12 : 15 + tier * 17);

            if (female)
            {
                l.HairStyle = l.Pick(new[] { "long", "bun", "curly", "short" }, new[] { 45, 30, 15, 10 });
                l.Facial = "none";
                l.Earrings = l.Chance(55);
                l.Outfit = formal ? "jacket" : l.Pick(new[] { "blouse", "sweater", "tshirt" }, new[] { 60, 20, 20 });
                l.Tie = false;
                l.Necklace = l.Outfit == "blouse" && l.Chance(50);
            }
            else
            {
                l.HairStyle = l.Pick(new[] { "short", "sidepart", "curly", "bald", "cap" },
                    new[] { 26, 24, 16, gray ? 30 : 12, formal ? 0 : 10 });
                l.Facial = l.Pick(new[] { "none", "mustache", "beard", "stubble" }, new[] { 40, 25, 20, 15 });
                l.Earrings = false;
                l.Outfit = formal ? "jacket" : l.Pick(new[] { "shirt", "sweater", "tshirt" }, new[] { 40, 30, 30 });
                l.Tie = formal && l.Chance(70);
                l.Necklace = false;
            }
            l.Glasses = l.Chance(25);
            l.Cloth = Theme.Hex(l.Outfit == "jacket" ? Suits[l.Next(Suits.Length)] : Cloths[l.Next(Cloths.Length)]);
            l.Shirt = Theme.Hex(ShirtColors[l.Next(ShirtColors.Length)]);
            l.TieColor = Theme.Hex(Ties[l.Next(Ties.Length)]);
            l.CapColor = Theme.Hex(Caps[l.Next(Caps.Length)]);
            return l;
        }

        private int Next(int n)
        {
            // xorshift32: hızlı ve her platformda aynı sonuç
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (int)(_state % (uint)n);
        }

        private bool Chance(int percent)
        {
            return Next(100) < percent;
        }

        private string Pick(string[] options, int[] weights)
        {
            int total = 0;
            foreach (int w in weights) total += w;
            int r = Next(total);
            for (int i = 0; i < options.Length; i++)
            {
                if (r < weights[i]) return options[i];
                r -= weights[i];
            }
            return options[options.Length - 1];
        }

        public Color ColorOf(TintChannel channel)
        {
            switch (channel)
            {
                case TintChannel.Skin: return Skin;
                case TintChannel.Hair: return Hair;
                case TintChannel.Cloth: return Cloth;
                case TintChannel.Shirt: return Shirt;
                case TintChannel.Tie: return TieColor;
                case TintChannel.Cap: return CapColor;
                default: return Color.white;
            }
        }

        /// <summary>Çizim katmanları, arkadan öne.</summary>
        public List<string> Layers(Expression expression)
        {
            string ex = ExpressionName(expression);
            var a = new List<string>(24);
            if (HairStyle == "long") a.Add("hairback_long");
            if (HairStyle == "bun") { a.Add("hairback_bun"); a.Add("hairback_bun_shine"); }
            a.Add("body");
            a.Add("neck");
            switch (Outfit)
            {
                case "jacket":
                    a.Add("jacket_shirt");
                    if (Tie) a.Add("jacket_tie");
                    a.Add("jacket_collar");
                    a.Add("jacket_lapels");
                    break;
                case "shirt":
                    a.Add("shirt_collar");
                    break;
                case "sweater":
                    a.Add("sweater_neck");
                    break;
                case "blouse":
                    a.Add("blouse_neck");
                    a.Add("blouse_trim");
                    if (Necklace) a.Add("necklace");
                    break;
                default:
                    a.Add("tshirt_neck");
                    break;
            }
            a.Add("ears");
            if (Earrings) a.Add("earrings");
            a.Add("head");
            if (expression == Expression.Happy || expression == Expression.BigSmile) a.Add("blush");
            // Gözler: göz kırpma için açık ve kapalı hâli birlikte eklenir (CustomerAvatar biri görünür yapar).
            a.Add("eyes_open");
            a.Add("eyes_closed");
            if (expression == Expression.Annoyed) a.Add("lids_annoyed");
            if (expression == Expression.Angry) a.Add("lids_angry");
            a.Add("brows_" + ex);
            a.Add("nose");
            if (Facial == "beard") { a.Add("beard"); a.Add("mustache"); }
            if (Facial == "stubble") a.Add("stubble");
            if (Facial == "mustache") a.Add("mustache");
            a.Add("mouth_" + ex);
            if (HairStyle == "cap")
            {
                a.Add("hair_cap");
                a.Add("cap");
                a.Add("cap_shine");
            }
            else
            {
                a.Add("hair_" + HairStyle);
                a.Add("hair_" + HairStyle + "_shine");
            }
            if (Glasses) a.Add("glasses");
            return a;
        }

        public static string ExpressionName(Expression expression)
        {
            switch (expression)
            {
                case Expression.BigSmile: return "bigsmile";
                case Expression.Happy: return "happy";
                case Expression.Annoyed: return "annoyed";
                case Expression.Angry: return "angry";
                default: return "neutral";
            }
        }
    }

    /// <summary>
    /// Katmanlardan oluşan müşteri çizimi: her parça beyaz/gri çizilmiştir ve ten, saç, kıyafet renginde boyanır.
    /// Hafifçe nefes alır ve ara sıra göz kırpar. Çizimler bulunamazsa basit bir yedek portre çizer.
    /// </summary>
    public sealed class CustomerAvatar : MonoBehaviour
    {
        private const float CanvasWidth = ArtManifest.CustomerCanvasWidth;
        private const float CanvasHeight = ArtManifest.CustomerCanvasHeight;

        private static Dictionary<string, CustomerPartInfo> _parts;

        private Image _eyesOpen;
        private Image _eyesClosed;
        private readonly List<Image> _lids = new List<Image>();
        private bool _alwaysClosed;
        private float _nextBlink;
        private float _blinkUntil;
        private float _phase;

        /// <summary>Çizimin genişliğine göre yüksekliği (720x864 tuval).</summary>
        public static float HeightFor(float width)
        {
            return width * CanvasHeight / CanvasWidth;
        }

        public static CustomerAvatar Create(Transform parent, Customer customer, float width, Expression expression)
        {
            var root = UIKit.MakeRect("Customer", parent);
            float height = HeightFor(width);
            root.sizeDelta = new Vector2(width, height);
            var avatar = root.gameObject.AddComponent<CustomerAvatar>();
            avatar._phase = (customer.Look & 0xFF) / 40f;

            var look = CustomerLook.For(customer);
            var parts = Parts();
            float k = width / CanvasWidth;
            bool anyArt = false;

            foreach (string name in look.Layers(expression))
            {
                CustomerPartInfo info;
                if (!parts.TryGetValue(name, out info)) continue;
                var sprite = Art.Get("Customer/" + name);
                if (sprite == null) continue;
                anyArt = true;

                var img = UIKit.MakeImage(root, sprite, look.ColorOf(info.Tint), name);
                UIKit.PlaceTL(img.rectTransform, info.X * k, info.Y * k, info.Width * k, info.Height * k);

                if (name == "eyes_open") avatar._eyesOpen = img;
                else if (name == "eyes_closed") avatar._eyesClosed = img;
                else if (name.StartsWith("lids_")) avatar._lids.Add(img);
            }

            if (!anyArt) DrawFallback(root, look, width, height);

            avatar._alwaysClosed = expression == Expression.BigSmile; // kocaman gülerken gözler kapalı (mutlu kısık)
            avatar.SetEyesClosed(avatar._alwaysClosed);
            avatar._nextBlink = Time.unscaledTime + Random.Range(1.5f, 4f);
            return avatar;
        }

        private static Dictionary<string, CustomerPartInfo> Parts()
        {
            if (_parts == null)
            {
                _parts = new Dictionary<string, CustomerPartInfo>();
                foreach (var p in ArtManifest.CustomerParts) _parts[p.Name] = p;
            }
            return _parts;
        }

        private void SetEyesClosed(bool closed)
        {
            if (_eyesOpen != null) _eyesOpen.enabled = !closed;
            if (_eyesClosed != null) _eyesClosed.enabled = closed;
            foreach (var lid in _lids) lid.enabled = !closed;
        }

        private void Update()
        {
            // Nefes: alttan sabit, çok hafif büyüyüp küçülme.
            float breath = 1f + 0.006f * Mathf.Sin((Time.unscaledTime + _phase) * 2f * Mathf.PI / 3.4f);
            transform.localScale = new Vector3(1f, breath, 1f);

            if (_alwaysClosed || _eyesOpen == null) return;
            float now = Time.unscaledTime;
            if (_blinkUntil > 0f && now >= _blinkUntil)
            {
                _blinkUntil = 0f;
                SetEyesClosed(false);
                _nextBlink = now + Random.Range(2.5f, 5.5f);
            }
            else if (_blinkUntil <= 0f && now >= _nextBlink)
            {
                _blinkUntil = now + 0.12f;
                SetEyesClosed(true);
            }
        }

        /// <summary>Çizim dosyaları yoksa: daireler ve kutularla basit portre.</summary>
        private static void DrawFallback(RectTransform root, CustomerLook look, float width, float height)
        {
            var body = UIKit.MakePanel(root, look.Cloth, width * 0.2f, "Body");
            UIKit.PlaceBottom(body.rectTransform, 0f, 0f, width * 0.86f, height * 0.36f);
            var neck = UIKit.MakePanel(root, look.Skin * 0.9f, 0f, "Neck");
            UIKit.PlaceBottom(neck.rectTransform, 0f, height * 0.3f, width * 0.16f, height * 0.12f);
            var hair = UIKit.MakeCircle(root, look.Hair, "Hair");
            UIKit.PlaceBottom(hair.rectTransform, 0f, height * 0.4f, width * 0.46f, width * 0.46f);
            var head = UIKit.MakeCircle(root, look.Skin, "Head");
            UIKit.PlaceBottom(head.rectTransform, 0f, height * 0.38f, width * 0.4f, width * 0.44f);
        }
    }
}
