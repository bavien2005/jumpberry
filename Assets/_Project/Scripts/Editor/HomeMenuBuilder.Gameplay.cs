using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.Gameplay;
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
        private const string ControlsPath = ProjectPath + "/Art/UI/Generated/Gameplay/GameplayControlsReference.png";
        private static Dictionary<string, Sprite> controlsArt;

        [MenuItem("Tools/Jumpberry/Build Gameplay")]
        public static void BuildGameplay()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            down = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonPress.wav");
            up = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonRelease.wav");
            denied = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/ButtonLocked.wav");
            ImportGameplayArt();
            CharacterAnimations[] sets = BuildCharacterAnimations();
            ChapterRun run = BuildGameplayRun();
            Scene original = SceneManager.GetActiveScene();
            foreach (string path in Directory.GetFiles(LevelScenesPath, "Level *.unity", SearchOption.AllDirectories))
            {
                Scene scene = SceneManager.GetSceneByPath(path.Replace(Path.DirectorySeparatorChar, '/'));
                bool wasLoaded = scene.IsValid() && scene.isLoaded;
                if (!wasLoaded)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    ConfigureGameplayScene(scene, sets, run);
                    EditorSceneManager.SaveScene(scene);
                }
                finally
                {
                    if (!wasLoaded)
                        EditorSceneManager.CloseScene(scene, true);
                }
            }
            if (original.IsValid() && original.isLoaded)
                SceneManager.SetActiveScene(original);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Logs/GameplayBuild.result", "PASS gameplay HUD and four scenes configured");
        }

        private static void ImportGameplayArt()
        {
            TextureImporter importer = ImportTexture(ControlsPath, SpriteImportMode.Multiple);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> ids = provider.GetSpriteRects().ToDictionary(item => item.name, item => item.spriteID);
            var pieces = new (string name, Rect rect)[]
            {
                ("Left", new Rect(48, 650, 177, 166)),
                ("Right", new Rect(249, 650, 171, 166)),
                ("Jump", new Rect(1614, 612, 214, 205)),
                ("Pause", new Rect(1747, 12, 111, 103)),
                ("Stage", new Rect(20, 10, 400, 102)),
                ("Fruit", new Rect(799, 10, 274, 103)),
                ("StageFill", new Rect(47, 38, 12, 40)),
                ("FruitFill", new Rect(1030, 36, 10, 45))
            };
            provider.SetSpriteRects(pieces.Select(item => new SpriteRect
            {
                name = item.name,
                rect = new Rect(item.rect.x, 841 - item.rect.yMax, item.rect.width, item.rect.height),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = ids.TryGetValue(item.name, out GUID id) ? id : GUID.Generate()
            }).ToArray());
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names.SetNameFileIdPairs(provider.GetSpriteRects().Select(item => new SpriteNameFileIdPair(item.name, item.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            controlsArt = AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<Sprite>().ToDictionary(item => item.name);
        }

        private static ChapterRun BuildGameplayRun()
        {
            if (controlsArt == null)
                ImportGameplayArt();
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterRunPrefabPath);
            if (existing != null)
            {
                UpgradeGameplayResults();
                return existing.GetComponent<ChapterRun>();
            }
            GameObject root = new GameObject("Gameplay UI");
            ChapterRun run = root.GetComponent<ChapterRun>();
            if (run == null)
                run = root.AddComponent<ChapterRun>();
            AudioSource previousAudio = audio;
            try
            {
                foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(child.gameObject);
                audio = AudioSetup.Attach(root, string.Empty, 0.45f).EffectsSource;
                var events = new GameObject("Level UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(root.transform, false);
                events.SetActive(true);
                RectTransform canvasRect = Rect("Level UI", root.transform, default);
                Canvas canvas = canvasRect.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 20;
                canvasRect.gameObject.AddComponent<GraphicRaycaster>();
                CanvasScaler scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1;

                RectTransform controls = Rect("Gameplay HUD", canvasRect, default);
                Stretch(controls);
                GameplayHud hud = controls.gameObject.AddComponent<GameplayHud>();
                RectTransform safe = Rect("Device Safe Area", controls, default);
                Stretch(safe);
                safe.gameObject.AddComponent<GameplaySafeArea>();
                Image stage = GameplayArtwork("Stage Plaque", safe, "Stage", new Vector2(390, 96));
                Anchor(stage.rectTransform, new Vector2(0, 1), new Vector2(28, -20));
                Image("Stage Text Background", stage.transform, new Rect(30, 23, 330, 49), controlsArt["StageFill"]);
                hud.stageLabel = Text("Chapter and Level", stage.transform, new Rect(25, 20, 340, 54), "CHƯƠNG 1 · MÀN 1", 27, Cream);
                Image counter = GameplayArtwork("Fruit Counter", safe, "Fruit", new Vector2(250, 94));
                Anchor(counter.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -20));
                Image("Count Background", counter.transform, new Rect(105, 22, 112, 48), controlsArt["FruitFill"]);
                hud.fruitLabel = Text("Fruit Count", counter.transform, new Rect(104, 20, 115, 52), "0 / 0", 38, Cream);
                Button pause = GameplayButton("Pause", safe, "Pause", new Vector2(86, 86));
                Anchor((RectTransform)pause.transform, Vector2.one, new Vector2(-26, -20));
                UnityEventTools.AddPersistentListener(pause.onClick, run.TogglePause);

                RectTransform touch = Rect("Touch Controls", safe, default);
                Stretch(touch);
                hud.touchControls = touch.gameObject;
                Button left = GameplayButton("Move Left", touch, "Left", new Vector2(158, 150));
                Anchor((RectTransform)left.transform, Vector2.zero, new Vector2(42, 42));
                hud.left = left.gameObject.AddComponent<TouchControl>();
                Button right = GameplayButton("Move Right", touch, "Right", new Vector2(158, 150));
                Anchor((RectTransform)right.transform, Vector2.zero, new Vector2(224, 42));
                hud.right = right.gameObject.AddComponent<TouchControl>();
                Button jump = GameplayButton("Jump", touch, "Jump", new Vector2(190, 184));
                Anchor((RectTransform)jump.transform, Vector2.right, new Vector2(-42, 42));
                hud.jump = jump.gameObject.AddComponent<TouchControl>();

                Image pauseShade = Solid("Pause Panel", controls, default, new Color(0.10f, 0.06f, 0.12f, 0.72f));
                Stretch(pauseShade.rectTransform);
                pauseShade.raycastTarget = true;
                hud.pausePanel = pauseShade.gameObject;
                Image pauseBody = CenteredPanel(pauseShade.transform, new Vector2(780, 570));
                Text("Pause Title", pauseBody.transform, new Rect(40, 25, 700, 85), "TẠM DỪNG", 48, Ink);
                Button resume = SolidButton("Resume", pauseBody.transform, new Rect(155, 145, 470, 88), "TIẾP TỤC");
                Button restart = SolidButton("Restart", pauseBody.transform, new Rect(155, 260, 470, 88), "CHƠI LẠI");
                Button map = SolidButton("Return to Map", pauseBody.transform, new Rect(155, 375, 470, 88), "VỀ BẢN ĐỒ");
                UnityEventTools.AddPersistentListener(resume.onClick, run.TogglePause);
                UnityEventTools.AddPersistentListener(restart.onClick, run.RestartLevel);
                UnityEventTools.AddPersistentListener(map.onClick, run.ReturnToMap);
                pauseShade.gameObject.SetActive(false);

                Image resultShade = Solid("Level Results", canvasRect, default, new Color(0.10f, 0.06f, 0.12f, 0.72f));
                Stretch(resultShade.rectTransform);
                resultShade.raycastTarget = true;
                Image resultBody = CenteredPanel(resultShade.transform, new Vector2(880, 480));
                Text title = Text("Result Title", resultBody.transform, new Rect(30, 25, 820, 85), "", 46, Ink);
                Text message = Text("Result Message", resultBody.transform, new Rect(30, 125, 820, 60), "", 32, Ink);
                Button action = SolidButton("Continue or Retry", resultBody.transform, new Rect(190, 220, 500, 90), "CHƠI LẠI");
                Text label = action.GetComponentInChildren<Text>();
                Button back = SolidButton("Back to Map", resultBody.transform, new Rect(240, 350, 400, 75), "VỀ BẢN ĐỒ");
                UnityEventTools.AddPersistentListener(action.onClick, run.Continue);
                UnityEventTools.AddPersistentListener(back.onClick, run.ReturnToMap);
                run.Configure(controls.gameObject, resultShade.gameObject, events.GetComponent<EventSystem>(), title, message, label, action);
                run.ConfigureHud(hud);
                controls.gameObject.SetActive(true);
                resultShade.gameObject.SetActive(false);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ChapterRunPrefabPath);
                UpgradeGameplayResults();
                return saved.GetComponent<ChapterRun>();
            }
            finally
            {
                audio = previousAudio;
                Object.DestroyImmediate(root);
            }
        }

        private static Image GameplayArtwork(string name, Transform parent, string key, Vector2 size)
        {
            Image image = Image(name, parent, new Rect(Vector2.zero, size), controlsArt[key]);
            SetArtworkRegions(image, ControlsPath, new[] { 0, (int)image.sprite.rect.width });
            return image;
        }

        private static Button GameplayButton(string name, Transform parent, string key, Vector2 size)
        {
            Button button = ArtworkButton(name, parent, new Rect(Vector2.zero, size), controlsArt[key]);
            Image artwork = button.transform.Find("Artwork").GetComponent<Image>();
            SetArtworkRegions(artwork, ControlsPath, new[] { 0, (int)artwork.sprite.rect.width });
            if (key == "Left" || key == "Right")
                artwork.color = new Color(1, 1, 1, 0.86f);
            if (key == "Jump")
                button.GetComponent<MenuButtonFeedback>().SetJumpSound(
                    AssetDatabase.LoadAssetAtPath<JumpButtonSound>("Assets/_Project/Audio/UI/JumpButtonSound.asset"));
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
        }

        private static Image CenteredPanel(Transform parent, Vector2 size)
        {
            Image panel = Solid("Panel", parent, new Rect(Vector2.zero, size), Cream);
            Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero);
            Outline(panel.gameObject, Ink, new Vector2(5, -5));
            return panel;
        }
    }
}
