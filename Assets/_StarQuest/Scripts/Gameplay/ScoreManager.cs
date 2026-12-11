using System;
using StarQuest.Core;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Score rules: ordinary star = 1 point, golden star = 5 points (values in GameConfig).
    /// Maximum score with all 16 ordinary and 3 golden stars = 31.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private CollectibleManager collectibles;

        public int Score { get; private set; }

        public event Action<int> ScoreChanged;
        /// <summary>(points, world position) for floating "+5" feedback.</summary>
        public event Action<int, Vector3> PointsAwarded;

        private GameConfig Config => config != null ? config : GameConfig.Default;

        public static int PointsFor(StarType type, GameConfig cfg)
        {
            return type == StarType.Golden ? cfg.goldenStarPoints : cfg.ordinaryStarPoints;
        }

        private void OnEnable()
        {
            if (collectibles != null) collectibles.StarCollected += OnStarCollected;
        }

        private void OnDisable()
        {
            if (collectibles != null) collectibles.StarCollected -= OnStarCollected;
        }

        private void OnStarCollected(StarCollectible star)
        {
            int points = PointsFor(star.Type, Config);
            AddPoints(points);
            PointsAwarded?.Invoke(points, star.transform.position);
        }

        public void AddPoints(int points)
        {
            if (points == 0) return;
            Score += points;
            ScoreChanged?.Invoke(Score);
        }

        public void SetScore(int score)
        {
            Score = Mathf.Max(0, score);
            ScoreChanged?.Invoke(Score);
        }
    }
}
