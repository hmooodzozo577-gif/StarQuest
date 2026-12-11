using System.Collections;
using NUnit.Framework;
using StarQuest.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace StarQuest.Tests
{
    /// <summary>The generated terrain must produce collision geometry at runtime.</summary>
    public class TerrainCollisionTests
    {
        [UnityTest]
        public IEnumerator TerrainHasCollisionGeometryUnderTheSpawn()
        {
            RunState.PrepareFreshRun();
            SceneManager.LoadScene(SceneNames.Level);
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var tilemap = Object.FindFirstObjectByType<Tilemap>();
            var tc = tilemap.GetComponent<TilemapCollider2D>();
            var comp = tilemap.GetComponent<CompositeCollider2D>();
            Assert.Greater(tilemap.GetUsedTilesCount(), 0, "Tilemap is empty");
            Assert.Greater(comp.shapeCount + tc.shapeCount, 0, "Terrain has no physics shapes");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(0f, -0.5f)), "No ground collider under the spawn point");
            Assert.IsNull(Physics2D.OverlapPoint(new Vector2(25f, -0.5f)), "The first pit must be open");
        }
    }
}
