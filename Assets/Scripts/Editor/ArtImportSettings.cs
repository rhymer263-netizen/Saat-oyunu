using System;
using UnityEditor;
using UnityEngine;

namespace SaatOyunu.EditorTools
{
    /// <summary>
    /// Assets/Resources/Art altındaki çizimleri ilk içe aktarmada arayüz sprite'ı olarak ayarlar.
    /// Repodaki çizimlerin .meta dosyaları bu ayarlarla gelir; bu sınıf .meta'sı olmayan (yeni eklenen ya da
    /// .meta'sı silinmiş) resimler içindir. Elle değiştirilmiş ayarlara dokunmaz.
    /// </summary>
    public sealed class ArtImportSettings : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/Resources/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder, StringComparison.Ordinal)) return;
            if (!assetImporter.importSettingsMissing) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 4096; // üst sınır: küçük resimler büyütülmez, dükkân arka planı (2340) küçülmez
        }
    }
}
