using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    [ExecuteAlways]
    public sealed class HomeMenuLayout : MonoBehaviour
    {
        public RectTransform safeArea;
        public RectTransform design;
        public Image ground;
        public Vector2 referenceSize = new(1672, 941);

        private Rect previousSafeArea;
        private Vector2 previousAvailableSize;
        private Vector2Int previousScreenSize;

        private void OnEnable()
        {
            previousAvailableSize = Vector2.zero;
            previousScreenSize = Vector2Int.zero;
        }

        private void LateUpdate()
        {
            if (safeArea == null || design == null || Screen.width == 0 || Screen.height == 0)
                return;

            Rect screenSafeArea = Screen.safeArea;
            Vector2Int screenSize = new(Screen.width, Screen.height);
            if (screenSafeArea.width <= 0 || screenSafeArea.height <= 0)
                screenSafeArea = new Rect(0, 0, Screen.width, Screen.height);

            if (previousSafeArea != screenSafeArea || previousScreenSize != screenSize)
            {
                safeArea.anchorMin = new Vector2(screenSafeArea.xMin / Screen.width, screenSafeArea.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(screenSafeArea.xMax / Screen.width, screenSafeArea.yMax / Screen.height);
                safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
                safeArea.ForceUpdateRectTransforms();
                previousSafeArea = screenSafeArea;
                previousScreenSize = screenSize;
            }

            Vector2 available = safeArea.rect.size;
            if (available == previousAvailableSize || available.x <= 0 || available.y <= 0)
                return;

            float scale = Mathf.Min(available.x / referenceSize.x, available.y / referenceSize.y);
            design.localScale = Vector3.one * scale;
            if (ground != null)
            {
                // Keep the grass aligned with the artwork and extend the soil to the physical screen edge.
                RectTransform canvasRect = (RectTransform)transform;
                Vector3 grassTop = canvasRect.InverseTransformPoint(
                    design.TransformPoint(new Vector3(-referenceSize.x * 0.5f, referenceSize.y * 0.5f - 892)));
                ground.rectTransform.sizeDelta = new Vector2(0, Mathf.Max(0, grassTop.y - canvasRect.rect.yMin));
                ground.pixelsPerUnitMultiplier = 1 / scale;
            }
            previousAvailableSize = available;
        }
    }
}
