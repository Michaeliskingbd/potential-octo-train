using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRhythm
{
    public class GameManager : MonoBehaviour
    {
        public enum GameState
        {
            WaitingToStart = 0,
            Playing = 1,
            Paused = 2,
            Failed = 3,
            Completed = 4
        }

        [Header("Core References")]
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private InputController inputController;
        [SerializeField] private BallController ballController;
        [SerializeField] private TileSpawner tileSpawner;
        [SerializeField] private ThemeController themeController;
        [SerializeField] private NeonVfxPool vfxPool;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private ProceduralSfx sfx;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private GameplayHUD hud;

        [Header("Chart")]
        [SerializeField] private SongChartData defaultChart;

        private GameState _state = GameState.WaitingToStart;

        public static SongChartData SelectedChart { get; set; }

        public GameState State
        {
            get { return _state; }
        }

        public void WireReferences(
            RhythmConductor rhythmConductor,
            InputController input,
            BallController ball,
            TileSpawner spawner,
            ThemeController theme,
            NeonVfxPool vfx,
            ScoreManager score,
            ProceduralSfx proceduralSfx,
            FollowCamera cam,
            GameplayHUD gameplayHud,
            SongChartData chart)
        {
            conductor = rhythmConductor;
            inputController = input;
            ballController = ball;
            tileSpawner = spawner;
            themeController = theme;
            vfxPool = vfx;
            scoreManager = score;
            sfx = proceduralSfx;
            followCamera = cam;
            hud = gameplayHud;
            defaultChart = chart;
        }

        private void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            if (conductor == null) conductor = FindAnyObjectByType<RhythmConductor>();
            if (inputController == null) inputController = FindAnyObjectByType<InputController>();
            if (ballController == null) ballController = FindAnyObjectByType<BallController>();
            if (tileSpawner == null) tileSpawner = FindAnyObjectByType<TileSpawner>();
            if (themeController == null) themeController = FindAnyObjectByType<ThemeController>();
            if (vfxPool == null) vfxPool = FindAnyObjectByType<NeonVfxPool>();
            if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
            if (sfx == null) sfx = FindAnyObjectByType<ProceduralSfx>();
            if (followCamera == null) followCamera = FindAnyObjectByType<FollowCamera>();
            if (hud == null) hud = FindAnyObjectByType<GameplayHUD>();
        }

        private void OnEnable()
        {
            if (conductor != null)
            {
                conductor.OnSongFinished += HandleSongFinished;
                conductor.OnMilestoneReached += HandleMilestoneReached;
            }

            if (ballController != null)
            {
                ballController.OnTileLanded += HandleTileLanded;
                ballController.OnBallMissed += HandleBallMissed;
            }
        }

        private void OnDisable()
        {
            if (conductor != null)
            {
                conductor.OnSongFinished -= HandleSongFinished;
                conductor.OnMilestoneReached -= HandleMilestoneReached;
            }

            if (ballController != null)
            {
                ballController.OnTileLanded -= HandleTileLanded;
                ballController.OnBallMissed -= HandleBallMissed;
            }
        }

        private void Start()
        {
            PrepareRun();
        }

        private void Update()
        {
            if (_state == GameState.WaitingToStart && inputController != null && inputController.HasStartedDrag)
            {
                BeginPlay();
            }
        }

        public void PrepareRun()
        {
            SongChartData activeChart = SelectedChart != null ? SelectedChart : defaultChart;
            if (activeChart == null)
            {
                Debug.LogError("NeonRhythm: No SongChartData assigned to GameManager.");
                return;
            }

            if (conductor.MusicSource != null)
            {
                conductor.Configure(conductor.MusicSource, activeChart);
            }

            inputController.ResetInput();
            inputController.SetTrackHalfWidth(activeChart.trackHalfWidth);

            scoreManager.ResetScore(activeChart);
            themeController.InitializeThemes(activeChart.themes);
            tileSpawner.Initialize(activeChart);
            ballController.ResetBall(activeChart, conductor.LeadInSeconds);

            if (vfxPool != null)
            {
                vfxPool.ClearAllActive();
            }

            if (followCamera != null)
            {
                followCamera.SnapToBall();
            }

            _state = GameState.WaitingToStart;

            if (hud != null)
            {
                hud.ResetForNewRun(activeChart, scoreManager);
                hud.ShowStartPrompt(true);
            }
        }

        private void BeginPlay()
        {
            _state = GameState.Playing;
            conductor.BeginPlayback();

            if (hud != null)
            {
                hud.ShowStartPrompt(false);
            }
        }

        private void HandleTileLanded(ScoreManager.HitJudgment judgment, TileNote note, TileView tileView, Vector3 landingPos)
        {
            if (_state != GameState.Playing)
            {
                return;
            }

            bool isPerfect = judgment == ScoreManager.HitJudgment.Perfect;
            if (tileView != null)
            {
                tileView.PlayHitAnimation(isPerfect);
            }

            scoreManager.RegisterHit(judgment, landingPos);

            if (sfx != null)
            {
                sfx.PlayHit(judgment, note.tileType, scoreManager.PerfectStreak);
            }

            if (vfxPool != null)
            {
                vfxPool.SpawnShockwave(landingPos, isPerfect);

                if (isPerfect)
                {
                    vfxPool.SpawnPerfectHologram(landingPos);
                }

                if (note.tileType == TileType.WidePhaseSwitch)
                {
                    vfxPool.SpawnCrystalBurst(landingPos, 16);
                }
                else if (note.tileType == TileType.BoostSwirl)
                {
                    vfxPool.SpawnCrystalBurst(landingPos, 10);
                    vfxPool.SpawnBoostColumn(landingPos);
                }
            }

            if (note.tileType == TileType.WidePhaseSwitch && themeController != null)
            {
                themeController.TransitionToTheme(note.themeIndex);
                if (followCamera != null)
                {
                    followCamera.TriggerShake(0.14f, 0.18f);
                }
            }

            if (note.tileType == TileType.BoostSwirl && followCamera != null)
            {
                followCamera.TriggerBoostFovPulse();
            }
        }

        private void HandleBallMissed(Vector3 missPos)
        {
            if (_state != GameState.Playing)
            {
                return;
            }

            _state = GameState.Failed;
            conductor.StopPlayback();
            inputController.SetInputLocked(true);
            scoreManager.RegisterHit(ScoreManager.HitJudgment.Miss, missPos);

            if (sfx != null)
            {
                sfx.PlayHit(ScoreManager.HitJudgment.Miss, TileType.Normal, 0);
            }

            if (followCamera != null)
            {
                followCamera.TriggerShake(0.28f, 0.25f);
            }

            if (hud != null)
            {
                hud.ShowFailScreen(scoreManager.Score, conductor.NormalizedProgress);
            }
        }

        private void HandleMilestoneReached(int percent)
        {
            if (_state == GameState.Playing && hud != null)
            {
                hud.ShowMilestone(percent);
            }
        }

        private void HandleSongFinished()
        {
            if (_state != GameState.Playing)
            {
                return;
            }

            _state = GameState.Completed;
            inputController.SetInputLocked(true);

            string songId = conductor.Chart != null ? conductor.Chart.songId : "dandelions";
            bool isNewBest = GameSettingsSave.SaveRunResult(songId, scoreManager.Score, scoreManager.StarsEarned);

            if (hud != null)
            {
                hud.ShowResultsScreen(
                    scoreManager.Score,
                    scoreManager.StarsEarned,
                    scoreManager.PerfectCount,
                    scoreManager.GreatCount,
                    scoreManager.MaxStreak,
                    scoreManager.GetAccuracyPercent(),
                    isNewBest);
            }
        }

        public void TogglePause()
        {
            if (_state == GameState.Playing)
            {
                _state = GameState.Paused;
                conductor.Pause();
                inputController.SetInputLocked(true);
                if (hud != null)
                {
                    hud.ShowPauseScreen(true);
                }
            }
            else if (_state == GameState.Paused)
            {
                _state = GameState.Playing;
                conductor.Resume();
                inputController.SetInputLocked(false);
                if (hud != null)
                {
                    hud.ShowPauseScreen(false);
                }
            }
        }

        public void RestartSong()
        {
            if (hud != null)
            {
                hud.HideAllOverlays();
            }

            PrepareRun();
        }

        public void ReturnToMenu()
        {
            SceneManager.LoadScene("MainMenu");
        }

        public void ApplySettings()
        {
            if (conductor != null)
            {
                conductor.ApplyVolume();
            }
        }
    }
}
