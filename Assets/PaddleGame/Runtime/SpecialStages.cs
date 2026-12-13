using System;
using System.Collections.Generic;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>
    /// One special stage: a picture that fills the playing field. Bricks stand wherever the picture
    /// is not transparent; breaking them all reveals it. Pictures are PNG files in
    /// Resources/PaddleSpecial, so a new stage is just a new file.
    /// </summary>
    public class StageDef
    {
        public string Id;
        public string Title;
        public Texture2D Texture;
        private Sprite _fieldSprite;
        private Sprite _thumb;

        /// <summary>The picture as a sprite exactly `width` world units wide (the field).</summary>
        public Sprite FieldSprite(float width)
        {
            if (_fieldSprite == null)
            {
                _fieldSprite = Sprite.Create(Texture, new Rect(0, 0, Texture.width, Texture.height), new Vector2(0.5f, 0.5f), Texture.width / width);
            }
            return _fieldSprite;
        }

        /// <summary>For the gallery.</summary>
        public Sprite Thumb
        {
            get
            {
                if (_thumb == null) _thumb = Sprite.Create(Texture, new Rect(0, 0, Texture.width, Texture.height), new Vector2(0.5f, 0.5f), 100f);
                return _thumb;
            }
        }

        /// <summary>
        /// Which grid cells get a brick: a cell is filled when the picture is mostly opaque there.
        /// Row 0 is the top row. A picture without transparency fills the whole field.
        /// </summary>
        public bool[,] BuildMask(int columns, int rows)
        {
            Color32[] pixels = Texture.GetPixels32();
            int width = Texture.width, height = Texture.height;
            bool[,] mask = new bool[columns, rows];
            for (int row = 0; row < rows; row++)
            {
                int yTop = height - row * height / rows;
                int yBottom = height - (row + 1) * height / rows;
                for (int column = 0; column < columns; column++)
                {
                    int xLeft = column * width / columns;
                    int xRight = (column + 1) * width / columns;
                    long sum = 0;
                    int samples = 0;
                    for (int y = yBottom; y < yTop; y += 3)
                    {
                        for (int x = xLeft; x < xRight; x += 3)
                        {
                            sum += pixels[y * width + x].a;
                            samples++;
                        }
                    }
                    mask[column, row] = samples > 0 && sum / samples > 20;
                }
            }
            return mask;
        }
    }

    public static class SpecialStages
    {
        public const string Folder = "PaddleSpecial";
        private static List<StageDef> _all;

        public static IReadOnlyList<StageDef> All
        {
            get
            {
                if (_all == null) Load();
                return _all;
            }
        }

        private static void Load()
        {
            _all = new List<StageDef>();
            Texture2D[] textures = Resources.LoadAll<Texture2D>(Folder);
            Array.Sort(textures, (a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
            foreach (Texture2D texture in textures)
            {
                _all.Add(new StageDef { Id = texture.name, Title = Pretty(texture.name), Texture = texture });
            }
        }

        // special_01_heart  ->  HEART
        private static string Pretty(string id)
        {
            string[] parts = id.Split('_');
            int start = 0;
            if (parts.Length > 1 && parts[0] == "special") start = 1;
            if (parts.Length > start + 1 && int.TryParse(parts[start], out _)) start++;
            return string.Join(" ", parts, start, parts.Length - start).ToUpperInvariant();
        }

        /// <summary>The next stage to play: a picture not unlocked yet, else a random one. Null when there are none.</summary>
        public static StageDef Next()
        {
            IReadOnlyList<StageDef> all = All;
            if (all.Count == 0) return null;
            foreach (StageDef stage in all) if (!PaddleSave.IsUnlocked(stage.Id)) return stage;
            return all[UnityEngine.Random.Range(0, all.Count)];
        }
    }
}
