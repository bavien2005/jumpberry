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
            public Image artwork;
            public Text number;
            public Image numberBackground;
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
        public Text playLabel;
        public Button playButton;
        public Button backButton;

        private static readonly Color Ink = new Color32(55, 29, 57, 255);
        private static readonly Color Cream = new Color32(255, 232, 196, 255);
        private static readonly Color Green = new Color32(115, 179, 14, 255);
        private static readonly Color Pending = new Color32(205, 156, 146, 255);
        private Sprite[] idleFrames;
        private float animationTime;

        public void Show(int chapter, int completed, int levelCount, bool nextLevelExists,
            HomeMenuController.Character selected, HomeMenuController.Character reward)
        {
            title.text = (chapter + 1).ToString();
            title.transform.parent.gameObject.SetActive(chapter != 0);
            progress.text = $"ĐÃ QUA {completed}/{levelCount} MÀN";
            float spacing = 1250f / Mathf.Max(1, levelCount - 1);
            const float center = 836;
            float first = center - spacing * (levelCount - 1) / 2f;
            for (int index = 0; index < stages.Length; index++)
            {
                Stage stage = stages[index];
                bool visible = index < levelCount;
                stage.artwork.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                bool cleared = index < completed;
                bool current = index == completed;
                float x = first + spacing * index;
                stage.artwork.rectTransform.anchoredPosition = new Vector2(x - 86, -381);
                stage.artwork.sprite = cleared ? completeStage : current ? currentStage : lockedStage;
                stage.number.text = (index + 1).ToString("00");
                stage.number.color = cleared ? Ink : Cream;
                stage.numberBackground.sprite = cleared ? completeNumberBackground
                    : current ? currentNumberBackground : lockedNumberBackground;
                stage.numberBackground.rectTransform.sizeDelta = new Vector2(116, current ? 80 : 69);
            }

            for (int index = 0; index < connectors.Length; index++)
            {
                Image connector = connectors[index];
                connector.gameObject.SetActive(index + 1 < levelCount);
                connector.rectTransform.anchoredPosition = new Vector2(first + spacing * index, -465);
                connector.rectTransform.sizeDelta = new Vector2(spacing, 13);
                connector.color = index < completed ? Green : Pending;
            }

            bool finished = completed == levelCount;
            idleFrames = selected.idleFrames;
            animationTime = 0;
            marker.gameObject.SetActive(!finished);
            marker.rectTransform.anchoredPosition = new Vector2(first + spacing * completed - 86, -232);
            marker.sprite = idleFrames[0];
            rewardPortrait.sprite = reward.idleFrames[0];
            rewardName.text = reward.displayName.ToUpperInvariant();
            rewardHeading.text = finished ? "ĐÃ MỞ NHÂN VẬT" : "THƯỞNG CUỐI CHƯƠNG";
            rewardLock.SetActive(!finished);
            playLabel.text = finished ? "VỀ TRANG CHỦ" : nextLevelExists ? $"CHƠI MÀN {completed + 1}" : $"MÀN {completed + 1} ĐANG LÀM";
            gameObject.SetActive(true);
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
