using System.Collections.Generic;
using TMPro;
using UnityEngine.TextCore;

namespace StarQuest.Localization
{
    /// <summary>
    /// Applies a logical string to a TextMeshPro component with the correct direction:
    /// Arabic text is shaped and rendered right-to-left, everything else left-to-right.
    /// Use this for every piece of text that is set from code.
    /// </summary>
    public static class TextDirection
    {
        // The fonts' OpenType kerning/mark tables are written for shaping engines working in visual
        // order; TextMeshPro's right-to-left mode would apply them to the wrong glyph pairs and shift
        // letters apart, so they are disabled for (pre-shaped) Arabic text only.
        private static readonly List<OTL_FeatureTag> ArabicFeatures = new List<OTL_FeatureTag>();
        private static readonly List<OTL_FeatureTag> LatinFeatures = new List<OTL_FeatureTag> { OTL_FeatureTag.kern };

        public static void Apply(TMP_Text target, string logicalText)
        {
            if (target == null) return;
            logicalText ??= string.Empty;

            if (RtlTextProcessor.ContainsArabic(logicalText))
            {
                target.fontFeatures = ArabicFeatures;
                target.isRightToLeftText = true;
                target.text = RtlTextProcessor.Process(logicalText);
            }
            else
            {
                target.fontFeatures = LatinFeatures;
                target.isRightToLeftText = false;
                target.text = logicalText;
            }
        }

        /// <summary>Mirrors left/right alignment for right-to-left languages. Center stays center.</summary>
        public static HorizontalAlignmentOptions MirrorAlignment(HorizontalAlignmentOptions alignment, bool rightToLeft)
        {
            if (!rightToLeft) return alignment;
            switch (alignment)
            {
                case HorizontalAlignmentOptions.Left: return HorizontalAlignmentOptions.Right;
                case HorizontalAlignmentOptions.Right: return HorizontalAlignmentOptions.Left;
                default: return alignment;
            }
        }
    }
}
