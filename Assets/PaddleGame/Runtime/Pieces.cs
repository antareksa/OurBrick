using System.Collections.Generic;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>Per-ball state of the simulation.</summary>
    public class BallState
    {
        public Transform View;
        public BallType Type;
        /// <summary>What the ball acts as right now. Same as Type, except a Gambler, which rerolls it on every paddle touch.</summary>
        public BallType Effect;
        /// <summary>Wall bounces since the last paddle touch (for the Charge ball).</summary>
        public int Bounces;
        /// <summary>Rubber ball: speed multiplier, grows with each brick hit and resets on the paddle.</summary>
        public float Speed = 1f;
        // Satellite ball: the little orbiting balls (children of the ball's view) and when each brick may be hit again.
        public readonly List<Transform> Satellites = new List<Transform>();
        public float SatelliteAngle;
        public readonly Dictionary<Brick, float> SatelliteCooldown = new Dictionary<Brick, float>();
        public Vector2 Position;
        public Vector2 Direction;
        public int PierceLeft;
        // Passive state; all but Life is cleared by the next paddle touch.
        public bool Sweet;
        public int Combo;
        public int Charge;
        /// <summary>A short-lived Split copy: costs no HP when it is lost.</summary>
        public bool IsCopy;
        public float Life;
        /// <summary>Split ball copies: brick hits left before the copy disappears (0 = not counted).</summary>
        public int HitsLeft;
        // Bricks being passed through, ignored until the ball is clear of them.
        public readonly List<Brick> Passing = new List<Brick>();
    }

    /// <summary>One falling drop.</summary>
    public class DropState
    {
        public Transform View;
        public DropType Type;
        /// <summary>Coin worth.</summary>
        public int Value;
    }

    /// <summary>A short fading flash or line so effects can be seen. Display only.</summary>
    public class Fx : MonoBehaviour
    {
        private const float Duration = 0.25f;

        /// <summary>Balance testing runs a whole run in one frame: make no effect objects then.</summary>
        public static bool Silent;

        private SpriteRenderer _sprite;
        private Color _color;
        private float _age;

        /// <summary>A box of the given size, rotated by angle degrees.</summary>
        public static void Box(Sprite sprite, Vector2 center, Vector2 size, float angle, Color color, Transform parent)
        {
            if (Silent) return;
            Fx fx = new GameObject("Fx").AddComponent<Fx>();
            fx.transform.SetParent(parent, false);
            fx.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, angle));
            fx.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            fx._sprite = fx.gameObject.AddComponent<SpriteRenderer>();
            fx._sprite.sprite = sprite;
            fx._sprite.color = color;
            fx._sprite.sortingOrder = 6;
            fx._color = color;
        }

        public static void Line(Sprite square, Vector2 from, Vector2 to, Color color, Transform parent)
        {
            Vector2 delta = to - from;
            Box(square, (from + to) * 0.5f, new Vector2(delta.magnitude, 0.08f),
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, color, parent);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Color color = _color;
            color.a *= Mathf.Clamp01(1f - _age / Duration);
            _sprite.color = color;
            if (_age >= Duration) Destroy(gameObject);
        }
    }
}
