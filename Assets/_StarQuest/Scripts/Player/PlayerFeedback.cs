using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Gameplay;
using UnityEngine;

namespace StarQuest.Player
{
    /// <summary>
    /// Audio-visual feedback for the player: jump and landing sounds, landing dust,
    /// hurt sound and a small camera shake on damage.
    /// </summary>
    public class PlayerFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerController controller;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private ParticleSystem landingDust;
        [SerializeField] private ParticleSystem jumpDust;
        [SerializeField, Min(0f)] private float landingDustMinSpeed = 5f;
        [SerializeField] private CameraController cameraController;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<PlayerController>();
            if (health == null) health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.Jumped += OnJumped;
                controller.Landed += OnLanded;
            }
            if (health != null) health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.Jumped -= OnJumped;
                controller.Landed -= OnLanded;
            }
            if (health != null) health.Damaged -= OnDamaged;
        }

        public void SetCamera(CameraController cam) => cameraController = cam;

        private void OnJumped()
        {
            GameServices.Audio?.PlaySfx(SoundId.Jump);
            if (jumpDust != null) jumpDust.Play();
        }

        private void OnLanded(float impactSpeed)
        {
            if (impactSpeed < landingDustMinSpeed) return;
            GameServices.Audio?.PlaySfx(SoundId.Land, Mathf.Clamp01(impactSpeed / 14f) + 0.3f);
            if (landingDust != null) landingDust.Play();
        }

        private void OnDamaged(Vector2 source)
        {
            GameServices.Audio?.PlaySfx(SoundId.Damage);
            if (cameraController != null) cameraController.Shake(0.25f, 0.25f);
        }
    }
}
