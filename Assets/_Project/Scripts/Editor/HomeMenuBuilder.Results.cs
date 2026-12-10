using System;
using System.Collections.Generic;
using System.Linq;
using PixelAdventure.Audio;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        public const string UnlockPrefabPath = UiPrefabsPath + "/CharacterUnlockPanel.prefab";
        private const string ResultsArtPath = ProjectPath + "/Art/UI/Results";
        private const string ResultsAnimationPath = ProjectPath + "/Animation/UI/CharacterUnlock";
        private static Sprite resultFrame, resultHeader, resultGreen, headerFill, greenFill;

        [MenuItem("Tools/Jumpberry/Set Up Results and Character Unlock")]
        public static void UpgradeGameplayResults()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Set up the UI outside Play Mode.");
            LoadResultsResources();
            audio = null;
            GameObject unlock = EnsureUnlockPrefab();
            GameObject root = PrefabUtility.LoadPrefabContents(ChapterRunPrefabPath);
            try
            {
                ChapterRun run = root.GetComponent<ChapterRun>();
                var data = new SerializedObject(run);
                GameObject results = (GameObject)data.FindProperty("results").objectReferenceValue;
                Button primary = (Button)data.FindProperty("action").objectReferenceValue;
                Button back = results.GetComponentsInChildren<Button>(true).Single(b => b != primary);
                Text title = (Text)data.FindProperty("resultTitle").objectReferenceValue;
                Text message = (Text)data.FindProperty("resultMessage").objectReferenceValue;
                RectTransform body = results.transform.Find("Panel").GetComponent<RectTransform>();
                audio = root.GetComponentInChildren<AudioManager>(true).EffectsSource;
                if (body.Find("Result Actions") == null)
                {
                    body.sizeDelta = new Vector2(880, 540);
                    DecorateFrame(body.GetComponent<Image>(), resultFrame, null, Cream, new Vector2(28, 16));
                    var oldOutline = body.GetComponent<UnityEngine.UI.Outline>();
                    if (oldOutline != null) Object.DestroyImmediate(oldOutline);
                    Image board = Frame("Result Heading", body, new Rect(80, -30, 720, 90),
                        resultHeader, headerFill, Color.white, new Vector2(48, 25));
                    title.transform.SetParent(board.transform, false);
                    SetRect(title.rectTransform, new Rect(28, 0, 664, 90));
                    title.fontSize = 40; title.color = Cream;
                    SetRect(message.rectTransform, new Rect(60, 104, 760, 82));
                    message.fontSize = 29;
                    RectTransform actions = Rect("Result Actions", body, new Rect(180, 220, 520, 240));
                    var layout = actions.gameObject.AddComponent<VerticalLayoutGroup>();
                    layout.spacing = 18;
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    layout.childControlWidth = layout.childControlHeight = true;
                    layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                    primary.transform.SetParent(actions, false);
                    back.transform.SetParent(actions, false);
                    StyleResultButton(primary, true, 90);
                    StyleResultButton(back, false, 76);
                }
                CharacterUnlockPanel panel = root.GetComponentInChildren<CharacterUnlockPanel>(true);
                if (panel == null)
                    panel = ((GameObject)PrefabUtility.InstantiatePrefab(unlock, root.transform))
                        .GetComponent<CharacterUnlockPanel>();
                var panelData = new SerializedObject(panel);
                panelData.FindProperty("owner").objectReferenceValue = run;
                panelData.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(panel);
                panel.gameObject.SetActive(false);
                data.FindProperty("backToMap").objectReferenceValue = back;
                data.FindProperty("unlockPanel").objectReferenceValue = panel;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, ChapterRunPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); audio = null; }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Jumpberry/Open Character Unlock Prefab")]
        public static void OpenUnlockPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UnlockPrefabPath);
            if (prefab != null) AssetDatabase.OpenAsset(prefab);
        }

        private static void LoadResultsResources()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            down = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonPress.wav");
            up = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonRelease.wav");
            denied = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonLocked.wav");
            Folder(ResultsArtPath); Folder(ResultsAnimationPath);
            resultFrame = SlicedSprite(ReferencePath, "NamePlaque", "ParchmentFrame", new Vector4(30, 16, 30, 16));
            string chapterArt = ArtPath + "/ChapterMapReference.png";
            resultHeader = SlicedSprite(chapterArt, "Title", "RedHeading", new Vector4(48, 25, 48, 25));
            resultGreen = SlicedSprite(chapterArt, "Play", "GreenButton", new Vector4(32, 22, 32, 22));
            headerFill = FindSprite(chapterArt, "TitleFill");
            greenFill = FindSprite(chapterArt, "PlayFill");
        }

        private static GameObject EnsureUnlockPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(UnlockPrefabPath);
            if (existing != null) return existing;
            RectTransform root = Rect("Character Unlock Panel", null, default);
            try
            {
                var panel = root.gameObject.AddComponent<CharacterUnlockPanel>();
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 60;
                var scaler = root.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1;
                root.gameObject.AddComponent<GraphicRaycaster>();
                root.gameObject.AddComponent<CanvasGroup>();
                Image shade = Solid("Dimmed Background", root, default, new Color32(24, 19, 39, 215));
                Stretch(shade.rectTransform); shade.raycastTarget = true;
                RectTransform safe = Rect("Safe Area", root, default); Stretch(safe);
                safe.gameObject.AddComponent<GameplaySafeArea>();
                Image card = Frame("Reward Card", safe, new Rect(0, 0, 1040, 800),
                    resultFrame, null, Cream, new Vector2(28, 16));
                Anchor(card.rectTransform, Vector2.one * 0.5f, Vector2.zero);
                Image heading = Frame("New Character Heading", card.transform, new Rect(170, -38, 700, 104),
                    resultHeader, headerFill, Color.white, new Vector2(48, 25));
                Text("Heading", heading.transform, new Rect(26, 0, 648, 104), "NHÂN VẬT MỚI!", 45, Cream);
                Text chapter = Text("Chapter Reward", card.transform, new Rect(180, 96, 680, 46),
                    "PHẦN THƯỞNG CHƯƠNG 1", 27, new Color32(139, 80, 50, 255));

                RectTransform glow = Rect("Golden Rays", card.transform, new Rect(340, 150, 360, 360));
                glow.pivot = Vector2.one * 0.5f;
                glow.anchoredPosition = new Vector2(520, -330);
                for (int i = 0; i < 12; i++)
                {
                    var ray = Solid("Ray " + (i + 1).ToString("00"), glow, default,
                        new Color32(240, 174, 43, 43));
                    ray.rectTransform.anchorMin = ray.rectTransform.anchorMax = Vector2.one * 0.5f;
                    ray.rectTransform.pivot = new Vector2(0.5f, 0);
                    ray.rectTransform.sizeDelta = new Vector2(19, 180);
                    ray.rectTransform.anchoredPosition = Vector2.zero;
                    ray.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 30);
                }
                var glowAnimator = glow.gameObject.AddComponent<Animator>();
                glowAnimator.runtimeAnimatorController = RotationController();
                UiAnimator(glowAnimator);

                var tiles = AssetDatabase.LoadAllAssetsAtPath(ProjectPath + "/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset")
                    .OfType<Tile>().ToArray();
                for (int i = 0; i < 3; i++)
                    Image("Grass Pedestal " + (i + 1), card.transform, new Rect(415 + i * 70, 446, 70, 70),
                        tiles.Single(t => t.name == $"Green Grass {6 + i:00}-00").sprite);
                Image portrait = Image("Animated Reward Character", card.transform, new Rect(392, 202, 256, 256), null);
                portrait.preserveAspect = true;
                var portraitAnimator = portrait.gameObject.AddComponent<Animator>(); UiAnimator(portraitAnimator);
                Image namePlate = Frame("Character Name Plaque", card.transform, new Rect(270, 526, 500, 74),
                    resultFrame, null, Cream, new Vector2(28, 16));
                Text name = Text("Character Name", namePlate.transform, new Rect(26, 0, 448, 74), "NINJA FROG", 40, Ink);
                Text("Unlocked Status", card.transform, new Rect(200, 608, 640, 40),
                    "ĐÃ MỞ KHÓA", 26, new Color32(84, 125, 16, 255));

                RectTransform burst = Rect("Celebration", card.transform, new Rect(0, 0, 1040, 800));
                var burstAnimator = burst.gameObject.AddComponent<Animator>();
                burstAnimator.runtimeAnimatorController = BurstController(burst); UiAnimator(burstAnimator);
                foreach (Vector2 p in new[] { new Vector2(304, 230), new Vector2(744, 270), new Vector2(325, 404), new Vector2(710, 410) })
                    Sparkle(card.transform, p);
                Button next = SolidButton("Return to Map", card.transform, new Rect(310, 670, 420, 82), "VỀ BẢN ĐỒ");
                StyleResultButton(next, true, 82, false);
                UnityEventTools.AddPersistentListener(next.onClick, panel.Continue);
                Text("Collection Hint", card.transform, new Rect(120, 761, 800, 28),
                    "Nhân vật đã sẵn sàng trong mục chọn nhân vật", 20, new Color32(139, 96, 67, 255));

                var reveal = root.gameObject.AddComponent<Animator>();
                reveal.runtimeAnimatorController = RevealController(); UiAnimator(reveal);
                var data = new SerializedObject(panel);
                data.FindProperty("chapterLabel").objectReferenceValue = chapter;
                data.FindProperty("characterName").objectReferenceValue = name;
                data.FindProperty("portrait").objectReferenceValue = portrait;
                data.FindProperty("portraitAnimator").objectReferenceValue = portraitAnimator;
                data.FindProperty("revealAnimator").objectReferenceValue = reveal;
                data.FindProperty("celebrationAnimator").objectReferenceValue = burstAnimator;
                data.FindProperty("continueButton").objectReferenceValue = next;
                string[] names = { "Ninja Frog", "Pink Man", "Virtual Guy" };
                var entries = data.FindProperty("rewards"); entries.arraySize = names.Length;
                for (int i = 0; i < names.Length; i++)
                {
                    CharacterAnimations set = AssetDatabase.LoadAssetAtPath<CharacterAnimations>(
                        CharacterAnimationPath + names[i] + ".asset");
                    var entry = entries.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("chapter").intValue = i;
                    entry.FindPropertyRelative("characterId").stringValue = set.characterId;
                    entry.FindPropertyRelative("displayName").stringValue = names[i];
                    entry.FindPropertyRelative("previewSprite").objectReferenceValue = set.idle[0];
                    entry.FindPropertyRelative("idleController").objectReferenceValue = PortraitController(set);
                    if (i == 0) { portrait.sprite = set.idle[0]; portraitAnimator.runtimeAnimatorController = PortraitController(set); }
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, UnlockPrefabPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static void Sparkle(Transform parent, Vector2 p)
        {
            RectTransform star = Rect("Pixel Sparkle", parent, new Rect(p.x, p.y, 24, 24));
            Color gold = new Color32(246, 179, 42, 255);
            Solid("Vertical", star, new Rect(9, -3, 6, 30), gold);
            Solid("Horizontal", star, new Rect(-3, 9, 30, 6), gold);
            Solid("Center", star, new Rect(6, 6, 12, 12), new Color32(255, 244, 190, 255));
        }

        private static Image Frame(string name, Transform parent, Rect bounds, Sprite border, Sprite fill,
            Color color, Vector2 margin)
        {
            Image image = Image(name, parent, bounds, border);
            DecorateFrame(image, border, fill, color, margin);
            return image;
        }

        private static void DecorateFrame(Image image, Sprite border, Sprite fill, Color color, Vector2 margin)
        {
            image.sprite = border; image.type = UnityEngine.UI.Image.Type.Sliced; image.color = Color.white;
            Image interior = image.transform.Find("Interior")?.GetComponent<Image>();
            if (interior == null) interior = Image("Interior", image.transform, default, fill);
            interior.sprite = fill; interior.color = fill != null ? Color.white : color;
            interior.transform.SetAsFirstSibling();
            Stretch(interior.rectTransform);
            interior.rectTransform.offsetMin = margin;
            interior.rectTransform.offsetMax = -margin;
        }

        private static void StyleResultButton(Button button, bool primary, float height, bool layout = true)
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            if (layout)
            {
                var dimensions = button.gameObject.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
                dimensions.preferredWidth = 520; dimensions.preferredHeight = height;
                rect.localScale = Vector3.one;
            }
            Image visual = button.transform.Find("Artwork").GetComponent<Image>();
            var outline = visual.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null) Object.DestroyImmediate(outline);
            Stretch(visual.rectTransform);
            visual.rectTransform.pivot = Vector2.one * 0.5f;
            DecorateFrame(visual, primary ? resultGreen : resultFrame, primary ? greenFill : null,
                Cream, primary ? new Vector2(32, 22) : new Vector2(28, 16));
            TrimButtonArtwork(button);
            Text label = button.GetComponentInChildren<Text>(true);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(22, 0);
            label.rectTransform.offsetMax = new Vector2(-22, 0);
            label.color = primary ? Color.white : Ink;
            label.fontSize = primary ? 31 : 26;
            label.transform.SetAsLastSibling();
            button.targetGraphic = visual;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            button.GetComponent<MenuButtonFeedback>().Configure(visual.rectTransform, audio, down, up, denied);
        }

        private static Sprite FindSprite(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s => s.name == name);

        private static Sprite SlicedSprite(string texturePath, string sourceName, string name, Vector4 border)
        {
            string path = ResultsArtPath + "/" + name + ".asset";
            Sprite result = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (result != null) return result;
            Sprite source = FindSprite(texturePath, sourceName);
            result = Sprite.Create(source.texture, source.rect, Vector2.one * 0.5f, 100, 0,
                SpriteMeshType.FullRect, border);
            result.name = name;
            AssetDatabase.CreateAsset(result, path);
            return result;
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            Folder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }

        private static void UiAnimator(Animator animator)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private static AnimatorController Controller(string name, string state, AnimationClip clip)
        {
            string path = ResultsAnimationPath + "/" + name + ".controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;
            var result = AnimatorController.CreateAnimatorControllerAtPath(path);
            var node = result.layers[0].stateMachine.AddState(state);
            node.motion = clip;
            result.layers[0].stateMachine.defaultState = node;
            return result;
        }

        private static AnimationClip Clip(string name, bool loop, Action<AnimationClip> build)
        {
            string path = ResultsAnimationPath + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null) return clip;
            clip = new AnimationClip { name = name, frameRate = 30 };
            build(clip);
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimationCurve Keys(params float[] values)
        {
            var keys = new List<Keyframe>();
            for (int i = 0; i < values.Length; i += 2) keys.Add(new Keyframe(values[i], values[i + 1]));
            return new AnimationCurve(keys.ToArray());
        }

        private static AnimatorController PortraitController(CharacterAnimations set)
        {
            string name = set.characterId + " UI Idle";
            AnimationClip clip = Clip(name, true, animation =>
            {
                animation.frameRate = 12;
                var frames = set.idle.Select((sprite, i) => new ObjectReferenceKeyframe { time = i / 12f, value = sprite }).ToList();
                frames.Add(new ObjectReferenceKeyframe { time = set.idle.Length / 12f, value = set.idle[0] });
                AnimationUtility.SetObjectReferenceCurve(animation,
                    EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite"), frames.ToArray());
            });
            return Controller(name, "Idle", clip);
        }

        private static AnimatorController RevealController()
        {
            AnimationClip clip = Clip("Unlock Reveal", false, animation =>
            {
                animation.SetCurve("", typeof(CanvasGroup), "m_Alpha", Keys(0, 0, 0.18f, 1, 0.52f, 1));
                foreach (string axis in new[] { "x", "y" })
                    animation.SetCurve("Safe Area/Reward Card", typeof(Transform), "m_LocalScale." + axis,
                        Keys(0, 0.82f, 0.22f, 1.035f, 0.38f, 0.99f, 0.52f, 1));
            });
            return Controller("Unlock Reveal", "Reveal", clip);
        }

        private static AnimatorController RotationController()
        {
            AnimationClip clip = Clip("Unlock Rays", true, animation =>
                animation.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Linear(0, 0, 12, 360)));
            return Controller("Unlock Rays", "Spin", clip);
        }

        private static AnimatorController BurstController(Transform parent)
        {
            AnimationClip clip = Clip("Unlock Celebration", false, animation =>
            {
                for (int i = 0; i < 18; i++)
                {
                    string name = "Confetti " + (i + 1).ToString("00");
                    float direction = i % 2 == 0 ? -1 : 1;
                    float x = 520 + direction * (200 + (i / 2) * 20);
                    animation.SetCurve(name, typeof(RectTransform), "m_AnchoredPosition.x",
                        Keys(0, 520 + direction * 35, 1.6f, x));
                    animation.SetCurve(name, typeof(RectTransform), "m_AnchoredPosition.y",
                        Keys(0, -330, 0.35f, -130 - i % 4 * 24, 1.6f, -710 + i % 3 * 30));
                    animation.SetCurve(name, typeof(Transform), "localEulerAnglesRaw.z",
                        AnimationCurve.Linear(0, i * 17, 1.6f, i * 17 + direction * 220));
                    animation.SetCurve(name, typeof(Image), "m_Color.a", Keys(0, 0, 0.08f, 1, 1.1f, 1, 1.6f, 0));
                }
            });
            Color[] colors = { new Color32(238, 165, 35, 0), new Color32(132, 171, 34, 0), new Color32(195, 94, 83, 0) };
            for (int i = 0; i < 18; i++)
                Solid("Confetti " + (i + 1).ToString("00"), parent,
                    new Rect(515, 325, i % 2 == 0 ? 10 : 16, i % 2 == 0 ? 20 : 10), colors[i % colors.Length]);
            return Controller("Unlock Celebration", "Burst", clip);
        }
    }
}
