using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>Hover and press colours for a ReEnd style button: fill, outline ring and label.</summary>
    public class UiButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Image Fill;
        public Image Ring;
        public TMP_Text Label;
        public Color FillNormal, FillHover, FillPressed;
        public Color RingNormal, RingHover;
        public Color LabelNormal, LabelHover;

        private bool _hover;
        private bool _down;

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            _hover = _down = false;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hover = true; Apply(); }
        public void OnPointerExit(PointerEventData eventData) { _hover = false; Apply(); }
        public void OnPointerDown(PointerEventData eventData) { _down = true; Apply(); }
        public void OnPointerUp(PointerEventData eventData) { _down = false; Apply(); }

        private void Apply()
        {
            bool lit = _hover || _down;
            if (Fill != null) Fill.color = _down ? FillPressed : _hover ? FillHover : FillNormal;
            if (Ring != null) Ring.color = lit ? RingHover : RingNormal;
            if (Label != null) Label.color = lit ? LabelHover : LabelNormal;
        }
    }
}
