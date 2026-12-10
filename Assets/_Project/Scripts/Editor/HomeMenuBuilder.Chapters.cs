using System.Collections.Generic;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        private const string ChapterMapBackplatePath = ArtPath + "/ChapterMapBackplate.png";
        private const string ChapterRunPrefabPath = UiPrefabsPath + "/GameplayUI.prefab";
        private static Dictionary<string, Sprite> chapterArt;
        private static Sprite enterChapterArtwork;

        private static void ImportChapterArt()
        {
            enterChapterArtwork = SliceArtwork(ArtPath + "/ChapterHomeReference.png",
                new[] { ("EnterChapter", new Rect(702, 711, 281, 99)) })["EnterChapter"];
            ImportTexture(ChapterMapBackplatePath, SpriteImportMode.Single);
            chapterArt = SliceArtwork(ArtPath + "/ChapterMapReference.png", new (string, Rect)[]
            {
                ("Back", new Rect(68, 67, 124, 126)),
                ("Title", new Rect(518, 49, 638, 142)),
                ("TitleFill", new Rect(576, 80, 18, 90)),
                ("Progress", new Rect(586, 200, 500, 88)),
                ("ProgressFill", new Rect(1026, 225, 39, 32)),
                ("Complete", new Rect(127, 381, 177, 185)),
                ("Current", new Rect(375, 376, 185, 177)),
                ("Locked", new Rect(629, 381, 177, 182)),
                ("CompleteFill", new Rect(254, 414, 25, 55)),
                ("CurrentFill", new Rect(518, 415, 17, 55)),
                ("LockedFill", new Rect(759, 415, 20, 55)),
                ("Play", new Rect(419, 695, 552, 141)),
                ("PlayFill", new Rect(901, 721, 41, 79)),
                ("Reward", new Rect(1050, 690, 561, 153)),
                ("RewardFill", new Rect(1465, 801, 51, 17)),
                ("RewardLock", new Rect(1517, 730, 63, 73))
            });
        }

        private static void BuildChapters(Transform home, Transform design, HomeMenuController controller)
        {
            controller.chapterStartArtwork = enterChapterArtwork;
            controller.chapters = new HomeMenuController.Chapter[3];
            for (int index = 0; index < controller.chapters.Length; index++)
            {
                string artwork = index == 0 ? "ChapterStart" : "ChapterLocked" + index;
                Rect bounds = index == 0 ? new Rect(702, 711, 281, 99)
                    : new Rect(1035 + (index - 1) * 311, 718, 253, 87);
                Sprite visual = index == 0 ? enterChapterArtwork : art[artwork];
                Button button = ArtworkButton("Chapter " + (index + 1), home, bounds, visual, emptySlots[artwork]);
                UnityEventTools.AddIntPersistentListener(button.onClick, controller.OpenChapter, index);
                button.GetComponent<MenuButtonFeedback>().SetLocked(index != 0);

                Image chip = Solid("Chapter Progress Badge", home, new Rect(727 + 316 * index, 262, 238, 41), Cream);
                Outline(chip.gameObject, Ink, new Vector2(2, -2));
                Text progress = Text("Progress", chip.transform, new Rect(0, 0, 238, 41), "ĐÃ QUA 0/6 MÀN", 22, Ink);
                chip.gameObject.SetActive(index == 0);
                string[] levelScenes = new string[6];
                if (index == 0)
                {
                    levelScenes[0] = "Level 01 - Brown";
                    levelScenes[1] = "Level 02 - Gray";
                    levelScenes[2] = "Level 03 - Green";
                    levelScenes[3] = "Level 04 - Pink";
                    levelScenes[4] = "Level 05 - Blue";
                    levelScenes[5] = "Level 06 - Purple";
                }

                controller.chapters[index] = new HomeMenuController.Chapter
                {
                    button = button,
                    artwork = button.transform.Find("Artwork").GetComponent<Image>(),
                    lockedArtwork = art[artwork],
                    levelScenes = levelScenes,
                    progress = progress
                };
            }

            controller.chapterMap = BuildChapterMap(design, controller);
            ConfigureChapter2Card(controller);
        }

        private static ChapterMapView BuildChapterMap(Transform design, HomeMenuController controller)
        {
            RectTransform page = Rect("Chapter Map", design, new Rect(0, 0, 1672, 941));
            ChapterMapView view = page.gameObject.AddComponent<ChapterMapView>();
            Image("Chapter Landscape", page, new Rect(0, 0, 1672, 941),
                AssetDatabase.LoadAssetAtPath<Sprite>(ChapterMapBackplatePath));
            view.backButton = ArtworkButton("Back to Home", page, new Rect(68, 67, 124, 126), chapterArt["Back"]);
            TrimMapBackButton(view.backButton);
            UnityEventTools.AddPersistentListener(view.backButton.onClick, controller.CloseChapter);

            Image titleBoard = Image("Chapter Title Board", page, new Rect(518, 49, 638, 142), chapterArt["Title"]);
            Image titleFill = Image("Title Number Background", titleBoard.transform, new Rect(477, 28, 64, 79), chapterArt["TitleFill"]);
            view.title = Text("Chapter Number", titleFill.transform, new Rect(0, 0, 64, 79), "1", 68, Cream);
            view.title.verticalOverflow = VerticalWrapMode.Overflow;

            Image progressBoard = Image("Progress Plaque", page, new Rect(586, 200, 500, 88), chapterArt["Progress"]);
            Image("Progress Background", progressBoard.transform, new Rect(37, 15, 427, 56), chapterArt["ProgressFill"]);
            view.progress = Text("Completed Stages", progressBoard.transform, new Rect(37, 14, 427, 58), "", 37, Ink);

            view.completeStage = chapterArt["Complete"];
            view.currentStage = chapterArt["Current"];
            view.lockedStage = chapterArt["Locked"];
            view.completeNumberBackground = chapterArt["CompleteFill"];
            view.currentNumberBackground = chapterArt["CurrentFill"];
            view.lockedNumberBackground = chapterArt["LockedFill"];
            view.connectors = new Image[6];
            for (int index = 0; index < view.connectors.Length; index++)
            {
                Image path = Solid("Path Segment " + (index + 1), page, new Rect(0, 465, 250, 13), Cream);
                Outline(path.gameObject, Ink, new Vector2(3, -3));
                view.connectors[index] = path;
            }

            view.stages = new ChapterMapView.Stage[7];
            for (int index = 0; index < view.stages.Length; index++)
            {
                Image stage = Image("Stage " + (index + 1), page, new Rect(0, 381, 172, 185), view.lockedStage);
                Image numberFill = Image("Stage Number Background", stage.transform, new Rect(28, 24, 116, 69),
                    view.lockedNumberBackground);
                Text number = Text("Stage Number", stage.transform, new Rect(20, 15, 132, 81), "", 63, Cream);
                number.verticalOverflow = VerticalWrapMode.Overflow;
                view.stages[index] = new ChapterMapView.Stage
                {
                    artwork = stage,
                    numberBackground = numberFill,
                    number = number
                };
            }
            view.marker = Image("Selected Character Idle", page, new Rect(0, 232, 172, 172), null);
            view.marker.preserveAspect = true;

            view.playButton = ArtworkButton("Play Next Level", page, new Rect(419, 695, 552, 141), chapterArt["Play"]);
            Transform playArt = view.playButton.transform.Find("Artwork");
            Image("Play Label Background", playArt, new Rect(59, 26, 439, 79), chapterArt["PlayFill"]);
            view.playLabel = Text("Play Label", playArt, new Rect(42, 32, 468, 72), "", 53, Color.white);
            view.playLabel.resizeTextForBestFit = true;
            view.playLabel.resizeTextMinSize = 34;
            view.playLabel.resizeTextMaxSize = 53;
            UnityEventTools.AddPersistentListener(view.playButton.onClick, controller.PlayNextLevel);

            Image reward = Image("Chapter Reward", page, new Rect(1050, 690, 561, 153), chapterArt["Reward"]);
            Image("Reward Background", reward.transform, new Rect(25, 23, 508, 106), chapterArt["RewardFill"]);
            view.rewardPortrait = Image("Reward Character", reward.transform, new Rect(28, 17, 117, 117), null);
            view.rewardPortrait.preserveAspect = true;
            Solid("Reward Divider", reward.transform, new Rect(157, 34, 3, 86), Ink);
            view.rewardHeading = Text("Reward Heading", reward.transform, new Rect(179, 31, 286, 29), "", 22, Ink);
            view.rewardName = Text("Reward Name", reward.transform, new Rect(179, 64, 286, 48), "", 34, Ink);
            view.rewardHeading.alignment = view.rewardName.alignment = TextAnchor.MiddleLeft;
            view.rewardLock = Image("Reward Lock", reward.transform, new Rect(467, 40, 63, 73), chapterArt["RewardLock"]).gameObject;
            ConfigureChapterReplayUi(view, controller);
            page.gameObject.SetActive(false);
            return view;
        }

    }
}
