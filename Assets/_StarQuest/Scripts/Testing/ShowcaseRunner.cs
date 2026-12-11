using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StarQuest.Core;
using StarQuest.Gameplay;
using StarQuest.Localization;
using StarQuest.Player;
using StarQuest.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarQuest.Testing
{
    /// <summary>
    /// Automated smoke test + screenshot tour of the BUILT game. Inactive unless the executable is
    /// started with:  StarQuest.exe -sqShowcase "C:\path\to\Screenshots"
    /// It walks through every screen in English and Arabic, exercises the main systems (stars,
    /// checkpoint, portal, damage, game over, restart, victory), records PASS/FAIL checks and
    /// frame-time statistics in showcase_report.txt, then quits.
    /// </summary>
    public class ShowcaseRunner : MonoBehaviour
    {
        private string _outDir;
        private readonly StringBuilder _report = new StringBuilder();
        private int _shot;
        private int _passed, _failed;
        private readonly List<float> _frameTimes = new List<float>();
        private bool _measuring;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.FindIndex(args, a => a.Equals("-sqShowcase", StringComparison.OrdinalIgnoreCase));
            if (i < 0) return;
            string dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Path.Combine(Application.dataPath, "..", "Screenshots");
            var go = new GameObject("ShowcaseRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<ShowcaseRunner>()._outDir = dir;
        }

        private void Start()
        {
            Directory.CreateDirectory(_outDir);
            Log("Star Quest showcase run " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Log("Resolution: " + Screen.width + "x" + Screen.height + ", Unity " + Application.unityVersion + ", GPU: " + SystemInfo.graphicsDeviceName);
            StartCoroutine(Run());
        }

        private void Update()
        {
            if (_measuring) _frameTimes.Add(Time.unscaledDeltaTime);
        }

        private void Log(string line)
        {
            _report.AppendLine(line);
            Debug.Log("[Showcase] " + line);
        }

        private void Check(string name, bool ok)
        {
            if (ok) _passed++; else _failed++;
            Log((ok ? "PASS  " : "FAIL  ") + name);
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            _shot++;
            string file = Path.Combine(_outDir, _shot.ToString("00") + "_" + name + ".png");
            ScreenCapture.CaptureScreenshot(file);
            yield return null;
            yield return null;
            Log("screenshot " + Path.GetFileName(file));
        }

        private static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

        private static IEnumerator WaitFor(Func<bool> condition, float timeout = 10f)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static void SetLanguage(Language language) => GameServices.Settings?.SetLanguage(language);

        private IEnumerator Run()
        {
            // ---------------------------------------------------------------- splash & menu
            yield return Wait(1.4f);
            yield return Shot("splash");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 8f);
            Check("Splash opens the main menu automatically", SceneManager.GetActiveScene().name == SceneNames.MainMenu);
            SetLanguage(Language.English);
            yield return Wait(1.6f);
            yield return Shot("main_menu_en");

            var menu = FindFirstObjectByType<MainMenuController>();
            menu.Settings.Open(null);
            yield return Wait(0.6f);
            yield return Shot("settings_en");
            menu.Settings.SetLanguage(Language.Arabic);
            yield return Wait(0.5f);
            Check("Language switches to Arabic without restart", GameServices.Localization.IsRightToLeft);
            yield return Shot("settings_ar");
            menu.Settings.Close();
            yield return Wait(0.5f);
            yield return Shot("main_menu_ar");
            menu.Credits.Open(null);
            yield return Wait(0.6f);
            yield return Shot("credits_ar");
            menu.Credits.Close();
            SetLanguage(Language.English);
            menu.Credits.Open(null);
            yield return Wait(0.6f);
            yield return Shot("credits_en");
            menu.Credits.Close();
            menu.Confirm.Open("confirm.quit", null);
            yield return Wait(0.5f);
            yield return Shot("quit_confirm_en");
            menu.Confirm.Cancel();
            yield return Wait(0.3f);

            // ---------------------------------------------------------------- story
            menu.PlayButton.onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.StoryIntro, 6f);
            Check("Play opens the story introduction", SceneManager.GetActiveScene().name == SceneNames.StoryIntro);
            yield return Wait(3.2f);
            yield return Shot("story_page1_en");
            var story = FindFirstObjectByType<StoryIntroController>();
            story.Continue();
            story.Continue();
            SetLanguage(Language.Arabic);
            yield return Wait(3f);
            yield return Shot("story_page2_ar");
            story.Continue();
            yield return Wait(3f);
            yield return Shot("story_page3_ar");
            SetLanguage(Language.English);
            story.Skip();
            yield return WaitFor(() => LevelContext.Current != null && LevelContext.Current.State.IsPlaying, 8f);
            Check("Skip starts the level", LevelContext.Current != null);

            // ---------------------------------------------------------------- level tour
            var ctx = LevelContext.Current;
            var input = new ScriptedPlayerInput();
            ctx.Player.InputSource = input;
            _measuring = true;
            yield return Wait(1.0f);
            input.Horizontal = 1f;
            yield return Wait(0.5f);
            input.Horizontal = 0f;
            yield return Wait(1.2f);
            yield return Shot("zone1_start_en");
            Check("Player moves with input", ctx.Player.transform.position.x > 1.5f);

            SetLanguage(Language.Arabic);
            yield return Wait(0.6f);
            yield return Shot("zone1_hud_ar");
            SetLanguage(Language.English);

            yield return TeleportTo(ctx, new Vector2(12.6f, 1.05f), 0.4f);
            input.PressJump();
            yield return Wait(0.35f);
            yield return Shot("zone1_jump");
            input.ReleaseJump();
            yield return Wait(1f);
            Check("Jumping collects the star above the step", ctx.Collectibles.OrdinaryCollected >= 1);

            // Sightseeing teleports can land next to enemies: keep the explorer safe until the damage checks.
            ctx.PlayerHealth.DamageEnabled = false;
            yield return TeleportTo(ctx, new Vector2(46.6f, 3.05f), 1.2f);
            yield return Shot("zone1_golden_area");

            yield return TeleportTo(ctx, new Vector2(87.2f, 0.05f), 1.4f);
            Check("Checkpoint activates", ctx.Checkpoints.Active != null && RunState.HasCheckpoint);
            yield return Shot("zone2_checkpoint");

            var platform = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).OrderBy(p => p.transform.position.x).First();
            yield return TeleportTo(ctx, (Vector2)platform.transform.position + new Vector2(0f, 0.35f), 1.2f);
            yield return Shot("zone2_moving_platform");
            Check("Moving platform carries the explorer", Mathf.Abs(ctx.Player.transform.position.x - platform.transform.position.x) < 1.4f &&
                  ctx.Player.transform.position.y > platform.transform.position.y);
            yield return TeleportTo(ctx, new Vector2(129.5f, 0.05f), 1.8f);
            yield return Shot("zone2_caverns");

            yield return TeleportTo(ctx, new Vector2(182f, 2.05f), 1.8f);
            yield return Shot("zone3_gateway");
            yield return TeleportTo(ctx, new Vector2(241f, 3.05f), 1.6f);
            yield return Shot("zone3_ruins");
            Check("Explorer survives the region tour", !ctx.PlayerHealth.IsDead && ctx.State.IsPlaying);

            // ---------------------------------------------------------------- portal
            yield return TeleportTo(ctx, new Vector2(264f, 5.05f), 0.9f);
            Check("Portal stays locked below 12 stars", !ctx.Portal.IsUnlocked);
            yield return Shot("portal_locked");
            CollectOrdinary(ctx, 12);
            yield return Wait(1.3f);
            Check("Portal unlocks at 12 ordinary stars", ctx.Portal.IsUnlocked);
            yield return Shot("portal_unlocked");

            // ---------------------------------------------------------------- pause
            ctx.Game.Pause();
            yield return Wait(0.5f);
            Check("Pause freezes time", Mathf.Approximately(Time.timeScale, 0f));
            yield return Shot("pause_en");
            SetLanguage(Language.Arabic);
            yield return Wait(0.4f);
            yield return Shot("pause_ar");
            SetLanguage(Language.English);
            ctx.Game.Resume();
            yield return Wait(0.4f);
            Check("Resume restores time", Mathf.Approximately(Time.timeScale, 1f));

            // ---------------------------------------------------------------- damage & game over
            yield return TeleportTo(ctx, new Vector2(258f, 5.05f), 0.5f);
            ctx.PlayerHealth.DamageEnabled = true;
            Check("Explorer starts the damage check with 3 hearts", ctx.PlayerHealth.CurrentHearts == 3);
            for (int i = 0; i < 3; i++)
            {
                ctx.PlayerHealth.TakeDamage(1, ctx.Player.transform.position + Vector3.left);
                if (i == 0)
                {
                    yield return Wait(0.15f);
                    yield return Shot("damage_feedback");
                    Check("Damage removes exactly one heart", ctx.PlayerHealth.CurrentHearts == 2);
                }
                yield return Wait(1.35f);
            }
            yield return WaitFor(() => ctx.State.State == GameState.GameOver, 4f);
            Check("Losing all hearts shows Game Over", ctx.State.State == GameState.GameOver);
            yield return Wait(0.8f);
            yield return Shot("game_over_en");
            SetLanguage(Language.Arabic);
            yield return Wait(0.4f);
            yield return Shot("game_over_ar");
            SetLanguage(Language.English);

            // ---------------------------------------------------------------- checkpoint restart
            int snapshotScore = RunState.Checkpoint != null ? RunState.Checkpoint.Score : -1;
            ctx.Game.RestartFromCheckpoint();
            yield return WaitFor(() => LevelContext.Current != null && LevelContext.Current != ctx && LevelContext.Current.State.IsPlaying, 8f);
            var ctx2 = LevelContext.Current;
            yield return Wait(1.0f);
            Check("Checkpoint restart restores the snapshot", ctx2 != ctx && ctx2.Score.Score == snapshotScore &&
                  ctx2.PlayerHealth.CurrentHearts == 3 && Mathf.Abs(ctx2.Player.transform.position.x - 88.9f) < 2f);
            yield return Shot("checkpoint_restart");

            // ---------------------------------------------------------------- victory
            var input2 = new ScriptedPlayerInput();
            ctx2.Player.InputSource = input2;
            CollectOrdinary(ctx2, 13);
            var golden = ctx2.Collectibles.Stars.FirstOrDefault(s => s.Type == StarType.Golden && !s.IsCollected);
            if (golden != null) golden.Collect();
            yield return TeleportTo(ctx2, new Vector2(266f, 5.05f), 0.8f);
            input2.PressInteract();
            yield return WaitFor(() => ctx2.State.State == GameState.Victory, 6f);
            Check("Entering the unlocked portal triggers Victory", ctx2.State.State == GameState.Victory);
            _measuring = false;
            yield return Wait(1.4f);
            yield return Shot("victory_en");
            SetLanguage(Language.Arabic);
            yield return Wait(0.5f);
            yield return Shot("victory_ar");
            SetLanguage(Language.English);
            Check("Best score saved", SaveSystem.SaveManager.BestScore >= ctx2.Score.Score);

            // ---------------------------------------------------------------- report
            if (_frameTimes.Count > 0)
            {
                var sorted = _frameTimes.OrderBy(t => t).ToList();
                float avg = _frameTimes.Average();
                float p95 = sorted[(int)(sorted.Count * 0.95f)];
                Log($"Frames measured: {_frameTimes.Count}, average {1f / avg:F1} FPS ({avg * 1000f:F2} ms), 95th percentile frame {p95 * 1000f:F2} ms");
            }
            Log($"RESULT: {_passed} passed, {_failed} failed");
            File.WriteAllText(Path.Combine(_outDir, "showcase_report.txt"), _report.ToString());
            yield return Wait(0.5f);
            Application.Quit(_failed == 0 ? 0 : 1);
        }

        private static IEnumerator TeleportTo(LevelContext ctx, Vector2 position, float settle)
        {
            ctx.Player.Teleport(position);
            ctx.Camera.SnapToTarget();
            yield return new WaitForSecondsRealtime(settle);
        }

        private static void CollectOrdinary(LevelContext ctx, int target)
        {
            foreach (var star in ctx.Collectibles.Stars)
            {
                if (ctx.Collectibles.OrdinaryCollected >= target) break;
                if (star.Type == StarType.Ordinary && !star.IsCollected) star.Collect();
            }
        }
    }
}
