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
        private Vector2 _base;

        /// <summary>Where the rect rests when the animation is over.</summary>
        public Vector2 Base => _base;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable() => Play(_rect.anchoredPosition);

        // Put the rect back where its owner placed it.
        private void OnDisable()
        {
            if (_rect != null) _rect.anchoredPosition = _base;
        }

        /// <summary>Plays from the start, ending at the given place. Call after the owner moves the rect.</summary>
        public void Play(Vector2 endPosition)
        {
            _base = endPosition;
            _time = 0f;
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
            _rect.anchoredPosition = _base + Offset * (1f - eased);
            _rect.localScale = Vector3.one * Mathf.Lerp(FromScale, 1f, eased);
        }
    }
}
