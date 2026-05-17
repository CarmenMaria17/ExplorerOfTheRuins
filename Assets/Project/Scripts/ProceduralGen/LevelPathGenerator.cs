using UnityEngine;
using System.Collections.Generic;

namespace ExplorersOfTheRuins.ProceduralGen
{
    [RequireComponent(typeof(TerrainGenerator))]
    public class LevelPathGenerator : MonoBehaviour
    {
        [Header("Path Settings")]
        [SerializeField] private float pathDirection = 45f;
        [SerializeField] private float pathCurveVariation = 15f;

        [Header("Walking Distances")]
        [SerializeField] private float spawnToFirstSection = 240f;
        [SerializeField] private float betweenSections = 120f;
        [SerializeField] private float lastSectionToSUV = 120f;

        [Header("Prefabs (Optional)")]
        [SerializeField] private GameObject jumpSectionPrefab;
        [SerializeField] private GameObject suvPrefab;

        [Header("Terrain Parameters")]
        [SerializeField] private float pathWidth = 8f;
        [SerializeField] private float gapWidth = 20f;
        [SerializeField] private float gapLength = 800f;
        [SerializeField] private float gapDepth = 25f;

        [Header("Platform Settings")]
        [SerializeField] private int platformCount = 4;

        [Header("Wall Settings")]
        [SerializeField] private float wallHeight = 20f;
        [SerializeField] private float wallWidth = 150f;   // how wide the wall is (lateral)
        [SerializeField] private float wallThickness = 15f; // depth of the raised terrain
        [SerializeField] private int wallLedgeCount = 8;   // number of ledges to climb

        [Header("Debug & Visualization")]
        [SerializeField] private bool useGreybox = true;

        private List<PathWaypoint> waypoints = new List<PathWaypoint>();
        private Terrain terrain;
        private TerrainGenerator terrainGen;

        public void GeneratePath(Terrain generatedTerrain)
        {
            terrain = generatedTerrain;
            terrainGen = GetComponent<TerrainGenerator>();

            Random.InitState(123);

            CalculateWaypoints();
            ModifyTerrainForPath();
            SpawnSections();

            Debug.Log("[LevelPathGenerator] Done.");
        }

        private void CalculateWaypoints()
        {
            waypoints.Clear();
            Vector3 currentPos = Vector3.zero;
            float currentAngle = pathDirection;

            AddWaypoint(currentPos, WaypointType.Spawn, "Start", currentAngle);
            currentPos = MoveAlongPath(currentPos, ref currentAngle, spawnToFirstSection);
            AddWaypoint(currentPos, WaypointType.BeforeSection, "Pre-Jump 1", currentAngle);

            currentPos = MoveAlongPath(currentPos, ref currentAngle, 10f);
            AddWaypoint(currentPos, WaypointType.JumpSection, "Gap 1", currentAngle);

            currentPos = MoveAlongPath(currentPos, ref currentAngle, gapWidth + 20f);
            AddWaypoint(currentPos, WaypointType.AfterSection, "After-Jump 1", currentAngle);

            // Second jump section (~1 min walk away)
            currentPos = MoveAlongPath(currentPos, ref currentAngle, betweenSections);
            AddWaypoint(currentPos, WaypointType.BeforeSection, "Pre-Jump 2", currentAngle);

            currentPos = MoveAlongPath(currentPos, ref currentAngle, 10f);
            AddWaypoint(currentPos, WaypointType.JumpSection, "Gap 2", currentAngle);

            currentPos = MoveAlongPath(currentPos, ref currentAngle, gapWidth + 20f);
            AddWaypoint(currentPos, WaypointType.AfterSection, "After-Jump 2", currentAngle);

            // Wall climbing section (~1 min walk after second gap)
            currentPos = MoveAlongPath(currentPos, ref currentAngle, betweenSections);
            AddWaypoint(currentPos, WaypointType.WallSection, "Wall 1", currentAngle);

            // After wall — continue at plateau height
            currentPos = MoveAlongPath(currentPos, ref currentAngle, wallThickness + 20f);
            AddWaypoint(currentPos, WaypointType.AfterSection, "After-Wall 1", currentAngle);

            currentPos = MoveAlongPath(currentPos, ref currentAngle, lastSectionToSUV);
            AddWaypoint(currentPos, WaypointType.SUV, "Goal", currentAngle);
        }

        private void AddWaypoint(Vector3 pos, WaypointType type, string name, float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
            waypoints.Add(new PathWaypoint(pos, type, name, dir));
        }

