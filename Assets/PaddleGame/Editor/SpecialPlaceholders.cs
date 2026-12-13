using System.IO;
using UnityEditor;
using UnityEngine;

namespace PaddleGame.EditorTools
{
    /// <summary>
    /// Draws three stand-in pictures (heart, star, gem) into Resources/PaddleSpecial so the special
    /// stage has something to play until real art is dropped in. Transparent outside the shape.
    /// </summary>
    public static class SpecialPlaceholders
    {
        private const int Width = 700, Height = 1100;   // 100 px per grid cell (7 x 11 cells)

        [MenuItem("Paddle Game/Make placeholder special images")]
        public static void Generate()
        {
            string folder = "Assets/PaddleGame/Resources/PaddleSpecial";
            Directory.CreateDirectory(folder);
            Write(folder + "/special_01_heart.png", Heart, new Color(1f, 0.35f, 0.5f), new Color(0.75f, 0.05f, 0.25f));
            Write(folder + "/special_02_star.png", Star, new Color(1f, 0.92f, 0.35f), new Color(1f, 0.55f, 0.05f));
            Write(folder + "/special_03_gem.png", Gem, new Color(0.5f, 1f, 1f), new Color(0.1f, 0.4f, 0.9f));
            AssetDatabase.Refresh();
        }

        // Each shape returns how far inside it a point is (world units from the edge; negative = outside).
        private delegate float Shape(float x, float y);

        private static float Heart(float x, float y)
        {
            float px = x / 2.7f, py = (y - 0.9f) / 2.7f + 0.15f;
            float a = px * px + py * py - 1f;
            float f = a * a * a - px * px * py * py * py;
            return -f * 2.2f;
        }

        private static float Star(float x, float y)
        {
            // Distance along the star's outline in polar form.
            float cy = 1.1f;
            float dx = x, dy = y - cy;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dx, dy);
            float sector = Mathf.PI * 2f / 5f;
            float t = Mathf.Repeat(angle + sector * 0.5f, sector) / sector;       // 0..1 across one point
            float outer = 3.3f, inner = 1.4f;
            // The outline runs straight from each notch (t = 0 or 1) up to the tip (t = 0.5).
            float k = 1f - Mathf.Abs(t - 0.5f) * 2f;                                // 1 at the tip, 0 at the notch
            float edge = Mathf.Lerp(inner, outer, k);
            return (edge - r) * 0.9f;
        }

        private static float Gem(float x, float y)
        {
            float cy = 1.1f;
            float d = Mathf.Abs(x) / 2.7f + Mathf.Abs(y - cy) / (y > cy ? 2.3f : 3.6f);
            return (1f - d) * 2.2f;
        }

        private static void Write(string path, Shape shape, Color top, Color bottom)
        {
            Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[Width * Height];
            for (int py = 0; py < Height; py++)
            {
                float v = py / (float)(Height - 1);
                float y = (v - 0.5f) * 11f;
                for (int px = 0; px < Width; px++)
                {
                    float x = (px / (float)(Width - 1) - 0.5f) * 7f;
                    float inside = shape(x, y);
                    float alpha = Mathf.Clamp01(inside * 40f);
                    // A vertical gradient, with a bright rim just inside the edge and soft diagonal stripes.
                    float shade = Mathf.InverseLerp(-2.2f, 3.4f, y);
                    Color c = Color.Lerp(bottom, top, shade);
                    float rim = 1f - Mathf.Clamp01(inside * 5f);
                    c = Color.Lerp(c, Color.white, rim * 0.55f);
                    float stripe = 0.5f + 0.5f * Mathf.Sin((x + y) * 9f);
                    c *= 0.9f + 0.1f * stripe;
                    c.a = alpha;
                    pixels[py * Width + px] = c;
                }
            }
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
