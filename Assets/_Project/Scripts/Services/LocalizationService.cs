using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace SpaceScape.Services
{
    public sealed class LanguageOption
    {
        public string Code { get; }
        public string DisplayName { get; }

        public LanguageOption(string code, string displayName)
        {
            Code = code;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? code : displayName;
        }
    }

    /// <summary>
    /// Adaptador entre o SettingsService e o Unity Localization.
    /// O idioma escolhado nas configuracoes e aplicado ao LocalizationSettings.
    /// </summary>
    public static class LocalizationService
    {
        public static event Action OnInitialized;
        public static event Action<string> OnLanguageChanged;

        private static readonly List<LanguageOption> Languages = new List<LanguageOption>();
        private static bool _isInitializing;

        public static bool IsInitialized { get; private set; }

        public static string CurrentLanguageCode
        {
            get
            {
                Locale locale = LocalizationSettings.SelectedLocale;
                return locale != null ? locale.Identifier.Code : SettingsService.LanguageCode;
            }
        }

        public static IReadOnlyList<LanguageOption> AvailableLanguages
        {
            get
            {
                if (Languages.Count == 0)
                {
                    RefreshAvailableLanguages();
                }

                return Languages;
            }
        }

        public static void Initialize()
        {
            if (IsInitialized || _isInitializing)
            {
                return;
            }

            _isInitializing = true;
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;

            if (LocalizationSettings.InitializationOperation.IsDone)
            {
                CompleteInitialization();
                return;
            }

            LocalizationSettings.InitializationOperation.Completed += _ => CompleteInitialization();
        }

        public static void SetLanguage(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                return;
            }

            if (!IsInitialized)
            {
                SettingsService.SetLanguageCode(languageCode);
                return;
            }

            Locale locale = FindLocale(languageCode);
            if (locale == null)
            {
                Debug.LogWarning($"[LocalizationService] Locale nao encontrado: {languageCode}");
                return;
            }

            LocalizationSettings.SelectedLocale = locale;
        }

        public static void SetLanguageByIndex(int index)
        {
            IReadOnlyList<LanguageOption> languages = AvailableLanguages;
            if (languages.Count == 0)
            {
                return;
            }

            index = Mathf.Clamp(index, 0, languages.Count - 1);
            SetLanguage(languages[index].Code);
        }

        public static int GetSelectedLanguageIndex()
        {
            IReadOnlyList<LanguageOption> languages = AvailableLanguages;
            string currentCode = CurrentLanguageCode;

            for (int i = 0; i < languages.Count; i++)
            {
                if (string.Equals(languages[i].Code, currentCode, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return 0;
        }

        private static void CompleteInitialization()
        {
            _isInitializing = false;
            IsInitialized = true;
            RefreshAvailableLanguages();
            ApplySavedLanguage();
            OnInitialized?.Invoke();
        }

        private static void ApplySavedLanguage()
        {
            Locale locale = FindLocale(SettingsService.LanguageCode);
            if (locale != null && LocalizationSettings.SelectedLocale != locale)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }

        private static void HandleLocaleChanged(Locale locale)
        {
            if (locale == null)
            {
                return;
            }

            RefreshAvailableLanguages();
            string languageCode = locale.Identifier.Code;
            SettingsService.SetLanguageCode(languageCode);
            OnLanguageChanged?.Invoke(languageCode);
        }

        private static void RefreshAvailableLanguages()
        {
            Languages.Clear();
            if (LocalizationSettings.AvailableLocales == null)
            {
                return;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
            {
                if (locale == null || string.IsNullOrWhiteSpace(locale.Identifier.Code))
                {
                    continue;
                }

                if (seen.Add(locale.Identifier.Code))
                {
                    Languages.Add(new LanguageOption(locale.Identifier.Code, locale.name));
                }
            }
        }

        private static Locale FindLocale(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode)
                || LocalizationSettings.AvailableLocales == null)
            {
                return null;
            }

            foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
            {
                if (locale != null
                    && string.Equals(locale.Identifier.Code, languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    return locale;
                }
            }

            string parentCode = languageCode.Split('-')[0];
            foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
            {
                if (locale != null
                    && locale.Identifier.Code.StartsWith(parentCode + "-", StringComparison.OrdinalIgnoreCase))
                {
                    return locale;
                }
            }

            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
            Languages.Clear();
            OnInitialized = null;
            OnLanguageChanged = null;
            IsInitialized = false;
            _isInitializing = false;
        }
    }
}
