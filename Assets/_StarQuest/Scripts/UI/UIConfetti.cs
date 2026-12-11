using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Lightweight celebration effect for overlay canvases: star sprites burst outward,
    /// spin and fall with gravity. Uses unscaled time and a fixed pool of images.
    /// </summary>
    public class UIConfetti : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        [SerializeField, Min(1)] private int count = 46;
        [SerializeField] private Vector2 speedRange = new Vector2(450f, 1100f);
        [SerializeField] private float gravity = 1300f;
        [SerializeField] private Vector2 sizeRange = new Vector2(26f, 64f);
        [SerializeField] private Color[] colors =
        {
            new Color(1f, 0.86f, 0.3f), new Color(1f, 0.6f, 0.2f), Color.white,
            new Color(0.7f, 0.55f, 1f), new Color(0.5f, 0.9f, 1f)
        };

        private class Piece
        {
            public RectTransform rect;
            public Image image;
            public Vector2 velocity;
            public float spin;
            public float life;
        }

        private readonly List<Piece> _pieces = new List<Piece>();

        public void Burst()
        {
            if (sprites == null || sprites.Length == 0) return;
            EnsurePool();
            foreach (var p in _pieces)
            {
                float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float speed = Random.Range(speedRange.x, speedRange.y);
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.spin = Random.Range(-360f, 360f);
                p.life = Random.Range(1.6f, 2.6f);
                p.rect.anchoredPosition = new Vector2(Random.Range(-60f, 60f), Random.Range(-40f, 20f));
                float size = Random.Range(sizeRange.x, sizeRange.y);
                p.rect.sizeDelta = new Vector2(size, size);
                p.image.sprite = sprites[Random.Range(0, sprites.Length)];
                p.image.color = colors[Random.Range(0, colors.Length)];
                p.rect.gameObject.SetActive(true);
            }
        }

        private void EnsurePool()
        {
            while (_pieces.Count < count)
            {
                var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                _pieces.Add(new Piece { rect = (RectTransform)go.transform, image = img });
                go.SetActive(false);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in _pieces)
            {
                if (!p.rect.gameObject.activeSelf) continue;
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.rect.gameObject.SetActive(false);
                    continue;
                }
                p.velocity.y -= gravity * dt;
                p.velocity *= 1f - 0.6f * dt;
                p.rect.anchoredPosition += p.velocity * dt;
                p.rect.Rotate(0f, 0f, p.spin * dt);
                var c = p.image.color;
                c.a = Mathf.Clamp01(p.life * 1.5f);
                p.image.color = c;
            }
        }
    }
}
