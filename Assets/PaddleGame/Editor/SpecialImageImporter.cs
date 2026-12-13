using UnityEditor;

namespace PaddleGame.EditorTools
{
    /// <summary>
    /// Pictures dropped into Resources/PaddleSpecial are set up for the special stage on import:
    /// readable (the game reads the transparent areas to place bricks), uncompressed, no mipmaps.
    /// </summary>
    public class SpecialImageImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/PaddleSpecial/")) return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
