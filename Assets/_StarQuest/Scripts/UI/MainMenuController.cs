using StarQuest.Audio;
using StarQuest.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>Main menu: Play, Settings, Credits, Quit (with confirmation) and a language shortcut.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private UIPanel mainPanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private CreditsPanel creditsPanel;
        [SerializeField] private ConfirmDialog confirmDialog;

        public Button PlayButton => playButton;
        public SettingsPanel Settings => settingsPanel;
        public CreditsPanel Credits => creditsPanel;
        public ConfirmDialog Confirm => confirmDialog;

        private void Start()
        {
            settingsPanel.HideImmediate();
            creditsPanel.HideImmediate();
            confirmDialog.HideImmediate();

            playButton.onClick.AddListener(OnPlay);
            settingsButton.onClick.AddListener(() => settingsPanel.Open(mainPanel.SelectDefault));
            creditsButton.onClick.AddListener(() => creditsPanel.Open(mainPanel.SelectDefault));
            quitButton.onClick.AddListener(() => confirmDialog.Open("confirm.quit", QuitGame));
            if (languageButton != null)
                languageButton.onClick.AddListener(() => GameServices.Localization?.ToggleLanguage());

            Time.timeScale = 1f;
            mainPanel.Show();
            GameServices.Audio?.PlayMusic(MusicId.MainMenu, 1f);
        }

        private void OnPlay()
        {
            RunState.PrepareFreshRun();
            GameServices.Scenes?.Load(SceneNames.StoryIntro);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (confirmDialog.IsOpen) confirmDialog.Cancel();
            else if (settingsPanel.IsOpen) settingsPanel.Close();
            else if (creditsPanel.IsOpen) creditsPanel.Close();
            else confirmDialog.Open("confirm.quit", QuitGame);
        }
    }
}
