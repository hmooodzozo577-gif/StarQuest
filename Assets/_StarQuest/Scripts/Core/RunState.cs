using System.Collections.Generic;
using UnityEngine;

namespace StarQuest.Core
{
    /// <summary>
    /// Snapshot taken when the checkpoint is activated. It is restored as a whole
    /// (stars, score, position) so a checkpoint restart is always consistent.
    /// </summary>
    public class CheckpointSnapshot
    {
        public string CheckpointId;
        public Vector2 RespawnPosition;
        public int Score;
        public readonly HashSet<string> CollectedStarIds = new HashSet<string>();

        public CheckpointSnapshot Clone()
        {
            var copy = new CheckpointSnapshot
            {
                CheckpointId = CheckpointId,
                RespawnPosition = RespawnPosition,
                Score = Score
            };
            copy.CollectedStarIds.UnionWith(CollectedStarIds);
            return copy;
        }
    }

    public enum LevelStartMode
    {
        /// <summary>Fresh run: everything reset.</summary>
        Fresh,
        /// <summary>Restart from the stored checkpoint snapshot.</summary>
        FromCheckpoint
    }

    /// <summary>
    /// Run-specific data that must survive a scene reload (but not an application restart).
    /// The level scene is reloaded for every restart, which naturally resets enemies,
    /// hazards and moving platforms; this class tells the new scene how to start.
    /// </summary>
    public static class RunState
    {
        public static CheckpointSnapshot Checkpoint { get; private set; }
        public static LevelStartMode NextStartMode { get; private set; } = LevelStartMode.Fresh;

        public static bool HasCheckpoint => Checkpoint != null;

        public static void SaveCheckpoint(CheckpointSnapshot snapshot)
        {
            Checkpoint = snapshot?.Clone();
        }

        public static void PrepareFreshRun()
        {
            Checkpoint = null;
            NextStartMode = LevelStartMode.Fresh;
        }

        public static void PrepareCheckpointRestart()
        {
            NextStartMode = HasCheckpoint ? LevelStartMode.FromCheckpoint : LevelStartMode.Fresh;
        }

        /// <summary>Called by the level once it has read the start mode.</summary>
        public static LevelStartMode ConsumeStartMode()
        {
            var mode = NextStartMode;
            NextStartMode = LevelStartMode.Fresh;
            if (mode == LevelStartMode.Fresh) Checkpoint = null;
            return mode;
        }
    }
}
