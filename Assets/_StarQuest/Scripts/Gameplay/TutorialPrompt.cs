using TMPro;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// World-space tutorial sign (localized text on a panel) that fades in when the player
    /// is nearby and fades out when they leave.
    /// </summary>
    public class TutorialPrompt : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0f)] private float showDistance = 6f;
        [SerializeField, Min(0.01f)] private float fadeSpeed = 4f;
        [SerializeField, Range(0f, 1f)] private float backgroundAlpha = 0.85f;

        private float _alpha;

        public float Alpha => _alpha;

        public void SetPlayer(Transform target) => player = target;

        private void Start()
        {
            ApplyAlpha();
        }

        private void Update()
        {
            float target = 0f;
            if (player != null && Mathf.Abs(player.position.x - transform.position.x) <= showDistance &&
                Mathf.Abs(player.position.y - transform.position.y) <= showDistance * 1.2f)
            {
                target = 1f;
            }
            _alpha = Mathf.MoveTowards(_alpha, target, fadeSpeed * Time.deltaTime);
            ApplyAlpha();
        }

        private void ApplyAlpha()
        {
            if (background != null)
            {
                var c = background.color;
                c.a = _alpha * backgroundAlpha;
                background.color = c;
                background.enabled = _alpha > 0.001f;
            }
            if (label != null)
            {
                label.alpha = _alpha;
                label.enabled = _alpha > 0.001f;
            }
        }
    }
}
