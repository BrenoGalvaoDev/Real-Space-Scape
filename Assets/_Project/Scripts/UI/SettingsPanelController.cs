using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SpaceScape.Services;

namespace SpaceScape.UI
{
    /// <summary>
    /// Liga os controles do prefab de configuracoes ao SettingsService.
    /// Os textos dos rotulos devem usar LocalizedTMPText.
    /// </summary>
    [AddComponentMenu("Space Scape/UI/Settings Panel Controller")]
    public sealed class SettingsPanelController : MonoBehaviour
    {
        [Header("Painel")]
        [SerializeField] private GameObject panelRoot;

        [Header("Audio")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("Controles")]
        [SerializeField] private Slider sensitivitySlider;

        [Header("Idioma")]
        [SerializeField] private TMP_Dropdown languageDropdown;

        [Header("Fechar")]
        [SerializeField] private Button closeButton;

        private bool _isRefreshing;
        private bool _listenersRegistered;

        private void Awake()
        {
            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            ConfigureSliderRanges();
            PopulateLanguages();
            RegisterListeners();
        }

        private void OnEnable()
        {
            SettingsService.MasterVolumeChanged += OnMasterVolumeChanged;
            SettingsService.MusicVolumeChanged += OnMusicVolumeChanged;
            SettingsService.SfxVolumeChanged += OnSfxVolumeChanged;
            SettingsService.SensitivityChanged += OnSensitivityChanged;
            SettingsService.LanguageCodeChanged += OnLanguageCodeChanged;
            LocalizationService.OnInitialized += OnLocalizationInitialized;
            LocalizationService.OnLanguageChanged += OnLocalizationLanguageChanged;
            PopulateLanguages();
            Refresh();
        }

        private void OnDisable()
        {
            SettingsService.MasterVolumeChanged -= OnMasterVolumeChanged;
            SettingsService.MusicVolumeChanged -= OnMusicVolumeChanged;
            SettingsService.SfxVolumeChanged -= OnSfxVolumeChanged;
            SettingsService.SensitivityChanged -= OnSensitivityChanged;
            SettingsService.LanguageCodeChanged -= OnLanguageCodeChanged;
            LocalizationService.OnInitialized -= OnLocalizationInitialized;
            LocalizationService.OnLanguageChanged -= OnLocalizationLanguageChanged;
        }

        private void OnDestroy()
        {
            UnregisterListeners();
        }

        public void Open()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            Refresh();
        }

        public void Close()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void Toggle()
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void ConfigureSliderRanges()
        {
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.minValue = 0f;
                masterVolumeSlider.maxValue = 1f;
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.minValue = 0f;
                musicVolumeSlider.maxValue = 1f;
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.1f;
                sensitivitySlider.maxValue = 3f;
            }
        }

        private void PopulateLanguages()
        {
            if (languageDropdown == null)
            {
                return;
            }

            languageDropdown.ClearOptions();
            List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>();

            foreach (LanguageOption language in LocalizationService.AvailableLanguages)
            {
                options.Add(new TMP_Dropdown.OptionData(language.DisplayName));
            }

            languageDropdown.AddOptions(options);
        }

        private void RegisterListeners()
        {
            if (_listenersRegistered)
            {
                return;
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeSliderChanged);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeSliderChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeSliderChanged);
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.onValueChanged.AddListener(OnSensitivitySliderChanged);
            }

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged.AddListener(OnLanguageSelected);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }

            _listenersRegistered = true;
        }

        private void UnregisterListeners()
        {
            if (!_listenersRegistered)
            {
                return;
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeSliderChanged);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeSliderChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeSliderChanged);
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.onValueChanged.RemoveListener(OnSensitivitySliderChanged);
            }

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged.RemoveListener(OnLanguageSelected);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }

            _listenersRegistered = false;
        }

        private void Refresh()
        {
            _isRefreshing = true;

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(SettingsService.MasterVolume);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(SettingsService.MusicVolume);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(SettingsService.SfxVolume);
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.SetValueWithoutNotify(SettingsService.Sensitivity);
            }

            if (languageDropdown != null)
            {
                int selectedIndex = FindLanguageIndex(SettingsService.LanguageCode);
                languageDropdown.SetValueWithoutNotify(selectedIndex);
            }

            _isRefreshing = false;
        }

        private int FindLanguageIndex(string languageCode)
        {
            IReadOnlyList<LanguageOption> languages = LocalizationService.AvailableLanguages;
            for (int i = 0; i < languages.Count; i++)
            {
                if (string.Equals(languages[i].Code, languageCode, System.StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return 0;
        }

        private void OnMasterVolumeSliderChanged(float value)
        {
            if (!_isRefreshing)
            {
                SettingsService.SetMasterVolume(value);
            }
        }

        private void OnMusicVolumeSliderChanged(float value)
        {
            if (!_isRefreshing)
            {
                SettingsService.SetMusicVolume(value);
            }
        }

        private void OnSfxVolumeSliderChanged(float value)
        {
            if (!_isRefreshing)
            {
                SettingsService.SetSfxVolume(value);
            }
        }

        private void OnSensitivitySliderChanged(float value)
        {
            if (!_isRefreshing)
            {
                SettingsService.SetSensitivity(value);
            }
        }

        private void OnLanguageSelected(int index)
        {
            if (_isRefreshing)
            {
                return;
            }

            IReadOnlyList<LanguageOption> languages = LocalizationService.AvailableLanguages;
            if (index >= 0 && index < languages.Count)
            {
                LocalizationService.SetLanguage(languages[index].Code);
            }
        }

        private void OnMasterVolumeChanged(float value)
        {
            if (!_isRefreshing && masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(value);
            }
        }

        private void OnMusicVolumeChanged(float value)
        {
            if (!_isRefreshing && musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(value);
            }
        }

        private void OnSfxVolumeChanged(float value)
        {
            if (!_isRefreshing && sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(value);
            }
        }

        private void OnSensitivityChanged(float value)
        {
            if (!_isRefreshing && sensitivitySlider != null)
            {
                sensitivitySlider.SetValueWithoutNotify(value);
            }
        }

        private void OnLanguageCodeChanged(string languageCode)
        {
            if (_isRefreshing || languageDropdown == null)
            {
                return;
            }

            languageDropdown.SetValueWithoutNotify(FindLanguageIndex(languageCode));
        }

        private void OnLocalizationInitialized()
        {
            PopulateLanguages();
            Refresh();
        }

        private void OnLocalizationLanguageChanged(string languageCode)
        {
            if (languageDropdown == null)
            {
                return;
            }

            if (languageDropdown.options.Count != LocalizationService.AvailableLanguages.Count)
            {
                PopulateLanguages();
            }

            if (!_isRefreshing)
            {
                languageDropdown.SetValueWithoutNotify(FindLanguageIndex(languageCode));
            }
        }

    }
}