        private Vector3 MoveAlongPath(Vector3 from, ref float angle, float dist)
        {
            angle += Random.Range(-pathCurveVariation, pathCurveVariation);
            float rad = angle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
            return from + dir * dist;
        }

        private void ModifyTerrainForPath()
        {
            if (terrain == null) return;
            TerrainData td = terrain.terrainData;
            int res = td.heightmapResolution;
            float[,] heights = td.GetHeights(0, 0, res, res);

            foreach (var wp in waypoints)
            {
                Vector3 local = wp.Position - terrain.transform.position;
                int cx = Mathf.Clamp(Mathf.RoundToInt((local.x / td.size.x) * (res - 1)), 0, res - 1);
                int cz = Mathf.Clamp(Mathf.RoundToInt((local.z / td.size.z) * (res - 1)), 0, res - 1);

                if (wp.Type == WaypointType.JumpSection)
                    CarveGap(heights, res, cx, cz, td, wp.PathDirection);
                else if (wp.Type == WaypointType.WallSection)
                    RaiseWall(heights, res, cx, cz, td, wp.PathDirection);
                else
                    FlattenArea(heights, res, cx, cz, td, pathWidth);
            }
            td.SetHeights(0, 0, heights);
        }

        private float GetTerrainHeight(Vector3 worldPos)
        {
            if (terrain == null) return 0f;
            return terrain.SampleHeight(worldPos) + terrain.transform.position.y;
        }

        private void SpawnSections()
        {
            foreach (var wp in waypoints)
            {
                if (wp.Type == WaypointType.JumpSection)
                {
                    if (useGreybox) SpawnGreyboxJumpSection(wp);
                }
                else if (wp.Type == WaypointType.WallSection)
                {
                    if (useGreybox) SpawnGreyboxWallPlatforms(wp);
                }
                else if (wp.Type == WaypointType.SUV)
                {
                    if (useGreybox) SpawnGreyboxSUV(wp);
                }
            }
        }

        private void FlattenArea(float[,] heights, int res, int cx, int cz, TerrainData td, float radius)
        {
            int r = Mathf.RoundToInt((radius / td.size.x) * (res - 1));
            float targetH = heights[cz, cx];
            for (int z = -r; z <= r; z++) {
                for (int x = -r; x <= r; x++) {
                    int px = cx + x; int pz = cz + z;
                    if (px >= 0 && px < res && pz >= 0 && pz < res) heights[pz, px] = targetH;
                }
            }
        }

        private void CarveGap(float[,] heights, int res, int cx, int cz, TerrainData td, Vector3 pathDir)
        {
            float depthNorm = gapDepth / td.size.y;
            Vector3 forward = pathDir.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            float halfWidthMap = (gapWidth * 0.5f / td.size.x) * (res - 1);
            float halfLengthMap = (gapLength * 0.5f / td.size.z) * (res - 1);

            Vector2 fwd2D = new Vector2(forward.x, forward.z).normalized;
            Vector2 rgt2D = new Vector2(right.x, right.z).normalized;

            int scanR = Mathf.RoundToInt((gapLength * 0.6f) / td.size.x * res);
            scanR = Mathf.Clamp(scanR, 50, res);

            for (int z = -scanR; z <= scanR; z++) {
                for (int x = -scanR; x <= scanR; x++) {
                    int px = cx + x; int pz = cz + z;
                    if (px < 0 || px >= res || pz < 0 || pz >= res) continue;

                    Vector2 offset = new Vector2(x, z);
                    float distAlongPath = Mathf.Abs(Vector2.Dot(offset, fwd2D));
                    float distAcrossPath = Mathf.Abs(Vector2.Dot(offset, rgt2D));

                    if (distAlongPath <= halfWidthMap && distAcrossPath <= halfLengthMap) {
                        float edgeSmoothing = 1.0f;
                        float smoothZone = halfWidthMap * 0.3f;
                        if (distAlongPath > halfWidthMap - smoothZone) {
                            edgeSmoothing = 1.0f - (distAlongPath - (halfWidthMap - smoothZone)) / smoothZone;
                        }

                        float lengthFade = 1.0f;
                        if (distAcrossPath > halfLengthMap * 0.9f)
                            lengthFade = 1.0f - (distAcrossPath - halfLengthMap * 0.9f) / (halfLengthMap * 0.1f);

                        float finalCarve = depthNorm * edgeSmoothing * lengthFade;
                        heights[pz, px] = Mathf.Max(0f, heights[pz, px] - finalCarve);
                    }
                }
            }
        }

