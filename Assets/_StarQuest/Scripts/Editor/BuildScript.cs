using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StarQuest.EditorTools
{
    /// <summary>
    /// Windows standalone build. Output: Builds/Windows/StarQuest.exe (+ StarQuest_Data, UnityPlayer.dll ...).
    /// Batch: Unity -batchmode -projectPath . -executeMethod StarQuest.EditorTools.BuildScript.BuildWindowsBatch -quit
    /// </summary>
    public static class BuildScript
    {
        public const string OutputFolder = "Builds/Windows";
        public const string ExeName = "StarQuest.exe";

        public static BuildReport BuildWindows()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new Exception("[StarQuest] No scenes in build settings. Run Build Everything first.");
            Directory.CreateDirectory(OutputFolder);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputFolder, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[StarQuest] Build result: {s.result}, size {s.totalSize / (1024f * 1024f):F1} MB, " +
                      $"errors {s.totalErrors}, warnings {s.totalWarnings}, time {s.totalTime}");
            return report;
        }

        public static void BuildWindowsBatch()
        {
            try
            {
                var report = BuildWindows();
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
