using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [ExecuteAlways]
    public sealed class GameplaySafeArea : MonoBehaviour
    {
        private Rect previous;
        private Vector2Int screenSize;

        private void LateUpdate()
        {
            if (Screen.width == 0 || Screen.height == 0)
                return;
            Rect area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0)
                area = new Rect(0, 0, Screen.width, Screen.height);
            Vector2Int size = new(Screen.width, Screen.height);
            if (previous == area && size == screenSize)
                return;
            RectTransform rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            previous = area;
            screenSize = size;
        }
    }
}
