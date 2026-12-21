using System.Collections.Generic;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Assets/Resources/Art altındaki çizimleri (Tools/ArtGen ile üretilen PNG'ler) yükler ve saklar.
    /// Yol, "Art/" sonrası ve uzantısız yazılır: Art.Get("Watches/t0_klasik").
    /// Görsel bulunamazsa null döner ve bir kez uyarı yazar; çağıran taraf yedek çizime geçebilir.
    /// </summary>
    public static class Art
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string path)
        {
            Sprite sprite;
            if (Cache.TryGetValue(path, out sprite)) return sprite;

            sprite = Resources.Load<Sprite>("Art/" + path);
            if (sprite == null)
            {
                // PNG sprite olarak değil de doku olarak içe aktarıldıysa yine de kullan.
                var texture = Resources.Load<Texture2D>("Art/" + path);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                }
            }
            if (sprite == null)
                Debug.LogWarning("[Saat Oyunu] Görsel bulunamadı: Assets/Resources/Art/" + path + ".png " +
                                 "(çizimleri yeniden üretmek için: node Tools/ArtGen/build.js)");
            Cache[path] = sprite;
            return sprite;
        }

        /// <summary>Aynı görselin 9-slice (kenarları esnemeyen) kopyası. border: sol, alt, sağ, üst (piksel).</summary>
        public static Sprite Sliced(string path, Vector4 border)
        {
            string key = path + "#" + border;
            Sprite sprite;
            if (Cache.TryGetValue(key, out sprite)) return sprite;

            var source = Get(path);
            if (source != null)
            {
                sprite = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect, border);
            }
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Yan yana eşit hücrelere bölünmüş görselin index. hücresi (0'dan başlar, soldan sağa).</summary>
        public static Sprite Cell(string path, int index, int count)
        {
            string key = path + "@" + index + "/" + count;
            Sprite sprite;
            if (Cache.TryGetValue(key, out sprite)) return sprite;

            var source = Get(path);
            if (source != null)
            {
                float w = source.rect.width / count;
                sprite = Sprite.Create(source.texture, new Rect(source.rect.x + index * w, source.rect.y, w, source.rect.height),
                    new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>İkon (Assets/Resources/Art/Icons). Renkli ikonlar (coin, star, calendar, moodN) boyanmadan kullanılır.</summary>
        public static Sprite Icon(string name)
        {
            return Get("Icons/" + name);
        }
    }
}
