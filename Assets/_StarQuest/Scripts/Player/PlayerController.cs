using System;
using StarQuest.Gameplay;
using UnityEngine;

namespace StarQuest.Player
{
    /// <summary>
    /// 2D platformer movement: acceleration-based running, jumping with coyote time and
    /// input buffering, variable jump height, ground detection, riding moving platforms,
    /// knockback and facing direction. Physics runs in FixedUpdate; input is read in Update.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Collider2D bodyCollider;
        [Tooltip("Child transform holding the sprite; flipped to face the movement direction.")]
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0.01f)] private float groundCheckDepth = 0.08f;

        private Rigidbody2D _rb;
        private float _moveInput;
        private bool _jumpHeld;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _controlLockTimer;
        private float _groundIgnoreTimer;
        private float _relativeVelocityX;
        private float _inheritedVelocityX;
        private bool _isJumping;
        private bool _jumpCutApplied;
        private float _lastAirVelocityY;
        private MovingPlatform _platform;
        private readonly Collider2D[] _groundHits = new Collider2D[4];
        private ContactFilter2D _groundFilter;

        public PlayerMovementConfig Config => config;
        public IPlayerInputSource InputSource { get; set; }
        public bool ControlEnabled { get; private set; } = true;
        public bool IsGrounded { get; private set; }
        public bool IsFacingRight { get; private set; } = true;
        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        /// <summary>Horizontal speed relative to the ground or platform under the player.</summary>
        public float RunSpeed => Mathf.Abs(_relativeVelocityX);
        public Rigidbody2D Body => _rb;
        public int JumpCount { get; private set; }

        public event Action Jumped;
        /// <summary>Landing with the vertical impact speed (positive number).</summary>
        public event Action<float> Landed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (InputSource == null) InputSource = new KeyboardPlayerInput();
            if (config == null) config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            _rb.gravityScale = config.gravityScale;
            _groundFilter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
        }

        private void Update()
        {
            if (!ControlEnabled)
            {
                _moveInput = 0f;
                _jumpHeld = false;
                return;
            }

            _moveInput = Mathf.Clamp(InputSource.Horizontal, -1f, 1f);
            _jumpHeld = InputSource.JumpHeld;
            if (InputSource.ConsumeJumpPressed()) _jumpBufferTimer = config.jumpBufferTime;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            bool wasGrounded = IsGrounded;

            _groundIgnoreTimer -= dt;
            _controlLockTimer -= dt;
            _jumpBufferTimer -= dt;

            UpdateGrounded();

            if (IsGrounded)
            {
                _coyoteTimer = config.coyoteTime;
                _isJumping = false;
                _inheritedVelocityX = 0f;
                if (!wasGrounded) Landed?.Invoke(Mathf.Max(0f, -_lastAirVelocityY));
            }
            else
            {
                _coyoteTimer -= dt;
                _inheritedVelocityX = Mathf.MoveTowards(_inheritedVelocityX, 0f, 4f * dt);
            }

            Vector2 velocity = _rb.linearVelocity;
            Vector2 platformVelocity = IsGrounded && _platform != null ? _platform.Velocity : Vector2.zero;

            // Horizontal movement relative to the ground / platform.
            if (_controlLockTimer <= 0f)
            {
                float target = ControlEnabled ? _moveInput * config.maxSpeed : 0f;
                bool accelerating = Mathf.Abs(target) > 0.01f;
                float rate = IsGrounded
                    ? (accelerating ? config.groundAcceleration : config.groundDeceleration)
                    : (accelerating ? config.airAcceleration : config.airDeceleration);
                _relativeVelocityX = Mathf.MoveTowards(_relativeVelocityX, target, rate * dt);
            }
            velocity.x = _relativeVelocityX + (IsGrounded ? platformVelocity.x : _inheritedVelocityX);

            // Jump (only from the ground or within coyote time: no double jumps).
            if (ControlEnabled && _jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                velocity.y = config.jumpImpulse + Mathf.Max(0f, platformVelocity.y);
                _inheritedVelocityX = platformVelocity.x;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _groundIgnoreTimer = 0.1f;
                _isJumping = true;
                _jumpCutApplied = false;
                IsGrounded = false;
                _platform = null;
                JumpCount++;
                Jumped?.Invoke();
            }

            // Variable jump height: releasing early cuts the ascent.
            if (_isJumping && !_jumpHeld && velocity.y > 0f && !_jumpCutApplied)
            {
                velocity.y *= config.jumpCutMultiplier;
                _jumpCutApplied = true;
            }

            // Stick to platforms that move downwards.
            if (IsGrounded && !_isJumping && platformVelocity.y < 0f)
                velocity.y = Mathf.Min(velocity.y, platformVelocity.y);

            _rb.gravityScale = velocity.y < -0.01f ? config.gravityScale * config.fallGravityMultiplier : config.gravityScale;
            velocity.y = Mathf.Max(velocity.y, -config.maxFallSpeed);
            _rb.linearVelocity = velocity;

            if (!IsGrounded) _lastAirVelocityY = velocity.y;

            if (ControlEnabled && _controlLockTimer <= 0f && Mathf.Abs(_moveInput) > 0.01f)
                SetFacing(_moveInput > 0f);
        }

        private void UpdateGrounded()
        {
            if (_groundIgnoreTimer > 0f || bodyCollider == null || !bodyCollider.enabled)
            {
                IsGrounded = false;
                _platform = null;
                return;
            }

            Bounds b = bodyCollider.bounds;
            Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f + 0.01f);
            Vector2 size = new Vector2(b.size.x * 0.8f, groundCheckDepth);
            int count = Physics2D.OverlapBox(center, size, 0f, _groundFilter, _groundHits);

            IsGrounded = false;
            _platform = null;
            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit == null || hit == bodyCollider) continue;
                IsGrounded = true;
                var platform = hit.attachedRigidbody != null ? hit.attachedRigidbody.GetComponent<MovingPlatform>() : null;
                if (platform != null) _platform = platform;
            }

            // Still travelling upwards from a jump: not grounded yet.
            if (IsGrounded && _isJumping && _rb.linearVelocity.y > 0.1f && _platform == null) IsGrounded = false;
        }

        private void SetFacing(bool right)
        {
            if (right == IsFacingRight) return;
            IsFacingRight = right;
            if (visualRoot != null)
            {
                var s = visualRoot.localScale;
                s.x = Mathf.Abs(s.x) * (right ? 1f : -1f);
                visualRoot.localScale = s;
            }
        }

        public void SetControlEnabled(bool enabled)
        {
            ControlEnabled = enabled;
            if (!enabled)
            {
                _moveInput = 0f;
                _jumpBufferTimer = 0f;
                _jumpHeld = false;
            }
        }

        /// <summary>Pushes the player away from a damage source and briefly locks control.</summary>
        public void ApplyKnockback(Vector2 sourcePosition)
        {
            float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
            _relativeVelocityX = dir * config.knockbackVelocity.x;
            _inheritedVelocityX = 0f;
            _rb.linearVelocity = new Vector2(_relativeVelocityX, config.knockbackVelocity.y);
            _controlLockTimer = config.knockbackControlLock;
            _groundIgnoreTimer = 0.08f;
            _isJumping = false;
        }

        /// <summary>Moves the player instantly (respawn, tests) and clears motion.</summary>
        public void Teleport(Vector2 position)
        {
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector2.zero;
            _relativeVelocityX = 0f;
            _inheritedVelocityX = 0f;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _isJumping = false;
            Physics2D.SyncTransforms();
        }

        /// <summary>Classic death hop: the player pops up and falls out of the level.</summary>
        public void PlayDeath(bool hop)
        {
            SetControlEnabled(false);
            if (bodyCollider != null) bodyCollider.enabled = false;
            _rb.gravityScale = config.gravityScale;
            _rb.linearVelocity = hop ? new Vector2(0f, 9f) : new Vector2(0f, _rb.linearVelocity.y * 0.3f);
        }

        /// <summary>Stops physics so a cutscene (portal entry) can move the player.</summary>
        public void FreezeForCutscene()
        {
            SetControlEnabled(false);
            _rb.linearVelocity = Vector2.zero;
            _rb.bodyType = RigidbodyType2D.Kinematic;
        }

        private void OnDrawGizmosSelected()
        {
            var col = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
            if (col == null) return;
            Bounds b = col.bounds;
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(new Vector3(b.center.x, b.min.y - groundCheckDepth * 0.5f + 0.01f, 0f),
                new Vector3(b.size.x * 0.8f, groundCheckDepth, 0.1f));
        }
    }
}
