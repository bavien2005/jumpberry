using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        internal static void ConfigureFullScreenBackground(HomeMenuController controller)
        {
            HomeMenuLayout layout = controller.GetComponentInChildren<HomeMenuLayout>(true);
            Image surround = layout.transform.Find("Screen Background").GetComponent<Image>();
            surround.color = Color.white;

            SetArtworkRegions(controller.backgroundArtwork, ReferencePath, new[] { 0, 665, 1672 });
            Image landscape = controller.chapterMap.transform.Find("Chapter Landscape").GetComponent<Image>();
            SetArtworkRegions(landscape, ChapterMapBackplatePath, new[] { 0, 1672 });
            Image title = controller.chapterMap.transform.Find("Chapter Title Board").GetComponent<Image>();
            SetArtworkRegions(title, ArtPath + "/ChapterMapReference.png", new[] { 0, 638 });
            Image back = controller.chapterMap.backButton.transform.Find("Artwork").GetComponent<Image>();
            SetArtworkRegions(back, ArtPath + "/ChapterMapReference.png", new[] { 0, 124 });

            Transform existingGround = layout.transform.Find("Full Width Ground");
            Image ground = existingGround != null ? existingGround.GetComponent<Image>()
                : Image("Full Width Ground", layout.transform, default, null);
            ground.sprite = AssetDatabase.LoadAllAssetsAtPath(BackplatePath).OfType<Sprite>()
                .Single(sprite => sprite.name == "Ground");
            ground.type = UnityEngine.UI.Image.Type.Sliced;
            ground.raycastTarget = false;
            ground.transform.SetSiblingIndex(surround.transform.GetSiblingIndex() + 1);
            RectTransform groundRect = ground.rectTransform;
            groundRect.anchorMin = Vector2.zero;
            groundRect.anchorMax = Vector2.right;
            groundRect.pivot = new Vector2(0.5f, 0);
            groundRect.anchoredPosition = Vector2.zero;
            layout.ground = ground;
        }

        private static void SetArtworkRegions(Image image, string path, int[] columns)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Require(texture.LoadImage(File.ReadAllBytes(path)), "Could not read menu artwork");
                Color32[] pixels = texture.GetPixels32();
                Rect source = image.sprite.rect;
                int sourceLeft = (int)source.x;
                int sourceTop = texture.height - (int)source.yMax;
                var regions = new List<Rect>();
                // Follow the dark outlines of each panel. The surrounding patterned field is rendered once by the canvas.
                for (int column = 0; column < columns.Length - 1; column++)
                {
                    for (int y = 0; y < Mathf.Min(880, source.height); y++)
                    {
                        int left = columns[column + 1];
                        int right = -1;
                        for (int x = columns[column]; x < columns[column + 1]; x++)
                        {
                            Color32 pixel = pixels[(texture.height - sourceTop - y - 1) * texture.width + sourceLeft + x];
                            if (pixel.r >= 135 || pixel.g >= 105 || pixel.b >= 125)
                                continue;
                            left = Mathf.Min(left, x);
                            right = x;
                        }
                        if (right < left)
                            continue;

                        // Include the anti-aliased outline while keeping the original panel shape.
                        left = Mathf.Max(columns[column], left - 1);
                        right = Mathf.Min(columns[column + 1] - 1, right + 1);
                        Rect row = new(left, y, right - left + 1, 1);
                        if (regions.Count > 0)
                        {
                            Rect previous = regions[regions.Count - 1];
                            if (previous.x == row.x && previous.width == row.width && previous.yMax == row.y)
                            {
                                previous.height++;
                                regions[regions.Count - 1] = previous;
                                continue;
                            }
                        }
                        regions.Add(row);
                    }
                }
                MenuArtworkMask mask = image.GetComponent<MenuArtworkMask>();
                if (mask == null)
                    mask = image.gameObject.AddComponent<MenuArtworkMask>();
                mask.SetRegions(regions.ToArray());
                EditorUtility.SetDirty(mask);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
