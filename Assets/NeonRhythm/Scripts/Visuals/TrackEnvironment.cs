using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythm
{
    public class TrackEnvironment : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BallController ball;
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private ThemeController themeController;
        [SerializeField] private Transform floorTransform;
        [SerializeField] private Transform leftRail;
        [SerializeField] private Transform rightRail;

        [Header("Horizon Beams")]
        [SerializeField] private MeshRenderer[] horizonBeams;
        [SerializeField] private float horizonDistance = 74f;

        [Header("Crystal Mountains")]
        [SerializeField] private GameObject[] mountainPrefabs;
        [SerializeField] private int mountainCountPerSide = 12;
        [SerializeField] private float mountainSpacing = 8.2f;
        [SerializeField] private float trackHalfWidth = 3.2f;

        private static readonly int TrackScrollZId = Shader.PropertyToID("_TrackScrollZ");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionIntensity");
        private static readonly int UseGlobalThemeId = Shader.PropertyToID("_UseGlobalTheme");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");

        private readonly List<Transform> _mountains = new List<Transform>();
        private MaterialPropertyBlock _beamMpb;
        private float _farthestMountainZ;

        public void Configure(
            BallController ballController,
            RhythmConductor rhythmConductor,
            ThemeController theme,
            Transform floor,
            Transform leftRailObj,
            Transform rightRailObj,
            MeshRenderer[] beams,
            GameObject[] mountainTemplates,
            float halfWidth)
        {
            ball = ballController;
            conductor = rhythmConductor;
            themeController = theme;
            floorTransform = floor;
            leftRail = leftRailObj;
            rightRail = rightRailObj;
            horizonBeams = beams;
            mountainPrefabs = mountainTemplates;
            trackHalfWidth = halfWidth;
        }

        private void Awake()
        {
            if (ball == null) ball = FindAnyObjectByType<BallController>();
            if (conductor == null) conductor = FindAnyObjectByType<RhythmConductor>();
            if (themeController == null) themeController = FindAnyObjectByType<ThemeController>();
            _beamMpb = new MaterialPropertyBlock();
            Shader.SetGlobalFloat(TrackScrollZId, 0f);
        }

        private void Start()
        {
            SpawnInitialMountains();
        }

        private void SpawnInitialMountains()
        {
            if (mountainPrefabs == null || mountainPrefabs.Length == 0 || _mountains.Count > 0)
            {
                return;
            }

            float startZ = -24f;
            for (int i = 0; i < mountainCountPerSide; i++)
            {
                float z = startZ + i * mountainSpacing;
                SpawnMountainPair(z, i);
                _farthestMountainZ = z;
            }
        }

        private void SpawnMountainPair(float z, int index)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject template = mountainPrefabs[(index + (side > 0 ? 1 : 0)) % mountainPrefabs.Length];
                if (template == null) continue;

                GameObject obj = Instantiate(template, transform);
                obj.SetActive(true);
                float xOffset = trackHalfWidth + Random.Range(2.3f, 4.4f);
                float scale = Random.Range(1.4f, 2.7f);
                obj.transform.position = new Vector3(side * xOffset, -0.35f, z);
                obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                obj.transform.localScale = new Vector3(scale, scale * Random.Range(0.8f, 1.35f), scale);
                _mountains.Add(obj.transform);
            }
        }

        private void Update()
        {
            float ballZ = ball != null ? ball.CurrentZ : 0f;

            if (floorTransform != null)
            {
                floorTransform.position = new Vector3(0f, -0.32f, ballZ + 38f);
            }

            if (leftRail != null)
            {
                leftRail.position = new Vector3(-trackHalfWidth - 0.12f, -0.18f, ballZ + 38f);
            }

            if (rightRail != null)
            {
                rightRail.position = new Vector3(trackHalfWidth + 0.12f, -0.18f, ballZ + 38f);
            }

            UpdateMountains(ballZ);
            UpdateHorizonBeams(ballZ);
        }

        private void UpdateMountains(float ballZ)
        {
            float recycleThreshold = ballZ - 14f;
            for (int i = 0; i < _mountains.Count; i++)
            {
                Transform m = _mountains[i];
                if (m.position.z < recycleThreshold)
                {
                    _farthestMountainZ += mountainSpacing * 0.5f;
                    float side = Mathf.Sign(m.position.x);
                    float xOffset = trackHalfWidth + Random.Range(2.3f, 4.4f);
                    m.position = new Vector3(side * xOffset, -0.35f, _farthestMountainZ);
                }
            }
        }

        private void UpdateHorizonBeams(float ballZ)
        {
            if (horizonBeams == null || horizonBeams.Length == 0)
            {
                return;
            }

            NeonTheme theme = themeController != null ? themeController.CurrentTheme : NeonTheme.CreateDefaultThemes()[0];

            for (int i = 0; i < horizonBeams.Length; i++)
            {
                MeshRenderer beam = horizonBeams[i];
                if (beam == null) continue;

                float band = conductor != null ? conductor.GetBandLevel(i % 3) : 0.4f;
                float height = 18f + band * 16f;
                float x = (i - (horizonBeams.Length - 1) * 0.5f) * 3.1f;

                beam.transform.position = new Vector3(x, height * 0.42f - 1.5f, ballZ + horizonDistance);
                beam.transform.localScale = new Vector3(2.8f + band * 0.6f, height, 1f);

                Color beamCol = theme.beamCenterColor;
                if (i == 0) beamCol = theme.beamLeftColor;
                else if (i == horizonBeams.Length - 1) beamCol = theme.beamRightColor;
                beamCol.a = 0.55f + band * 0.35f;

                if (_beamMpb == null)
                {
                    _beamMpb = new MaterialPropertyBlock();
                }

                beam.GetPropertyBlock(_beamMpb);
                _beamMpb.SetColor(ColorId, beamCol);
                _beamMpb.SetFloat(EmissionId, 2.2f + band * 2.0f);
                _beamMpb.SetFloat(UseGlobalThemeId, 0f);
                _beamMpb.SetFloat(ModeId, 2f);
                beam.SetPropertyBlock(_beamMpb);
            }
        }
    }
}
