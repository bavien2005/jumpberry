using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        private const string ProjectPath = "Assets/_Project";
        private const string ScenesPath = ProjectPath + "/Scenes";
        private const string LevelScenesPath = ScenesPath + "/Levels";
        private const string ArtPath = ProjectPath + "/Art/UI/Generated/HomeMenu";
        private const string AudioPath = ProjectPath + "/Audio/UI";
        private const string FontPath = ProjectPath + "/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf";
        private const string UiPrefabsPath = ProjectPath + "/Prefabs/UI";
        private const string ReferencePath = ArtPath + "/HomeMenuReference.png";
        private const string BackplatePath = ArtPath + "/HomeMenuBackplate.png";
        private const string CharacterPath = "Assets/Pixel Adventure 1/Assets/Main Characters/";
        public const string ScenePath = ScenesPath + "/" + ChapterRun.HomeSceneName + ".unity";
        internal const string HomeMenuPrefabPath = UiPrefabsPath + "/HomeMenu.prefab";
        private static readonly Color Ink = new Color32(55, 29, 57, 255);
        private static readonly Color Cream = new Color32(255, 224, 171, 255);
        private static readonly Vector2 DesignSize = new(1672, 941);
        private static Dictionary<string, Sprite> art;
        private static Dictionary<string, Sprite> emptySlots;
        private static Font font;
        private static AudioSource audio;
        private static AudioClip down;
        private static AudioClip up;
        private static AudioClip denied;

        [MenuItem("Tools/Pixel Adventure/Build Home Menu")]
        public static void Build()
        {
            Scene openMenu = SceneManager.GetSceneByPath(ScenePath);
            if (openMenu.IsValid() && openMenu.isLoaded)
            {
                Require(!openMenu.isDirty, "Save the Home Menu scene before rebuilding it.");
                if (SceneManager.sceneCount == 1)
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                    EditorSceneManager.CloseScene(openMenu, true);
            }
            Scene previousScene = SceneManager.GetActiveScene();
            bool canOpenMenu = Enumerable.Range(0, SceneManager.sceneCount)
                .All(index => !SceneManager.GetSceneAt(index).isDirty);
            Scene scene = default;
            try
            {
                ImportArt();
                font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                Require(font != null, "The Vietnamese UI font is missing.");
                down = CreateSound("ButtonPress", 0);
                up = CreateSound("ButtonRelease", 1);
                denied = CreateSound("ButtonLocked", 2);
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);

                var root = new GameObject("Home Menu");
                HomeMenuController controller = root.AddComponent<HomeMenuController>();
                var cameraGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraGO.transform.SetParent(root.transform);
                cameraGO.tag = "MainCamera";
                Camera camera = cameraGO.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(45, 31, 47, 255);
                camera.orthographic = true;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.cullingMask = 0;
                camera.allowHDR = camera.allowMSAA = false;
                audio = AudioSetup.Attach(root, "HomeMusic", 0.65f).EffectsSource;

                var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(root.transform);

                RectTransform canvasRect = Rect("Home Canvas", root.transform, default);
                Canvas canvas = canvasRect.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = DesignSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                canvasRect.gameObject.AddComponent<GraphicRaycaster>();

                Image surround = Image("Screen Background", canvasRect, new Rect(0, 0, DesignSize.x, DesignSize.y),
                    AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixel Adventure 1/Assets/Background/Brown.png"));
                Stretch(surround.rectTransform);
                surround.type = UnityEngine.UI.Image.Type.Tiled;
                surround.color = Color.white;
                RectTransform safe = Rect("Device Safe Area", canvasRect, default);
                Stretch(safe);
                RectTransform design = Rect("Menu Design 1672x941", safe, new Rect(0, 0, DesignSize.x, DesignSize.y));
                design.anchorMin = design.anchorMax = design.pivot = new Vector2(0.5f, 0.5f);
                design.anchoredPosition = Vector2.zero;
                HomeMenuLayout layout = canvasRect.gameObject.AddComponent<HomeMenuLayout>();
                layout.safeArea = safe;
                layout.design = design;
                layout.referenceSize = DesignSize;
                RectTransform home = Rect("Home Page", design, new Rect(0, 0, 1672, 941));
                controller.homePage = home.gameObject;
                controller.backgroundArtwork = Image("Panels and Chapter Environments", home, new Rect(0, 0, 1672, 941),
                    art["Background"]);
                controller.defaultBackgroundArtwork = art["Background"];
                controller.browsingBackgroundArtwork = emptySlots["Background"];

                Button previous = ArtworkButton("Previous Character", home, new Rect(69, 239, 117, 120), "ArrowLeft");
                Button next = ArtworkButton("Next Character", home, new Rect(502, 239, 119, 120), "ArrowRight");
                UnityEventTools.AddIntPersistentListener(previous.onClick, controller.ChangeCharacter, -1);
                UnityEventTools.AddIntPersistentListener(next.onClick, controller.ChangeCharacter, 1);

                Image("Empty Character Stage", home, new Rect(220, 173, 250, 161), emptySlots["MaskDude"]);
                controller.defaultPortrait = Image("Mask Dude Preview", home, new Rect(220, 173, 250, 161), art["MaskDude"]);
                controller.animatedPortrait = Image("Animated Character Preview", home, new Rect(266, 158, 178, 178), null);
                controller.animatedPortrait.preserveAspect = true;

                Image namePlate = Image("Character Name Plaque", home, new Rect(174, 417, 346, 69), art["NamePlaque"]);
                Image nameCover = Solid("Dynamic Name Background", namePlate.transform, new Rect(32, 13, 282, 42), Cream);
                controller.alternateName = nameCover.gameObject;
                controller.characterName = Text("Character Name", nameCover.transform, new Rect(0, 0, 282, 42), "", 29, Ink);

                controller.characterAction = ArtworkButton("Choose or Buy Character", home,
                    new Rect(190, 496, 315, 77), "SelectedButton");
                RectTransform actionArt = controller.characterAction.transform.Find("Artwork").GetComponent<RectTransform>();
                Image actionCover = Solid("Dynamic Action Background", actionArt, new Rect(21, 10, 274, 49),
                    new Color32(123, 166, 7, 255));
                controller.alternateAction = actionCover.gameObject;
                controller.characterActionLabel = Text("Character Action Label", actionCover.transform,
                    new Rect(0, 0, 274, 49), "", 26, Color.white);
                UnityEventTools.AddPersistentListener(controller.characterAction.onClick, controller.ChooseCharacter);

                string[] names = { "Mask Dude", "Ninja Frog", "Pink Man", "Virtual Guy" };
                string[] ids = { "mask-dude", "ninja-frog", "pink-man", "virtual-guy" };
                controller.characters = names.Select((name, index) => new HomeMenuController.Character
                {
                    id = ids[index],
                    displayName = name,
                    unlockAfterChapter = index,
                    idleFrames = AssetDatabase.LoadAllAssetsAtPath(CharacterPath + name + "/Idle (32x32).png")
                        .OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray()
                }).ToArray();
                foreach (var character in controller.characters)
                    Require(character.idleFrames.Length > 0, "Missing idle frames for " + character.displayName);

                controller.ownedCardBadges = new GameObject[3];
                for (int index = 1; index < 4; index++)
                {
                    Button characterCard = ArtworkButton(names[index] + " Locked Card", home,
                        new Rect(53 + (index - 1) * 199, 590, 191, 244), "CharacterCard" + index);
                    UnityEventTools.AddIntPersistentListener(characterCard.onClick, controller.PreviewCharacter, index);
                    Transform cardArt = characterCard.transform.Find("Artwork");
                    Image ownedBadge = Solid("Owned Character Badge", cardArt, new Rect(9, 145, 173, 88),
                        new Color32(197, 171, 179, 255));
                    Text("Owned Label", ownedBadge.transform, new Rect(0, 20, 173, 50), "ĐÃ MỞ", 25, Ink);
                    ownedBadge.gameObject.SetActive(false);
                    controller.ownedCardBadges[index - 1] = ownedBadge.gameObject;
                }

                BuildChapters(home, design, controller);
                ConfigureFullScreenBackground(controller);
                BuildDialog(design, controller);
                controller.PreviewCharacter(0);
                controller.CloseDialog();
                LoadResultsResources();
                ConfigureHomeSettings(root);
                PrefabUtility.SaveAsPrefabAssetAndConnect(root, HomeMenuPrefabPath, InteractionMode.AutomatedAction);
                Require(EditorSceneManager.SaveScene(scene, ScenePath), "Home Menu scene could not be saved.");
                UpdateBuildSettings();
                AssetDatabase.SaveAssets();
                File.WriteAllText("Logs/HomeMenuBuild.result", "SUCCESS " + DateTime.UtcNow.ToString("O"));
                Debug.Log("Home Menu built with character carousel, chapter selection, safe area layout, button motion and audio.");
            }
            catch (Exception exception)
            {
                File.WriteAllText("Logs/HomeMenuBuild.result", exception.ToString());
                Debug.LogException(exception);
                throw;
            }
            finally
            {
                if (previousScene.IsValid() && previousScene.isLoaded)
                    SceneManager.SetActiveScene(previousScene);
                if (scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
            if (canOpenMenu)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static void BuildDialog(Transform parent, HomeMenuController controller)
        {
            Image shade = Solid("Character and Chapter Dialog", parent, new Rect(0, 0, 1672, 941),
                new Color(0.12f, 0.08f, 0.18f, 0.78f));
            shade.raycastTarget = true;
            controller.dialog = shade.gameObject;
            Image panel = Solid("Dialog Panel", shade.transform, new Rect(416, 215, 840, 511), Cream);
            panel.raycastTarget = true;
            Outline(panel.gameObject, Ink, new Vector2(5, -5));
            controller.dialogTitle = Text("Dialog Title", panel.transform, new Rect(48, 38, 744, 60), "", 40, Ink);
            controller.dialogMessage = Text("Dialog Message", panel.transform, new Rect(65, 117, 710, 260), "", 27, Ink);
            controller.dialogMessage.lineSpacing = 1.12f;
            Button close = SolidButton("Close Dialog", panel.transform, new Rect(270, 400, 300, 70), "ĐÃ HIỂU");
            controller.dialogCloseButton = close;
            UnityEventTools.AddPersistentListener(close.onClick, controller.CloseDialog);
        }

        private static void ImportArt()
        {
            var parts = new (string name, Rect rect)[]
            {
                ("Background", new Rect(0, 0, 1672, 941)),
                ("Ground", new Rect(0, 892, 1672, 49)),
                ("ArrowLeft", new Rect(69, 239, 117, 120)),
                ("ArrowRight", new Rect(502, 239, 119, 120)),
                ("MaskDude", new Rect(220, 173, 250, 161)),
                ("NamePlaque", new Rect(174, 417, 346, 69)),
                ("SelectedButton", new Rect(190, 496, 315, 77)),
                ("CharacterCard1", new Rect(53, 590, 191, 244)),
                ("CharacterCard2", new Rect(252, 590, 191, 244)),
                ("CharacterCard3", new Rect(451, 590, 191, 244)),
                ("ChapterStart", new Rect(702, 711, 281, 99)),
                ("ChapterLocked1", new Rect(1035, 718, 253, 87)),
                ("ChapterLocked2", new Rect(1346, 718, 253, 87))
            };
            art = SliceArtwork(ReferencePath, parts);
            emptySlots = SliceArtwork(BackplatePath, parts);
            ImportChapterArt();
        }

        private static Dictionary<string, Sprite> SliceArtwork(string path, (string name, Rect rect)[] parts)
        {
            TextureImporter importer = ImportTexture(path, SpriteImportMode.Multiple);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> previous = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect.spriteID);
            SpriteRect[] spriteRects = parts.Select(part => new SpriteRect
            {
                name = part.name,
                rect = new Rect(part.rect.x, DesignSize.y - part.rect.yMax, part.rect.width, part.rect.height),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                border = part.name == "Ground" ? new Vector4(0, 0, 0, 35) : Vector4.zero,
                spriteID = previous.TryGetValue(part.name, out GUID id) ? id : GUID.Generate()
            }).ToArray();
            provider.SetSpriteRects(spriteRects);
            ISpriteNameFileIdDataProvider names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names.SetNameFileIdPairs(spriteRects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
        }

        private static TextureImporter ImportTexture(string path, SpriteImportMode mode)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = 100;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return importer;
        }

        private static void UpdateBuildSettings()
        {
            var paths = new List<string> { ScenePath };
            if (File.Exists(JumpberryBranding.IntroPath)) paths.Insert(0, JumpberryBranding.IntroPath);
            paths.AddRange(Directory.GetFiles(LevelScenesPath, "Level *.unity", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/')).OrderBy(path => path));
            paths.AddRange(EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath).Select(scene => scene.path));
            Dictionary<string, bool> previous = EditorBuildSettings.scenes.ToDictionary(scene => scene.path, scene => scene.enabled);
            EditorBuildSettings.scenes = paths.Distinct().Select(path =>
                new EditorBuildSettingsScene(path, !previous.TryGetValue(path, out bool enabled) || enabled)).ToArray();
        }

        private static RectTransform Rect(string name, Transform parent, Rect bounds)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            return rect;
        }

        private static Image Image(string name, Transform parent, Rect bounds, Sprite sprite)
        {
            Image image = Rect(name, parent, bounds).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Image Solid(string name, Transform parent, Rect bounds, Color color)
        {
            Image image = Image(name, parent, bounds, null);
            image.color = color;
            return image;
        }

        private static Text Text(string name, Transform parent, Rect bounds, string value, int size, Color color)
        {
            Text text = Rect(name, parent, bounds).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static Button ArtworkButton(string name, Transform parent, Rect bounds, string spriteName) =>
            ArtworkButton(name, parent, bounds, art[spriteName], emptySlots[spriteName]);

        private static Button ArtworkButton(string name, Transform parent, Rect bounds, Sprite sprite, Sprite backdrop = null)
        {
            RectTransform root = Rect(name, parent, bounds);
            Image hitArea = root.gameObject.AddComponent<Image>();
            hitArea.sprite = backdrop;
            if (backdrop == null)
                hitArea.color = Color.clear;
            Image visual = Image("Artwork", root, new Rect(0, 0, bounds.width, bounds.height), sprite);
            visual.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            visual.rectTransform.anchoredPosition = new Vector2(bounds.width / 2, -bounds.height / 2);
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = visual;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.035f, 1.035f, 1.035f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            root.gameObject.AddComponent<MenuButtonFeedback>().Configure(visual.rectTransform, audio, down, up, denied);
            return button;
        }

        private static Button SolidButton(string name, Transform parent, Rect bounds, string label)
        {
            RectTransform root = Rect(name, parent, bounds);
            Image hitArea = root.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            Image visual = Solid("Artwork", root, new Rect(0, 0, bounds.width, bounds.height), new Color32(118, 166, 10, 255));
            visual.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            visual.rectTransform.anchoredPosition = new Vector2(bounds.width / 2, -bounds.height / 2);
            Outline(visual.gameObject, Ink, new Vector2(4, -4));
            Text("Label", visual.transform, new Rect(12, 0, bounds.width - 24, bounds.height), label, 29, Color.white);
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = visual;
            root.gameObject.AddComponent<MenuButtonFeedback>().Configure(visual.rectTransform, audio, down, up, denied);
            return button;
        }

        private static void Outline(GameObject go, Color color, Vector2 distance)
        {
            var outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static AudioClip CreateSound(string name, int variant)
        {
            string path = AudioPath + "/" + name + ".wav";
            if (!File.Exists(path))
            {
                const int rate = 44100;
                int count = Mathf.RoundToInt(rate * (variant == 2 ? 0.12f : 0.065f));
                using var writer = new BinaryWriter(File.Open(path, FileMode.Create));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(count * 2);
                var random = new System.Random(73 + variant);
                for (int sample = 0; sample < count; sample++)
                {
                    float time = sample / (float)rate;
                    float fraction = sample / (float)count;
                    float frequency = variant == 2 ? 240 - 85 * fraction : variant == 0 ? 900 - 480 * fraction : 1150 + 120 * fraction;
                    float tone = Mathf.Sin(2 * Mathf.PI * frequency * time);
                    float noise = (float)(random.NextDouble() * 2 - 1);
                    float envelope = Mathf.Min(time / 0.002f, 1) * Mathf.Pow(1 - fraction, 3.5f);
                    float value = (tone * 0.24f + noise * (variant == 0 ? 0.13f : 0.035f)) * envelope;
                    writer.Write((short)(value * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
