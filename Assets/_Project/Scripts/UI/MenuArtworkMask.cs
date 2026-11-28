using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    [RequireComponent(typeof(Image))]
    public sealed class MenuArtworkMask : BaseMeshEffect
    {
        [SerializeField] private Rect[] regions;
        [SerializeField] private bool normalizedRegions;

        public void SetRegions(Rect[] visibleRegions, bool normalized = false)
        {
            regions = visibleRegions;
            normalizedRegions = normalized;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || regions == null || regions.Length == 0)
                return;

            Image image = (Image)graphic;
            if (image.sprite == null)
                return;

            Rect bounds = image.GetPixelAdjustedRect();
            Vector2 sourceSize = normalizedRegions ? Vector2.one : image.sprite.rect.size;
            Vector4 uv = DataUtility.GetOuterUV(image.sprite);
            vertices.Clear();
            foreach (Rect region in regions)
            {
                float left = region.xMin / sourceSize.x;
                float right = region.xMax / sourceSize.x;
                float top = region.yMin / sourceSize.y;
                float bottom = region.yMax / sourceSize.y;
                int start = vertices.currentVertCount;
                vertices.AddVert(new Vector3(bounds.xMin + bounds.width * left, bounds.yMax - bounds.height * bottom),
                    image.color, new Vector2(Mathf.Lerp(uv.x, uv.z, left), Mathf.Lerp(uv.w, uv.y, bottom)));
                vertices.AddVert(new Vector3(bounds.xMin + bounds.width * left, bounds.yMax - bounds.height * top),
                    image.color, new Vector2(Mathf.Lerp(uv.x, uv.z, left), Mathf.Lerp(uv.w, uv.y, top)));
                vertices.AddVert(new Vector3(bounds.xMin + bounds.width * right, bounds.yMax - bounds.height * top),
                    image.color, new Vector2(Mathf.Lerp(uv.x, uv.z, right), Mathf.Lerp(uv.w, uv.y, top)));
                vertices.AddVert(new Vector3(bounds.xMin + bounds.width * right, bounds.yMax - bounds.height * bottom),
                    image.color, new Vector2(Mathf.Lerp(uv.x, uv.z, right), Mathf.Lerp(uv.w, uv.y, bottom)));
                vertices.AddTriangle(start, start + 1, start + 2);
                vertices.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}
