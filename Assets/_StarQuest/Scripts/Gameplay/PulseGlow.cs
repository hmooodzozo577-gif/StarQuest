using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.Gameplay
{
    /// <summary>Pulses the scale and/or alpha of a sprite or UI graphic (glows, highlights).</summary>
    public class PulseGlow : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 2f;
        [SerializeField] private Vector2 scaleRange = new Vector2(0.92f, 1.08f);
        [SerializeField] private Vector2 alphaRange = new Vector2(0.6f, 1f);
        [SerializeField] private bool useUnscaledTime = true;

        private SpriteRenderer _sprite;
        private Graphic _graphic;
        private Vector3 _baseScale;
        private float _phase;

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _graphic = GetComponent<Graphic>();
            _baseScale = transform.localScale;
            _phase = transform.position.x * 0.5f;
        }

        private void Update()
        {
            float t = (useUnscaledTime ? Time.unscaledTime : Time.time) * speed + _phase;
            float k = 0.5f + 0.5f * Mathf.Sin(t);
            transform.localScale = _baseScale * Mathf.Lerp(scaleRange.x, scaleRange.y, k);
            float a = Mathf.Lerp(alphaRange.x, alphaRange.y, k);
            if (_sprite != null)
            {
                var c = _sprite.color; c.a = a; _sprite.color = c;
            }
            else if (_graphic != null)
            {
                var c = _graphic.color; c.a = a; _graphic.color = c;
            }
        }
    }
}
