using System;
using System.Collections.Generic;
using StarQuest.SaveSystem;
using TMPro;
using UnityEngine;

namespace StarQuest.Localization
{
    /// <summary>
    /// Centralized localization. All player-facing text lives in one tab-separated table
    /// (Localization/Strings.tsv: key, English, Arabic). Components display text through
    /// <see cref="LocalizedText"/>, which refreshes automatically when the language changes,
    /// so switching language never requires a restart.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        public const string TableResourcePath = "StarQuestStrings";

        [SerializeField] private TextAsset stringTable;
        [Tooltip("Font used for both languages (must contain Latin and Arabic presentation forms).")]
        [SerializeField] private TMP_FontAsset primaryFont;

        private Dictionary<string, string[]> _entries;
        private SettingsManager _settings;
        private Language _fallbackLanguage = Language.English;

        public Language CurrentLanguage => _settings != null ? _settings.Language : _fallbackLanguage;
        public bool IsRightToLeft => CurrentLanguage == Language.Arabic;
        public TMP_FontAsset PrimaryFont => primaryFont;
        public IReadOnlyDictionary<string, string[]> Entries => _entries;

        /// <summary>Raised after the language changed. LocalizedText components listen to it.</summary>
        public event Action LanguageChanged;

        public void Initialize(SettingsManager settings)
        {
            _settings = settings;
            LoadTable();
            if (_settings != null) _settings.LanguageChanged += OnSettingsLanguageChanged;
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.LanguageChanged -= OnSettingsLanguageChanged;
        }

        private void OnSettingsLanguageChanged(Language language)
        {
            LanguageChanged?.Invoke();
        }

        /// <summary>Changes the language through the settings (which also saves it).</summary>
        public void SetLanguage(Language language)
        {
            if (_settings != null)
            {
                _settings.SetLanguage(language);
            }
            else if (language != _fallbackLanguage)
            {
                _fallbackLanguage = language;
                LanguageChanged?.Invoke();
            }
        }

        public void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == Language.English ? Language.Arabic : Language.English);
        }

        private void LoadTable()
        {
            var asset = stringTable != null ? stringTable : Resources.Load<TextAsset>(TableResourcePath);
            _entries = asset != null ? ParseTable(asset.text) : new Dictionary<string, string[]>();
            if (asset == null) Debug.LogError("[StarQuest] Localization table not found.");
        }

        public bool HasKey(string key) => _entries != null && key != null && _entries.ContainsKey(key);

        public string Get(string key) => Get(key, CurrentLanguage);

        public string Get(string key, Language language)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (_entries != null && _entries.TryGetValue(key, out var values))
            {
                int index = (int)language;
                if (index < values.Length && !string.IsNullOrEmpty(values[index])) return values[index];
                if (values.Length > 0 && !string.IsNullOrEmpty(values[0])) return values[0];
            }
            Debug.LogWarning("[StarQuest] Missing localization key: " + key);
            return "#" + key;
        }

        public string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0) return pattern;
            try
            {
                return string.Format(pattern, args);
            }
            catch (FormatException)
            {
                Debug.LogWarning("[StarQuest] Bad format string for key: " + key);
                return pattern;
            }
        }

        /// <summary>
        /// Parses the TSV table. Lines starting with '#' are comments. Columns: key, English, Arabic.
        /// The two-character sequence \n inside a cell becomes a line break.
        /// </summary>
        public static Dictionary<string, string[]> ParseTable(string tsv)
        {
            var result = new Dictionary<string, string[]>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(tsv)) return result;

            var lines = tsv.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (var rawLine in lines)
            {
                if (string.IsNullOrWhiteSpace(rawLine) || rawLine.StartsWith("#")) continue;
                var cells = rawLine.Split('\t');
                if (cells.Length < 2) continue;

                string key = cells[0].Trim();
                if (key.Length == 0) continue;

                var values = new string[2];
                for (int i = 0; i < 2; i++)
                {
                    values[i] = i + 1 < cells.Length ? cells[i + 1].Replace("\\n", "\n").Trim() : string.Empty;
                }
                result[key] = values;
            }
            return result;
        }
    }
}
