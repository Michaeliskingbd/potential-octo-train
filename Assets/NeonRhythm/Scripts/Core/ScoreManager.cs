using System;
using UnityEngine;

namespace NeonRhythm
{
    public class ScoreManager : MonoBehaviour
    {
        public enum HitJudgment
        {
            Perfect = 0,
            Great = 1,
            Miss = 2
        }

        private int _score;
        private int _perfectStreak;
        private int _maxStreak;
        private int _perfectCount;
        private int _greatCount;
        private int _starsEarned;

        private int _star1Threshold = 100;
        private int _star2Threshold = 250;
        private int _star3Threshold = 500;

        public int Score { get { return _score; } }
        public int PerfectStreak { get { return _perfectStreak; } }
        public int MaxStreak { get { return _maxStreak; } }
        public int PerfectCount { get { return _perfectCount; } }
        public int GreatCount { get { return _greatCount; } }
        public int StarsEarned { get { return _starsEarned; } }

        public int Star1Threshold { get { return _star1Threshold; } }
        public int Star2Threshold { get { return _star2Threshold; } }
        public int Star3Threshold { get { return _star3Threshold; } }

        public event Action<HitJudgment, int, int, Vector3> OnJudgment;
        public event Action<int> OnStarsChanged;

        public void ResetScore(SongChartData chart)
        {
            _score = 0;
            _perfectStreak = 0;
            _maxStreak = 0;
            _perfectCount = 0;
            _greatCount = 0;
            _starsEarned = 0;

            if (chart != null)
            {
                chart.GetStarThresholds(out _star1Threshold, out _star2Threshold, out _star3Threshold);
            }

            if (OnStarsChanged != null)
            {
                OnStarsChanged.Invoke(0);
            }
        }

        public void RegisterHit(HitJudgment judgment, Vector3 worldPos)
        {
            if (judgment == HitJudgment.Perfect)
            {
                _perfectStreak++;
                if (_perfectStreak > _maxStreak)
                {
                    _maxStreak = _perfectStreak;
                }

                _perfectCount++;
                _score += 4 + Mathf.Min(_perfectStreak, 8);
            }
            else if (judgment == HitJudgment.Great)
            {
                _perfectStreak = 0;
                _greatCount++;
                _score += 2;
            }
            else
            {
                _perfectStreak = 0;
            }

            UpdateStars();

            if (OnJudgment != null)
            {
                OnJudgment.Invoke(judgment, _perfectStreak, _score, worldPos);
            }
        }

        private void UpdateStars()
        {
            int newStars = 0;
            if (_score >= _star3Threshold) newStars = 3;
            else if (_score >= _star2Threshold) newStars = 2;
            else if (_score >= _star1Threshold) newStars = 1;

            if (newStars > _starsEarned)
            {
                _starsEarned = newStars;
                if (OnStarsChanged != null)
                {
                    OnStarsChanged.Invoke(_starsEarned);
                }
            }
        }

        public float GetAccuracyPercent()
        {
            int total = _perfectCount + _greatCount;
            if (total == 0)
            {
                return 0f;
            }

            return (_perfectCount / (float)total) * 100f;
        }
    }
}
