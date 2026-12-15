using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>
    /// The form of a brick: one or more grid cells joined into a single piece, with every outer corner cut (an octagon
    /// for a single cell). Holds the outline the ball bounces off, and the generated fill and border sprites.
    /// Shapes are shared: one per distinct set of cells, cell size and corner cut.
    /// </summary>
    public sealed class BrickShape
    {
        /// <summary>Most rows a joined brick may span (it grows upwards from the row it spawns in).</summary>
        public const int MaxRows = 3;

        // Joined bricks, top row first: '#' is a cell. Weights say how often each is picked.
        public static readonly string[][] Patterns =
        {
            new[] { "##" },
            new[] { "#", "#" },
            new[] { "###" },
            new[] { "#", "#", "#" },
            new[] { "##", "#." },
            new[] { "##", ".#" },
            new[] { "#.", "##" },
            new[] { ".#", "##" },
            new[] { "##", "##" },
        };
        public static readonly float[] Weights = { 4f, 3f, 2f, 1.5f, 1f, 1f, 1f, 1f, 1f };

                private const float DefaultGap = 0.03f; // the face is this much smaller than its cells, so neighbours do not touch
        private const float Border = 0.07f;  // width of the bright border

        public static readonly Vector2Int[] SingleCell = { Vector2Int.zero };

        private static readonly Dictionary<string, BrickShape> Cache = new Dictionary<string, BrickShape>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => Cache.Clear();

        /// <summary>The cells: column to the right, row upwards, the smallest of each 0.</summary>
        public Vector2Int[] Cells { get; private set; }
        public int Columns { get; private set; }
        public int Rows { get; private set; }
        /// <summary>World size of the box around the whole piece.</summary>
        public Vector2 Size { get; private set; }
        /// <summary>Where the number sits, relative to the box centre.</summary>
        public Vector2 TextAt { get; private set; }
        /// <summary>Each cell's box, relative to the box centre.</summary>
        public Rect[] CellRects { get; private set; }
        /// <summary>The outline the ball bounces off (counter-clockwise, relative to the box centre).</summary>
        public Vector2[] Face { get; private set; }
        public Mesh Fill { get; private set; }
        public Mesh Rim { get; private set; }

        public static Vector2Int[] ParsePattern(string[] rows)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] == '#') cells.Add(new Vector2Int(c, rows.Length - 1 - r));
                }
            }
            return cells.ToArray();
        }

        public static Vector2Int[] Block(int columns, int rows)
        {
            Vector2Int[] cells = new Vector2Int[columns * rows];
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++) cells[y * columns + x] = new Vector2Int(x, y);
            }
            return cells;
        }

        /// <summary>The shape for these cells; `cell` is one cell's world size, `chamfer` how much each outer corner is cut.</summary>
        public static BrickShape Get(Vector2Int[] cells, Vector2 cell, float chamfer, float gap = DefaultGap)
        {
            StringBuilder key = new StringBuilder();
            foreach (Vector2Int c in cells) key.Append(c.x).Append(',').Append(c.y).Append(';');
            key.Append(cell.x.ToString("F3")).Append('x').Append(cell.y.ToString("F3")).Append('c').Append(chamfer.ToString("F3")).Append('g').Append(gap.ToString("F3"));

            string id = key.ToString();
            if (Cache.TryGetValue(id, out BrickShape shape) && shape.Fill != null) return shape;

            shape = new BrickShape();
            shape.Build(cells, cell, chamfer, gap);
            Cache[id] = shape;
            return shape;
        }

        private void Build(Vector2Int[] cells, Vector2 cell, float chamfer, float gap)
        {
            Cells = cells;
            int maxX = 0, maxY = 0;
            foreach (Vector2Int c in cells)
            {
                maxX = Mathf.Max(maxX, c.x);
                maxY = Mathf.Max(maxY, c.y);
            }
            Columns = maxX + 1;
            Rows = maxY + 1;
            Size = new Vector2(Columns * cell.x, Rows * cell.y);
            Vector2 half = Size * 0.5f;

            CellRects = new Rect[cells.Length];
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < cells.Length; i++)
            {
                Vector2 min = new Vector2(cells[i].x * cell.x, cells[i].y * cell.y) - half;
                CellRects[i] = new Rect(min, cell);
                sum += min + cell * 0.5f;
            }
            TextAt = sum / cells.Length;

            List<Vector2> outline = ToWorld(Outline(cells), cell, half);
            Face = Offset(Cut(outline, Mathf.Min(chamfer, 0.45f * Mathf.Min(cell.x, cell.y))), gap);
            Vector2[] inner = Offset(Face, Border);

            // The number goes in the middle of the piece; where that is too near the edge (the notch of an L) it
            // goes to the middle of the nearest cell instead.
            Nearest(TextAt, out Vector2 edge, out _);
            if ((TextAt - edge).magnitude < 0.3f * Mathf.Min(cell.x, cell.y))
            {
                Vector2 best = TextAt;
                float bestDistance = float.MaxValue;
                foreach (Rect rect in CellRects)
                {
                    float d = (rect.center - TextAt).sqrMagnitude;
                    if (d < bestDistance) { bestDistance = d; best = rect.center; }
                }
                TextAt = best;
            }

            MakeMeshes(Face, inner);
        }

        // The corner points of the cells' outline in grid units, counter-clockwise, collinear points removed.
        private static List<Vector2Int> Outline(Vector2Int[] cells)
        {
            HashSet<Vector2Int> has = new HashSet<Vector2Int>(cells);
            Dictionary<Vector2Int, Vector2Int> next = new Dictionary<Vector2Int, Vector2Int>();
            foreach (Vector2Int c in cells)
            {
                if (!has.Contains(c + Vector2Int.down)) next[c] = c + Vector2Int.right;
                if (!has.Contains(c + Vector2Int.right)) next[c + Vector2Int.right] = c + Vector2Int.one;
                if (!has.Contains(c + Vector2Int.up)) next[c + Vector2Int.one] = c + Vector2Int.up;
                if (!has.Contains(c + Vector2Int.left)) next[c + Vector2Int.up] = c;
            }

            Vector2Int start = default;
            foreach (KeyValuePair<Vector2Int, Vector2Int> pair in next) { start = pair.Key; break; }

            List<Vector2Int> loop = new List<Vector2Int>();
            Vector2Int at = start;
            do
            {
                loop.Add(at);
                at = next[at];
            }
            while (at != start && loop.Count <= next.Count);

            List<Vector2Int> corners = new List<Vector2Int>();
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2Int previous = loop[(i + loop.Count - 1) % loop.Count];
                Vector2Int following = loop[(i + 1) % loop.Count];
                if (loop[i] - previous != following - loop[i]) corners.Add(loop[i]);
            }
            return corners;
        }

        private static List<Vector2> ToWorld(List<Vector2Int> grid, Vector2 cell, Vector2 half)
        {
            List<Vector2> points = new List<Vector2>(grid.Count);
            foreach (Vector2Int p in grid) points.Add(new Vector2(p.x * cell.x, p.y * cell.y) - half);
            return points;
        }

        // Cuts every convex corner by `amount` along both its edges; concave corners stay.
        private static List<Vector2> Cut(List<Vector2> points, float amount)
        {
            if (amount <= 0.0001f) return points;

            List<Vector2> cut = new List<Vector2>();
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 previous = points[(i + points.Count - 1) % points.Count];
                Vector2 following = points[(i + 1) % points.Count];
                Vector2 into = (points[i] - previous).normalized;
                Vector2 outof = (following - points[i]).normalized;

                bool convex = into.x * outof.y - into.y * outof.x > 0f;
                if (convex)
                {
                    cut.Add(points[i] - into * amount);
                    cut.Add(points[i] + outof * amount);
                }
                else
                {
                    cut.Add(points[i]);
                }
            }
            return cut;
        }

        // Moves every edge of a counter-clockwise outline inwards by `distance`.
        private static Vector2[] Offset(IList<Vector2> points, float distance)
        {
            Vector2[] moved = new Vector2[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 previous = points[(i + points.Count - 1) % points.Count];
                Vector2 following = points[(i + 1) % points.Count];
                Vector2 e1 = (points[i] - previous).normalized;
                Vector2 e2 = (following - points[i]).normalized;
                Vector2 n1 = new Vector2(e1.y, -e1.x);
                Vector2 n2 = new Vector2(e2.y, -e2.x);
                moved[i] = points[i] - (n1 + n2) * (distance / (1f + Vector2.Dot(n1, n2)));
            }
            return moved;
        }

        // ---- Meshes ----

        private void MakeMeshes(Vector2[] outer, Vector2[] inner)
        {
            Fill = new Mesh { name = "BrickFill" };
            Fill.vertices = ToVertices(outer);
            Fill.triangles = Triangulate(outer);
            // One texture repeat per world unit, for the scrolling status layer.
            Vector2[] uv = new Vector2[outer.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = outer[i];
            Fill.uv = uv;
            Fill.RecalculateBounds();

            // The border: a band between the outline and the same outline pulled in.
            int n = outer.Length;
            Vector3[] ring = new Vector3[n * 2];
            int[] ringTriangles = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                ring[i] = outer[i];
                ring[n + i] = inner[i];
                int o = i * 6;
                ringTriangles[o] = i;
                ringTriangles[o + 1] = n + j;
                ringTriangles[o + 2] = j;
                ringTriangles[o + 3] = i;
                ringTriangles[o + 4] = n + i;
                ringTriangles[o + 5] = n + j;
            }
            Rim = new Mesh { name = "BrickRim" };
            Rim.vertices = ring;
            Rim.triangles = ringTriangles;
            Rim.RecalculateBounds();
        }

        private static Vector3[] ToVertices(Vector2[] points)
        {
            Vector3[] vertices = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++) vertices[i] = points[i];
            return vertices;
        }

        // Ear clipping of a simple counter-clockwise outline; the triangles come out clockwise.
        private static int[] Triangulate(Vector2[] p)
        {
            List<int> left = new List<int>();
            for (int i = 0; i < p.Length; i++) left.Add(i);
            List<int> triangles = new List<int>();

            int guard = p.Length * p.Length;
            while (left.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int i = 0; i < left.Count; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Cross(p[a], p[b], p[c]) <= 0f) continue;

                    bool empty = true;
                    for (int k = 0; k < left.Count && empty; k++)
                    {
                        int v = left[k];
                        if (v == a || v == b || v == c) continue;
                        if (InTriangle(p[v], p[a], p[b], p[c])) empty = false;
                    }
                    if (!empty) continue;

                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    left.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (left.Count == 3)
            {
                triangles.Add(left[0]);
                triangles.Add(left[2]);
                triangles.Add(left[1]);
            }
            return triangles.ToArray();
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);

        private static bool InTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
        {
            return Cross(a, b, point) >= -0.00001f && Cross(b, c, point) >= -0.00001f && Cross(c, a, point) >= -0.00001f;
        }

        // ---- Collision ----

        /// <summary>The point on the outline nearest to `point` (relative to the box centre), the outline's outward
        /// direction there, and whether `point` is inside the shape.</summary>
        public bool Nearest(Vector2 point, out Vector2 closest, out Vector2 normal)
        {
            float best = float.MaxValue;
            closest = point;
            normal = Vector2.up;
            Vector2 edgeNormal = Vector2.up;

            for (int i = 0; i < Face.Length; i++)
            {
                Vector2 a = Face[i];
                Vector2 b = Face[(i + 1) % Face.Length];
                Vector2 edge = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
                Vector2 q = a + edge * t;
                float d = (point - q).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    closest = q;
                    edgeNormal = new Vector2(edge.y, -edge.x).normalized;
                }
            }

            bool inside = Contains(point);
            if (!inside && best > 0.000001f) normal = (point - closest).normalized;
            else normal = edgeNormal;
            return inside;
        }

        public bool Contains(Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = Face.Length - 1; i < Face.Length; j = i++)
            {
                Vector2 a = Face[i], b = Face[j];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        /// <summary>Distance from `point` to the shape (0 inside).</summary>
        public float DistanceTo(Vector2 point)
        {
            if (Contains(point)) return 0f;
            Nearest(point, out Vector2 closest, out _);
            return (point - closest).magnitude;
        }
    }
}
