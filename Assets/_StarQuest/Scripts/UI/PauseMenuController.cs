using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>Pause menu: Resume, Restart Level, Settings, Main Menu.</summary>
    public class PauseMenuController : UIPanel
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;

        public Button ResumeButton => resumeButton;
        public Button RestartButton => restartButton;
        public Button SettingsButton => settingsButton;
        public Button MainMenuButton => mainMenuButton;
    }
}
