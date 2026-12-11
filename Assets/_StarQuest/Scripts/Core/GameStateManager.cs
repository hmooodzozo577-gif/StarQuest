using System;
using UnityEngine;

namespace StarQuest.Core
{
    /// <summary>
    /// Owns the current state of the level and the time scale. Pausing freezes
    /// physics and gameplay (Time.timeScale = 0) while UI keeps working because
    /// menus use unscaled time.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public GameState State { get; private set; } = GameState.Starting;

        public bool IsPlaying => State == GameState.Playing;

        /// <summary>(previous, current)</summary>
        public event Action<GameState, GameState> StateChanged;

        public void SetState(GameState next)
        {
            if (next == State) return;
            var previous = State;
            State = next;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;
            StateChanged?.Invoke(previous, next);
        }

        private void OnDestroy()
        {
            // Never leave the game frozen when the level unloads.
            if (State == GameState.Paused) Time.timeScale = 1f;
        }
    }
}
