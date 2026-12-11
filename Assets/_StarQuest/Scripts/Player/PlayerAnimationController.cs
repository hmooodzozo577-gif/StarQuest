using UnityEngine;

namespace StarQuest.Player
{
    /// <summary>
    /// Feeds the player's Animator: Idle, Run, Jump, Fall, Hurt, Victory and Dead states
    /// are selected by the parameters below (see Animations/Player/Player.controller).
    /// </summary>
    public class PlayerAnimationController : MonoBehaviour
    {
        public static readonly int SpeedParam = Animator.StringToHash("Speed");
        public static readonly int GroundedParam = Animator.StringToHash("Grounded");
        public static readonly int VerticalSpeedParam = Animator.StringToHash("VerticalSpeed");
        public static readonly int HurtParam = Animator.StringToHash("Hurt");
        public static readonly int DeadParam = Animator.StringToHash("Dead");
        public static readonly int VictoryParam = Animator.StringToHash("Victory");

        [SerializeField] private Animator animator;
        [SerializeField] private PlayerController controller;
        [SerializeField] private PlayerHealth health;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<PlayerController>();
            if (health == null) health = GetComponent<PlayerHealth>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void Update()
        {
            if (animator == null || controller == null) return;
            animator.SetFloat(SpeedParam, controller.ControlEnabled ? controller.RunSpeed : 0f);
            animator.SetBool(GroundedParam, controller.IsGrounded);
            animator.SetFloat(VerticalSpeedParam, controller.Velocity.y);
        }

        private void OnDamaged(Vector2 source)
        {
            if (animator != null) animator.SetTrigger(HurtParam);
        }

        private void OnDied(DeathCause cause)
        {
            if (animator != null) animator.SetBool(DeadParam, true);
        }

        public void PlayVictory()
        {
            if (animator != null) animator.SetBool(VictoryParam, true);
        }
    }
}
