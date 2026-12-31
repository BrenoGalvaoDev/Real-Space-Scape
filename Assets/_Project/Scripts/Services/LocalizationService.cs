using System;
using System.Collections.Generic;
using UnityEngine;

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

    [Serializable]
    public sealed class LocalizationLanguageData
    {
        public string code;
        public string displayName;
    }

    [Serializable]
    public sealed class LocalizationValueData
    {
        public string language;
        public string text;
    }

    [Serializable]
    public sealed class LocalizationEntryData
    {
        public string key;
        public List<LocalizationValueData> values = new List<LocalizationValueData>();
    }

    [Serializable]
    public sealed class LocalizationDatabaseData
    {
        public List<LocalizationLanguageData> languages = new List<LocalizationLanguageData>();
        public List<LocalizationEntryData> entries = new List<LocalizationEntryData>();
    }

    /// <summary>
    /// Localizacao por chave, sem dependencia de versao do pacote de Localization.
    /// O banco fica em Resources/Localization/localization.json.
    /// </summary>
    public sealed class LocalizationService
    {
        public static LocalizationService Instance { get; } = new LocalizationService();

        public event Action<string> LanguageChanged;

        private readonly Dictionary<string, Dictionary<string, string>> _entries =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        private readonly List<LanguageOption> _languages = new List<LanguageOption>();

        private LocalizationService()
        {
            SettingsService.LanguageCodeChanged += OnSettingsLanguageChanged;
            LoadDatabase();
            ApplyLanguage(SettingsService.LanguageCode);
        }

        public string CurrentLanguage { get; private set; } = "pt-BR";
        public IReadOnlyList<LanguageOption> AvailableLanguages => _languages;

        public string GetText(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            if (!_entries.TryGetValue(key, out Dictionary<string, string> translations))
            {
                Debug.LogWarning($"[LocalizationService] Chave nao encontrada: {key}");
                return key;
            }

            if (translations.TryGetValue(CurrentLanguage, out string currentText))
            {
                return currentText;
            }

            if (translations.TryGetValue("pt-BR", out string portugueseText))
            {
                return portugueseText;
            }

            if (translations.TryGetValue("en", out string englishText))
            {
                return englishText;
            }

            foreach (KeyValuePair<string, string> pair in translations)
            {
                return pair.Value;
            }

            return key;
        }

        public bool HasLanguage(string languageCode)
        {
            return FindLanguageIndex(languageCode) >= 0;
        }

        public void SetLanguage(string languageCode)
        {
            int index = FindLanguageIndex(languageCode);
            if (index < 0)
            {
                Debug.LogWarning($"[LocalizationService] Idioma nao disponivel: {languageCode}");
                return;
            }

            SettingsService.SetLanguageCode(_languages[index].Code);
        }

        private void OnSettingsLanguageChanged(string languageCode)
        {
            ApplyLanguage(languageCode);
        }

        private void ApplyLanguage(string languageCode)
        {
            int index = FindLanguageIndex(languageCode);
            if (index < 0)
            {
                index = _languages.Count > 0 ? 0 : -1;
            }

            if (index < 0)
            {
                CurrentLanguage = "pt-BR";
                return;
            }

            CurrentLanguage = _languages[index].Code;
            LanguageChanged?.Invoke(CurrentLanguage);
        }

        private int FindLanguageIndex(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                return -1;
            }

            for (int i = 0; i < _languages.Count; i++)
            {
                if (string.Equals(_languages[i].Code, languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private void LoadDatabase()
        {
            TextAsset asset = Resources.Load<TextAsset>("Localization/localization");
            if (asset == null)
            {
                Debug.LogError("[LocalizationService] Banco de localizacao nao encontrado em Resources/Localization/localization.json.");
                return;
            }

            try
            {
                LocalizationDatabaseData data = JsonUtility.FromJson<LocalizationDatabaseData>(asset.text);
                if (data == null)
                {
                    Debug.LogError("[LocalizationService] JSON de localizacao invalido.");
                    return;
                }

                _languages.Clear();
                if (data.languages != null)
                {
                    foreach (LocalizationLanguageData language in data.languages)
                    {
                        if (language != null && !string.IsNullOrWhiteSpace(language.code))
                        {
                            _languages.Add(new LanguageOption(language.code, language.displayName));
                        }
                    }
                }

                _entries.Clear();
                if (data.entries != null)
                {
                    foreach (LocalizationEntryData entry in data.entries)
                    {
                        if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                        {
                            continue;
                        }

                        Dictionary<string, string> translations =
                            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                        if (entry.values != null)
                        {
                            foreach (LocalizationValueData value in entry.values)
                            {
                                if (value != null && !string.IsNullOrWhiteSpace(value.language))
                                {
                                    translations[value.language] = value.text ?? string.Empty;
                                }
                            }
                        }

                        _entries[entry.key] = translations;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[LocalizationService] Falha ao carregar localizacao: {exception.Message}");
            }
        }
    }
}
