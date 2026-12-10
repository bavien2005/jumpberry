using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PixelAdventure.Gameplay;
using PixelAdventure.Services;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PixelAdventure.Editor
{
    [CustomEditor(typeof(JumpberryRemoteConfig))]
    public sealed class JumpberryRemoteConfigInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var manager = (JumpberryRemoteConfig)target;
            string source = manager.Settings != null && !manager.Settings.FetchInEditor
                ? "Unity Play Mode uses the shared chapter settings and authored UI prefabs. Enable Fetch In Editor in FirebaseRemoteConfigSettings to test cloud overrides."
                : "Firebase overrides apply when entering a level. Missing cloud values use Inspector defaults.";
            EditorGUILayout.HelpBox(source, MessageType.Info);
            if (!Application.isPlaying) return;
            EditorGUILayout.LabelField("Status", manager.Status);
            EditorGUILayout.LabelField("Firebase project", manager.ProjectId);
            EditorGUILayout.LabelField("Last fetch UTC", manager.LastFetchUtc);
            EditorGUILayout.LabelField("Valid remote values", manager.RemoteValueCount.ToString());
            foreach (var parameter in JumpberryRemoteParameters.Floats)
                if (manager.TryGetFloat(parameter.Key, out float value))
                    EditorGUILayout.LabelField(parameter.Key, value.ToString(CultureInfo.InvariantCulture));
            foreach (string key in JumpberryRemoteParameters.Booleans)
                if (manager.TryGetBool(key, out bool value))
                    EditorGUILayout.LabelField(key, value ? "true" : "false");
            using (new EditorGUI.DisabledScope(manager.IsBusy || !manager.IsInitialized))
                if (GUILayout.Button("Fetch Now (test; applies next level)")) _ = manager.FetchAsync(true);
        }
    }

    [CustomEditor(typeof(FirebaseRemoteConfigSettings))]
    public sealed class FirebaseRemoteConfigSettingsInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Fetch In Editor is off by default so Unity Play Mode uses the shared chapter settings and authored UI prefabs. Enable it only when testing Firebase in the Editor. Android/iOS use Remote Config independently of this switch.", MessageType.Info);
            if (GUILayout.Button("Export Firebase Remote Config Template"))
            {
                string path = EditorUtility.SaveFilePanel("Export Remote Config", "Firebase", "remote-config-template", "json");
                if (!string.IsNullOrEmpty(path)) JumpberryFirebaseSetup.ExportTemplate((FirebaseRemoteConfigSettings)target, path);
            }
        }
    }

    public sealed class JumpberryFirebaseBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            var settings = AssetDatabase.LoadAssetAtPath<FirebaseRemoteConfigSettings>(JumpberryFirebaseSetup.SettingsPath);
            if (settings == null || !settings.EnableRemoteConfig) return;
            string problem = JumpberryFirebaseSetup.ConfigurationProblem(settings);
            if (!string.IsNullOrEmpty(problem)) throw new BuildFailedException(problem);
        }
    }

    public static class JumpberryFirebaseSetup
    {
        public const string SettingsPath = "Assets/_Project/Settings/FirebaseRemoteConfigSettings.asset";
        private const string ExpectedPackage = "com.bavien.jumpberry";
        [Serializable] private sealed class ConfigFile { public ProjectInfo project_info; public Client[] client; }
        [Serializable] private sealed class ProjectInfo { public string project_id; }
        [Serializable] private sealed class Client { public ClientInfo client_info; }
        [Serializable] private sealed class ClientInfo { public AndroidInfo android_client_info; }
        [Serializable] private sealed class AndroidInfo { public string package_name; }

        public static string ConfigurationProblem(FirebaseRemoteConfigSettings settings)
        {
            string path = "Assets/google-services.json";
            if (!File.Exists(path)) return "Add Jumpberry's google-services.json to Assets before building the Firebase-enabled Android app.";
            try
            {
                ConfigFile file = JsonUtility.FromJson<ConfigFile>(File.ReadAllText(path));
                if (file?.project_info == null || string.IsNullOrEmpty(file.project_info.project_id)
                    || file.client == null || !file.client.Any(client => client?.client_info?.android_client_info?.package_name == ExpectedPackage))
                    return "google-services.json must contain the Android app com.bavien.jumpberry.";
                if (file.project_info.project_id == "blokki-pop") return "Use the separate Jumpberry Firebase project, not Blokki Pop.";
                if (!string.IsNullOrEmpty(settings.ExpectedProjectId) && settings.ExpectedProjectId != file.project_info.project_id)
                    return "Expected Project Id does not match google-services.json.";
                return null;
            }
            catch (Exception) { return "google-services.json could not be read as a Firebase Android configuration file."; }
        }

        [MenuItem("Tools/Jumpberry/Firebase/Select Settings")]
        public static void SelectSettings()
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<FirebaseRemoteConfigSettings>(SettingsPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("Tools/Jumpberry/Firebase/Export Remote Config Template")]
        public static void ExportDefaultTemplate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FirebaseRemoteConfigSettings>(SettingsPath);
            ExportTemplate(settings, "Firebase/remote-config-template.json");
        }

        public static void ExportTemplate(FirebaseRemoteConfigSettings settings, string path)
        {
            if (settings == null) throw new InvalidOperationException("Missing Firebase Remote Config Settings asset.");
            var defaults = JumpberryRemoteParameters.Defaults(settings.Chapter1Movement, settings.Chapter2Movement);
            var text = new StringBuilder("{\n  \"conditions\": [],\n  \"parameters\": {\n");
            int count = 0;
            foreach (var pair in defaults)
            {
                if (count++ > 0) text.Append(",\n");
                string value = pair.Value is bool flag ? (flag ? "true" : "false") : Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                text.Append("    \"").Append(pair.Key).Append("\": {\"defaultValue\": {\"value\": \"")
                    .Append(value).Append("\"}, \"valueType\": \"").Append(pair.Value is bool ? "BOOLEAN" : "NUMBER").Append("\"}");
            }
            text.Append("\n  },\n  \"parameterGroups\": {},\n  \"version\": {\"description\": \"Jumpberry gameplay and controls defaults\"}\n}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(path, text.ToString());
            Debug.Log("[Jumpberry] Exported Firebase Remote Config template: " + path);
        }

        [MenuItem("Tools/Jumpberry/Firebase/Validate Local Setup")]
        public static void ValidateLocalSetup()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FirebaseRemoteConfigSettings>(SettingsPath);
            if (settings == null || settings.Chapter1Movement == null) throw new InvalidOperationException("Missing settings references.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Services/FirebaseManager.prefab");
            if (prefab == null || prefab.GetComponent<JumpberryRemoteConfig>().Settings != settings)
                throw new InvalidOperationException("Missing FirebaseManager prefab settings reference.");
            var ui = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameplayUI.prefab");
            var binding = ui.GetComponentInChildren<RemoteGameplayControls>(true);
            if (binding == null) throw new InvalidOperationException("Missing authored RemoteGameplayControls.");
            var fields = new SerializedObject(binding);
            foreach (string field in new[] { "left", "right", "jump" })
                if (fields.FindProperty(field).objectReferenceValue == null) throw new InvalidOperationException("Missing button: " + field);
            foreach (var rule in JumpberryRemoteParameters.Floats)
            {
                if (!rule.TryValidate(rule.Minimum, out _) || !rule.TryValidate(rule.Maximum, out _)
                    || rule.TryValidate(double.NaN, out _) || rule.TryValidate(double.PositiveInfinity, out _)
                    || rule.TryValidate(rule.Minimum - 1, out _) || rule.TryValidate(rule.Maximum + 1, out _))
                    throw new InvalidOperationException("Invalid number validation for " + rule.Key);
            }
            string problem = ConfigurationProblem(settings);
            string message = "PASS: SDK compilation, serialized settings/prefab/button references and numeric validation.\n";
            message += string.IsNullOrEmpty(problem) ? "Firebase Android registration file is valid. Live fetching still requires a device/Console check.\n" : "PENDING: " + problem + "\n";
            Directory.CreateDirectory("Logs/FirebaseRemoteConfig");
            File.WriteAllText("Logs/FirebaseRemoteConfig/LocalValidation.result", message);
            Debug.Log("[Jumpberry] " + message);
        }
    }
}
