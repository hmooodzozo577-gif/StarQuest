using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Gentle floating motion for decorations, UI art and pickups.</summary>
    public class Bobbing : MonoBehaviour
    {
        [SerializeField] private Vector3 amplitude = new Vector3(0f, 0.15f, 0f);
        [SerializeField, Min(0f)] private float speed = 1.5f;
        [SerializeField] private float phase;
        [SerializeField] private bool useUnscaledTime = true;
        [SerializeField] private bool randomizePhase = true;

        private Vector3 _base;
        private RectTransform _rect;

        private void Awake()
        {
            _rect = transform as RectTransform;
            _base = _rect != null ? (Vector3)_rect.anchoredPosition : transform.localPosition;
            if (randomizePhase) phase += transform.position.x * 0.73f + transform.position.y * 0.21f;
        }

        private void Update()
        {
            float t = (useUnscaledTime ? Time.unscaledTime : Time.time) * speed + phase;
            Vector3 offset = amplitude * Mathf.Sin(t);
            if (_rect != null) _rect.anchoredPosition = _base + offset;
            else transform.localPosition = _base + offset;
        }
    }
}
