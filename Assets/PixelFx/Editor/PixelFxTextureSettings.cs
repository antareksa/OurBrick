using UnityEditor;
using UnityEngine;

namespace PixelFx.EditorTools
{
    /// <summary>
    /// Keeps the exported sheets crisp: point filtering, no compression, no mip maps. A sheet is read by
    /// <see cref="PixelFxLibrary"/> as a plain texture, so it is not set up as a sprite here.
    /// </summary>
    public class PixelFxTextureSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/PixelFx/Resources/PixelFx/")) return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;
        }
    }
}
