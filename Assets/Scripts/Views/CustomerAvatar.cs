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
    /// Bir müşterinin görünüşü (Core.CustomerStyle) ve Unity renkleri. Customer.Look tohumundan ve müşterinin tipinden
    /// her seferinde aynı sonuç çıkar (kayıt dosyasına ek bilgi gerekmez).
    /// </summary>
    public sealed class CustomerLook
    {
        public readonly CustomerStyle Style;
        public readonly Color Skin, Hair, Cloth, Shirt, TieColor, CapColor;

        private CustomerLook(CustomerStyle style)
        {
            Style = style;
            Skin = Theme.Hex(style.Skin);
            Hair = Theme.Hex(style.Hair);
            Cloth = Theme.Hex(style.Cloth);
            Shirt = Theme.Hex(style.Shirt);
            TieColor = Theme.Hex(style.TieColor);
            CapColor = Theme.Hex(style.CapColor);
        }

        public static CustomerLook For(Customer customer)
        {
            return new CustomerLook(CustomerStyle.For(customer));
        }

        public static CustomerLook For(int seed, bool female, int tier, Persona persona = Persona.Siradan)
        {
            return new CustomerLook(CustomerStyle.For(seed, female, tier, persona));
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
            return Style.Layers(ExpressionName(expression));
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

        // Rengi saçtan ayrı olabilen katmanlar (saçını boyayan rockçının bıyığı mavi olmasın)
        private static readonly HashSet<string> FacialHair = new HashSet<string> { "mustache", "beard", "stubble", "goatee", "longbeard" };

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

                var img = UIKit.MakeImage(root, sprite, FacialHair.Contains(name) ? Theme.Hex(look.Style.FacialHair) : look.ColorOf(info.Tint), name);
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
