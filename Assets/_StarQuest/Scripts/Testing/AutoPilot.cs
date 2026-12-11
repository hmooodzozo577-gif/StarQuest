using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using StarQuest.Core;
using StarQuest.Enemies;
using StarQuest.Gameplay;
using StarQuest.Player;
using UnityEngine;

namespace StarQuest.Testing
{
    /// <summary>
    /// Plays the whole level with real movement (no teleporting): runs, jumps over gaps, spikes and
    /// enemies, times moving platforms and spike balls, collects all 19 stars and enters the portal.
    /// Used to record the gameplay video and by a PlayMode test that proves the level can be completed.
    /// </summary>
    public class AutoPilot : MonoBehaviour
    {
        private LevelContext _ctx;
        private ScriptedPlayerInput _input;
        private PlayerController _player;
        private List<MovingPlatform> _platforms;
        private List<PathMover> _hazards;
        private List<EnemyPatrol> _enemies;
        private bool _hopping;

        public bool Finished { get; private set; }
        public bool Failed { get; private set; }
        public string Status { get; private set; } = "starting";
        public int HeartsLost { get; private set; }
        public readonly List<string> Log = new List<string>();

        public static AutoPilot StartOn(LevelContext context)
        {
            var go = new GameObject("AutoPilot");
            var pilot = go.AddComponent<AutoPilot>();
            pilot.Begin(context);
            return pilot;
        }

