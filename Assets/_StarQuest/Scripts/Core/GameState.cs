namespace StarQuest.Core
{
    public enum GameState
    {
        /// <summary>Scene just loaded, systems initializing.</summary>
        Starting,
        Playing,
        Paused,
        /// <summary>Player died; waiting for the Game Over screen.</summary>
        Dying,
        GameOver,
        /// <summary>Player is entering the portal (short cutscene).</summary>
        EnteringPortal,
        Victory
    }
}
