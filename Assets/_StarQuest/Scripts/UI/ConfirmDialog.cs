using System;
using StarQuest.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>Localized yes/no confirmation dialog (e.g. "Quit the game?").</summary>
    public class ConfirmDialog : UIPanel
    {
        [SerializeField] private LocalizedText message;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onYes;
        private Action _onNo;

        protected override void Awake()
        {
            base.Awake();
            yesButton.onClick.AddListener(OnYes);
            noButton.onClick.AddListener(OnNo);
        }

        public void Open(string messageKey, Action onYes, Action onNo = null)
        {
            _onYes = onYes;
            _onNo = onNo;
            if (message != null) message.SetKey(messageKey);
            Show();
        }

        private void OnYes()
        {
            var action = _onYes;
            Hide();
            action?.Invoke();
        }

        private void OnNo()
        {
            var action = _onNo;
            Hide();
            RestorePreviousSelection();
            action?.Invoke();
        }

        public void Cancel() => OnNo();
    }
}
