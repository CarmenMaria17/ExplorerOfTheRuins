using UnityEngine;

namespace ExplorersOfTheRuins.ProceduralGen
{
    /// <summary>
    /// Positions the player on the generated terrain after generation completes.
    /// Attach to the Player GameObject.
    /// 
    /// SETUP:
    /// 1. Attach to PlayerArmature (the Starter Assets player object)
    /// 2. Assign the TerrainGenerator reference in Inspector (drag the TerrainGenerator object)
    /// 
    /// This script waits one frame after Start() to ensure terrain has been generated,
    /// then moves the player to the spawn position.
    /// </summary>
    public class PlayerSpawner : MonoBehaviour
    {
        [Tooltip("Reference to the TerrainGenerator. Drag it here from the Hierarchy.")]
        [SerializeField] private TerrainGenerator terrainGenerator;

        [Tooltip("Height offset above terrain surface.")]
        [SerializeField] private float spawnHeightOffset = 2f;

        private bool hasSpawned = false;

        private void Start()
        {
            if (terrainGenerator == null)
            {
                terrainGenerator = FindFirstObjectByType<TerrainGenerator>();
            }
        }

        private void LateUpdate()
        {
            // Wait one frame for terrain to generate, then place player
            if (!hasSpawned && terrainGenerator != null)
            {
                Vector3 spawnPos = terrainGenerator.GetSpawnPosition();
                spawnPos.y += spawnHeightOffset;
                transform.position = spawnPos;
                hasSpawned = true;
                Debug.Log($"[PlayerSpawner] Player placed at: {spawnPos}");
            }
        }
    }
}
