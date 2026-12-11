using StarQuest.Audio;
using StarQuest.Localization;
using StarQuest.SaveSystem;

namespace StarQuest.Core
{
    /// <summary>
    /// Small service registry for the few systems that must survive scene changes
    /// (audio, settings, localization, scene loading). They live on one persistent
    /// "StarQuestServices" object created by <see cref="GameBootstrap"/>.
    /// Gameplay systems do NOT use this registry; they are wired per scene through
    /// <see cref="LevelContext"/> and C# events.
    /// </summary>
    public static class GameServices
    {
        public static AudioManager Audio { get; internal set; }
        public static SettingsManager Settings { get; internal set; }
        public static LocalizationManager Localization { get; internal set; }
        public static SceneLoader Scenes { get; internal set; }

        public static bool IsReady => Settings != null && Localization != null && Audio != null && Scenes != null;
    }
}
