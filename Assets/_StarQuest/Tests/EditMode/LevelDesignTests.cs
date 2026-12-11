using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using StarQuest.Core;
using StarQuest.EditorTools;
using StarQuest.Gameplay;
using StarQuest.Player;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StarQuest.Tests
{
    /// <summary>
    /// Validates the level design: star counts, scoring totals, checkpoint placement and a
    /// reachability analysis with the player's real jump limits (fair route + backtracking).
    /// </summary>
    public class LevelDesignTests
    {
        private class Segment
        {
            public float x0, x1, top;
            public string label;
            public int group; // moving platform id (0 = static terrain)
            public override string ToString() => label + " [" + x0 + ".." + x1 + "] @ " + top;
        }

        // Jump reach is computed from the real movement settings (PlayerMovementConfig defaults), so the
        // test stays valid when speed or jump values are retuned.
        private static PlayerMovementConfig _cfg;
        private static PlayerMovementConfig Cfg => _cfg != null ? _cfg : (_cfg = ScriptableObject.CreateInstance<PlayerMovementConfig>());

        /// <summary>Seconds in the air until the jump arc comes back down to height <paramref name="dy"/>.</summary>
        private static float AirTime(float dy)
        {
            float g = Mathf.Abs(Physics2D.gravity.y) * Cfg.gravityScale;
            float apexTime = Cfg.jumpImpulse / g;
            float apexHeight = Cfg.FullJumpHeight;
            if (dy > apexHeight) return -1f;
            return apexTime + Mathf.Sqrt(2f * (apexHeight - dy) / (g * Cfg.fallGravityMultiplier));
        }

        /// <summary>Gap (edge to edge) that can be crossed when landing <paramref name="dy"/> higher:
        /// run speed × air time + 0.45 units of edge allowance (ground-check half width and landing
        /// overhang), with a 10% safety margin. Coyote time is not counted, as an extra margin.</summary>
        private static float Reach(float dy) => (Cfg.maxSpeed * AirTime(dy) + 0.45f) * 0.9f;

        private static float MaxStepUp => Cfg.FullJumpHeight - 0.3f;

        [Test]
        public void LevelHasSixteenOrdinaryAndThreeGoldenStars()
        {
            var stars = LevelLayout.Stars();
            Assert.AreEqual(16, stars.Count(s => !s.golden));
            Assert.AreEqual(3, stars.Count(s => s.golden));
            Assert.AreEqual(stars.Count, stars.Select(s => s.id).Distinct().Count(), "Star ids must be unique");
        }

        [Test]
        public void ZonesContainTheRequiredStarDistribution()
        {
            var stars = LevelLayout.Stars();
            int Zone(Vector2 p) => p.x < LevelLayout.CavernsStartX ? 0 : p.x < LevelLayout.GatewayStartX ? 1 : 2;
            CollectionAssert.AreEqual(new[] { 5, 5, 6 }, new[] { 0, 1, 2 }.Select(z => stars.Count(s => !s.golden && Zone(s.pos) == z)).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, new[] { 0, 1, 2 }.Select(z => stars.Count(s => s.golden && Zone(s.pos) == z)).ToArray());
        }

        [Test]
        public void MaximumScoreIsThirtyOne()
        {
            var cfg = ScriptableObject.CreateInstance<GameConfig>();
            int max = LevelLayout.Stars().Sum(s => ScoreManager.PointsFor(s.golden ? StarType.Golden : StarType.Ordinary, cfg));
            Assert.AreEqual(31, max);
            Assert.AreEqual(12, cfg.starsRequiredForPortal);
        }

        [Test]
        public void CheckpointIsNearTheStartOfCrystalCaverns()
        {
            Assert.That(LevelLayout.CheckpointPos.x, Is.InRange(LevelLayout.CavernsStartX, LevelLayout.CavernsStartX + 15f));
        }

        [Test]
        public void JumpPhysicsMatchDesignAssumptions()
        {
            var cfg = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            Assert.That(cfg.FullJumpHeight, Is.InRange(2.2f, 2.8f), "Layout assumes a ~2.45 unit jump");
            Assert.AreEqual(4.2f, cfg.maxSpeed, 0.001f, "Run speed: 6 units/s reduced by 30%");
            Assert.GreaterOrEqual(Reach(0f), 3f, "Level gaps of 3 units must stay crossable");
            Assert.GreaterOrEqual(Reach(1f), 2f, "Gaps of 2 units with a 1-unit step up must stay crossable");
            Assert.GreaterOrEqual(Reach(2f), 2f, "Gaps of 2 units with a 2-unit step up must stay crossable");
            Assert.AreEqual(0.1f, cfg.coyoteTime, 0.001f);
            Assert.AreEqual(0.1f, cfg.jumpBufferTime, 0.001f);
        }

        // ------------------------------------------------------------------ reachability

        private static List<Segment> BuildSegments()
        {
            var occ = new HashSet<Vector2Int>();
            foreach (var b in LevelLayout.Terrain())
                for (int x = b.x0; x < b.x1; x++)
                    for (int y = b.bottom; y < b.top; y++)
                        occ.Add(new Vector2Int(x, y));

            // Walkable surface cells: solid cell with empty cell above and enough head room (2 cells).
            var surfaces = occ.Where(c => !occ.Contains(c + Vector2Int.up) && !occ.Contains(c + new Vector2Int(0, 2)))
                .OrderBy(c => c.y).ThenBy(c => c.x).ToList();
            var segs = new List<Segment>();
            foreach (var c in surfaces)
            {
                var last = segs.LastOrDefault();
                if (last != null && Mathf.Approximately(last.top, c.y + 1) && Mathf.Approximately(last.x1, c.x))
                    last.x1 = c.x + 1;
                else
                    segs.Add(new Segment { x0 = c.x, x1 = c.x + 1, top = c.y + 1, label = "terrain" });
            }
            // Moving platforms: a horizontal mover is standable along its whole sweep; a vertical lift
            // is standable at both ends, and riding it connects the two ends.
            int group = 1;
            foreach (var m in LevelLayout.Platforms())
            {
                var b = m.origin + m.offsetB;
                if (Mathf.Approximately(m.offsetB.y, 0f))
                {
                    segs.Add(new Segment { x0 = Mathf.Min(m.origin.x, b.x) - 1.45f, x1 = Mathf.Max(m.origin.x, b.x) + 1.45f, top = m.origin.y + 0.25f, label = "platform", group = group });
                }
                else
                {
                    segs.Add(new Segment { x0 = m.origin.x - 1.45f, x1 = m.origin.x + 1.45f, top = m.origin.y + 0.25f, label = "liftBottom", group = group });
                    segs.Add(new Segment { x0 = b.x - 1.45f, x1 = b.x + 1.45f, top = b.y + 0.25f, label = "liftTop", group = group });
                }
                group++;
            }
            return segs.Where(s => s.top > LevelLayout.GroundBottom + 1 && s.x0 >= LevelLayout.LevelMinX - 2).ToList();
        }

        private static bool CanJump(Segment a, Segment b)
        {
            float gap = Mathf.Max(0f, Mathf.Max(b.x0 - a.x1, a.x0 - b.x1));
            float dy = b.top - a.top;
            if (dy > MaxStepUp) return false;
            return gap <= Reach(Mathf.Max(dy, -4f));
        }

        private static HashSet<Segment> Reachable(List<Segment> segs, Segment start, bool reverse)
        {
            var seen = new HashSet<Segment> { start };
            var queue = new Queue<Segment>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var a = queue.Dequeue();
                foreach (var b in segs)
                {
                    if (seen.Contains(b)) continue;
                    bool link = reverse ? CanJump(b, a) : CanJump(a, b);
                    bool ride = a.group != 0 && a.group == b.group;
                    if (link || ride)
                    {
                        seen.Add(b);
                        queue.Enqueue(b);
                    }
                }
            }
            return seen;
        }

        private static Segment SegmentUnder(List<Segment> segs, Vector2 p, float maxHeight)
        {
            return segs.Where(s => p.x >= s.x0 - 0.4f && p.x <= s.x1 + 0.4f && p.y >= s.top - 0.1f && p.y - s.top <= maxHeight)
                .OrderByDescending(s => s.top).FirstOrDefault();
        }

        [Test]
        public void PortalAndEveryStarAreReachableFromTheStart()
        {
            var segs = BuildSegments();
            var start = SegmentUnder(segs, LevelLayout.PlayerSpawn + Vector2.up * 0.1f, 1f);
            Assert.IsNotNull(start, "No ground under spawn");
            var reach = Reachable(segs, start, false);

            var portalSeg = SegmentUnder(segs, LevelLayout.PortalPos + Vector2.up * 0.1f, 1f);
            Assert.IsNotNull(portalSeg, "No ground under the portal");
            Assert.IsTrue(reach.Contains(portalSeg), "Portal not reachable");

            foreach (var s in LevelLayout.Stars())
            {
                var under = SegmentUnder(segs, s.pos, 3.0f);
                Assert.IsNotNull(under, s.id + " has no platform within jump height below it");
                Assert.IsTrue(reach.Contains(under), s.id + " is not reachable (" + under + ")");
            }
        }

        [Test]
        public void PlayerCanAlwaysReturnToEarlierAreas()
        {
            // Backtracking: from any reachable segment the start must be reachable again.
            var segs = BuildSegments();
            var start = SegmentUnder(segs, LevelLayout.PlayerSpawn + Vector2.up * 0.1f, 1f);
            var forward = Reachable(segs, start, false);
            var backward = Reachable(segs, start, true); // segments that can reach the start
            var trapped = forward.Where(s => !backward.Contains(s)).ToList();
            Assert.IsEmpty(trapped, "One-way areas: " + string.Join(", ", trapped));
        }

        [Test]
        public void SceneMatchesLayoutData()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_StarQuest/Scenes/StarQuestLevel.unity");
            var stars = Object.FindObjectsByType<StarCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(19, stars.Length);
            Assert.AreEqual(16, stars.Count(s => s.Type == StarType.Ordinary));
            Assert.AreEqual(3, stars.Count(s => s.Type == StarType.Golden));
            Assert.AreEqual(19, stars.Select(s => s.StarId).Distinct().Count());
            var manager = Object.FindFirstObjectByType<CollectibleManager>();
            Assert.AreEqual(19, manager.Stars.Count, "CollectibleManager must reference every star");
            Assert.AreEqual(1, Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<PortalController>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(6, Object.FindObjectsByType<Enemies.EnemyPatrol>(FindObjectsSortMode.None).Length);
            Assert.GreaterOrEqual(Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).Length, 4);
        }
    }
}
