using UnityEngine;

namespace ExplorersOfTheRuins.ProceduralGen
{
    /// <summary>
    /// Automatically paints terrain layers based on slope and height.
    /// Runs after TerrainGenerator creates the terrain.
    /// 
    /// SETUP:
    /// 1. Attach to the same GameObject as TerrainGenerator
    /// 2. Import "Terrain Sample Asset Pack" from Unity Asset Store
    /// 3. Create TerrainLayers and assign them in Inspector:
    ///    - Layer 0: Flat ground (dirt/sand)
    ///    - Layer 1: Steep slopes (rock)
    ///    - Layer 2: Optional accent (gravel, dry grass, etc.)
    /// 
    /// HOW TO CREATE A TERRAIN LAYER:
    ///    Right-click in Project → Create → Terrain Layer
    ///    Assign the diffuse texture (and normal map if available)
    ///    Set tiling size (try 10-20 for natural look)
    /// </summary>
    [RequireComponent(typeof(TerrainGenerator))]
    public class TerrainPainter : MonoBehaviour
    {
        [Header("Terrain Layers (assign in Inspector)")]
        [Tooltip("Layer 0: Flat ground texture (dirt, sand, earth).")]
        [SerializeField] private TerrainLayer flatLayer;

        [Tooltip("Layer 1: Steep slope texture (rock, cliff face).")]
        [SerializeField] private TerrainLayer slopeLayer;

        [Tooltip("Layer 2: Optional accent texture (gravel, dry grass). Can be left empty.")]
        [SerializeField] private TerrainLayer accentLayer;

        [Header("Slope Thresholds (in degrees)")]
        [Tooltip("Below this angle = fully flat texture.")]
        [SerializeField] private float flatAngle = 15f;

        [Tooltip("Above this angle = fully slope texture.")]
        [SerializeField] private float steepAngle = 40f;

        [Header("Accent Layer Settings")]
        [Tooltip("Enable the accent layer (layer 2).")]
        [SerializeField] private bool useAccentLayer = false;

        [Tooltip("Height range where accent layer appears (normalized 0-1).")]
        [SerializeField] private float accentMinHeight = 0.1f;
        [SerializeField] private float accentMaxHeight = 0.4f;

        [Tooltip("Maximum strength of accent layer (0-1).")]
        [SerializeField] private float accentStrength = 0.4f;

        [Header("Noise Variation")]
        [Tooltip("Adds natural-looking variation to texture blending.")]
        [SerializeField] private bool useNoiseVariation = true;

        [Tooltip("Scale of the noise pattern. Smaller = more fine-grained variation.")]
        [SerializeField] private float noiseScale = 0.05f;

        [Tooltip("How much noise affects the blending (0-1).")]
        [SerializeField] private float noiseStrength = 0.15f;

        /// <summary>
        /// Call this after terrain has been generated.
        /// TerrainGenerator calls this automatically.
        /// </summary>
        public void PaintTerrain(Terrain terrain)
        {
            if (terrain == null)
            {
                Debug.LogError("[TerrainPainter] No terrain provided!");
                return;
            }

            if (flatLayer == null || slopeLayer == null)
            {
                Debug.LogWarning("[TerrainPainter] Terrain layers not assigned! Assign them in Inspector.");
                return;
            }

            TerrainData terrainData = terrain.terrainData;

            // Build layer array
            TerrainLayer[] layers;
            int layerCount;

            if (useAccentLayer && accentLayer != null)
            {
                layers = new TerrainLayer[] { flatLayer, slopeLayer, accentLayer };
                layerCount = 3;
            }
            else
            {
                layers = new TerrainLayer[] { flatLayer, slopeLayer };
                layerCount = 2;
            }

            terrainData.terrainLayers = layers;

            // Get alphamap dimensions
            int alphamapWidth = terrainData.alphamapWidth;
            int alphamapHeight = terrainData.alphamapHeight;
            float[,,] splatmapData = new float[alphamapWidth, alphamapHeight, layerCount];

            // Paint each point based on slope
            for (int y = 0; y < alphamapHeight; y++)
            {
                for (int x = 0; x < alphamapWidth; x++)
                {
                    // Get normalized position
                    float normX = (float)x / alphamapWidth;
                    float normY = (float)y / alphamapHeight;

                    // Get slope angle at this point
                    float slopeAngle = terrainData.GetSteepness(normX, normY);

                    // Get height at this point (normalized 0-1)
                    float height = terrainData.GetInterpolatedHeight(normY, normX) / terrainData.size.y;

                    // Calculate blend between flat and slope
                    float slopeBlend = Mathf.InverseLerp(flatAngle, steepAngle, slopeAngle);

                    // Add noise variation for natural look
                    if (useNoiseVariation)
                    {
                        float noise = Mathf.PerlinNoise(x * noiseScale, y * noiseScale);
                        noise = (noise - 0.5f) * 2f * noiseStrength;
                        slopeBlend = Mathf.Clamp01(slopeBlend + noise);
                    }

                    // Set layer weights
                    float flatWeight = 1f - slopeBlend;
                    float slopeWeight = slopeBlend;
                    float accentWeight = 0f;

                    // Apply accent layer based on height range
                    if (useAccentLayer && accentLayer != null)
                    {
                        if (height >= accentMinHeight && height <= accentMaxHeight && slopeAngle < steepAngle)
                        {
                            float heightBlend = 1f - Mathf.Abs(height - (accentMinHeight + accentMaxHeight) / 2f)
                                / ((accentMaxHeight - accentMinHeight) / 2f);
                            accentWeight = heightBlend * accentStrength;

                            // Reduce other weights proportionally
                            float remaining = 1f - accentWeight;
                            flatWeight *= remaining;
                            slopeWeight *= remaining;
                        }
                    }

                    // Assign weights (must sum to 1)
                    splatmapData[y, x, 0] = flatWeight;
                    splatmapData[y, x, 1] = slopeWeight;

                    if (layerCount > 2)
                    {
                        splatmapData[y, x, 2] = accentWeight;
                    }
                }
            }

            // Apply the splatmap
            terrainData.SetAlphamaps(0, 0, splatmapData);
            Debug.Log($"[TerrainPainter] Terrain painted with {layerCount} layers.");
        }
    }
}
