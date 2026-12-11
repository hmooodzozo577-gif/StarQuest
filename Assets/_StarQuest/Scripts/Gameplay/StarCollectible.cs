using System;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Gameplay
{
    public enum StarType
    {
        /// <summary>Counts toward the portal requirement, worth 1 point.</summary>
        Ordinary,
        /// <summary>Optional bonus, worth 5 points, does NOT count toward the portal.</summary>
        Golden
    }

    /// <summary>
    /// A collectible star. Bobs gently, sparkles when collected, can never be collected twice.
    /// Each star has a unique id so checkpoint snapshots can restore exactly which stars were taken.
    /// </summary>
    public class StarCollectible : MonoBehaviour
    {
        [SerializeField] private string starId;
        [SerializeField] private StarType starType = StarType.Ordinary;
        [SerializeField] private Transform visual;
        [SerializeField] private GameObject collectEffectPrefab;
        [SerializeField, Min(0f)] private float bobAmplitude = 0.12f;
        [SerializeField, Min(0f)] private float bobSpeed = 2.4f;
        [SerializeField] private float wobbleDegrees = 8f;

        private float _phase;
        private Vector3 _visualBase;

        public string StarId => starId;
        public StarType Type => starType;
        public bool IsCollected { get; private set; }

        public event Action<StarCollectible> Collected;

        private void Awake()
        {
            if (visual == null) visual = transform;
            _visualBase = visual.localPosition;
            _phase = (transform.position.x * 0.37f) % (Mathf.PI * 2f);
        }

        private void Update()
        {
            if (visual == transform) return;
            float t = Time.time * bobSpeed + _phase;
            visual.localPosition = _visualBase + new Vector3(0f, Mathf.Sin(t) * bobAmplitude, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * wobbleDegrees);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsCollected) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;
            Collect();
        }

        /// <summary>Collects the star with sound and sparkle. Safe to call more than once.</summary>
        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;

            if (collectEffectPrefab != null)
                Instantiate(collectEffectPrefab, transform.position, Quaternion.identity);

            GameServices.Audio?.PlaySfx(starType == StarType.Golden ? SoundId.GoldenStar : SoundId.Star);
            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }

        /// <summary>Marks the star as already collected (checkpoint restore) without effects or events.</summary>
        public void MarkCollectedSilently()
        {
            IsCollected = true;
            gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        public void EditorSetup(string id, StarType type)
        {
            starId = id;
            starType = type;
        }
#endif
    }
}
