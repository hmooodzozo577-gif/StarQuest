using System.Collections.Generic;
using System.Text;

namespace StarQuest.Localization
{
    /// <summary>
    /// Contextual Arabic letter shaping.
    ///
    /// Arabic letters change shape depending on whether they connect to the letter before
    /// and/or after them (isolated, final, initial, medial). TextMeshPro has no OpenType
    /// shaping engine, so this class converts logical Arabic text into the matching
    /// Unicode "Arabic Presentation Forms-B" code points (U+FE70..U+FEFF), including the
    /// mandatory Lam-Alef ligatures. The output stays in LOGICAL order; visual right-to-left
    /// layout is done by TextMeshPro's right-to-left mode (see <see cref="RtlTextProcessor"/>).
    ///
    /// The bundled fonts (IBM Plex Sans Arabic, Noto Kufi Arabic) contain these glyphs.
    /// </summary>
    public static class ArabicShaper
    {
        private enum Joining
        {
            NonJoining,
            RightJoining, // connects only to the previous letter (e.g. alef, dal, reh, waw)
            DualJoining,  // connects on both sides (e.g. beh, seen, lam)
            JoinCausing,  // tatweel
            Transparent   // diacritics (harakat) - ignored when deciding joins
        }

        private readonly struct Forms
        {
            public readonly char Isolated, Final, Initial, Medial;
            public readonly Joining Type;

            public Forms(char isolated, char final, char initial, char medial)
            {
                Isolated = isolated; Final = final; Initial = initial; Medial = medial;
                if (initial != '\0') Type = Joining.DualJoining;
                else if (final != '\0') Type = Joining.RightJoining;
                else Type = Joining.NonJoining;
            }
        }

        private const char Lam = 'ل';
        private const char Tatweel = 'ـ';

        private static readonly Dictionary<char, Forms> Table = new Dictionary<char, Forms>
        {
            { 'ء', new Forms('ﺀ', '\0', '\0', '\0') },         // hamza
            { 'آ', new Forms('ﺁ', 'ﺂ', '\0', '\0') },     // alef madda
            { 'أ', new Forms('ﺃ', 'ﺄ', '\0', '\0') },     // alef hamza above
            { 'ؤ', new Forms('ﺅ', 'ﺆ', '\0', '\0') },     // waw hamza
            { 'إ', new Forms('ﺇ', 'ﺈ', '\0', '\0') },     // alef hamza below
            { 'ئ', new Forms('ﺉ', 'ﺊ', 'ﺋ', 'ﺌ') }, // yeh hamza
            { 'ا', new Forms('ﺍ', 'ﺎ', '\0', '\0') },     // alef
            { 'ب', new Forms('ﺏ', 'ﺐ', 'ﺑ', 'ﺒ') }, // beh
            { 'ة', new Forms('ﺓ', 'ﺔ', '\0', '\0') },     // teh marbuta
            { 'ت', new Forms('ﺕ', 'ﺖ', 'ﺗ', 'ﺘ') }, // teh
            { 'ث', new Forms('ﺙ', 'ﺚ', 'ﺛ', 'ﺜ') }, // theh
            { 'ج', new Forms('ﺝ', 'ﺞ', 'ﺟ', 'ﺠ') }, // jeem
            { 'ح', new Forms('ﺡ', 'ﺢ', 'ﺣ', 'ﺤ') }, // hah
            { 'خ', new Forms('ﺥ', 'ﺦ', 'ﺧ', 'ﺨ') }, // khah
            { 'د', new Forms('ﺩ', 'ﺪ', '\0', '\0') },     // dal
            { 'ذ', new Forms('ﺫ', 'ﺬ', '\0', '\0') },     // thal
            { 'ر', new Forms('ﺭ', 'ﺮ', '\0', '\0') },     // reh
            { 'ز', new Forms('ﺯ', 'ﺰ', '\0', '\0') },     // zain
            { 'س', new Forms('ﺱ', 'ﺲ', 'ﺳ', 'ﺴ') }, // seen
            { 'ش', new Forms('ﺵ', 'ﺶ', 'ﺷ', 'ﺸ') }, // sheen
            { 'ص', new Forms('ﺹ', 'ﺺ', 'ﺻ', 'ﺼ') }, // sad
            { 'ض', new Forms('ﺽ', 'ﺾ', 'ﺿ', 'ﻀ') }, // dad
            { 'ط', new Forms('ﻁ', 'ﻂ', 'ﻃ', 'ﻄ') }, // tah
            { 'ظ', new Forms('ﻅ', 'ﻆ', 'ﻇ', 'ﻈ') }, // zah
            { 'ع', new Forms('ﻉ', 'ﻊ', 'ﻋ', 'ﻌ') }, // ain
            { 'غ', new Forms('ﻍ', 'ﻎ', 'ﻏ', 'ﻐ') }, // ghain
            { 'ف', new Forms('ﻑ', 'ﻒ', 'ﻓ', 'ﻔ') }, // feh
            { 'ق', new Forms('ﻕ', 'ﻖ', 'ﻗ', 'ﻘ') }, // qaf
            { 'ك', new Forms('ﻙ', 'ﻚ', 'ﻛ', 'ﻜ') }, // kaf
            { 'ل', new Forms('ﻝ', 'ﻞ', 'ﻟ', 'ﻠ') }, // lam
            { 'م', new Forms('ﻡ', 'ﻢ', 'ﻣ', 'ﻤ') }, // meem
            { 'ن', new Forms('ﻥ', 'ﻦ', 'ﻧ', 'ﻨ') }, // noon
            { 'ه', new Forms('ﻩ', 'ﻪ', 'ﻫ', 'ﻬ') }, // heh
            { 'و', new Forms('ﻭ', 'ﻮ', '\0', '\0') },     // waw
            { 'ى', new Forms('ﻯ', 'ﻰ', '\0', '\0') },     // alef maksura
            { 'ي', new Forms('ﻱ', 'ﻲ', 'ﻳ', 'ﻴ') }, // yeh
        };

