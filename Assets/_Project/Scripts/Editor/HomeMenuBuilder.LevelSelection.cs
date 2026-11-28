using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.UI;
using PixelAdventure.Audio;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        private const string ReplayReferencePath = ArtPath + "/ChapterReplayReference.png";
        private static Dictionary<string, Sprite> replayArt;

        [MenuItem("Tools/Jumpberry/Update Chapter Replay UI")]
        public static void UpgradeChapterReplayUi()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HomeMenuPrefabPath);
            try
            {
                HomeMenuController controller = root.GetComponent<HomeMenuController>();
                if (controller.chapterMap.stages.All(stage => stage.button != null))
                {
                    ChapterMapView existing = controller.chapterMap;
                    if (existing.marker.transform.parent != existing.transform)
                    {
                        existing.marker.transform.SetParent(existing.transform, true);
                        existing.marker.rectTransform.anchorMin = existing.marker.rectTransform.anchorMax = new Vector2(0, 1);
                        PrefabUtility.SaveAsPrefabAsset(root, HomeMenuPrefabPath);
                    }
                    if (existing.title.transform.parent.GetComponent<Image>().sprite.name != "TitleFill"
                        || existing.title.transform.parent.GetComponent<Image>().sprite.rect.height < 85
                        || existing.title.transform.parent.parent.GetComponent<MenuArtworkMask>() == null
                        || existing.markerPlacement == null)
                    {
                        LoadReplayArtwork();
                        PolishChapterReplayUi(existing);
                        PrefabUtility.SaveAsPrefabAsset(root, HomeMenuPrefabPath);
                    }
                    return;
                }
                font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                audio = root.GetComponentInChildren<AudioManager>(true) != null
                    ? root.GetComponentInChildren<AudioManager>(true).EffectsSource : root.GetComponentInChildren<AudioSource>(true);
                down = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonPress.wav");
                up = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonRelease.wav");
                denied = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonLocked.wav");
                var untouched = root.GetComponentsInChildren<Component>(true)
                    .Where(item => item != null && !item.transform.IsChildOf(controller.chapterMap.transform))
                    .ToDictionary(item => item, item => EditorJsonUtility.ToJson(item));
                ConfigureChapterReplayUi(controller.chapterMap, controller);
                foreach (var item in untouched)
                    if (EditorJsonUtility.ToJson(item.Key) != item.Value)
                        throw new InvalidOperationException("An object outside Chapter Map changed: " + item.Key.name);
                PrefabUtility.SaveAsPrefabAsset(root, HomeMenuPrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void ConfigureChapterReplayUi(ChapterMapView view, HomeMenuController controller)
        {
            LoadReplayArtwork();
            Transform page = view.transform;
            view.currentStage = replayArt["Unlocked"];
            view.currentNumberBackground = replayArt["UnlockedFill"];
            view.title.transform.parent.gameObject.SetActive(true);
            RectTransform titleFill = (RectTransform)view.title.transform.parent;
            SetRect(titleFill, new Rect(70, 26, 500, 84));
            SetRect(view.title.rectTransform, new Rect(0, 0, 500, 84));
            view.title.fontSize = 64;
            SetRect((RectTransform)page.Find("Progress Plaque"), new Rect(586, 172, 500, 76));
            view.progress.fontSize = 34;
            Stretch(view.progress.rectTransform);
            view.progress.rectTransform.offsetMin = new Vector2(28, 8);
            view.progress.rectTransform.offsetMax = new Vector2(-28, -8);
            RectTransform progressFill = page.Find("Progress Plaque/Progress Background").GetComponent<RectTransform>();
            Stretch(progressFill);
            progressFill.offsetMin = new Vector2(30, 11);
            progressFill.offsetMax = new Vector2(-30, -11);

            RectTransform row = Rect("Level Tiles", page, new Rect(80, 382, 1512, 185));
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 78;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            for (int index = 0; index < view.stages.Length; index++)
            {
                ChapterMapView.Stage stage = view.stages[index];
                RectTransform root = Rect("Stage " + (index + 1), row, new Rect(0, 0, 172, 185));
                LayoutElement dimensions = root.gameObject.AddComponent<LayoutElement>();
                dimensions.minWidth = 140;
                dimensions.preferredWidth = 172;
                stage.artwork.transform.SetParent(root, false);
                stage.artwork.name = "Artwork";
                Stretch(stage.artwork.rectTransform);
                stage.artwork.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                stage.artwork.raycastTarget = true;
                stage.button = root.gameObject.AddComponent<Button>();
                stage.button.targetGraphic = stage.artwork;
                stage.button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                root.gameObject.AddComponent<MenuButtonFeedback>().Configure(stage.artwork.rectTransform, audio, down, up, denied);
                UnityEventTools.AddIntPersistentListener(stage.button.onClick, view.SelectLevel, index);
                CenterAtTop(stage.numberBackground.rectTransform, new Vector2(116, 74), new Vector2(0, -22));
                CenterAtTop(stage.number.rectTransform, new Vector2(132, 81), new Vector2(0, -15));
                stage.selectionFrame = Image("Selected Gold Frame", stage.artwork.transform, default, replayArt["Selection"]);
                Stretch(stage.selectionFrame.rectTransform);
                stage.selectionFrame.rectTransform.offsetMin = new Vector2(-9, -14);
                stage.selectionFrame.rectTransform.offsetMax = new Vector2(9, 8);
                SetReplayShape(stage.selectionFrame, true);
                Image next = Image("Next Level Badge", root, new Rect(0, -70, 178, 64), replayArt["Next"]);
                CenterAtTop(next.rectTransform, new Vector2(178, 64), new Vector2(0, 70));
                SetArtworkRegions(next, ReplayReferencePath, new[] { 0, 178 });
                Image("Next Label Background", next.transform, new Rect(16, 14, 146, 30), replayArt["NextFill"]);
                Text("Next Label", next.transform, new Rect(12, 9, 154, 38), "TIẾP THEO", 25, Ink);
                stage.nextBadge = next.gameObject;
                stage.characterAnchor = Rect("Character Anchor", root, default);
                stage.characterAnchor.anchorMin = stage.characterAnchor.anchorMax = new Vector2(0.5f, 1);
                stage.characterAnchor.pivot = new Vector2(0.5f, 0);
                stage.characterAnchor.anchoredPosition = Vector2.zero;
                if (index < view.connectors.Length)
                {
                    RectTransform connector = view.connectors[index].rectTransform;
                    connector.SetParent(root, false);
                    connector.SetAsFirstSibling();
                    connector.anchorMin = connector.anchorMax = new Vector2(1, 0.5f);
                    connector.pivot = new Vector2(0, 0.5f);
                    connector.anchoredPosition = Vector2.zero;
                    connector.sizeDelta = new Vector2(layout.spacing, 13);
                }
            }
            view.marker.rectTransform.SetParent(page, false);
            view.marker.rectTransform.anchorMin = view.marker.rectTransform.anchorMax = new Vector2(0, 1);
            view.marker.rectTransform.pivot = new Vector2(0.5f, 0);
            view.marker.rectTransform.anchoredPosition = Vector2.zero;
            view.marker.rectTransform.sizeDelta = new Vector2(146, 146);

            Image status = Image("Selected Level Status", page, new Rect(385, 663, 520, 67), replayArt["Status"]);
            SetArtworkRegions(status, ReplayReferencePath, new[] { 0, 469 });
            Image("Status Background", status.transform, new Rect(22, 12, 476, 42), replayArt["StatusFill"]);
            view.selectedStatus = Text("Status Label", status.transform, new Rect(14, 7, 492, 50), "", 31, Ink);
            view.selectedStatus.resizeTextForBestFit = true;
            view.selectedStatus.resizeTextMinSize = 24;
            view.selectedStatus.resizeTextMaxSize = 31;
            view.playButton.name = "Play Selected Level";
            SetRect((RectTransform)view.playButton.transform, new Rect(300, 743, 690, 115));
            RectTransform playArt = (RectTransform)view.playButton.transform.Find("Artwork");
            Stretch(playArt);
            playArt.pivot = new Vector2(0.5f, 0.5f);
            RectTransform fill = playArt.Find("Play Label Background").GetComponent<RectTransform>();
            Stretch(fill);
            fill.offsetMin = new Vector2(34, 18);
            fill.offsetMax = new Vector2(-34, -18);
            RectTransform content = Rect("Play Content", playArt, default);
            Stretch(content);
            content.offsetMin = new Vector2(28, 15);
            content.offsetMax = new Vector2(-28, -15);
            HorizontalLayoutGroup contentLayout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            contentLayout.spacing = 14;
            contentLayout.childAlignment = TextAnchor.MiddleCenter;
            contentLayout.childControlWidth = contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = contentLayout.childForceExpandHeight = false;
            Image icon = Image("Replay Icon", content, new Rect(0, 0, 70, 70), replayArt["Replay"]);
            SetReplayShape(icon, false);
            LayoutElement iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = iconSize.preferredWidth = 70;
            iconSize.minHeight = iconSize.preferredHeight = 70;
            view.replayIcon = icon.gameObject;
            view.playLabel.transform.SetParent(content, false);
            LayoutElement labelSize = view.playLabel.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = 100;
            labelSize.flexibleWidth = 1;
            labelSize.preferredWidth = 550;
            labelSize.preferredHeight = 80;
            view.playLabel.resizeTextMinSize = 32;
            view.playLabel.resizeTextMaxSize = 49;
            while (view.playButton.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(view.playButton.onClick, 0);
            UnityEventTools.AddPersistentListener(view.playButton.onClick, controller.PlaySelectedLevel);
            SetRect((RectTransform)page.Find("Chapter Reward"), new Rect(1050, 700, 561, 153));
            bool[] available = PreviewAvailableLevels(controller.chapters[0].levelScenes);
            view.Show(0, 2, controller.chapters[0].levelScenes.Length, available, controller.characters[0], controller.characters[1]);
            view.SelectLevel(1);
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            PolishChapterReplayUi(view);
            view.gameObject.SetActive(false);
        }

        private static void LoadReplayArtwork()
        {
            if (replayArt == null)
                replayArt = SliceArtwork(ReplayReferencePath, new (string, Rect)[]
                {
                    ("Selection", new Rect(426, 325, 171, 190)),
                    ("Unlocked", new Rect(654, 330, 155, 157)),
                    ("UnlockedFill", new Rect(784, 360, 10, 45)),
                    ("Status", new Rect(374, 581, 469, 60)),
                    ("StatusFill", new Rect(394, 600, 16, 24)),
                    ("Next", new Rect(647, 264, 178, 64)),
                    ("NextFill", new Rect(660, 277, 6, 28)),
                    ("Replay", new Rect(364, 674, 79, 72)),
                    ("HeaderFill", new Rect(588, 60, 24, 44))
                });
        }

        private static void PolishChapterReplayUi(ChapterMapView view)
        {
            view.markerPlacement = view.marker.GetComponent<ChapterMapMarker>();
            if (view.markerPlacement == null)
                view.markerPlacement = view.marker.gameObject.AddComponent<ChapterMapMarker>();
            string titlePath = ArtPath + "/ChapterMapReference.png";
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(AssetImporter.GetAtPath(titlePath));
            provider.InitSpriteEditorDataProvider();
            SpriteRect[] rects = provider.GetSpriteRects();
            rects.Single(item => item.name == "TitleFill").rect = new Rect(576, 941 - 80 - 90, 18, 90);
            provider.SetSpriteRects(rects);
            provider.Apply();
            AssetImporter.GetAtPath(titlePath).SaveAndReimport();
            Image titleFill = view.title.transform.parent.GetComponent<Image>();
            titleFill.sprite = AssetDatabase.LoadAllAssetsAtPath(titlePath).OfType<Sprite>().Single(sprite => sprite.name == "TitleFill");
            Image titleBoard = view.transform.Find("Chapter Title Board").GetComponent<Image>();
            SetRect(titleBoard.rectTransform, new Rect(518, 27, 638, 130));
            SetArtworkRegions(titleBoard, titlePath, new[] { 0, (int)titleBoard.sprite.rect.width });
            SetRect((RectTransform)view.transform.Find("Progress Plaque"), new Rect(586, 178, 500, 70));
            foreach (var stage in view.stages)
            {
                ColorBlock colors = stage.button.colors;
                colors.disabledColor = Color.white;
                stage.button.colors = colors;
                SetArtworkRegions(stage.artwork, AssetDatabase.GetAssetPath(stage.artwork.sprite), new[] { 0, (int)stage.artwork.sprite.rect.width });
                MenuArtworkMask mask = stage.artwork.GetComponent<MenuArtworkMask>();
                SerializedProperty entries = new SerializedObject(mask).FindProperty("regions");
                var normalized = new Rect[entries.arraySize];
                Vector2 size = stage.artwork.sprite.rect.size;
                for (int index = 0; index < normalized.Length; index++)
                {
                    Rect region = entries.GetArrayElementAtIndex(index).rectValue;
                    normalized[index] = new Rect(region.x / size.x, region.y / size.y, region.width / size.x, region.height / size.y);
                }
                mask.SetRegions(normalized, true);
                SetReplayShape(stage.selectionFrame, true);
            }
            Image buttonArt = view.playButton.transform.Find("Artwork").GetComponent<Image>();
            SetArtworkRegions(buttonArt, AssetDatabase.GetAssetPath(buttonArt.sprite), new[] { 0, (int)buttonArt.sprite.rect.width });
            HomeMenuController menu = view.GetComponentInParent<HomeMenuController>(true);
            view.Show(0, 2, menu.chapters[0].levelScenes.Length, PreviewAvailableLevels(menu.chapters[0].levelScenes), menu.characters[0], menu.characters[1]);
            view.SelectLevel(1);
            view.gameObject.SetActive(false);
        }

        internal static bool[] PreviewAvailableLevels(string[] levels) => levels.Select(name =>
            !string.IsNullOrEmpty(name) && EditorBuildSettings.scenes.Any(scene => scene.enabled
                && Path.GetFileNameWithoutExtension(scene.path) == name)).ToArray();

        private static void SetRect(RectTransform rect, Rect bounds)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
        }

        private static void CenterAtTop(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetReplayShape(Image image, bool border)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                texture.LoadImage(File.ReadAllBytes(ReplayReferencePath));
                Color32[] pixels = texture.GetPixels32();
                Rect source = image.sprite.rect;
                int width = (int)source.width, height = (int)source.height;
                var regions = new List<Rect>();
                for (int y = 0; y < height; y++)
                {
                    int start = -1;
                    for (int x = 0; x <= width; x++)
                    {
                        bool visible = false;
                        if (x < width)
                        {
                            Color32 pixel = pixels[((int)source.yMax - y - 1) * texture.width + (int)source.x + x];
                            visible = border
                                ? y < 16 || (y < 169 && (x < 17 || x >= width - 17 || y >= 153))
                                    || (y >= 169 && Mathf.Abs(x - 85) <= 24f * (190 - y) / 21f)
                                : pixel.r > 225 && pixel.g > 225 && pixel.b > 200;
                        }
                        if (visible && start < 0) start = x;
                        if (!visible && start >= 0)
                        {
                            regions.Add(new Rect(start, y, x - start, 1));
                            start = -1;
                        }
                    }
                }
                MenuArtworkMask mask = image.GetComponent<MenuArtworkMask>();
                if (mask == null) mask = image.gameObject.AddComponent<MenuArtworkMask>();
                mask.SetRegions(regions.ToArray());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
