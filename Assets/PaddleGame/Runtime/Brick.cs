using TMPro;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>
    /// One brick (or big brick): hit points, burn state and look. Movement is done by
    /// PaddleGameController. A dark panel with a bright border in the colour of its hit points;
    /// a hit flashes it and squashes it for a moment.
    /// </summary>
    public class Brick : MonoBehaviour
    {
        public SpriteRenderer Body;
        public SpriteRenderer Ring;
        public TMP_Text HpText;

        public Vector2 Size { get; private set; }
        public int Hp { get; private set; }
        public bool IsBoss { get; private set; }
        public bool IsDead => Hp <= 0;
        /// <summary>The bright colour of this brick, for sparks.</summary>
        public Color Tint { get; private set; } = Color.white;

        /// <summary>Chain Mark: when a marked brick breaks, the other marked bricks are hurt.</summary>
        public bool Marked;
        /// <summary>Minefield: explodes when it breaks.</summary>
        public bool Mined;
        /// <summary>Virus: takes damage every second and infects its neighbours when it breaks.</summary>
        public bool Infected;
        /// <summary>Pixel effects that loop on the brick while it burns or is infected.</summary>
        public PixelFx.PixelFxHandle BurnFx;
        public PixelFx.PixelFxHandle InfectFx;
        public float InfectTick;
        public int InfectDamage;
        public int InfectSpread;

        public int BurnDamage;
        public float BurnTime;
        public float BurnTick;

        private static readonly Color[] HpColors =
        {
            new Color32(46, 213, 115, 255), new Color32(77, 168, 218, 255), new Color32(0, 229, 255, 255),
            new Color32(165, 94, 234, 255), new Color32(255, 165, 2, 255), new Color32(255, 107, 168, 255),
        };
        private static readonly Color BossColor = new Color32(255, 71, 87, 255);
        private static readonly Color BurnColor = new Color32(255, 120, 30, 255);

        private float _flash;

        public void Setup(Vector2 size, int hp, bool isBoss)
        {
            Size = size;
            Hp = hp;
            IsBoss = isBoss;
            Vector2 face = new Vector2(size.x - 0.06f, size.y - 0.06f);
            Body.size = face;
            Ring.size = face;
            HpText.rectTransform.sizeDelta = new Vector2(size.x - 0.1f, size.y - 0.08f);
            HpText.fontSizeMax = isBoss ? 8f : 3.5f;
            Refresh();
        }

        public void Damage(int amount)
        {
            Hp -= amount;
            Refresh();
        }

        /// <summary>A short white flash and squash, for when the brick is hit.</summary>
        public void Hit()
        {
            _flash = 1f;
        }

        /// <summary>Redraws after Marked / Mined changed.</summary>
        public void Repaint() => Apply();

        public void Refresh()
        {
            HpText.text = Mathf.Max(0, Hp).ToString();
            Color color = IsBoss ? BossColor : HpColors[Mathf.Max(0, Hp - 1) % HpColors.Length];
            Tint = BurnTime > 0f ? Color.Lerp(color, BurnColor, 0.7f) : color;
            Apply();
        }

        private void Update()
        {
            if (_flash <= 0f) return;

            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 7f);
            transform.localScale = Vector3.one * (1f - 0.1f * _flash);
            Apply();
        }

        // Dark panel, bright border; a hit pulls the panel towards white.
        private void Apply()
        {
            Color panel = Color.Lerp(new Color(Tint.r * 0.32f, Tint.g * 0.32f, Tint.b * 0.32f, 1f), Color.white, _flash * 0.85f);
            Body.color = panel;
            Ring.color = Color.Lerp(Tint, Color.white, 0.25f + _flash * 0.6f);
            if (Infected) Ring.color = Color.Lerp(new Color32(180, 255, 40, 255), Color.white, _flash * 0.6f);
            if (Marked) Ring.color = Color.Lerp(new Color32(165, 94, 234, 255), Color.white, _flash * 0.6f);
            if (Mined) Ring.color = Color.Lerp(new Color32(255, 165, 2, 255), Color.white, _flash * 0.6f);
            HpText.color = Color.Lerp(Tint, Color.white, 0.55f);
        }

        /// <summary>Distance from a point to this brick's rectangle (0 inside).</summary>
        public float DistanceTo(Vector2 point)
        {
            Vector2 center = transform.position;
            float dx = Mathf.Max(Mathf.Abs(point.x - center.x) - Size.x * 0.5f, 0f);
            float dy = Mathf.Max(Mathf.Abs(point.y - center.y) - Size.y * 0.5f, 0f);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
