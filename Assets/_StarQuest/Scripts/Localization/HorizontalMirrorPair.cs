using StarQuest.Core;
using UnityEngine;

namespace StarQuest.Localization
{
    /// <summary>
    /// Swaps the horizontal positions of two UI elements for right-to-left languages
    /// (e.g. "Yes | No" in English becomes "No | Yes" visually in Arabic).
    /// </summary>
    public class HorizontalMirrorPair : MonoBehaviour
    {
        [SerializeField] private RectTransform first;
        [SerializeField] private RectTransform second;

        private Vector2 _firstPos, _secondPos;
        private bool _captured;
        private bool _subscribed;

        public void Configure(RectTransform a, RectTransform b)
        {
            first = a;
            second = b;
        }

        private void Capture()
        {
            if (_captured || first == null || second == null) return;
            _firstPos = first.anchoredPosition;
            _secondPos = second.anchoredPosition;
            _captured = true;
        }

        private void OnEnable()
        {
            Capture();
            if (!_subscribed && GameServices.Localization != null)
            {
                GameServices.Localization.LanguageChanged += Apply;
                _subscribed = true;
            }
            Apply();
        }

        private void OnDisable()
        {
            if (_subscribed && GameServices.Localization != null) GameServices.Localization.LanguageChanged -= Apply;
            _subscribed = false;
        }

        private void Apply()
        {
            Capture();
            if (!_captured) return;
            bool rtl = GameServices.Localization != null && GameServices.Localization.IsRightToLeft;
            first.anchoredPosition = rtl ? _secondPos : _firstPos;
            second.anchoredPosition = rtl ? _firstPos : _secondPos;
        }
    }
}
