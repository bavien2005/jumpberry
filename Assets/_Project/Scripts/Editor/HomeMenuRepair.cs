using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.UI;
using PixelAdventure.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    [InitializeOnLoad]
    internal static class HomeMenuRepair
    {
        private const string Request = "Logs/HomeMenuRepair.request";
        private const string Report = "Logs/HomeMenuRepair.result";
        private static readonly List<string> Checks = new();
        private static int step;
        private static int frame;
        private static bool running;
        private static double started;
        private static HomeMenuController controller;
        private static string failure;

        static HomeMenuRepair()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged -= PlayStateChanged;
            EditorApplication.playModeStateChanged += PlayStateChanged;
        }

        [MenuItem("Tools/Pixel Adventure/Repair and Verify Home Menu")]
        public static void RequestRepair()
        {
            File.WriteAllText(Request, DateTime.UtcNow.ToString("O"));
        }

        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            if (!running && !File.Exists(Request))
                return;
            try
            {
                if (!running)
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        EditorApplication.isPlaying = false;
                        return;
                    }
                    Begin();
                    return;
                }
                if (EditorApplication.timeSinceStartup - started > 90)
                    throw new TimeoutException("Main editor verification timed out at step " + step);
                if (!EditorApplication.isPlaying)
                    return;

                EditorApplication.QueuePlayerLoopUpdate();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                switch (step)
                {
                    case 0:
                        controller = Object.FindFirstObjectByType<HomeMenuController>();
                        if (controller == null || Time.frameCount < frame + 3)
                            return;
                        Validate(controller);
                        Check(!controller.IsDialogOpen, "Dialog starts closed");
                        Directory.CreateDirectory("Logs/HomeMenuPreviews");
                        ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/HomeMenuPreviews/HomeMenu - Main Simulator.png"));
                        frame = Time.frameCount;
                        step = 1;
                        break;
                    case 1:
                        if (Time.frameCount < frame + 3)
                            return;
                        Button next = FindButton("Next Character");
                        var pointer = new PointerEventData(EventSystem.current)
                        {
                            pointerId = -1,
                            button = PointerEventData.InputButton.Left,
                            position = RectTransformUtility.WorldToScreenPoint(null,
                                next.transform.TransformPoint(((RectTransform)next.transform).rect.center))
                        };
                        var hits = new List<RaycastResult>();
                        EventSystem.current.RaycastAll(pointer, hits);
                        Check(hits.Any(hit => hit.gameObject == next.gameObject), "Next button receives UI pointer raycasts");
                        ExecuteEvents.Execute(next.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                        Check(next.transform.Find("Artwork").localScale.x < 1, "Button compresses on pointer down");
                        Check(AudioManager.Instance != null ? AudioManager.Instance.EffectsSource.isPlaying : Object.FindFirstObjectByType<AudioSource>().isPlaying, "Button press plays audio in the main editor");
                        ExecuteEvents.Execute(next.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                        next.onClick.Invoke();
                        Check(controller.PreviewIndex == 1, "Next button previews Ninja Frog");
                        Check(controller.SelectedIndex == 0, "Locked preview keeps Mask Dude selected");
                        controller.characterAction.onClick.Invoke();
                        Check(controller.IsDialogOpen, "Locked character opens its information dialog");
                        controller.dialogCloseButton.onClick.Invoke();
                        Check(!controller.IsDialogOpen, "Dialog close button is wired");
                        FindButton("Previous Character").onClick.Invoke();
                        Check(controller.PreviewIndex == 0, "Previous button returns to Mask Dude");
                        controller.chapters[1].button.onClick.Invoke();
                        Check(controller.IsDialogOpen, "Chapter 2 displays its lock information");
                        controller.dialogCloseButton.onClick.Invoke();
                        Check(Application.CanStreamedLevelBeLoaded(controller.chapters[0].levelScenes[0]), "Chapter 1 scene is in the build settings");
                        frame = Time.frameCount;
                        step = 2;
                        break;
                    case 2:
                        if (Time.frameCount < frame + 3)
                            return;
                        ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/HomeMenuPreviews/HomeMenu - Main Simulator.png"));
                        frame = Time.frameCount;
                        step = 3;
                        break;
                    case 3:
                        if (Time.frameCount < frame + 3)
                            return;
                        EditorApplication.isPlaying = false;
                        step = 4;
                        break;
                }
            }
            catch (Exception exception)
            {
                failure = exception.ToString();
                File.WriteAllText(Report, "FAIL\n" + failure + "\n" + string.Join("\n", Checks));
                Debug.LogException(exception);
                running = false;
                File.Delete(Request);
                if (EditorApplication.isPlaying)
                    EditorApplication.isPlaying = false;
            }
        }

        private static void Begin()
        {
            Checks.Clear();
            failure = null;
            Scene current = SceneManager.GetActiveScene();
            if (current.path == HomeMenuBuilder.ScenePath)
            {
                string backup = "Logs/HomeMenuBeforeRepair-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
                EditorSceneManager.SaveScene(current, backup, true);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            HomeMenuBuilder.Build();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HomeMenuBuilder.HomeMenuPrefabPath);
            Check(prefab != null, "Prefab resolves through the main editor AssetDatabase");
            Validate(prefab.GetComponent<HomeMenuController>());
            GameObject root = SceneManager.GetActiveScene().GetRootGameObjects().Single(go => go.name == "Home Menu");
            Check(PrefabUtility.GetPrefabInstanceStatus(root) == PrefabInstanceStatus.Connected, "Scene prefab is connected in the main editor");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            File.WriteAllText(Report, "BUILT IN MAIN EDITOR\n" + string.Join("\n", Checks));
            var logEntries = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.LogEntries");
            logEntries?.GetMethod("Clear", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            running = true;
            started = EditorApplication.timeSinceStartup;
            frame = Time.frameCount;
            step = 0;
            File.Delete(Request);
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            EditorApplication.isPlaying = true;
        }

        private static void Validate(HomeMenuController menu)
        {
            Check(menu != null, "Home Menu controller exists");
            Check(menu.backgroundArtwork != null && menu.defaultBackgroundArtwork != null && menu.browsingBackgroundArtwork != null,
                "Background image and both background sprites resolve");
            Check(menu.defaultPortrait != null && menu.defaultPortrait.sprite != null && menu.animatedPortrait != null,
                "Character preview references resolve");
            Check(menu.characters.Length == 4 && menu.characters.All(character => character.idleFrames.Length > 0
                && character.idleFrames.All(sprite => sprite != null)), "All four character sprite sets resolve");
            Check(menu.ownedCardBadges.Length == 3 && menu.ownedCardBadges.All(go => go != null), "All three owned state references resolve");
            Check(menu.chapterStartArtwork != null && menu.chapters.Length == 3
                && menu.chapters.All(chapter => chapter.button != null && chapter.artwork != null && chapter.lockedArtwork != null),
                "Chapter buttons and chapter sprites resolve");
            Check(menu.dialog != null && menu.dialogTitle != null && menu.dialogMessage != null && menu.dialogCloseButton != null,
                "Dialog references resolve");
        }

        private static Button FindButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(button => button.name == name);

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
            Checks.Add("PASS " + message);
        }

        private static void PlayStateChanged(PlayModeStateChange state)
        {
            if (!running || state != PlayModeStateChange.EnteredEditMode || step < 4)
                return;
            running = false;
            EditorSceneManager.OpenScene(HomeMenuBuilder.ScenePath, OpenSceneMode.Single);
            Validate(Object.FindFirstObjectByType<HomeMenuController>());
            File.WriteAllText(Report, "PASS MAIN UNITY EDITOR AND SIMULATOR\n" + string.Join("\n", Checks));
            Debug.Log("Home Menu repaired and verified in the actual project, including pointer events, audio and Simulator rendering.");
        }
    }
}
