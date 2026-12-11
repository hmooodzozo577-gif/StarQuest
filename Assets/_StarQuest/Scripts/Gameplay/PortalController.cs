using System;
using System.Collections;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Player;
using TMPro;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// The Celestial Gateway. Stays locked until the player holds enough ordinary stars
    /// (golden stars never count). When unlocked it glows, and the player enters it with E.
    /// </summary>
    public class PortalController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private CollectibleManager collectibles;
        [SerializeField] private PlayerController player;

        [Header("Visuals")]
        [SerializeField] private GameObject lockedVisual;
        [SerializeField] private GameObject unlockedVisual;
        [SerializeField] private ParticleSystem unlockBurst;
        [SerializeField] private ParticleSystem unlockedLoop;
        [SerializeField] private TMP_Text requirementLabel;
        [SerializeField] private GameObject interactPrompt;
        [SerializeField] private Transform entryPoint;

        private float _lastLockedMessageTime = -100f;
        private bool _entering;

        public bool IsUnlocked { get; private set; }
        public bool PlayerInside { get; private set; }
        public int RequiredStars => Config.starsRequiredForPortal;
        public int RemainingStars => collectibles != null ? Mathf.Max(0, RequiredStars - collectibles.OrdinaryCollected) : RequiredStars;

        private GameConfig Config => config != null ? config : GameConfig.Default;

        /// <summary>Raised when the portal unlocks during play (with effects).</summary>
        public event Action Unlocked;
        /// <summary>Raised when the player reaches the locked portal; argument = stars still needed.</summary>
        public event Action<int> LockedApproached;
        /// <summary>Raised when the player presses E at the unlocked portal.</summary>
        public event Action EntryStarted;

        private void OnEnable()
        {
            if (collectibles != null) collectibles.StarsChanged += OnStarsChanged;
        }

        private void OnDisable()
        {
            if (collectibles != null) collectibles.StarsChanged -= OnStarsChanged;
        }

        private void Start()
        {
            Refresh(false);
            if (interactPrompt != null) interactPrompt.SetActive(false);
        }

        private void OnStarsChanged() => Refresh(true);

        /// <summary>Recalculates the locked/unlocked state from the star count.</summary>
        public void Refresh(bool withEffects)
        {
            int collected = collectibles != null ? collectibles.OrdinaryCollected : 0;
            if (requirementLabel != null)
                requirementLabel.text = Mathf.Min(collected, RequiredStars) + " / " + RequiredStars;

            bool met = collectibles != null && collectibles.PortalRequirementMet;
            if (met && !IsUnlocked) Unlock(withEffects);
            else if (!met && IsUnlocked) SetLockedVisuals();
            else ApplyVisuals();
        }

        private void Unlock(bool withEffects)
        {
            IsUnlocked = true;
            ApplyVisuals();
            if (!withEffects) return;
            if (unlockBurst != null) unlockBurst.Play();
            GameServices.Audio?.PlaySfx(SoundId.PortalUnlocked);
            Unlocked?.Invoke();
        }

        private void SetLockedVisuals()
        {
            IsUnlocked = false;
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (lockedVisual != null) lockedVisual.SetActive(!IsUnlocked);
            if (unlockedVisual != null) unlockedVisual.SetActive(IsUnlocked);
            if (unlockedLoop != null)
            {
                if (IsUnlocked && !unlockedLoop.isPlaying) unlockedLoop.Play();
                else if (!IsUnlocked) unlockedLoop.Stop();
            }
            if (interactPrompt != null) interactPrompt.SetActive(IsUnlocked && PlayerInside && !_entering);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            PlayerInside = true;

            if (!IsUnlocked)
            {
                if (Time.time - _lastLockedMessageTime >= Config.lockedMessageCooldown)
                {
                    _lastLockedMessageTime = Time.time;
                    GameServices.Audio?.PlaySfx(SoundId.PortalLocked);
                    LockedApproached?.Invoke(RemainingStars);
                }
            }
            ApplyVisuals();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            PlayerInside = false;
            ApplyVisuals();
        }

        private bool IsPlayer(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            return health != null && !health.IsDead;
        }

        private void Update()
        {
            if (!PlayerInside || !IsUnlocked || _entering || player == null) return;
            if (!player.ControlEnabled) return;
            if (player.InputSource != null && player.InputSource.ConsumeInteractPressed()) BeginEntry();
        }

        /// <summary>Starts the portal entry (also callable from tests).</summary>
        public bool BeginEntry()
        {
            if (!IsUnlocked || _entering) return false;
            _entering = true;
            ApplyVisuals();
            GameServices.Audio?.PlaySfx(SoundId.PortalEnter);
            EntryStarted?.Invoke();
            return true;
        }

        /// <summary>Pulls the player into the portal, spinning and shrinking. Uses scaled time.</summary>
        public IEnumerator PlayEntryAnimation(Transform playerTransform, float duration = 1.2f)
        {
            if (playerTransform == null) yield break;
            Vector3 start = playerTransform.position;
            Vector3 target = entryPoint != null ? entryPoint.position : transform.position;
            Vector3 startScale = playerTransform.localScale;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float ease = k * k * (3f - 2f * k);
                playerTransform.position = Vector3.Lerp(start, target, ease);
                playerTransform.localScale = Vector3.Lerp(startScale, startScale * 0.05f, ease * ease);
                playerTransform.rotation = Quaternion.Euler(0f, 0f, -720f * ease * ease);
                yield return null;
            }
            playerTransform.localScale = Vector3.zero;
        }
    }
}
