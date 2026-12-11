using UnityEditor;
using UnityEngine;

namespace StarQuest.EditorTools
{
    /// <summary>
    /// Import rules for Star Quest art and audio, applied automatically to every file placed in
    /// Assets/_StarQuest/Art and Assets/_StarQuest/Audio. Replacing a placeholder PNG/WAV with final
    /// art of the same name keeps the same settings (pivots, 9-slice borders, compression).
    /// </summary>
    public class StarQuestAssetPostprocessor : AssetPostprocessor
    {
        public const int WorldPixelsPerUnit = 128;
        public const int UiPixelsPerUnit = 100;

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(EU.Art + "/")) return;

            var ti = (TextureImporter)assetImporter;
            string rel = path.Substring(EU.Art.Length + 1);
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            bool ui = rel.StartsWith("UI/");

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.spritePixelsPerUnit = ui ? UiPixelsPerUnit : WorldPixelsPerUnit;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = PivotFor(rel, file);
            settings.spriteBorder = BorderFor(file);
            if (rel.StartsWith("Backgrounds/") && file != "moon" && file != "castle_island" && file != "menu_cliff")
                settings.wrapMode = TextureWrapMode.Repeat;
            ti.SetTextureSettings(settings);
        }

        private static Vector2 PivotFor(string rel, string file)
        {
            if (rel.StartsWith("Characters/Player/")) return new Vector2(0.5f, 8f / 224f);
            if (file == "player_portrait") return new Vector2(0.5f, 40f / 1100f);
            if (file.StartsWith("shadow_blob")) return new Vector2(0.5f, 10f / 144f);
            if (file.StartsWith("moon_mushroom")) return new Vector2(0.5f, 8f / 176f);
            if (rel.StartsWith("Environment/Props/") && file != "cloud_puff") return new Vector2(0.5f, 0f);
            if (file == "spikes" || file == "portal_arch") return new Vector2(0.5f, 0f);
            return new Vector2(0.5f, 0.5f);
        }

        /// <summary>9-slice borders (left, bottom, right, top) in pixels.</summary>
        private static Vector4 BorderFor(string file)
        {
            switch (file)
            {
                case "button_yellow":
                case "button_purple": return new Vector4(54, 50, 54, 50);
                case "button_glow": return new Vector4(72, 72, 72, 72);
                case "panel": return new Vector4(76, 76, 76, 76);
                case "prompt_panel": return new Vector4(46, 46, 46, 46);
                case "slider_track":
                case "slider_fill": return new Vector4(24, 20, 24, 20);
                case "toggle_bg": return new Vector4(26, 26, 26, 26);
                default: return Vector4.zero;
            }
        }

        private void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(EU.Root + "/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            bool music = path.Contains("/Music/");
            var s = importer.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.55f : 0.75f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = !music;
            importer.defaultSampleSettings = s;
            importer.forceToMono = !music;
            importer.loadInBackground = music;
        }
    }
}
