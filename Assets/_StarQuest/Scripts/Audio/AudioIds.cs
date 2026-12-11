namespace StarQuest.Audio
{
    /// <summary>Every sound effect in the game. Mapped to clips in the AudioLibrary asset.</summary>
    public enum SoundId
    {
        ButtonHover,
        ButtonClick,
        Jump,
        Land,
        Star,
        GoldenStar,
        Damage,
        EnemyContact,
        Checkpoint,
        PortalLocked,
        PortalUnlocked,
        PortalEnter,
        Victory,
        GameOver,
        Pause,
        Whoosh
    }

    /// <summary>Background music tracks.</summary>
    public enum MusicId
    {
        None,
        MainMenu,
        StarlightMeadows,
        CrystalCaverns,
        CelestialGateway,
        Victory,
        GameOver
    }
}
