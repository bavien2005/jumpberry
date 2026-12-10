using PixelAdventure.Audio;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        public const string RunnerUiPath = UiPrefabsPath + "/RunnerGameplayUI.prefab";
        public static GameObject BuildRunnerUi()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(RunnerUiPath);
            if (existing != null) return existing;
            LoadResultsResources();
            GameObject root = PrefabUtility.LoadPrefabContents(ChapterRunPrefabPath);
            try
            {
                root.name = "Runner Gameplay UI";
                var run = root.GetComponent<ChapterRun>();
                var settings = new SerializedObject(run);
                settings.FindProperty("previewChapterIndex").intValue = 1;
                settings.ApplyModifiedPropertiesWithoutUndo();
                GameplayHud hud = root.GetComponentInChildren<GameplayHud>(true);
                audio = root.GetComponentInChildren<AudioManager>(true).EffectsSource;
                var music = new SerializedObject(root.GetComponentInChildren<AudioManager>(true));
                music.FindProperty("playMusicOnStart").stringValue = "HomeMusic";
                music.FindProperty("musicVolume").floatValue = .22f;
                music.ApplyModifiedPropertiesWithoutUndo();
                hud.left.gameObject.SetActive(false); hud.right.gameObject.SetActive(false);
                hud.stageLabel.text = "CHƯƠNG 2 · MÀN 1";
                hud.fruitLabel.text = "0 / 20";
                Transform safe = hud.transform.Find("Device Safe Area");
                Anchor((RectTransform)hud.fruitLabel.transform.parent, Vector2.one, new Vector2(-132, -20));
                Text distance = Text("Distance Label", safe, new Rect(0, 0, 720, 54), "0 / 400 m", 35, Ink);
                Anchor(distance.rectTransform, new Vector2(.5f, 1), new Vector2(20, -17));
                Image track = Solid("Distance Track", safe, new Rect(0, 0, 720, 32), Ink);
                Anchor(track.rectTransform, new Vector2(.5f, 1), new Vector2(20, -82));
                Outline(track.gameObject, Cream, new Vector2(4, -4));
                Image fill = Image("Distance Fill", track.transform, new Rect(7, 6, 706, 20), greenFill);
                fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fill.fillOrigin = 0; fill.fillAmount = 0;
                var jump = hud.jump.GetComponent<RectTransform>(); jump.sizeDelta = new Vector2(220, 210);
                Anchor(jump, Vector2.zero, new Vector2(42, 36));
                Button slide = SolidButton("Slide", hud.touchControls.transform, new Rect(0, 0, 220, 210), "TRƯỢT");
                Anchor(slide.GetComponent<RectTransform>(), Vector2.right, new Vector2(-42, 36));
                Image visual = slide.transform.Find("Artwork").GetComponent<Image>();
                Object.DestroyImmediate(visual.GetComponent<UnityEngine.UI.Outline>());
                Stretch(visual.rectTransform); visual.rectTransform.pivot = Vector2.one * .5f;
                DecorateFrame(visual, resultFrame, null, new Color32(237, 163, 39, 255), new Vector2(22, 15));
                Text label = slide.GetComponentInChildren<Text>();
                SetRect(label.rectTransform, new Rect(14, 134, 192, 60)); label.fontSize = 38; label.color = Ink;
                RectTransform icon = Rect("Sliding Person Icon", visual.transform, new Rect(24, 34, 172, 93));
                Image head = Image("Head", icon, new Rect(117, 4, 34, 34), AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")); head.color = Ink;
                Solid("Body", icon, new Rect(70, 34, 77, 24), Ink);
                Solid("Back Leg", icon, new Rect(28, 60, 92, 16), Ink);
                Solid("Front Leg", icon, new Rect(111, 58, 55, 16), Ink);
                Solid("Speed 1", icon, new Rect(2, 20, 38, 6), Ink);
                Solid("Speed 2", icon, new Rect(8, 38, 24, 6), Ink);
                hud.slide = slide.gameObject.AddComponent<TouchControl>();
                MatchRunnerSlideFrame(hud);
                // References for the scene's authored RunnerCourse are found by these stable names.
                return PrefabUtility.SaveAsPrefabAsset(root, RunnerUiPath);
            }
            finally { audio = null; PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}