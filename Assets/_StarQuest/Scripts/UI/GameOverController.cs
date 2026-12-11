using StarQuest.Localization;
using StarQuest.Player;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Game Over screen: failure message plus Restart from Checkpoint (only when a checkpoint
    /// was reached), Restart Level and Main Menu.
    /// </summary>
    public class GameOverController : UIPanel
    {
        [SerializeField] private LocalizedText messageLabel;
        [SerializeField] private Button checkpointButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private RectTransform brokenHeart;

        public Button CheckpointButton => checkpointButton;
        public Button RestartButton => restartButton;
        public Button MainMenuButton => mainMenuButton;

        private float _shownAt;

        public void Open(DeathCause cause, bool hasCheckpoint)
        {
            if (messageLabel != null)
                messageLabel.SetKey(cause == DeathCause.FellIntoPit ? "gameover.fell" : "gameover.hearts");

            checkpointButton.gameObject.SetActive(hasCheckpoint);
            firstSelected = hasCheckpoint ? checkpointButton : restartButton;
            _shownAt = Time.unscaledTime;
            Show();
        }

        private void Update()
        {
            if (brokenHeart == null) return;
            float t = Time.unscaledTime - _shownAt;
            float s = t < 0.35f ? Mathf.Lerp(0.3f, 1.12f, t / 0.35f) : 1f + Mathf.Sin(t * 2.2f) * 0.04f;
            brokenHeart.localScale = new Vector3(s, s, 1f);
        }
    }
}
