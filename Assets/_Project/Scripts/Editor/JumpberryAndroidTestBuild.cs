using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace PixelAdventure.Editor
{
    [InitializeOnLoad]
    public static class JumpberryAndroidTestBuild
    {
        internal const string TestPackage = "com.bavien.jumpberry.test";
        internal const string TestName = "Jumpberry Test";
        private const string RequestPath = "Logs/AndroidTestBuild.command";
        private const string ResultPath = "Logs/AndroidTestBuild.result.json";
        private const string ApkPath = "Builds/Android/Test/Jumpberry-Test.apk";
        private static double nextCheck;
        private static bool reopening;
        internal static bool IsTestBuild { get; private set; }

        [Serializable]
        private sealed class Result
        {
            public string status, packageName, outputPath, detail, finishedUtc;
            public double seconds;
        }

        static JumpberryAndroidTestBuild() => EditorApplication.update += CheckRequest;

        [MenuItem("Tools/Jumpberry/Android/Build And Run Test APK (USB)")]
        public static void StartBuild()
        {
            EnsureReady();
            Directory.CreateDirectory("Logs");
            if (Application.dataPath.Any(c => c > 127))
            {
                string alias = Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName, "Jumpberry-Android");
                if (!Directory.Exists(alias))
                    throw new DirectoryNotFoundException("Missing Android project junction: " + alias);
                reopening = true;
                File.WriteAllText(RequestPath, "build");
                WriteStatus("ReopeningAsciiPath", "Opening the Android project path.");
                EditorApplication.delayCall += () =>
                    EditorApplication.OpenProject(alias, "-logFile", Path.Combine(alias, "Logs/AndroidEditor.log"));
                return;
            }
            BuildAndRun();
        }

        private static void CheckRequest()
        {
            if (reopening || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer
                || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(RequestPath)) return;
            string command = File.ReadAllText(RequestPath).Trim();
            File.Delete(RequestPath);
            try
            {
                if (command == "start") StartBuild();
                else if (command == "build") BuildAndRun();
            }
            catch (Exception error)
            {
                WriteStatus("Failed", error.Message);
                Debug.LogException(error);
            }
        }

        private static void EnsureReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Exit Play Mode and wait for any current build to finish.");
            if (EditorSceneManager.GetSceneManagerSetup().Any(s =>
                UnityEngine.SceneManagement.SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save your edited scenes before building the test APK.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Select Android in File > Build Profiles first.");
        }

        private static void BuildAndRun()
        {
            EnsureReady();
            string serial = ConnectedDevice();
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || Path.GetFileNameWithoutExtension(scenes[0]) != "Home"
                || scenes.Any(s => !File.Exists(s)))
                throw new InvalidOperationException("The enabled build scenes must start with Home.");
            string registrationProblem = JumpberryFirebaseSetup.ConfigurationProblem(
                AssetDatabase.LoadAssetAtPath<PixelAdventure.Services.FirebaseRemoteConfigSettings>(
                    JumpberryFirebaseSetup.SettingsPath));
            if (!string.IsNullOrEmpty(registrationProblem))
                throw new InvalidOperationException(registrationProblem);

            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool customKey = PlayerSettings.Android.useCustomKeystore;
            bool development = EditorUserBuildSettings.development;
            bool debugging = EditorUserBuildSettings.allowDebugging;
            bool profiler = EditorUserBuildSettings.connectProfiler;
            string output = Path.GetFullPath(ApkPath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            try
            {
                IsTestBuild = true;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.development = false;
                EditorUserBuildSettings.allowDebugging = false;
                EditorUserBuildSettings.connectProfiler = false;
                PlayerSettings.Android.useCustomKeystore = false;
                WriteStatus("Building", "Building " + TestName + " for the connected Android device.");
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    locationPathName = output,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Test APK build ended with " + report.summary.result
                        + ". See the Unity Console for build errors.");
                WriteStatus("Installing", "Test APK built; installing on the USB device.", report.summary.totalTime.TotalSeconds);
                InstallAndLaunch(serial, output);
                WriteStatus("Succeeded", TestName + " installed and opened.", report.summary.totalTime.TotalSeconds);
                Debug.Log("[Jumpberry] Test APK installed: " + output);
            }
            catch (Exception error)
            {
                WriteStatus("Failed", error.Message);
                throw;
            }
            finally
            {
                IsTestBuild = false;
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
                EditorUserBuildSettings.development = development;
                EditorUserBuildSettings.allowDebugging = debugging;
                EditorUserBuildSettings.connectProfiler = profiler;
                PlayerSettings.Android.useCustomKeystore = customKey;
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tools/Jumpberry/Android/Install Existing Test APK (USB)")]
        public static void InstallExisting()
        {
            string output = Path.GetFullPath(ApkPath);
            if (!File.Exists(output)) throw new FileNotFoundException("Build the test APK first.", output);
            InstallAndLaunch(ConnectedDevice(), output);
            WriteStatus("Succeeded", TestName + " installed and opened.");
        }

        private static string AdbPath => Path.Combine(AndroidExternalToolsSettings.sdkRootPath,
            "platform-tools", Application.platform == RuntimePlatform.WindowsEditor ? "adb.exe" : "adb");

        private static string ConnectedDevice()
        {
            string result = Adb(30, "devices");
            string[] devices = result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => Regex.Match(line, @"^(\S+)\s+device$"))
                .Where(match => match.Success).Select(match => match.Groups[1].Value).ToArray();
            if (devices.Length != 1)
                throw new InvalidOperationException("Connect one Android device by USB and allow USB debugging. Ready devices: "
                    + devices.Length);
            return devices[0];
        }

        private static void InstallAndLaunch(string serial, string output)
        {
            // The APK has its own application ID, so all installs target the same test app.
            string install = Adb(180, "-s", serial, "install", "-r", output);
            if (!install.Contains("Success"))
                throw new InvalidOperationException("Could not install the test APK: " + install);
            string resolved = Adb(30, "-s", serial, "shell", "cmd", "package", "resolve-activity",
                "--brief", TestPackage);
            string component = resolved.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .LastOrDefault(line => line.Trim().StartsWith(TestPackage + "/", StringComparison.Ordinal));
            if (component == null) throw new InvalidOperationException("Test APK installed, but its launcher activity was not found.");
            string launch = Adb(45, "-s", serial, "shell", "am", "start", "-W", "-n", component.Trim());
            if (!launch.Contains("Status: ok"))
                throw new InvalidOperationException("Test APK installed, but could not open: " + launch);
        }

        private static string Adb(int timeoutSeconds, params string[] arguments)
        {
            if (!File.Exists(AdbPath)) throw new FileNotFoundException("Android SDK adb was not found.", AdbPath);
            var start = new ProcessStartInfo
            {
                FileName = AdbPath,
                Arguments = string.Join(" ", arguments.Select(arg => "\"" + arg.Replace("\"", "\\\"") + "\"")),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var process = Process.Start(start))
            {
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(timeoutSeconds * 1000))
                {
                    process.Kill();
                    throw new TimeoutException("ADB timed out. Check the USB connection.");
                }
                string text = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
                if (process.ExitCode != 0) throw new InvalidOperationException("ADB failed: " + text);
                return text;
            }
        }

        private static void WriteStatus(string status, string detail, double seconds = 0)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ResultPath, JsonUtility.ToJson(new Result
            {
                status = status,
                packageName = TestPackage,
                outputPath = Path.GetFullPath(ApkPath),
                detail = detail,
                seconds = seconds,
                finishedUtc = DateTime.UtcNow.ToString("O")
            }, true));
        }
    }

    public sealed class JumpberryTestAndroidProject : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string launcher = Path.Combine(Directory.GetParent(path).FullName, "launcher");
            string gradlePath = Path.Combine(launcher, "build.gradle");
            string manifestPath = Path.Combine(launcher, "src/main/AndroidManifest.xml");
            string gradle = File.ReadAllText(gradlePath);
            var id = new Regex(@"(?m)^(\s*applicationId\s+)([""'])([^""']+)\2");
            if (id.Matches(gradle).Count != 1)
                throw new BuildFailedException("Could not locate the launcher applicationId for the test APK.");

            bool test = JumpberryAndroidTestBuild.IsTestBuild;
            string targetId = test ? JumpberryAndroidTestBuild.TestPackage
                : PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            // Firebase resources are generated from the registered production client first.
            // This local-only APK reuses that Firebase configuration and gets a separate install ID.
            string updated = id.Replace(gradle, m => m.Groups[1].Value + "\"" + targetId + "\"");
            if (updated != gradle) File.WriteAllText(gradlePath, updated);

            var manifest = new System.Xml.XmlDocument();
            manifest.Load(manifestPath);
            var application = (System.Xml.XmlElement)manifest.SelectSingleNode("/manifest/application");
            if (application == null) throw new BuildFailedException("Missing Android application manifest.");
            const string android = "http://schemas.android.com/apk/res/android";
            string label = test ? JumpberryAndroidTestBuild.TestName : "@string/app_name";
            application.SetAttribute("label", android, label);
            manifest.Save(manifestPath);
        }
    }
}

