using System;
using System.Collections.Generic;
using System.Linq;
using StarQuest.Core;
using UnityEditor;
using UnityEngine;

namespace StarQuest.EditorTools
{
    /// <summary>
    /// One-click (or batch-mode) generation of the whole game: project settings, fonts,
    /// materials, configs, animations, prefabs, scenes and build settings.
    ///
    /// Menu: Tools > Star Quest > 1. Setup Project, then 2. Build Everything.
    /// Batch:  Unity -batchmode -projectPath . -executeMethod StarQuest.EditorTools.StarQuestBuilder.SetupBatch -quit
    ///         Unity -batchmode -projectPath . -executeMethod StarQuest.EditorTools.StarQuestBuilder.BuildEverythingBatch -quit
    /// </summary>
    public static class StarQuestBuilder
    {
        [MenuItem("Tools/Star Quest/1. Setup Project", priority = 1)]
        public static void Setup()
        {
            ProjectConfigurator.ConfigureLayers();
            ProjectConfigurator.ConfigurePhysics();
            ProjectConfigurator.ConfigurePlayerSettings();
            ProjectConfigurator.ImportTmpEssentials();
            ProjectConfigurator.ReimportGeneratedAssets();
            AssetDatabase.SaveAssets();
            Debug.Log("[StarQuest] SETUP COMPLETE");
        }

        [MenuItem("Tools/Star Quest/2. Build Everything", priority = 2)]
        public static void BuildEverything()
        {
            // Fonts (Arabic + Latin, SDF) and text material presets
            var body = AssetFactory.CreateFontAsset(AssetFactory.FontsFolder + "/IBMPlexSansArabic-Bold.ttf", AssetFactory.BodyFontPath, 72);
            var title = AssetFactory.CreateFontAsset(AssetFactory.FontsFolder + "/NotoKufiArabic-Bold.ttf", AssetFactory.TitleFontPath, 72);
            var deepPurple = new Color(0.17f, 0.08f, 0.32f, 1f);
            AssetFactory.CreateFontPreset(title, "Title", deepPurple, 0.24f, new Color(0.05f, 0.02f, 0.12f, 0.75f), 0.9f, 0.4f, 0.1f);
            AssetFactory.CreateFontPreset(title, "Outline", new Color(0.1f, 0.05f, 0.22f, 1f), 0.2f, new Color(0f, 0f, 0f, 0.5f), 0.6f, 0.4f, 0.05f);
            AssetFactory.CreateFontPreset(title, "Soft", new Color(1f, 0.95f, 0.75f, 1f), 0.04f, new Color(1f, 1f, 1f, 0.35f), 0.5f, 0.3f);
            AssetFactory.CreateFontPreset(body, "Outline", new Color(0.1f, 0.05f, 0.22f, 1f), 0.22f, new Color(0f, 0f, 0f, 0.5f), 0.6f, 0.4f, 0.05f);
            AssetFactory.CreateFontPreset(body, "Soft", new Color(1f, 0.95f, 0.75f, 1f), 0.04f, new Color(1f, 1f, 1f, 0.35f), 0.5f, 0.3f);
            AssetFactory.ConfigureTmpSettings(body, title);
            AssetDatabase.SaveAssets();
            UIFactory.LoadStyle();

            // Materials, configuration assets, animations, tiles
            var refs = new PrefabFactory.Refs
            {
                additive = AssetFactory.AdditiveMaterial("Glow_Additive", "VFX/glow.png"),
                sparkleAdd = AssetFactory.AdditiveMaterial("Sparkle_Additive", "VFX/sparkle.png"),
                dotAdd = AssetFactory.AdditiveMaterial("Dot_Additive", "VFX/particle_dot.png"),
                dustAlpha = AssetFactory.AlphaParticleMaterial("Dust_Alpha", "VFX/dust.png"),
                gameConfig = AssetFactory.CreateGameConfig(),
                movement = AssetFactory.CreateMovementConfig(),
                audioLibrary = AssetFactory.CreateAudioLibrary(),
                playerAnimator = AssetFactory.CreatePlayerAnimator(),
                blobAnimator = AssetFactory.CreateLoopAnimator("ShadowBlob", "Enemies/shadow_blob_", 4, 8f),
                mushroomAnimator = AssetFactory.CreateLoopAnimator("MoonMushroom", "Enemies/moon_mushroom_", 4, 6f),
            };
            PrefabFactory.R = refs;
            var tiles = new Dictionary<string, Dictionary<string, UnityEngine.Tilemaps.Tile>>
            {
                ["meadow"] = AssetFactory.CreateTiles("meadow"),
                ["cave"] = AssetFactory.CreateTiles("cave"),
                ["ruins"] = AssetFactory.CreateTiles("ruins"),
            };
            AssetDatabase.SaveAssets();

            // Prefabs
            var burst = PrefabFactory.StarBurstEffect(false);
            var goldenBurst = PrefabFactory.StarBurstEffect(true);
            var pf = new LevelBuilder.Prefabs
            {
                player = PrefabFactory.Player(),
                blob = PrefabFactory.Enemy("ShadowBlob", EU.Sprite("Enemies/shadow_blob_0.png"), refs.blobAnimator, false),
                mushroom = PrefabFactory.Enemy("MoonMushroom", EU.Sprite("Enemies/moon_mushroom_0.png"), refs.mushroomAnimator, true),
                star = PrefabFactory.Star(false, burst),
                golden = PrefabFactory.Star(true, goldenBurst),
                spikes = PrefabFactory.Spikes(),
                spikeBall = PrefabFactory.SpikeBall(),
                checkpoint = PrefabFactory.Checkpoint(),
                portal = PrefabFactory.Portal(),
                prompt = PrefabFactory.TutorialPromptPrefab(),
                scorePopup = PrefabFactory.ScorePopupPrefab(),
                platforms = new Dictionary<string, GameObject>
                {
                    ["meadow"] = PrefabFactory.Platform("meadow"),
                    ["cave"] = PrefabFactory.Platform("cave"),
                    ["ruins"] = PrefabFactory.Platform("ruins"),
                },
                tiles = tiles,
            };
            PrefabFactory.Services();
            AssetDatabase.SaveAssets();

            // Scenes
            MenuScenesBuilder.BuildBootstrap();
            MenuScenesBuilder.BuildMainMenu();
            MenuScenesBuilder.BuildStoryIntro();
            LevelBuilder.Build(pf);

            EditorBuildSettings.scenes = SceneNames.All
                .Select(n => new EditorBuildSettingsScene(EU.Scenes + "/" + n + ".unity", true))
                .ToArray();
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(EU.Scenes + "/" + SceneNames.Bootstrap + ".unity");
            Debug.Log("[StarQuest] BUILD EVERYTHING COMPLETE");
        }