        private void SpawnGreyboxJumpSection(PathWaypoint wp)
        {
            GameObject parent = new GameObject("Pillars_" + wp.Name);
            Vector3 forward = wp.PathDirection.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            // Sample both entry and exit rims
            Vector3 entryRimPos = wp.Position - forward * (gapWidth * 0.6f);
            Vector3 exitRimPos  = wp.Position + forward * (gapWidth * 0.6f);
            float entryRimY = GetTerrainHeight(entryRimPos);
            float exitRimY  = GetTerrainHeight(exitRimPos);

            float heightDiff = exitRimY - entryRimY;

            // A 5th platform is added only when height diff exceeds 3m (was 1.2m)
            float maxStepHeight = 3f;
            int count = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(heightDiff) / maxStepHeight) + 2);

            // Base platform size smaller (1.6m instead of 2.2m)
            float baseSize = 1.6f;
            // Shrink slightly as count grows, minimum 1.0m
            float platformSize = Mathf.Clamp(baseSize - (count - 4) * 0.15f, 1.0f, baseSize);

            // Fixed space between platform edges
            float spaceBetween = 2.5f;

            // Total distance occupied by platforms + spaces
            float totalDist = count * platformSize + (count - 1) * spaceBetween;

            // If platforms don't fit in the gap, reduce spacing
            float maxDist = gapWidth * 0.85f;
            if (totalDist > maxDist)
            {
                spaceBetween = (maxDist - count * platformSize) / Mathf.Max(count - 1, 1);
                totalDist = maxDist;
            }

            // Center-to-center step
            float step = platformSize + spaceBetween;
            float startFwd = -(totalDist * 0.5f) + platformSize * 0.5f;

            for (int i = 0; i < count; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "Pillar_" + (i + 1);
                p.transform.parent = parent.transform;

                float fwdOffset = startFwd + i * step;
                Vector3 pos = wp.Position + forward * fwdOffset;

                float bottomY = GetTerrainHeight(pos);

                float t = count > 1 ? (float)i / (count - 1) : 0f;
                float targetTopY = Mathf.Lerp(entryRimY, exitRimY, t) - 0.4f;

                float pHeight = targetTopY - bottomY;
                if (pHeight < 2f) pHeight = gapDepth;

                pos.y = bottomY + pHeight * 0.5f;

                p.transform.position = pos;
                p.transform.localScale = new Vector3(platformSize, pHeight, platformSize);
                // Rotate to align with path direction so platforms look square from player's perspective
                p.transform.rotation = Quaternion.LookRotation(forward);
                p.GetComponent<Renderer>().material.color = new Color(0.45f, 0.45f, 0.5f);

                Debug.Log($"[Pillar {i+1}/{count}] bottom={bottomY:F1}, top={targetTopY:F1}, height={pHeight:F1}");
            }

