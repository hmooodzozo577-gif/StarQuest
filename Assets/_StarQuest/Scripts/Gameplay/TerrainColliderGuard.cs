using UnityEngine;
using UnityEngine.Tilemaps;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Makes sure the terrain always has collision. The tilemap's shapes are merged by a
    /// CompositeCollider2D; if the composite geometry is empty when the level loads (it can be when the
    /// scene was generated in batch mode), it is regenerated, and as a last resort the tilemap falls
    /// back to individual tile colliders.
    /// </summary>
    [RequireComponent(typeof(TilemapCollider2D))]
    public class TerrainColliderGuard : MonoBehaviour
    {
        private void Awake()
        {
            var tilemapCollider = GetComponent<TilemapCollider2D>();
            var composite = GetComponent<CompositeCollider2D>();
            if (composite == null || tilemapCollider.compositeOperation == Collider2D.CompositeOperation.None) return;

            if (composite.pathCount == 0)
            {
                tilemapCollider.ProcessTilemapChanges();
                composite.GenerateGeometry();
            }

            if (composite.pathCount == 0)
            {
                Debug.LogWarning("[StarQuest] Composite terrain geometry unavailable; using per-tile colliders.");
                tilemapCollider.compositeOperation = Collider2D.CompositeOperation.None;
            }
        }
    }
}
