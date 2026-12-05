using System.Collections.Generic;
using UnityEngine;

namespace ZenlessRunner
{
    /// <summary>
    /// Object-pooled 3-lane infinite track generator with flanking urban silhouettes and guaranteed-passable waves.
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private TripoAssetCatalog assetCatalog;

        [Header("Materials (Assigned by Builder)")]
        [SerializeField] private Material roadDeckMaterial;
        [SerializeField] private Material laneNeonCyanMaterial;
        [SerializeField] private Material edgeNeonYellowMaterial;
        [SerializeField] private Material buildingDarkMaterial;
        [SerializeField] private Material buildingNeonPinkMaterial;
        [SerializeField] private Material obstacleLowMaterial;
        [SerializeField] private Material obstacleHighMaterial;
        [SerializeField] private Material obstacleFullMaterial;
        [SerializeField] private Material parrySentinelMaterial;
        [SerializeField] private Material collectibleMaterial;

        [Header("Track Layout")]
        [SerializeField] private float laneWidth = 3.0f;
        [SerializeField] private float segmentLength = 24f;
        [SerializeField] private int activeSegmentCount = 8;
        [SerializeField] private float recycleBehindDistance = 26f;

        public float LaneWidth => laneWidth;
        public IReadOnlyList<ObstacleBehavior> ActiveParryTargets => activeParryTargets;

        private readonly List<SegmentSlot> segments = new List<SegmentSlot>();
        private readonly List<ObstacleBehavior> activeParryTargets = new List<ObstacleBehavior>();
        private float nextSpawnZ;
        private int totalSegmentsSpawned;
        private int rowsSinceLastParry;

        private class SegmentSlot
        {
            public GameObject root;
            public float zStart;
            public readonly List<ObstacleBehavior> obstacles = new List<ObstacleBehavior>();
        }

        /// <summary>
        /// Editor helper to wire serialized materials and player transform cleanly.
        /// </summary>
        public void ConfigureReferences(
            Transform player,
            TripoAssetCatalog catalog,
            Material roadDeck,
            Material laneNeonCyan,
            Material edgeNeonYellow,
            Material buildingDark,
            Material buildingNeonPink,
            Material obsLow,
            Material obsHigh,
            Material obsFull,
            Material parrySentinel,
            Material collectible)
        {
            playerTransform = player;
            assetCatalog = catalog;
            roadDeckMaterial = roadDeck;
            laneNeonCyanMaterial = laneNeonCyan;
            edgeNeonYellowMaterial = edgeNeonYellow;
            buildingDarkMaterial = buildingDark;
            buildingNeonPinkMaterial = buildingNeonPink;
            obstacleLowMaterial = obsLow;
            obstacleHighMaterial = obsHigh;
            obstacleFullMaterial = obsFull;
            parrySentinelMaterial = parrySentinel;
            collectibleMaterial = collectible;
        }

        private void Start()
        {
            if (playerTransform == null)
            {
                var found = FindAnyObjectByType<PlayerRunnerController>();
                if (found != null)
                {
                    playerTransform = found.transform;
                }
            }

            BuildInitialPool();
        }

