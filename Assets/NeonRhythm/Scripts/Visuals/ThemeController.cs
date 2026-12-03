using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythm
{
    public class ThemeController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private float transitionDuration = 0.65f;

        private static readonly int PrimaryColorId = Shader.PropertyToID("_NeonPrimaryColor");
        private static readonly int SecondaryColorId = Shader.PropertyToID("_NeonSecondaryColor");
        private static readonly int FogColorId = Shader.PropertyToID("_NeonFogColor");
        private static readonly int GridOpacityId = Shader.PropertyToID("_NeonGridOpacity");
        private static readonly int BeatPulseId = Shader.PropertyToID("_BeatPulse");

        private NeonTheme[] _themes;
        private NeonTheme _fromTheme;
        private NeonTheme _currentTheme;
        private NeonTheme _toTheme;
        private float _transitionProgress = 1f;

        public NeonTheme CurrentTheme
        {
            get { return _currentTheme; }
        }

        public void Configure(Camera cam, RhythmConductor rhythmConductor)
        {
            targetCamera = cam;
            conductor = rhythmConductor;
        }

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (conductor == null) conductor = FindAnyObjectByType<RhythmConductor>();
        }

        public void InitializeThemes(List<NeonTheme> chartThemes)
        {
            if (chartThemes != null && chartThemes.Count > 0)
            {
                _themes = chartThemes.ToArray();
            }
            else
            {
                _themes = NeonTheme.CreateDefaultThemes();
            }

            _fromTheme = _themes[0];
            _toTheme = _themes[0];
            _currentTheme = _themes[0];
            _transitionProgress = 1f;
            PushThemeToShaders();
        }

        public void TransitionToTheme(int index)
        {
            if (_themes == null || _themes.Length == 0)
            {
                return;
            }

            int safeIndex = ((index % _themes.Length) + _themes.Length) % _themes.Length;
            _fromTheme = _currentTheme;
            _toTheme = _themes[safeIndex];
            _transitionProgress = 0f;
        }

        private void Update()
        {
            if (_themes == null || _themes.Length == 0)
            {
                return;
            }

            if (_transitionProgress < 1f)
            {
                _transitionProgress = Mathf.Clamp01(_transitionProgress + Time.deltaTime / Mathf.Max(0.05f, transitionDuration));
                float t = Mathf.SmoothStep(0f, 1f, _transitionProgress);

                _currentTheme.primaryColor = Color.Lerp(_fromTheme.primaryColor, _toTheme.primaryColor, t);
                _currentTheme.secondaryColor = Color.Lerp(_fromTheme.secondaryColor, _toTheme.secondaryColor, t);
                _currentTheme.fogColor = Color.Lerp(_fromTheme.fogColor, _toTheme.fogColor, t);
                _currentTheme.gridOpacity = Mathf.Lerp(_fromTheme.gridOpacity, _toTheme.gridOpacity, t);
                _currentTheme.beamLeftColor = Color.Lerp(_fromTheme.beamLeftColor, _toTheme.beamLeftColor, t);
                _currentTheme.beamCenterColor = Color.Lerp(_fromTheme.beamCenterColor, _toTheme.beamCenterColor, t);
                _currentTheme.beamRightColor = Color.Lerp(_fromTheme.beamRightColor, _toTheme.beamRightColor, t);
            }

            PushThemeToShaders();
        }

        private void PushThemeToShaders()
        {
            Shader.SetGlobalColor(PrimaryColorId, _currentTheme.primaryColor);
            Shader.SetGlobalColor(SecondaryColorId, _currentTheme.secondaryColor);
            Shader.SetGlobalColor(FogColorId, _currentTheme.fogColor);
            Shader.SetGlobalFloat(GridOpacityId, _currentTheme.gridOpacity);

            float pulse = conductor != null ? conductor.BeatPulse : 0f;
            Shader.SetGlobalFloat(BeatPulseId, pulse);

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = _currentTheme.fogColor;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = _currentTheme.fogColor;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 82f;
        }
    }
}
