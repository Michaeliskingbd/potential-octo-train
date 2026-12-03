using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythm
{
    [CreateAssetMenu(fileName = "NewSongChart", menuName = "LitRhythm/Song Chart Data")]
    public class SongChartData : ScriptableObject
    {
        public string songId = "dandelions";
        public string songTitle = "Dandelions";
        public string artist = "Ruth B.";
        public AudioClip audioClip;
        public float bpm = 117f;
        public float firstBeatOffset = 0.0f;
        public float forwardSpeed = 16.0f;
        public float trackHalfWidth = 3.2f;
        public List<NeonTheme> themes = new List<NeonTheme>();
        public List<TileNote> notes = new List<TileNote>();

        public float SongDuration
        {
            get
            {
                if (audioClip != null)
                {
                    return audioClip.length;
                }

                if (notes != null && notes.Count > 0)
                {
                    return notes[notes.Count - 1].time + 2.0f;
                }

                return 60f;
            }
        }

        public void GetStarThresholds(out int star1, out int star2, out int star3)
        {
            int count = notes != null ? notes.Count : 0;
            // Base Great = 2 pts, Perfect streak averages ~6-9 pts
            int baseReference = Mathf.Max(40, count * 4);
            star1 = Mathf.RoundToInt(baseReference * 0.35f);
            star2 = Mathf.RoundToInt(baseReference * 0.70f);
            star3 = Mathf.RoundToInt(baseReference * 1.15f);
        }
    }
}
