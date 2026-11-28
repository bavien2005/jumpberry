using UnityEngine;

namespace PixelAdventure.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class ChapterMapMarker : MonoBehaviour
    {
        public RectTransform anchor;
        public Vector2 offset;

        public void Align()
        {
            if (anchor == null)
                return;
            Vector3 destination = anchor.TransformPoint(offset);
            if ((transform.position - destination).sqrMagnitude > 0.000001f)
                transform.position = destination;
        }

        private void LateUpdate() => Align();
    }
}
