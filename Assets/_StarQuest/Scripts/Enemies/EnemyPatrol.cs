using UnityEngine;

namespace StarQuest.Enemies
{
    public enum PatrolMode
    {
        /// <summary>Walks between two x boundaries (Shadow Blob).</summary>
        BetweenPoints,
        /// <summary>Walks along its platform and turns at edges or walls (Moon Mushroom).</summary>
        PlatformEdges
    }

    /// <summary>
    /// Simple enemy movement. Uses a kinematic body so enemies never fall through platforms
    /// or get pushed out of their assigned area; they always stay inside [leftBound, rightBound].
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyPatrol : MonoBehaviour
    {
        [SerializeField] private PatrolMode mode = PatrolMode.BetweenPoints;
        [SerializeField, Min(0f)] private float speed = 2f;
        [SerializeField] private float leftBound = -2f;
        [SerializeField] private float rightBound = 2f;
        [SerializeField] private bool startMovingRight = true;
        [SerializeField] private LayerMask groundMask;
        [Tooltip("Half width of the enemy body, used for edge and wall checks.")]
        [SerializeField, Min(0.05f)] private float halfWidth = 0.4f;
        [SerializeField] private Transform visual;
        [Tooltip("Set if the sprite artwork faces right.")]
        [SerializeField] private bool artFacesRight = true;
        [SerializeField, Min(0f)] private float turnPause = 0.15f;

        private Rigidbody2D _rb;
        private int _direction;
        private float _pauseTimer;

        public float LeftBound => leftBound;
        public float RightBound => rightBound;
        public int Direction => _direction;
        public PatrolMode Mode => mode;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _direction = startMovingRight ? 1 : -1;
            UpdateFacing();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                return;
            }

            Vector2 pos = _rb.position;
            float nextX = pos.x + _direction * speed * dt;

            bool turn = false;
            if (nextX > rightBound && _direction > 0) turn = true;
            else if (nextX < leftBound && _direction < 0) turn = true;
            else if (mode == PatrolMode.PlatformEdges && (!HasGroundAhead(pos) || HasWallAhead(pos))) turn = true;

            if (turn)
            {
                _direction = -_direction;
                _pauseTimer = turnPause;
                UpdateFacing();
                return;
            }

            _rb.MovePosition(new Vector2(Mathf.Clamp(nextX, leftBound, rightBound), pos.y));
        }

        private bool HasGroundAhead(Vector2 pos)
        {
            Vector2 origin = new Vector2(pos.x + _direction * (halfWidth + 0.05f), pos.y + 0.1f);
            return Physics2D.Raycast(origin, Vector2.down, 0.6f, groundMask).collider != null;
        }

        private bool HasWallAhead(Vector2 pos)
        {
            Vector2 origin = new Vector2(pos.x, pos.y + 0.35f);
            return Physics2D.Raycast(origin, new Vector2(_direction, 0f), halfWidth + 0.1f, groundMask).collider != null;
        }

        private void UpdateFacing()
        {
            if (visual == null) return;
            var s = visual.localScale;
            bool faceRight = _direction > 0;
            s.x = Mathf.Abs(s.x) * (faceRight == artFacesRight ? 1f : -1f);
            visual.localScale = s;
        }

        public void Configure(PatrolMode patrolMode, float minX, float maxX, float moveSpeed, bool movingRight)
        {
            mode = patrolMode;
            leftBound = minX;
            rightBound = maxX;
            speed = moveSpeed;
            startMovingRight = movingRight;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            float y = transform.position.y + 0.2f;
            Gizmos.DrawLine(new Vector3(leftBound, y), new Vector3(rightBound, y));
        }
    }
}
