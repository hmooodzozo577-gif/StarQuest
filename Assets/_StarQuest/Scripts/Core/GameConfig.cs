using UnityEngine;

namespace StarQuest.Core
{
    /// <summary>
    /// Designer-facing rules of the game (scoring, health, portal requirement).
    /// Stored as a ScriptableObject so values can be tuned without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Star Quest/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Stars")]
        [Tooltip("Ordinary stars needed to unlock the Celestial Gateway portal.")]
        [Min(1)] public int starsRequiredForPortal = 12;
        [Tooltip("Score awarded by one ordinary star.")]
        [Min(0)] public int ordinaryStarPoints = 1;
        [Tooltip("Score awarded by one golden bonus star.")]
        [Min(0)] public int goldenStarPoints = 5;

        [Header("Health")]
        [Min(1)] public int maxHearts = 3;
        [Tooltip("Seconds of invulnerability after taking damage.")]
        [Min(0f)] public float invulnerabilityDuration = 1.2f;
        [Tooltip("Delay between the death animation and the Game Over screen.")]
        [Min(0f)] public float gameOverDelay = 1.1f;

        [Header("Messages")]
        [Tooltip("Minimum seconds between two 'portal locked' messages.")]
        [Min(0f)] public float lockedMessageCooldown = 2.5f;

        private static GameConfig _default;

        /// <summary>Fallback used by tests or when no asset is assigned.</summary>
        public static GameConfig Default
        {
            get
            {
                if (_default == null)
                {
                    _default = Resources.Load<GameConfig>("GameConfig");
                    if (_default == null) _default = CreateInstance<GameConfig>();
                }
                return _default;
            }
        }
    }
}
