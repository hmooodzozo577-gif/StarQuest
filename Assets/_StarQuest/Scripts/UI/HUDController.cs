using StarQuest.Core;
using StarQuest.Gameplay;
using StarQuest.Localization;
using StarQuest.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Gameplay HUD: three hearts, ordinary-star counter (x / 12 required for the portal),
    /// portal lock status, total score and a pause button.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Hearts")]
        [SerializeField] private Image[] hearts;
        [SerializeField] private Sprite heartFull;
        [SerializeField] private Sprite heartEmpty;

        [Header("Stars")]
        [SerializeField] private TMP_Text starCounter;
        [SerializeField] private RectTransform starIcon;
        [SerializeField] private Image portalStatusIcon;
        [SerializeField] private Sprite portalLockedSprite;
        [SerializeField] private Sprite portalUnlockedSprite;
        [SerializeField] private Color counterNormalColor = Color.white;
        [SerializeField] private Color counterCompleteColor = new Color(1f, 0.85f, 0.3f);

        [Header("Score")]
        [SerializeField] private LocalizedText scoreLabel;

        [Header("Pause")]
        [SerializeField] private Button pauseButton;

        private PlayerHealth _health;
        private CollectibleManager _collectibles;
        private ScoreManager _score;
        private GameManager _game;
        private int _shownHearts = -1;
        private float[] _heartPunch;
        private float _starPunch;

        public string StarCounterText => starCounter != null ? starCounter.text : string.Empty;
        public int VisibleHearts { get; private set; }

        public void Bind(LevelContext context)
        {
            _health = context.PlayerHealth;
            _collectibles = context.Collectibles;
            _score = context.Score;
            _game = context.Game;

            _health.HealthChanged += OnHealthChanged;
            _collectibles.StarsChanged += OnStarsChanged;
            _collectibles.StarCollected += OnStarCollected;
            _score.ScoreChanged += OnScoreChanged;
            if (pauseButton != null) pauseButton.onClick.AddListener(() => _game.Pause());

            _heartPunch = new float[hearts.Length];
            OnHealthChanged(_health.CurrentHearts, _health.MaxHearts);
            OnStarsChanged();
            OnScoreChanged(_score.Score);
        }

        private void OnDestroy()
        {
            if (_health != null) _health.HealthChanged -= OnHealthChanged;
            if (_collectibles != null)
            {
                _collectibles.StarsChanged -= OnStarsChanged;
                _collectibles.StarCollected -= OnStarCollected;
            }
            if (_score != null) _score.ScoreChanged -= OnScoreChanged;
        }

        private void OnHealthChanged(int current, int max)
        {
            VisibleHearts = current;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(i < max);
                bool full = i < current;
                hearts[i].sprite = full ? heartFull : heartEmpty;
                if (_shownHearts >= 0 && i < _shownHearts && !full) _heartPunch[i] = 1f;
            }
            _shownHearts = current;
        }

        private void OnStarsChanged()
        {
            int collected = _collectibles.OrdinaryCollected;
            int required = _collectibles.RequiredForPortal;
            bool met = collected >= required;
            // Before unlocking: progress toward the requirement. After: total found in the level.
            starCounter.isRightToLeftText = false;
            starCounter.text = met
                ? collected + " / " + _collectibles.OrdinaryTotal
                : collected + " / " + required;
            starCounter.color = met ? counterCompleteColor : counterNormalColor;
            if (portalStatusIcon != null) portalStatusIcon.sprite = met ? portalUnlockedSprite : portalLockedSprite;
        }

        private void OnStarCollected(StarCollectible star)
        {
            _starPunch = 1f;
        }

        private void OnScoreChanged(int score)
        {
            if (scoreLabel != null) scoreLabel.SetArguments(score);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_heartPunch != null)
            {
                for (int i = 0; i < hearts.Length; i++)
                {
                    _heartPunch[i] = Mathf.Max(0f, _heartPunch[i] - dt * 2.5f);
                    float s = 1f + Mathf.Sin(_heartPunch[i] * Mathf.PI) * 0.45f;
                    hearts[i].rectTransform.localScale = new Vector3(s, s, 1f);
                }
            }
            if (starIcon != null)
            {
                _starPunch = Mathf.Max(0f, _starPunch - dt * 3f);
                float s = 1f + Mathf.Sin(_starPunch * Mathf.PI) * 0.35f;
                starIcon.localScale = new Vector3(s, s, 1f);
                starIcon.localRotation = Quaternion.Euler(0f, 0f, _starPunch * 40f);
            }
        }
    }
}
