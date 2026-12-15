using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PixelFx
{
    /// <summary>One effect playing in a <see cref="PixelFxUi"/> layer. Change <see cref="Tint"/> or scale <see cref="Rect"/> while it plays.</summary>
    public sealed class PixelFxUiEffect
    {
        /// <summary>The effect's rectangle: move, rotate or scale it. Null once it has ended.</summary>
        public RectTransform Rect { get; internal set; }
        /// <summary>Colour (and alpha) the sheet is multiplied by.</summary>
        public Color Tint = Color.white;
        /// <summary>Playback speed of this effect on top of the layer's.</summary>
        public float Speed = 1f;
        public bool IsPlaying => Rect != null;

        internal PixelFxClip Clip;
        internal Image Image;
        internal float Time;
        internal float StopTime = -1f;
        internal const float FadeSeconds = 0.25f;

        /// <summary>Ends a looping effect with a short fade (a one-shot also ends early).</summary>
        public void Stop()
        {
            if (Rect != null && StopTime < 0f) StopTime = 0f;
        }
    }

    /// <summary>
    /// Plays pixel effects inside a Canvas: put this on a RectTransform and everything played is drawn as its children,
    /// so the layer's place among its siblings decides what is in front. Time is unscaled, so it keeps going while the game is paused.
    /// </summary>
    public class PixelFxUi : MonoBehaviour
    {
        /// <summary>Playback speed of the whole layer (for a window that can be sped up).</summary>
        public float Speed = 1f;

        private readonly List<PixelFxUiEffect> _live = new List<PixelFxUiEffect>();
        private readonly List<Image> _pool = new List<Image>();

        /// <summary>
        /// Plays the effect called `name`. `position` is where its pivot goes, in the layer's units; `scale` is UI units per
        /// effect pixel (a whole number keeps the pixels square and even). Returns null if the sheet is missing.
        /// </summary>
        public PixelFxUiEffect Play(string name, Vector2 position, float scale, Color tint, float rotation = 0f)
        {
            PixelFxClip clip = PixelFxLibrary.Get(name);
            if (clip == null) return null;

            Image image = Take();
            RectTransform rect = image.rectTransform;
            Sprite first = clip.Frames[0];
            rect.pivot = new Vector2(first.pivot.x / first.rect.width, first.pivot.y / first.rect.height);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(clip.PixelSize.x, clip.PixelSize.y) * scale;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.Euler(0f, 0f, rotation);
            image.sprite = first;
            image.color = tint;
            image.gameObject.SetActive(true);

            PixelFxUiEffect effect = new PixelFxUiEffect { Rect = rect, Image = image, Clip = clip, Tint = tint };
            _live.Add(effect);
            return effect;
        }

        public void StopAll()
        {
            for (int i = _live.Count - 1; i >= 0; i--) End(i);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * Speed;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                PixelFxUiEffect e = _live[i];
                e.Time += dt * e.Speed;

                float fade = 1f;
                if (e.StopTime >= 0f)
                {
                    e.StopTime += dt;
                    if (e.StopTime >= PixelFxUiEffect.FadeSeconds) { End(i); continue; }
                    fade = 1f - e.StopTime / PixelFxUiEffect.FadeSeconds;
                }
                if (!e.Clip.Loop && e.Time >= e.Clip.Duration) { End(i); continue; }

                e.Image.sprite = e.Clip.Frames[e.Clip.FrameAt(e.Time)];
                Color color = e.Tint;
                color.a *= fade;
                e.Image.color = color;
            }
        }

        private void OnDisable() => StopAll();

        private void End(int index)
        {
            PixelFxUiEffect e = _live[index];
            _live.RemoveAt(index);
            e.Image.gameObject.SetActive(false);
            _pool.Add(e.Image);
            e.Rect = null;
        }

        private Image Take()
        {
            if (_pool.Count > 0)
            {
                Image pooled = _pool[_pool.Count - 1];
                _pool.RemoveAt(_pool.Count - 1);
                return pooled;
            }

            GameObject view = new GameObject("PixelFx", typeof(RectTransform), typeof(Image));
            view.transform.SetParent(transform, false);
            Image image = view.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }
    }
}
