using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PixelFx;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>One slot in the chest window that shows an upgrade.</summary>
    [Serializable]
    public class ChestSlot
    {
        public RectTransform Root;
        public Image Icon;
        public Image Stripe;
        public TMP_Text Name;
        public TMP_Text Level;
    }

    /// <summary>
    /// The treasure window: "Treasure found!", press OPEN, the chest shakes, bursts open in a
    /// flash with light beams and coins, and the upgrades spin in one by one. Pressing OPEN or
    /// DONE again while it plays skips ahead. Plays on real time, the game is paused behind it.
    /// </summary>
    public class ChestWindow : MonoBehaviour
    {
        public RectTransform Frame;
        public RectTransform ChestRoot;
        public RectTransform Lid;
        public RectTransform Fx;
        /// <summary>Pixel effects behind the chest (rays) and in front of it (bursts, confetti).</summary>
        public PixelFxUi PixelBack;
        public PixelFxUi PixelFront;
        public Image Light;
        public Image Glow;
        public Image Flash;
        public Image[] Beams;
        public TMP_Text Title;
        public Button OpenButton;
        public Button DoneButton;
        public ChestSlot[] Slots;

        private enum Phase { Idle, Opening, Done }

        private class Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Gravity;
            public float Age;
            public float Life;
            public float Flip;
            public float Spin;
            public Color Color;
        }

        private static readonly Color Gold = new Color32(255, 212, 41, 255);
        private static readonly Color[] Sparkle =
        {
            new Color32(255, 212, 41, 255), new Color32(255, 230, 110, 255), new Color32(255, 165, 2, 255),
            new Color32(255, 255, 255, 255), new Color32(165, 94, 234, 255), new Color32(0, 229, 255, 255),
        };
        private static readonly Color[] Coins =
        {
            new Color32(255, 212, 41, 255), new Color32(255, 230, 110, 255), new Color32(255, 165, 2, 255),
        };

        private static string BallLabel(int type) => Loadout.BallNames[type].ToUpperInvariant() + " BALL";

        private readonly List<Particle> _live = new List<Particle>();
        private readonly List<Particle> _pool = new List<Particle>();
        private PaddleGameController _game;
        private Phase _phase;
        private float _speed = 1f;
        private float _idleTime;
        private float _sparkTimer;
        private Vector2 _chestHome;
        private Vector2 _frameHome;
        private readonly Color[] _beamColors = new Color[8];
        private PixelFxUiEffect _rays;

        // How big one pixel of a pixel effect is, in window units (a whole number keeps the pixels even).
        private const float PixelScale = 5f;

        private void Awake()
        {
            _chestHome = ChestRoot.anchoredPosition;
            _frameHome = Frame.anchoredPosition;
            for (int i = 0; i < Beams.Length; i++) _beamColors[i] = Beams[i].color;
            OpenButton.onClick.AddListener(Confirm);
            DoneButton.onClick.AddListener(Confirm);
        }

        /// <summary>Call after the window is active.</summary>
        public void Begin(PaddleGameController game)
        {
            _game = game;
            StopAllCoroutines();
            ClearParticles();
            _phase = Phase.Idle;
            _speed = 1f;
            _idleTime = 0f;

            // Gold rays turn slowly behind the chest while it waits.
            PixelBack.StopAll();
            PixelFront.StopAll();
            _rays = PixelBack.Play("sunburst", ChestPos() + new Vector2(0f, 70f), PixelScale, new Color(1f, 0.9f, 0.55f, 0.5f));

            Title.text = "TREASURE FOUND";
            Title.color = Gold;
            Title.rectTransform.localScale = Vector3.one;
            ChestRoot.anchoredPosition = _chestHome;
            ChestRoot.localRotation = Quaternion.identity;
            ChestRoot.localScale = Vector3.one;
            Frame.anchoredPosition = _frameHome;
            Frame.localScale = Vector3.one;
            Lid.localRotation = Quaternion.identity;
            SetAlpha(Light, 0f);
            SetAlpha(Glow, 0.25f);
            SetAlpha(Flash, 0f);
            for (int i = 0; i < Beams.Length; i++) SetAlpha(Beams[i], 0f);
            foreach (ChestSlot slot in Slots) slot.Root.gameObject.SetActive(false);

            OpenButton.gameObject.SetActive(true);
            OpenButton.transform.localScale = Vector3.one;
            DoneButton.gameObject.SetActive(false);
        }

        /// <summary>OPEN, DONE, or the confirm key: starts the opening, skips ahead, or closes.</summary>
        public void Confirm()
        {
            switch (_phase)
            {
                case Phase.Idle:
                    StartCoroutine(Sequence());
                    break;
                case Phase.Opening:
                    _speed = 6f;
                    break;
                case Phase.Done:
                    _game.CloseChest();
                    break;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            PixelBack.Speed = PixelFront.Speed = _speed;
            UpdateParticles(dt);
            if (_phase != Phase.Idle) return;

            // Waiting to be opened: the chest bobs, glows and throws off sparkles.
            _idleTime += dt;
            ChestRoot.anchoredPosition = _chestHome + new Vector2(0f, Mathf.Sin(_idleTime * 3f) * 8f);
            ChestRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_idleTime * 1.7f) * 1.5f);
            SetAlpha(Glow, 0.28f + 0.1f * Mathf.Sin(_idleTime * 2.4f));
            Title.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(_idleTime * 4f));
            OpenButton.transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(_idleTime * 5f));

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.14f;
                Burst(ChestPos() + new Vector2(UnityEngine.Random.Range(-140f, 140f), 40f), 1, 40f, 120f, 90f, 40f, 0f, Sparkle, 6f, 12f, 1.1f, false);
            }
        }

        // ---- The opening ----

        private IEnumerator Sequence()
        {
            _phase = Phase.Opening;
            OpenButton.gameObject.SetActive(false);
            List<ChestResult> results = _game.OpenChest();
            foreach (ChestResult result in results)
            {
                string name = result.Boon.IsSkill ? Loadout.SkillNames[result.Boon.Type] : Loadout.BallNames[result.Boon.Type];
                _game.Hud.Log("SEC", name + " Lv " + result.From + " > " + result.To, Tone.Good);
            }
            Title.rectTransform.localScale = Vector3.one;

            // The chest shakes harder and harder and glows.
            float time = 0f;
            const float shakeTime = 0.9f;
            while (time < shakeTime)
            {
                float k = time / shakeTime;
                float amp = 3f + 20f * k * k;
                ChestRoot.anchoredPosition = _chestHome + new Vector2(UnityEngine.Random.Range(-amp, amp), UnityEngine.Random.Range(-amp, amp) * 0.5f);
                ChestRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 70f) * (2f + 6f * k));
                ChestRoot.localScale = Vector3.one * (1f + 0.12f * k);
                SetAlpha(Glow, 0.3f + 0.6f * k);
                SetAlpha(Light, 0.5f * k);
                if (_rays != null && _rays.IsPlaying)
                {
                    // The rays swell and brighten as the chest gets ready to burst.
                    _rays.Tint = new Color(1f, 0.9f, 0.55f, 0.5f + 0.4f * k);
                    _rays.Rect.localScale = Vector3.one * (1f + 0.35f * k);
                    _rays.Speed = 1f + 3f * k;
                }
                if (UnityEngine.Random.value < 0.25f + k * 0.5f)
                {
                    Burst(ChestPos() + new Vector2(UnityEngine.Random.Range(-150f, 150f), 20f), 2, 120f, 320f, 90f, 60f, 200f, Sparkle, 6f, 14f, 0.8f, false);
                }
                time += Dt();
                yield return null;
            }

            // Boom: flash, lid flies open, beams, coins and a jolt of the whole window.
            ChestRoot.anchoredPosition = _chestHome;
            ChestRoot.localRotation = Quaternion.identity;
            Title.text = "";
            StartCoroutine(FlashRoutine(1f, 0.5f));
            StartCoroutine(LidRoutine());
            StartCoroutine(BeamRoutine());
            StartCoroutine(JoltRoutine());
            PixelFront.Play("boom", ChestPos() + new Vector2(0f, 70f), PixelScale * 1.4f, Color.white);
            if (_rays != null && _rays.IsPlaying) _rays.Speed = 1f;
            Burst(ChestPos() + new Vector2(0f, 60f), 70, 350f, 1100f, 90f, 75f, 1500f, Coins, 12f, 24f, 1.6f, true);
            Burst(ChestPos() + new Vector2(0f, 60f), 40, 200f, 800f, 90f, 90f, 900f, Sparkle, 6f, 16f, 1.2f, false);
            yield return Wait(0.55f);

            // The upgrades spin in one by one.
            if (results.Count == 0)
            {
                yield return Wait(0.3f);
                Title.text = "ALL SYSTEMS MAXED";
            }
            else
            {
                for (int i = 0; i < results.Count; i++)
                {
                    float x = (i - (results.Count - 1) * 0.5f) * 330f;
                    yield return Reveal(Slots[i], results[i], new Vector2(x, 130f));
                    yield return Wait(0.25f);
                }
                Title.text = "UPGRADE COMPLETE";
            }

            // Confetti from both sides of the window.
            PixelFront.Play("confetti", new Vector2(0f, -400f), PixelScale * 1.1f, Color.white);

            // The title lands with a pop and the button slides in.
            Title.color = Gold;
            yield return Pop(Title.rectTransform, 1.5f, 0.3f);
            _speed = 1f;
            _phase = Phase.Done;
            DoneButton.gameObject.SetActive(true);
            yield return Pop(DoneButton.transform, 1.3f, 0.3f);
            StartCoroutine(IdleAfter());
        }

        // Keeps the finished window alive: the chest breathes, light sways, sparks drift.
        private IEnumerator IdleAfter()
        {
            float time = 0f;
            while (_phase == Phase.Done)
            {
                time += Time.unscaledDeltaTime;
                DoneButton.transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(time * 5f));
                for (int i = 0; i < Beams.Length; i++)
                {
                    Beams[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, BeamAngle(i) + Mathf.Sin(time * 0.9f + i) * 4f);
                    SetAlpha(Beams[i], _beamColors[i].a * (0.8f + 0.2f * Mathf.Sin(time * 3f + i)));
                }
                if (UnityEngine.Random.value < 0.15f)
                {
                    Burst(ChestPos() + new Vector2(UnityEngine.Random.Range(-160f, 160f), 60f), 1, 60f, 200f, 90f, 50f, -20f, Sparkle, 6f, 12f, 1.4f, false);
                }
                yield return null;
            }
        }

        private IEnumerator Reveal(ChestSlot slot, ChestResult result, Vector2 position)
        {
            Boon boon = result.Boon;
            string finalName = boon.IsSkill ? Loadout.SkillNames[boon.Type].ToUpperInvariant() : BallLabel(boon.Type);
            Color finalColor = boon.IsSkill ? Gold : PaddleGameController.BallColors[boon.Type];

            slot.Root.gameObject.SetActive(true);
            slot.Root.anchoredPosition = position;
            slot.Level.text = "";

            // The reel: names and colours flick past, slowing down.
            float time = 0f, next = 0f, interval = 0.05f;
            const float reelTime = 0.95f;
            while (time < reelTime)
            {
                if (time >= next)
                {
                    bool skill = UnityEngine.Random.value < 0.5f;
                    int type = UnityEngine.Random.Range(0, 5);
                    slot.Name.text = skill ? Loadout.SkillNames[type].ToUpperInvariant() : BallLabel(type);
                    Color color = skill ? Gold : PaddleGameController.BallColors[type];
                    slot.Icon.color = color;
                    slot.Stripe.color = color;
                    interval *= 1.12f;
                    next = time + interval;
                }
                float k = time / reelTime;
                float scale = Mathf.Lerp(0.2f, 1f, 1f - Mathf.Pow(1f - Mathf.Min(1f, k * 3f), 3f));
                slot.Root.localScale = Vector3.one * scale;
                slot.Icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + k * 360f);
                time += Dt();
                yield return null;
            }

            // Landed: the real upgrade pops in with a flash and a spray.
            slot.Name.text = finalName;
            slot.Icon.color = finalColor;
            slot.Stripe.color = finalColor;
            slot.Level.text = "LV " + result.From + "  >  LV " + result.To;
            slot.Icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            StartCoroutine(FlashRoutine(0.35f, 0.25f));
            Vector2 at = SlotFxPos(position);
            PixelFront.Play("collect-burst", at, PixelScale * 0.8f, Color.Lerp(Color.white, finalColor, 0.45f));
            Burst(at, 26, 200f, 700f, 90f, 90f, 900f, Sparkle, 6f, 14f, 1.1f, false);
            Burst(at, 14, 200f, 600f, 90f, 80f, 1200f, Coins, 12f, 22f, 1.3f, true);
            yield return Pop(slot.Root, 1.35f, 0.3f);
        }

        // ---- Small effects ----

        private IEnumerator FlashRoutine(float strength, float duration)
        {
            float time = 0f;
            while (time < duration)
            {
                SetAlpha(Flash, strength * (1f - time / duration));
                time += Dt();
                yield return null;
            }
            SetAlpha(Flash, 0f);
        }

        private IEnumerator LidRoutine()
        {
            float time = 0f;
            const float duration = 0.45f;
            while (time < duration)
            {
                float k = time / duration;
                // Overshoots, then settles.
                float eased = 1f - Mathf.Pow(1f - k, 3f);
                float angle = 34f * eased + Mathf.Sin(k * Mathf.PI) * 14f;
                Lid.localRotation = Quaternion.Euler(0f, 0f, angle);
                ChestRoot.localScale = Vector3.one * Mathf.Lerp(1.12f, 1.0f, eased);
                SetAlpha(Light, Mathf.Lerp(0.5f, 1f, eased));
                time += Dt();
                yield return null;
            }
            Lid.localRotation = Quaternion.Euler(0f, 0f, 34f);
            ChestRoot.localScale = Vector3.one;
            SetAlpha(Light, 1f);
        }

        private IEnumerator BeamRoutine()
        {
            float time = 0f;
            const float duration = 0.4f;
            while (time < duration)
            {
                float k = Mathf.Clamp01(time / duration);
                for (int i = 0; i < Beams.Length; i++)
                {
                    float spread = BeamAngle(i) * (0.3f + 0.7f * k);
                    Beams[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, spread);
                    SetAlpha(Beams[i], _beamColors[i].a * k);
                    Beams[i].rectTransform.localScale = new Vector3(1f, 0.4f + 0.6f * k, 1f);
                }
                time += Dt();
                yield return null;
            }
        }

        private IEnumerator JoltRoutine()
        {
            float time = 0f;
            const float duration = 0.45f;
            while (time < duration)
            {
                float k = 1f - time / duration;
                Frame.anchoredPosition = _frameHome + new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * 18f * k;
                Frame.localScale = Vector3.one * (1f + 0.025f * k);
                time += Dt();
                yield return null;
            }
            Frame.anchoredPosition = _frameHome;
            Frame.localScale = Vector3.one;
        }

        // Scales up past full size and settles back (an overshoot).
        private IEnumerator Pop(Transform target, float peak, float duration)
        {
            float time = 0f;
            while (time < duration)
            {
                float k = time / duration;
                float scale = Mathf.Lerp(peak, 1f, 1f - Mathf.Pow(1f - k, 3f));
                target.localScale = Vector3.one * scale;
                time += Dt();
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        private IEnumerator Wait(float seconds)
        {
            float time = 0f;
            while (time < seconds)
            {
                time += Dt();
                yield return null;
            }
        }

        private float Dt() => Time.unscaledDeltaTime * _speed;

        private static float BeamAngle(int index)
        {
            // Index 0 is the middle beam; the rest fan out left and right.
            if (index == 0) return 0f;
            return (index % 2 == 1 ? 1f : -1f) * (24f + 12f * ((index - 1) / 2));
        }

        private Vector2 ChestPos() => _chestHome;

        private Vector2 SlotFxPos(Vector2 slotPosition) => slotPosition;

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }

        // ---- Particles ----

        // Sprays `count` bits from a point. Angles are degrees, 90 is straight up; `coin` makes them flip like coins.
        private void Burst(Vector2 position, int count, float speedMin, float speedMax, float angle, float spread,
            float gravity, Color[] palette, float sizeMin, float sizeMax, float life, bool coin)
        {
            for (int i = 0; i < count; i++)
            {
                if (_live.Count >= 260) return;

                Particle p = Take();
                float direction = (angle + UnityEngine.Random.Range(-spread, spread)) * Mathf.Deg2Rad;
                float speed = UnityEngine.Random.Range(speedMin, speedMax);
                float size = UnityEngine.Random.Range(sizeMin, sizeMax);
                p.Rect.anchoredPosition = position;
                p.Rect.sizeDelta = new Vector2(size, size);
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 90f));
                p.Velocity = new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * speed;
                p.Gravity = gravity;
                p.Age = 0f;
                p.Life = life * UnityEngine.Random.Range(0.8f, 1.2f);
                p.Flip = coin ? UnityEngine.Random.Range(8f, 16f) : 0f;
                p.Spin = UnityEngine.Random.Range(-360f, 360f);
                p.Color = palette[UnityEngine.Random.Range(0, palette.Length)];
                p.Image.color = p.Color;
                p.Rect.gameObject.SetActive(true);
                _live.Add(p);
            }
        }

        private Particle Take()
        {
            if (_pool.Count > 0)
            {
                Particle pooled = _pool[_pool.Count - 1];
                _pool.RemoveAt(_pool.Count - 1);
                return pooled;
            }

            GameObject view = new GameObject("Bit", typeof(RectTransform), typeof(Image));
            view.transform.SetParent(Fx, false);
            Image image = view.GetComponent<Image>();
            image.raycastTarget = false;
            return new Particle { Rect = view.GetComponent<RectTransform>(), Image = image };
        }

        private void UpdateParticles(float dt)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Particle p = _live[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    Recycle(i);
                    continue;
                }

                p.Velocity.y -= p.Gravity * dt;
                p.Rect.anchoredPosition += p.Velocity * dt;
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Rect.localEulerAngles.z + p.Spin * dt);
                float flip = p.Flip > 0f ? Mathf.Abs(Mathf.Cos(p.Age * p.Flip)) : 1f;
                p.Rect.localScale = new Vector3(Mathf.Max(0.15f, flip), 1f, 1f);
                float fade = 1f - Mathf.Pow(p.Age / p.Life, 3f);
                Color color = p.Color;
                color.a = fade;
                p.Image.color = color;
            }
        }

        private void Recycle(int index)
        {
            Particle p = _live[index];
            _live.RemoveAt(index);
            p.Rect.gameObject.SetActive(false);
            _pool.Add(p);
        }

        private void ClearParticles()
        {
            for (int i = _live.Count - 1; i >= 0; i--) Recycle(i);
        }
    }
}
