using UnityEngine;

namespace PaddleGame
{
    /// <summary>
    /// The library's entrance animation (fadeInUp / scaleIn): each time the object is enabled it
    /// fades in, rises a little and settles, after an optional delay (use it for staggered rows).
    /// Ease is the library's smooth curve, cubic-bezier(0.4, 0, 0, 1), close to an ease-out cubic.
    /// Runs on unscaled time. Moves the rect by an offset on top of wherever the owner puts it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UiReveal : MonoBehaviour
    {
        public float Delay;
        public float Duration = 0.3f;
        [Tooltip("Where it starts, relative to where it ends (canvas units).")]
        public Vector2 Offset = new Vector2(0f, -28f);
        public float FromScale = 1f;

        private CanvasGroup _group;
        private RectTransform _rect;
        private float _time;
        private Vector2 _applied;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable() => Restart();

        private void OnDisable()
        {
            if (_rect != null) _rect.anchoredPosition -= _applied;
            _applied = Vector2.zero;
        }

        /// <summary>Plays from the start. Call after moving the rect, so the offset is added to the new place.</summary>
        public void Restart()
        {
            _time = 0f;
            _applied = Vector2.zero;
            Apply(0f);
        }

        private void LateUpdate()
        {
            _time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((_time - Delay) / Duration);
            Apply(1f - Mathf.Pow(1f - k, 3f));
        }

        private void Apply(float eased)
        {
            if (_group == null) return;

            _group.alpha = eased;
            Vector2 offset = Offset * (1f - eased);
            _rect.anchoredPosition += offset - _applied;
            _applied = offset;
            _rect.localScale = Vector3.one * Mathf.Lerp(FromScale, 1f, eased);
        }
    }
}
