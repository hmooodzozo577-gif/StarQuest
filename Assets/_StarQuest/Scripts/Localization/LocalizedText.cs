using StarQuest.Core;
using TMPro;
using UnityEngine;

namespace StarQuest.Localization
{
    /// <summary>
    /// Displays a localized string (by key) on a TextMeshPro component and refreshes it
    /// whenever the language changes. Optional format arguments are supported, e.g.
    /// key "hud.score" = "Score: {0}" with SetArguments(12).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;
        [Tooltip("Flip Left/Right alignment when the language is right-to-left.")]
        [SerializeField] private bool mirrorAlignment = true;

        private TMP_Text _text;
        private HorizontalAlignmentOptions _baseAlignment;
        private object[] _arguments;
        private bool _subscribed;

        public string Key => key;
        public TMP_Text Text => _text != null ? _text : (_text = GetComponent<TMP_Text>());

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
            _baseAlignment = _text.horizontalAlignment;
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void Start()
        {
            // Services may be created after this component's OnEnable in edge cases.
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            if (_subscribed && GameServices.Localization != null)
                GameServices.Localization.LanguageChanged -= Refresh;
            _subscribed = false;
        }

        private void Subscribe()
        {
            if (_subscribed || GameServices.Localization == null) return;
            GameServices.Localization.LanguageChanged += Refresh;
            _subscribed = true;
        }

        public void SetKey(string newKey, params object[] arguments)
        {
            key = newKey;
            _arguments = arguments != null && arguments.Length > 0 ? arguments : null;
            Refresh();
        }

        public void SetArguments(params object[] arguments)
        {
            _arguments = arguments;
            Refresh();
        }

        public void Refresh()
        {
            if (Text == null) return;
            var loc = GameServices.Localization;
            if (loc == null)
            {
                TextDirection.Apply(_text, key);
                return;
            }

            string value = _arguments != null ? loc.Format(key, _arguments) : loc.Get(key);
            TextDirection.Apply(_text, value);

            if (mirrorAlignment)
                _text.horizontalAlignment = TextDirection.MirrorAlignment(_baseAlignment, loc.IsRightToLeft);
        }
    }
}
