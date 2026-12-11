namespace StarQuest.Gameplay
{
    /// <summary>
    /// A platform that carries the player. The PlayerController detects it under its feet
    /// and adds the platform's velocity to its own, so riding is smooth and reliable.
    /// </summary>
    public class MovingPlatform : PathMover
    {
    }
}
