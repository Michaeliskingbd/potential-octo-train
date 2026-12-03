using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythm
{
    public class GameplayHUD : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private SettingsPanelUI settingsPanel;

        [Header("Top HUD")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Image progressFill;
        [SerializeField] private Image[] starIcons;
        [SerializeField] private Button pauseButton;

        [Header("Center Callouts")]
        [SerializeField] private TMP_Text judgmentText;
        [SerializeField] private TMP_Text streakText;
        [SerializeField] private TMP_Text milestoneText;

        [Header("Overlays")]
        [SerializeField] private GameObject startPromptPanel;
        [SerializeField] private RectTransform dragHintIcon;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseMenuButton;

        [Header("Fail Panel")]
        [SerializeField] private GameObject failPanel;
        [SerializeField] private TMP_Text failScoreText;
        [SerializeField] private TMP_Text failProgressText;
        [SerializeField] private Button failRetryButton;
        [SerializeField] private Button failMenuButton;

        [Header("Results Panel")]
        [SerializeField] private GameObject resultsPanel;
        [SerializeField] private TMP_Text resultsScoreText;
        [SerializeField] private TMP_Text resultsDetailsText;
        [SerializeField] private TMP_Text newBestBadge;
        [SerializeField] private Image[] resultsStars;
        [SerializeField] private Button resultsReplayButton;
        [SerializeField] private Button resultsMenuButton;

        private ScoreManager _scoreManager;
        private float _judgmentTimer;
        private float _milestoneTimer;

        private static readonly Color StarInactiveColor = new Color(0.25f, 0.28f, 0.36f, 0.85f);
        private static readonly Color StarActiveColor = new Color(1.0f, 0.88f, 0.22f, 1.0f);
        private static readonly Color GreatColor = new Color(0.35f, 0.92f, 1.0f, 1f);
        private static readonly Color PerfectColor = new Color(1.0f, 0.36f, 0.88f, 1f);

        public void WireReferences(
            GameManager gm,
            RhythmConductor rhythmConductor,
            SettingsPanelUI settings,
            TMP_Text scoreTxt,
            Image progFill,
            Image[] topStars,
            Button pauseBtn,
            TMP_Text judgTxt,
            TMP_Text strkTxt,
            TMP_Text mileTxt,
            GameObject startPanel,
            RectTransform dragIcon,
            GameObject pPanel,
            Button resBtn,
            Button pRestartBtn,
            Button pSettingsBtn,
            Button pMenuBtn,
            GameObject fPanel,
            TMP_Text fScoreTxt,
            TMP_Text fProgTxt,
            Button fRetryBtn,
            Button fMenuBtn,
            GameObject rPanel,
            TMP_Text rScoreTxt,
            TMP_Text rDetailsTxt,
            TMP_Text rBestBadge,
            Image[] rStars,
            Button rReplayBtn,
            Button rMenuBtn)
        {
            gameManager = gm;
            conductor = rhythmConductor;
            settingsPanel = settings;
            scoreText = scoreTxt;
            progressFill = progFill;
            starIcons = topStars;
            pauseButton = pauseBtn;
            judgmentText = judgTxt;
            streakText = strkTxt;
            milestoneText = mileTxt;
            startPromptPanel = startPanel;
            dragHintIcon = dragIcon;
            pausePanel = pPanel;
            resumeButton = resBtn;
            pauseRestartButton = pRestartBtn;
            pauseSettingsButton = pSettingsBtn;
            pauseMenuButton = pMenuBtn;
            failPanel = fPanel;
            failScoreText = fScoreTxt;
            failProgressText = fProgTxt;
            failRetryButton = fRetryBtn;
            failMenuButton = fMenuBtn;
            resultsPanel = rPanel;
            resultsScoreText = rScoreTxt;
            resultsDetailsText = rDetailsTxt;
            newBestBadge = rBestBadge;
            resultsStars = rStars;
            resultsReplayButton = rReplayBtn;
            resultsMenuButton = rMenuBtn;
        }

        private void Awake()
        {
            if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
            if (conductor == null) conductor = FindAnyObjectByType<RhythmConductor>();

            if (pauseButton != null) pauseButton.onClick.AddListener(OnPauseClicked);
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(OnRestartClicked);
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(OnPauseSettingsClicked);
            if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(OnMenuClicked);

            if (failRetryButton != null) failRetryButton.onClick.AddListener(OnRestartClicked);
            if (failMenuButton != null) failMenuButton.onClick.AddListener(OnMenuClicked);

            if (resultsReplayButton != null) resultsReplayButton.onClick.AddListener(OnRestartClicked);
            if (resultsMenuButton != null) resultsMenuButton.onClick.AddListener(OnMenuClicked);
        }

        private void OnDestroy()
        {
            UnsubscribeScoreManager();
        }

        public void ResetForNewRun(SongChartData chart, ScoreManager scoreManager)
        {
            UnsubscribeScoreManager();
            _scoreManager = scoreManager;

            if (_scoreManager != null)
            {
                _scoreManager.OnJudgment += HandleJudgment;
                _scoreManager.OnStarsChanged += HandleStarsChanged;
            }

            if (scoreText != null) scoreText.text = "0";
            if (progressFill != null) progressFill.fillAmount = 0f;
            UpdateStarImages(starIcons, 0);

            _judgmentTimer = 0f;
            _milestoneTimer = 0f;
            if (judgmentText != null) judgmentText.gameObject.SetActive(false);
            if (streakText != null) streakText.gameObject.SetActive(false);
            if (milestoneText != null) milestoneText.gameObject.SetActive(false);

            HideAllOverlays();
        }

        private void UnsubscribeScoreManager()
        {
            if (_scoreManager != null)
            {
                _scoreManager.OnJudgment -= HandleJudgment;
                _scoreManager.OnStarsChanged -= HandleStarsChanged;
                _scoreManager = null;
            }
        }

        public void HideAllOverlays()
        {
            if (startPromptPanel != null) startPromptPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (failPanel != null) failPanel.SetActive(false);
            if (resultsPanel != null) resultsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.Close();
        }

        public void ShowStartPrompt(bool visible)
        {
            if (startPromptPanel != null)
            {
                startPromptPanel.SetActive(visible);
            }
        }

        public void ShowPauseScreen(bool visible)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(visible);
            }
        }

        public void ShowFailScreen(int finalScore, float progressNormalized)
        {
            HideAllOverlays();
            if (failScoreText != null) failScoreText.text = finalScore.ToString();
            if (failProgressText != null) failProgressText.text = string.Format("{0}% COMPLETED", Mathf.RoundToInt(progressNormalized * 100f));
            if (failPanel != null) failPanel.SetActive(true);
        }

        public void ShowResultsScreen(int finalScore, int stars, int perfectCount, int greatCount, int maxStreak, float accuracyPercent, bool isNewBest)
        {
            HideAllOverlays();
            if (resultsScoreText != null) resultsScoreText.text = finalScore.ToString();
            if (resultsDetailsText != null)
            {
                resultsDetailsText.text = string.Format(
                    "PERFECT: {0}   |   GREAT: {1}\nMAX STREAK: {2}   |   ACCURACY: {3:0}%",
                    perfectCount, greatCount, maxStreak, accuracyPercent);
            }

            if (newBestBadge != null) newBestBadge.gameObject.SetActive(isNewBest);
            UpdateStarImages(resultsStars, stars);

            if (resultsPanel != null) resultsPanel.SetActive(true);
        }

        public void ShowMilestone(int percent)
        {
            if (milestoneText == null) return;
            milestoneText.text = percent + "%";
            milestoneText.gameObject.SetActive(true);
            _milestoneTimer = 1.05f;
        }

        private void HandleJudgment(ScoreManager.HitJudgment judgment, int streak, int newScore, Vector3 worldPos)
        {
            if (scoreText != null)
            {
                scoreText.text = newScore.ToString();
            }

            if (judgment == ScoreManager.HitJudgment.Miss || judgmentText == null)
            {
                return;
            }

            bool isPerfect = judgment == ScoreManager.HitJudgment.Perfect;
            judgmentText.text = isPerfect ? "PERFECT" : "GREAT";
            judgmentText.color = isPerfect ? PerfectColor : GreatColor;
            judgmentText.gameObject.SetActive(true);
            _judgmentTimer = 0.65f;

            if (streakText != null)
            {
                if (isPerfect && streak >= 1)
                {
                    streakText.text = "X" + streak;
                    streakText.gameObject.SetActive(true);
                }
                else
                {
                    streakText.gameObject.SetActive(false);
                }
            }
        }

        private void HandleStarsChanged(int stars)
        {
            UpdateStarImages(starIcons, stars);
        }

        private static void UpdateStarImages(Image[] icons, int stars)
        {
            if (icons == null) return;
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].color = i < stars ? StarActiveColor : StarInactiveColor;
                }
            }
        }

        private void Update()
        {
            if (progressFill != null && conductor != null && conductor.IsPlaying)
            {
                progressFill.fillAmount = conductor.NormalizedProgress;
            }

            if (dragHintIcon != null && startPromptPanel != null && startPromptPanel.activeSelf)
            {
                float x = Mathf.Sin(Time.unscaledTime * 3.2f) * 140f;
                Vector2 p = dragHintIcon.anchoredPosition;
                p.x = x;
                dragHintIcon.anchoredPosition = p;
            }

            if (_judgmentTimer > 0f && judgmentText != null)
            {
                _judgmentTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_judgmentTimer / 0.65f);
                float punch = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f;
                judgmentText.transform.localScale = Vector3.one * punch;

                Color c = judgmentText.color;
                c.a = Mathf.Clamp01(t * 2.2f);
                judgmentText.color = c;

                if (streakText != null && streakText.gameObject.activeSelf)
                {
                    streakText.transform.localScale = Vector3.one * punch;
                    Color sc = streakText.color;
                    sc.a = c.a;
                    streakText.color = sc;
                }

                if (_judgmentTimer <= 0f)
                {
                    judgmentText.gameObject.SetActive(false);
                    if (streakText != null) streakText.gameObject.SetActive(false);
                }
            }

            if (_milestoneTimer > 0f && milestoneText != null)
            {
                _milestoneTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_milestoneTimer / 1.05f);
                Color mc = milestoneText.color;
                mc.a = Mathf.Clamp01(t * 2f);
                milestoneText.color = mc;
                if (_milestoneTimer <= 0f)
                {
                    milestoneText.gameObject.SetActive(false);
                }
            }
        }

        private void OnPauseClicked()
        {
            if (gameManager != null && gameManager.State == GameManager.GameState.Playing)
            {
                gameManager.TogglePause();
            }
        }

        private void OnResumeClicked()
        {
            if (gameManager != null)
            {
                gameManager.TogglePause();
            }
        }

        private void OnRestartClicked()
        {
            if (gameManager != null)
            {
                gameManager.RestartSong();
            }
        }

        private void OnPauseSettingsClicked()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null)
            {
                settingsPanel.Open(
                    () =>
                    {
                        if (gameManager != null) gameManager.ApplySettings();
                    },
                    () =>
                    {
                        if (pausePanel != null) pausePanel.SetActive(true);
                    });
            }
        }

        private void OnMenuClicked()
        {
            if (gameManager != null)
            {
                gameManager.ReturnToMenu();
            }
        }
    }
}
