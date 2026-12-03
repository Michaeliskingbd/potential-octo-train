using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythm
{
    public class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Slider audioOffsetSlider;
        [SerializeField] private TMP_Text audioOffsetValueText;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValueText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeValueText;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxVolumeValueText;
        [SerializeField] private Button closeButton;

        private Action _onSettingsChanged;
        private Action _onClosed;
        private bool _suppressCallbacks;

        public void Wire(
            GameObject root,
            Slider offsetSlider,
            TMP_Text offsetText,
            Slider sensSlider,
            TMP_Text sensText,
            Slider musicSlider,
            TMP_Text musicText,
            Slider sfxSlider,
            TMP_Text sfxText,
            Button closeBtn)
        {
            panelRoot = root;
            audioOffsetSlider = offsetSlider;
            audioOffsetValueText = offsetText;
            sensitivitySlider = sensSlider;
            sensitivityValueText = sensText;
            musicVolumeSlider = musicSlider;
            musicVolumeValueText = musicText;
            sfxVolumeSlider = sfxSlider;
            sfxVolumeValueText = sfxText;
            closeButton = closeBtn;
        }

        private void Awake()
        {
            if (audioOffsetSlider != null) audioOffsetSlider.onValueChanged.AddListener(HandleOffsetChanged);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(HandleSensitivityChanged);
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(HandleMusicVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        public void Open(Action onSettingsChanged, Action onClosed)
        {
            _onSettingsChanged = onSettingsChanged;
            _onClosed = onClosed;

            _suppressCallbacks = true;
            if (audioOffsetSlider != null)
            {
                audioOffsetSlider.minValue = -150f;
                audioOffsetSlider.maxValue = 150f;
                audioOffsetSlider.value = GameSettingsSave.AudioOffsetMs;
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.5f;
                sensitivitySlider.maxValue = 2.5f;
                sensitivitySlider.value = GameSettingsSave.DragSensitivity;
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.minValue = 0f;
                musicVolumeSlider.maxValue = 1f;
                musicVolumeSlider.value = GameSettingsSave.MusicVolume;
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
                sfxVolumeSlider.value = GameSettingsSave.SfxVolume;
            }

            _suppressCallbacks = false;
            RefreshLabels();

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }
        }

        public void Close()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            if (_onClosed != null)
            {
                _onClosed.Invoke();
            }
        }

        private void HandleOffsetChanged(float value)
        {
            if (_suppressCallbacks) return;
            GameSettingsSave.AudioOffsetMs = Mathf.Round(value);
            RefreshLabels();
            if (_onSettingsChanged != null) _onSettingsChanged.Invoke();
        }

        private void HandleSensitivityChanged(float value)
        {
            if (_suppressCallbacks) return;
            GameSettingsSave.DragSensitivity = value;
            RefreshLabels();
            if (_onSettingsChanged != null) _onSettingsChanged.Invoke();
        }

        private void HandleMusicVolumeChanged(float value)
        {
            if (_suppressCallbacks) return;
            GameSettingsSave.MusicVolume = value;
            RefreshLabels();
            if (_onSettingsChanged != null) _onSettingsChanged.Invoke();
        }

        private void HandleSfxVolumeChanged(float value)
        {
            if (_suppressCallbacks) return;
            GameSettingsSave.SfxVolume = value;
            RefreshLabels();
            if (_onSettingsChanged != null) _onSettingsChanged.Invoke();
        }

        private void RefreshLabels()
        {
            if (audioOffsetValueText != null)
            {
                audioOffsetValueText.text = string.Format("{0:+0;-0;0} ms", Mathf.RoundToInt(GameSettingsSave.AudioOffsetMs));
            }

            if (sensitivityValueText != null)
            {
                sensitivityValueText.text = string.Format("{0:0.00}x", GameSettingsSave.DragSensitivity);
            }

            if (musicVolumeValueText != null)
            {
                musicVolumeValueText.text = string.Format("{0}%", Mathf.RoundToInt(GameSettingsSave.MusicVolume * 100f));
            }

            if (sfxVolumeValueText != null)
            {
                sfxVolumeValueText.text = string.Format("{0}%", Mathf.RoundToInt(GameSettingsSave.SfxVolume * 100f));
            }
        }
    }
}
