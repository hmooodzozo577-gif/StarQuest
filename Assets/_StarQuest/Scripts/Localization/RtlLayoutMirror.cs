using StarQuest.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.Localization
{
    /// <summary>
    /// Mirrors a UI element horizontally for right-to-left languages:
    /// reverses horizontal layout groups and/or flips the RectTransform anchors.
    /// Example: settings rows show "label | control" in English and "control | label" in Arabic.
    /// </summary>
    [DisallowMultipleComponent]
    public class RtlLayoutMirror : MonoBehaviour
    {
        [SerializeField] private bool reverseLayoutGroup = true;
        [SerializeField] private bool mirrorAnchors = false;

        private RectTransform _rect;
        private HorizontalLayoutGroup _group;
        private Vector2 _anchorMin, _anchorMax, _pivot, _anchoredPosition;
        private TextAnchor _childAlignment;
        private bool _captured;
        private bool _subscribed;

        private void Awake()
        {
            Capture();
        }

        private void OnEnable()
        {
            if (!_subscribed && GameServices.Localization != null)
            {
                GameServices.Localization.LanguageChanged += Apply;
                _subscribed = true;
            }
            Apply();
        }

        private void OnDisable()
        {
            if (_subscribed && GameServices.Localization != null)
                GameServices.Localization.LanguageChanged -= Apply;
            _subscribed = false;
        }

        private void Capture()
        {
            if (_captured) return;
            _rect = transform as RectTransform;
            _group = GetComponent<HorizontalLayoutGroup>();
            if (_rect != null)
            {
                _anchorMin = _rect.anchorMin;
                _anchorMax = _rect.anchorMax;
                _pivot = _rect.pivot;
                _anchoredPosition = _rect.anchoredPosition;
            }
            if (_group != null) _childAlignment = _group.childAlignment;
            _captured = true;
        }

        public void Apply()
        {
            Capture();
            bool rtl = GameServices.Localization != null && GameServices.Localization.IsRightToLeft;

            if (reverseLayoutGroup && _group != null)
            {
                _group.reverseArrangement = rtl;
                _group.childAlignment = rtl ? MirrorAnchor(_childAlignment) : _childAlignment;
            }

            if (mirrorAnchors && _rect != null)
            {
                if (rtl)
                {
                    _rect.anchorMin = new Vector2(1f - _anchorMax.x, _anchorMin.y);
                    _rect.anchorMax = new Vector2(1f - _anchorMin.x, _anchorMax.y);
                    _rect.pivot = new Vector2(1f - _pivot.x, _pivot.y);
                    _rect.anchoredPosition = new Vector2(-_anchoredPosition.x, _anchoredPosition.y);
                }
                else
                {
                    _rect.anchorMin = _anchorMin;
                    _rect.anchorMax = _anchorMax;
                    _rect.pivot = _pivot;
                    _rect.anchoredPosition = _anchoredPosition;
                }
            }
        }

        private static TextAnchor MirrorAnchor(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return anchor;
            }
        }
    }
}