        /// <summary>Lam + Alef variant -> (isolated ligature, final ligature).</summary>
        private static readonly Dictionary<char, (char isolated, char final)> LamAlef = new Dictionary<char, (char, char)>
        {
            { 'آ', ('ﻵ', 'ﻶ') },
            { 'أ', ('ﻷ', 'ﻸ') },
            { 'إ', ('ﻹ', 'ﻺ') },
            { 'ا', ('ﻻ', 'ﻼ') },
        };

        /// <summary>True for Arabic diacritics (harakat), which do not affect joining.</summary>
        public static bool IsTransparent(char c)
        {
            return (c >= 'ؐ' && c <= 'ؚ') ||
                   (c >= 'ً' && c <= 'ٟ') ||
                   c == 'ٰ' ||
                   (c >= 'ۖ' && c <= 'ۜ') ||
                   (c >= '۟' && c <= 'ۤ') ||
                   (c >= 'ۧ' && c <= 'ۨ') ||
                   (c >= '۪' && c <= 'ۭ');
        }

        private static Joining GetJoining(char c)
        {
            if (IsTransparent(c)) return Joining.Transparent;
            if (c == Tatweel) return Joining.JoinCausing;
            return Table.TryGetValue(c, out var forms) ? forms.Type : Joining.NonJoining;
        }

        private static int PreviousSignificant(string s, int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                if (!IsTransparent(s[i])) return i;
            }
            return -1;
        }

        private static int NextSignificant(string s, int index)
        {
            for (int i = index + 1; i < s.Length; i++)
            {
                if (!IsTransparent(s[i])) return i;
            }
            return -1;
        }

        /// <summary>Does the character before <paramref name="index"/> connect forward to it?</summary>
        private static bool PreviousConnects(string s, int index)
        {
            int p = PreviousSignificant(s, index);
            if (p < 0) return false;
            var j = GetJoining(s[p]);
            return j == Joining.DualJoining || j == Joining.JoinCausing;
        }

        /// <summary>Can the character after <paramref name="index"/> accept a connection from it?</summary>
        private static bool NextAccepts(string s, int index)
        {
            int n = NextSignificant(s, index);
            if (n < 0) return false;
            var j = GetJoining(s[n]);
            return j == Joining.DualJoining || j == Joining.RightJoining || j == Joining.JoinCausing;
        }

        /// <summary>Converts logical Arabic text to contextual presentation forms (logical order kept).</summary>
        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            var sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                // Mandatory Lam-Alef ligature.
                if (c == Lam)
                {
                    int next = NextSignificant(input, i);
                    if (next >= 0 && LamAlef.TryGetValue(input[next], out var ligature))
                    {
                        sb.Append(PreviousConnects(input, i) ? ligature.final : ligature.isolated);
                        // Keep any diacritics written between the lam and the alef.
                        for (int k = i + 1; k < next; k++) sb.Append(input[k]);
                        i = next;
                        continue;
                    }
                }

                if (!Table.TryGetValue(c, out var forms))
                {
                    sb.Append(c);
                    continue;
                }

                bool joinsPrevious = forms.Type != Joining.NonJoining && PreviousConnects(input, i);
                bool joinsNext = forms.Type == Joining.DualJoining && NextAccepts(input, i);

                char shaped;
                if (joinsPrevious && joinsNext) shaped = forms.Medial;
                else if (joinsPrevious) shaped = forms.Final;
                else if (joinsNext) shaped = forms.Initial;
                else shaped = forms.Isolated;

                sb.Append(shaped != '\0' ? shaped : forms.Isolated);
            }
            return sb.ToString();
        }
    }
}
