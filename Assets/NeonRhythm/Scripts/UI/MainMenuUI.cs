using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythm
{
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private SongChartData featuredChart;
        [SerializeField] private TMP_Text songTitleText;
        [SerializeField] private TMP_Text songMetaText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private Image[] bestStarIcons;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsPanelUI settingsPanel;

        private static readonly Color StarInactiveColor = new Color(0.25f, 0.28f, 0.36f, 0.85f);
        private static readonly Color StarActiveColor = new Color(1.0f, 0.88f, 0.22f, 1.0f);

        public void WireReferences(
            SongChartData chart,
            TMP_Text titleTxt,
            TMP_Text metaTxt,
            TMP_Text bestTxt,
            Image[] stars,
            Button playBtn,
            Button settingsBtn,
            SettingsPanelUI settings)
        {
            featuredChart = chart;
            songTitleText = titleTxt;
            songMetaText = metaTxt;
            bestScoreText = bestTxt;
            bestStarIcons = stars;
            playButton = playBtn;
            settingsButton = settingsBtn;
            settingsPanel = settings;
        }

        private void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        }

        private void Start()
        {
            // Initialize global shader theme so any background neon visuals look crisp
            NeonTheme[] themes = featuredChart != null && featuredChart.themes != null && featuredChart.themes.Count > 0
                ? featuredChart.themes.ToArray()
                : NeonTheme.CreateDefaultThemes();

            Shader.SetGlobalColor("_NeonPrimaryColor", themes[1].primaryColor);
            Shader.SetGlobalColor("_NeonSecondaryColor", themes[1].secondaryColor);
            Shader.SetGlobalColor("_NeonFogColor", themes[1].fogColor);
            Shader.SetGlobalFloat("_NeonGridOpacity", 0.9f);
            Shader.SetGlobalFloat("_BeatPulse", 0.25f);

            RefreshSongCard();
        }

        private void Update()
        {
            Shader.SetGlobalFloat("_TrackScrollZ", Time.time * 6.0f);
        }

        private void RefreshSongCard()
        {
            if (featuredChart == null)
            {
                return;
            }

            if (songTitleText != null)
            {
                songTitleText.text = featuredChart.songTitle.ToUpperInvariant();
            }

            if (songMetaText != null)
            {
                int totalSec = Mathf.RoundToInt(featuredChart.SongDuration);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                songMetaText.text = string.Format("{0}  •  {1} BPM  •  {2}:{3:00}", featuredChart.artist, Mathf.RoundToInt(featuredChart.bpm), mins, secs);
            }

            int bestScore = GameSettingsSave.GetBestScore(featuredChart.songId);
            int bestStars = GameSettingsSave.GetBestStars(featuredChart.songId);

            if (bestScoreText != null)
            {
                bestScoreText.text = "BEST SCORE: " + bestScore;
            }

            if (bestStarIcons != null)
            {
                for (int i = 0; i < bestStarIcons.Length; i++)
                {
                    if (bestStarIcons[i] != null)
                    {
                        bestStarIcons[i].color = i < bestStars ? StarActiveColor : StarInactiveColor;
                    }
                }
            }
        }

        private void OnPlayClicked()
        {
            GameManager.SelectedChart = featuredChart;
            SceneManager.LoadScene("Gameplay");
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel != null)
            {
                settingsPanel.Open(null, null);
            }
        }
    }
}
