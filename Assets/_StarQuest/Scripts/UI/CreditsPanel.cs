using System;
using System.Text;
using StarQuest.Core;
using StarQuest.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Credits: game title, the developer and their role.
    /// Roles are intentionally left as fields to complete after development (edit them in the
    /// Inspector on the MainMenu scene's Credits panel) - contributions are not invented.
    /// </summary>
    public class CreditsPanel : UIPanel
    {
        [Serializable]
        public class TeamMember
        {
            public string name;
            public string studentId;
            [Tooltip("Role in English. Leave empty to show 'Role: to be completed'.")]
            public string roleEnglish;
            [Tooltip("Role in Arabic. Leave empty to show the Arabic placeholder.")]
            public string roleArabic;
        }

        [SerializeField] private TeamMember[] members =
        {
            new TeamMember
            {
                name = "Mohammed Ziyad", studentId = "",
                roleEnglish = "Game Design, Programming & Production",
                roleArabic = "تصميم اللعبة والبرمجة والإنتاج"
            }
        };
        [SerializeField] private string supervisor = "";
        [SerializeField] private TMP_Text[] memberNameLabels;
        [SerializeField] private TMP_Text[] memberRoleLabels;
        [SerializeField] private TMP_Text supervisorLabel;
        [Tooltip("Shows the supervisor's name exactly as written above (not translated).")]
        [SerializeField] private TMP_Text supervisorNameLabel;
        [SerializeField] private Button backButton;

        private Action _onClosed;

        public TeamMember[] Members => members;

        protected override void Awake()
        {
            base.Awake();
            backButton.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            if (GameServices.Localization != null) GameServices.Localization.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (GameServices.Localization != null) GameServices.Localization.LanguageChanged -= Refresh;
        }

        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            Refresh();
            Show();
        }

        public void Close()
        {
            if (!IsOpen) return;
            Hide();
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        private void Refresh()
        {
            var loc = GameServices.Localization;
            bool arabic = loc != null && loc.IsRightToLeft;

            // Hide label slots that have no member.
            for (int i = members.Length; memberNameLabels != null && i < memberNameLabels.Length; i++)
                if (memberNameLabels[i] != null) memberNameLabels[i].gameObject.SetActive(false);
            for (int i = members.Length; memberRoleLabels != null && i < memberRoleLabels.Length; i++)
                if (memberRoleLabels[i] != null) memberRoleLabels[i].gameObject.SetActive(false);

            for (int i = 0; i < members.Length; i++)
            {
                var m = members[i];
                if (memberNameLabels != null && i < memberNameLabels.Length && memberNameLabels[i] != null)
                {
                    // Names and IDs are Latin text; keep them left-to-right.
                    TextDirection.Apply(memberNameLabels[i], string.IsNullOrEmpty(m.studentId) ? m.name : m.name + "  •  " + m.studentId);
                }
                if (memberRoleLabels != null && i < memberRoleLabels.Length && memberRoleLabels[i] != null)
                {
                    string role = arabic ? m.roleArabic : m.roleEnglish;
                    if (string.IsNullOrWhiteSpace(role)) role = loc != null ? loc.Get("credits.rolePending") : "Role: to be completed";
                    else if (loc != null) role = loc.Format("credits.role", role);
                    TextDirection.Apply(memberRoleLabels[i], role);
                }
            }

            bool hasSupervisor = !string.IsNullOrWhiteSpace(supervisor);
            if (supervisorLabel != null) supervisorLabel.gameObject.SetActive(hasSupervisor);
            if (supervisorNameLabel != null) supervisorNameLabel.gameObject.SetActive(hasSupervisor);
            if (hasSupervisor && supervisorLabel != null)
            {
                var sb = new StringBuilder();
                sb.Append(loc != null ? loc.Get("credits.supervisor") : "Supervisor");
                TextDirection.Apply(supervisorLabel, sb.ToString());
                if (supervisorNameLabel != null) TextDirection.Apply(supervisorNameLabel, supervisor);
            }
        }
    }
}
