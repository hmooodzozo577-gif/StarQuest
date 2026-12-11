using System;
using StarQuest.Core;
using UnityEngine;

namespace StarQuest.Player
{
    public enum DeathCause
    {
        LostAllHearts,
        FellIntoPit
    }

    /// <summary>
    /// Three-heart health system with knockback, temporary invulnerability and a flashing
    /// sprite after each hit. Raises events that the HUD and GameManager listen to.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private PlayerController controller;
        [SerializeField] private SpriteRenderer[] flashRenderers;
        [SerializeField] private Color hurtTint = new Color(1f, 0.45f, 0.5f, 1f);
        [SerializeField, Min(1f)] private float flashFrequency = 14f;

        private float _invulnerableTimer;
        private float _hurtTintTimer;

        public int MaxHearts => Config.maxHearts;
        public int CurrentHearts { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsInvulnerable => _invulnerableTimer > 0f;
        /// <summary>Disabled during the portal cutscene and victory.</summary>
        public bool DamageEnabled { get; set; } = true;
        public DeathCause LastDeathCause { get; private set; }

        private GameConfig Config => config != null ? config : GameConfig.Default;

        /// <summary>(current, max)</summary>
        public event Action<int, int> HealthChanged;
        /// <summary>Non-lethal hit, with the position of the damage source.</summary>
        public event Action<Vector2> Damaged;
        public event Action<DeathCause> Died;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<PlayerController>();
            CurrentHearts = MaxHearts;
        }

        private void Start()
        {
            HealthChanged?.Invoke(CurrentHearts, MaxHearts);
        }

        /// <summary>Removes hearts. Returns true when the damage was applied.</summary>
        public bool TakeDamage(int amount, Vector2 sourcePosition)
        {
            if (IsDead || !DamageEnabled || IsInvulnerable || amount <= 0) return false;

            CurrentHearts = Mathf.Max(0, CurrentHearts - amount);
            HealthChanged?.Invoke(CurrentHearts, MaxHearts);

            if (CurrentHearts == 0)
            {
                Die(DeathCause.LostAllHearts);
                return true;
            }

            _invulnerableTimer = Config.invulnerabilityDuration;
            _hurtTintTimer = 0.15f;
            if (controller != null) controller.ApplyKnockback(sourcePosition);
            Damaged?.Invoke(sourcePosition);
            return true;
        }

        /// <summary>Falling into a bottomless pit ends the run immediately.</summary>
        public void KillByPit()
        {
            if (IsDead || !DamageEnabled) return;
            CurrentHearts = 0;
            HealthChanged?.Invoke(CurrentHearts, MaxHearts);
            Die(DeathCause.FellIntoPit);
        }

        private void Die(DeathCause cause)
        {
            IsDead = true;
            LastDeathCause = cause;
            _invulnerableTimer = 0f;
            SetRenderersColor(Color.white);
            Died?.Invoke(cause);
        }

        public void ResetHealth()
        {
            IsDead = false;
            CurrentHearts = MaxHearts;
            _invulnerableTimer = 0f;
            SetRenderersColor(Color.white);
            HealthChanged?.Invoke(CurrentHearts, MaxHearts);
        }

        private void Update()
        {
            if (_invulnerableTimer <= 0f) return;

            _invulnerableTimer -= Time.deltaTime;
            _hurtTintTimer -= Time.deltaTime;

            if (_invulnerableTimer <= 0f)
            {
                SetRenderersColor(Color.white);
                return;
            }

            bool visible = Mathf.Repeat(Time.time * flashFrequency, 1f) > 0.35f;
            var color = _hurtTintTimer > 0f ? hurtTint : Color.white;
            color.a = visible ? 1f : 0.25f;
            SetRenderersColor(color);
        }

        private void SetRenderersColor(Color color)
        {
            if (flashRenderers == null) return;
            foreach (var r in flashRenderers)
            {
                if (r != null) r.color = color;
            }
        }
    }
}