            Debug.Log($"[JumpSection] entryRim={entryRimY:F1}, exitRim={exitRimY:F1}, heightDiff={heightDiff:F1}, platforms={count}, size={platformSize:F2}");
        }

        private void RaiseWall(float[,] heights, int res, int cx, int cz, TerrainData td, Vector3 pathDir)
        {
            // Wall is now a GameObject, not terrain — nothing to do in heightmap
        }

        private void SpawnGreyboxWallPlatforms(PathWaypoint wp)
        {
            Vector3 forward = wp.PathDirection.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            // Sample terrain at wall base — multiple points for accuracy
            float baseY = GetTerrainHeight(wp.Position);
            float b1 = GetTerrainHeight(wp.Position + right * 5f);
            float b2 = GetTerrainHeight(wp.Position - right * 5f);
            float b3 = GetTerrainHeight(wp.Position + forward * 3f);
            float b4 = GetTerrainHeight(wp.Position - forward * 3f);
            baseY = Mathf.Min(baseY, Mathf.Min(b1, Mathf.Min(b2, Mathf.Min(b3, b4))));

            // Force wall to start well underground so it always touches terrain
            float wallBottomY = baseY - 30f;
            float totalWallHeight = wallHeight + 30f;

            // --- Spawn the wall itself as a Cube ---
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall_" + wp.Name;
            wall.transform.position = new Vector3(
                wp.Position.x,
                wallBottomY + totalWallHeight * 0.5f,
                wp.Position.z);
            wall.transform.localScale = new Vector3(wallWidth, totalWallHeight, wallThickness);
            wall.transform.rotation = Quaternion.LookRotation(forward);
            wall.GetComponent<Renderer>().material.color = new Color(0.35f, 0.33f, 0.3f);

            float wallTopY = baseY + wallHeight;

            GameObject parent = new GameObject("WallPlatforms_" + wp.Name);

            // --- FRONT FACE: zigzag platforms climbing UP ---
            float verticalStep = (wallHeight - 1f) / (wallLedgeCount - 1);
            float lateralOffset = 2.0f;
            float ledgeW = 2.0f;
            float ledgeH = 0.4f;
            float ledgeD = 1.2f;
            float wallFaceZ = wallThickness * 0.5f + 0.1f; // just in front of wall face

            for (int i = 0; i < wallLedgeCount; i++)
            {
                float heightY = baseY + i * verticalStep;
                float side = (i % 2 == 0) ? -lateralOffset : lateralOffset;

                // Place on FRONT face of wall (player approaches from this side)
                Vector3 pos = wp.Position
                    + right * side
                    + Vector3.up * heightY
                    - forward * wallFaceZ;
                pos.y = heightY + ledgeH * 0.5f;

                GameObject ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ledge.name = $"Ledge_Up_{i + 1}";
                ledge.transform.parent = parent.transform;
                ledge.transform.position = pos;
                ledge.transform.localScale = new Vector3(ledgeW, ledgeH, ledgeD);
                ledge.transform.rotation = Quaternion.LookRotation(forward);
                ledge.GetComponent<Renderer>().material.color = new Color(0.4f, 0.38f, 0.45f);
            }

            // --- BACK FACE: pillar platforms descending DOWN to terrain ---
            // Sample terrain height on the other side of the wall
            Vector3 backTerrainPos = wp.Position + forward * (wallThickness + 15f);
            float backTerrainY = GetTerrainHeight(backTerrainPos);

            int descentCount = Mathf.Max(4,
                Mathf.CeilToInt(Mathf.Abs(wallTopY - backTerrainY) / 3f) + 2);

            float descentSize = Mathf.Clamp(1.6f - (descentCount - 4) * 0.15f, 1.0f, 1.6f);
            float spaceBetween = 2.5f;
            float totalDescentDist = descentCount * descentSize + (descentCount - 1) * spaceBetween;
            float maxDescentDist = wallThickness * 2f + 20f; // spread behind wall
            if (totalDescentDist > maxDescentDist)
            {
                spaceBetween = (maxDescentDist - descentCount * descentSize) / Mathf.Max(descentCount - 1, 1);
                totalDescentDist = maxDescentDist;
            }

            float descentStep = descentSize + spaceBetween;
            float descentStart = wallThickness * 0.5f + 2f; // start just behind wall

            for (int i = 0; i < descentCount; i++)
            {
                float fwdOffset = descentStart + i * descentStep;
                Vector3 pos = wp.Position + forward * fwdOffset;

                float bottomY = GetTerrainHeight(pos);

                // Interpolate top from wall top down to back terrain
                float t = (float)i / Mathf.Max(descentCount - 1, 1);
                float targetTopY = Mathf.Lerp(wallTopY, backTerrainY, t) - 0.4f;

                float pillarH = targetTopY - bottomY;
                if (pillarH < 2f) pillarH = 3f;

                pos.y = bottomY + pillarH * 0.5f;

                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"Descent_{i + 1}";
                pillar.transform.parent = parent.transform;
                pillar.transform.position = pos;
                pillar.transform.localScale = new Vector3(descentSize, pillarH, descentSize);
                pillar.transform.rotation = Quaternion.LookRotation(forward);
                pillar.GetComponent<Renderer>().material.color = new Color(0.45f, 0.43f, 0.4f);
            }

            Debug.Log($"[WallSection] Wall spawned. Base={baseY:F1}, Top={wallTopY:F1}, BackTerrain={backTerrainY:F1}, DescentPillars={descentCount}");
        }

        private void SpawnGreyboxSUV(PathWaypoint wp)
        {
            GameObject suv = GameObject.CreatePrimitive(PrimitiveType.Cube);
            suv.name = "SUV_Placeholder";
            Vector3 pos = wp.Position;
            pos.y = GetTerrainHeight(wp.Position) + 1f;
            suv.transform.position = pos;
            suv.transform.localScale = new Vector3(2.2f, 1.6f, 4.5f);
            suv.GetComponent<Renderer>().material.color = new Color(0.1f, 0.4f, 0.1f);
        }
    }

    public enum WaypointType { Spawn, BeforeSection, AfterSection, JumpSection, WallSection, SUV }

    [System.Serializable]
    public class PathWaypoint
    {
        public Vector3 Position;
        public WaypointType Type;
        public string Name;
        public Vector3 PathDirection;
        public PathWaypoint(Vector3 p, WaypointType t, string n, Vector3 d)
        {
            Position = p; Type = t; Name = n; PathDirection = d;
        }
    }
}
