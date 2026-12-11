using System;
using StarQuest.Localization;
using UnityEngine;

namespace StarQuest.SaveSystem
{
    /// <summary>
    /// Player preferences: language, music volume, sound-effects volume and fullscreen.
    /// Every change is applied immediately and saved locally through <see cref="SaveManager"/>.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float defaultMusicVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float defaultSfxVolume = 0.8f;
        [SerializeField] private bool defaultFullscreen = true;
        [SerializeField] private Vector2Int windowedResolution = new Vector2Int(1600, 900);

        public Language Language { get; private set; } = Language.English;
        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public bool Fullscreen { get; private set; }

        public event Action<Language> LanguageChanged;
        public event Action VolumesChanged;
        public event Action<bool> FullscreenChanged;

        private bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            var systemDefault = Application.systemLanguage == SystemLanguage.Arabic ? Language.Arabic : Language.English;
            Language = (Language)Mathf.Clamp(SaveManager.GetInt(SaveManager.LanguageKey, (int)systemDefault), 0, 1);
            MusicVolume = Mathf.Clamp01(SaveManager.GetFloat(SaveManager.MusicVolumeKey, defaultMusicVolume));
            SfxVolume = Mathf.Clamp01(SaveManager.GetFloat(SaveManager.SfxVolumeKey, defaultSfxVolume));
            Fullscreen = SaveManager.GetInt(SaveManager.FullscreenKey, defaultFullscreen ? 1 : 0) == 1;

            ApplyFullscreen();
        }

        /// <summary>Re-reads every value from storage (used by persistence tests).</summary>
        public void ReloadFromStorage()
        {
            _initialized = false;
            Initialize();
            LanguageChanged?.Invoke(Language);
            VolumesChanged?.Invoke();
        }

        public void SetLanguage(Language language)
        {
            if (language == Language) return;
            Language = language;
            SaveManager.SetInt(SaveManager.LanguageKey, (int)language);
            LanguageChanged?.Invoke(language);
        }

        public void SetMusicVolume(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, MusicVolume)) return;
            MusicVolume = value;
            SaveManager.SetFloat(SaveManager.MusicVolumeKey, value);
            VolumesChanged?.Invoke();
        }

        public void SetSfxVolume(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, SfxVolume)) return;
            SfxVolume = value;
            SaveManager.SetFloat(SaveManager.SfxVolumeKey, value);
            VolumesChanged?.Invoke();
        }

        public void SetFullscreen(bool fullscreen)
        {
            if (fullscreen == Fullscreen) return;
            Fullscreen = fullscreen;
            SaveManager.SetInt(SaveManager.FullscreenKey, fullscreen ? 1 : 0);
            ApplyFullscreen();
            FullscreenChanged?.Invoke(fullscreen);
        }

        private void ApplyFullscreen()
        {
#if !UNITY_EDITOR
            // Command-line overrides (e.g. -screen-fullscreen 0) used by automated runs win.
            if (HasCommandLineScreenOverride()) return;

            if (Fullscreen)
            {
                var native = Screen.currentResolution;
                Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(windowedResolution.x, windowedResolution.y, FullScreenMode.Windowed);
            }
#endif
        }

        private static bool HasCommandLineScreenOverride()
        {
            foreach (var arg in Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("-screen-fullscreen", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
