using System;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Short illustrated story introduction (3 pages) with a typewriter effect.
    /// Continue advances (or completes the current page); Skip goes straight to the level.
    /// </summary>
    public class StoryIntroController : MonoBehaviour
    {
        [Serializable]
        public class StoryPage
        {
            public Sprite illustration;
            public string textKey;
        }

        [SerializeField] private StoryPage[] pages = Array.Empty<StoryPage>();
        [SerializeField] private Image illustration;
        [SerializeField] private CanvasGroup illustrationGroup;
        [SerializeField] private LocalizedText storyText;
        [SerializeField] private TMP_Text pageIndicator;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button skipButton;
        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;

        private int _page = -1;
        private float _reveal;
        private float _pageShownAt;
        private bool _leaving;

        public int PageIndex => _page;
        public int PageCount => pages.Length;

        private void Start()
        {
            continueButton.onClick.AddListener(Continue);
            skipButton.onClick.AddListener(Skip);
            if (GameServices.Localization != null) GameServices.Localization.LanguageChanged += OnLanguageChanged;
            GameServices.Audio?.PlayMusic(MusicId.MainMenu, 1f);
            ShowPage(0);
            UIButtonFeedback.SuppressHoverSound(0.2f);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(continueButton.gameObject);
        }

        private void OnDestroy()
        {
            if (GameServices.Localization != null) GameServices.Localization.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged()
        {
            _reveal = float.MaxValue;
        }

        private void ShowPage(int index)
        {
            _page = Mathf.Clamp(index, 0, pages.Length - 1);
            var page = pages[_page];
            if (illustration != null) illustration.sprite = page.illustration;
            storyText.SetKey(page.textKey);
            _reveal = 0f;
            _pageShownAt = Time.unscaledTime;
            if (pageIndicator != null)
            {
                pageIndicator.isRightToLeftText = false;
                pageIndicator.text = (_page + 1) + " / " + pages.Length;
            }
            GameServices.Audio?.PlaySfx(SoundId.Whoosh, 0.5f);
        }

        private bool PageFullyShown => storyText.Text.maxVisibleCharacters >= storyText.Text.textInfo.characterCount;

        public void Continue()
        {
            if (_leaving) return;
            if (!PageFullyShown)
            {
                _reveal = float.MaxValue;
                return;
            }
            if (_page < pages.Length - 1) ShowPage(_page + 1);
            else StartLevel();
        }

        public void Skip()
        {
            StartLevel();
        }

        private void StartLevel()
        {
            if (_leaving) return;
            _leaving = true;
            RunState.PrepareFreshRun();
            if (GameServices.Scenes != null) GameServices.Scenes.Load(SceneNames.Level);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Level);
        }

        private void Update()
        {
            _reveal += Time.unscaledDeltaTime * charactersPerSecond;
            var text = storyText.Text;
            text.maxVisibleCharacters = _reveal >= 100000f ? 100000 : Mathf.FloorToInt(_reveal);

            if (illustrationGroup != null)
                illustrationGroup.alpha = Mathf.Clamp01((Time.unscaledTime - _pageShownAt) / 0.4f);
            if (illustration != null)
            {
                float s = 1f + (Time.unscaledTime - _pageShownAt) * 0.01f;
                illustration.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (Input.GetKeyDown(KeyCode.Escape)) Skip();
        }
    }
}
