using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Smooth side-scrolling camera: follows the player with look-ahead, uses platformer-style
    /// vertical framing (re-centres when the player lands), never shows outside the level
    /// bounds, and supports a small screen shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private PlayerController target;
        [SerializeField] private Vector2 offset = new Vector2(0f, 2.2f);
        [SerializeField, Min(0f)] private float lookAheadDistance = 2.2f;
        [SerializeField, Min(0.01f)] private float lookAheadSpeed = 3f;
        [SerializeField, Min(0.01f)] private float smoothTimeX = 0.16f;
        [SerializeField, Min(0.01f)] private float smoothTimeY = 0.32f;
        [Tooltip("World-space rectangle the camera view must stay inside.")]
        [SerializeField] private Rect levelBounds = new Rect(-6f, -4f, 280f, 22f);

        private Camera _camera;
        private float _lookAhead;
        private float _focusY;
        private Vector3 _velocity;
        private float _shakeTime;
        private float _shakeAmplitude;
        private float _shakeDuration;

        public Rect LevelBounds
        {
            get => levelBounds;
            set => levelBounds = value;
        }

        public PlayerController Target
        {
            get => target;
            set => target = value;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            Vector3 p = target.transform.position;

            // Look ahead in the direction the player is facing while running.
            float desiredLook = 0f;
            if (target.ControlEnabled && target.RunSpeed > 0.5f)
                desiredLook = target.IsFacingRight ? lookAheadDistance : -lookAheadDistance;
            _lookAhead = Mathf.MoveTowards(_lookAhead, desiredLook, lookAheadSpeed * dt);

            // Vertical framing: follow on landing, while climbing high, or when falling below the view centre.
            if (target.IsGrounded || p.y > _focusY + 3.2f || p.y < _focusY - 1.2f)
                _focusY = Mathf.Lerp(_focusY, p.y, 1f - Mathf.Exp(-6f * dt));

            Vector3 desired = new Vector3(p.x + offset.x + _lookAhead, _focusY + offset.y, transform.position.z);
            desired = Clamp(desired);

            Vector3 current = transform.position - ShakeOffset(0f);
            float x = Mathf.SmoothDamp(current.x, desired.x, ref _velocity.x, smoothTimeX, Mathf.Infinity, dt);
            float y = Mathf.SmoothDamp(current.y, desired.y, ref _velocity.y, smoothTimeY, Mathf.Infinity, dt);
            Vector3 next = Clamp(new Vector3(x, y, desired.z));

            transform.position = next + ShakeOffset(dt);
        }

        private Vector3 _lastShake;

        private Vector3 ShakeOffset(float dt)
        {
            if (dt <= 0f) return _lastShake;
            if (_shakeTime <= 0f)
            {
                _lastShake = Vector3.zero;
                return _lastShake;
            }
            _shakeTime -= dt;
            float strength = _shakeAmplitude * Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration));
            _lastShake = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * strength;
            return _lastShake;
        }

        public Vector3 Clamp(Vector3 position)
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            float halfH = _camera.orthographicSize;
            float halfW = halfH * _camera.aspect;
            float minX = levelBounds.xMin + halfW, maxX = levelBounds.xMax - halfW;
            float minY = levelBounds.yMin + halfH, maxY = levelBounds.yMax - halfH;
            position.x = minX > maxX ? levelBounds.center.x : Mathf.Clamp(position.x, minX, maxX);
            position.y = minY > maxY ? levelBounds.center.y : Mathf.Clamp(position.y, minY, maxY);
            return position;
        }

        /// <summary>Jumps the camera to the player instantly (level start, respawn).</summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 p = target.transform.position;
            _focusY = p.y;
            _lookAhead = 0f;
            _velocity = Vector3.zero;
            transform.position = Clamp(new Vector3(p.x + offset.x, p.y + offset.y, transform.position.z));
        }

        public void Shake(float amplitude, float duration)
        {
            _shakeAmplitude = amplitude;
            _shakeDuration = duration;
            _shakeTime = duration;
        }
    }
}
