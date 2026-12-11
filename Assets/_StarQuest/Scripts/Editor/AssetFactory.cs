using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Localization;
using StarQuest.Player;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Tilemaps;

namespace StarQuest.EditorTools
{
    /// <summary>Creates fonts, materials, configuration assets, tiles and animations.</summary>
    public static class AssetFactory
    {
        public const string FontsFolder = EU.Root + "/Fonts";
        public const string BodyFontPath = FontsFolder + "/StarQuest-Body SDF.asset";
        public const string TitleFontPath = FontsFolder + "/StarQuest-Title SDF.asset";

        // ------------------------------------------------------------------ fonts

        /// <summary>Every character the game can display: ASCII + all localized strings (shaped).</summary>
        public static string CollectCharacters()
        {
            var set = new HashSet<char>();
            for (char c = (char)32; c < 127; c++) set.Add(c);
            foreach (char c in "•×–—’ ،؟؛") set.Add(c);
            // Arabic base letters and every presentation form we can produce.
            for (char c = 'ء'; c <= 'ي'; c++) set.Add(c);
            var table = AssetDatabase.LoadAssetAtPath<TextAsset>(EU.Root + "/Localization/Resources/StarQuestStrings.txt");
            if (table != null)
            {
                foreach (var entry in LocalizationManager.ParseTable(table.text))
                {
                    foreach (var value in entry.Value)
                    {
                        foreach (char c in value) set.Add(c);
                        foreach (char c in RtlTextProcessor.Process(value)) set.Add(c);
                    }
                }
            }
            for (char c = 'ﹰ'; c <= 'ﻼ'; c++) set.Add(c);
            set.Remove('\n');
            var sb = new StringBuilder();
            set.Remove('﹵'); // unassigned code point inside the presentation-forms block
            foreach (char c in set.OrderBy(c => c)) sb.Append(c);
            return sb.ToString();
        }

