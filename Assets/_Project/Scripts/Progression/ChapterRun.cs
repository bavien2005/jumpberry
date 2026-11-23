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

        private string[] scenes;
        private string rewardName;
        private int currentLevel;
        private bool levelReady;
        private bool won;
        private bool chapterFinished;

        public int ChapterIndex { get; private set; }
        public bool ReturningToMap { get; private set; }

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

        public void Begin(int chapter, string[] levelScenes, int level, string reward)
        {
            ChapterIndex = chapter;
            scenes = levelScenes;
            rewardName = reward;
            DontDestroyOnLoad(gameObject);
            LoadLevel(level);
        }

        private void LoadLevel(int level)
        {
            currentLevel = level;
            levelReady = false;
            results.SetActive(false);
            controls.SetActive(false);
            fallbackEvents.gameObject.SetActive(false);
            SceneManager.LoadSceneAsync(scenes[level]).completed += _ =>
            {
                controls.SetActive(true);
                fallbackEvents.gameObject.SetActive(EventSystem.current == null);
                levelReady = true;
            };
        }

        public void CompleteLevel()
        {
            if (!levelReady || !ChapterProgress.CompleteLevel(ChapterIndex, currentLevel, scenes.Length))
                return;

            won = true;
            chapterFinished = currentLevel + 1 == scenes.Length;
            resultTitle.text = chapterFinished ? "HOÀN THÀNH CHƯƠNG" : "QUA MÀN";
            resultMessage.text = chapterFinished
                ? "Đã mở " + rewardName
                : $"Đã qua {currentLevel + 1}/{scenes.Length} màn";
            actionLabel.text = NextLevelAvailable() ? $"CHƠI MÀN {currentLevel + 2}" : "VỀ BẢN ĐỒ";
            ShowResult();
        }

        public void FailLevel()
        {
            if (!levelReady)
                return;

            won = false;
            resultTitle.text = "THỬ LẠI";
            resultMessage.text = $"Màn {currentLevel + 1}";
            actionLabel.text = "CHƠI LẠI";
            ShowResult();
        }

        private void ShowResult()
        {
            levelReady = false;
            controls.SetActive(false);
            results.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(action.gameObject);
        }

        private bool NextLevelAvailable() =>
            !chapterFinished && !string.IsNullOrEmpty(scenes[currentLevel + 1])
            && Application.CanStreamedLevelBeLoaded(scenes[currentLevel + 1]);

        public void Continue()
        {
            if (!results.activeSelf)
                return;

            if (!won)
                LoadLevel(currentLevel);
            else if (NextLevelAvailable())
                LoadLevel(currentLevel + 1);
            else
                ReturnToMap();
        }

        public void ReturnToMap()
        {
            if (ReturningToMap || (!levelReady && !results.activeSelf))
                return;
            ReturningToMap = true;
            levelReady = false;
            controls.SetActive(false);
            results.SetActive(false);
            fallbackEvents.gameObject.SetActive(false);
            SceneManager.LoadSceneAsync(HomeSceneName);
        }

#if UNITY_EDITOR
        [ContextMenu("Test Win")]
        private void TestWin() => CompleteLevel();

        [ContextMenu("Test Loss")]
        private void TestLoss() => FailLevel();
#endif
    }
}
