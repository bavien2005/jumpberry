using PixelAdventure.Gameplay;
using PixelAdventure.Audio;
using PixelAdventure.Monetization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    public sealed class ChapterRun : MonoBehaviour
    {
        public const string HomeSceneName = "Home";

        [SerializeField] private GameObject controls;
        [SerializeField] private GameObject results;
        [SerializeField] private EventSystem fallbackEvents;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultMessage;
        [SerializeField] private Text actionLabel;
        [SerializeField] private Button action;
        [SerializeField] private GameplayHud hud;
        [Header("Result navigation")]
        [SerializeField] private Button backToMap;
        [SerializeField] private CharacterUnlockPanel unlockPanel;
        [SerializeField, Min(0)] private int previewChapterIndex;
        [Header("Editor preview")]
        [Tooltip("Show the reward presentation when playing the final scene directly in the Editor. Saved progress is not changed.")]
        [SerializeField] private bool showRewardOnEditorPreview = true;
        [SerializeField, Min(1)] private int previewChapterLength = 6;
        [Header("Audio")]
        [SerializeField] private string winSound = "GameWin";
        [SerializeField] private string gameOverSound = "GameOver";

        private sealed class Session
        {
            public int chapter;
            public string[] scenes;
            public int level;
            public string reward;
            public bool preview;
            public int previewLevelNumber;
        }

        private static Session activeSession;
        private static int returningChapter = -1;
        private string[] scenes;
        private string rewardName;
        private int currentLevel;
        private int previewLevelNumber = 1;
        private bool levelReady;
        private bool loading;
        private bool preview;
        private bool won;
        private bool chapterFinished;
        private GameplayLevel level;

        public int ChapterIndex { get; private set; }
        public int CurrentLevel => currentLevel;
        public int DisplayLevelNumber => preview ? previewLevelNumber : currentLevel + 1;
        public bool ReturningToMap { get; private set; }
        public bool IsLevelReady => levelReady;
        public GameplayHud Hud => hud;
        public GameplayLevel Level => level;
        public bool HasResult => results != null && results.activeSelf;
        public bool Won => won;
        private bool adTransition;
        public void ReloadAfterReward() => LoadLevel(currentLevel);

        public void Configure(GameObject levelControls, GameObject resultPanel, EventSystem events,
            Text title, Text message, Text actionText, Button actionButton)
        {
            controls = levelControls;
            results = resultPanel;
            fallbackEvents = events;
            resultTitle = title;
            resultMessage = message;
            actionLabel = actionText;
            action = actionButton;
        }

        public void ConfigureHud(GameplayHud gameplayHud) => hud = gameplayHud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            activeSession = null;
            returningChapter = -1;
        }

        private void Awake()
        {
            if (activeSession == null || activeSession.scenes[activeSession.level] != gameObject.scene.name)
                return;
            ChapterIndex = activeSession.chapter;
            scenes = activeSession.scenes;
            currentLevel = activeSession.level;
            rewardName = activeSession.reward;
            preview = activeSession.preview;
            previewLevelNumber = activeSession.previewLevelNumber;
        }

        public static void StartChapter(int chapter, string[] levelScenes, int firstLevel, string reward)
        {
            activeSession = new Session
            {
                chapter = chapter,
                scenes = levelScenes,
                level = firstLevel,
                reward = reward,
                previewLevelNumber = firstLevel + 1
            };
            returningChapter = -1;
            Time.timeScale = 1;
            SceneManager.LoadSceneAsync(levelScenes[firstLevel]);
        }

        public void Begin(int chapter, string[] levelScenes, int firstLevel, string reward) =>
            StartChapter(chapter, levelScenes, firstLevel, reward);

        public static bool TryConsumeReturningChapter(out int chapter)
        {
            chapter = returningChapter;
            returningChapter = -1;
            return chapter >= 0;
        }

        public void BeginPreview(string sceneName)
        {
            preview = true;
            ChapterIndex = previewChapterIndex;
            string[] words = sceneName.Split(' ');
            previewLevelNumber = words.Length > 1 && int.TryParse(words[1], out int number) ? number : 1;
            scenes = new[] { sceneName };
        }

        public void AttachLevel(GameplayLevel current)
        {
            if (current == null || ReturningToMap || level == current)
                return;
            if (scenes == null)
                BeginPreview(current.gameObject.scene.name);
            level = current;
            Time.timeScale = 1;
            controls.SetActive(true);
            results.SetActive(false);
            if (unlockPanel != null) unlockPanel.Hide();
            fallbackEvents.gameObject.SetActive(EventSystem.current == null || EventSystem.current == fallbackEvents);
            hud.Bind(current, this);
            levelReady = true;
        }

        private void LoadLevel(int index)
        {
            if (loading || ReturningToMap)
                return;
            loading = true;
            levelReady = false;
            level = null;
            currentLevel = index;
            Time.timeScale = 1;
            hud.SetPaused(false);
            results.SetActive(false);
            if (unlockPanel != null) unlockPanel.Hide();
            controls.SetActive(false);
            fallbackEvents.gameObject.SetActive(false);
            activeSession = new Session
            {
                chapter = ChapterIndex,
                scenes = scenes,
                level = index,
                reward = rewardName,
                preview = preview,
                previewLevelNumber = previewLevelNumber
            };
            SceneManager.LoadSceneAsync(scenes[index]);
        }

        public void CompleteLevel()
        {
            if (!levelReady)
                return;
            int completedChaptersBefore = ChapterProgress.CompletedChapters;
            bool replay = !preview && currentLevel < ChapterProgress.CompletedLevels(ChapterIndex, scenes.Length);
            if (!preview && !ChapterProgress.CompleteLevel(ChapterIndex, currentLevel, scenes.Length))
                return;
            if (won) return;
            won = true;
            level?.Telemetry?.Won();
            JumpberryAds.Instance?.LevelCompleted();
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(winSound))
                AudioManager.Instance.PlaySound(winSound);
            chapterFinished = currentLevel + 1 == scenes.Length;
            resultTitle.text = preview || replay ? "HOÀN THÀNH MÀN" : chapterFinished ? "HOÀN THÀNH CHƯƠNG" : "QUA MÀN";
            resultMessage.text = preview || replay ? "Đã nhặt đủ quả" : chapterFinished
                ? "Đã mở " + rewardName : $"Đã qua {currentLevel + 1}/{scenes.Length} màn";
            if (level != null && level.FinishAtExit)
                resultMessage.text = $"Đã về đích · {level.CollectedFruit}/{level.TotalFruit} quả";
            bool nextIsReplay = !preview && currentLevel + 1 < ChapterProgress.CompletedLevels(ChapterIndex, scenes.Length);
            actionLabel.text = NextLevelAvailable()
                ? (nextIsReplay ? $"CHƠI LẠI MÀN {currentLevel + 2}" : $"CHƠI MÀN {currentLevel + 2}") : "VỀ BẢN ĐỒ";
            bool earnedReward = !preview && ChapterProgress.CompletedChapters > completedChaptersBefore;
