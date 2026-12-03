using UnityEngine;

namespace NeonRhythm
{
    public class ProceduralSfx : MonoBehaviour
    {
        [SerializeField] private AudioSource sfxSource;

        private AudioClip _greatClip;
        private AudioClip _perfectClip;
        private AudioClip _phaseSwitchClip;
        private AudioClip _boostClip;
        private AudioClip _missClip;

        public void Configure(AudioSource source)
        {
            sfxSource = source;
        }

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }

            BuildClips();
        }

        private void BuildClips()
        {
            _greatClip = CreateToneClip("SfxGreat", 523.25f, 523.25f, 0.09f, 0.25f);
            _perfectClip = CreateToneClip("SfxPerfect", 783.99f, 1046.50f, 0.14f, 0.32f);
            _phaseSwitchClip = CreateToneClip("SfxPhaseSwitch", 440f, 1320f, 0.28f, 0.36f);
            _boostClip = CreateToneClip("SfxBoost", 587.33f, 1174.66f, 0.22f, 0.34f);
            _missClip = CreateToneClip("SfxMiss", 240f, 95f, 0.26f, 0.40f);
        }

        public void PlayHit(ScoreManager.HitJudgment judgment, TileType tileType, int streak)
        {
            if (sfxSource == null)
            {
                return;
            }

            float vol = GameSettingsSave.SfxVolume;
            if (vol <= 0.001f)
            {
                return;
            }

            if (judgment == ScoreManager.HitJudgment.Miss)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(_missClip, vol);
                return;
            }

            if (tileType == TileType.WidePhaseSwitch)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(_phaseSwitchClip, vol);
                return;
            }

            if (tileType == TileType.BoostSwirl)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(_boostClip, vol);
                return;
            }

            if (judgment == ScoreManager.HitJudgment.Perfect)
            {
                sfxSource.pitch = 1f + Mathf.Min(streak, 10) * 0.025f;
                sfxSource.PlayOneShot(_perfectClip, vol * 0.85f);
            }
            else
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(_greatClip, vol * 0.65f);
            }
        }

        private static AudioClip CreateToneClip(string clipName, float startFreq, float endFreq, float duration, float gain)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.Max(256, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[sampleCount];
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2.0 * Mathf.PI * freq / sampleRate;

                float attack = Mathf.Clamp01(t / 0.06f);
                float decay = Mathf.Pow(1f - t, 1.8f);
                float sine = Mathf.Sin((float)phase) + 0.25f * Mathf.Sin((float)phase * 2f);
                samples[i] = sine * attack * decay * gain;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
