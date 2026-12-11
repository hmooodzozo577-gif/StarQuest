using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using StarQuest.Core;
using StarQuest.Gameplay;
using StarQuest.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StarQuest.Tests
{
    /// <summary>Build settings, missing scripts, unassigned references and pure game rules.</summary>
    public class ProjectIntegrityTests
    {
        private static readonly string[] ScenePaths = SceneNames.All.Select(n => "Assets/_StarQuest/Scenes/" + n + ".unity").ToArray();

        [Test]
        public void AllScenesAreInBuildSettingsInOrder()
        {
            var enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(ScenePaths, enabled);
            foreach (var path in ScenePaths) Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), path);
        }

        [Test]
        public void ScenesHaveNoMissingScripts()
        {
            foreach (var path in ScenePaths)
            {
                var scene = EditorSceneManager.OpenScene(path);
                int missing = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Assert.AreEqual(0, missing, "Missing scripts in " + path);
            }
        }

        [Test]
        public void PrefabsHaveNoMissingScripts()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_StarQuest" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                int missing = prefab.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Assert.AreEqual(0, missing, "Missing scripts in " + path);
            }
        }

        [Test]
        public void SceneComponentsHaveNoUnassignedReferences()
        {
            // Optional fields: panel pop-animation target, default selection, slider/toggle glow.
            var allowedNull = new HashSet<string> { "content", "firstSelected", "focusGlow" };
            var problems = new List<string>();
            foreach (var path in ScenePaths)
            {
                var scene = EditorSceneManager.OpenScene(path);
                foreach (var behaviour in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
                {
                    if (behaviour == null || behaviour.GetType().Namespace == null || !behaviour.GetType().Namespace.StartsWith("StarQuest")) continue;
                    var so = new SerializedObject(behaviour);
                    var it = so.GetIterator();
                    bool enter = true;
                    while (it.NextVisible(enter))
                    {
                        enter = true;
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null &&
                            it.name != "m_Script" && !allowedNull.Contains(it.name))
                        {
                            problems.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ": " + behaviour.GetType().Name + "." + it.propertyPath + " on " + behaviour.name);
                        }
                    }
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void ServicesPrefabExistsInResources()
        {
            var prefab = Resources.Load<GameObject>(GameBootstrap.ServicesResourcePath);
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<ServicesRoot>());
        }

        [Test]
        public void ScoreRules()
        {
            var cfg = ScriptableObject.CreateInstance<GameConfig>();
            Assert.AreEqual(1, ScoreManager.PointsFor(StarType.Ordinary, cfg));
            Assert.AreEqual(5, ScoreManager.PointsFor(StarType.Golden, cfg));
            Assert.AreEqual(3, cfg.maxHearts);
            Assert.AreEqual(1.2f, cfg.invulnerabilityDuration, 0.001f);
        }

        [Test]
        public void RunStateKeepsCheckpointOnlyForCheckpointRestarts()
        {
            var snap = new CheckpointSnapshot { CheckpointId = "cp", Score = 7, RespawnPosition = new Vector2(1, 2) };
            snap.CollectedStarIds.Add("star_01");
            RunState.PrepareFreshRun();
            RunState.SaveCheckpoint(snap);
            snap.CollectedStarIds.Add("star_99"); // the stored snapshot is a copy
            Assert.IsTrue(RunState.HasCheckpoint);
            Assert.AreEqual(1, RunState.Checkpoint.CollectedStarIds.Count);

            RunState.PrepareCheckpointRestart();
            Assert.AreEqual(LevelStartMode.FromCheckpoint, RunState.ConsumeStartMode());
            Assert.IsTrue(RunState.HasCheckpoint, "Checkpoint must survive a checkpoint restart");

            Assert.AreEqual(LevelStartMode.Fresh, RunState.ConsumeStartMode());
            Assert.IsFalse(RunState.HasCheckpoint, "A fresh start clears the checkpoint");
        }

        [Test]
        public void BestScoreOnlyIncreases()
        {
            string old = SaveManager.KeyPrefix;
            SaveManager.KeyPrefix = "starquest.edittest.";
            try
            {
                SaveManager.DeleteAll();
                Assert.IsTrue(SaveManager.SubmitScore(10, 8));
                Assert.IsFalse(SaveManager.SubmitScore(6, 5));
                Assert.AreEqual(10, SaveManager.BestScore);
                Assert.IsTrue(SaveManager.SubmitScore(31, 16));
                Assert.AreEqual(31, SaveManager.BestScore);
            }
            finally
            {
                SaveManager.DeleteAll();
                SaveManager.KeyPrefix = old;
            }
        }
    }
}
