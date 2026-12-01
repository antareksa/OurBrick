using TMPro;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>One brick (or big brick): hit points, burn state and look. Movement is done by PaddleGameController.</summary>
    public class Brick : MonoBehaviour
    {
        public SpriteRenderer Body;
        public TMP_Text HpText;

        public Vector2 Size { get; private set; }
        public int Hp { get; private set; }
        public bool IsBoss { get; private set; }
        public bool IsDead => Hp <= 0;

        public int BurnDamage;
        public float BurnTime;
        public float BurnTick;

        private static readonly Color[] HpColors =
        {
            new Color(0.20f, 0.70f, 0.30f), new Color(0.20f, 0.60f, 0.75f), new Color(0.30f, 0.45f, 0.85f),
            new Color(0.55f, 0.35f, 0.85f), new Color(0.80f, 0.30f, 0.65f), new Color(0.85f, 0.45f, 0.20f),
        };
        private static readonly Color BossColor = new Color(0.55f, 0.12f, 0.2f);
        private static readonly Color BurnColor = new Color(1f, 0.45f, 0.1f);

        public void Setup(Vector2 size, int hp, bool isBoss)
        {
            Size = size;
            Hp = hp;
            IsBoss = isBoss;
            Body.transform.localScale = new Vector3(size.x - 0.06f, size.y - 0.06f, 1f);
            HpText.rectTransform.sizeDelta = new Vector2(size.x - 0.1f, size.y - 0.08f);
            HpText.fontSizeMax = isBoss ? 8f : 3.5f;
            Refresh();
        }

        public void Damage(int amount)
        {
            Hp -= amount;
            Refresh();
        }

        public void Refresh()
        {
            HpText.text = Mathf.Max(0, Hp).ToString();
            Color color = IsBoss ? BossColor : HpColors[Mathf.Max(0, Hp - 1) % HpColors.Length];
            Body.color = BurnTime > 0f ? Color.Lerp(color, BurnColor, 0.65f) : color;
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
