using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Gameplay;
using StarQuest.Player;

namespace StarQuest.Enemies
{
    /// <summary>
    /// Contact damage for enemies. The player avoids enemies (there is no combat);
    /// touching one removes a heart and plays an extra enemy-contact sound.
    /// </summary>
    public class EnemyDamage : Hazard
    {
        protected override void OnDamagedPlayer(PlayerHealth health)
        {
            GameServices.Audio?.PlaySfx(SoundId.EnemyContact, 0.8f);
        }
    }
}
