using UnityEngine;

namespace ExplorersOfTheRuins.ProceduralGen
{
    /// <summary>
    /// Generates a procedural rocky/arid terrain using multi-octave Perlin noise.
    /// Attach to an empty GameObject in the scene.
    /// 
    /// SETUP:
    /// 1. Create empty GameObject named "TerrainGenerator"
    /// 2. Attach this script
    /// 3. Assign a Terrain material (URP/Lit or URP/Terrain/Lit) 
    /// 4. Hit Play — terrain generates automatically
    /// 
    /// The terrain uses the world seed from GameManager for reproducible results.
    /// </summary>
    public class TerrainGenerator : MonoBehaviour
    {
        [Header("Terrain Size")]
        [Tooltip("Width and length of the terrain in units (meters).")]
        [SerializeField] private int terrainSize = 1000;
        
        [Tooltip("Maximum height of the terrain.")]
        [SerializeField] private int terrainHeight = 120;
        
        [Tooltip("Resolution of the heightmap. Higher = more detail but slower. Must be power of 2 + 1.")]
        [SerializeField] private int heightmapResolution = 513;

        [Header("Noise Settings")]
        [Tooltip("Number of noise layers. More octaves = more detail.")]
        [SerializeField] private int octaves = 5;
        
        [Tooltip("Base scale of the noise. Lower = bigger hills.")]
        [SerializeField] private float baseScale = 200f;
        
        [Tooltip("How much each octave decreases in amplitude (0-1).")]
        [SerializeField] private float persistence = 0.45f;
        
        [Tooltip("How much each octave increases in frequency.")]
        [SerializeField] private float lacunarity = 2.2f;

        [Header("Terrain Shape")]
        [Tooltip("Minimum terrain height (0-1). Raises the entire terrain.")]
        [SerializeField] private float minHeight = 0.05f;
        
        [Tooltip("Power curve applied to heightmap. >1 = flatter valleys, sharper peaks.")]
        [SerializeField] private float heightCurve = 1.8f;

        [Header("Flat Zones (for ruins and roads)")]
        [Tooltip("Radius around the player spawn that is flattened.")]
        [SerializeField] private float spawnFlatRadius = 50f;
        
        [Tooltip("How strongly flat zones blend with terrain (0 = fully flat, 1 = no effect).")]
        [SerializeField] private float flattenStrength = 0.15f;

        [Header("Seed")]
        [Tooltip("Override seed. -1 = use GameManager seed.")]
        [SerializeField] private int seedOverride = -1;

        [Header("References")]
        [Tooltip("Optional: assign a terrain material. If empty, uses default.")]
        [SerializeField] private Material terrainMaterial;

        // Generated terrain reference
        private Terrain terrain;
        private TerrainData terrainData;
        private int seed;

        private void Start()
        {
            // Get seed from GameManager or use override
            if (seedOverride >= 0)
            {
                seed = seedOverride;
            }
            else if (Core.GameManager.Instance != null)
            {
                seed = Core.GameManager.Instance.WorldSeed;
            }
            else
            {
                seed = Random.Range(0, int.MaxValue);
            }

            Debug.Log($"[TerrainGenerator] Generating terrain with seed: {seed}");
            GenerateTerrain();
        }

        /// <summary>
        /// Main generation method. Creates Unity Terrain and applies heightmap.
        /// </summary>
        private void GenerateTerrain()
        {
            // Create TerrainData
            terrainData = new TerrainData();
            terrainData.heightmapResolution = heightmapResolution;
            terrainData.size = new Vector3(terrainSize, terrainHeight, terrainSize);

            // Generate and apply heightmap
            float[,] heights = GenerateHeightmap();
            terrainData.SetHeights(0, 0, heights);

            // Create Terrain GameObject
            GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
            terrainObject.name = "ProceduralTerrain";
            terrainObject.transform.position = new Vector3(-terrainSize / 2f, 0, -terrainSize / 2f);

            terrain = terrainObject.GetComponent<Terrain>();

            // Apply material if assigned
            if (terrainMaterial != null)
            {
                terrain.materialTemplate = terrainMaterial;
            }

            // Basic terrain settings
            terrain.drawInstanced = true;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            Debug.Log($"[TerrainGenerator] Terrain generated: {terrainSize}x{terrainSize}m, seed={seed}");

            // Auto-paint terrain if TerrainPainter is attached
            var painter = GetComponent<TerrainPainter>();
            if (painter != null)
            {
                painter.PaintTerrain(terrain);
            }

            // Generate level path (waypoints, platforms, terrain modifications)
            var pathGen = GetComponent<LevelPathGenerator>();
            if (pathGen != null)
            {
                pathGen.GeneratePath(terrain);

                // Re-paint terrain after path modifications
                if (painter != null)
                {
                    painter.PaintTerrain(terrain);
                }
            }
        }