        private void Begin(LevelContext context)
        {
            _ctx = context;
            _player = context.Player;
            _input = new ScriptedPlayerInput();
            _player.InputSource = _input;
            _platforms = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).OrderBy(p => p.transform.position.x).ToList();
            _hazards = FindObjectsByType<PathMover>(FindObjectsSortMode.None).Where(m => !(m is MovingPlatform)).OrderBy(m => m.transform.position.x).ToList();
            _enemies = FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None).OrderBy(e => e.transform.position.x).ToList();
            _ctx.PlayerHealth.Damaged += _ => { HeartsLost++; Note("hit at x=" + X.ToString("F1")); };
            _ctx.Collectibles.StarCollected += s => Note("got " + s.StarId + " at x=" + X.ToString("F1") + " y=" + Y.ToString("F1"));
            StartCoroutine(Run());
        }

        private float X => _player.Body.position.x;
        private float Y => _player.Body.position.y;

        private void Note(string message)
        {
            string line = $"[{Time.time:F1}s] {message}";
            Log.Add(line);
            Debug.Log("[AutoPilot] " + line);
        }

        private void Fail(string reason)
        {
            Failed = true;
            Status = "FAILED: " + reason + $" (x={X:F2}, y={Y:F2})";
            Note(Status);
            _input.Horizontal = 0f;
        }

        private bool Alive => !_ctx.PlayerHealth.IsDead && !Failed;

        // ------------------------------------------------------------------ primitives

        /// <summary>Runs to x and stops there.</summary>
        private IEnumerator WalkTo(float target, float tolerance = 0.12f, bool avoidEnemies = true)
        {
            Status = "walk to " + target;
            float t = 0f;
            while (Alive)
            {
                float d = target - X;
                if (Mathf.Abs(d) <= tolerance && Mathf.Abs(_player.Velocity.x) < 0.6f) break;
                _input.Horizontal = Mathf.Clamp(d * 2.5f, -1f, 1f);
                if (avoidEnemies && EnemyAhead(Mathf.Sign(d)) != null) yield return Hop(Mathf.Sign(d), EnemyAhead(Mathf.Sign(d)));
                t += Time.deltaTime;
                if (t > 25f) { Fail("walk timeout to " + target); yield break; }
                yield return null;
            }
            _input.Horizontal = 0f;
        }

        /// <summary>Runs to the take-off point at full speed, jumps, steers to the landing point, lands.</summary>
        private IEnumerator Jump(float takeoff, float land, float hold = 0.6f, Func<float> movingLand = null, bool avoidEnemies = true)
        {
            Status = $"jump {takeoff} -> {land}";
            float dir = Mathf.Sign(land - takeoff);
            if (dir == 0f) dir = 1f;

            // approach (from behind the take-off point)
            float t = 0f;
            if ((takeoff - X) * dir < -0.6f) yield return WalkTo(takeoff - dir * 0.8f, 0.2f, avoidEnemies);
            while (Alive && (takeoff - X) * dir > 0.02f)
            {
                _input.Horizontal = dir;
                if (avoidEnemies && EnemyAhead(dir) != null) yield return Hop(dir, EnemyAhead(dir));
                t += Time.deltaTime;
                if (t > 25f) { Fail("approach timeout " + takeoff); yield break; }
                yield return null;
            }
            yield return Leap(land, hold, movingLand);
        }

        /// <summary>Jumps from the current position and steers to the landing point.</summary>
        private IEnumerator Leap(float land, float hold = 0.6f, Func<float> movingLand = null)
        {
            float startY = Y;
            _input.PressJump(true);
            bool airborne = false;
            float air = 0f;
            while (Alive)
            {
                float target = movingLand != null ? movingLand() : land;
                float d = target - X;
                _input.Horizontal = Mathf.Abs(d) > 0.08f ? Mathf.Clamp(d * 2f, -1f, 1f) : 0f;
                air += Time.deltaTime;
                if (air > hold) _input.ReleaseJump();
                if (!_player.IsGrounded) airborne = true;
                if (airborne && _player.IsGrounded && air > 0.15f) break;
                if (air > 4f) { Fail($"leap to {land} never landed"); yield break; }
                yield return null;
            }
            _input.ReleaseJump();
            _input.Horizontal = 0f;
        }

        private IEnumerator WaitUntil(Func<bool> condition, string what, float timeout = 20f)
        {
            Status = "wait: " + what;
            _input.Horizontal = 0f;
            float t = 0f;
            while (Alive && !condition())
            {
                t += Time.deltaTime;
                if (t > timeout) { Fail("wait timeout: " + what); yield break; }
                yield return null;
            }
        }

        private IEnumerator Pause(float seconds)
        {
            _input.Horizontal = 0f;
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>An enemy walking on the same surface just ahead, or null.</summary>
        private EnemyPatrol EnemyAhead(float dir)
        {
            if (_hopping || !_player.IsGrounded) return null;
            foreach (var e in _enemies)
            {
                float dx = (e.transform.position.x - X) * dir;
                float dy = Mathf.Abs(e.transform.position.y - Y);
                if (dx > -0.2f && dx < 1.9f && dy < 0.6f) return e;
            }
            return null;
        }

        /// <summary>Reactive hop over an enemy while keeping the running direction.</summary>
        private IEnumerator Hop(float dir, EnemyPatrol enemy)
        {
            _hopping = true;
            Note("hop over " + enemy.name + " at x=" + X.ToString("F1"));
            _input.Horizontal = dir;
            _input.PressJump(true);
            float air = 0f;
            bool left = false;
            while (Alive)
            {
                _input.Horizontal = dir;
                air += Time.deltaTime;
                if (!_player.IsGrounded) left = true;
                if (left && _player.IsGrounded && air > 0.15f) break;
                if (air > 3f) break;
                yield return null;
            }
            _input.ReleaseJump();
            _hopping = false;
        }
        private EnemyPatrol EnemyNear(float x) => _enemies.OrderBy(e => Mathf.Abs(e.transform.position.x - x)).First();
        private MovingPlatform PlatformNear(float x) => _platforms.OrderBy(p => Mathf.Abs(p.transform.position.x - x)).First();
        private PathMover HazardNear(float x) => _hazards.OrderBy(h => Mathf.Abs(h.transform.position.x - x)).First();

        // ------------------------------------------------------------------ the route

        private IEnumerator Run()
        {
            yield return Pause(1.0f);
            Note("start");

            // ===== Starlight Meadows
            yield return WalkTo(6.2f);                                  // star_01
            yield return Jump(9.8f, 12.4f);                             // up on the step
            yield return WalkTo(13.0f);
            yield return Leap(13.0f);                                   // star_02 above the step
            var blob1 = EnemyNear(19f);
            yield return Jump(14.5f, 18.2f);                            // floating island, star_03
            yield return WalkTo(19.6f);
            yield return WaitUntil(() => blob1.transform.position.x < 18.6f && blob1.Direction < 0, "blob 1 moving away");
            yield return WalkTo(21.9f, 0.15f, false);                   // drop down behind the blob
            yield return Jump(23.4f, 27.2f, 0.6f, null, false);         // first pit
            yield return Jump(29.5f, 31.9f);                            // spike
            yield return WalkTo(34.0f);                                 // star_04
            yield return Jump(37.0f, 39.2f);                            // step
            yield return Jump(41.4f, 44.3f);                            // floating island, star_05
            yield return WalkTo(45.2f);
            yield return Jump(46.5f, 49.0f);                            // golden_01
            yield return Jump(49.6f, 54.5f);                            // over the second pit
            yield return WalkTo(89.2f);                                 // into the caverns, checkpoint

            // ===== Crystal Caverns
            yield return WalkTo(92.0f);
            yield return Leap(92.0f);                                   // star_06
            var mp1 = PlatformNear(100f);
            yield return WalkTo(95.4f);
            yield return WaitUntil(() => mp1.transform.position.x < 99.2f && mp1.Velocity.x >= 0f, "platform 1 near");
            yield return Leap(0f, 0.6f, () => mp1.transform.position.x);
            yield return WaitUntil(() => mp1.transform.position.x > 101.6f, "ride to the star");
            yield return Leap(0f, 0.6f, () => mp1.transform.position.x); // star_07 above the pit
            yield return WaitUntil(() => mp1.transform.position.x > 104.6f, "ride to the far side");
            yield return Leap(109.6f);
            yield return Jump(110.4f, 113.4f);                          // floating island, star_08
            yield return WalkTo(114.6f);
            var blob2 = EnemyNear(114f);
            yield return WaitUntil(() => blob2.transform.position.x < 113.8f && blob2.Direction < 0, "blob 2 moving away");
            yield return Jump(115.5f, 117.5f, 0.25f, null, false);      // short drop before the spikes
            yield return Jump(117.6f, 121.3f, 0.6f, null, false);       // spikes
            yield return Jump(121.6f, 125.4f, 0.6f, null, false);       // pit
            var mp2 = PlatformNear(130f);
            yield return WalkTo(127.4f);
            yield return WaitUntil(() => mp2.transform.position.y < 0.45f && mp2.Velocity.y <= 0.01f, "lift at the bottom");
            yield return Leap(130f);
            yield return WaitUntil(() => mp2.transform.position.y > 3.6f, "lift up", 15f);
            yield return WalkTo(129.2f, 0.15f, false);
            yield return Leap(125.8f);                                  // golden_02
            yield return WalkTo(126.2f);
            yield return WaitUntil(() => mp2.transform.position.y > 3.6f && Mathf.Abs(mp2.Velocity.y) < 0.05f, "lift at the top");
            yield return Leap(0f, 0.6f, () => mp2.transform.position.x);
            var mush1 = EnemyNear(136f);
            yield return WaitUntil(() => mp2.transform.position.y > 3.6f && mush1.transform.position.x > 136.5f && mush1.Direction > 0, "mushroom 1 walking away");
            yield return Leap(133.4f);                                  // onto the ledge
            yield return WalkTo(139.6f);                                // star_09 (hops the mushroom if needed)
            yield return WalkTo(147.6f);
            yield return Jump(148.2f, 151.8f);                          // spikes
            yield return Jump(154.4f, 157.8f);                          // spikes + star_10
            var mush2 = EnemyNear(162f);
            yield return WaitUntil(() => mush2.Direction < 0 && mush2.transform.position.x > 162.5f && mush2.transform.position.x < 164.2f,
                                   "mushroom 2 coming back");
            yield return WalkTo(171.3f);                                // hop mushroom 2 while it walks towards us

            // ===== Celestial Gateway
            yield return Jump(171.5f, 175.6f);                          // ruins, star_11
            yield return WalkTo(177.4f);
            yield return Jump(178.5f, 182.2f);
            yield return WalkTo(183.0f);
            yield return Leap(183.0f);                                  // star_12
            var ball1 = HazardNear(186f);
            var blob3 = EnemyNear(190f);
            yield return WalkTo(184.4f);
            yield return WaitUntil(() => ball1.transform.position.y < -0.6f && ball1.Velocity.y <= 0f &&
                                         blob3.transform.position.x > 190.4f, "spike ball low and blob 3 far");
            yield return Leap(188.2f);
            yield return WalkTo(192.6f);                                // hops blob 3
            yield return Jump(192.7f, 196.2f);                          // star_13
            yield return WalkTo(197.4f);
            var mp3 = PlatformNear(203f);
            yield return WaitUntil(() => mp3.transform.position.x < 200.4f && mp3.Velocity.x >= 0f, "platform 3 near");
            yield return Leap(0f, 0.6f, () => mp3.transform.position.x);
            yield return WaitUntil(() => mp3.transform.position.x > 206.8f, "ride platform 3");
            yield return Leap(211.4f);
            var ball2 = HazardNear(213f);
            yield return WaitUntil(() => ball2.transform.position.y > 6.6f && ball2.Velocity.y >= 0f, "spike ball up");
            yield return WalkTo(215.2f);                                // star_14
            yield return Jump(215.6f, 219.4f);
            yield return Jump(220.0f, 223.0f);                          // spikes + star_15
            var mush3 = EnemyNear(228f);
            yield return WalkTo(223.6f);
            yield return WaitUntil(() => mush3.Direction > 0 && mush3.transform.position.x > 228.4f, "mushroom 3 walking away");
            yield return Leap(226.3f);                                  // down to the safe end of the mushroom ruin
            yield return WaitUntil(() => mush3.Direction < 0 && mush3.transform.position.x < 228.6f, "mushroom 3 coming back");
            yield return WalkTo(230.6f);                                // hops mushroom 3, waits at the far end
            var mp4 = PlatformNear(234f);
            yield return WaitUntil(() => mp4.transform.position.y < 2.85f && Mathf.Abs(mp4.Velocity.y) < 0.05f, "lift 4 at the bottom");
            yield return Leap(0f, 0.6f, () => mp4.transform.position.x);
            yield return WaitUntil(() => mp4.transform.position.y > 6.6f, "lift 4 up", 15f);
            yield return Leap(238.4f);                                  // golden_03
            yield return WalkTo(240.5f, 0.2f, false);                   // drop to the ruin below
            yield return WalkTo(243.2f);                                // star_16
            yield return Jump(244.5f, 248.4f);
            yield return Jump(251.5f, 255.6f);
            yield return WalkTo(266.0f, 0.15f);                         // into the portal
            yield return Pause(0.4f);

            Status = "enter portal";
            _input.PressInteract();
            yield return WaitUntil(() => _ctx.State.State == GameState.Victory, "victory", 8f);
            if (!Failed && _ctx.PlayerHealth.IsDead) Fail("the explorer died");
            if (!Failed && _ctx.State.State != GameState.Victory) Fail("no victory (state " + _ctx.State.State + ")");
            if (!Failed)
            {
                Finished = true;
                Status = "victory";
                Note($"victory: {_ctx.Collectibles.OrdinaryCollected}/16 stars, {_ctx.Collectibles.GoldenCollected}/3 golden, score {_ctx.Score.Score}, hearts lost {HeartsLost}");
                var missing = _ctx.Collectibles.Stars.Where(s => !s.IsCollected)
                                  .Select(s => s.StarId + "@" + s.transform.position.x.ToString("F1") + "," + s.transform.position.y.ToString("F1"));
                Note("missed: " + string.Join(" ", missing));
            }
        }
    }
}
