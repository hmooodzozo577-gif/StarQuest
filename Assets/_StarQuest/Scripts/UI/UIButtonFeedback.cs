using StarQuest.Audio;
using StarQuest.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarQuest.UI
{
    /// <summary>
    /// Hover / keyboard-focus / click feedback for buttons: scale animation, a highlight glow
    /// and hover/click sounds. Mouse hover also moves keyboard focus, so only one button is
    /// ever highlighted.
    /// </summary>
    public class UIButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, ISelectHandler, IDeselectHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private float hoverScale = 1.07f;
        [SerializeField] private float pressScale = 0.94f;
        [SerializeField] private Graphic focusGlow;
        [SerializeField] private bool playClickSound = true;

        private static float _suppressHoverUntil;

        private Selectable _selectable;
        private Vector3 _baseScale;
        private bool _focused;
        private bool _pressed;
        private float _punch;

        public static void SuppressHoverSound(float seconds)
        {
            _suppressHoverUntil = Time.unscaledTime + seconds;
        }

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            _baseScale = transform.localScale;
            if (focusGlow != null) focusGlow.canvasRenderer.SetAlpha(0f);
        }

        private void OnDisable()
        {
            _focused = false;
            _pressed = false;
            transform.localScale = _baseScale;
            if (focusGlow != null) focusGlow.canvasRenderer.SetAlpha(0f);
        }

        private bool Interactable => _selectable == null || _selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Interactable || EventSystem.current == null) return;
            if (EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            _focused = true;
            if (focusGlow != null) focusGlow.CrossFadeAlpha(1f, 0.1f, true);
            if (Time.unscaledTime >= _suppressHoverUntil && Interactable)
                GameServices.Audio?.PlaySfx(SoundId.ButtonHover, 0.6f);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _focused = false;
            if (focusGlow != null) focusGlow.CrossFadeAlpha(0f, 0.1f, true);
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = Interactable;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Interactable && playClickSound) GameServices.Audio?.PlaySfx(SoundId.ButtonClick);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!Interactable) return;
            _punch = 1f;
            if (playClickSound) GameServices.Audio?.PlaySfx(SoundId.ButtonClick);
        }

        private void Update()
        {
            float target = _pressed ? pressScale : (_focused && Interactable ? hoverScale : 1f);
            if (_punch > 0f)
            {
                _punch = Mathf.Max(0f, _punch - Time.unscaledDeltaTime * 6f);
                target *= Mathf.Lerp(1f, pressScale, _punch);
            }
            float current = transform.localScale.x / Mathf.Max(0.0001f, _baseScale.x);
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = _baseScale * next;
        }
    }
}
