using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PixelAdventure.Editor
{
    /// <summary>Local signed Android builds. Signing credentials stay outside the Unity project.</summary>
    [InitializeOnLoad]
    public static class JumpberryAndroidBuild
    {
        const string PackageName = "com.bavien.jumpberry";
        const string RequestPath = "Logs/AndroidBuild.command";
        const string ResultPath = "Logs/AndroidBuild.result.json";
        static double nextCheck;
        static bool reopening;
        static string SigningFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../SigningKeys/Jumpberry"));
        static JumpberryAndroidBuild() => EditorApplication.update += CheckRequest;

        [Serializable] sealed class Signing
        {
            public string keystorePath;
            public string alias;
            public string storePassword;
            public string keyPassword;
        }
        [Serializable] sealed class Result
        {
            public string status, packageName, version, outputPath, finishedUtc, detail;
            public int versionCode, targetApi, errors, warnings;
            public long bytes;
            public double seconds;
        }

        [MenuItem("Tools/Jumpberry/Android/Build Signed AAB")]
        public static void StartBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Exit Play Mode before building Android.");
            Directory.CreateDirectory("Logs");
            if (EditorSceneManager.GetSceneManagerSetup().Any(s => UnityEngine.SceneManagement.SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save edited scenes before building; no scene edits were discarded.");
            if (Application.dataPath.Any(c => c > 127))
            {
                string alias = Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName, "Jumpberry-Android");
                if (!Directory.Exists(alias))
                    throw new DirectoryNotFoundException("Android tools require an ASCII project path. Missing project junction: " + alias);
                reopening = true;
                File.WriteAllText(RequestPath, "start");
                WriteStatus("ReopeningAsciiPath", "Keeping original project files; reopening through " + alias);
                EditorApplication.delayCall += () => EditorApplication.OpenProject(alias, "-logFile", Path.Combine(alias, "Logs/AndroidEditor.log"));
                return;
            }
            ConfigureFirstRelease();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                File.WriteAllText(RequestPath, "build");
                WriteStatus("SwitchingToAndroid", "Importing assets for Android.");
                if (!EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Unity could not switch to Android.");
                return;
            }
            Build();
        }

        static void CheckRequest()
        {
            if (reopening || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer || !File.Exists(RequestPath)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string command = File.ReadAllText(RequestPath).Trim();
            if (command == "build" && EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) return;
            File.Delete(RequestPath);
            try
            {
                if (command == "start") StartBuild();
                else if (command == "build") Build();
            }
            catch (Exception e) { WriteStatus("Failed", e.Message); Debug.LogException(e); }
        }

        static void ConfigureFirstRelease()
        {
            var signing = ReadSigning();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            if (PlayerSettings.bundleVersion == "1.0" && PlayerSettings.Android.bundleVersionCode == 1)
                PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = signing.keystorePath;
            PlayerSettings.Android.keyaliasName = signing.alias;
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;
            AssetDatabase.SaveAssets();
        }

        static Signing ReadSigning()
        {
            string path = Path.Combine(SigningFolder, "jumpberry-signing.json");
            if (!File.Exists(path)) throw new FileNotFoundException("Jumpberry signing credentials not found outside the project.", path);
            Signing signing = JsonUtility.FromJson<Signing>(File.ReadAllText(path));
            if (signing == null || !File.Exists(signing.keystorePath) || string.IsNullOrEmpty(signing.alias)
                || string.IsNullOrEmpty(signing.storePassword) || string.IsNullOrEmpty(signing.keyPassword))
                throw new InvalidOperationException("Incomplete Jumpberry signing configuration.");
            return signing;
        }

        static void Build()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || Path.GetFileNameWithoutExtension(scenes[0]) != "Home" || scenes.Any(s => !File.Exists(s)))
                throw new InvalidOperationException("Build requires Home first and all enabled scenes present.");
            ConfigureFirstRelease();
            string directory = "Builds/Android";
            Directory.CreateDirectory(directory);
            string output = Path.GetFullPath(Path.Combine(directory, $"Jumpberry-{PlayerSettings.bundleVersion}-vc{PlayerSettings.Android.bundleVersionCode}.aab"));
            if (File.Exists(output))
                output = Path.Combine(Path.GetDirectoryName(output), Path.GetFileNameWithoutExtension(output) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".aab");
            Signing signing = ReadSigning();
            try
            {
                PlayerSettings.Android.keystorePass = signing.storePassword;
                PlayerSettings.Android.keyaliasPass = signing.keyPassword;
                WriteStatus("Building", output);
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                });
                var summary = report.summary;
                var result = new Result
                {
                    status = summary.result.ToString(), packageName = PackageName,
                    version = PlayerSettings.bundleVersion, versionCode = PlayerSettings.Android.bundleVersionCode,
                    targetApi = (int)PlayerSettings.Android.targetSdkVersion, outputPath = output,
                    bytes = (long)summary.totalSize, seconds = summary.totalTime.TotalSeconds,
                    errors = (int)summary.totalErrors, warnings = (int)summary.totalWarnings,
                    finishedUtc = DateTime.UtcNow.ToString("O"),
                    detail = string.Join("\n", report.steps.SelectMany(s => s.messages)
                        .Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content).Take(12))
                };
                File.WriteAllText(ResultPath, JsonUtility.ToJson(result, true));
                if (summary.result != BuildResult.Succeeded) Debug.LogError("Jumpberry AAB build failed. See " + ResultPath);
                else Debug.Log("Jumpberry signed AAB ready: " + output);
            }
            finally
            {
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                signing.storePassword = signing.keyPassword = null;
            }
        }

        static void WriteStatus(string state, string detail)
        {
            File.WriteAllText(ResultPath, JsonUtility.ToJson(new Result
            {
                status = state, packageName = PackageName, version = PlayerSettings.bundleVersion,
                versionCode = PlayerSettings.Android.bundleVersionCode,
                targetApi = (int)PlayerSettings.Android.targetSdkVersion,
                finishedUtc = DateTime.UtcNow.ToString("O"), detail = detail
            }, true));
        }
    }
}