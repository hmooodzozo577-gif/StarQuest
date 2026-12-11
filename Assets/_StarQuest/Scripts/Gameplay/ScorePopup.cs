using TMPro;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Floating "+1" / "+5" text that rises and fades after collecting a star.</summary>
    public class ScorePopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0.1f)] private float lifetime = 0.9f;
        [SerializeField] private float riseSpeed = 1.6f;

        private float _age;

        public void Setup(int points, Color color)
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>();
            label.isRightToLeftText = false;
            label.text = "+" + points;
            label.color = color;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
            float k = _age / lifetime;
            if (label != null) label.alpha = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
            transform.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.5f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) * 3f));
            if (_age >= lifetime) Destroy(gameObject);
        }
    }
}
