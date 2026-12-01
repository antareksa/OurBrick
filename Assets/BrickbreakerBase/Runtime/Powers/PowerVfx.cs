using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>Short fading lines and flashes so power effects can be seen. Display only.</summary>
    public class PowerVfx : MonoBehaviour
    {
        private const float Duration = 0.25f;
        private const float LineWidth = 0.1f;
        private const int SortingOrder = 6;

        private static Material _material;

        private LineRenderer _line;
        private SpriteRenderer _sprite;
        private Color _color;
        private float _age;

        public static void Line(Vector3 from, Vector3 to, Color color)
        {
            if (_material == null) _material = new Material(Shader.Find("Sprites/Default"));

            PowerVfx fx = Create("Lightning", color);
            fx._line = fx.gameObject.AddComponent<LineRenderer>();
            fx._line.sharedMaterial = _material;
            fx._line.positionCount = 2;
            fx._line.SetPosition(0, from);
            fx._line.SetPosition(1, to);
            fx._line.widthMultiplier = LineWidth;
            fx._line.startColor = fx._line.endColor = color;
            fx._line.sortingOrder = SortingOrder;
        }

        public static void Cross(Vector3 center, Vector2 cellSize, int range, Color color)
        {
            Bar(center, new Vector3((range * 2 + 1) * cellSize.x, 0.45f, 1f), color);
            Bar(center, new Vector3(0.45f, (range * 2 + 1) * cellSize.y, 1f), color);
        }

        private static void Bar(Vector3 center, Vector3 size, Color color)
        {
            PowerVfx fx = Create("Explosion", color);
            fx.transform.position = center;
            fx.transform.localScale = size;
            fx._sprite = fx.gameObject.AddComponent<SpriteRenderer>();
            fx._sprite.sprite = WorldFactory.Square;
            fx._sprite.color = color;
            fx._sprite.sortingOrder = SortingOrder;
        }

        private static PowerVfx Create(string name, Color color)
        {
            PowerVfx fx = new GameObject(name).AddComponent<PowerVfx>();
            fx._color = color;
            return fx;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Color color = _color;
            color.a *= Mathf.Clamp01(1f - _age / Duration);
            if (_line != null) _line.startColor = _line.endColor = color;
            if (_sprite != null) _sprite.color = color;
            if (_age >= Duration) Destroy(gameObject);
        }
    }
}
