namespace StarQuest.Core
{
    /// <summary>
    /// Central list of scene names. Every scene listed here is added to the build settings
    /// by the editor builder (Tools > Star Quest > Build Everything).
    /// </summary>
    public static class SceneNames
    {
        public const string Bootstrap = "Bootstrap";
        public const string MainMenu = "MainMenu";
        public const string StoryIntro = "StoryIntro";
        public const string Level = "StarQuestLevel";

        public static readonly string[] All = { Bootstrap, MainMenu, StoryIntro, Level };
    }
}
