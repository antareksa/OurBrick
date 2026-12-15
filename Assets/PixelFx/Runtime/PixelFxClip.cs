using System;
using UnityEngine;

namespace PixelFx
{
    /// <summary>
    /// One pixel effect, ready to play: its frames as sprites and when each one starts.
    /// Built by <see cref="PixelFxLibrary"/> from an exported sheet (PNG) and its Aseprite-style JSON.
    /// </summary>
    public sealed class PixelFxClip
    {
        public string Name;
        public Sprite[] Frames;
        /// <summary>Seconds at which each frame starts.</summary>
        public float[] Starts;
        public float Duration;
        public bool Loop;
        /// <summary>One frame's size in pixels.</summary>
        public Vector2Int PixelSize;

        /// <summary>The frame showing at a time (a looping clip wraps around).</summary>
        public int FrameAt(float time)
        {
            if (Loop && Duration > 0f) time %= Duration;
            int last = Frames.Length - 1;
            for (int i = last; i > 0; i--)
            {
                if (time >= Starts[i]) return i;
            }
            return 0;
        }

        // ---- The JSON an exported sheet comes with (only what is read) ----

        [Serializable] internal class SheetFile { public SheetFrame[] frames; public SheetMeta meta; }
        [Serializable] internal class SheetFrame { public SheetRect frame; public int duration; }
        [Serializable] internal class SheetRect { public int x, y, w, h; }
        [Serializable] internal class SheetMeta { public SheetFx pixelfx; }
        [Serializable] internal class SheetFx { public float fps; public bool loop; public int[] pivot; }
    }
}
