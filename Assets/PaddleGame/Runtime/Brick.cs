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
        public MeshRenderer Body;
        public MeshRenderer Ring;
        public TMP_Text HpText;

        /// <summary>The box around the whole piece (joined bricks are bigger than one cell).</summary>
        public Vector2 Size { get; private set; }
        public BrickShape Shape { get; private set; }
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

        public void Setup(BrickShape shape, int hp, bool isBoss)
        {
            Shape = shape;
            Size = shape.Size;
            Hp = hp;
            IsBoss = isBoss;
            Body.GetComponent<MeshFilter>().sharedMesh = shape.Fill;
            Ring.GetComponent<MeshFilter>().sharedMesh = shape.Rim;

            // The number sits in the middle of the piece; a joined piece has room for a bigger one.
            int cells = shape.Cells.Length;
            Vector2 cell = shape.CellRects[0].size;
            HpText.rectTransform.localPosition = shape.TextAt;
            HpText.rectTransform.sizeDelta = isBoss
                ? new Vector2(shape.Size.x - 0.1f, shape.Size.y - 0.08f)
                : new Vector2(cell.x * (cells > 1 ? 1.3f : 1f) - 0.1f, cell.y - 0.08f);
            HpText.fontSizeMax = isBoss ? 8f : (cells > 1 ? 4.5f : 3.5f);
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

        private static MaterialPropertyBlock _block;

        // A mesh has no colour of its own: tint it through the material's _Color.
        private static void Paint(MeshRenderer renderer, Color color)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_block);
            _block.SetColor("_Color", color);
            renderer.SetPropertyBlock(_block);
        }

        // Dark panel, bright border; a hit pulls the panel towards white.
        private void Apply()
        {
            Color panel = Color.Lerp(new Color(Tint.r * 0.32f, Tint.g * 0.32f, Tint.b * 0.32f, 1f), Color.white, _flash * 0.85f);
            Paint(Body, panel);
            Color rim = Color.Lerp(Tint, Color.white, 0.25f + _flash * 0.6f);
            if (Infected) rim = Color.Lerp(new Color32(180, 255, 40, 255), Color.white, _flash * 0.6f);
            if (Marked) rim = Color.Lerp(new Color32(165, 94, 234, 255), Color.white, _flash * 0.6f);
            if (Mined) rim = Color.Lerp(new Color32(255, 165, 2, 255), Color.white, _flash * 0.6f);
            Paint(Ring, rim);
            HpText.color = Color.Lerp(Tint, Color.white, 0.55f);
        }

        /// <summary>
        /// Distance from a point to this brick (0 inside). When the box around the brick is already `limit`
        /// or more away, that box distance is returned instead of the exact one: it is cheaper and still "too far".
        /// </summary>
        public float DistanceTo(Vector2 point, float limit = float.MaxValue)
        {
            Vector2 local = point - (Vector2)transform.position;
            float dx = Mathf.Max(Mathf.Abs(local.x) - Size.x * 0.5f, 0f);
            float dy = Mathf.Max(Mathf.Abs(local.y) - Size.y * 0.5f, 0f);
            float box = Mathf.Sqrt(dx * dx + dy * dy);
            if (box >= limit) return box;
            return Shape.DistanceTo(local);
        }

        /// <summary>The point on the outline nearest to `point`, and the outline's outward direction there (world space).</summary>
        public void Nearest(Vector2 point, out Vector2 closest, out Vector2 normal)
        {
            Vector2 centre = transform.position;
            Shape.Nearest(point - centre, out Vector2 local, out normal);
            closest = local + centre;
        }

        /// <summary>True when a vertical line at x (give or take `pad`) crosses one of this brick's cells.</summary>
        public bool CoversX(float x, float pad)
        {
            Vector2 centre = transform.position;
            foreach (Rect cell in Shape.CellRects)
            {
                if (x >= centre.x + cell.xMin - pad && x <= centre.x + cell.xMax + pad) return true;
            }
            return false;
        }

        /// <summary>True when a row whose middle is at y crosses one of this brick's cells.</summary>
        public bool CoversY(float y)
        {
            Vector2 centre = transform.position;
            foreach (Rect cell in Shape.CellRects)
            {
                if (Mathf.Abs(centre.y + cell.center.y - y) < cell.height * 0.5f) return true;
            }
            return false;
        }
    }
}