#if UNITY_EDITOR
            earnedReward |= preview && showRewardOnEditorPreview && previewLevelNumber == previewChapterLength;
#endif
            ShowResult(earnedReward);
        }

        public void FailLevel()
        {
            if (!levelReady)
                return;
            won = false;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(gameOverSound))
                AudioManager.Instance.PlaySound(gameOverSound);
            resultTitle.text = "THỬ LẠI";
            resultMessage.text = $"Màn {DisplayLevelNumber}";
            actionLabel.text = "CHƠI LẠI";
            ShowResult();
        }

        private void ShowResult(bool showUnlock = false)
        {
            levelReady = false;
            Time.timeScale = 1;
            hud.SetPaused(false);
            if (level != null)
                level.Player.Freeze();
            controls.SetActive(false);
            if (unlockPanel != null) unlockPanel.Hide();
            bool unlocked = showUnlock && unlockPanel != null && unlockPanel.Show(ChapterIndex);
            results.SetActive(!unlocked);
            if (backToMap != null)
                backToMap.gameObject.SetActive(!won || NextLevelAvailable());
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(unlocked ? unlockPanel.ContinueButton.gameObject : action.gameObject);
        }

        private bool NextLevelAvailable() =>
            !chapterFinished && currentLevel + 1 < scenes.Length
            && !string.IsNullOrEmpty(scenes[currentLevel + 1])
            && Application.CanStreamedLevelBeLoaded(scenes[currentLevel + 1]);

        public void Continue()
        {
            if (!results.activeSelf)
                return;
            if (adTransition || (JumpberryAds.Instance != null && JumpberryAds.Instance.IsShowing)) return;
            if (!won)
            {
                GetComponent<JumpberryGameplayOffers>()?.Decline("retry");
                level?.Telemetry?.End("retry");
                JumpberryRunTelemetry.DiscardPending();
                LoadLevel(currentLevel);
                return;
            }
            adTransition = true;
            System.Action navigate = () => {
                if (this == null) return;
                adTransition = false;
                if (NextLevelAvailable()) LoadLevel(currentLevel + 1);
                else ReturnToMap();
            };
            if (JumpberryAds.Instance != null) JumpberryAds.Instance.BetweenLevels(this, navigate);
            else navigate();
        }

        public void TogglePause()
        {
            if (!levelReady || !level.Player.IsReady)
                return;
            bool paused = !hud.IsPaused;
            hud.SetPaused(paused);
            Time.timeScale = paused ? 0 : 1;
        }

        public void RestartLevel()
        {
            if (levelReady)
                LoadLevel(currentLevel);
        }

        public void ReturnToMap()
        {
            if (adTransition || (JumpberryAds.Instance != null && JumpberryAds.Instance.IsShowing)) return;
            if (ReturningToMap || loading)
                return;
            GetComponent<JumpberryGameplayOffers>()?.Decline("map");
            level?.Telemetry?.End("map_exit");
            JumpberryRunTelemetry.DiscardPending();
            JumpberryTrialCharacter.Clear();
            ReturningToMap = true;
            returningChapter = ChapterIndex;
            activeSession = null;
            levelReady = false;
            Time.timeScale = 1;
            hud.SetPaused(false);
            controls.SetActive(false);
            results.SetActive(false);
            if (unlockPanel != null) unlockPanel.Hide();
            fallbackEvents.gameObject.SetActive(false);
            SceneManager.LoadSceneAsync(HomeSceneName);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                OnApplicationFocus(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && levelReady && level != null && level.Player.IsReady && !hud.IsPaused)
                TogglePause();
        }

        private void OnDestroy() => Time.timeScale = 1;

#if UNITY_EDITOR
        [ContextMenu("Preview Character Unlock (Play Mode)")]
        private void PreviewCharacterUnlock()
        {
            if (!Application.isPlaying || unlockPanel == null) return;
            if (level != null) level.Player.StopAllCoroutines();
            ShowResult(true);
        }
        [ContextMenu("Test Win")]
        private void TestWin() => CompleteLevel();
        [ContextMenu("Test Loss")]
        private void TestLoss() => level.Player.Die();
#endif
    }
}
