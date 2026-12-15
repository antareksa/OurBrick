using System.Collections.Generic;
using UnityEngine;

namespace PixelFx
{
    /// <summary>
    /// Loads effects by name from Resources/PixelFx (name.png + name.json) and keeps them.
    /// The sheets are exported by Tools~/export.mjs; see the README in this folder.
    /// </summary>
    public static class PixelFxLibrary
    {
        /// <summary>Sprites are cut at this many pixels per world unit; the player's Scale works on top.</summary>
        public const float PixelsPerUnit = 100f;
        private const string Folder = "PixelFx/";

        private static readonly Dictionary<string, PixelFxClip> Clips = new Dictionary<string, PixelFxClip>();
        private static readonly HashSet<string> Missing = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Clips.Clear();
            Missing.Clear();
        }

        /// <summary>The effect, or null (warned once) when there is no sheet by that name.</summary>
        public static PixelFxClip Get(string name)
        {
            if (Clips.TryGetValue(name, out PixelFxClip clip)) return clip;
            if (Missing.Contains(name)) return null;

            clip = Load(name);
            if (clip == null)
            {
                Missing.Add(name);
                Debug.LogWarning("PixelFx: no sheet named '" + name + "' in Resources/" + Folder);
                return null;
            }
            Clips[name] = clip;
            return clip;
        }

        /// <summary>Loads an effect now, so the first time it plays is not the time it is read from disk.</summary>
        public static void Preload(params string[] names)
        {
            foreach (string name in names) Get(name);
        }

        private static PixelFxClip Load(string name)
        {
            Texture2D texture = Resources.Load<Texture2D>(Folder + name);
            TextAsset text = Resources.Load<TextAsset>(Folder + name);
            if (texture == null || text == null) return null;

            PixelFxClip.SheetFile file = JsonUtility.FromJson<PixelFxClip.SheetFile>(text.text);
            if (file == null || file.frames == null || file.frames.Length == 0 || file.meta == null || file.meta.pixelfx == null) return null;

            PixelFxClip.SheetFx info = file.meta.pixelfx;
            int count = file.frames.Length;
            PixelFxClip clip = new PixelFxClip
            {
                Name = name,
                Frames = new Sprite[count],
                Starts = new float[count],
                Loop = info.loop,
            };

            float time = 0f;
            for (int i = 0; i < count; i++)
            {
                PixelFxClip.SheetRect r = file.frames[i].frame;
                // The sheet counts rows from the top; a sprite rect from the bottom.
                Rect rect = new Rect(r.x, texture.height - r.y - r.h, r.w, r.h);
                // Where the effect happens inside the frame, so the sprite lands on the point it is played at.
                Vector2 pivot = info.pivot != null && info.pivot.Length >= 2
                    ? new Vector2(info.pivot[0] / (float)r.w, 1f - info.pivot[1] / (float)r.h)
                    : new Vector2(0.5f, 0.5f);
                Sprite sprite = Sprite.Create(texture, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
                sprite.name = name + " " + i;
                clip.Frames[i] = sprite;
                clip.Starts[i] = time;
                time += Mathf.Max(1, file.frames[i].duration) / 1000f;
                if (i == 0) clip.PixelSize = new Vector2Int(r.w, r.h);
            }
            clip.Duration = time;
            return clip;
        }
    }
}