        private void Update()
        {
            if (playerTransform == null || segments.Count == 0)
            {
                return;
            }

            float playerZ = playerTransform.position.z;
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                if (seg.zStart + segmentLength < playerZ - recycleBehindDistance)
                {
                    RecycleSegment(seg);
                }
            }
        }

        private void BuildInitialPool()
        {
            nextSpawnZ = -segmentLength * 0.5f;
            totalSegmentsSpawned = 0;
            rowsSinceLastParry = 0;

            for (int i = 0; i < activeSegmentCount; i++)
            {
                var slot = CreateSegmentSlot(i);
                PlaceAndPopulateSegment(slot);
                segments.Add(slot);
            }
        }

        private SegmentSlot CreateSegmentSlot(int index)
        {
            var slot = new SegmentSlot
            {
                root = new GameObject($"TrackSegment_{index:00}")
            };
            slot.root.transform.SetParent(transform, false);

            // Road deck (11m wide, 24m long, top surface at Y = 0)
            var deck = CreateBoxPrimitive("RoadDeck", slot.root.transform, new Vector3(0f, -0.25f, segmentLength * 0.5f), new Vector3(11f, 0.5f, segmentLength), roadDeckMaterial, false);
            deck.layer = LayerMask.NameToLayer("Default");

            // Lane dividers at X = -1.5 and +1.5
            CreateBoxPrimitive("LaneLine_L", slot.root.transform, new Vector3(-laneWidth * 0.5f, 0.015f, segmentLength * 0.5f), new Vector3(0.08f, 0.03f, segmentLength), laneNeonCyanMaterial, false);
            CreateBoxPrimitive("LaneLine_R", slot.root.transform, new Vector3(laneWidth * 0.5f, 0.015f, segmentLength * 0.5f), new Vector3(0.08f, 0.03f, segmentLength), laneNeonCyanMaterial, false);

            // Outer neon curb rails
            CreateBoxPrimitive("CurbRail_L", slot.root.transform, new Vector3(-5.25f, 0.12f, segmentLength * 0.5f), new Vector3(0.28f, 0.24f, segmentLength), edgeNeonYellowMaterial, false);
            CreateBoxPrimitive("CurbRail_R", slot.root.transform, new Vector3(5.25f, 0.12f, segmentLength * 0.5f), new Vector3(0.28f, 0.24f, segmentLength), edgeNeonYellowMaterial, false);

            // Flanking urban silhouettes for high-speed tunnel sensation (Stage 3 replaces with Tripo storefronts)
            BuildFlankingBuildings(slot.root.transform, index);

            // Pre-allocate 6 obstacle slots (2 rows x 3 lanes) per segment
            for (int row = 0; row < 2; row++)
            {
                float localZ = row == 0 ? 6f : 18f;
                for (int lane = -1; lane <= 1; lane++)
                {
                    var obs = CreatePooledObstacleSlot(slot.root.transform, row, lane, localZ);
                    slot.obstacles.Add(obs);
                }
            }

            return slot;
        }

        private void BuildFlankingBuildings(Transform parent, int seed)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int block = 0; block < 2; block++)
                {
                    float zCenter = 6f + block * 12f;
                    float height = 7.5f + ((seed * 3 + block + (side > 0 ? 2 : 0)) % 4) * 2.8f;
                    float xCenter = side * (8.6f + (block % 2) * 0.9f);
                    float width = 4.2f;
                    float depth = 10.6f;

                    GameObject buildingPrefab = null;
                    if (assetCatalog != null)
                    {
                        buildingPrefab = ((seed + block + (side > 0 ? 1 : 0)) % 2 == 0)
                            ? assetCatalog.buildingVideoStore
                            : assetCatalog.buildingContainerShop;
                        if (buildingPrefab == null)
                        {
                            buildingPrefab = assetCatalog.buildingVideoStore != null
                                ? assetCatalog.buildingVideoStore
                                : assetCatalog.buildingContainerShop;
                        }
                    }

                    if (buildingPrefab != null)
                    {
                        var anchor = new GameObject($"BuildingAnchor_{(side < 0 ? "L" : "R")}_{block}");
                        anchor.transform.SetParent(parent, false);
                        anchor.transform.localPosition = new Vector3(xCenter, -0.5f, zCenter);
                        float yaw = side < 0 ? 90f : -90f;
                        TripoAssetCatalog.TryInstantiateNormalized(buildingPrefab, anchor.transform, new Vector3(width, height, depth), yaw);
                    }
                    else
                    {
                        CreateBoxPrimitive(
                            $"Building_{(side < 0 ? "L" : "R")}_{block}",
                            parent,
                            new Vector3(xCenter, height * 0.5f - 0.5f, zCenter),
                            new Vector3(width, height, depth),
                            buildingDarkMaterial,
                            false);

                        // Horizontal neon storefront/sign strip facing the track
                        Material stripMat = ((seed + block + (side > 0 ? 1 : 0)) % 2 == 0)
                            ? buildingNeonPinkMaterial
                            : laneNeonCyanMaterial;

                        CreateBoxPrimitive(
                            $"BuildingNeon_{(side < 0 ? "L" : "R")}_{block}",
                            parent,
                            new Vector3(xCenter - side * (width * 0.5f + 0.05f), 3.1f + (block % 2) * 1.4f, zCenter),
                            new Vector3(0.12f, 0.45f, 7.6f),
                            stripMat,
                            false);
                    }
                }

                if (assetCatalog != null && assetCatalog.propStreetLamp != null)
                {
                    var lampAnchor = new GameObject($"StreetLamp_{(side < 0 ? "L" : "R")}");
                    lampAnchor.transform.SetParent(parent, false);
                    lampAnchor.transform.localPosition = new Vector3(side * 5.85f, 0f, 12f);
                    TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.propStreetLamp, lampAnchor.transform, new Vector3(1.1f, 4.5f, 1.1f), side < 0 ? 90f : -90f);
                }
            }
        }

        private ObstacleBehavior CreatePooledObstacleSlot(Transform parent, int row, int lane, float localZ)
        {
            var go = new GameObject($"ObstacleSlot_R{row}_L{lane}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(lane * laneWidth, 0f, localZ);

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;

            var obs = go.AddComponent<ObstacleBehavior>();
            obs.laneIndex = lane;

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(go.transform, false);
            obs.visualRoot = visualRoot.transform;

            go.SetActive(false);
            return obs;
        }

        private void PlaceAndPopulateSegment(SegmentSlot slot)
        {
            slot.zStart = nextSpawnZ;
            slot.root.transform.position = new Vector3(0f, 0f, slot.zStart);
            nextSpawnZ += segmentLength;

            // Remove old parry references from this slot before repopulating
            for (int i = 0; i < slot.obstacles.Count; i++)
            {
                activeParryTargets.Remove(slot.obstacles[i]);
            }

            bool isWarmup = totalSegmentsSpawned < 2;
            totalSegmentsSpawned++;

            for (int row = 0; row < 2; row++)
            {
                if (isWarmup)
                {
                    PopulateWarmupRow(slot, row);
                }
                else
                {
                    PopulateActionRow(slot, row);
                }
            }
        }

        private void RecycleSegment(SegmentSlot slot)
        {
            PlaceAndPopulateSegment(slot);
        }

        private void PopulateWarmupRow(SegmentSlot slot, int row)
        {
            int baseIdx = row * 3;
            for (int i = 0; i < 3; i++)
            {
                var obs = slot.obstacles[baseIdx + i];
                if (obs.laneIndex == 0)
                {
                    ConfigureObstacle(obs, ObstacleKind.Collectible);
                }
                else
                {
                    obs.gameObject.SetActive(false);
                }
            }
        }

        private void PopulateActionRow(SegmentSlot slot, int row)
        {
            int baseIdx = row * 3;
            rowsSinceLastParry++;

            // Pick one guaranteed safe lane or parry lane so all 3 lanes are never impossible
            int guaranteedOpenLane = Random.Range(-1, 2);
            bool spawnParryHere = rowsSinceLastParry >= 2;
            int parryLane = guaranteedOpenLane;

            if (spawnParryHere)
            {
                rowsSinceLastParry = 0;
            }

            for (int i = 0; i < 3; i++)
            {
                var obs = slot.obstacles[baseIdx + i];
                int lane = obs.laneIndex;

                if (spawnParryHere && lane == parryLane)
                {
                    ConfigureObstacle(obs, ObstacleKind.ParrySentinel);
                    activeParryTargets.Add(obs);
                    continue;
                }

                if (lane == guaranteedOpenLane)
                {
                    // Put collectible coins in open lane half the time
                    if (Random.value < 0.65f)
                    {
                        ConfigureObstacle(obs, ObstacleKind.Collectible);
                    }
                    else
                    {
                        obs.gameObject.SetActive(false);
                    }
                    continue;
                }

                float roll = Random.value;
                if (roll < 0.25f)
                {
                    ConfigureObstacle(obs, ObstacleKind.LowBarrier);
                }
                else if (roll < 0.48f)
                {
                    ConfigureObstacle(obs, ObstacleKind.HighGate);
                }
                else if (roll < 0.72f)
                {
                    ConfigureObstacle(obs, ObstacleKind.FullBlocker);
                }
                else if (roll < 0.86f)
                {
                    ConfigureObstacle(obs, ObstacleKind.Collectible);
                }
                else
                {
                    obs.gameObject.SetActive(false);
                }
            }
        }

        private void ConfigureObstacle(ObstacleBehavior obs, ObstacleKind kind)
        {
            obs.kind = kind;
            obs.gameObject.SetActive(true);

            // Clear old visual children inside VisualRoot
            for (int c = obs.visualRoot.childCount - 1; c >= 0; c--)
            {
                Destroy(obs.visualRoot.GetChild(c).gameObject);
            }

            obs.telegraphRenderer = null;
            obs.telegraphRing = null;

            var col = obs.GetComponent<BoxCollider>();

            switch (kind)
            {
                case ObstacleKind.LowBarrier:
                    col.center = new Vector3(0f, 0.45f, 0f);
                    col.size = new Vector3(2.2f, 0.9f, 0.75f);
                    if (assetCatalog != null && assetCatalog.obstacleLowBarrier != null)
                    {
                        TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.obstacleLowBarrier, obs.visualRoot, new Vector3(2.25f, 0.95f, 0.85f));
                    }
                    else
                    {
                        CreateBoxPrimitive("BarrierBody", obs.visualRoot, new Vector3(0f, 0.45f, 0f), new Vector3(2.25f, 0.9f, 0.7f), obstacleLowMaterial, false);
                        CreateBoxPrimitive("BarrierStripe", obs.visualRoot, new Vector3(0f, 0.78f, -0.36f), new Vector3(2.26f, 0.16f, 0.05f), edgeNeonYellowMaterial, false);
                    }
                    break;

                case ObstacleKind.HighGate:
                    col.center = new Vector3(0f, 1.85f, 0f);
                    col.size = new Vector3(2.3f, 1.4f, 0.65f);
                    if (assetCatalog != null && assetCatalog.obstacleHighGate != null)
                    {
                        TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.obstacleHighGate, obs.visualRoot, new Vector3(2.55f, 2.6f, 0.8f));
                        CreateBoxPrimitive("LaserBeam", obs.visualRoot, new Vector3(0f, 1.65f, 0f), new Vector3(2.15f, 0.35f, 0.25f), obstacleHighMaterial, false);
                    }
                    else
                    {
                        // Overhead laser bar: player slides under (standing height 1.8m hits, slide height 0.85m passes)
                        CreateBoxPrimitive("LaserBeam", obs.visualRoot, new Vector3(0f, 1.85f, 0f), new Vector3(2.45f, 1.35f, 0.55f), obstacleHighMaterial, false);
                        CreateBoxPrimitive("LeftPillar", obs.visualRoot, new Vector3(-1.18f, 1.3f, 0f), new Vector3(0.18f, 2.6f, 0.45f), buildingDarkMaterial, false);
                        CreateBoxPrimitive("RightPillar", obs.visualRoot, new Vector3(1.18f, 1.3f, 0f), new Vector3(0.18f, 2.6f, 0.45f), buildingDarkMaterial, false);
                    }
                    break;

                case ObstacleKind.FullBlocker:
                    col.center = new Vector3(0f, 1.25f, 0f);
                    col.size = new Vector3(2.2f, 2.5f, 2.6f);
                    if (assetCatalog != null && assetCatalog.obstacleFullBlocker != null)
                    {
                        TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.obstacleFullBlocker, obs.visualRoot, new Vector3(2.3f, 2.5f, 2.65f), 180f);
                    }
                    else
                    {
                        CreateBoxPrimitive("BlockerHull", obs.visualRoot, new Vector3(0f, 1.25f, 0f), new Vector3(2.25f, 2.5f, 2.65f), obstacleFullMaterial, false);
                        CreateBoxPrimitive("BlockerStrip", obs.visualRoot, new Vector3(0f, 1.5f, -1.34f), new Vector3(2.0f, 0.22f, 0.05f), buildingNeonPinkMaterial, false);
                    }
                    break;

                case ObstacleKind.ParrySentinel:
                    col.center = new Vector3(0f, 1.0f, 0f);
                    col.size = new Vector3(1.8f, 2.0f, 1.4f);
                    if (assetCatalog != null && assetCatalog.obstacleParrySentinel != null)
                    {
                        var sentinel = TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.obstacleParrySentinel, obs.visualRoot, new Vector3(1.6f, 1.9f, 1.4f), 180f);
                        obs.telegraphRenderer = sentinel != null ? sentinel.GetComponentInChildren<Renderer>() : null;
                    }
                    else
                    {
                        var body = CreateBoxPrimitive("SentinelCore", obs.visualRoot, new Vector3(0f, 1.05f, 0f), new Vector3(1.45f, 1.85f, 1.15f), parrySentinelMaterial, false);
                        obs.telegraphRenderer = body.GetComponent<Renderer>();
                    }

                    // ZZZ-style cross/diamond yellow parry flash ring in front of enemy
                    var ringHolder = new GameObject("ParryFlashRing");
                    ringHolder.transform.SetParent(obs.visualRoot, false);
                    ringHolder.transform.localPosition = new Vector3(0f, 1.35f, -0.78f);
                    CreateBoxPrimitive("CrossH", ringHolder.transform, Vector3.zero, new Vector3(1.5f, 0.16f, 0.08f), edgeNeonYellowMaterial, false);
                    CreateBoxPrimitive("CrossV", ringHolder.transform, Vector3.zero, new Vector3(0.16f, 1.5f, 0.08f), edgeNeonYellowMaterial, false);
                    obs.telegraphRing = ringHolder;
                    break;

                case ObstacleKind.Collectible:
                    col.center = new Vector3(0f, 0.9f, 0f);
                    col.size = new Vector3(1.1f, 1.3f, 1.1f);
                    if (assetCatalog != null && assetCatalog.pickupRetroTape != null)
                    {
                        var pickup = TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.pickupRetroTape, obs.visualRoot, new Vector3(0.75f, 0.75f, 0.75f));
                        if (pickup != null)
                        {
                            pickup.transform.localPosition += new Vector3(0f, 0.65f, 0f);
                        }
                    }
                    else
                    {
                        var gem = CreateBoxPrimitive("GearCoin", obs.visualRoot, new Vector3(0f, 0.95f, 0f), new Vector3(0.65f, 0.65f, 0.65f), collectibleMaterial, false);
                        gem.transform.localRotation = Quaternion.Euler(35f, 45f, 20f);
                    }
                    break;
            }

            obs.ResetObstacle();
        }

        private static GameObject CreateBoxPrimitive(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }
            }

            if (mat != null)
            {
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = mat;
                }
            }

            return go;
        }
    }
}
