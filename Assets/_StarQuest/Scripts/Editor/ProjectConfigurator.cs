using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace StarQuest.EditorTools
{
    /// <summary>Project-wide settings: player settings, layers, 2D physics matrix, TextMeshPro resources.</summary>
    public static class ProjectConfigurator
    {
        public static readonly string[] Layers = { "Ground", "Player", "Enemy", "Hazard", "Collectible", "Trigger" };

        public static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Mohammed Ziyad";
            PlayerSettings.productName = "Star Quest - The Lost Stars";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            try { PlayerSettings.SplashScreen.show = false; } catch { /* not allowed on some licenses */ }
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(EU.Art + "/UI/star_big.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        public static void ConfigureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < Layers.Length; i++)
            {
                var element = layers.GetArrayElementAtIndex(6 + i);
                element.stringValue = Layers[i];
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        public static void ConfigurePhysics()
        {
            int ground = EU.Layer("Ground"), player = EU.Layer("Player"), enemy = EU.Layer("Enemy");
            int hazard = EU.Layer("Hazard"), collectible = EU.Layer("Collectible"), trigger = EU.Layer("Trigger");

            // Start from "everything collides", then remove pairs that never need to interact.
            for (int a = 0; a < 32; a++)
                for (int b = 0; b < 32; b++)
                    Physics2D.IgnoreLayerCollision(a, b, false);

            void Ignore(int a, int b) => Physics2D.IgnoreLayerCollision(a, b, true);
            Ignore(enemy, enemy);
            Ignore(enemy, collectible);
            Ignore(enemy, hazard);
            Ignore(enemy, trigger);
            Ignore(enemy, ground);       // enemies are kinematic and use raycasts for edges
            Ignore(collectible, collectible);
            Ignore(collectible, ground);
            Ignore(collectible, hazard);
            Ignore(collectible, trigger);
            Ignore(hazard, hazard);
            Ignore(hazard, ground);
            Ignore(hazard, trigger);
            Ignore(trigger, ground);
            Ignore(trigger, trigger);
            Ignore(player, player);

            Physics2D.queriesHitTriggers = false;
            Physics2D.queriesStartInColliders = false;
            AssetDatabase.SaveAssets();
        }

        /// <summary>Imports TextMeshPro Essential Resources (shaders, settings) when missing.</summary>
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return;
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (!File.Exists(package))
            {
                Debug.LogError("[StarQuest] TMP Essential Resources package not found at " + package);
                return;
            }
            // AssetDatabase.ImportPackage is asynchronous in batch mode (it never completes before
            // the editor exits), so the .unitypackage (a gzipped tar) is extracted directly, keeping GUIDs.
            int files = ExtractUnityPackage(package, Directory.GetCurrentDirectory());
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[StarQuest] Imported TMP Essential Resources (" + files + " files).");
        }

        /// <summary>Extracts a .unitypackage into the project folder. Returns the number of assets written.</summary>
        public static int ExtractUnityPackage(string packagePath, string projectRoot)
        {
            var entries = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, byte[]>>();
            using (var file = File.OpenRead(packagePath))
            using (var gz = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress))
            {
                var header = new byte[512];
                while (ReadExactly(gz, header, 512))
                {
                    string name = System.Text.Encoding.ASCII.GetString(header, 0, 100).TrimEnd('\0', ' ');
                    if (string.IsNullOrEmpty(name)) break;
                    string prefix = System.Text.Encoding.ASCII.GetString(header, 345, 155).TrimEnd('\0', ' ');
                    if (!string.IsNullOrEmpty(prefix)) name = prefix + "/" + name;
                    string sizeText = System.Text.Encoding.ASCII.GetString(header, 124, 12).Trim('\0', ' ');
                    long size = string.IsNullOrEmpty(sizeText) ? 0 : System.Convert.ToInt64(sizeText, 8);
                    var data = new byte[size];
                    if (size > 0) ReadExactly(gz, data, (int)size);
                    long pad = (512 - size % 512) % 512;
                    if (pad > 0) ReadExactly(gz, new byte[pad], (int)pad);

                    name = name.TrimStart('.', '/');
                    var parts = name.Split('/');
                    if (parts.Length != 2 || header[156] == (byte)'5') continue;
                    if (!entries.TryGetValue(parts[0], out var entry)) entries[parts[0]] = entry = new System.Collections.Generic.Dictionary<string, byte[]>();
                    entry[parts[1]] = data;
                }
            }

            int written = 0;
            foreach (var entry in entries.Values)
            {
                if (!entry.TryGetValue("pathname", out var pathBytes)) continue;
                string relative = System.Text.Encoding.UTF8.GetString(pathBytes).Split('\n')[0].Trim();
                string target = Path.Combine(projectRoot, relative);
                if (entry.TryGetValue("asset", out var asset))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.WriteAllBytes(target, asset);
                    written++;
                }
                else
                {
                    Directory.CreateDirectory(target);
                }
                if (entry.TryGetValue("asset.meta", out var meta)) File.WriteAllBytes(target + ".meta", meta);
            }
            return written;
        }

        private static bool ReadExactly(Stream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0) return false;
                offset += read;
            }
            return true;
        }

        public static void ReimportGeneratedAssets()
        {
            foreach (var folder in new[] { EU.Art, EU.Root + "/Audio", EU.Root + "/Fonts" })
            {
                if (AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.ImportAsset(folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
