using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Firebase;
using Firebase.RemoteConfig;
using PixelAdventure.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelAdventure.Services
{
    [DefaultExecutionOrder(-200), DisallowMultipleComponent]
    public sealed class JumpberryRemoteConfig : MonoBehaviour
    {
        [SerializeField] private FirebaseRemoteConfigSettings settings;
        private FirebaseRemoteConfig remote;
        private Dictionary<string, float> values = new Dictionary<string, float>();
        private Dictionary<string, bool> booleanValues = new Dictionary<string, bool>();
        private bool initialized;
        private bool busy;
        private bool listening;
        private volatile bool updatePending;

        public static JumpberryRemoteConfig Instance { get; private set; }
        public FirebaseRemoteConfigSettings Settings => settings;
        public string Status { get; private set; } = "Not started";
        public string ProjectId { get; private set; } = "";
        public bool UseRemoteValues => settings != null && settings.EnableRemoteConfig
            && (!Application.isEditor || settings.FetchInEditor);
        public bool IsBusy => busy;
        public bool IsInitialized => initialized;
        public int RemoteValueCount => values.Count + booleanValues.Count;
        public string LastFetchUtc { get; private set; } = "";
        private bool IsCurrent => this != null && Instance == this && Application.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private async void Start()
        {
            if (Instance == this) await InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            if (settings == null || !settings.EnableRemoteConfig)
            { Status = "Disabled; using Inspector defaults"; return; }
#if UNITY_EDITOR
            if (!settings.FetchInEditor) { Status = "Editor fetching disabled"; return; }
            if (!File.Exists(Path.Combine(Application.dataPath, "google-services.json")))
            { Status = "Missing Jumpberry Assets/google-services.json; using Inspector defaults"; return; }
#elif !UNITY_ANDROID && !UNITY_IOS
            Status = "Firebase Remote Config is enabled for Android/iOS only";
            return;
#endif
            busy = true;
            try
            {
                Status = "Checking Firebase dependencies";
                Debug.Log("[Jumpberry Remote Config] Starting Firebase for " + Application.identifier, this);
                DependencyStatus dependencies = await JumpberryFirebaseStartup.EnsureAsync();
                if (!IsCurrent) return;
                if (dependencies != DependencyStatus.Available)
                {
                    ReportFailure("Firebase unavailable (" + dependencies + "); using Inspector defaults");
                    return;
                }
                ProjectId = FirebaseApp.DefaultInstance.Options.ProjectId;
                if (!string.IsNullOrEmpty(settings.ExpectedProjectId) && ProjectId != settings.ExpectedProjectId)
                {
                    ReportFailure("Firebase project does not match Expected Project Id; using Inspector defaults");
                    return;
                }
                remote = FirebaseRemoteConfig.DefaultInstance;
                // Firebase 14.2 converts the never-fetched Android timestamp to DateTime
                // in EnsureInitializedAsync, which throws before the first fetch. The
                // awaited settings/defaults/cache operations below initialize their own state.
                Status = "Setting Firebase fetch interval";
                await remote.SetConfigSettingsAsync(new ConfigSettings
                {
                    FetchTimeoutInMilliseconds = (ulong)settings.FetchTimeoutSeconds * 1000,
                    MinimumFetchIntervalInMilliseconds = (ulong)settings.FetchIntervalSeconds * 1000
                });
                if (!IsCurrent) return;
                Status = "Setting Firebase defaults";
                await remote.SetDefaultsAsync(JumpberryRemoteParameters.Defaults(settings.Chapter1Movement, settings.Chapter2Movement));
                if (!IsCurrent) return;
                await remote.ActivateAsync();
                if (!IsCurrent) return;
                ReadValues();
                initialized = true;
                if (!Application.isEditor && settings.ListenForRealtimeUpdates)
                {
                    remote.OnConfigUpdateListener += ConfigUpdated;
                    listening = true;
                }
                Status = "Cached configuration ready";
                LogSnapshot("Startup cache");
            }
            catch (Exception exception)
            {
                if (IsCurrent) ReportFailure(Status + " failed (" + DescribeError(exception)
                    + "); retaining available configuration");
            }
            finally { if (this != null) busy = false; }
            if (IsCurrent && initialized) await FetchAsync(false);
        }

        public async Task FetchAsync(bool force)
        {
            if (!IsCurrent || busy || !initialized || !UseRemoteValues) return;
            busy = true;
            try
            {
                Status = "Fetching; active levels keep their current settings";
                await remote.FetchAsync(force ? TimeSpan.Zero : TimeSpan.FromSeconds(settings.FetchIntervalSeconds));
                if (!IsCurrent) return;
                ConfigInfo info = remote.Info;
                if (info.LastFetchStatus != LastFetchStatus.Success)
                {
                    ReportFailure("Fetch status: " + info.LastFetchStatus + "; retaining last valid configuration");
                    return;
                }
                await remote.ActivateAsync();
                if (!IsCurrent) return;
                ReadValues();
                string fetchUtc = info.FetchTime.ToUniversalTime().ToString("u");
                if (LastFetchUtc != fetchUtc)
                {
                    LastFetchUtc = fetchUtc;
                    LogSnapshot("Fetch completed at " + fetchUtc);
                }
                Status = "Ready; new values apply when entering the next level";
            }
            catch (Exception exception)
            {
                if (IsCurrent) ReportFailure("Fetch unavailable (" + DescribeError(exception)
                    + "); retaining last valid configuration");
            }
            finally { if (this != null) busy = false; }
        }

        private void ConfigUpdated(object sender, ConfigUpdateEventArgs args)
        {
            // Firebase may invoke this callback outside Unity's main thread.
            if (args.Error == RemoteConfigError.None) updatePending = true;
            else Debug.LogWarning("[Jumpberry Remote Config] Realtime error: " + args.Error);
        }

        private void Update()
        {
            if (updatePending && !busy && initialized)
            { updatePending = false; _ = ActivateUpdateAsync(); }
        }

        private async Task ActivateUpdateAsync()
        {
            busy = true;
            try
            {
                await remote.ActivateAsync();
                if (!IsCurrent) return;
                ReadValues();
                LastFetchUtc = remote.Info.FetchTime.ToUniversalTime().ToString("u");
                Status = "Updated configuration ready for the next level";
                LogSnapshot("Realtime update");
            }
            catch (Exception exception)
            {
                if (IsCurrent) ReportFailure("Update unavailable (" + exception.GetType().Name
                    + "); keeping previous values");
            }
            finally { if (this != null) busy = false; }
        }

        private void ReadValues()
        {
            var next = new Dictionary<string, float>();
            var nextBooleans = new Dictionary<string, bool>();
            ConfigValue enabled = remote.GetValue(JumpberryRemoteParameters.Enabled);
            if (!enabled.BooleanValue)
            {
                values = next;
                booleanValues = nextBooleans;
                return;
            }
            foreach (string key in JumpberryRemoteParameters.Booleans)
            {
                ConfigValue value = remote.GetValue(key);
                if (value.Source != ValueSource.RemoteValue) continue;
                if (bool.TryParse(value.StringValue, out bool flag)) nextBooleans[key] = flag;
                else Debug.LogWarning("[Jumpberry Remote Config] Ignored invalid boolean: " + key, this);
            }
            foreach (JumpberryRemoteParameters.FloatParameter parameter in JumpberryRemoteParameters.Floats)
            {
                ConfigValue value = remote.GetValue(parameter.Key);
                if (value.Source != ValueSource.RemoteValue) continue;
                try
                {
                    double candidate = value.DoubleValue;
                    if (parameter.TryValidate(candidate, out float number)) next[parameter.Key] = number;
                    else Debug.LogWarning(FormattableString.Invariant(
                        $"[Jumpberry Remote Config] Ignored {parameter.Key}={candidate}. Expected {parameter.Minimum}–{parameter.Maximum}."), this);
                }
                catch (Exception)
                { Debug.LogWarning("[Jumpberry] Ignored invalid Remote Config number: " + parameter.Key, this); }
            }
            // Replace the whole snapshot so removed cloud parameters return to Inspector defaults.
            values = next;
            booleanValues = nextBooleans;
        }

        private static string DescribeError(Exception exception)
        {
            Exception cause = exception.GetBaseException();
            return cause is FirebaseException firebaseError
                ? cause.GetType().Name + ", code " + firebaseError.ErrorCode
                : cause.GetType().Name;
        }

        private void ReportFailure(string message)
        {
            Status = message;
            Debug.LogWarning("[Jumpberry Remote Config] " + message, this);
        }

        private void LogSnapshot(string reason)
        {
            string moveSpeed = TryGetFloat(JumpberryRemoteParameters.MoveSpeed, out float speed)
                ? speed.ToString(CultureInfo.InvariantCulture)
                : "Inspector default";
            Debug.Log($"[Jumpberry Remote Config] {reason}. {values.Count} remote values. ch1_move_speed={moveSpeed}", this);
        }

        public bool TryGetFloat(string key, out float value)
        {
            value = 0;
            return UseRemoteValues && values.TryGetValue(key, out value);
        }

        public bool TryGetBool(string key, out bool value)
        {
            value = false;
            return UseRemoteValues && booleanValues.TryGetValue(key, out value);
        }

        public bool UsesMovementSettings(PlayerMovementSettings movement) => settings != null
            && movement != null && settings.Chapter1Movement == movement;

        public bool UsesChapter2MovementSettings(PlayerMovementSettings movement) => settings != null
            && movement != null && settings.Chapter2Movement == movement;

        private void SceneLoaded(Scene scene, LoadSceneMode mode) { _ = FetchAsync(false); }
        private void OnApplicationFocus(bool focus) { if (focus) _ = FetchAsync(false); }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= SceneLoaded;
            if (listening) remote.OnConfigUpdateListener -= ConfigUpdated;
            Instance = null;
        }
    }
}
