using UnityEngine;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>A thin progress bar (ReEnd style). Set it with a 0..1 ratio; the fill glides to it.</summary>
    public class SlimBar : MonoBehaviour
    {
        public Image FillImage;
        public Color Fill = new Color(0.18f, 0.84f, 0.45f);
        [Tooltip("Health style: turns orange at 30% and red at 15%.")]
        public bool WarnWhenLow;
        public Color Low = new Color(1f, 0.65f, 0.01f);
        public Color Critical = new Color(1f, 0.28f, 0.34f);

        private float _target;
        private float _shown = -1f;

        public void Set(float ratio)
        {
            _target = Mathf.Clamp01(ratio);
            if (_shown < 0f) Show(_target);
        }

        private void Update()
        {
            if (_shown < 0f || Mathf.Approximately(_shown, _target)) return;

            float next = Mathf.Lerp(_shown, _target, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            Show(Mathf.Abs(next - _target) < 0.002f ? _target : next);
        }

        private void Show(float ratio)
        {
            _shown = ratio;
            RectTransform rect = FillImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(ratio, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            FillImage.color = !WarnWhenLow ? Fill : _target <= 0.15f ? Critical : _target <= 0.3f ? Low : Fill;
        }
    }
}
