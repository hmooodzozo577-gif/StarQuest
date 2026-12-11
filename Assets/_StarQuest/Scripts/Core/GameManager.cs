using System;
using System.Collections;
using StarQuest.Audio;
using StarQuest.Gameplay;
using StarQuest.Player;
using StarQuest.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarQuest.Core
{
    /// <summary>Summary of a completed run, shown on the Victory screen.</summary>
    public struct VictoryResult
    {
        public int OrdinaryStars;
        public int OrdinaryTotal;
        public int GoldenStars;
        public int GoldenTotal;
        public int Score;
        public int BestScore;
        public bool NewRecord;
    }

    /// <summary>
    /// Orchestrates one run of the level: start (fresh or from checkpoint), checkpoint
    /// snapshots, death and Game Over, portal entry and Victory, pause, and restarts.
    /// Gameplay systems stay independent and communicate with it through events.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private GameStateManager stateManager;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerAnimationController playerAnimation;
        [SerializeField] private CollectibleManager collectibles;
        [SerializeField] private ScoreManager score;
        [SerializeField] private CheckpointManager checkpoints;
        [SerializeField] private PortalController portal;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private ZoneManager zones;

        public GameStateManager StateManager => stateManager;
        public bool HasCheckpoint => RunState.HasCheckpoint;
        public LevelStartMode StartMode { get; private set; }
        public VictoryResult LastResult { get; private set; }

        private GameConfig Config => config != null ? config : GameConfig.Default;

        /// <summary>Raised when the Game Over screen should appear.</summary>
        public event Action<DeathCause> GameOverTriggered;
        public event Action<VictoryResult> VictoryAchieved;

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.Died += OnPlayerDied;
            if (checkpoints != null) checkpoints.CheckpointActivated += OnCheckpointActivated;
            if (portal != null) portal.EntryStarted += OnPortalEntryStarted;
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
            if (checkpoints != null) checkpoints.CheckpointActivated -= OnCheckpointActivated;
            if (portal != null) portal.EntryStarted -= OnPortalEntryStarted;
        }

        private void Start()
        {
            StartMode = RunState.ConsumeStartMode();
            if (StartMode == LevelStartMode.FromCheckpoint && RunState.Checkpoint != null)
                ApplySnapshot(RunState.Checkpoint);

            if (cameraController != null) cameraController.SnapToTarget();
            if (zones != null) zones.ForceRefresh(false);
            stateManager.SetState(GameState.Playing);
        }

        private void ApplySnapshot(CheckpointSnapshot snapshot)
        {
            collectibles.RestoreCollected(snapshot.CollectedStarIds);
            score.SetScore(snapshot.Score);
            checkpoints.RestoreActive(snapshot.CheckpointId);
            player.Teleport(snapshot.RespawnPosition);
            portal.Refresh(false);
        }

        private void OnCheckpointActivated(Checkpoint checkpoint)
        {
            var snapshot = new CheckpointSnapshot
            {
                CheckpointId = checkpoint.CheckpointId,
                RespawnPosition = checkpoint.RespawnPosition,
                Score = score.Score
            };
            snapshot.CollectedStarIds.UnionWith(collectibles.GetCollectedIds());
            RunState.SaveCheckpoint(snapshot);
        }

        private void OnPlayerDied(DeathCause cause)
        {
            if (stateManager.State != GameState.Playing && stateManager.State != GameState.Paused) return;
            stateManager.SetState(GameState.Dying);
            player.PlayDeath(cause == DeathCause.LostAllHearts);
            GameServices.Audio?.StopMusic(0.4f);
            if (cameraController != null && cause == DeathCause.LostAllHearts) cameraController.Shake(0.3f, 0.3f);
            StartCoroutine(ShowGameOverAfterDelay(cause));
        }

        private IEnumerator ShowGameOverAfterDelay(DeathCause cause)
        {
            float delay = cause == DeathCause.FellIntoPit ? 0.45f : Config.gameOverDelay;
            yield return new WaitForSeconds(delay);
            stateManager.SetState(GameState.GameOver);
            GameServices.Audio?.PlaySfx(SoundId.GameOver);
            GameServices.Audio?.PlayMusic(MusicId.GameOver, 0.2f);
            GameOverTriggered?.Invoke(cause);
        }

        private void OnPortalEntryStarted()
        {
            if (stateManager.State != GameState.Playing) return;
            stateManager.SetState(GameState.EnteringPortal);
            playerHealth.DamageEnabled = false;
            player.FreezeForCutscene();
            if (playerAnimation != null) playerAnimation.PlayVictory();
            StartCoroutine(PortalSequence());
        }

        private IEnumerator PortalSequence()
        {
            yield return portal.PlayEntryAnimation(player.transform);
            yield return new WaitForSeconds(0.25f);
            CompleteVictory();
        }

        private void CompleteVictory()
        {
            bool record = SaveManager.SubmitScore(score.Score, collectibles.OrdinaryCollected);
            LastResult = new VictoryResult
            {
                OrdinaryStars = collectibles.OrdinaryCollected,
                OrdinaryTotal = collectibles.OrdinaryTotal,
                GoldenStars = collectibles.GoldenCollected,
                GoldenTotal = collectibles.GoldenTotal,
                Score = score.Score,
                BestScore = SaveManager.BestScore,
                NewRecord = record
            };
            stateManager.SetState(GameState.Victory);
            GameServices.Audio?.PlaySfx(SoundId.Victory);
            GameServices.Audio?.PlayMusic(MusicId.Victory, 0.3f);
            VictoryAchieved?.Invoke(LastResult);
        }

        // ---------------------------------------------------------------- menu actions

        public void Pause()
        {
            if (stateManager.State != GameState.Playing) return;
            stateManager.SetState(GameState.Paused);
            GameServices.Audio?.SetMusicDuck(0.4f);
            GameServices.Audio?.PlaySfx(SoundId.Pause);
        }

        public void Resume()
        {
            if (stateManager.State != GameState.Paused) return;
            stateManager.SetState(GameState.Playing);
            GameServices.Audio?.SetMusicDuck(1f);
        }

        public void TogglePause()
        {
            if (stateManager.State == GameState.Playing) Pause();
            else if (stateManager.State == GameState.Paused) Resume();
        }

        public void RestartLevel()
        {
            RunState.PrepareFreshRun();
            LoadScene(SceneManager.GetActiveScene().name);
        }

        public void RestartFromCheckpoint()
        {
            if (!HasCheckpoint)
            {
                RestartLevel();
                return;
            }
            RunState.PrepareCheckpointRestart();
            LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMainMenu()
        {
            RunState.PrepareFreshRun();
            LoadScene(SceneNames.MainMenu);
        }

        private void LoadScene(string sceneName)
        {
            GameServices.Audio?.SetMusicDuck(1f);
            if (GameServices.Scenes != null)
            {
                GameServices.Scenes.Load(sceneName);
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}
