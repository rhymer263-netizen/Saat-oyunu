using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Müşteri için basit, her müşteride farklı renklerde bir portre (kafa, saç, gövde).</summary>
    public static class CustomerAvatar
    {
        private static readonly uint[] Skins = { 0xF1C27D, 0xE0AC69, 0xC68642, 0x8D5524, 0xFFDBAC };
        private static readonly uint[] Hairs = { 0x2C1B10, 0x4B2E1A, 0x0F0F0F, 0x8A5A2B, 0xB0B0B0, 0xD8B35A };
        private static readonly uint[] Shirts = { 0x3B6EA5, 0xA53B3B, 0x3BA56C, 0x7A3BA5, 0xA5873B, 0x34495E, 0xE67E22 };

        public static RectTransform Create(Transform parent, Customer customer, float size)
        {
            var root = UIKit.MakeRect("Avatar", parent);
            UIKit.FixedSize(root.gameObject, size, size);

            int look = customer.Look & int.MaxValue;
            var skin = Theme.Hex(Skins[look % Skins.Length]);
            var hair = Theme.Hex(Hairs[(look / 7) % Hairs.Length]);
            var shirt = Theme.Hex(Shirts[(look / 53) % Shirts.Length]);

            var bg = UIKit.MakeCircle(root, Theme.SurfaceAlt, "Background");
            UIKit.Place(bg.rectTransform, size, size);

            if (customer.Female)
            {
                var longHair = UIKit.MakePanel(root, hair, size * 0.16f, "LongHair");
                UIKit.Place(longHair.rectTransform, size * 0.44f, size * 0.46f, 0f, size * 0.03f);
            }

            var body = UIKit.MakePanel(root, shirt, size * 0.18f, "Body");
            UIKit.Place(body.rectTransform, size * 0.58f, size * 0.3f, 0f, -size * 0.28f);

            var hairCap = UIKit.MakeCircle(root, hair, "Hair");
            UIKit.Place(hairCap.rectTransform, size * 0.38f, size * 0.38f, 0f, size * 0.13f);

            var head = UIKit.MakeCircle(root, skin, "Head");
            UIKit.Place(head.rectTransform, size * 0.34f, size * 0.34f, 0f, size * 0.09f);
            return root;
        }
    }
}
