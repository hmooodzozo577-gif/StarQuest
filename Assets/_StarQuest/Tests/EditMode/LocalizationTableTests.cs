using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using StarQuest.EditorTools;
using StarQuest.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace StarQuest.Tests
{
    /// <summary>The string table is complete, uses the required translations, and every glyph exists in the fonts.</summary>
    public class LocalizationTableTests
    {
        private Dictionary<string, string[]> _table;

        [OneTimeSetUp]
        public void Load()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_StarQuest/Localization/Resources/StarQuestStrings.txt");
            Assert.IsNotNull(asset, "String table missing");
            _table = LocalizationManager.ParseTable(asset.text);
        }

        [Test]
        public void EveryKeyHasEnglishAndArabic()
        {
            Assert.Greater(_table.Count, 60);
            foreach (var kv in _table)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(kv.Value[0]), kv.Key + " has no English text");
                Assert.IsFalse(string.IsNullOrWhiteSpace(kv.Value[1]), kv.Key + " has no Arabic text");
            }
        }

        [TestCase("menu.play", "Play", "العب")]
        [TestCase("menu.settings", "Settings", "الإعدادات")]
        [TestCase("menu.credits", "Credits", "فريق العمل")]
        [TestCase("menu.quit", "Quit", "خروج")]
        [TestCase("pause.resume", "Resume", "متابعة")]
        [TestCase("common.restart", "Restart", "إعادة المحاولة")]
        [TestCase("pause.restart", "Restart Level", "إعادة المرحلة")]
        [TestCase("pause.mainmenu", "Main Menu", "القائمة الرئيسية")]
        [TestCase("gameover.title", "Game Over", "انتهت اللعبة")]
        [TestCase("hud.stars", "Stars", "النجوم")]
        [TestCase("hud.health", "Health", "الصحة")]
        [TestCase("pause.title", "Pause", "إيقاف مؤقت")]
        [TestCase("victory.playagain", "Play Again", "العب مجددًا")]
        [TestCase("settings.music", "Music", "الموسيقى")]
        [TestCase("settings.sfx", "Sound Effects", "المؤثرات الصوتية")]
        [TestCase("settings.language", "Language", "اللغة")]
        [TestCase("settings.fullscreen", "Fullscreen", "ملء الشاشة")]
        [TestCase("common.back", "Back", "رجوع")]
        [TestCase("story.skip", "Skip", "تخطي")]
        public void RequiredTranslationsMatchSpecification(string key, string english, string arabic)
        {
            Assert.IsTrue(_table.ContainsKey(key), "Missing key " + key);
            Assert.AreEqual(english, _table[key][0]);
            Assert.AreEqual(arabic, _table[key][1]);
        }

        [Test]
        public void MessagesUseSpecifiedWording()
        {
            StringAssert.StartsWith("Victory", _table["victory.title"][0]);
            StringAssert.StartsWith("انتصار", _table["victory.title"][1]);
            StringAssert.StartsWith("Score", _table["hud.score"][0]);
            StringAssert.StartsWith("النقاط", _table["hud.score"][1]);
            StringAssert.StartsWith("Checkpoint Reached", _table["message.checkpoint"][0]);
            StringAssert.StartsWith("تم الوصول إلى نقطة الحفظ", _table["message.checkpoint"][1]);
            StringAssert.StartsWith("Portal Unlocked", _table["message.portalUnlocked"][0]);
            StringAssert.StartsWith("تم فتح البوابة", _table["message.portalUnlocked"][1]);
            Assert.AreEqual("Collect 12 stars to unlock the portal!", string.Format(_table["message.portalLocked"][0], 12));
            Assert.AreEqual("اجمع 12 نجمة لفتح البوابة!", string.Format(_table["message.portalLocked"][1], 12));
        }

        [Test]
        public void PlaceholdersMatchBetweenLanguages()
        {
            var rx = new Regex(@"\{\d+\}");
            foreach (var kv in _table)
            {
                var en = rx.Matches(kv.Value[0]).Cast<Match>().Select(m => m.Value).OrderBy(s => s).ToArray();
                var ar = rx.Matches(kv.Value[1]).Cast<Match>().Select(m => m.Value).OrderBy(s => s).ToArray();
                CollectionAssert.AreEqual(en, ar, "Placeholder mismatch in " + kv.Key);
            }
        }

        [TestCase(AssetFactory.BodyFontPath)]
        [TestCase(AssetFactory.TitleFontPath)]
        public void FontsContainEveryDisplayedGlyph(string fontPath)
        {
            // The SDF font assets are dynamic (glyphs are rasterized on demand from the source font,
            // which is included in builds), so the check runs against the source font file itself.
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            Assert.IsNotNull(font, "Font asset missing: " + fontPath);
            Assert.IsNotNull(font.sourceFontFile, "Dynamic font asset needs its source font file");
            Assert.AreEqual(AtlasPopulationMode.Dynamic, font.atlasPopulationMode);
            UnityEngine.TextCore.LowLevel.FontEngine.InitializeFontEngine();
            Assert.AreEqual(UnityEngine.TextCore.LowLevel.FontEngineError.Success,
                UnityEngine.TextCore.LowLevel.FontEngine.LoadFontFace(font.sourceFontFile, 90));
            var missing = new HashSet<char>();
            foreach (var kv in _table)
            {
                foreach (var value in kv.Value)
                {
                    string shown = RtlTextProcessor.ContainsArabic(value) ? RtlTextProcessor.Process(value) : value;
                    foreach (char c in shown)
                    {
                        if (c == '\n' || c == '{' || c == '}' || c == ' ') continue;
                        if (!UnityEngine.TextCore.LowLevel.FontEngine.TryGetGlyphIndex(c, out uint index) || index == 0) missing.Add(c);
                    }
                }
            }
            Assert.IsEmpty(missing, "Missing glyphs: " + string.Join(" ", missing.Select(c => "U+" + ((int)c).ToString("X4"))));
        }
    }
}
