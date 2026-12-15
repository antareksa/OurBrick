using System.Collections.Generic;
using UnityEngine;

namespace PixelFx
{
    /// <summary>How one effect plays. Start from <see cref="Default"/> and change what you need.</summary>
    public struct PixelFxOptions
    {
        /// <summary>1 = the sheet's own pixel size at 100 pixels per world unit.</summary>
        public float Scale;
        /// <summary>When above 0, sets the scale so the effect's frame is this wide in world units (Scale is then ignored).</summary>
        public float Width;
        /// <summary>Degrees, counter-clockwise.</summary>
        public float Rotation;
        public Color Tint;
        public bool FlipX;
        public int SortingOrder;
        /// <summary>Stops (with a short fade) after this many seconds. 0 = play it all; for a looping effect, 0 = until stopped.</summary>
        public float MaxSeconds;
        /// <summary>Playback speed, 1 = normal.</summary>
        public float Speed;
        /// <summary>Moves with this transform, and ends when it is destroyed or switched off.</summary>
        public Transform Follow;
        public Vector2 Offset;

        public static PixelFxOptions Default => new PixelFxOptions { Scale = 1f, Tint = Color.white, Speed = 1f, SortingOrder = 8 };
    }

    /// <summary>A way to stop an effect early. Safe to keep after it has ended.</summary>
    public readonly struct PixelFxHandle
    {
        private readonly PixelFxStage.Instance _instance;
        private readonly int _generation;

        internal PixelFxHandle(PixelFxStage.Instance instance)
        {
            _instance = instance;
            _generation = instance != null ? instance.Generation : 0;
        }

        public bool IsPlaying => _instance != null && _instance.Active && _instance.Generation == _generation;

        public void Stop()
        {
            if (IsPlaying) _instance.Stopping = true;
        }
    }

    /// <summary>
    /// Plays pixel effects as sprites in the world. It creates itself the first time something plays, pools its
    /// sprites and caps how many can be on screen at once. Time is scaled game time, so a paused game holds still.
    /// </summary>
    public sealed class PixelFxStage : MonoBehaviour
    {
        /// <summary>The most effects alive at once; a new one-shot over this is dropped.</summary>
        public const int MaxLive = 72;
        private const float FadeSeconds = 0.2f;

        internal sealed class Instance
        {
            public Transform Body;
            public SpriteRenderer Renderer;
            public PixelFxClip Clip;
            public int Generation;
            public bool Active;
            public bool Stopping;
            public float Time;
            public float Speed;
            public float MaxSeconds;
            public float Fade;
            public Transform Follow;
            public Vector2 Offset;
            public Color Tint;
        }

        private static PixelFxStage _instance;
        private readonly List<Instance> _live = new List<Instance>();
        private readonly Stack<Instance> _pool = new Stack<Instance>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _instance = null;

        private static PixelFxStage Stage
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("PixelFx").AddComponent<PixelFxStage>();
                }
                return _instance;
            }
        }

        /// <summary>Plays a named effect at a world position at its own size.</summary>
        public static PixelFxHandle Play(string name, Vector2 position, float scale = 1f)
        {
            PixelFxOptions options = PixelFxOptions.Default;
            options.Scale = scale;
            return Play(name, position, options);
        }

        public static PixelFxHandle Play(string name, Vector2 position, PixelFxOptions options)
        {
            PixelFxClip clip = PixelFxLibrary.Get(name);
            if (clip == null) return default;
            return Stage.Begin(clip, position, options);
        }

        /// <summary>Stops everything that is playing (a new run, a new screen).</summary>
        public static void StopAll()
        {
            if (_instance == null) return;
            for (int i = _instance._live.Count - 1; i >= 0; i--) _instance.Release(i);
        }

        private PixelFxHandle Begin(PixelFxClip clip, Vector2 position, PixelFxOptions o)
        {
            if (_live.Count >= MaxLive && !clip.Loop) return default;

            Instance fx = _pool.Count > 0 ? _pool.Pop() : Create();
            fx.Generation++;
            fx.Active = true;
            fx.Stopping = false;
            fx.Clip = clip;
            fx.Time = 0f;
            fx.Speed = o.Speed > 0f ? o.Speed : 1f;
            fx.MaxSeconds = o.MaxSeconds;
            fx.Fade = 1f;
            fx.Follow = o.Follow;
            fx.Offset = o.Offset;
            fx.Tint = o.Tint.a > 0f ? o.Tint : Color.white;

            float scale = o.Width > 0f ? o.Width / (clip.PixelSize.x / PixelFxLibrary.PixelsPerUnit) : (o.Scale > 0f ? o.Scale : 1f);
            fx.Body.localScale = new Vector3(o.FlipX ? -scale : scale, scale, 1f);
            fx.Body.localRotation = Quaternion.Euler(0f, 0f, o.Rotation);
            fx.Body.position = Anchor(fx, position);
            fx.Renderer.sortingOrder = o.SortingOrder;
            fx.Renderer.sprite = clip.Frames[0];
            fx.Renderer.color = fx.Tint;
            fx.Body.gameObject.SetActive(true);
            _live.Add(fx);
            return new PixelFxHandle(fx);
        }

        private Instance Create()
        {
            GameObject go = new GameObject("Fx");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            return new Instance { Body = go.transform, Renderer = go.AddComponent<SpriteRenderer>() };
        }

        private static Vector3 Anchor(Instance fx, Vector2 position)
        {
            Vector2 at = fx.Follow != null ? (Vector2)fx.Follow.position + fx.Offset : position + fx.Offset;
            return new Vector3(at.x, at.y, 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Instance fx = _live[i];
                fx.Time += dt * fx.Speed;

                if (fx.Follow != null)
                {
                    if (!fx.Follow.gameObject.activeInHierarchy) fx.Stopping = true;
                    else fx.Body.position = Anchor(fx, fx.Body.position);
                }

                PixelFxClip clip = fx.Clip;
                float end = clip.Loop ? fx.MaxSeconds : (fx.MaxSeconds > 0f ? Mathf.Min(fx.MaxSeconds, clip.Duration) : clip.Duration);
                bool ending = fx.Stopping || (end > 0f && fx.Time >= end);

                if (ending && fx.Stopping)
                {
                    // Asked to stop: fade out quickly instead of vanishing.
                    fx.Fade -= dt / FadeSeconds;
                    if (fx.Fade <= 0f) { Release(i); continue; }
                }
                else if (ending)
                {
                    Release(i);
                    continue;
                }
                else if (end > 0f && !clip.Loop && fx.MaxSeconds > 0f && fx.MaxSeconds < clip.Duration && fx.Time > end - FadeSeconds)
                {
                    // Cut short: fade the last moments so the cut does not show.
                    fx.Fade = Mathf.Clamp01((end - fx.Time) / FadeSeconds);
                }

                fx.Renderer.sprite = clip.Frames[clip.FrameAt(fx.Time)];
                Color c = fx.Tint;
                c.a *= fx.Fade;
                fx.Renderer.color = c;
            }
        }

        private void Release(int index)
        {
            Instance fx = _live[index];
            _live.RemoveAt(index);
            fx.Active = false;
            fx.Generation++;
            fx.Body.gameObject.SetActive(false);
            _pool.Push(fx);
        }
    }
}
