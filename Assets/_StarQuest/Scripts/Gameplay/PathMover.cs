using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Moves a kinematic Rigidbody2D back and forth between two points with eased ends and
    /// an optional pause. Used by moving platforms and moving hazards.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PathMover : MonoBehaviour
    {
        [Tooltip("Offset of the first end point from the starting position.")]
        [SerializeField] private Vector2 pointAOffset = Vector2.zero;
        [Tooltip("Offset of the second end point from the starting position.")]
        [SerializeField] private Vector2 pointBOffset = new Vector2(4f, 0f);
        [SerializeField, Min(0.1f)] private float speed = 2.5f;
        [SerializeField, Min(0f)] private float waitTime = 0.4f;
        [Tooltip("Starting progress along the path (0 = A, 1 = B).")]
        [SerializeField, Range(0f, 1f)] private float startProgress = 0f;

        private Rigidbody2D _rb;
        private Vector2 _origin;
        private float _progress;
        private int _direction = 1;
        private float _waitTimer;

        public Vector2 Velocity { get; private set; }
        public Vector2 PointA => _origin + pointAOffset;
        public Vector2 PointB => _origin + pointBOffset;

        protected virtual void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _origin = transform.position;
            _progress = startProgress;
            transform.position = Evaluate(_progress);
            _rb.position = transform.position;
        }

        private float Duration => Mathf.Max(0.05f, Vector2.Distance(PointA, PointB) / speed);

        private Vector2 Evaluate(float progress)
        {
            return Vector2.Lerp(PointA, PointB, Mathf.SmoothStep(0f, 1f, progress));
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (_waitTimer > 0f)
            {
                _waitTimer -= dt;
                Velocity = Vector2.zero;
                return;
            }

            _progress += _direction * dt / Duration;
            if (_progress >= 1f || _progress <= 0f)
            {
                _progress = Mathf.Clamp01(_progress);
                _direction = -_direction;
                _waitTimer = waitTime;
            }

            Vector2 next = Evaluate(_progress);
            Velocity = (next - _rb.position) / dt;
            _rb.MovePosition(next);
        }

        private void OnDrawGizmos()
        {
            Vector2 origin = Application.isPlaying ? _origin : (Vector2)transform.position;
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.DrawLine(origin + pointAOffset, origin + pointBOffset);
            Gizmos.DrawWireSphere(origin + pointAOffset, 0.15f);
            Gizmos.DrawWireSphere(origin + pointBOffset, 0.15f);
        }
    }
}
