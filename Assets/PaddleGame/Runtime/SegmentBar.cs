using UnityEngine;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>A bar made of separate blocks (ReEnd style). Set it with a 0..1 ratio.</summary>
    public class SegmentBar : MonoBehaviour
    {
        public Image[] Segments;
        public Color Fill = new Color(0.18f, 0.84f, 0.45f);
        public Color Empty = new Color(0.1f, 0.1f, 0.1f);
        [Tooltip("Health style: turns orange at 30% and red at 15%.")]
        public bool WarnWhenLow;
        public Color Low = new Color(1f, 0.65f, 0.01f);
        public Color Critical = new Color(1f, 0.28f, 0.34f);

        private int _filled = -1;
        private Color _color;

        public void Set(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            int count = Segments.Length;
            // Any health at all shows at least one block.
            int filled = ratio <= 0f ? 0 : Mathf.Clamp(Mathf.RoundToInt(ratio * count), 1, count);
            Color color = !WarnWhenLow ? Fill : ratio <= 0.15f ? Critical : ratio <= 0.3f ? Low : Fill;
            if (filled == _filled && color == _color) return;

            _filled = filled;
            _color = color;
            for (int i = 0; i < count; i++) Segments[i].color = i < filled ? color : Empty;
        }
    }
}
