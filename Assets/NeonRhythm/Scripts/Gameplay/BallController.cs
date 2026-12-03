using System;
using UnityEngine;

namespace NeonRhythm
{
    public class BallController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private InputController inputController;
        [SerializeField] private TileSpawner tileSpawner;
        [SerializeField] private Transform visualTransform;

        [Header("Ball Settings")]
        [SerializeField] private float ballRadius = 0.36f;
        [SerializeField] private float horizontalLerpSpeed = 28f;
        [SerializeField] private float minArcHeight = 1.6f;
        [SerializeField] private float maxArcHeight = 4.2f;

        [Header("Trail")]
        [SerializeField] private Material trailMaterial;
        [SerializeField] private int trailCount = 10;

        private SongChartData _chart;
        private float _leadInSeconds = 1.6f;
        private int _currentNoteIndex = -1;
        private bool _isFalling;
        private Vector3 _fallVelocity;
        private float _squashTimer;
        private bool _hasTriggeredMissEvent;

        private Transform[] _trailNodes;
        private Vector3[] _trailHistory;
        private int _trailWriteIdx;
        private float _trailSampleTimer;

        public float CurrentX { get { return transform.position.x; } }
        public float CurrentZ { get { return transform.position.z; } }

        public event Action<ScoreManager.HitJudgment, TileNote, TileView, Vector3> OnTileLanded;
        public event Action<Vector3> OnBallMissed;

        public void Configure(RhythmConductor rhythmConductor, InputController input, TileSpawner spawner, Transform visual, Material trailMat)
        {
            conductor = rhythmConductor;
            inputController = input;
            tileSpawner = spawner;
            visualTransform = visual;
            trailMaterial = trailMat;
        }

        private void Awake()
        {
            if (conductor == null) conductor = FindAnyObjectByType<RhythmConductor>();
            if (inputController == null) inputController = FindAnyObjectByType<InputController>();
            if (tileSpawner == null) tileSpawner = FindAnyObjectByType<TileSpawner>();
            if (visualTransform == null) visualTransform = transform;

            BuildTrail();
        }

        private void BuildTrail()
        {
            if (_trailNodes != null || trailCount <= 0)
            {
                return;
            }

            GameObject trailRoot = new GameObject("BallTrailPool");
            _trailNodes = new Transform[trailCount];
            _trailHistory = new Vector3[trailCount];

            for (int i = 0; i < trailCount; i++)
            {
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "TrailOrb_" + i;
                orb.transform.SetParent(trailRoot.transform, false);
                Collider col = orb.GetComponent<Collider>();
                if (col != null) Destroy(col);

                MeshRenderer mr = orb.GetComponent<MeshRenderer>();
                if (trailMaterial != null)
                {
                    mr.sharedMaterial = trailMaterial;
                }

                orb.SetActive(false);
                _trailNodes[i] = orb.transform;
            }
        }

        public void ResetBall(SongChartData chart, float leadIn)
        {
            _chart = chart;
            _leadInSeconds = leadIn;
            _currentNoteIndex = -1;
            _isFalling = false;
            _hasTriggeredMissEvent = false;
            _squashTimer = 0f;

            if (visualTransform != null)
            {
                visualTransform.localScale = Vector3.one * (ballRadius * 2f);
            }

            float startZ = _chart != null ? -_leadInSeconds * _chart.forwardSpeed : 0f;
            transform.position = new Vector3(0f, ballRadius, startZ);

            ResetTrail(transform.position);
        }

