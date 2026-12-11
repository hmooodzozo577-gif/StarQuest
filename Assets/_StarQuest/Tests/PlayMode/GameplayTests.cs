using System.Collections;
using System.Linq;
using NUnit.Framework;
using StarQuest.Core;
using StarQuest.Enemies;
using StarQuest.Gameplay;
using StarQuest.Localization;
using StarQuest.Player;
using StarQuest.SaveSystem;
using StarQuest.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace StarQuest.Tests
{
    /// <summary>
    /// Play-mode tests on the real level scene with scripted input. Each test starts a fresh run.
    /// PlayerPrefs use a separate test prefix, so real saves are never touched.
    /// </summary>
    public class GameplayTests
    {
        private LevelContext _ctx;
        private ScriptedPlayerInput _input;
        private string _oldPrefix;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _oldPrefix = SaveManager.KeyPrefix;
            SaveManager.KeyPrefix = "starquest.playtest.";
            SaveManager.DeleteAll();
            RunState.PrepareFreshRun();
            Time.timeScale = 1f;
            yield return LoadLevel();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameServices.Settings?.SetLanguage(Language.English);
            SaveManager.DeleteAll();
            SaveManager.KeyPrefix = _oldPrefix;
            yield return null;
        }

        private IEnumerator LoadLevel()
        {
            // Remember the previous test's level so we never grab objects that are about to be destroyed.
            var previous = LevelContext.Current;
            SceneManager.LoadScene(SceneNames.Level);
            yield return WaitUntilPlaying(previous);
        }

        private IEnumerator WaitUntilPlaying(LevelContext previous)
        {
            float t = 0f;
            while ((LevelContext.Current == null || LevelContext.Current == previous || !LevelContext.Current.State.IsPlaying) && t < 10f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(LevelContext.Current, "Level did not load");
            Assert.AreNotEqual(previous, LevelContext.Current);
            _ctx = LevelContext.Current;
            _input = new ScriptedPlayerInput();
            _ctx.Player.InputSource = _input;
            yield return new WaitForFixedUpdate();
        }

        private static IEnumerator Physics(int steps = 5)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        private IEnumerator Teleport(Vector2 p, int steps = 5)
        {
            _ctx.Player.Teleport(p);
            yield return Physics(steps);
        }

        private IEnumerator WaitGrounded(float timeout = 3f)
        {
            float t = 0f;
            while (!_ctx.Player.IsGrounded && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(_ctx.Player.IsGrounded, "Player never landed");
        }

        // ------------------------------------------------------------------ movement

        [UnityTest]
        public IEnumerator PlayerMovesRightWithInput()
        {
            yield return WaitGrounded();
            float x0 = _ctx.Player.transform.position.x;
            _input.Horizontal = 1f;
            yield return new WaitForSeconds(0.6f);
            _input.Horizontal = 0f;
            float moved = _ctx.Player.transform.position.x - x0;
            float speed = _ctx.Player.Config.maxSpeed;
            Assert.AreEqual(4.2f, speed, 0.001f, "Run speed must be 30% slower than the original 6 units/s");
            Assert.That(moved, Is.InRange(speed * 0.6f * 0.8f, speed * 0.6f + 0.15f), "Distance should match the run speed");
            Assert.IsTrue(_ctx.Player.IsFacingRight);
        }

        [UnityTest]
        public IEnumerator PlayerFacesLeftWhenMovingLeft()
        {
            yield return WaitGrounded();
            _input.Horizontal = -1f;
            yield return new WaitForSeconds(0.3f);
            _input.Horizontal = 0f;
            Assert.IsFalse(_ctx.Player.IsFacingRight);
        }

        [UnityTest]
        public IEnumerator JumpReachesDesignedHeight()
        {
            yield return WaitGrounded();
            float y0 = _ctx.Player.transform.position.y, maxY = y0;
            _input.PressJump();
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                maxY = Mathf.Max(maxY, _ctx.Player.transform.position.y);
                yield return null;
            }
            Assert.That(maxY - y0, Is.InRange(2.1f, 2.8f));
            Assert.AreEqual(1, _ctx.Player.JumpCount);
        }

        [UnityTest]
        public IEnumerator DoubleJumpIsPrevented()
        {
            yield return WaitGrounded();
            float y0 = _ctx.Player.transform.position.y, maxY = y0;
            _input.PressJump();
            yield return new WaitForSeconds(0.25f);
            _input.PressJump(); // second press in the air
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                maxY = Mathf.Max(maxY, _ctx.Player.transform.position.y);
                yield return null;
            }
            Assert.AreEqual(1, _ctx.Player.JumpCount, "A second jump started in the air");
            Assert.Less(maxY - y0, 2.9f);
        }

        [UnityTest]
        public IEnumerator ShortTapGivesLowerJump()
        {
            yield return WaitGrounded();
            float y0 = _ctx.Player.transform.position.y, maxY = y0;
            _input.PressJump(hold: false);
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                maxY = Mathf.Max(maxY, _ctx.Player.transform.position.y);
                yield return null;
            }
            Assert.Less(maxY - y0, 1.6f);
        }

        // ------------------------------------------------------------------ stars & score

        [UnityTest]
        public IEnumerator OrdinaryStarIncreasesCounterOnce()
        {
            var star = _ctx.Collectibles.FindStar("star_01");
            yield return Teleport((Vector2)star.transform.position + Vector2.down * 0.6f);
            Assert.IsTrue(star.IsCollected);
            Assert.AreEqual(1, _ctx.Collectibles.OrdinaryCollected);
            Assert.AreEqual(1, _ctx.Score.Score);
            star.Collect(); // cannot be collected twice
            yield return Teleport((Vector2)star.transform.position + Vector2.down * 0.6f);
            Assert.AreEqual(1, _ctx.Collectibles.OrdinaryCollected);
            Assert.AreEqual(1, _ctx.Score.Score);
        }

        [UnityTest]
        public IEnumerator GoldenStarGivesFivePointsButNotPortalProgress()
        {
            var golden = _ctx.Collectibles.FindStar("golden_01");
            yield return Teleport((Vector2)golden.transform.position + Vector2.down * 0.6f);
            Assert.IsTrue(golden.IsCollected);
            Assert.AreEqual(5, _ctx.Score.Score);
            Assert.AreEqual(1, _ctx.Collectibles.GoldenCollected);
            Assert.AreEqual(0, _ctx.Collectibles.OrdinaryCollected);
            Assert.IsFalse(_ctx.Portal.IsUnlocked);
        }

        // ------------------------------------------------------------------ health

        [UnityTest]
        public IEnumerator DamageRemovesOneHeartWithInvulnerability()
        {
            Assert.IsTrue(_ctx.PlayerHealth.TakeDamage(1, Vector2.zero));
            Assert.AreEqual(2, _ctx.PlayerHealth.CurrentHearts);
            Assert.IsFalse(_ctx.PlayerHealth.TakeDamage(1, Vector2.zero), "Damage during invulnerability");
            Assert.AreEqual(2, _ctx.PlayerHealth.CurrentHearts);
            yield return new WaitForSeconds(1.3f);
            Assert.IsTrue(_ctx.PlayerHealth.TakeDamage(1, Vector2.zero));
            Assert.AreEqual(1, _ctx.PlayerHealth.CurrentHearts);
            Assert.AreEqual(GameState.Playing, _ctx.State.State);
        }

        [UnityTest]
        public IEnumerator SpikesDamageThePlayer()
        {
            yield return Teleport(new Vector2(30.5f, 0.05f), 4);
            Assert.AreEqual(2, _ctx.PlayerHealth.CurrentHearts);
        }

        [UnityTest]
        public IEnumerator EnemyContactDamagesThePlayer()
        {
            var enemy = Object.FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None).OrderBy(e => e.transform.position.x).First();
            yield return Teleport((Vector2)enemy.transform.position + Vector2.up * 0.05f, 3);
            Assert.AreEqual(2, _ctx.PlayerHealth.CurrentHearts);
        }

        [UnityTest]
        public IEnumerator ThreeHitsCauseGameOver()
        {
            for (int i = 0; i < 3; i++)
            {
                _ctx.PlayerHealth.TakeDamage(1, Vector2.zero);
                yield return new WaitForSeconds(1.3f);
            }
            float t = 0f;
            while (_ctx.State.State != GameState.GameOver && t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(GameState.GameOver, _ctx.State.State);
            Assert.IsTrue(Object.FindFirstObjectByType<UIManager>().GameOver.IsOpen);
        }

        [UnityTest]
        public IEnumerator FallingIntoPitCausesGameOver()
        {
            yield return Teleport(new Vector2(25f, -3f), 1);
            float t = 0f;
            while (_ctx.State.State != GameState.GameOver && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(GameState.GameOver, _ctx.State.State);
            Assert.AreEqual(DeathCause.FellIntoPit, _ctx.PlayerHealth.LastDeathCause);
        }

        // ------------------------------------------------------------------ checkpoint & restart

        [UnityTest]
        public IEnumerator CheckpointRestartRestoresConsistentSnapshot()
        {
            _ctx.Collectibles.FindStar("star_01").Collect();
            _ctx.Collectibles.FindStar("golden_01").Collect();
            yield return Teleport(LevelLayout_Checkpoint() + new Vector2(-0.8f, 0.05f), 6);
            Assert.IsTrue(RunState.HasCheckpoint, "Checkpoint not activated");
            Assert.AreEqual(6, RunState.Checkpoint.Score);

            _ctx.Collectibles.FindStar("star_06").Collect(); // after the checkpoint: must be undone
            Assert.AreEqual(7, _ctx.Score.Score);
            _ctx.PlayerHealth.KillByPit();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(GameState.GameOver, _ctx.State.State);

            var old = _ctx;
            old.Game.RestartFromCheckpoint();
            yield return WaitUntilPlaying(old);
            Assert.AreEqual(6, _ctx.Score.Score);
            Assert.AreEqual(1, _ctx.Collectibles.OrdinaryCollected);
            Assert.AreEqual(1, _ctx.Collectibles.GoldenCollected);
            Assert.IsTrue(_ctx.Collectibles.FindStar("star_01").IsCollected);
            Assert.IsFalse(_ctx.Collectibles.FindStar("star_06").IsCollected);
            Assert.AreEqual(3, _ctx.PlayerHealth.CurrentHearts);
            Assert.IsTrue(_ctx.Checkpoints.Active != null && _ctx.Checkpoints.Active.IsActive);
            Assert.Less(Mathf.Abs(_ctx.Player.transform.position.x - (LevelLayout_Checkpoint().x + 0.9f)), 0.5f);
            Assert.IsFalse(_ctx.Portal.IsUnlocked);
        }

        private static Vector2 LevelLayout_Checkpoint()
        {
            return Object.FindFirstObjectByType<Checkpoint>().transform.position;
        }

        [UnityTest]
        public IEnumerator RestartLevelResetsEverything()
        {
            _ctx.Collectibles.FindStar("star_01").Collect();
            yield return Teleport(LevelLayout_Checkpoint() + new Vector2(-0.8f, 0.05f), 6);
            Assert.IsTrue(RunState.HasCheckpoint);
            var old = _ctx;
            old.Game.RestartLevel();
            yield return WaitUntilPlaying(old);
            Assert.AreEqual(0, _ctx.Score.Score);
            Assert.AreEqual(0, _ctx.Collectibles.OrdinaryCollected);
            Assert.IsFalse(RunState.HasCheckpoint);
            Assert.Less(_ctx.Player.transform.position.x, 2f);
            Assert.AreEqual(3, _ctx.PlayerHealth.CurrentHearts);
        }

        // ------------------------------------------------------------------ portal & victory

        private void CollectOrdinary(int count)
        {
            foreach (var s in _ctx.Collectibles.Stars.Where(s => s.Type == StarType.Ordinary && !s.IsCollected).Take(count)) s.Collect();
        }

        [UnityTest]
        public IEnumerator PortalLockedBelowTwelveAndUnlocksAtTwelve()
        {
            CollectOrdinary(11);
            foreach (var g in _ctx.Collectibles.Stars.Where(s => s.Type == StarType.Golden)) g.Collect();
            Assert.IsFalse(_ctx.Portal.IsUnlocked, "Golden stars must not count");
            int lockedEvents = 0;
            _ctx.Portal.LockedApproached += _ => lockedEvents++;
            yield return Teleport((Vector2)_ctx.Portal.transform.position + Vector2.up * 0.05f, 6);
            Assert.AreEqual(1, lockedEvents, "Locked message not raised");
            Assert.AreEqual(1, _ctx.Portal.RemainingStars);
            _input.PressInteract();
            yield return null;
            Assert.AreEqual(GameState.Playing, _ctx.State.State, "Locked portal must not be enterable");

            CollectOrdinary(1);
            Assert.IsTrue(_ctx.Portal.IsUnlocked);
        }

        [UnityTest]
        public IEnumerator EnteringUnlockedPortalTriggersVictoryAndSavesBestScore()
        {
            CollectOrdinary(12);
            yield return Teleport((Vector2)_ctx.Portal.transform.position + Vector2.up * 0.05f, 6);
            _input.PressInteract();
            yield return null;
            Assert.AreEqual(GameState.EnteringPortal, _ctx.State.State);
            float t = 0f;
            while (_ctx.State.State != GameState.Victory && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(GameState.Victory, _ctx.State.State);
            Assert.AreEqual(12, SaveManager.BestScore);
            Assert.IsTrue(Object.FindFirstObjectByType<UIManager>().Victory.IsOpen);
        }

        // ------------------------------------------------------------------ pause

        [UnityTest]
        public IEnumerator PauseFreezesAndResumeRestoresGameplay()
        {
            yield return WaitGrounded();
            _ctx.Game.Pause();
            Assert.AreEqual(GameState.Paused, _ctx.State.State);
            Assert.AreEqual(0f, Time.timeScale);
            float x0 = _ctx.Player.transform.position.x;
            _input.Horizontal = 1f;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(x0, _ctx.Player.transform.position.x, 0.001f);
            Assert.IsTrue(Object.FindFirstObjectByType<UIManager>().PauseMenu.IsOpen);
            _ctx.Game.Resume();
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(0.4f);
            _input.Horizontal = 0f;
            Assert.Greater(_ctx.Player.transform.position.x, x0 + 0.5f);
        }

        // ------------------------------------------------------------------ platforms & enemies

        [UnityTest]
        public IEnumerator MovingPlatformCarriesThePlayer()
        {
            var platform = Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).OrderBy(p => p.transform.position.x).First();
            yield return Teleport((Vector2)platform.transform.position + new Vector2(0f, 0.35f), 3);
            float startX = _ctx.Player.transform.position.x;
            float startPlatformX = platform.transform.position.x;
            yield return new WaitForSeconds(1.5f);
            float moved = platform.transform.position.x - startPlatformX;
            Assert.Greater(Mathf.Abs(moved), 1f, "Platform did not move");
            Assert.AreEqual(moved, _ctx.Player.transform.position.x - startX, 0.35f, "Player was not carried");
            Assert.Greater(_ctx.Player.transform.position.y, platform.transform.position.y);
        }

        [UnityTest]
        public IEnumerator EnemiesStayInsideTheirPatrolAreas()
        {
            _ctx.PlayerHealth.DamageEnabled = false;
            var enemies = Object.FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None);
            for (float t = 0; t < 6f; t += 0.25f)
            {
                yield return new WaitForSeconds(0.25f);
                foreach (var e in enemies)
                {
                    float x = e.transform.position.x;
                    Assert.That(x, Is.InRange(e.LeftBound - 0.05f, e.RightBound + 0.05f), e.name + " left its area");
                }
            }
        }

        // ------------------------------------------------------------------ localization & settings

        [UnityTest]
        public IEnumerator LanguageSwitchUpdatesTextImmediately()
        {
            var hud = Object.FindFirstObjectByType<UIManager>().Hud;
            var score = hud.GetComponentsInChildren<LocalizedText>(true).First(l => l.Key == "hud.score");
            GameServices.Settings.SetLanguage(Language.English);
            yield return null;
            StringAssert.StartsWith("Score", score.Text.text);
            Assert.IsFalse(score.Text.isRightToLeftText);

            GameServices.Settings.SetLanguage(Language.Arabic);
            yield return null;
            Assert.IsTrue(score.Text.isRightToLeftText);
            Assert.IsTrue(RtlTextProcessor.ContainsArabic(score.Text.text));
            Assert.IsTrue(score.Text.text.Any(c => c >= 'ﹰ' && c <= '﻿'), "Arabic must be shaped");

            GameServices.Settings.SetLanguage(Language.English);
            yield return null;
            StringAssert.StartsWith("Score", score.Text.text);
        }

        [UnityTest]
        public IEnumerator SettingsPersistAfterReload()
        {
            var s = GameServices.Settings;
            s.SetLanguage(Language.Arabic);
            s.SetMusicVolume(0.3f);
            s.SetSfxVolume(0.45f);
            s.SetFullscreen(false);
            s.ReloadFromStorage();
            yield return null;
            Assert.AreEqual(Language.Arabic, s.Language);
            Assert.AreEqual(0.3f, s.MusicVolume, 0.001f);
            Assert.AreEqual(0.45f, s.SfxVolume, 0.001f);
            Assert.IsFalse(s.Fullscreen);
            s.SetFullscreen(true);
            s.SetMusicVolume(0.7f);
            s.SetSfxVolume(0.8f);
        }
    }
}
