using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PixelAdventure.Gameplay
{
    public sealed class TouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private readonly HashSet<int> pointers = new();
        private bool pressed;
        public bool Held => pointers.Count > 0;

        public bool ConsumePress()
        {
            bool value = pressed;
            pressed = false;
            return value;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && pointers.Add(data.pointerId))
                pressed = true;
        }

        public void OnPointerUp(PointerEventData data) => pointers.Remove(data.pointerId);
        public void OnPointerExit(PointerEventData data) => pointers.Remove(data.pointerId);

        public void Clear()
        {
            pointers.Clear();
            pressed = false;
        }

        private void OnDisable() => Clear();
        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Clear();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                Clear();
        }
    }
}