        [MenuItem("Tools/Star Quest/3. Build Windows Player", priority = 3)]
        public static void BuildWindowsMenu() => BuildScript.BuildWindows();

        /// <summary>Rebuilds only the scenes from the existing prefabs/assets (fast iteration on layout).</summary>
        [MenuItem("Tools/Star Quest/Rebuild Scenes Only", priority = 20)]
        public static void RebuildScenes()
        {
            UIFactory.LoadStyle();
            string m = EU.Materials + "/";
            PrefabFactory.R = new PrefabFactory.Refs
            {
                additive = EU.Load<Material>(m + "Glow_Additive.mat"),
                sparkleAdd = EU.Load<Material>(m + "Sparkle_Additive.mat"),
                dotAdd = EU.Load<Material>(m + "Dot_Additive.mat"),
                dustAlpha = EU.Load<Material>(m + "Dust_Alpha.mat"),
                gameConfig = EU.Load<GameConfig>(EU.Root + "/Resources/GameConfig.asset"),
                movement = EU.Load<StarQuest.Player.PlayerMovementConfig>(EU.Configs + "/PlayerMovementConfig.asset"),
                audioLibrary = EU.Load<StarQuest.Audio.AudioLibrary>(EU.Configs + "/AudioLibrary.asset"),
            };
            string p = EU.Prefabs + "/";
            var tiles = new Dictionary<string, Dictionary<string, UnityEngine.Tilemaps.Tile>>();
            foreach (var theme in new[] { "meadow", "cave", "ruins" })
            {
                tiles[theme] = new Dictionary<string, UnityEngine.Tilemaps.Tile>();
                foreach (var piece in AssetFactory.TilePieces)
                    tiles[theme][piece] = EU.Load<UnityEngine.Tilemaps.Tile>(EU.Root + "/Art/Environment/Tiles/Assets/" + theme + "_" + piece + ".asset");
            }
            var pf = new LevelBuilder.Prefabs
            {
                player = EU.Load<GameObject>(p + "Player/Player.prefab"),
                blob = EU.Load<GameObject>(p + "Enemies/ShadowBlob.prefab"),
                mushroom = EU.Load<GameObject>(p + "Enemies/MoonMushroom.prefab"),
                star = EU.Load<GameObject>(p + "Collectibles/Star.prefab"),
                golden = EU.Load<GameObject>(p + "Collectibles/GoldenStar.prefab"),
                spikes = EU.Load<GameObject>(p + "Environment/Spikes.prefab"),
                spikeBall = EU.Load<GameObject>(p + "Environment/SpikeBall.prefab"),
                checkpoint = EU.Load<GameObject>(p + "Environment/Checkpoint.prefab"),
                portal = EU.Load<GameObject>(p + "Environment/CelestialPortal.prefab"),
                prompt = EU.Load<GameObject>(p + "UI/TutorialPrompt.prefab"),
                scorePopup = EU.Load<GameObject>(p + "UI/ScorePopup.prefab"),
                platforms = new Dictionary<string, GameObject>
                {
                    ["meadow"] = EU.Load<GameObject>(p + "Environment/MovingPlatform_meadow.prefab"),
                    ["cave"] = EU.Load<GameObject>(p + "Environment/MovingPlatform_cave.prefab"),
                    ["ruins"] = EU.Load<GameObject>(p + "Environment/MovingPlatform_ruins.prefab"),
                },
                tiles = tiles,
            };
            MenuScenesBuilder.BuildBootstrap();
            MenuScenesBuilder.BuildMainMenu();
            MenuScenesBuilder.BuildStoryIntro();
            LevelBuilder.Build(pf);
            AssetDatabase.SaveAssets();
            Debug.Log("[StarQuest] REBUILD SCENES COMPLETE");
        }

        // ---------------------------------------------------------------- batch entry points

        public static void SetupBatch() => RunBatch(Setup);
        public static void BuildEverythingBatch() => RunBatch(BuildEverything);
        public static void RebuildScenesBatch() => RunBatch(RebuildScenes);

        private static void RunBatch(Action action)
        {
            try
            {
                action();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
