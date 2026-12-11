using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Damages the player on contact (spikes, spike balls). Works with trigger and solid
    /// colliders. Repeated damage is prevented by the player's invulnerability window.
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 1;

        public int Damage => damage;

        private void OnTriggerEnter2D(Collider2D other) => TryDamage(other);
        private void OnTriggerStay2D(Collider2D other) => TryDamage(other);
        private void OnCollisionEnter2D(Collision2D collision) => TryDamage(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => TryDamage(collision.collider);

        private void TryDamage(Collider2D other)
        {
            if (!enabled || other == null) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;
            if (health.TakeDamage(damage, transform.position)) OnDamagedPlayer(health);
        }

        /// <summary>Hook for subclasses (e.g. enemy contact sound).</summary>
        protected virtual void OnDamagedPlayer(PlayerHealth health) { }
    }
}
