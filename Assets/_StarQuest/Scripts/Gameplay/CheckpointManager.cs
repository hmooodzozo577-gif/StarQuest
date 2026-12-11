using System;
using System.Collections.Generic;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Knows every checkpoint of the level and which one is active.</summary>
    public class CheckpointManager : MonoBehaviour
    {
        [SerializeField] private List<Checkpoint> checkpoints = new List<Checkpoint>();

        public Checkpoint Active { get; private set; }
        public IReadOnlyList<Checkpoint> Checkpoints => checkpoints;

        public event Action<Checkpoint> CheckpointActivated;

        private void Awake()
        {
            checkpoints.RemoveAll(c => c == null);
            foreach (var cp in checkpoints) cp.Activated += OnActivated;
        }

        private void OnDestroy()
        {
            foreach (var cp in checkpoints)
            {
                if (cp != null) cp.Activated -= OnActivated;
            }
        }

        private void OnActivated(Checkpoint checkpoint)
        {
            Active = checkpoint;
            CheckpointActivated?.Invoke(checkpoint);
        }

        /// <summary>Re-activates a checkpoint silently after a checkpoint restart.</summary>
        public bool RestoreActive(string checkpointId)
        {
            var cp = checkpoints.Find(c => c.CheckpointId == checkpointId);
            if (cp == null) return false;
            cp.Activate(false);
            Active = cp;
            return true;
        }

#if UNITY_EDITOR
        public void EditorSetCheckpoints(List<Checkpoint> list) => checkpoints = list;
#endif
    }
}
