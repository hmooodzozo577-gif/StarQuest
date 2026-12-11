using System.Text;

namespace StarQuest.Localization
{
    /// <summary>
    /// Prepares Arabic (right-to-left) strings for TextMeshPro.
    ///
    /// Pipeline:
    ///  1. <see cref="ArabicShaper"/> converts letters to their connected contextual forms.
    ///  2. The text is kept in logical order and rendered with TMP_Text.isRightToLeftText = true,
    ///     which lays characters out from right to left and wraps lines correctly.
    ///  3. Embedded left-to-right runs (numbers such as "12", Latin words such as "Star Quest")
    ///     are reversed here so that, once TMP draws them right-to-left, they read correctly.
    ///  4. Paired brackets in right-to-left context are mirrored.
    ///  Rich-text tags (&lt;color=...&gt;) are preserved untouched.
    ///
    /// This is a compact implementation of the parts of the Unicode bidirectional algorithm
    /// needed for game UI text (one RTL paragraph direction per line).
    /// </summary>
    public static class RtlTextProcessor
    {
        private enum CharClass { Rtl, Ltr, Number, Neutral, Newline }

        /// <summary>When false (default) Arabic diacritics are removed for cleaner rendering without GPOS.</summary>
        public static bool KeepDiacritics = false;

        public static bool IsArabicChar(char c)
        {
            return (c >= '؀' && c <= 'ۿ' && !(c >= '٠' && c <= '٩') && !(c >= '۰' && c <= '۹')) ||
                   (c >= 'ݐ' && c <= 'ݿ') ||
                   (c >= 'ࢠ' && c <= 'ࣿ') ||
                   (c >= 'ﭐ' && c <= '﷿') ||
                   (c >= 'ﹰ' && c <= '﻿');
        }

        public static bool ContainsArabic(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text)
            {
                if (IsArabicChar(c)) return true;
            }
            return false;
        }

        private static CharClass Classify(char c)
        {
            if (c == '\n' || c == '\r') return CharClass.Newline;
            if (IsArabicChar(c)) return CharClass.Rtl;
            if (char.IsDigit(c)) return CharClass.Number;
            if (char.IsLetter(c)) return CharClass.Ltr;
            return CharClass.Neutral;
        }

        /// <summary>Full processing for a logical string. Returns the text to assign to a TMP component
        /// whose <c>isRightToLeftText</c> is true.</summary>
        public static string Process(string logical)
        {
            if (string.IsNullOrEmpty(logical)) return logical;

            string text = KeepDiacritics ? MoveMarksBeforeBase(logical) : StripDiacritics(logical);
            text = ArabicShaper.Shape(text);
            return ReorderForRtlLayout(text);
        }

        public static string StripDiacritics(string text)
        {
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (!ArabicShaper.IsTransparent(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>
        /// TMP draws zero-width marks at the current pen position. In right-to-left layout the
        /// base letter is drawn after (to the left of) that position, so a mark must precede its
        /// base in the stream to land on top of it.
        /// </summary>
        private static string MoveMarksBeforeBase(string text)
        {
            var chars = text.ToCharArray();
            for (int i = 1; i < chars.Length; i++)
            {
                if (!ArabicShaper.IsTransparent(chars[i])) continue;
                int j = i;
                while (j > 0 && ArabicShaper.IsTransparent(chars[j - 1])) j--;
                if (j == 0) continue;
                // chars[j-1] is the base; rotate the mark in front of it.
                char mark = chars[i];
                for (int k = i; k > j - 1; k--) chars[k] = chars[k - 1];
                chars[j - 1] = mark;
            }
            return new string(chars);
        }

        /// <summary>Reverses embedded LTR runs and mirrors brackets. Rich-text tags are kept as-is.</summary>
        public static string ReorderForRtlLayout(string text)
        {
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                // Keep rich-text tags untouched.
                if (text[i] == '<')
                {
                    int close = text.IndexOf('>', i);
                    if (close > i)
                    {
                        sb.Append(text, i, close - i + 1);
                        i = close + 1;
                        continue;
                    }
                }

                var cls = Classify(text[i]);
                if (cls == CharClass.Ltr || cls == CharClass.Number)
                {
                    int end = FindLtrRunEnd(text, i);
                    for (int k = end - 1; k >= i; k--) sb.Append(text[k]);
                    i = end;
                    continue;
                }

                sb.Append(cls == CharClass.Neutral ? Mirror(text[i]) : text[i]);
                i++;
            }
            return sb.ToString();
        }

        /// <summary>Returns the exclusive end index of the LTR run that starts at <paramref name="start"/>.</summary>
        private static int FindLtrRunEnd(string text, int start)
        {
            int lastStrong = start;
            int i = start + 1;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '<') break; // never reverse across a tag
                var cls = Classify(c);
                if (cls == CharClass.Ltr || cls == CharClass.Number)
                {
                    lastStrong = i;
                }
                else if (cls == CharClass.Rtl || cls == CharClass.Newline)
                {
                    break;
                }
                i++;
            }
            return lastStrong + 1;
        }

        private static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }
    }
}
