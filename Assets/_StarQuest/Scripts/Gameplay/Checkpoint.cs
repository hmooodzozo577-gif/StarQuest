using System;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Star-lantern checkpoint. Touching it saves the respawn position and a snapshot of the
    /// run (handled by GameManager), lights the lantern and plays an activation effect.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "checkpoint";
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private GameObject inactiveVisual;
        [SerializeField] private GameObject activeVisual;
        [SerializeField] private ParticleSystem activationBurst;
        [SerializeField] private ParticleSystem activeLoop;

        public string CheckpointId => checkpointId;
        public bool IsActive { get; private set; }
        public Vector2 RespawnPosition => respawnPoint != null ? (Vector2)respawnPoint.position : (Vector2)transform.position;

        /// <summary>Raised only for activations by the player (not for silent restores).</summary>
        public event Action<Checkpoint> Activated;

        private void Start()
        {
            ApplyVisuals();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActive) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;
            Activate(true);
        }

        public void Activate(bool withEffects)
        {
            if (IsActive && withEffects) return;
            IsActive = true;
            ApplyVisuals();

            if (!withEffects) return;
            if (activationBurst != null) activationBurst.Play();
            GameServices.Audio?.PlaySfx(SoundId.Checkpoint);
            Activated?.Invoke(this);
        }

        private void ApplyVisuals()
        {
            if (inactiveVisual != null) inactiveVisual.SetActive(!IsActive);
            if (activeVisual != null) activeVisual.SetActive(IsActive);
            if (activeLoop != null)
            {
                if (IsActive && !activeLoop.isPlaying) activeLoop.Play();
                else if (!IsActive) activeLoop.Stop();
            }
        }
    }
}
