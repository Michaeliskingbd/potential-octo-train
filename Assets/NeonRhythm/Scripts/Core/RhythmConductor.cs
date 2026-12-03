using System;
using UnityEngine;

namespace NeonRhythm
{
    public class RhythmConductor : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private SongChartData chart;
        [SerializeField] private float leadInSeconds = 1.6f;

        private readonly float[] _spectrum = new float[64];
        private readonly float[] _bandLevels = new float[3];

        private double _songStartDspTime;
        private double _pauseStartDspTime;
        private bool _isPlaying;
        private bool _isPaused;
        private bool _hasStartedAudio;
        private float _lastBeatIndex = -1f;
        private float _beatPulse;
        private int _nextMilestoneIndex;
        private static readonly int[] Milestones = { 20, 40, 60, 80 };

        public SongChartData Chart
        {
            get { return chart; }
        }

        public AudioSource MusicSource
        {
            get { return musicSource; }
        }

        public float LeadInSeconds
        {
            get { return leadInSeconds; }
        }

        public float SongTime { get; private set; }
        public float BeatPulse
        {
            get { return _beatPulse; }
        }

        public bool IsPlaying
        {
            get { return _isPlaying; }
        }

        public bool IsPaused
        {
            get { return _isPaused; }
        }

        public float NormalizedProgress
        {
            get
            {
                if (chart == null || chart.SongDuration <= 0.01f)
                {
                    return 0f;
                }

                return Mathf.Clamp01(SongTime / chart.SongDuration);
            }
        }

        public event Action OnSongFinished;
        public event Action<int> OnMilestoneReached;

        public void Configure(AudioSource source, SongChartData songChart)
        {
            musicSource = source;
            chart = songChart;
            ResetConductor();
        }

        public void ResetConductor()
        {
            if (musicSource != null)
            {
                musicSource.Stop();
                musicSource.mute = false;
                musicSource.spatialBlend = 0f;
                musicSource.clip = chart != null ? chart.audioClip : null;
                musicSource.volume = GameSettingsSave.MusicVolume;
                if (musicSource.clip != null && musicSource.clip.loadState == AudioDataLoadState.Unloaded)
                {
                    musicSource.clip.LoadAudioData();
                }
            }

            _isPlaying = false;
            _isPaused = false;
            _hasStartedAudio = false;
            SongTime = -leadInSeconds;
            _beatPulse = 0f;
            _lastBeatIndex = -1f;
            _nextMilestoneIndex = 0;
            _bandLevels[0] = 0f;
            _bandLevels[1] = 0f;
            _bandLevels[2] = 0f;
        }

        public void BeginPlayback()
        {
            if (chart == null || musicSource == null)
            {
                return;
            }

            AudioListener.pause = false;
            musicSource.Stop();
            musicSource.mute = false;
            musicSource.spatialBlend = 0f;
            musicSource.clip = chart.audioClip;
            musicSource.volume = GameSettingsSave.MusicVolume;

            double now = AudioSettings.dspTime;
            _songStartDspTime = now + leadInSeconds;
            if (musicSource.clip != null)
            {
                if (musicSource.clip.loadState == AudioDataLoadState.Unloaded)
                {
                    musicSource.clip.LoadAudioData();
                }

                musicSource.PlayScheduled(_songStartDspTime);
            }

            _hasStartedAudio = true;
            _isPlaying = true;
            _isPaused = false;
            SongTime = -leadInSeconds;
            _lastBeatIndex = -1f;
            _nextMilestoneIndex = 0;
        }

        public void Pause()
        {
            if (!_isPlaying || _isPaused)
            {
                return;
            }

            _isPaused = true;
            _pauseStartDspTime = AudioSettings.dspTime;

            if (musicSource != null)
            {
                if (_pauseStartDspTime >= _songStartDspTime)
                {
                    musicSource.Pause();
                }
                else
                {
                    musicSource.Stop();
                }
            }
        }

        public void Resume()
        {
            if (!_isPlaying || !_isPaused)
            {
                return;
            }

            AudioListener.pause = false;
            double now = AudioSettings.dspTime;
            double pausedDuration = now - _pauseStartDspTime;
            _songStartDspTime += pausedDuration;

            if (musicSource != null)
            {
                if (_pauseStartDspTime >= _songStartDspTime - pausedDuration)
                {
                    musicSource.UnPause();
                }
                else
                {
                    double remainingLeadIn = _songStartDspTime - now;
                    if (remainingLeadIn > 0.02)
                    {
                        musicSource.PlayScheduled(_songStartDspTime);
                    }
                    else
                    {
                        musicSource.time = Mathf.Max(0f, (float)(now - _songStartDspTime));
                        musicSource.Play();
                    }
                }
            }

            _isPaused = false;
        }

