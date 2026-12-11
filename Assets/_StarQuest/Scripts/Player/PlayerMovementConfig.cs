using UnityEngine;

namespace StarQuest.Player
{
    /// <summary>
    /// Tuning values for the player's movement. Assigned to the PlayerController;
    /// edit the asset (ScriptableObjects/PlayerMovementConfig) to retune the feel.
    /// </summary>
    [CreateAssetMenu(menuName = "Star Quest/Player Movement Config", fileName = "PlayerMovementConfig")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Horizontal")]
        [Tooltip("Run speed in units/second (reduced 30% from 6 after team feedback).")]
        [Min(0f)] public float maxSpeed = 4.2f;
        [Min(0f)] public float groundAcceleration = 49f;
        [Min(0f)] public float groundDeceleration = 60f;
        [Min(0f)] public float airAcceleration = 32f;
        [Min(0f)] public float airDeceleration = 21f;

        [Header("Jump")]
        [Tooltip("Upward velocity applied when jumping.")]
        [Min(0f)] public float jumpImpulse = 12f;
        [Min(0f)] public float gravityScale = 3f;
        [Tooltip("Extra gravity while falling for a snappier arc.")]
        [Min(1f)] public float fallGravityMultiplier = 1.4f;
        [Tooltip("Upward velocity multiplier when the jump button is released early (short hop).")]
        [Range(0.1f, 1f)] public float jumpCutMultiplier = 0.5f;
        [Min(1f)] public float maxFallSpeed = 18f;

        [Header("Forgiveness")]
        [Tooltip("Seconds after leaving a ledge during which a jump is still allowed.")]
        [Min(0f)] public float coyoteTime = 0.1f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        [Min(0f)] public float jumpBufferTime = 0.1f;

        [Header("Damage")]
        public Vector2 knockbackVelocity = new Vector2(5.5f, 7f);
        [Min(0f)] public float knockbackControlLock = 0.25f;

        /// <summary>Theoretical apex height of a full jump (units). Used by level-design tests.</summary>
        public float FullJumpHeight => jumpImpulse * jumpImpulse / (2f * Mathf.Abs(Physics2D.gravity.y) * gravityScale);
    }
}
