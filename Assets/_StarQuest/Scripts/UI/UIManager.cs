using StarQuest.Core;
using StarQuest.Gameplay;
using StarQuest.Player;
using UnityEngine;

namespace StarQuest.UI
{
    /// <summary>
    /// Level UI coordinator. Listens to gameplay events and opens the right screen:
    /// HUD, pause, settings, Game Over, Victory and on-screen messages. Also routes the
    /// Escape key (pause / back) so only one panel reacts to it.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private LevelContext context;
        [SerializeField] private HUDController hud;
        [SerializeField] private PauseMenuController pauseMenu;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private GameOverController gameOver;
        [SerializeField] private VictoryController victory;
        [SerializeField] private ConfirmDialog confirmDialog;
        [SerializeField] private MessageToast toast;
        [SerializeField] private MessageToast zoneBanner;
        [SerializeField] private CanvasGroup hudGroup;

        public HUDController Hud => hud;
        public PauseMenuController PauseMenu => pauseMenu;
        public SettingsPanel Settings => settings;
        public GameOverController GameOver => gameOver;
        public VictoryController Victory => victory;
        public MessageToast Toast => toast;
        public MessageToast ZoneBanner => zoneBanner;

        private GameManager Game => context.Game;

        private void Start()
        {
            pauseMenu.HideImmediate();
            settings.HideImmediate();
            gameOver.HideImmediate();
            victory.HideImmediate();
            if (confirmDialog != null) confirmDialog.HideImmediate();

            hud.Bind(context);

            context.State.StateChanged += OnStateChanged;
            Game.GameOverTriggered += OnGameOver;
            Game.VictoryAchieved += OnVictory;
            context.Checkpoints.CheckpointActivated += OnCheckpoint;
            context.Portal.Unlocked += OnPortalUnlocked;
            context.Portal.LockedApproached += OnPortalLocked;
            context.Zones.ZoneChanged += OnZoneChanged;

            pauseMenu.ResumeButton.onClick.AddListener(Game.Resume);
            pauseMenu.RestartButton.onClick.AddListener(() => Confirm("confirm.restart", Game.RestartLevel));
            pauseMenu.SettingsButton.onClick.AddListener(OpenSettingsFromPause);
            pauseMenu.MainMenuButton.onClick.AddListener(() => Confirm("confirm.mainmenu", Game.GoToMainMenu));

            gameOver.CheckpointButton.onClick.AddListener(Game.RestartFromCheckpoint);
            gameOver.RestartButton.onClick.AddListener(Game.RestartLevel);
            gameOver.MainMenuButton.onClick.AddListener(Game.GoToMainMenu);

            victory.PlayAgainButton.onClick.AddListener(Game.RestartLevel);
            victory.MainMenuButton.onClick.AddListener(Game.GoToMainMenu);

            if (Game.StartMode == LevelStartMode.FromCheckpoint)
                ShowMessage("message.respawn");
        }

        private void OnDestroy()
        {
            if (context == null) return;
            if (context.State != null) context.State.StateChanged -= OnStateChanged;
            if (context.Game != null)
            {
                context.Game.GameOverTriggered -= OnGameOver;
                context.Game.VictoryAchieved -= OnVictory;
            }
            if (context.Checkpoints != null) context.Checkpoints.CheckpointActivated -= OnCheckpoint;
            if (context.Portal != null)
            {
                context.Portal.Unlocked -= OnPortalUnlocked;
                context.Portal.LockedApproached -= OnPortalLocked;
            }
            if (context.Zones != null) context.Zones.ZoneChanged -= OnZoneChanged;
        }

        private void Confirm(string key, System.Action onYes)
        {
            if (confirmDialog == null)
            {
                onYes();
                return;
            }
            confirmDialog.Open(key, onYes);
        }

        private void OnStateChanged(GameState previous, GameState current)
        {
            if (current == GameState.Paused)
            {
                pauseMenu.Show();
            }
            else if (previous == GameState.Paused)
            {
                if (settings.IsOpen) settings.HideImmediate();
                if (confirmDialog != null && confirmDialog.IsOpen) confirmDialog.HideImmediate();
                pauseMenu.Hide();
            }

            if (hudGroup != null)
                hudGroup.alpha = current == GameState.Victory || current == GameState.GameOver ? 0f : 1f;
        }

        private void OpenSettingsFromPause()
        {
            settings.Open(() => pauseMenu.SelectDefault());
        }

        private void OnGameOver(DeathCause cause)
        {
            gameOver.Open(cause, Game.HasCheckpoint);
        }

        private void OnVictory(VictoryResult result)
        {
            victory.Open(result);
        }

        private void OnCheckpoint(Checkpoint checkpoint) => ShowMessage("message.checkpoint");
        private void OnPortalUnlocked() => ShowMessage("message.portalUnlocked");

        private void OnPortalLocked(int remaining)
        {
            var loc = GameServices.Localization;
            if (loc == null) return;
            string text = loc.Format("message.portalLocked", context.Portal.RequiredStars) + "\n" +
                          loc.Format("message.starsRemaining", remaining);
            toast.Show(text, 2.6f);
        }

        private void OnZoneChanged(ZoneManager.ZoneInfo zone)
        {
            var loc = GameServices.Localization;
            if (loc != null && zoneBanner != null) zoneBanner.Show(loc.Get(zone.nameKey), 2.4f);
        }

        private void ShowMessage(string key)
        {
            var loc = GameServices.Localization;
            if (loc != null) toast.Show(loc.Get(key));
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            if (confirmDialog != null && confirmDialog.IsOpen)
            {
                confirmDialog.Cancel();
                return;
            }
            if (settings.IsOpen)
            {
                settings.Close();
                return;
            }
            Game.TogglePause();
        }
    }
}
