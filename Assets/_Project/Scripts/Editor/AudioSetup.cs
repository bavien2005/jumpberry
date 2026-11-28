using System;
using System.Linq;
using System.Collections.Generic;
using PixelAdventure.Audio;
using PixelAdventure.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static class AudioSetup
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Audio/AudioManager.prefab";
        public const string MusicPath = "Assets/_Project/Audio/Music/Jumpberry_Home_Loop_v2.wav";
        private const string UiAudioPath = "Assets/_Project/Audio/UI/";
        private static readonly string[] Names = {
            "HomeMusic", "ButtonPress", "ButtonRelease", "ButtonLocked", "FruitPickup",
            "FruitPickupDouble", "GemPickup", "Hurt", "GameOver", "GameWin"
        };
        private static readonly string[] Paths = {
            MusicPath, UiAudioPath + "ButtonPress.wav", UiAudioPath + "ButtonRelease.wav", UiAudioPath + "ButtonLocked.wav",
            "Assets/_Project/Audio/coins/coin_bright.wav", "Assets/_Project/Audio/coins/coin_double.wav",
            "Assets/_Project/Audio/coins/gem.wav", "Assets/_Project/Audio/hurt.wav",
            "Assets/_Project/Audio/game_over.wav", "Assets/_Project/Audio/level_complete.wav"
        };

        [MenuItem("Tools/Jumpberry/Set Up Audio")]
        public static void Install()
        {
            EnsurePrefab();
            Upgrade("Assets/_Project/Prefabs/UI/HomeMenu.prefab", "HomeMusic", 0.65f);
            Upgrade("Assets/_Project/Prefabs/UI/GameplayUI.prefab", string.Empty, 0.45f);
            AssetDatabase.SaveAssets();
        }

        public static AudioManager Attach(GameObject root, string initialMusic, float effectsVolume)
        {
            AudioManager existing = root.GetComponentInChildren<AudioManager>(true);
            if (existing != null) return existing;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(EnsurePrefab(), root.transform);
            AudioManager manager = instance.GetComponent<AudioManager>();
            var data = new SerializedObject(manager);
            data.FindProperty("playMusicOnStart").stringValue = initialMusic;
            data.FindProperty("effectsVolume").floatValue = effectsVolume;
            data.ApplyModifiedPropertiesWithoutUndo();
            manager.EffectsSource.volume = effectsVolume;
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager.EffectsSource);
            return manager;
        }

        private static GameObject EnsurePrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) return existing;
            for (int index = 0; index < Paths.Length; index++)
            {
                AssetDatabase.ImportAsset(Paths[index], ImportAssetOptions.ForceSynchronousImport);
                var importer = (AudioImporter)AssetImporter.GetAtPath(Paths[index]);
                importer.forceToMono = index > 0 && index <= 3;
                importer.loadInBackground = index == 0;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.preloadAudioData = index != 0;
                settings.loadType = index == 0 ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = index == 0 ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                settings.quality = 0.75f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            var root = new GameObject("AudioManager");
            try
            {
                AudioManager manager = root.AddComponent<AudioManager>();
                AudioSource music = Source(root.transform, "Music", true, 0.45f);
                AudioSource effects = Source(root.transform, "Sound Effects", false, 0.65f);
                var data = new SerializedObject(manager);
                data.FindProperty("musicSource").objectReferenceValue = music;
                data.FindProperty("effectsSource").objectReferenceValue = effects;
                SerializedProperty list = data.FindProperty("sounds");
                list.arraySize = Names.Length;
                for (int index = 0; index < Names.Length; index++)
                {
                    SerializedProperty entry = list.GetArrayElementAtIndex(index);
                    entry.FindPropertyRelative("name").stringValue = Names[index];
                    entry.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Paths[index]);
                    if (entry.FindPropertyRelative("clip").objectReferenceValue == null)
                        throw new InvalidOperationException("Missing sound: " + Paths[index]);
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static AudioSource Source(Transform parent, string name, bool music, float volume)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = music;
            source.spatialBlend = 0;
            source.dopplerLevel = 0;
            source.reverbZoneMix = 0;
            source.ignoreListenerPause = !music;
            source.priority = music ? 128 : 64;
            source.volume = volume;
            return source;
        }

        private static void Upgrade(string path, string initialMusic, float defaultEffectsVolume)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponentInChildren<AudioManager>(true) != null) return;
                AudioSource previous = root.GetComponent<AudioSource>();
                if (previous == null && root.transform.Find("Main Camera") != null)
                    previous = root.transform.Find("Main Camera").GetComponent<AudioSource>();
                float volume = previous != null ? previous.volume : defaultEffectsVolume;
                var untouched = root.GetComponentsInChildren<Component>(true)
                    .Where(item => item != null && !(item is AudioSource) && !(item is MenuButtonFeedback) && !(item is Transform))
                    .ToDictionary(item => item, item => EditorJsonUtility.ToJson(item));
                AudioManager manager = Attach(root, initialMusic, volume);
                foreach (MenuButtonFeedback feedback in root.GetComponentsInChildren<MenuButtonFeedback>(true))
                {
                    var data = new SerializedObject(feedback);
                    data.FindProperty("audioSource").objectReferenceValue = manager.EffectsSource;
                    Bind(data, "pressSound", "pressSoundName", "ButtonPress");
                    Bind(data, "releaseSound", "releaseSoundName", "ButtonRelease");
                    Bind(data, "lockedSound", "lockedSoundName", "ButtonLocked");
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                if (previous != null && previous.clip == null && !previous.playOnAwake)
                    Object.DestroyImmediate(previous);
                foreach (var item in untouched)
                    if (EditorJsonUtility.ToJson(item.Key) != item.Value)
                        throw new InvalidOperationException("Non-audio settings changed: " + item.Key.name);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Bind(SerializedObject data, string clipField, string nameField, string id)
        {
            AudioClip standard = AssetDatabase.LoadAssetAtPath<AudioClip>(UiAudioPath + id + ".wav");
            data.FindProperty(nameField).stringValue = data.FindProperty(clipField).objectReferenceValue == standard
                ? id : string.Empty;
        }
    }

    [CustomPropertyDrawer(typeof(AudioManager.Entry))]
    public sealed class AudioEntryDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(row, property.FindPropertyRelative("name"), new GUIContent("Name"));
            row.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(row, property.FindPropertyRelative("clip"), new GUIContent("Clip"));
            EditorGUI.EndProperty();
        }
    }

    [CustomEditor(typeof(AudioManager))]
    public sealed class AudioManagerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SerializedProperty entries = serializedObject.FindProperty("sounds");
            for (int index = 0; index < entries.arraySize; index++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                string name = entry.FindPropertyRelative("name").stringValue.Trim();
                if (string.IsNullOrEmpty(name))
                    EditorGUILayout.HelpBox("Mục " + (index + 1) + " cần có Name.", MessageType.Warning);
                else if (!names.Add(name))
                    EditorGUILayout.HelpBox("Name bị trùng: " + name, MessageType.Warning);
                if (entry.FindPropertyRelative("clip").objectReferenceValue == null)
                    EditorGUILayout.HelpBox("Chưa gán Clip cho " + (string.IsNullOrEmpty(name) ? "mục " + (index + 1) : name), MessageType.Warning);
            }
            if (Application.isPlaying)
            {
                AudioManager manager = (AudioManager)target;
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Current Music", manager.CurrentMusic ?? "");
                EditorGUILayout.LabelField("Last Sound", manager.LastPlayedSound ?? "");
                Repaint();
            }
        }
    }

}
