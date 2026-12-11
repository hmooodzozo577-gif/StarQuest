using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Moves a background layer with a fraction of the camera's movement.
    /// factor 0 = fixed in the world, factor 1 = glued to the camera (distant sky).
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Vector2 factor = new Vector2(0.5f, 0.2f);

        private Vector3 _startPosition;
        private Vector3 _cameraStart;
        private bool _initialized;

        public void Configure(Transform cam, Vector2 parallaxFactor)
        {
            cameraTransform = cam;
            factor = parallaxFactor;
        }

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized) return;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (cameraTransform == null) return;
            _startPosition = transform.position;
            // The layer was authored for a camera standing at the world origin.
            _cameraStart = new Vector3(0f, 0f, cameraTransform.position.z);
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (!_initialized) Initialize();
            if (!_initialized) return;
            Vector3 delta = cameraTransform.position - _cameraStart;
            transform.position = new Vector3(
                _startPosition.x + delta.x * factor.x,
                _startPosition.y + delta.y * factor.y,
                _startPosition.z);
        }
    }
}
