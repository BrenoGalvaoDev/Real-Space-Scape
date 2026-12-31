using UnityEngine;

namespace SpaceScape.Services
{
    /// <summary>
    /// Configuracoes persistidas em PlayerPrefs.
    /// Tambem podem ser exportadas para o perfil e sincronizadas com a nuvem.
    /// </summary>
    public static class SettingsService
    {
        private const string SensitivityKey = "settings.sensitivity";
        private const string MasterVolumeKey = "settings.master_volume";
        private const string MusicVolumeKey = "settings.music_volume";
        private const string SfxVolumeKey = "settings.sfx_volume";
        private const string LanguageKey = "settings.language";
        private const string ControlModeKey = "settings.control_mode";

        public static event Action<float> SensitivityChanged;
        public static event Action<float> MasterVolumeChanged;
        public static event Action<float> MusicVolumeChanged;
        public static event Action<float> SfxVolumeChanged;
        public static event Action<string> LanguageCodeChanged;
        public static event Action<ControlMode> ControlModeChanged;
        public static event Action SettingsChanged;

        static SettingsService()
        {
            LoadFromPlayerPrefs();
        }

        public static float Sensitivity { get; private set; } = 1f;
        public static float MasterVolume { get; private set; } = 1f;
        public static float MusicVolume { get; private set; } = 0.7f;
        public static float SfxVolume { get; private set; } = 0.8f;
        public static string LanguageCode { get; private set; } = "pt-BR";
        public static ControlMode SelectedControlMode { get; private set; } = ControlMode.DynamicJoystick;

        public static void SetSensitivity(float value)
        {
            float clamped = Mathf.Clamp(value, 0.1f, 3f);
            if (Mathf.Approximately(Sensitivity, clamped))
            {
                return;
            }

            Sensitivity = clamped;
            PlayerPrefs.SetFloat(SensitivityKey, Sensitivity);
            PlayerPrefs.Save();
            SensitivityChanged?.Invoke(Sensitivity);
            SettingsChanged?.Invoke();
        }

        public static void SetMasterVolume(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(MasterVolume, clamped))
            {
                return;
            }

            MasterVolume = clamped;
            PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
            PlayerPrefs.Save();
            MasterVolumeChanged?.Invoke(MasterVolume);
            SettingsChanged?.Invoke();
        }

        public static void SetMusicVolume(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(MusicVolume, clamped))
            {
                return;
            }

            MusicVolume = clamped;
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            PlayerPrefs.Save();
            MusicVolumeChanged?.Invoke(MusicVolume);
            SettingsChanged?.Invoke();
        }

        public static void SetSfxVolume(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(SfxVolume, clamped))
            {
                return;
            }

            SfxVolume = clamped;
            PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
            PlayerPrefs.Save();
            SfxVolumeChanged?.Invoke(SfxVolume);
            SettingsChanged?.Invoke();
        }

        public static void SetLanguageCode(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                return;
            }

            if (string.Equals(LanguageCode, languageCode, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            LanguageCode = languageCode;
            PlayerPrefs.SetString(LanguageKey, LanguageCode);
            PlayerPrefs.Save();
            LanguageCodeChanged?.Invoke(LanguageCode);
            SettingsChanged?.Invoke();
        }

        public static void SetControlMode(ControlMode mode)
        {
            if (SelectedControlMode == mode)
            {
                return;
            }

            SelectedControlMode = mode;
            PlayerPrefs.SetInt(ControlModeKey, (int)SelectedControlMode);
            PlayerPrefs.Save();
            ControlModeChanged?.Invoke(SelectedControlMode);
            SettingsChanged?.Invoke();
        }

        /// <summary>
        /// Aplica os valores do perfil salvo. Os valores do perfil tem prioridade sobre PlayerPrefs.
        /// </summary>
        public static void InitializeFromProfile(PlayerSettingsData data)
        {
            if (data == null)
            {
                return;
            }

            SetSensitivity(data.sensitivity);
            SetMasterVolume(data.masterVolume);
            SetMusicVolume(data.musicVolume);
            SetSfxVolume(data.sfxVolume);
            SetLanguageCode(data.languageCode);
            SetControlMode(data.controlMode);
        }

        public static PlayerSettingsData ToProfileData()
        {
            return new PlayerSettingsData
            {
                sensitivity = Sensitivity,
                masterVolume = MasterVolume,
                musicVolume = MusicVolume,
                sfxVolume = SfxVolume,
                languageCode = LanguageCode,
                controlMode = SelectedControlMode
            };
        }

        private static void LoadFromPlayerPrefs()
        {
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), 0.1f, 3f);
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f));

            string language = PlayerPrefs.GetString(LanguageKey, "pt-BR");
            LanguageCode = string.IsNullOrWhiteSpace(language) ? "pt-BR" : language;

            SelectedControlMode = (ControlMode)PlayerPrefs.GetInt(ControlModeKey, (int)ControlMode.DynamicJoystick);
        }
    }
}
