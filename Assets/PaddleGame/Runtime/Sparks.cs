using System.Collections.Generic;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>
    /// Hit effects in the field: little streaks that fly out of a hit and fade, and rings that
    /// swell and fade. Display only, pooled, capped so a screen full of balls stays cheap.
    /// </summary>
    public class Sparks : MonoBehaviour
    {
        private const int MaxLive = 320;

        private class Bit
        {
            public Transform Body;
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Gravity;
            public float Size;
            public float Age;
            public float Life;
            public Color Color;
            public bool IsRing;
            public float From;
            public float To;
        }

        private readonly List<Bit> _live = new List<Bit>();
        private readonly List<Bit> _pool = new List<Bit>();
        private Sprite _square;
        private Sprite _ring;

        public void Init(Sprite square, Sprite ring)
        {
            _square = square;
            _ring = ring;
        }

        /// <summary>Throws `count` streaks from a point. Angle 90 is straight up; spread is the half-width of the cone in degrees.</summary>
        public void Burst(Vector2 position, Color color, int count, float speed, float size, float life,
            float gravity = 0f, float angle = 90f, float spread = 180f)
        {
            if (Fx.Silent) return;
            for (int i = 0; i < count && _live.Count < MaxLive; i++)
            {
                Bit bit = Take(false);
                float direction = (angle + Random.Range(-spread, spread)) * Mathf.Deg2Rad;
                float velocity = speed * Random.Range(0.4f, 1f);
                bit.Body.position = position;
                bit.Velocity = new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * velocity;
                bit.Gravity = gravity;
                bit.Size = size * Random.Range(0.7f, 1.3f);
                bit.Age = 0f;
                bit.Life = life * Random.Range(0.7f, 1.2f);
                bit.Color = color;
                bit.Renderer.sortingOrder = 7;
                bit.Renderer.color = color;
                bit.Body.gameObject.SetActive(true);
                _live.Add(bit);
            }
        }

        /// <summary>A ring that grows from one size to another (diameters, world units) while fading.</summary>
        public void Ring(Vector2 position, Color color, float from, float to, float life)
        {
            if (Fx.Silent) return;
            if (_live.Count >= MaxLive) return;

            Bit bit = Take(true);
            bit.Body.position = position;
            bit.Body.rotation = Quaternion.identity;
            bit.Velocity = Vector2.zero;
            bit.Gravity = 0f;
            bit.Age = 0f;
            bit.Life = life;
            bit.Color = color;
            bit.From = from;
            bit.To = to;
            bit.Renderer.sortingOrder = 6;
            bit.Renderer.color = color;
            bit.Body.localScale = Vector3.one * from;
            bit.Body.gameObject.SetActive(true);
            _live.Add(bit);
        }

        private Bit Take(bool ring)
        {
            for (int i = _pool.Count - 1; i >= 0; i--)
            {
                if (_pool[i].IsRing != ring) continue;
                Bit pooled = _pool[i];
                _pool.RemoveAt(i);
                return pooled;
            }

            GameObject view = new GameObject(ring ? "Ring" : "Spark");
            view.transform.SetParent(transform, false);
            SpriteRenderer renderer = view.AddComponent<SpriteRenderer>();
            renderer.sprite = ring ? _ring : _square;
            return new Bit { Body = view.transform, Renderer = renderer, IsRing = ring };
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Bit bit = _live[i];
                bit.Age += dt;
                if (bit.Age >= bit.Life)
                {
                    bit.Body.gameObject.SetActive(false);
                    _live.RemoveAt(i);
                    _pool.Add(bit);
                    continue;
                }

                float k = bit.Age / bit.Life;
                Color color = bit.Color;
                if (bit.IsRing)
                {
                    float grow = 1f - (1f - k) * (1f - k);
                    bit.Body.localScale = Vector3.one * Mathf.Lerp(bit.From, bit.To, grow);
                    color.a *= 1f - k;
                }
                else
                {
                    bit.Velocity.y -= bit.Gravity * dt;
                    bit.Body.position += (Vector3)(bit.Velocity * dt);
                    float angle = Mathf.Atan2(bit.Velocity.y, bit.Velocity.x) * Mathf.Rad2Deg;
                    bit.Body.rotation = Quaternion.Euler(0f, 0f, angle);
                    // A streak: long along its flight, thin across, shrinking and fading.
                    bit.Body.localScale = new Vector3(bit.Size * (1f - 0.7f * k) * 2.2f, bit.Size * (1f - 0.5f * k), 1f);
                    color.a *= 1f - k * k;
                }
                bit.Renderer.color = color;
            }
        }
    }
}
