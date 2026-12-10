using PixelAdventure.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PixelAdventure.Gameplay
{
    public sealed class GameplayHud : MonoBehaviour
    {
        public TouchControl left;
        public TouchControl right;
        public TouchControl jump;
        public TouchControl slide;
        private RunnerMotor runner;
        public Text stageLabel;
        public Text fruitLabel;
        public GameObject pausePanel;
        public GameObject touchControls;

        private GameplayLevel level;
        private ChapterRun run;
        public bool IsPaused { get; private set; }

        public void Bind(GameplayLevel currentLevel, ChapterRun session)
        {
            level = currentLevel;
            runner = level.Player.GetComponent<RunnerMotor>();
            run = session;
            stageLabel.text = $"CHƯƠNG {run.ChapterIndex + 1} · MÀN {run.DisplayLevelNumber}";
            SetFruitCount(level.CollectedFruit, level.TotalFruit);
            SetPaused(false);
            ClearInput();
        }

        private void Update()
        {
            if (run != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                run.TogglePause();
            if (level == null || IsPaused)
                return;
            if (runner != null)
                runner.SetTouchInput(jump.ConsumePress(), jump.Held, slide.ConsumePress(), slide.Held);
            else
                level.Player.SetTouchInput((right.Held ? 1 : 0) - (left.Held ? 1 : 0),
                    jump.ConsumePress(), jump.Held);
        }

        public void SetFruitCount(int count, int total) => fruitLabel.text = $"{count} / {total}";

        public void SetPaused(bool value)
        {
            IsPaused = value;
            pausePanel.SetActive(value);
            touchControls.SetActive(!value);
            ClearInput();
        }

        public void ClearInput()
        {
            left.Clear();
            right.Clear();
            jump.Clear();
            if (slide != null) slide.Clear();
            if (runner != null) runner.ClearInput();
            if (level != null)
                level.Player.ClearInput();
        }

        private void OnDisable() => ClearInput();
    }
}
