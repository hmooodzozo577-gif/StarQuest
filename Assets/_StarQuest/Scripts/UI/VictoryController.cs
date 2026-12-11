using StarQuest.Core;
using StarQuest.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>Victory screen: stars collected, total score, best score, celebration.</summary>
    public class VictoryController : UIPanel
    {
        [SerializeField] private LocalizedText starsLabel;
        [SerializeField] private LocalizedText goldenLabel;
        [SerializeField] private LocalizedText scoreLabel;
        [SerializeField] private LocalizedText bestLabel;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private UIConfetti confetti;
        [SerializeField] private RectTransform bigStar;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        public Button PlayAgainButton => playAgainButton;
        public Button MainMenuButton => mainMenuButton;

        private float _shownAt;

        public void Open(VictoryResult result)
        {
            starsLabel.SetArguments(result.OrdinaryStars, result.OrdinaryTotal);
            goldenLabel.SetArguments(result.GoldenStars, result.GoldenTotal);
            scoreLabel.SetArguments(result.Score);
            bestLabel.SetArguments(result.BestScore);
            if (newRecordBadge != null) newRecordBadge.SetActive(result.NewRecord);
            _shownAt = Time.unscaledTime;
            Show();
            if (confetti != null) confetti.Burst();
        }

        private void Update()
        {
            if (bigStar == null) return;
            float t = Time.unscaledTime - _shownAt;
            float s = t < 0.45f ? Mathf.Lerp(0.2f, 1.15f, t / 0.45f) : 1f + Mathf.Sin(t * 2f) * 0.05f;
            bigStar.localScale = new Vector3(s, s, 1f);
            bigStar.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 6f);
        }
    }
}
