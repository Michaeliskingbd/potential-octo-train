using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythm
{
    public class TileSpawner : MonoBehaviour
    {
        [Header("Tile Setup")]
        [SerializeField] private TileView tilePrefab;
        [SerializeField] private int poolSize = 40;
        [SerializeField] private float normalTileWidth = 1.65f;
        [SerializeField] private float tileLength = 1.65f;
        [SerializeField] private float tileThickness = 0.28f;
        [SerializeField] private float lookAheadSeconds = 5.5f;
        [SerializeField] private float recycleBehindSeconds = 1.5f;

        [Header("Hit Windows")]
        [SerializeField] private float perfectRadius = 0.45f;
        [SerializeField] private float extraForgivenessRadius = 0.48f;

        private readonly List<TileView> _pool = new List<TileView>();
        private readonly Dictionary<int, TileView> _activeTiles = new Dictionary<int, TileView>();
        private readonly List<int> _recycleScratch = new List<int>();

        private SongChartData _chart;
        private RhythmConductor _conductor;
        private int _nextSpawnIndex;
        private TileView _startPad;

        public float NormalTileWidth { get { return normalTileWidth; } }

        public void Configure(TileView prefab, RhythmConductor rhythmConductor)
        {
            tilePrefab = prefab;
            _conductor = rhythmConductor;
        }

        private void Awake()
        {
            if (_conductor == null)
            {
                _conductor = FindAnyObjectByType<RhythmConductor>();
            }

            EnsurePool();
        }

        private void EnsurePool()
        {
            if (tilePrefab == null || _pool.Count > 0)
            {
                return;
            }

            for (int i = 0; i < poolSize; i++)
            {
                TileView tv = Instantiate(tilePrefab, transform);
                tv.gameObject.SetActive(false);
                _pool.Add(tv);
            }
        }

        public void Initialize(SongChartData chart)
        {
            EnsurePool();
            _chart = chart;
            _nextSpawnIndex = 0;

            foreach (var kvp in _activeTiles)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.gameObject.SetActive(false);
                    _pool.Add(kvp.Value);
                }
            }

            _activeTiles.Clear();

            if (_startPad != null)
            {
                _startPad.gameObject.SetActive(false);
                _pool.Add(_startPad);
                _startPad = null;
            }

            if (_chart == null)
            {
                return;
            }

            // Spawn visual start pad at the ball's initial waiting Z
            float leadIn = _conductor != null ? _conductor.LeadInSeconds : 1.6f;
            float startZ = -leadIn * _chart.forwardSpeed;
            _startPad = RentTile();
            if (_startPad != null)
            {
                TileNote startNote = new TileNote
                {
                    time = -leadIn,
                    laneX = 0f,
                    tileType = TileType.Normal,
                    themeIndex = 0,
                    arcHeightMultiplier = 1f
                };
                _startPad.Initialize(-1, startNote, new Vector3(0f, -tileThickness * 0.5f, startZ), normalTileWidth, _chart.trackHalfWidth * 2f, tileLength, tileThickness);
            }

            SpawnAhead(-leadIn);
        }

        private void Update()
        {
            if (_chart == null || _conductor == null)
            {
                return;
            }

            float songTime = _conductor.SongTime;
            SpawnAhead(songTime);
            RecycleBehind(songTime);
        }

        private void SpawnAhead(float songTime)
        {
            if (_chart.notes == null)
            {
                return;
            }

            float horizonTime = songTime + lookAheadSeconds;
            while (_nextSpawnIndex < _chart.notes.Count && _chart.notes[_nextSpawnIndex].time <= horizonTime)
            {
                TileNote note = _chart.notes[_nextSpawnIndex];
                TileView tv = RentTile();
                if (tv != null)
                {
                    Vector3 pos = GetNoteWorldPosition(note);
                    pos.y = -tileThickness * 0.5f;
                    tv.Initialize(_nextSpawnIndex, note, pos, normalTileWidth, _chart.trackHalfWidth * 2f, tileLength, tileThickness);
                    _activeTiles[_nextSpawnIndex] = tv;
                }

                _nextSpawnIndex++;
            }
        }

        private void RecycleBehind(float songTime)
        {
            float cutoffTime = songTime - recycleBehindSeconds;
            _recycleScratch.Clear();

            foreach (var kvp in _activeTiles)
            {
                if (kvp.Value.NoteData.time < cutoffTime)
                {
                    _recycleScratch.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _recycleScratch.Count; i++)
            {
                int idx = _recycleScratch[i];
                TileView tv = _activeTiles[idx];
                _activeTiles.Remove(idx);
                if (tv != null)
                {
                    tv.gameObject.SetActive(false);
                    _pool.Add(tv);
                }
            }

            if (_startPad != null && songTime > 1.2f)
            {
                _startPad.gameObject.SetActive(false);
                _pool.Add(_startPad);
                _startPad = null;
            }
        }

        public Vector3 GetNoteWorldPosition(TileNote note)
        {
            float usableHalfWidth = Mathf.Max(0.5f, _chart.trackHalfWidth - normalTileWidth * 0.45f);
            float x = note.tileType == TileType.WidePhaseSwitch ? 0f : note.laneX * usableHalfWidth;
            float z = note.time * _chart.forwardSpeed;
            return new Vector3(x, 0f, z);
        }

        public ScoreManager.HitJudgment EvaluateLanding(int noteIndex, float ballX, out TileView landedTile, out TileNote note)
        {
            landedTile = null;
            note = default(TileNote);

            if (_chart == null || _chart.notes == null || noteIndex < 0 || noteIndex >= _chart.notes.Count)
            {
                return ScoreManager.HitJudgment.Miss;
            }

            note = _chart.notes[noteIndex];
            _activeTiles.TryGetValue(noteIndex, out landedTile);

            if (note.tileType == TileType.WidePhaseSwitch)
            {
                return ScoreManager.HitJudgment.Perfect;
            }

            float tileX = GetNoteWorldPosition(note).x;
            float dx = Mathf.Abs(ballX - tileX);
            float greatRadius = normalTileWidth * 0.5f + extraForgivenessRadius;

            if (dx <= perfectRadius)
            {
                return ScoreManager.HitJudgment.Perfect;
            }

            if (dx <= greatRadius)
            {
                return ScoreManager.HitJudgment.Great;
            }

            return ScoreManager.HitJudgment.Miss;
        }

        private TileView RentTile()
        {
            if (_pool.Count > 0)
            {
                int last = _pool.Count - 1;
                TileView tv = _pool[last];
                _pool.RemoveAt(last);
                tv.gameObject.SetActive(true);
                return tv;
            }

            if (tilePrefab != null)
            {
                TileView tv = Instantiate(tilePrefab, transform);
                tv.gameObject.SetActive(true);
                return tv;
            }

            return null;
        }
    }
}
