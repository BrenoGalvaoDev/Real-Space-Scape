using TMPro;
using UnityEngine;
using SpaceScape.Services;

namespace SpaceScape.UI
{
    /// <summary>
    /// Aplica uma chave de localizacao a qualquer TMP_Text.
    /// O texto e atualizado automaticamente quando o idioma muda.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Space Scape/UI/Localized TMP Text")]
    public sealed class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] private string localizationKey = string.Empty;

        private TMP_Text _targetText;

        public string LocalizationKey => localizationKey;

        private void Awake()
        {
            _targetText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
            RefreshText();
        }

        private void OnDisable()
        {
            LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(string _)
        {
            RefreshText();
        }

        public void SetKey(string key)
        {
            localizationKey = key;
            RefreshText();
        }

        private void RefreshText()
        {
            if (_targetText == null || string.IsNullOrWhiteSpace(localizationKey))
            {
                return;
            }

            _targetText.text = LocalizationService.Instance.GetText(localizationKey);
        }
    }
}
