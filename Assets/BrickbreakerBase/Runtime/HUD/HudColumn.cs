using UnityEngine;
using UnityEngine.EventSystems;

namespace BrickbreakerBase
{
    /// <summary>
    /// Keeps the top HUD stack in a centred column as wide as the playfield. The camera is
    /// orthographic with a fixed height, so the field is always about AspectRatio x the screen
    /// height wide, whatever the window. The column spans the full height, so children laid out in
    /// fractions of it (HudBuilder) line up with the brick rows, and is narrower than the screen
    /// only when the screen is wider than that.
    /// Runs in edit mode too, so the prefab and the Game view show the same column as Play Mode.
    /// </summary>
    [ExecuteAlways]
    public class HudColumn : UIBehaviour
    {
        /// <summary>Column width / height: the playfield's width over its height.</summary>
        public float AspectRatio = 0.51f;

        /// <summary>
        /// Bottom of the column as a fraction of the screen height. The top HUD stack is laid out
        /// as fractions of the column and was designed for a first brick row 22% down; with the
        /// 8-row field (camera size 6.2, spawn row top edge at y = 4) that row is about 17.7%
        /// down, so the column starts here to keep the stack ending above it.
        /// </summary>
        public float BottomFraction = 0.195f;

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Apply();
        }

        private void Apply()
        {
            RectTransform rect = (RectTransform)transform;
            RectTransform parent = rect.parent as RectTransform;
            if (parent == null || parent.rect.width <= 0f || parent.rect.height <= 0f) return;

            float width = Mathf.Min(parent.rect.width, parent.rect.height * AspectRatio);
            float half = width / parent.rect.width * 0.5f;

            rect.anchorMin = new Vector2(0.5f - half, BottomFraction);
            rect.anchorMax = new Vector2(0.5f + half, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