        private void ResetTrail(Vector3 pos)
        {
            if (_trailNodes == null)
            {
                return;
            }

            _trailWriteIdx = 0;
            for (int i = 0; i < _trailNodes.Length; i++)
            {
                _trailHistory[i] = pos;
                _trailNodes[i].position = pos;
                _trailNodes[i].gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_chart == null || conductor == null)
            {
                return;
            }

            if (_isFalling)
            {
                UpdateFalling();
                UpdateTrail();
                return;
            }

            if (!conductor.IsPlaying || conductor.IsPaused)
            {
                return;
            }

            float songTime = conductor.SongTime;
            float targetX = inputController != null ? inputController.TargetX : 0f;
            float newX = Mathf.Lerp(transform.position.x, targetX, 1f - Mathf.Exp(-horizontalLerpSpeed * Time.deltaTime));
            float newZ = songTime * _chart.forwardSpeed;

            // Resolve any reached note landings
            while (_chart.notes != null && _currentNoteIndex + 1 < _chart.notes.Count && songTime >= _chart.notes[_currentNoteIndex + 1].time)
            {
                int landingIdx = _currentNoteIndex + 1;
                TileView landedTile;
                TileNote note;
                ScoreManager.HitJudgment judgment = tileSpawner.EvaluateLanding(landingIdx, newX, out landedTile, out note);

                Vector3 landingPos = new Vector3(newX, 0f, note.time * _chart.forwardSpeed);

                if (judgment == ScoreManager.HitJudgment.Miss)
                {
                    _isFalling = true;
                    _fallVelocity = new Vector3(0f, -3.5f, _chart.forwardSpeed * 0.72f);
                    transform.position = new Vector3(newX, ballRadius, newZ);
                    if (!_hasTriggeredMissEvent)
                    {
                        _hasTriggeredMissEvent = true;
                        if (OnBallMissed != null)
                        {
                            OnBallMissed.Invoke(landingPos);
                        }
                    }

                    return;
                }

                _currentNoteIndex = landingIdx;
                _squashTimer = 1f;

                if (OnTileLanded != null)
                {
                    OnTileLanded.Invoke(judgment, note, landedTile, landingPos);
                }
            }

            // Compute analytical parabolic Y between current beat and next beat
            float y = ComputeArcY(songTime);
            transform.position = new Vector3(newX, y, newZ);

            UpdateSquashStretch();
            UpdateTrail();
        }

        private float ComputeArcY(float songTime)
        {
            if (_chart.notes == null || _chart.notes.Count == 0)
            {
                return ballRadius;
            }

            float tStart;
            float tEnd;
            float mult = 1f;

            if (_currentNoteIndex < 0)
            {
                tStart = -_leadInSeconds;
                tEnd = _chart.notes[0].time;
            }
            else if (_currentNoteIndex + 1 < _chart.notes.Count)
            {
                TileNote prev = _chart.notes[_currentNoteIndex];
                tStart = prev.time;
                tEnd = _chart.notes[_currentNoteIndex + 1].time;
                mult = Mathf.Max(0.75f, prev.arcHeightMultiplier);
            }
            else
            {
                // Final post-last-tile gentle hop out
                TileNote last = _chart.notes[_chart.notes.Count - 1];
                tStart = last.time;
                tEnd = last.time + 1.0f;
            }

            float dt = Mathf.Max(0.06f, tEnd - tStart);
            float u = Mathf.Clamp01((songTime - tStart) / dt);
            float arcHeight = Mathf.Clamp(1.35f + dt * 2.15f, minArcHeight, maxArcHeight) * mult;
            return 4f * arcHeight * u * (1f - u) + ballRadius;
        }

        private void UpdateFalling()
        {
            _fallVelocity.y -= 24f * Time.deltaTime;
            transform.position += _fallVelocity * Time.deltaTime;
        }

        private void UpdateSquashStretch()
        {
            if (visualTransform == null)
            {
                return;
            }

            float baseDiameter = ballRadius * 2f;
            if (_squashTimer > 0f)
            {
                _squashTimer = Mathf.MoveTowards(_squashTimer, 0f, Time.deltaTime * 6.5f);
                float squash = Mathf.Sin(_squashTimer * Mathf.PI);
                float sx = 1f + squash * 0.24f;
                float sy = 1f - squash * 0.24f;
                visualTransform.localScale = new Vector3(baseDiameter * sx, baseDiameter * sy, baseDiameter * sx);
            }
            else
            {
                visualTransform.localScale = Vector3.one * baseDiameter;
            }
        }

        private void UpdateTrail()
        {
            if (_trailNodes == null || _trailNodes.Length == 0)
            {
                return;
            }

            _trailSampleTimer += Time.deltaTime;
            if (_trailSampleTimer >= 0.016f)
            {
                _trailSampleTimer = 0f;
                _trailWriteIdx = (_trailWriteIdx + 1) % _trailNodes.Length;
                _trailHistory[_trailWriteIdx] = transform.position;
            }

            for (int i = 0; i < _trailNodes.Length; i++)
            {
                int idx = (_trailWriteIdx - i + _trailNodes.Length) % _trailNodes.Length;
                float frac = 1f - (i / (float)_trailNodes.Length);
                Transform node = _trailNodes[i];
                if (!node.gameObject.activeSelf && conductor != null && conductor.IsPlaying)
                {
                    node.gameObject.SetActive(true);
                }

                node.position = _trailHistory[idx];
                float scale = ballRadius * 1.45f * frac;
                node.localScale = Vector3.one * scale;
            }
        }
    }
}
