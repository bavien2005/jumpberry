using System;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    public sealed class ChapterMapView : MonoBehaviour
    {
        [Serializable]
        public sealed class Stage
        {
            public Button button;
            public Image artwork;
            public Text number;
            public Image numberBackground;
            public Image selectionFrame;
            public GameObject nextBadge;
            public RectTransform characterAnchor;
        }

        public Text title;
        public Text progress;
        public Stage[] stages;
        public Image[] connectors;
        public Image marker;
        public Sprite completeStage;
        public Sprite currentStage;
        public Sprite lockedStage;
        public Sprite completeNumberBackground;
        public Sprite currentNumberBackground;
        public Sprite lockedNumberBackground;
        public Image rewardPortrait;
        public Text rewardName;
        public Text rewardHeading;
        public GameObject rewardLock;
        public Text selectedStatus;
        public GameObject replayIcon;
        public Text playLabel;
        public Button playButton;
        public Button backButton;
        public ChapterMapMarker markerPlacement;

        public int SelectedLevel { get; private set; } = -1;

        private static readonly Color Ink = new Color32(55, 29, 57, 255);
        private static readonly Color Cream = new Color32(255, 232, 196, 255);
        private static readonly Color Green = new Color32(115, 179, 14, 255);
        private static readonly Color Pending = new Color32(205, 156, 146, 255);
        private Sprite[] idleFrames;
        private bool[] availableLevels;
        private int completedLevels;
        private int levelCount;
        private float animationTime;

        public void Show(int chapter, int completed, int count, bool[] available,
            HomeMenuController.Character selected, HomeMenuController.Character reward)
        {
            levelCount = Mathf.Clamp(count, 0, stages.Length);
            completedLevels = Mathf.Clamp(completed, 0, levelCount);
            availableLevels = available;
            title.text = $"CHƯƠNG {chapter + 1}";
            progress.text = $"ĐÃ QUA {completedLevels}/{levelCount} MÀN";
            idleFrames = selected.idleFrames;
            animationTime = 0;
            if (idleFrames.Length > 0)
                marker.sprite = idleFrames[0];
            rewardPortrait.sprite = reward.idleFrames[0];
            rewardName.text = reward.displayName.ToUpperInvariant();
            bool finished = completedLevels == levelCount;
            rewardHeading.text = finished ? "ĐÃ MỞ NHÂN VẬT" : "THƯỞNG CUỐI CHƯƠNG";
            rewardLock.SetActive(!finished);
            SelectedLevel = levelCount > 0 ? Mathf.Min(completedLevels, levelCount - 1) : -1;
            gameObject.SetActive(true);
            RefreshSelection();
        }

        public void SelectLevel(int index)
        {
            if (index < 0 || index >= levelCount || index > completedLevels)
                return;
            SelectedLevel = index;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            for (int index = 0; index < stages.Length; index++)
            {
                Stage stage = stages[index];
                bool visible = index < levelCount;
                stage.button.gameObject.SetActive(visible);
                if (!visible)
                    continue;
                bool cleared = index < completedLevels;
                bool current = index == completedLevels;
                stage.artwork.sprite = cleared ? completeStage : current ? currentStage : lockedStage;
                stage.number.text = (index + 1).ToString("00");
                stage.number.color = cleared ? Ink : Cream;
                stage.numberBackground.sprite = cleared ? completeNumberBackground
                    : current ? currentNumberBackground : lockedNumberBackground;
                stage.button.interactable = index <= completedLevels;
                stage.selectionFrame.gameObject.SetActive(index == SelectedLevel);
                stage.nextBadge.SetActive(current && index != SelectedLevel);
            }
            for (int index = 0; index < connectors.Length; index++)
            {
                connectors[index].gameObject.SetActive(index + 1 < levelCount);
                connectors[index].color = index < completedLevels ? Green : Pending;
            }

            bool hasSelection = SelectedLevel >= 0;
            marker.gameObject.SetActive(hasSelection);
            if (hasSelection)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)stages[0].button.transform.parent);
                if (markerPlacement != null)
                {
                    markerPlacement.anchor = stages[SelectedLevel].characterAnchor;
                    markerPlacement.Align();
                }
                else
                    marker.rectTransform.position = stages[SelectedLevel].characterAnchor.position;
            }
            bool replay = hasSelection && SelectedLevel < completedLevels;
            if (selectedStatus != null)
                selectedStatus.text = !hasSelection ? "CHƯA CÓ MÀN CHƠI"
                    : $"MÀN {SelectedLevel + 1} · " + (replay ? "ĐÃ HOÀN THÀNH" : "CHƯA HOÀN THÀNH");
            if (replayIcon != null)
                replayIcon.SetActive(replay);
            bool available = hasSelection && availableLevels != null && SelectedLevel < availableLevels.Length
                && availableLevels[SelectedLevel];
            playButton.interactable = available;
            playLabel.text = !hasSelection ? "CHƯA CÓ MÀN CHƠI" : !available ? $"MÀN {SelectedLevel + 1} ĐANG LÀM"
                : replay ? $"CHƠI LẠI MÀN {SelectedLevel + 1}" : $"CHƠI MÀN {SelectedLevel + 1}";
        }

        private void Update()
        {
            if (!marker.gameObject.activeSelf || idleFrames == null || idleFrames.Length == 0)
                return;
            animationTime += Time.unscaledDeltaTime;
            marker.sprite = idleFrames[(int)(animationTime * 12) % idleFrames.Length];
        }
    }
}
