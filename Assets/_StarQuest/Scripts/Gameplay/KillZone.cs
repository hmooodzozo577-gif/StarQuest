using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Invisible trigger below the level. Falling into a bottomless pit ends the run.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class KillZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.KillByPit();
        }
    }
}
