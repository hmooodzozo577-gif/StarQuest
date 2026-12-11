using System.Collections.Generic;
using StarQuest.Core;
using StarQuest.Gameplay;
using StarQuest.Localization;
using StarQuest.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static StarQuest.EditorTools.UIFactory;

namespace StarQuest.EditorTools
{
    /// <summary>Builds the Bootstrap (splash), MainMenu and StoryIntro scenes and the shared menu panels.</summary>
    public static class MenuScenesBuilder
    {
        public static readonly Color SkyClear = new Color(0.07f, 0.05f, 0.18f);

        public static Scene NewScene(string name)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = name;
            return scene;
        }

        public static Camera MenuCamera(float size = 5.4f)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SkyClear;
            cam.transform.position = new Vector3(0, 0, -10);
            go.AddComponent<AudioListener>();
            return cam;
        }

        public static void Save(Scene scene, string name)
        {
            EU.EnsureFolder(EU.Scenes);
            EditorSceneManager.SaveScene(scene, EU.Scenes + "/" + name + ".unity");
        }

        // ------------------------------------------------------------------ backdrop

        public static Transform Backdrop(bool full)
        {
            var root = EU.Go("Backdrop").transform;
            PrefabFactory.NewSprite("Sky", root, EU.Sprite("Backgrounds/sky_meadows.png"), -100).transform.localScale = new Vector3(160f, 2.9f, 1f);
            var stars = PrefabFactory.NewSprite("Stars", root, EU.Sprite("Backgrounds/stars.png"), -95, new Vector3(0, 0.6f, 0), 2.6f);
            stars.gameObject.AddComponent<PulseGlow>();
            EU.Set(stars.GetComponent<PulseGlow>(), "scaleRange", new Vector2(1f, 1f));
            EU.Set(stars.GetComponent<PulseGlow>(), "alphaRange", new Vector2(0.75f, 1f));
            EU.Set(stars.GetComponent<PulseGlow>(), "speed", 0.8f);
            var moon = PrefabFactory.NewSprite("Moon", root, EU.Sprite("Backgrounds/moon.png"), -94, new Vector3(6.4f, 3.2f, 0), 0.95f);
            if (!full) return root;
            var islands = PrefabFactory.NewSprite("Islands", root, EU.Sprite("Backgrounds/islands_far.png"), -92, new Vector3(0, 0.4f, 0), 1.25f);
            var bob = islands.gameObject.AddComponent<Bobbing>();
            EU.Set(bob, "amplitude", new Vector3(0.25f, 0.08f, 0f));
            EU.Set(bob, "speed", 0.25f);
            var clouds = PrefabFactory.NewSprite("CloudsFar", root, EU.Sprite("Backgrounds/clouds_far.png"), -91, new Vector3(0, -1.9f, 0), 1.3f);
            clouds.color = new Color(1, 1, 1, 0.85f);
            var cb = clouds.gameObject.AddComponent<Bobbing>();
            EU.Set(cb, "amplitude", new Vector3(0.5f, 0f, 0f));
            EU.Set(cb, "speed", 0.15f);
            var castle = PrefabFactory.NewSprite("CastleIsland", root, EU.Sprite("Backgrounds/castle_island.png"), -88, new Vector3(6.6f, 0.6f, 0), 0.95f);
            castle.gameObject.AddComponent<Bobbing>();
            var sea = PrefabFactory.NewSprite("CloudSea", root, EU.Sprite("Backgrounds/cloud_sea.png"), -86, new Vector3(1.5f, -4.7f, 0), 1.35f);
            var sb = sea.gameObject.AddComponent<Bobbing>();
            EU.Set(sb, "amplitude", new Vector3(0.6f, 0.05f, 0f));
            EU.Set(sb, "speed", 0.2f);
            PrefabFactory.Particles("Twinkles", root, PrefabFactory.R.sparkleAdd, new PrefabFactory.PS
            {
                rate = 5f, lifetime = new Vector2(1.5f, 3f), speed = new Vector2(0f, 0.1f), size = new Vector2(0.08f, 0.25f),
                colorA = new Color(1f, 0.95f, 0.7f), colorB = new Color(0.8f, 0.85f, 1f), box = new Vector3(19f, 10f, 0f),
                loop = true, fadeOut = true, duration = 4f, spin = 60f
            }, -80);
            return root;
        }

        // ------------------------------------------------------------------ shared panels

        public static TextMeshProUGUI Title(Transform parent, string key, float y, float size = 72f)
        {
            var t = NewText("Title", parent, key, size, Gold, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, y), new Vector2(900, size * 1.4f), TitleMaterial, title: true);
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(new Color(1f, 0.97f, 0.8f), new Color(1f, 0.97f, 0.8f), new Color(1f, 0.78f, 0.28f), new Color(1f, 0.78f, 0.28f));
            t.color = Color.white;
            return t;
        }

        public static SettingsPanel BuildSettingsPanel(Transform canvas)
        {
            var (root, box) = NewPanel("SettingsPanel", canvas, new Vector2(1000, 860), 0.65f);
            Title(box, "settings.title", -80);

            var langRow = NewRow("LanguageRow", box, "settings.language", new Vector2(0, -205), new Vector2(880, 100), EU.Sprite("UI/Icons/icon_globe.png"));
            var en = NewButton("EnglishButton", langRow, "lang.english", ButtonStyle.Purple, 0.5f, 0.5f, Vector2.zero, new Vector2(230, 90), null, 36);
            var ar = NewButton("ArabicButton", langRow, "lang.arabic", ButtonStyle.Purple, 0.5f, 0.5f, Vector2.zero, new Vector2(230, 90), null, 36);
            var enMark = NewImage("Selected", en.transform, EU.Sprite("UI/toggle_check.png"), 1f, 1f, new Vector2(-14, -12), new Vector2(46, 46));
            var arMark = NewImage("Selected", ar.transform, EU.Sprite("UI/toggle_check.png"), 1f, 1f, new Vector2(-14, -12), new Vector2(46, 46));

            var musicRow = NewRow("MusicRow", box, "settings.music", new Vector2(0, -335), new Vector2(880, 100), EU.Sprite("UI/Icons/icon_music.png"));
            var music = NewSlider("MusicSlider", musicRow, 0.5f, 0.5f, Vector2.zero, new Vector2(440, 46));
            var sfxRow = NewRow("SfxRow", box, "settings.sfx", new Vector2(0, -455), new Vector2(880, 100), EU.Sprite("UI/Icons/icon_sound.png"));
            var sfx = NewSlider("SfxSlider", sfxRow, 0.5f, 0.5f, Vector2.zero, new Vector2(440, 46));
            var fsRow = NewRow("FullscreenRow", box, "settings.fullscreen", new Vector2(0, -575), new Vector2(880, 100), EU.Sprite("UI/Icons/icon_fullscreen.png"));
            var fs = NewToggle("FullscreenToggle", fsRow, 0.5f, 0.5f, Vector2.zero, 76);

            var back = NewButton("BackButton", box, "common.back", ButtonStyle.Yellow, 0.5f, 0f, new Vector2(0, 95), new Vector2(340, 104));

            var panel = root.gameObject.AddComponent<SettingsPanel>();
            EU.Set(panel, "firstSelected", en);
            EU.Set(panel, "content", box);
            EU.Set(panel, "englishButton", en);
            EU.Set(panel, "arabicButton", ar);
            EU.Set(panel, "englishSelectedMark", enMark);
            EU.Set(panel, "arabicSelectedMark", arMark);
            EU.Set(panel, "musicSlider", music);
            EU.Set(panel, "sfxSlider", sfx);
            EU.Set(panel, "fullscreenToggle", fs);
            EU.Set(panel, "backButton", back);
            return panel;
        }

        public static ConfirmDialog BuildConfirmDialog(Transform canvas)
        {
            var (root, box) = NewPanel("ConfirmDialog", canvas, new Vector2(860, 440), 0.55f);
            var msg = NewText("Message", box, "confirm.quit", 44, TextLight, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -140), new Vector2(760, 170), OutlineMaterial);
            var yes = NewButton("YesButton", box, "common.yes", ButtonStyle.Yellow, 0.5f, 0f, new Vector2(-175, 90), new Vector2(300, 100), EU.Sprite("UI/Icons/icon_check.png"));
            var no = NewButton("NoButton", box, "common.no", ButtonStyle.Purple, 0.5f, 0f, new Vector2(175, 90), new Vector2(300, 100), EU.Sprite("UI/Icons/icon_close.png"));
            box.gameObject.AddComponent<HorizontalMirrorPair>().Configure(yes.GetComponent<RectTransform>(), no.GetComponent<RectTransform>());
            var dialog = root.gameObject.AddComponent<ConfirmDialog>();
            EU.Set(dialog, "firstSelected", no);
            EU.Set(dialog, "content", box);
            EU.Set(dialog, "message", msg.GetComponent<LocalizedText>());
            EU.Set(dialog, "yesButton", yes);
            EU.Set(dialog, "noButton", no);
            return dialog;
        }

        public static CreditsPanel BuildCreditsPanel(Transform canvas)
        {
            var (root, box) = NewPanel("CreditsPanel", canvas, new Vector2(1200, 990), 0.7f);
            Title(box, "credits.title", -78);
            var game = NewText("GameTitle", box, "Star Quest: The Lost Stars", 46, TextLight, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -165), new Vector2(1000, 64), OutlineMaterial, localized: false);
            game.text = "Star Quest: The Lost Stars";
            NewText("Course", box, "credits.course", 30, new Color(0.85f, 0.8f, 1f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -222), new Vector2(1000, 48), OutlineMaterial);
            NewText("TeamHeader", box, "credits.team", 40, Gold, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -292), new Vector2(900, 56), OutlineMaterial);

            var names = new List<Object>();
            var roles = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                float y = -360 - i * 108;
                var n = NewText("Member" + (i + 1), box, "", 40, Color.white, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, y), new Vector2(900, 54), OutlineMaterial, localized: false);
                var r = NewText("Role" + (i + 1), box, "", 28, new Color(0.82f, 0.78f, 1f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, y - 44), new Vector2(900, 40), OutlineMaterial, localized: false);
                names.Add(n);
                roles.Add(r);
            }
            var supLabel = NewText("SupervisorLabel", box, "", 34, Gold, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -700), new Vector2(900, 50), OutlineMaterial, localized: false);
            var supName = NewText("SupervisorName", box, "", 42, Color.white, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -748), new Vector2(900, 56), OutlineMaterial, localized: false);
            var assets = NewText("Assets", box, "credits.assets", 23, new Color(0.85f, 0.82f, 0.95f, 0.85f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -825), new Vector2(1080, 80), null);
            var back = NewButton("BackButton", box, "common.back", ButtonStyle.Yellow, 0.5f, 0f, new Vector2(0, 75), new Vector2(320, 100));

            var panel = root.gameObject.AddComponent<CreditsPanel>();
            EU.Set(panel, "firstSelected", back);
            EU.Set(panel, "content", box);
            EU.SetArray(panel, "memberNameLabels", names);
            EU.SetArray(panel, "memberRoleLabels", roles);
            EU.Set(panel, "supervisorLabel", supLabel);
            EU.Set(panel, "supervisorNameLabel", supName);
            EU.Set(panel, "backButton", back);
            return panel;
        }

        public static TextMeshProUGUI GameLogo(Transform parent, float y, float size)
        {
            var title = NewText("GameTitle", parent, "game.title", size, Color.white, TextAlignmentOptions.Center, 0.5f, 1f,
                new Vector2(0, y), new Vector2(1300, size * 1.35f), TitleMaterial, title: true);
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(new Color(1f, 0.98f, 0.85f), new Color(1f, 0.98f, 0.85f), new Color(1f, 0.8f, 0.3f), new Color(1f, 0.74f, 0.2f));
            title.characterSpacing = 2f;
            return title;
        }

        // ------------------------------------------------------------------ scenes

        public static void BuildBootstrap()
        {
            var scene = NewScene(SceneNames.Bootstrap);
            MenuCamera();
            Backdrop(false);
            var canvas = NewCanvas("SplashCanvas", 10);
            var group = NewStretch("Logo", canvas.transform);
            var cg = group.gameObject.AddComponent<CanvasGroup>();
            var star = NewImage("Star", group, EU.Sprite("UI/star_big.png"), 0.5f, 0.5f, new Vector2(0, 170), new Vector2(240, 240));
            star.gameObject.AddComponent<Bobbing>();
            var glow = NewImage("Glow", group, EU.Sprite("VFX/glow.png"), 0.5f, 0.5f, new Vector2(0, 170), new Vector2(520, 520), new Color(1f, 0.85f, 0.4f, 0.45f));
            glow.transform.SetAsFirstSibling();
            glow.gameObject.AddComponent<PulseGlow>();
            var title = GameLogo(group, -480, 150);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0, -20);
            var sub = NewText("Subtitle", group, "game.subtitle", 70, new Color(0.95f, 0.9f, 1f), TextAlignmentOptions.Center, 0.5f, 0.5f, new Vector2(0, -140), new Vector2(1100, 100), OutlineMaterial, title: true);
            NewText("Presents", group, "splash.presents", 30, new Color(0.85f, 0.8f, 1f, 0.8f), TextAlignmentOptions.Center, 0.5f, 0.5f, new Vector2(0, -290), new Vector2(1200, 50), null);
            var splash = new GameObject("Splash").AddComponent<SplashController>();
            EU.Set(splash, "logoGroup", cg);
            EU.Set(splash, "logo", group);
            Save(scene, SceneNames.Bootstrap);
        }

        public static void BuildMainMenu()
        {
            var scene = NewScene(SceneNames.MainMenu);
            MenuCamera();
            var backdrop = Backdrop(true);
            PrefabFactory.NewSprite("Cliff", backdrop, EU.Sprite("Backgrounds/menu_cliff.png"), -60, new Vector3(-5.4f, -3.65f, 0), 1.3f);
            var hero = PrefabFactory.NewSprite("Explorer", backdrop, EU.Sprite("Characters/player_portrait.png"), -55, new Vector3(-6.1f, -2.62f, 0), 0.6f);
            var heroBob = hero.gameObject.AddComponent<Bobbing>();
            EU.Set(heroBob, "amplitude", new Vector3(0f, 0.04f, 0f));
            EU.Set(heroBob, "speed", 1.6f);

            var canvas = NewCanvas("MenuCanvas", 10);
            NewEventSystem();

            // Title block
            var titleRoot = NewRect("TitleBlock", canvas.transform, 0.5f, 1f, new Vector2(60, -250), new Vector2(1200, 420));
            var swoosh = NewImage("Swoosh", titleRoot, EU.Sprite("UI/title_swoosh.png"), 0.5f, 0.5f, new Vector2(10, 40), new Vector2(980, 368));
            var star = NewImage("Star", titleRoot, EU.Sprite("UI/star_big.png"), 0.5f, 0.5f, new Vector2(140, 170), new Vector2(150, 150));
            var sb = star.gameObject.AddComponent<Bobbing>();
            EU.Set(sb, "amplitude", new Vector3(0f, 10f, 0f));
            var logo = GameLogo(titleRoot, 0, 150);
            logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            logo.rectTransform.anchoredPosition = new Vector2(0, 30);
            var sub = NewText("Subtitle", titleRoot, "game.subtitle", 74, new Color(1f, 0.96f, 0.9f), TextAlignmentOptions.Center, 0.5f, 0.5f, new Vector2(0, -85), new Vector2(1000, 100), TitleMaterial, title: true);

            // Buttons
            var buttons = NewStretch("MainPanel", canvas.transform);
            buttons.gameObject.AddComponent<CanvasGroup>();
            var play = NewButton("PlayButton", buttons, "menu.play", ButtonStyle.Yellow, 0.5f, 0.5f, new Vector2(60, -30), new Vector2(440, 118), EU.Sprite("UI/Icons/icon_play.png"), 54);
            var settings = NewButton("SettingsButton", buttons, "menu.settings", ButtonStyle.Purple, 0.5f, 0.5f, new Vector2(60, -165), new Vector2(400, 104), EU.Sprite("UI/Icons/icon_gear.png"));
            var credits = NewButton("CreditsButton", buttons, "menu.credits", ButtonStyle.Purple, 0.5f, 0.5f, new Vector2(60, -285), new Vector2(400, 104), EU.Sprite("UI/star_icon.png"));
            var quit = NewButton("QuitButton", buttons, "menu.quit", ButtonStyle.Purple, 0.5f, 0.5f, new Vector2(60, -405), new Vector2(400, 104), EU.Sprite("UI/Icons/icon_power.png"));
            var lang = NewButton("LanguageButton", buttons, "lang.toggle", ButtonStyle.Purple, 1f, 1f, new Vector2(-160, -75), new Vector2(260, 92), EU.Sprite("UI/Icons/icon_globe.png"), 36);
            NewText("Footer", buttons, "splash.presents", 28, new Color(0.95f, 0.92f, 1f, 1f), TextAlignmentOptions.Center, 0.5f, 0f, new Vector2(0, 34), new Vector2(1200, 46), OutlineMaterial);
            var mainPanel = buttons.gameObject.AddComponent<UIPanel>();
            EU.Set(mainPanel, "firstSelected", play);

            var settingsPanel = BuildSettingsPanel(canvas.transform);
            var creditsPanel = BuildCreditsPanel(canvas.transform);
            var confirm = BuildConfirmDialog(canvas.transform);

            var controller = new GameObject("MainMenu").AddComponent<MainMenuController>();
            EU.Set(controller, "mainPanel", mainPanel);
            EU.Set(controller, "playButton", play);
            EU.Set(controller, "settingsButton", settings);
            EU.Set(controller, "creditsButton", credits);
            EU.Set(controller, "quitButton", quit);
            EU.Set(controller, "languageButton", lang);
            EU.Set(controller, "settingsPanel", settingsPanel);
            EU.Set(controller, "creditsPanel", creditsPanel);
            EU.Set(controller, "confirmDialog", confirm);
            Save(scene, SceneNames.MainMenu);
        }

        public static void BuildStoryIntro()
        {
            var scene = NewScene(SceneNames.StoryIntro);
            MenuCamera();
            var backdrop = Backdrop(false);
            Object.DestroyImmediate(backdrop.Find("Moon").gameObject); // the illustrations have their own moon
            var canvas = NewCanvas("StoryCanvas", 10);
            NewEventSystem();

            var frame = NewImage("Frame", canvas.transform, EU.Sprite("UI/panel.png"), 0.5f, 0.5f, new Vector2(0, 135), new Vector2(1224, 704), Color.white, true);
            var mask = NewRect("Mask", frame.transform, 0.5f, 0.5f, Vector2.zero, new Vector2(1152, 648));
            mask.gameObject.AddComponent<RectMask2D>();
            var illus = NewImage("Illustration", mask, EU.Sprite("UI/Story/story_1.png"), 0.5f, 0.5f, Vector2.zero, new Vector2(1152, 648));
            illus.preserveAspect = false;
            var illusGroup = mask.gameObject.AddComponent<CanvasGroup>();

            var textBox = NewImage("TextBox", canvas.transform, EU.Sprite("UI/panel.png"), 0.5f, 0f, new Vector2(-150, 178), new Vector2(1360, 236), Color.white, true);
            var text = NewText("StoryText", textBox.transform, "story.page1", 40, TextLight, TextAlignmentOptions.Center, 0.5f, 0.5f, Vector2.zero, new Vector2(1240, 196), OutlineMaterial);
            text.enableAutoSizing = true;
            var page = NewText("PageIndicator", canvas.transform, "1 / 3", 30, new Color(0.92f, 0.88f, 1f, 1f), TextAlignmentOptions.Center, 0.5f, 0f, new Vector2(-150, 34), new Vector2(200, 44), OutlineMaterial, localized: false);

            var cont = NewButton("ContinueButton", canvas.transform, "story.continue", ButtonStyle.Yellow, 1f, 0f, new Vector2(-185, 178), new Vector2(300, 108), EU.Sprite("UI/Icons/icon_arrow.png"));
            var skip = NewButton("SkipButton", canvas.transform, "story.skip", ButtonStyle.Purple, 1f, 1f, new Vector2(-150, -75), new Vector2(240, 88), null, 36);

            var controller = new GameObject("StoryIntro").AddComponent<StoryIntroController>();
            var so = new SerializedObject(controller);
            var pages = so.FindProperty("pages");
            pages.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var el = pages.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("illustration").objectReferenceValue = EU.Sprite("UI/Story/story_" + (i + 1) + ".png");
                el.FindPropertyRelative("textKey").stringValue = "story.page" + (i + 1);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EU.Set(controller, "illustration", illus);
            EU.Set(controller, "illustrationGroup", illusGroup);
            EU.Set(controller, "storyText", text.GetComponent<LocalizedText>());
            EU.Set(controller, "pageIndicator", page);
            EU.Set(controller, "continueButton", cont);
            EU.Set(controller, "skipButton", skip);
            Save(scene, SceneNames.StoryIntro);
        }
    }
}
