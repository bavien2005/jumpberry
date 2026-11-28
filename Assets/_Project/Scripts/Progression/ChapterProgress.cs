using UnityEngine;

namespace PixelAdventure.UI
{
    internal static class ChapterProgress
    {
        internal const string CompletedChaptersKey = "PixelAdventure.CompletedChapters";
        private const string CompletedLevelsPrefix = "PixelAdventure.CompletedLevels.";

        public static int CompletedChapters => Mathf.Max(0, PlayerPrefs.GetInt(CompletedChaptersKey, 0));

        public static int CompletedLevels(int chapter, int levelCount)
        {
            if (chapter < CompletedChapters)
                return levelCount;
            return Mathf.Clamp(PlayerPrefs.GetInt(CompletedLevelsPrefix + chapter, 0), 0, levelCount);
        }

        public static bool CompleteLevel(int chapter, int level, int levelCount)
        {
            if (chapter < 0 || chapter > CompletedChapters || level < 0 || level >= levelCount)
                return false;
            int previous = CompletedLevels(chapter, levelCount);
            if (level < previous)
                return true;
            if (chapter != CompletedChapters || level != previous)
                return false;

            int completed = level + 1;
            PlayerPrefs.SetInt(CompletedLevelsPrefix + chapter, completed);
            if (completed == levelCount)
                PlayerPrefs.SetInt(CompletedChaptersKey, chapter + 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
