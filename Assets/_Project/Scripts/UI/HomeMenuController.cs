using System;
using PixelAdventure.Monetization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    public sealed class HomeMenuController : MonoBehaviour
    {
        [Serializable]
        public sealed class Character
        {
            public string id;
            public string displayName;
            public Sprite[] idleFrames;
            public int unlockAfterChapter;
        }

        [Serializable]
        public sealed class Chapter
        {
            public string[] levelScenes;
            public Button button;
            public Image artwork;
            public Sprite lockedArtwork;
            public Text progress;
            public GameObject unlockedFooter;
        }

        public const string SelectedCharacterKey = "PixelAdventure.SelectedCharacter";

        [Header("Characters")]
        public Character[] characters;
        public Image backgroundArtwork;
        public Sprite defaultBackgroundArtwork;
        public Sprite browsingBackgroundArtwork;
        public Image defaultPortrait;
        public Image animatedPortrait;
        public GameObject alternateName;
        public Text characterName;
        public Button characterAction;
        public GameObject alternateAction;
        public Text characterActionLabel;
        public GameObject[] ownedCardBadges;

        [Header("Chapters")]
        public Chapter[] chapters;
        public Sprite chapterStartArtwork;
        public GameObject homePage;
        public ChapterMapView chapterMap;

        [Header("Dialog")]
        public GameObject dialog;
        public Text dialogTitle;
        public Text dialogMessage;
        public Button dialogCloseButton;

        private int previewIndex;
        private int selectedIndex;
        private float animationTime;
        private bool loading;
        private int activeChapter;
        private GameObject selectionBeforeDialog;

        public int PreviewIndex => previewIndex;
        public int SelectedIndex => selectedIndex;
        public bool IsDialogOpen => dialog.activeSelf;

        private int CompletedChapters => ChapterProgress.CompletedChapters;
        public bool IsCharacterOwned(int index) => index >= 0 && index < characters.Length && IsOwned(index);
        public void OpenRewardDialog(string title,string message) => ShowDialog(title,message);
        public void AcceptTrialCharacter(int index) { JumpberryTrialCharacter.Grant(characters[index].id); selectedIndex=index; PreviewCharacter(index); }
        private bool IsOwned(int index) => index == 0 || CompletedChapters >= characters[index].unlockAfterChapter;

        private void Start()
        {
            string selectedId = PlayerPrefs.GetString(SelectedCharacterKey, characters[0].id);
            selectedIndex = Array.FindIndex(characters, character => character.id == selectedId);
            if (selectedIndex < 0 || !IsOwned(selectedIndex))
                selectedIndex = 0;
            chapterMap.gameObject.SetActive(false);
            homePage.SetActive(true);
            CloseDialog();
            PreviewCharacter(selectedIndex);
            RefreshChapters();
            for (int index = 0; index < ownedCardBadges.Length; index++)
                ownedCardBadges[index].SetActive(IsOwned(index + 1));

            if (ChapterRun.TryConsumeReturningChapter(out int returningChapter))
                OpenChapter(returningChapter);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsDialogOpen)
                    CloseDialog();
                else if (chapterMap.gameObject.activeSelf)
                    CloseChapter();
            }

            if (!homePage.activeSelf)
                return;
            Sprite[] frames = characters[previewIndex].idleFrames;
            if (frames.Length == 0)
                return;

            animationTime += Time.unscaledDeltaTime;
            animatedPortrait.sprite = frames[(int)(animationTime * 12) % frames.Length];
        }

        public void ChangeCharacter(int direction)
        {
            PreviewCharacter((previewIndex + direction + characters.Length) % characters.Length);
        }

        public void PreviewCharacter(int index)
        {
            if (index < 0 || index >= characters.Length || loading)
                return;

            previewIndex = index;
            animationTime = 0;
            bool isDefault = index == 0;
            bool owned = IsOwned(index);
            // Keep the composed mockup visible while editing. Play Mode uses the sprite sheet for every character.
            bool showStaticPreview = isDefault && !Application.isPlaying;
            backgroundArtwork.sprite = showStaticPreview ? defaultBackgroundArtwork : browsingBackgroundArtwork;
            defaultPortrait.gameObject.SetActive(showStaticPreview);
            animatedPortrait.gameObject.SetActive(!showStaticPreview);
            if (!showStaticPreview)
                animatedPortrait.sprite = characters[index].idleFrames[0];

            alternateName.SetActive(!isDefault);
            characterName.text = characters[index].displayName.ToUpperInvariant();
            alternateAction.SetActive(!(isDefault && selectedIndex == 0));
            characterActionLabel.text = owned
                ? (selectedIndex == index ? "ĐANG CHỌN" : "CHỌN NHÂN VẬT")
                : (JumpberryTrialCharacter.IsActive(characters[index].id) ? "ĐANG DÙNG THỬ" : "THỬ NHÂN VẬT");
            characterAction.GetComponent<MenuButtonFeedback>().SetLocked(!owned && !JumpberryTrialCharacter.IsActive(characters[index].id));
        }

        public void ChooseCharacter()
        {
            if (JumpberryTrialCharacter.IsActive(characters[previewIndex].id)) return;
            if (!IsOwned(previewIndex))
            {
                var trial = GetComponent<JumpberryCharacterTrialOffer>();
                if (trial != null && trial.Open(previewIndex)) return;
                ShowDialog(characters[previewIndex].displayName.ToUpperInvariant(),
                    "Giá dự kiến 36.000đ\n\nHoàn thành Chương " + characters[previewIndex].unlockAfterChapter
                    + " để mở khóa nhân vật này.\n\nTính năng mua sẽ có khi game phát hành.");
                return;
            }

            JumpberryTrialCharacter.Clear();
            selectedIndex = previewIndex;
            if (IsOwned(selectedIndex)) PlayerPrefs.SetString(SelectedCharacterKey, characters[selectedIndex].id);
            PlayerPrefs.Save();
            PreviewCharacter(previewIndex);
        }

        public void OpenChapter(int index)
        {
            if (loading || index < 0 || index >= chapters.Length)
                return;

            if (index > CompletedChapters)
            {
                ShowDialog("CHƯƠNG " + (index + 1), "Hoàn thành Chương " + index + " để mở chương này.");
                return;
            }

            activeChapter = index;
            string[] levels = chapters[index].levelScenes;
            int completed = ChapterProgress.CompletedLevels(index, levels.Length);
            chapterMap.Show(index, completed, levels.Length, Array.ConvertAll(levels, scene =>
                !string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene)),
                characters[selectedIndex], characters[index + 1]);
            homePage.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(chapterMap.playButton.gameObject);
        }

        public void CloseChapter()
        {
            chapterMap.gameObject.SetActive(false);
            homePage.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(chapters[activeChapter].button.gameObject);
        }

        public void PlayNextLevel() => PlaySelectedLevel();

        public void PlaySelectedLevel()
        {
            if (loading || !chapterMap.gameObject.activeSelf || IsDialogOpen)
                return;

            string[] levels = chapters[activeChapter].levelScenes;
            int completed = ChapterProgress.CompletedLevels(activeChapter, levels.Length);
            int selected = chapterMap.SelectedLevel;
            if (selected < 0 || selected >= levels.Length || selected > completed)
                return;
            if (!CanPlayLevel(levels, selected))
            {
                ShowDialog($"MÀN {selected + 1}", "Màn này đang được xây dựng.");
                return;
            }

            loading = true;
            if (IsOwned(selectedIndex)) PlayerPrefs.SetString(SelectedCharacterKey, characters[selectedIndex].id);
            PlayerPrefs.Save();
            ChapterRun.StartChapter(activeChapter, levels, selected, characters[activeChapter + 1].displayName);
        }

        private static bool CanPlayLevel(string[] levels, int index) =>
            index >= 0 && index < levels.Length && !string.IsNullOrEmpty(levels[index])
            && Application.CanStreamedLevelBeLoaded(levels[index]);

        private void RefreshChapters()
        {
            for (int index = 0; index < chapters.Length; index++)
            {
                bool locked = index > CompletedChapters;
                chapters[index].artwork.sprite = locked ? chapters[index].lockedArtwork : chapterStartArtwork;
                if (chapters[index].unlockedFooter != null) chapters[index].unlockedFooter.SetActive(!locked);
                MenuArtworkMask shape = chapters[index].artwork.GetComponent<MenuArtworkMask>();
                if (shape != null) shape.enabled = !locked;
                chapters[index].button.GetComponent<MenuButtonFeedback>().SetLocked(locked);
                int total = chapters[index].levelScenes.Length;
                int completed = ChapterProgress.CompletedLevels(index, total);
                Text label = chapters[index].progress;
                label.transform.parent.gameObject.SetActive(!locked);
                label.text = $"ĐÃ QUA {completed}/{total} MÀN";
            }
        }

        private void ShowDialog(string title, string message)
        {
            if (!dialog.activeSelf && EventSystem.current != null)
                selectionBeforeDialog = EventSystem.current.currentSelectedGameObject;
            dialogTitle.text = title;
            dialogMessage.text = message;
            dialog.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(dialogCloseButton.gameObject);
        }

        public void CloseDialog()
        {
            GetComponent<JumpberryCharacterTrialOffer>()?.Close();
            bool wasOpen = dialog.activeSelf;
            dialog.SetActive(false);
            if (wasOpen && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectionBeforeDialog);
        }
    }
}
