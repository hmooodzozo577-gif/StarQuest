using StarQuest.Gameplay;
using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Core
{
    /// <summary>
    /// Scene-scoped list of the level's systems. UI and tests reach gameplay systems through
    /// this object instead of global singletons. References are wired by the level builder.
    /// </summary>
    public class LevelContext : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameStateManager stateManager;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private CollectibleManager collectibles;
        [SerializeField] private ScoreManager score;
        [SerializeField] private CheckpointManager checkpoints;
        [SerializeField] private PortalController portal;
        [SerializeField] private ZoneManager zones;
        [SerializeField] private CameraController cameraController;

        public static LevelContext Current { get; private set; }

        public GameManager Game => gameManager;
        public GameStateManager State => stateManager;
        public PlayerController Player => player;
        public PlayerHealth PlayerHealth => playerHealth;
        public CollectibleManager Collectibles => collectibles;
        public ScoreManager Score => score;
        public CheckpointManager Checkpoints => checkpoints;
        public PortalController Portal => portal;
        public ZoneManager Zones => zones;
        public CameraController Camera => cameraController;

        private void Awake()
        {
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
