using UnityEngine;

namespace NeonRhythm
{
    public static class GameSettingsSave
    {
        private const string AudioOffsetKey = "NR_AudioOffsetMs";
        private const string DragSensitivityKey = "NR_DragSensitivity";
        private const string MusicVolumeKey = "NR_MusicVolume";
        private const string SfxVolumeKey = "NR_SfxVolume";

        public static float AudioOffsetMs
        {
            get { return PlayerPrefs.GetFloat(AudioOffsetKey, 0f); }
            set
            {
                PlayerPrefs.SetFloat(AudioOffsetKey, Mathf.Clamp(value, -150f, 150f));
                PlayerPrefs.Save();
            }
        }

        public static float DragSensitivity
        {
            get { return PlayerPrefs.GetFloat(DragSensitivityKey, 1.25f); }
            set
            {
                PlayerPrefs.SetFloat(DragSensitivityKey, Mathf.Clamp(value, 0.5f, 2.5f));
                PlayerPrefs.Save();
            }
        }

        public static float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(MusicVolumeKey, 0.9f); }
            set
            {
                PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static float SfxVolume
        {
            get { return PlayerPrefs.GetFloat(SfxVolumeKey, 0.65f); }
            set
            {
                PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static int GetBestScore(string songId)
        {
            return PlayerPrefs.GetInt("NR_BestScore_" + songId, 0);
        }

        public static int GetBestStars(string songId)
        {
            return PlayerPrefs.GetInt("NR_BestStars_" + songId, 0);
        }

        public static bool SaveRunResult(string songId, int score, int stars)
        {
            int prevBest = GetBestScore(songId);
            int prevStars = GetBestStars(songId);
            bool isNewBest = score > prevBest;

            if (isNewBest)
            {
                PlayerPrefs.SetInt("NR_BestScore_" + songId, score);
            }

            if (stars > prevStars)
            {
                PlayerPrefs.SetInt("NR_BestStars_" + songId, stars);
            }

            PlayerPrefs.Save();
            return isNewBest;
        }
    }
}
