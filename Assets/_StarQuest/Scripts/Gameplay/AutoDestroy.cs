using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Destroys a temporary effect object after a delay.</summary>
    public class AutoDestroy : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float lifetime = 2f;

        private void Start()
        {
            Destroy(gameObject, lifetime);
        }
    }
}
