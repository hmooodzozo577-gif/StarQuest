using System;
using StarQuest.Core;
using StarQuest.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Settings screen shared by the main menu and the pause menu: language, music volume,
    /// sound-effects volume, fullscreen. Every change is applied and saved immediately.
    /// </summary>
    public class SettingsPanel : UIPanel
    {
        [SerializeField] private Button englishButton;
        [SerializeField] private Button arabicButton;
        [SerializeField] private Graphic englishSelectedMark;
        [SerializeField] private Graphic arabicSelectedMark;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button backButton;

        private Action _onClosed;
        private bool _refreshing;

        protected override void Awake()
        {
            base.Awake();
            englishButton.onClick.AddListener(() => SetLanguage(Language.English));
            arabicButton.onClick.AddListener(() => SetLanguage(Language.Arabic));
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            backButton.onClick.AddListener(Close);
        }

        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            RefreshFromSettings();
            Show();
        }

        public void Close()
        {
            if (!IsOpen) return;
            Hide();
            var callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        private void RefreshFromSettings()
        {
            var settings = GameServices.Settings;
            if (settings == null) return;
            _refreshing = true;
            musicSlider.SetValueWithoutNotify(settings.MusicVolume);
            sfxSlider.SetValueWithoutNotify(settings.SfxVolume);
            fullscreenToggle.SetIsOnWithoutNotify(settings.Fullscreen);
            UpdateLanguageMarks(settings.Language);
            _refreshing = false;
        }

        private void UpdateLanguageMarks(Language language)
        {
            if (englishSelectedMark != null) englishSelectedMark.enabled = language == Language.English;
            if (arabicSelectedMark != null) arabicSelectedMark.enabled = language == Language.Arabic;
        }

        public void SetLanguage(Language language)
        {
            var settings = GameServices.Settings;
            if (settings == null) return;
            settings.SetLanguage(language);
            UpdateLanguageMarks(language);
        }

        private void OnMusicChanged(float value)
        {
            if (_refreshing) return;
            GameServices.Settings?.SetMusicVolume(value);
        }

        private void OnSfxChanged(float value)
        {
            if (_refreshing) return;
            GameServices.Settings?.SetSfxVolume(value);
            GameServices.Audio?.PlaySfx(Audio.SoundId.Star, 0.5f);
        }

        private void OnFullscreenChanged(bool value)
        {
            if (_refreshing) return;
            GameServices.Settings?.SetFullscreen(value);
        }
    }
}