        public void StopPlayback()
        {
            _isPlaying = false;
            _isPaused = false;
            if (musicSource != null)
            {
                musicSource.Stop();
            }
        }

        public void ApplyVolume()
        {
            if (musicSource != null)
            {
                musicSource.volume = GameSettingsSave.MusicVolume;
            }
        }

        public float GetBandLevel(int bandIndex)
        {
            if (bandIndex < 0 || bandIndex >= _bandLevels.Length)
            {
                return 0f;
            }

            return _bandLevels[bandIndex];
        }

        private void Update()
        {
            if (!_isPlaying || _isPaused || chart == null)
            {
                _beatPulse = Mathf.MoveTowards(_beatPulse, 0f, Time.deltaTime * 4f);
                return;
            }

            // Phase-lock DSP clock to actual hardware audio sample position (eliminates startup latency & drift)
            if (_hasStartedAudio && musicSource != null && musicSource.isPlaying &&
                musicSource.clip != null && musicSource.timeSamples > 0 && musicSource.clip.frequency > 0)
            {
                double trueAudioTime = musicSource.timeSamples / (double)musicSource.clip.frequency;
                double dspSongTime = AudioSettings.dspTime - _songStartDspTime;
                double drift = trueAudioTime - dspSongTime;
                if (Math.Abs(drift) > 0.05)
                {
                    _songStartDspTime = AudioSettings.dspTime - trueAudioTime;
                }
                else
                {
                    _songStartDspTime -= drift * Math.Min(1.0, Time.unscaledDeltaTime * 8.0);
                }
            }

            float offsetSec = GameSettingsSave.AudioOffsetMs * 0.001f;
            SongTime = (float)(AudioSettings.dspTime - _songStartDspTime) - offsetSec;

            // Playback watchdog: recover if PlayScheduled skipped while clip data was still loading
            if (_hasStartedAudio && SongTime >= 0f && SongTime < chart.SongDuration - 0.5f &&
                musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
            {
                if (musicSource.clip.loadState == AudioDataLoadState.Unloaded)
                {
                    musicSource.clip.LoadAudioData();
                }
                else if (musicSource.clip.loadState == AudioDataLoadState.Loaded)
                {
                    musicSource.time = Mathf.Clamp(SongTime, 0f, Mathf.Max(0f, chart.SongDuration - 0.05f));
                    musicSource.Play();
                }
            }

            // Beat pulse computation
            float beatDuration = 60f / Mathf.Max(40f, chart.bpm);
            if (SongTime >= chart.firstBeatOffset)
            {
                float beatIdx = Mathf.Floor((SongTime - chart.firstBeatOffset) / beatDuration);
                if (beatIdx > _lastBeatIndex)
                {
                    _lastBeatIndex = beatIdx;
                    _beatPulse = 1f;
                }
            }

            _beatPulse = Mathf.MoveTowards(_beatPulse, 0f, Time.deltaTime * 4.2f);

            UpdateSpectrumBands();
            CheckMilestones();

            if (_hasStartedAudio && SongTime >= chart.SongDuration)
            {
                _isPlaying = false;
                if (OnSongFinished != null)
                {
                    OnSongFinished.Invoke();
                }
            }
        }

        private void UpdateSpectrumBands()
        {
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.GetSpectrumData(_spectrum, 0, FFTWindow.BlackmanHarris);

                float bass = 0f;
                for (int i = 0; i < 4; i++) bass += _spectrum[i];
                float mids = 0f;
                for (int i = 4; i < 16; i++) mids += _spectrum[i];
                float highs = 0f;
                for (int i = 16; i < 40; i++) highs += _spectrum[i];

                _bandLevels[0] = Mathf.Lerp(_bandLevels[0], Mathf.Clamp01(bass * 3.8f), Time.deltaTime * 14f);
                _bandLevels[1] = Mathf.Lerp(_bandLevels[1], Mathf.Clamp01(mids * 7.5f), Time.deltaTime * 14f);
                _bandLevels[2] = Mathf.Lerp(_bandLevels[2], Mathf.Clamp01(highs * 14f), Time.deltaTime * 14f);
            }
            else
            {
                float fallback = _beatPulse * 0.65f;
                for (int i = 0; i < 3; i++)
                {
                    _bandLevels[i] = Mathf.Lerp(_bandLevels[i], fallback, Time.deltaTime * 8f);
                }
            }
        }

        private void CheckMilestones()
        {
            if (_nextMilestoneIndex >= Milestones.Length)
            {
                return;
            }

            int pct = Mathf.FloorToInt(NormalizedProgress * 100f);
            if (pct >= Milestones[_nextMilestoneIndex])
            {
                int milestone = Milestones[_nextMilestoneIndex];
                _nextMilestoneIndex++;
                if (OnMilestoneReached != null)
                {
                    OnMilestoneReached.Invoke(milestone);
                }
            }
        }
    }
}
