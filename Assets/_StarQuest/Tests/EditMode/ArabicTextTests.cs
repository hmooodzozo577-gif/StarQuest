using NUnit.Framework;
using StarQuest.Localization;

namespace StarQuest.Tests
{
    /// <summary>Arabic shaping and right-to-left layout preparation.</summary>
    public class ArabicTextTests
    {
        [Test]
        public void Shape_Salam_UsesInitialFormAndLamAlefLigature()
        {
            // seen (initial) + lam-alef (final ligature) + meem (isolated, alef never joins forward)
            Assert.AreEqual("ﺳﻼﻡ", ArabicShaper.Shape("سلام"));
        }

        [Test]
        public void Shape_Play_ConnectsLettersCorrectly()
        {
            // alef (isolated) + lam (initial) + ain (medial) + beh (final)
            Assert.AreEqual("ﺍﻟﻌﺐ", ArabicShaper.Shape("العب"));
        }

        [Test]
        public void Shape_Star_ConnectsToTehMarbuta()
        {
            Assert.AreEqual("ﻧﺠﻤﺔ", ArabicShaper.Shape("نجمة"));
        }

        [Test]
        public void Shape_SingleLetter_IsIsolated()
        {
            Assert.AreEqual("ﺏ", ArabicShaper.Shape("ب"));
        }

        [Test]
        public void Shape_LamAlefAtWordStart_IsIsolatedLigature()
        {
            Assert.AreEqual("ﻻ", ArabicShaper.Shape("لا"));
        }

        [Test]
        public void Shape_LeavesLatinAndDigitsUntouched()
        {
            Assert.AreEqual("Score 12", ArabicShaper.Shape("Score 12"));
        }

        [Test]
        public void Process_ReversesNumbersForRightToLeftLayout()
        {
            string processed = RtlTextProcessor.Process("اجمع 12 نجمة");
            StringAssert.Contains("21", processed);
            StringAssert.DoesNotContain("12", processed);
        }

        [Test]
        public void Process_KeepsFractionReadable()
        {
            // "5 / 12" is one left-to-right run: reversed as a unit so TMP's RTL layout shows "5 / 12".
            StringAssert.Contains("21 / 5", RtlTextProcessor.Process("النجوم: 5 / 12"));
        }

        [Test]
        public void Process_ReversesLatinRunAsWhole()
        {
            StringAssert.Contains("tseuQ ratS", RtlTextProcessor.Process("لعبة Star Quest رائعة"));
        }

        [Test]
        public void Process_MirrorsBracketsInRightToLeftContext()
        {
            string processed = RtlTextProcessor.Process("رخصة (مفتوحة)");
            Assert.Less(processed.IndexOf(')'), processed.IndexOf('('));
        }

        [Test]
        public void Process_PreservesRichTextTags()
        {
            string processed = RtlTextProcessor.Process("نقاط <color=#FFD700>12</color>");
            StringAssert.Contains("<color=#FFD700>21</color>", processed);
        }

        [Test]
        public void Process_RemovesDiacriticsByDefault()
        {
            string processed = RtlTextProcessor.Process("مجددًا");
            Assert.IsFalse(processed.Contains("ً"));
            Assert.IsTrue(RtlTextProcessor.ContainsArabic(processed));
        }

        [Test]
        public void ContainsArabic_DetectsScripts()
        {
            Assert.IsTrue(RtlTextProcessor.ContainsArabic("العب"));
            Assert.IsFalse(RtlTextProcessor.ContainsArabic("Play 12"));
        }

        [Test]
        public void Process_ProducesOnlyPresentationFormsForArabicLetters()
        {
            string processed = RtlTextProcessor.Process("تم الوصول إلى نقطة الحفظ");
            foreach (char c in processed)
            {
                bool baseArabicLetter = c >= 'ء' && c <= 'ي';
                Assert.IsFalse(baseArabicLetter, "Unshaped letter U+" + ((int)c).ToString("X4"));
            }
        }
    }
}