        public static TMP_FontAsset CreateFontAsset(string ttfPath, string assetPath, int pointSize)
        {
            var font = EU.Load<Font>(ttfPath);
            var fontAsset = TMP_FontAsset.CreateFontAsset(font, pointSize, 8, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            EU.CreateOrReplace(fontAsset, assetPath);

            var atlas = fontAsset.atlasTextures[0];
            atlas.name = fontAsset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            var material = fontAsset.material;
            material.name = fontAsset.name + " Material";
            AssetDatabase.AddObjectToAsset(material, fontAsset);

            string chars = CollectCharacters();
            if (!fontAsset.TryAddCharacters(chars, out string missing) && !string.IsNullOrEmpty(missing))
            {
                var missingCodes = string.Join(" ", missing.Select(c => "U+" + ((int)c).ToString("X4")));
                Debug.LogWarning("[StarQuest] Font " + fontAsset.name + " is missing: " + missingCodes);
            }

            // Persist any extra atlas textures created by multi-atlas support.
            foreach (var tex in fontAsset.atlasTextures)
            {
                if (tex != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex)))
                {
                    tex.name = fontAsset.name + " Atlas " + tex.GetInstanceID();
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[StarQuest] Font asset " + fontAsset.name + ": " + fontAsset.characterTable.Count + " characters.");
            return fontAsset;
        }

        /// <summary>Material preset with outline and soft shadow, sharing the font atlas.</summary>
        public static Material CreateFontPreset(TMP_FontAsset font, string name, Color outline, float outlineWidth,
            Color underlay, float underlayOffset, float underlaySoftness, float dilate = 0f)
        {
            var mat = new Material(font.material) { name = font.name + " " + name };
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            if (underlay.a > 0f)
            {
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, underlay);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -underlayOffset);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, underlaySoftness);
            }
            return EU.CreateOrReplace(mat, FontsFolder + "/" + mat.name + ".mat");
        }

        public static void ConfigureTmpSettings(TMP_FontAsset body, TMP_FontAsset title)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            if (settings == null)
            {
                Debug.LogWarning("[StarQuest] TMP Settings asset not found.");
                return;
            }
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = body;
            var fallbacks = so.FindProperty("m_fallbackFontAssets");
            fallbacks.arraySize = 1;
            fallbacks.GetArrayElementAtIndex(0).objectReferenceValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();

            body.fallbackFontAssetTable = new List<TMP_FontAsset> { title };
            title.fallbackFontAssetTable = new List<TMP_FontAsset> { body };
            EditorUtility.SetDirty(body);
            EditorUtility.SetDirty(title);
        }

        // ------------------------------------------------------------------ materials

        public static Material AdditiveMaterial(string name, string textureRel)
        {
            var shader = Shader.Find("Legacy Shaders/Particles/Additive");
            var mat = new Material(shader) { name = name };
            mat.SetTexture("_MainTex", EU.Load<Texture2D>(EU.Art + "/" + textureRel));
            mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            return EU.CreateOrReplace(mat, EU.Materials + "/" + name + ".mat");
        }

        public static Material AlphaParticleMaterial(string name, string textureRel)
        {
            var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            var mat = new Material(shader) { name = name };
            mat.SetTexture("_MainTex", EU.Load<Texture2D>(EU.Art + "/" + textureRel));
            mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            return EU.CreateOrReplace(mat, EU.Materials + "/" + name + ".mat");
        }

        // ------------------------------------------------------------------ configs

        public static GameConfig CreateGameConfig()
        {
            var cfg = ScriptableObject.CreateInstance<GameConfig>();
            return EU.CreateOrReplace(cfg, EU.Root + "/Resources/GameConfig.asset");
        }

        public static PlayerMovementConfig CreateMovementConfig()
        {
            var cfg = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            return EU.CreateOrReplace(cfg, EU.Configs + "/PlayerMovementConfig.asset");
        }

        public static AudioLibrary CreateAudioLibrary()
        {
            var lib = ScriptableObject.CreateInstance<AudioLibrary>();
            AudioClip Sfx(string n) => EU.Load<AudioClip>(EU.Root + "/Audio/SFX/" + n + ".wav");
            AudioClip Mus(string n) => EU.Load<AudioClip>(EU.Root + "/Audio/Music/" + n + ".wav");

            void S(SoundId id, string file, float volume, float pitch = 0f, float cooldown = 0.03f) =>
                lib.sounds.Add(new AudioLibrary.SoundEntry { id = id, clips = new[] { Sfx(file) }, volume = volume, pitchVariance = pitch, cooldown = cooldown });

            S(SoundId.ButtonHover, "sfx_button_hover", 0.5f, 0.03f, 0.05f);
            S(SoundId.ButtonClick, "sfx_button_click", 0.75f);
            S(SoundId.Pause, "sfx_pause", 0.6f);
            S(SoundId.Jump, "sfx_jump", 0.55f, 0.06f);
            S(SoundId.Land, "sfx_land", 0.6f, 0.08f, 0.08f);
            S(SoundId.Star, "sfx_star", 0.8f, 0.04f);
            S(SoundId.GoldenStar, "sfx_golden_star", 0.9f);
            S(SoundId.Damage, "sfx_damage", 0.85f);
            S(SoundId.EnemyContact, "sfx_enemy_contact", 0.6f, 0.05f);
            S(SoundId.Checkpoint, "sfx_checkpoint", 0.9f);
            S(SoundId.PortalLocked, "sfx_portal_locked", 0.7f, 0f, 0.5f);
            S(SoundId.PortalUnlocked, "sfx_portal_unlocked", 0.95f);
            S(SoundId.PortalEnter, "sfx_portal_enter", 0.9f);
            S(SoundId.Victory, "sfx_victory", 0.85f);
            S(SoundId.GameOver, "sfx_game_over", 0.85f);
            S(SoundId.Whoosh, "sfx_whoosh", 0.5f, 0.05f);

            void M(MusicId id, string file, float volume, bool loop) =>
                lib.music.Add(new AudioLibrary.MusicEntry { id = id, clip = Mus(file), volume = volume, loop = loop });
            M(MusicId.MainMenu, "music_main_menu", 0.8f, true);
            M(MusicId.StarlightMeadows, "music_starlight_meadows", 0.7f, true);
            M(MusicId.CrystalCaverns, "music_crystal_caverns", 0.75f, true);
            M(MusicId.CelestialGateway, "music_celestial_gateway", 0.7f, true);
            M(MusicId.Victory, "music_victory", 0.8f, false);
            M(MusicId.GameOver, "music_game_over", 0.8f, false);

            return EU.CreateOrReplace(lib, EU.Configs + "/AudioLibrary.asset");
        }

        // ------------------------------------------------------------------ tiles

        public static readonly string[] TilePieces = { "TL", "T", "TR", "L", "C", "R", "BL", "B", "BR", "SL", "S", "SR" };

        public static Dictionary<string, Tile> CreateTiles(string theme)
        {
            var result = new Dictionary<string, Tile>();
            foreach (var piece in TilePieces)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = EU.Sprite("Environment/Tiles/" + theme + "_" + piece + ".png");
                tile.colliderType = Tile.ColliderType.Grid;
                tile.name = theme + "_" + piece;
                result[piece] = EU.CreateOrReplace(tile, EU.Root + "/Art/Environment/Tiles/Assets/" + tile.name + ".asset");
            }
            return result;
        }

        // ------------------------------------------------------------------ animations

        public static AnimationClip SpriteClip(string name, IList<Sprite> frames, float fps, bool loop, string folder)
        {
            var clip = new AnimationClip { name = name, frameRate = 60 };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Count + 1];
            for (int i = 0; i < frames.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / fps, value = frames[frames.Count - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return EU.CreateOrReplace(clip, folder + "/" + name + ".anim");
        }

        private static List<Sprite> Frames(string prefix, int count)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < count; i++) list.Add(EU.Sprite(prefix + i + ".png"));
            return list;
        }

        /// <summary>Player animator: Idle, Run, Jump, Fall, Hurt, Victory, Dead driven by parameters.</summary>
        public static AnimatorController CreatePlayerAnimator()
        {
            string folder = EU.Animations + "/Player";
            EU.EnsureFolder(folder);
            var idle = SpriteClip("Player_Idle", Frames("Characters/Player/player_idle_", 4), 5f, true, folder);
            // 10 fps matches the 4.2 units/s run speed (feet do not slide)
            var run = SpriteClip("Player_Run", Frames("Characters/Player/player_run_", 8), 10f, true, folder);
            var jump = SpriteClip("Player_Jump", new[] { EU.Sprite("Characters/Player/player_jump.png") }, 10f, false, folder);
            var fall = SpriteClip("Player_Fall", new[] { EU.Sprite("Characters/Player/player_fall.png") }, 10f, false, folder);
            var hurt = SpriteClip("Player_Hurt", new[] { EU.Sprite("Characters/Player/player_hurt.png"), EU.Sprite("Characters/Player/player_hurt.png") }, 5f, false, folder);
            var victory = SpriteClip("Player_Victory", Frames("Characters/Player/player_victory_", 4), 8f, true, folder);
            var dead = SpriteClip("Player_Dead", new[] { EU.Sprite("Characters/Player/player_dead.png") }, 10f, false, folder);

            string path = folder + "/Player.controller";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Victory", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle", new Vector3(300, 0));
            sIdle.motion = idle;
            var sRun = sm.AddState("Run", new Vector3(300, 120));
            sRun.motion = run;
            var sJump = sm.AddState("Jump", new Vector3(560, 0));
            sJump.motion = jump;
            var sFall = sm.AddState("Fall", new Vector3(560, 120));
            sFall.motion = fall;
            var sHurt = sm.AddState("Hurt", new Vector3(60, 240));
            sHurt.motion = hurt;
            var sVictory = sm.AddState("Victory", new Vector3(300, 300));
            sVictory.motion = victory;
            var sDead = sm.AddState("Dead", new Vector3(560, 300));
            sDead.motion = dead;
            sm.defaultState = sIdle;

            AnimatorStateTransition T(AnimatorState from, AnimatorState to)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false;
                t.duration = 0f;
                return t;
            }

            var t1 = T(sIdle, sRun); t1.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed"); t1.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            var t2 = T(sRun, sIdle); t2.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
            foreach (var ground in new[] { sIdle, sRun })
            {
                var tj = T(ground, sJump); tj.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"); tj.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VerticalSpeed");
                var tf = T(ground, sFall); tf.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"); tf.AddCondition(AnimatorConditionMode.Less, -1.5f, "VerticalSpeed");
            }
            var t3 = T(sJump, sFall); t3.AddCondition(AnimatorConditionMode.Less, 0f, "VerticalSpeed");
            foreach (var air in new[] { sJump, sFall })
            {
                var ti = T(air, sIdle); ti.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); ti.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
                var tr = T(air, sRun); tr.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); tr.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
            }
            var tFallJump = T(sFall, sJump); tFallJump.AddCondition(AnimatorConditionMode.Greater, 2f, "VerticalSpeed");

            var hurtT = sm.AddAnyStateTransition(sHurt);
            hurtT.hasExitTime = false; hurtT.duration = 0f; hurtT.canTransitionToSelf = false;
            hurtT.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
            hurtT.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            var hurtOut = sHurt.AddTransition(sFall);
            hurtOut.hasExitTime = true; hurtOut.exitTime = 1f; hurtOut.duration = 0f;

            var deadT = sm.AddAnyStateTransition(sDead);
            deadT.hasExitTime = false; deadT.duration = 0f; deadT.canTransitionToSelf = false;
            deadT.AddCondition(AnimatorConditionMode.If, 0, "Dead");

            var winT = sm.AddAnyStateTransition(sVictory);
            winT.hasExitTime = false; winT.duration = 0f; winT.canTransitionToSelf = false;
            winT.AddCondition(AnimatorConditionMode.If, 0, "Victory");

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        public static AnimatorController CreateLoopAnimator(string name, string framePrefix, int frames, float fps)
        {
            string folder = EU.Animations + "/Enemies";
            EU.EnsureFolder(folder);
            var clip = SpriteClip(name + "_Walk", Frames(framePrefix, frames), fps, true, folder);
            string path = folder + "/" + name + ".controller";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var state = ctrl.layers[0].stateMachine.AddState("Walk");
            state.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = state;
            return ctrl;
        }
    }
}
