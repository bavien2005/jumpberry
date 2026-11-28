using System.Linq;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Editor
{
    [CustomEditor(typeof(HomeMenuController))]
    public sealed class HomeMenuControllerInspector : UnityEditor.Editor
    {
        private int chapter;
        private int completed = 2;
        private int selected = 1;

        public override void OnInspectorGUI()
        {
            DrawEditorPreview();
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        private void DrawEditorPreview()
        {
            if (Application.isPlaying)
                return;
            HomeMenuController controller = (HomeMenuController)target;
            if (controller.chapterMap == null || controller.chapters == null || controller.chapters.Length == 0)
                return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Xem trước giao diện", EditorStyles.boldLabel);
            chapter = EditorGUILayout.IntSlider("Chương", chapter + 1, 1, controller.chapters.Length) - 1;
            int count = controller.chapters[chapter].levelScenes.Length;
            completed = EditorGUILayout.IntSlider("Số màn đã qua", completed, 0, count);
            selected = EditorGUILayout.IntSlider("Màn đang chọn", selected + 1, 1, Mathf.Max(1, Mathf.Min(completed + 1, count))) - 1;
            if (GUILayout.Button("Xem trước chọn màn"))
            {
                RecordPreview(controller);
                bool[] available = HomeMenuBuilder.PreviewAvailableLevels(controller.chapters[chapter].levelScenes);
                controller.chapterMap.Show(chapter, completed, count, available,
                    controller.characters[0], controller.characters[chapter + 1]);
                controller.chapterMap.SelectLevel(selected);
                controller.homePage.SetActive(false);
                RebuildPreview(controller);
                RecordPrefabOverrides(controller);
            }
            if (GUILayout.Button("Xem trước trang chủ"))
            {
                RecordPreview(controller);
                controller.chapterMap.gameObject.SetActive(false);
                controller.homePage.SetActive(true);
                RecordPrefabOverrides(controller);
            }
        }

        private static void RecordPreview(HomeMenuController controller)
        {
            Object[] objects = controller.chapterMap.GetComponentsInChildren<Component>(true)
                .Cast<Object>().Concat(controller.chapterMap.GetComponentsInChildren<Transform>(true)
                    .Select(child => (Object)child.gameObject)).Append(controller.homePage).ToArray();
            Undo.RegisterCompleteObjectUndo(objects, "Preview chapter menu");
        }

        private static void RebuildPreview(HomeMenuController controller)
        {
            foreach (HorizontalLayoutGroup group in controller.chapterMap.GetComponentsInChildren<HorizontalLayoutGroup>(true))
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
            SceneView.RepaintAll();
        }

        private static void RecordPrefabOverrides(HomeMenuController controller)
        {
            foreach (Transform child in controller.chapterMap.GetComponentsInChildren<Transform>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(child))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
                    foreach (Graphic graphic in child.GetComponents<Graphic>())
                        PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
                }
            }
            if (PrefabUtility.IsPartOfPrefabInstance(controller.homePage))
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller.homePage);
            if (controller.gameObject.scene.IsValid())
                EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        }
    }
}