        /// <summary>
        /// Generates the heightmap array using multi-octave Perlin noise.
        /// </summary>
        private float[,] GenerateHeightmap()
        {
            float[,] heights = new float[heightmapResolution, heightmapResolution];

            // Seed-based offset so each seed produces different terrain
            System.Random prng = new System.Random(seed);
            Vector2 seedOffset = new Vector2(prng.Next(-10000, 10000), prng.Next(-10000, 10000));

            // Center of the map in heightmap coordinates
            float centerX = heightmapResolution / 2f;
            float centerY = heightmapResolution / 2f;

            // Precompute flat zone radius in heightmap space
            float flatRadiusInMap = (spawnFlatRadius / terrainSize) * heightmapResolution;

            float maxNoiseValue = 0f;

            // First pass: generate raw noise
            for (int y = 0; y < heightmapResolution; y++)
            {
                for (int x = 0; x < heightmapResolution; x++)
                {
                    float amplitude = 1f;
                    float frequency = 1f;
                    float noiseValue = 0f;

                    // Multi-octave Perlin noise
                    for (int i = 0; i < octaves; i++)
                    {
                        float sampleX = (x / (float)heightmapResolution * terrainSize / baseScale) * frequency + seedOffset.x;
                        float sampleY = (y / (float)heightmapResolution * terrainSize / baseScale) * frequency + seedOffset.y;

                        float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2f - 1f;
                        noiseValue += perlinValue * amplitude;

                        amplitude *= persistence;
                        frequency *= lacunarity;
                    }

                    heights[y, x] = noiseValue;

                    if (noiseValue > maxNoiseValue)
                        maxNoiseValue = noiseValue;
                }
            }

            // Second pass: normalize, apply curve, and flatten spawn zone
            for (int y = 0; y < heightmapResolution; y++)
            {
                for (int x = 0; x < heightmapResolution; x++)
                {
                    // Normalize to 0-1
                    float h = Mathf.InverseLerp(-maxNoiseValue, maxNoiseValue, heights[y, x]);

                    // Apply height curve — makes valleys flatter, peaks sharper (rocky look)
                    h = Mathf.Pow(h, heightCurve);

                    // Apply minimum height
                    h = Mathf.Lerp(minHeight, 1f, h);

                    // Flatten around spawn point (center of map)
                    float distFromCenter = Vector2.Distance(new Vector2(x, y), new Vector2(centerX, centerY));
                    if (distFromCenter < flatRadiusInMap)
                    {
                        float flatBlend = distFromCenter / flatRadiusInMap;
                        flatBlend = Mathf.SmoothStep(0f, 1f, flatBlend); // Smooth transition
                        h = Mathf.Lerp(flattenStrength, h, flatBlend);
                    }

                    // Edge falloff — terrain drops at borders to avoid visible edges
                    float edgeX = Mathf.Min(x, heightmapResolution - 1 - x) / (float)(heightmapResolution * 0.1f);
                    float edgeY = Mathf.Min(y, heightmapResolution - 1 - y) / (float)(heightmapResolution * 0.1f);
                    float edgeFalloff = Mathf.Clamp01(Mathf.Min(edgeX, edgeY));
                    h *= edgeFalloff;

                    heights[y, x] = h;
                }
            }

            return heights;
        }

        /// <summary>
        /// Returns the world-space spawn position (center of flat zone, on terrain surface).
        /// Call this after terrain generation to know where to place the player.
        /// </summary>
        public Vector3 GetSpawnPosition()
        {
            if (terrain == null) return Vector3.up * 10f;

            Vector3 worldCenter = new Vector3(0, 0, 0);
            float terrainY = terrain.SampleHeight(worldCenter) + terrain.transform.position.y;
            return new Vector3(0, terrainY + 1f, 0);
        }

        /// <summary>
        /// Finds a suitable flat position for placing a ruin or point of interest.
        /// </summary>
        /// <param name="minDistFromCenter">Minimum distance from spawn</param>
        /// <param name="maxDistFromCenter">Maximum distance from spawn</param>
        /// <param name="maxSlope">Maximum acceptable slope (0-90 degrees)</param>
        /// <returns>World position, or Vector3.zero if no suitable spot found</returns>
        public Vector3 FindFlatPosition(float minDistFromCenter, float maxDistFromCenter, float maxSlope = 15f)
        {
            if (terrain == null) return Vector3.zero;

            System.Random prng = new System.Random(seed + 42); // Deterministic but different from terrain

            for (int attempt = 0; attempt < 100; attempt++)
            {
                // Random angle and distance
                float angle = (float)(prng.NextDouble() * 360f);
                float distance = Mathf.Lerp(minDistFromCenter, maxDistFromCenter, (float)prng.NextDouble());

                float x = Mathf.Cos(angle * Mathf.Deg2Rad) * distance;
                float z = Mathf.Sin(angle * Mathf.Deg2Rad) * distance;

                Vector3 worldPos = new Vector3(x, 0, z);
                float terrainY = terrain.SampleHeight(worldPos) + terrain.transform.position.y;
                worldPos.y = terrainY;

                // Check slope at this position
                Vector3 terrainNormal = terrainData.GetInterpolatedNormal(
                    (worldPos.x - terrain.transform.position.x) / terrainData.size.x,
                    (worldPos.z - terrain.transform.position.z) / terrainData.size.z
                );
                float slope = Vector3.Angle(terrainNormal, Vector3.up);

                if (slope <= maxSlope)
                {
                    return worldPos;
                }
            }

            Debug.LogWarning("[TerrainGenerator] Could not find a flat position after 100 attempts.");
            return Vector3.zero;
        }
    }
}
