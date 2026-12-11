using System.Collections;
using System.Collections.Generic;
using StarQuest.Localization;
using TMPro;
using UnityEngine;

namespace StarQuest.UI
{
    /// <summary>
    /// Short on-screen messages ("Checkpoint Reached!", "Portal Unlocked!", region names).
    /// Messages are queued so none is lost. Text is localized at display time.
    /// </summary>
    public class MessageToast : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform box;
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0.1f)] private float defaultDuration = 2.2f;

        private readonly Queue<(string text, float duration)> _queue = new Queue<(string, float)>();
        private bool _showing;

        public string CurrentText { get; private set; }
        public int ShownCount { get; private set; }

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        /// <summary>Shows already-localized text.</summary>
        public void Show(string text, float duration = -1f)
        {
            _queue.Enqueue((text, duration > 0f ? duration : defaultDuration));
            if (!_showing && isActiveAndEnabled) StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            _showing = true;
            while (_queue.Count > 0)
            {
                var (text, duration) = _queue.Dequeue();
                CurrentText = text;
                ShownCount++;
                TextDirection.Apply(label, text);

                float t = 0f;
                const float fade = 0.2f;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    float a = t < fade ? t / fade : (t > duration - fade ? (duration - t) / fade : 1f);
                    if (group != null) group.alpha = Mathf.Clamp01(a);
                    if (box != null)
                    {
                        float pop = t < fade ? Mathf.Lerp(0.8f, 1f, t / fade) : 1f;
                        box.localScale = new Vector3(pop, pop, 1f);
                    }
                    yield return null;
                }
                if (group != null) group.alpha = 0f;
            }
            CurrentText = null;
            _showing = false;
        }
    }
}
