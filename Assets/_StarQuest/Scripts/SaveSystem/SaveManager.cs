using UnityEngine;

namespace StarQuest.SaveSystem
{
    /// <summary>
    /// Thin wrapper around PlayerPrefs. Stores preferences and the best score only;
    /// the checkpoint is run-specific and intentionally not persisted to disk.
    /// </summary>
    public static class SaveManager
    {
        /// <summary>Prefix for every key. Automated tests swap it to avoid touching real saves.</summary>
        public static string KeyPrefix = "starquest.";

        public const string LanguageKey = "language";
        public const string MusicVolumeKey = "musicVolume";
        public const string SfxVolumeKey = "sfxVolume";
        public const string FullscreenKey = "fullscreen";
        public const string BestScoreKey = "bestScore";
        public const string BestStarsKey = "bestStars";

        public static int GetInt(string key, int fallback) => PlayerPrefs.GetInt(KeyPrefix + key, fallback);
        public static float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(KeyPrefix + key, fallback);
        public static bool HasKey(string key) => PlayerPrefs.HasKey(KeyPrefix + key);

        public static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(KeyPrefix + key, value);
            PlayerPrefs.Save();
        }

        public static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(KeyPrefix + key, value);
            PlayerPrefs.Save();
        }

        public static void DeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(KeyPrefix + key);
            PlayerPrefs.Save();
        }

        public static int BestScore => GetInt(BestScoreKey, 0);
        public static int BestStars => GetInt(BestStarsKey, 0);

        /// <summary>Stores the score if it beats the previous best. Returns true for a new record.</summary>
        public static bool SubmitScore(int score, int ordinaryStars)
        {
            bool isRecord = score > BestScore;
            if (isRecord) SetInt(BestScoreKey, score);
            if (ordinaryStars > BestStars) SetInt(BestStarsKey, ordinaryStars);
            return isRecord;
        }

        /// <summary>Removes every Star Quest key with the current prefix (used by tests).</summary>
        public static void DeleteAll()
        {
            DeleteKey(LanguageKey);
            DeleteKey(MusicVolumeKey);
            DeleteKey(SfxVolumeKey);
            DeleteKey(FullscreenKey);
            DeleteKey(BestScoreKey);
            DeleteKey(BestStarsKey);
        }
    }
}
