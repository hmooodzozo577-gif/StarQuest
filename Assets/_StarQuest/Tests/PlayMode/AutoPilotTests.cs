using System.Collections;
using NUnit.Framework;
using StarQuest.Core;
using StarQuest.SaveSystem;
using StarQuest.Testing;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace StarQuest.Tests
{
    /// <summary>
    /// Proves the whole level can be completed with real movement: the autopilot runs, jumps,
    /// rides platforms, avoids enemies and hazards, collects all 19 stars and enters the portal.
    /// Uses a fixed 1/30 s frame time, exactly like the gameplay video recording.
    /// </summary>
    public class AutoPilotTests
    {
        private string _oldPrefix;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _oldPrefix = SaveManager.KeyPrefix;
            SaveManager.KeyPrefix = "starquest.autopilot.";
            SaveManager.DeleteAll();
            RunState.PrepareFreshRun();
            Time.captureDeltaTime = 1f / 30f;
            var previous = LevelContext.Current;
            SceneManager.LoadScene(SceneNames.Level);
            float t = 0f;
            while ((LevelContext.Current == null || LevelContext.Current == previous || !LevelContext.Current.State.IsPlaying) && t < 10f)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            SaveManager.DeleteAll();
            SaveManager.KeyPrefix = _oldPrefix;
            yield return null;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator AutoPilotCompletesTheLevelWithAllStars()
        {
            var ctx = LevelContext.Current;
            Assert.IsNotNull(ctx);
            var pilot = AutoPilot.StartOn(ctx);
            float gameTime = 0f;
            while (!pilot.Finished && !pilot.Failed && gameTime < 600f)
            {
                gameTime += Time.deltaTime;
                yield return null;
            }
            string log = string.Join("\n", pilot.Log);
            Debug.Log("[AutoPilotTest] " + pilot.Status + " after " + gameTime.ToString("F0") + " s of game time\n" + log);
            Assert.IsTrue(pilot.Finished, pilot.Status + "\n" + log);
            Assert.AreEqual(16, ctx.Collectibles.OrdinaryCollected, "ordinary stars\n" + log);
            Assert.AreEqual(3, ctx.Collectibles.GoldenCollected, "golden stars\n" + log);
            Assert.AreEqual(31, ctx.Score.Score);
            Assert.AreEqual(GameState.Victory, ctx.State.State);
        }
    }
}
