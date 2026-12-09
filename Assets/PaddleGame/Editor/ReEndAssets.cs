using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PaddleGame.EditorTools
{
    /// <summary>
    /// Makes the assets of the ReEnd style UI: the cut-corner sprites (generated, so nothing to
    /// download) and the two TextMesh Pro fonts (Orbitron for display, JetBrains Mono for small
    /// text; both are OFL licensed, see the licence files next to the font files).
    /// </summary>
    public static class ReEndAssets
    {
        public const string Folder = "Assets/PaddleGame/Ui";
        public const string FillPath = Folder + "/CutFill.png";
        public const string RingPath = Folder + "/CutRing.png";
        public const string BeamPath = Folder + "/Beam.png";
        public const string GlowPath = Folder + "/Glow.png";
        public const string RingRoundPath = Folder + "/RingRound.png";
        public const string TopoPath = Folder + "/Topo.png";
        public const string VignettePath = Folder + "/Vignette.png";
        public const string ScanlinePath = Folder + "/Scanline.png";
        public const string FadePath = Folder + "/Fade.png";
        public const string DisplayFont = Folder + "/Orbitron SDF.asset";
        public const string MonoFont = Folder + "/JetBrainsMono SDF.asset";

        private const int Size = 96;
        private const float Cut = 28f;
        private const float RingThickness = 4f;

        [MenuItem("Tools/Paddle Game/Build UI Assets")]
        public static void Build()
        {
            MakeSprite(FillPath, false);
            MakeSprite(RingPath, true);
            MakeSoft(BeamPath, 64, 256, true);
            MakeSoft(GlowPath, 128, 128, false);
            MakeRound();
            // Topography: faint contour lines of a made-up landscape, and scanlines. Both white, tinted where used.
            MakeTile(TopoPath, 1024, 1024, 85f, TopoAlpha, FilterMode.Bilinear);
            // A vignette: clear in the middle, dark towards the edges; stretched over the whole screen.
            MakeTile(VignettePath, 256, 256, 100f, (x, y) =>
            {
                float dx = (x + 0.5f) / 128f - 1f, dy = (y + 0.5f) / 128f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f;
                float t = Mathf.Clamp01((r - 0.45f) / 0.55f);
                return t * t * (3f - 2f * t) * 0.85f;
            }, FilterMode.Bilinear);
            MakeTile(ScanlinePath, 1, 4, 100f, (x, y) => y >= 2 ? 1f : 0f, FilterMode.Point);
            // A line that fades out at both ends: the library's "tech glow" divider.
            MakeTile(FadePath, 128, 2, 100f, (x, y) => Mathf.Sin(Mathf.PI * (x + 0.5f) / 128f), FilterMode.Bilinear);
            MakeFont(Folder + "/Fonts/Orbitron.ttf", DisplayFont);
            MakeFont(Folder + "/Fonts/JetBrainsMono-Regular.ttf", MonoFont);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // A square with its top-right and bottom-left corners cut, like the library's clip-corner.
        private static void MakeSprite(string path, bool ring)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float alpha = Coverage(x, y, 0f);
                    if (ring) alpha = Mathf.Clamp01(alpha - Coverage(x, y, RingThickness));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(32f, 32f, 32f, 32f);
            importer.spritePixelsPerUnit = 200f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // A soft white shape: a light beam (bright at the bottom, fading up, soft sides) or a round glow.
        private static void MakeSoft(string path, int width, int height, bool beam)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width * 2f - 1f;
                    float v = (y + 0.5f) / height;
                    float alpha;
                    if (beam)
                    {
                        float side = 1f - Mathf.Abs(u);
                        alpha = Mathf.SmoothStep(0f, 1f, side * 1.6f) * Mathf.Pow(1f - v, 1.3f);
                    }
                    else
                    {
                        float vv = (y + 0.5f) / height * 2f - 1f;
                        alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + vv * vv)), 1.8f);
                    }
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // A wavy height field that repeats every 1024 pixels in both directions.
        private static float Height(float u, float v)
        {
            const float tau = Mathf.PI * 2f;
            float wu = u + 0.06f * Mathf.Sin(tau * (2f * v + 0.13f));
            float wv = v + 0.06f * Mathf.Sin(tau * (3f * u + 0.71f));
            return 1.00f * Mathf.Sin(tau * (1f * wu + 2f * wv) + 0.3f)
                 + 0.80f * Mathf.Sin(tau * (2f * wu - 1f * wv) + 1.7f)
                 + 0.55f * Mathf.Sin(tau * (3f * wu + 1f * wv) + 4.1f)
                 + 0.40f * Mathf.Sin(tau * (1f * wu - 3f * wv) + 2.4f)
                 + 0.25f * Mathf.Sin(tau * (4f * wu + 3f * wv) + 5.2f);
        }

        // Contour lines: a thin line wherever the height crosses a multiple of the spacing; every fifth is stronger.
        private static float TopoAlpha(int x, int y)
        {
            const float size = 1024f;
            const float spacing = 0.22f;
            float f = Height(x / size, y / size) / spacing;
            float fx = Height((x + 1) / size, y / size) / spacing;
            float fy = Height(x / size, (y + 1) / size) / spacing;
            float slope = Mathf.Max(Mathf.Sqrt((fx - f) * (fx - f) + (fy - f) * (fy - f)), 0.0005f);
            float nearest = Mathf.Round(f);
            float pixels = Mathf.Abs(f - nearest) / slope;
            float line = Mathf.Clamp01(1.3f - pixels);
            return line * (Mathf.Abs(nearest) % 5f < 0.5f ? 1f : 0.55f);
        }

        // A thin round ring, white, one world unit wide.
        private static void MakeRound()
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x + 0.5f - size * 0.5f) * (x + 0.5f - size * 0.5f) + (y + 0.5f - size * 0.5f) * (y + 0.5f - size * 0.5f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(3f - Mathf.Abs(distance - 59f))));
                }
            }
            File.WriteAllBytes(RingRoundPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(RingRoundPath);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RingRoundPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // A small repeating pattern, white with the given alpha, for tiled sprites (a point-filtered texture that repeats).
        private static void MakeTile(string path, int width, int height, float pixelsPerUnit, System.Func<int, int, float> alpha, FilterMode filter)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x, y)));
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // Share of the pixel inside the shape inset by `inset`, from a 4 x 4 grid of samples.
        private static float Coverage(int px, int py, float inset)
        {
            int hits = 0;
            for (int sy = 0; sy < 4; sy++)
            {
                for (int sx = 0; sx < 4; sx++)
                {
                    if (Inside(px + (sx + 0.5f) / 4f, py + (sy + 0.5f) / 4f, inset)) hits++;
                }
            }
            return hits / 16f;
        }

        private static bool Inside(float x, float y, float inset)
        {
            if (x < inset || x > Size - inset || y < inset || y > Size - inset) return false;
            float sum = x + y;
            float shift = inset * 1.41421356f;
            return sum <= Size + Size - Cut - shift && sum >= Cut + shift;
        }

        private static void MakeFont(string fontPath, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) return;

            Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (Texture2D atlas in asset.atlasTextures)
            {
                atlas.name = asset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, asset);
            }

            // Pre-fill the atlas with plain ASCII so the text shows without building glyphs at runtime.
            string ascii = "";
            for (char c = ' '; c <= '~'; c++) ascii += c;
            asset.TryAddCharacters(ascii, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Paddle UI] Font " + asset.name + " lacks: " + missing);

            // Keep the pre-filled glyphs in builds.
            SerializedObject serialized = new SerializedObject(asset);
            SerializedProperty keep = serialized.FindProperty("m_ClearDynamicDataOnBuild");
            if (keep != null)
            {
                keep.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(asset);
        }
    }
}
