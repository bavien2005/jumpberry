using System;
using System.Linq;
using PixelAdventure.Audio;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        const string Chapter2Art = "Assets/_Project/Art/UI/Chapter2";
        [MenuItem("Tools/Jumpberry/Polish Chapter 2 UI")]
        public static void PolishChapter2Style()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Polish outside Play Mode.");
            LoadResultsResources();
            GameObject home = PrefabUtility.LoadPrefabContents(HomeMenuPrefabPath);
            try
            {
                ConfigureChapter2Card(home.GetComponent<HomeMenuController>());
                TrimMapBackButton(home.GetComponent<HomeMenuController>().chapterMap.backButton);
                PrefabUtility.SaveAsPrefabAsset(home, HomeMenuPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(home); }
            GameObject runner = PrefabUtility.LoadPrefabContents(RunnerUiPath);
            try
            {
                MatchRunnerSlideFrame(runner.GetComponentInChildren<GameplayHud>(true));
                PrefabUtility.SaveAsPrefabAsset(runner, RunnerUiPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(runner); }
            foreach (string path in new[] { ChapterRunPrefabPath, RunnerUiPath, UnlockPrefabPath })
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (Button button in root.GetComponentsInChildren<Button>(true)
                        .Where(b => b.transform.parent.name == "Result Actions" || b.name == "Return to Map"))
                        TrimButtonArtwork(button);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }
        static void TrimButtonArtwork(Button button)
        {
            Image visual = button.transform.Find("Artwork").GetComponent<Image>();
            if (visual.sprite == null) return;
            visual.type = UnityEngine.UI.Image.Type.Simple;
            if (visual.sprite == resultGreen && visual.transform.Find("Interior") != null)
            {
                Image face = visual.transform.Find("Interior").GetComponent<Image>();
                face.sprite = CleanGreenFill();
                face.rectTransform.offsetMin = new Vector2(32, 12);
                face.rectTransform.offsetMax = new Vector2(-32, -14);
            }
            SetArtworkRegions(visual, AssetDatabase.GetAssetPath(visual.sprite.texture), new[] { 0, (int)visual.sprite.rect.width });
            var hit = button.GetComponent<Image>();
            if (hit != null) { hit.sprite = null; hit.color = Color.clear; }
        }
        static Sprite CleanGreenFill()
        {
            string path = ResultsArtPath + "/Green Face Fill.asset";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            Sprite patch = UnityEngine.Sprite.Create(greenFill.texture,
                new Rect(greenFill.rect.x + 9, greenFill.rect.y + 9, 10, 36),
                Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            patch.name = "Green Face Fill";
            AssetDatabase.CreateAsset(patch, path);
            return patch;
        }
        static void TrimMapBackButton(Button button)
        {
            TrimButtonArtwork(button);
            // Exclude the parchment panel baked behind this arrow in the reference image.
            Image visual = button.transform.Find("Artwork").GetComponent<Image>();
            var mask = visual.GetComponent<MenuArtworkMask>();
            mask.SetRegions(new[] {
                new Rect(24, 3, 78, 3), new Rect(13, 6, 100, 4), new Rect(9, 10, 108, 7),
                new Rect(5, 17, 116, 90), new Rect(9, 107, 108, 9),
                new Rect(13, 116, 100, 5), new Rect(25, 121, 76, 3)
            });
        }
        static void MatchRunnerSlideFrame(GameplayHud hud)
        {
            if (hud.slide == null) return;
            Image reference = hud.jump.transform.Find("Artwork").GetComponent<Image>();
            Image visual = hud.slide.transform.Find("Artwork").GetComponent<Image>();
            hud.slide.GetComponent<RectTransform>().sizeDelta = hud.jump.GetComponent<RectTransform>().sizeDelta;
            Stretch(visual.rectTransform); visual.rectTransform.pivot = Vector2.one * .5f;
            visual.sprite = reference.sprite; visual.type = UnityEngine.UI.Image.Type.Simple; visual.color = reference.color;
            var outline = visual.GetComponent<UnityEngine.UI.Outline>(); if (outline != null) Object.DestroyImmediate(outline);
            CopyArtworkMask(reference, visual);
            Image interior = visual.transform.Find("Interior").GetComponent<Image>();
            interior.sprite = CleanGreenFill(); interior.color = Color.white;
            interior.rectTransform.anchorMin = Vector2.zero; interior.rectTransform.anchorMax = Vector2.one;
            interior.rectTransform.offsetMin = new Vector2(27, 25); interior.rectTransform.offsetMax = new Vector2(-27, -25);
            foreach (Image icon in visual.transform.Find("Sliding Person Icon").GetComponentsInChildren<Image>(true)) icon.color = Cream;
            Text label = hud.slide.GetComponentInChildren<Text>(true); label.color = Cream;
            var edge = label.GetComponent<UnityEngine.UI.Outline>() ?? label.gameObject.AddComponent<UnityEngine.UI.Outline>();
            edge.effectColor = new Color32(55, 83, 0, 220); edge.effectDistance = new Vector2(1, -1);
            var hit = hud.slide.GetComponent<Image>(); hit.sprite = null; hit.color = Color.clear;
        }
        static void CopyArtworkMask(Image source, Image target)
        {
            MenuArtworkMask from = source.GetComponent<MenuArtworkMask>();
            if (from == null) { SetArtworkRegions(source, AssetDatabase.GetAssetPath(source.sprite.texture), new[] { 0, (int)source.sprite.rect.width }); from = source.GetComponent<MenuArtworkMask>(); }
            var data = new SerializedObject(from); var entries = data.FindProperty("regions");
            Rect[] regions = Enumerable.Range(0, entries.arraySize).Select(i => entries.GetArrayElementAtIndex(i).rectValue).ToArray();
            var to = target.GetComponent<MenuArtworkMask>() ?? target.gameObject.AddComponent<MenuArtworkMask>();
            to.SetRegions(regions, data.FindProperty("normalizedRegions").boolValue);
        }
        static void ConfigureChapter2Card(HomeMenuController controller)
        {
            const string orchard = "Assets/_Project/Art/Environments/Orchard";
            Sprite sky = AssetDatabase.LoadAssetAtPath<Sprite>(orchard + "/Orchard Sky.png");
            if (sky == null || controller.chapters.Length < 2) return;
            Folder(Chapter2Art);
            HomeMenuController.Chapter chapter = controller.chapters[1];
            Transform page = controller.homePage.transform;
            Transform old = page.Find("Chapter 2 Orchard Preview");
            if (old == null)
            {
                RectTransform preview = Rect("Chapter 2 Orchard Preview", page, new Rect(1014, 258, 291, 436));
                preview.SetSiblingIndex(controller.backgroundArtwork.transform.GetSiblingIndex() + 1);
                preview.gameObject.AddComponent<RectMask2D>();
                Image("Orchard Sky", preview, new Rect(0, 0, 291, 436), CardSky(sky));
                var sprites = AssetDatabase.LoadAllAssetsAtPath(orchard + "/Orchard Props.png").OfType<Sprite>().ToDictionary(s => s.name);
                Image tree = Image("Orchard Tree", preview, new Rect(-46, 128, 260, 260), sprites["TreeA"]); tree.preserveAspect = true; tree.color = new Color(1, 1, 1, .68f);
                Image mill = Image("Windmill", preview, new Rect(173, 185, 120, 138), sprites["Windmill"]); mill.preserveAspect = true; mill.color = new Color(1, 1, 1, .68f);
                Solid("Gap Shadow", preview, new Rect(110, 350, 52, 86), Ink);
                var tileSet = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t => t.name);
                foreach (Vector2 segment in new[] { new Vector2(0, 110), new Vector2(162, 291) })
                {
                    for (float x = segment.x; x < segment.y; x += 48)
                    {
                        float width = Mathf.Min(48, segment.y - x);
                        Image("Grass " + x, preview, new Rect(x, 350, width, 48), tileSet["Green Grass 07-00"].sprite);
                        Image("Soil " + x, preview, new Rect(x, 398, width, 48), tileSet["Green Grass 07-01"].sprite);
                    }
                }
                for (int i = 0; i < 3; i++)
                    Image("Low Beam " + i, preview, new Rect(193 + i * 32, 291, 32, 32), tileSet["Orange Grass 07-04"].sprite);
                Sprite[] fruit = AssetDatabase.LoadAllAssetsAtPath("Assets/Pixel Adventure 1/Assets/Items/Fruits/Strawberry.png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
                Image("Fruit 1", preview, new Rect(85, 265, 48, 48), fruit[0]);
                Image("Fruit 2", preview, new Rect(127, 240, 48, 48), fruit[0]);
                Image("Fruit 3", preview, new Rect(169, 265, 48, 48), fruit[0]);
                CharacterAnimations ninja = AssetDatabase.LoadAssetAtPath<CharacterAnimations>("Assets/_Project/Animation/Characters/Ninja Frog.asset");
                Image runner = Image("Running Ninja Frog", preview, new Rect(49, 288, 72, 64), ninja.run[3]); runner.preserveAspect = true;
                var animator = runner.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController = CardRun(ninja); animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            }
            if (chapter.unlockedFooter == null)
            {
                Image footer = Image("Chapter 2 Unlocked Footer", page, new Rect(1014, 698, 291, 124), AssetDatabase.LoadAssetAtPath<Sprite>(orchard + "/Pixel Square.asset"));
                footer.color = Cream; footer.transform.SetSiblingIndex(chapter.button.transform.GetSiblingIndex());
                var shape = footer.gameObject.AddComponent<MenuArtworkMask>();
                shape.SetRegions(new[] { new Rect(0, 0, 1, .92f), new Rect(.015f, .92f, .97f, .04f), new Rect(.03f, .96f, .94f, .04f) }, true);
                chapter.unlockedFooter = footer.gameObject;
            }
            RectTransform original = controller.chapters[0].button.GetComponent<RectTransform>();
            RectTransform button = chapter.button.GetComponent<RectTransform>();
            Vector2 center = button.anchoredPosition + Vector2.Scale(Vector2.one * .5f - button.pivot, button.sizeDelta);
            button.sizeDelta = original.sizeDelta;
            button.anchoredPosition = center + Vector2.Scale(button.pivot - Vector2.one * .5f, button.sizeDelta);
            Image hitArea = chapter.button.GetComponent<Image>(); hitArea.sprite = null; hitArea.color = Color.clear;
            Stretch(chapter.artwork.rectTransform); chapter.artwork.rectTransform.pivot = Vector2.one * .5f;
            chapter.artwork.sprite = controller.chapterStartArtwork;
            SetArtworkRegions(chapter.artwork, AssetDatabase.GetAssetPath(chapter.artwork.sprite), new[] { 0, (int)chapter.artwork.sprite.rect.width });
            var mask = chapter.artwork.GetComponent<MenuArtworkMask>(); var maskData = new SerializedObject(mask); var rows = maskData.FindProperty("regions");
            Vector2 size = chapter.artwork.sprite.rect.size;
            Rect[] normalized = Enumerable.Range(0, rows.arraySize).Select(i => { Rect r = rows.GetArrayElementAtIndex(i).rectValue; return new Rect(r.x / size.x, r.y / size.y, r.width / size.x, r.height / size.y); }).ToArray();
            mask.SetRegions(normalized, true);
            bool unlocked = PlayerPrefs.GetInt("PixelAdventure.CompletedChapters", 0) >= 1;
            chapter.unlockedFooter.SetActive(unlocked); mask.enabled = unlocked;
            chapter.artwork.sprite = unlocked ? controller.chapterStartArtwork : chapter.lockedArtwork;
            chapter.button.GetComponent<MenuButtonFeedback>().Configure(chapter.artwork.rectTransform, controller.GetComponentInChildren<AudioManager>(true).EffectsSource, down, up, denied);
            chapter.button.GetComponent<MenuButtonFeedback>().SetLocked(!unlocked);
            EditorUtility.SetDirty(controller);
        }
        static Sprite CardSky(Sprite source)
        {
            string path = Chapter2Art + "/Orchard Card Sky.asset";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (existing != null) return existing;
            float width = Mathf.Round(source.rect.height * 291 / 436);
            var rect = new Rect(Mathf.Round(source.rect.center.x - width * .5f), source.rect.y, width, source.rect.height);
            Sprite sprite = UnityEngine.Sprite.Create(source.texture, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect); sprite.name = "Orchard Card Sky";
            AssetDatabase.CreateAsset(sprite, path); return sprite;
        }
        static RuntimeAnimatorController CardRun(CharacterAnimations ninja)
        {
            const string animationFolder = "Assets/_Project/Animation/UI/Chapter2";
            Folder(animationFolder);
            string path = animationFolder + "/Ninja Card Run.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if (existing != null) return existing;
            var clip = new AnimationClip { name = "Ninja Card Run", frameRate = 12 };
            var frames = ninja.run.Select((s, i) => new ObjectReferenceKeyframe { time = i / 12f, value = s }).ToList();
            frames.Add(new ObjectReferenceKeyframe { time = ninja.run.Length / 12f, value = ninja.run[0] });
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite"), frames.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, animationFolder + "/Ninja Card Run.anim");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path); var state = controller.layers[0].stateMachine.AddState("Run"); state.motion = clip; controller.layers[0].stateMachine.defaultState = state; return controller;
        }
    }
}