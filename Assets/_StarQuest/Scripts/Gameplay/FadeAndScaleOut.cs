using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>One-shot flash: a sprite grows and fades away (collect / unlock bursts).</summary>
    public class FadeAndScaleOut : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float duration = 0.45f;
        [SerializeField, Min(1f)] private float endScale = 2.2f;

        private SpriteRenderer _sprite;
        private Vector3 _baseScale;
        private float _baseAlpha;
        private float _age;

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            _baseAlpha = _sprite != null ? _sprite.color.a : 1f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float k = Mathf.Clamp01(_age / duration);
            transform.localScale = _baseScale * Mathf.Lerp(0.6f, endScale, 1f - (1f - k) * (1f - k));
            if (_sprite != null)
            {
                var c = _sprite.color;
                c.a = _baseAlpha * (1f - k);
                _sprite.color = c;
            }
        }
    }
}
