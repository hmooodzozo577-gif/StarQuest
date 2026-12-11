using System;
using System.Collections.Generic;
using StarQuest.Core;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Tracks every star in the level: how many ordinary and golden stars were collected
    /// and whether the portal requirement is met. Can snapshot and restore the collected set.
    /// </summary>
    public class CollectibleManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private List<StarCollectible> stars = new List<StarCollectible>();

        public int OrdinaryCollected { get; private set; }
        public int OrdinaryTotal { get; private set; }
        public int GoldenCollected { get; private set; }
        public int GoldenTotal { get; private set; }
        public int RequiredForPortal => Config.starsRequiredForPortal;
        public bool PortalRequirementMet => OrdinaryCollected >= RequiredForPortal;
        public IReadOnlyList<StarCollectible> Stars => stars;

        private GameConfig Config => config != null ? config : GameConfig.Default;

        /// <summary>Raised for every star picked up during play.</summary>
        public event Action<StarCollectible> StarCollected;
        /// <summary>Raised whenever any counter changes (collection or restore).</summary>
        public event Action StarsChanged;

        private void Awake()
        {
            stars.RemoveAll(s => s == null);
            OrdinaryTotal = 0;
            GoldenTotal = 0;
            foreach (var star in stars)
            {
                if (star.Type == StarType.Ordinary) OrdinaryTotal++;
                else GoldenTotal++;
                star.Collected += OnStarCollected;
            }
        }

        private void OnDestroy()
        {
            foreach (var star in stars)
            {
                if (star != null) star.Collected -= OnStarCollected;
            }
        }

        private void OnStarCollected(StarCollectible star)
        {
            if (star.Type == StarType.Ordinary) OrdinaryCollected++;
            else GoldenCollected++;
            StarCollected?.Invoke(star);
            StarsChanged?.Invoke();
        }

        public List<string> GetCollectedIds()
        {
            var ids = new List<string>();
            foreach (var star in stars)
            {
                if (star.IsCollected) ids.Add(star.StarId);
            }
            return ids;
        }

        /// <summary>Marks the given stars as collected (no effects) and recomputes the counters.</summary>
        public void RestoreCollected(ICollection<string> collectedIds)
        {
            OrdinaryCollected = 0;
            GoldenCollected = 0;
            foreach (var star in stars)
            {
                if (collectedIds != null && collectedIds.Contains(star.StarId) && !star.IsCollected)
                    star.MarkCollectedSilently();

                if (!star.IsCollected) continue;
                if (star.Type == StarType.Ordinary) OrdinaryCollected++;
                else GoldenCollected++;
            }
            StarsChanged?.Invoke();
        }

        public StarCollectible FindStar(string id) => stars.Find(s => s.StarId == id);

#if UNITY_EDITOR
        public void EditorSetStars(List<StarCollectible> list) => stars = list;
#endif
    }
}
