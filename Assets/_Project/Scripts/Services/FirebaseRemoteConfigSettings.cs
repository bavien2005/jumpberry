using PixelAdventure.Gameplay;
using UnityEngine;

namespace PixelAdventure.Services
{
    [CreateAssetMenu(menuName = "Jumpberry/Firebase Remote Config Settings")]
    public sealed class FirebaseRemoteConfigSettings : ScriptableObject
    {
        [SerializeField] private bool enableRemoteConfig = true;
        [Tooltip("Leave empty until the separate Jumpberry Firebase project has been created.")]
        [SerializeField] private string expectedProjectId;
        [SerializeField] private PlayerMovementSettings chapter1Movement;
        [SerializeField] private PlayerMovementSettings chapter2Movement;
        [Header("Fetching")]
        [SerializeField, Min(60)] private int fetchIntervalSeconds = 43200;
        [SerializeField, Range(5, 60)] private int fetchTimeoutSeconds = 10;
        [Tooltip("Enable only to test Firebase in Unity Play Mode. When off, the Editor uses the shared Chapter1/Chapter2 settings and authored UI prefabs. Android/iOS still use Remote Config.")]
        [SerializeField] private bool fetchInEditor;
        [SerializeField, Min(30)] private int editorFetchIntervalSeconds = 60;
        [SerializeField] private bool listenForRealtimeUpdates = true;

        public bool EnableRemoteConfig => enableRemoteConfig;
        public string ExpectedProjectId => expectedProjectId;
        public PlayerMovementSettings Chapter1Movement => chapter1Movement;
        public PlayerMovementSettings Chapter2Movement => chapter2Movement;
        public int FetchTimeoutSeconds => Mathf.Clamp(fetchTimeoutSeconds, 5, 60);
        public bool FetchInEditor => fetchInEditor;
        public bool ListenForRealtimeUpdates => listenForRealtimeUpdates;
        public int FetchIntervalSeconds => Application.isEditor ? Mathf.Max(30, editorFetchIntervalSeconds)
            : Mathf.Max(60, fetchIntervalSeconds);
    }
}
