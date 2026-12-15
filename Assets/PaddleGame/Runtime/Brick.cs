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
        /// <summary>A scrolling pattern over the panel while the brick burns or is infected.</summary>
        public MeshRenderer Fx;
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
        /// <summary>A big brick's shield is up: it takes no damage.</summary>
        public bool Shielded;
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
            if (Fx != null)
            {
                Fx.GetComponent<MeshFilter>().sharedMesh = shape.Fill;
                _fxPhase = new Vector2(Random.value, Random.value);
            }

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

        public void Heal(int amount, int max)
        {
            Hp = Mathf.Min(max, Hp + amount);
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
            if (Shielded) Tint = Color.Lerp(Tint, new Color32(190, 225, 255, 255), 0.8f);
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
        /// <summary>How see-through the fire / virus layer is (1 = the pattern as drawn, 0 = invisible).</summary>
        private const float StatusFxOpacity = 0.08f;
        private static Texture2D _fireTexture, _virusTexture;
        private Vector2 _fxPhase;
        private int _fxKind;   // 0 none, 1 fire, 2 virus

        // Fire and virus slide a pattern over the panel: flames rising, or toxic bubbles drifting.
        private void ApplyStatusFx()
        {
            if (Fx == null) return;
            int kind = Infected ? 2 : BurnTime > 0f ? 1 : 0;
            if (kind == 0)
            {
                Fx.enabled = false;
                _fxKind = 0;
                return;
            }

            if (_block == null) _block = new MaterialPropertyBlock();
            Fx.GetPropertyBlock(_block);
            if (kind != _fxKind)
            {
                _fxKind = kind;
                _block.SetTexture("_MainTex", kind == 1 ? FireTexture() : VirusTexture());
                _block.SetVector("_Scroll", kind == 1 ? new Vector4(0f, 0.7f, _fxPhase.x, _fxPhase.y) : new Vector4(0.18f, 0.28f, _fxPhase.x, _fxPhase.y));
            }
            _block.SetColor("_Color", new Color(1f, 1f, 1f, StatusFxOpacity));
            Fx.SetPropertyBlock(_block);
            Fx.enabled = true;
        }

        private static Texture2D FireTexture()
        {
            if (_fireTexture == null) _fireTexture = MakePattern("BrickFire", 4, 2, new[]
            {
                (0.50f, new Color32(190, 40, 10, 150)),
                (0.62f, new Color32(255, 110, 20, 200)),
                (0.74f, new Color32(255, 190, 50, 230)),
                (0.86f, new Color32(255, 245, 160, 255)),
            }, 11);
            return _fireTexture;
        }

        private static Texture2D VirusTexture()
        {
            if (_virusTexture == null) _virusTexture = MakePattern("BrickVirus", 3, 3, new[]
            {
                (0.52f, new Color32(40, 120, 20, 120)),
                (0.64f, new Color32(90, 190, 30, 175)),
                (0.76f, new Color32(160, 240, 60, 225)),
                (0.88f, new Color32(225, 255, 150, 255)),
            }, 37);
            return _virusTexture;
        }

        // A 32 x 32 tileable pattern from value noise (`cellsX` x `cellsY` lattice cells, plus a finer layer), cut into a few
        // flat bands of colour so it stays pixel art. Below the first threshold a pixel is clear.
        private static Texture2D MakePattern(string name, int cellsX, int cellsY, (float, Color32)[] bands, int seed)
        {
            // 16 texels across one brick cell: chunky 2-pixel squares on the pixelated field.
            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = Lattice(u * cellsX, v * cellsY, cellsX, cellsY, seed) * 0.65f
                            + Lattice(u * cellsX * 2f, v * cellsY * 2f, cellsX * 2, cellsY * 2, seed + 7) * 0.35f;
                    Color32 color = new Color32(0, 0, 0, 0);
                    foreach ((float threshold, Color32 band) in bands) if (n >= threshold) color = band;
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // Smooth value noise on a lattice that wraps every `periodX` x `periodY` cells.
        private static float Lattice(float x, float y, int periodX, int periodY, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0, y0, periodX, periodY, seed), b = Hash(x0 + 1, y0, periodX, periodY, seed);
            float c = Hash(x0, y0 + 1, periodX, periodY, seed), d = Hash(x0 + 1, y0 + 1, periodX, periodY, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Hash(int x, int y, int periodX, int periodY, int seed)
        {
            x = ((x % periodX) + periodX) % periodX;
            y = ((y % periodY) + periodY) % periodY;
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2246822519u);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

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
            ApplyStatusFx();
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
