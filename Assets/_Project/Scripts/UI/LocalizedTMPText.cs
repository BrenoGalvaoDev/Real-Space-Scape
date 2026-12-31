using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace SpaceScape.UI
{
    /// <summary>
    /// Aplica um LocalizedString do Unity Localization a um TMP_Text.
    /// No Inspector, o proprio LocalizedString oferece seletores de tabela e chave.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Space Scape/UI/Localized TMP Text")]
    public sealed class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private LocalizedString localizedString = new LocalizedString();

        public LocalizedString LocalizedString => localizedString;

        private void Reset()
        {
            targetText = GetComponent<TMP_Text>();
        }

        private void Awake()
        {
            if (targetText == null)
            {
                targetText = GetComponent<TMP_Text>();
            }

            if (localizedString == null)
            {
                localizedString = new LocalizedString();
            }
        }

        private void OnEnable()
        {
            if (localizedString == null)
            {
                localizedString = new LocalizedString();
            }

            localizedString.StringChanged += ApplyText;
            localizedString.RefreshString();
        }

        private void OnDisable()
        {
            localizedString.StringChanged -= ApplyText;
        }

        public void SetReference(string tableReference, string entryReference)
        {
            if (localizedString == null)
            {
                localizedString = new LocalizedString();
            }

            localizedString.SetReference(tableReference, entryReference);
            localizedString.RefreshString();
        }

        private void ApplyText(string value)
        {
            if (targetText != null)
            {
                targetText.text = value;
            }
        }
    }
}
