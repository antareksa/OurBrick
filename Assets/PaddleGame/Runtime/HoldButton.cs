using UnityEngine;
using UnityEngine.EventSystems;

namespace PaddleGame
{
    /// <summary>A button that counts as held while a finger or the mouse is down on it (the on-screen left / right arrows).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Pressed { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => Pressed = true;
        public void OnPointerUp(PointerEventData eventData) => Pressed = false;
        public void OnPointerExit(PointerEventData eventData) => Pressed = false;
        private void OnDisable() => Pressed = false;

        /// <summary>Lets go, for when a screen covers the button while it is held.</summary>
        public void Release() => Pressed = false;
    }
}
