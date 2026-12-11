using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Base for every menu panel: fades in/out with unscaled time (works while paused),
    /// pops its content, and selects a default button for keyboard navigation.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanel : MonoBehaviour
    {
        [SerializeField] protected Selectable firstSelected;
        [SerializeField] protected RectTransform content;
        [SerializeField, Min(0f)] private float fadeDuration = 0.18f;

        private CanvasGroup _group;
        private Coroutine _routine;
        private GameObject _previousSelection;

        public bool IsOpen { get; private set; }

        protected CanvasGroup Group => _group != null ? _group : (_group = GetComponent<CanvasGroup>());

        protected virtual void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        public virtual void Show()
        {
            _previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            gameObject.SetActive(true);
            IsOpen = true;
            Group.interactable = true;
            Group.blocksRaycasts = true;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Animate(Group.alpha, 1f, true));
            SelectDefault();
        }

        public virtual void Hide()
        {
            if (!gameObject.activeInHierarchy)
            {
                HideImmediate();
                return;
            }
            IsOpen = false;
            Group.interactable = false;
            Group.blocksRaycasts = false;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Animate(Group.alpha, 0f, false));
        }

        public void HideImmediate()
        {
            IsOpen = false;
            Group.alpha = 0f;
            Group.interactable = false;
            Group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        /// <summary>Selects the panel's default button (keyboard / arrow navigation).</summary>
        public void SelectDefault()
        {
            if (firstSelected == null || EventSystem.current == null) return;
            UIButtonFeedback.SuppressHoverSound(0.1f);
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        /// <summary>Restores the selection that was active before this panel opened.</summary>
        public void RestorePreviousSelection()
        {
            if (_previousSelection == null || EventSystem.current == null || !_previousSelection.activeInHierarchy) return;
            UIButtonFeedback.SuppressHoverSound(0.1f);
            EventSystem.current.SetSelectedGameObject(_previousSelection);
        }

        private IEnumerator Animate(float from, float to, bool opening)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeDuration);
                Group.alpha = Mathf.Lerp(from, to, k);
                if (content != null)
                {
                    float s = opening ? Mathf.Lerp(0.92f, 1f, 1f - (1f - k) * (1f - k)) : Mathf.Lerp(1f, 0.96f, k);
                    content.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            Group.alpha = to;
            if (content != null) content.localScale = Vector3.one;
            if (!opening) gameObject.SetActive(false);
            _routine = null;
        }
    }
}
