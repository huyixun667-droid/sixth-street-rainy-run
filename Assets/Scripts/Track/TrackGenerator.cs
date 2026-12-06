using System.Collections.Generic;
using UnityEngine;

namespace ZenlessRunner
{
    /// <summary>
    /// Object-pooled 3-lane infinite Sixth Street track generator with rain-wet asphalt deck,
    /// concrete sidewalks & guardrails, 3D storefronts with warm window glow, golden autumn trees,
    /// pedestrian overpasses, and comic-outlined industrial obstacles.
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private TripoAssetCatalog assetCatalog;

        [Header("Environment Materials")]
        [SerializeField] private Material roadDeckMaterial;
        [SerializeField] private Material sidewalkMaterial;
        [SerializeField] private Material railMetalMaterial;
        [SerializeField] private Material railCapGoldMaterial;
        [SerializeField] private Material treeTrunkMaterial;
        [SerializeField] private Material treeLeavesMaterial;
        [SerializeField] private Material overpassMaterial;
        [SerializeField] private Material warmWindowGlowMaterial;
        [SerializeField] private Material buildingDarkMaterial;
        [SerializeField] private Material buildingNeonPinkMaterial;
        [SerializeField] private Material laneNeonCyanMaterial;
        [SerializeField] private Material edgeNeonYellowMaterial;

        [Header("Obstacle & Collectible Materials")]
        [SerializeField] private Material obstacleLowMaterial;
        [SerializeField] private Material obstacleHighMaterial;
        [SerializeField] private Material obstacleFullMaterial;
        [SerializeField] private Material parrySentinelMaterial;
        [SerializeField] private Material obstacleCrossDarkMaterial;
        [SerializeField] private Material collectibleMaterial;

        [Header("Track Layout")]
        [SerializeField] private float laneWidth = 3.0f;
        [SerializeField] private float segmentLength = 24f;
        [SerializeField] private int activeSegmentCount = 8;
        [SerializeField] private float recycleBehindDistance = 26f;

        public float LaneWidth => laneWidth;
        public IReadOnlyList<ObstacleBehavior> ActiveParryTargets => activeParryTargets;

        public bool HasNearMissObstacle(Vector3 playerPos, ObstacleKind requiredKind, float maxZDist = 6.5f, float laneTolerance = 1.65f)
        {
            for (int s = 0; s < segments.Count; s++)
            {
                var obsList = segments[s].obstacles;
                for (int i = 0; i < obsList.Count; i++)
                {
                    var obs = obsList[i];
                    if (obs == null || !obs.gameObject.activeInHierarchy || obs.IsConsumed || obs.IsShattered)
                    {
                        continue;
                    }
                    if (obs.kind != requiredKind)
                    {
                        continue;
                    }
                    Vector3 op = obs.transform.position;
                    float dz = op.z - playerPos.z;
                    if (dz >= -0.8f && dz <= maxZDist && Mathf.Abs(op.x - playerPos.x) <= laneTolerance)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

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

        public void ConfigureReferences(
            Transform player,
            TripoAssetCatalog catalog,
            Material roadDeck,
            Material sidewalk,
            Material railMetal,
            Material railCapGold,
            Material treeTrunk,
            Material treeLeaves,
            Material overpass,
            Material warmWindowGlow,
            Material buildingDark,
            Material buildingNeonPink,
            Material laneNeonCyan,
            Material edgeNeonYellow,
            Material obsLow,
            Material obsHigh,
            Material obsFull,
            Material parrySentinel,
            Material obsCrossDark,
            Material collectible)
        {
            playerTransform = player;
            assetCatalog = catalog;
            roadDeckMaterial = roadDeck;
            sidewalkMaterial = sidewalk;
            railMetalMaterial = railMetal;
            railCapGoldMaterial = railCapGold;
            treeTrunkMaterial = treeTrunk;
            treeLeavesMaterial = treeLeaves;
            overpassMaterial = overpass;
            warmWindowGlowMaterial = warmWindowGlow;
            buildingDarkMaterial = buildingDark;
            buildingNeonPinkMaterial = buildingNeonPink;
            laneNeonCyanMaterial = laneNeonCyan;
            edgeNeonYellowMaterial = edgeNeonYellow;
            obstacleLowMaterial = obsLow;
            obstacleHighMaterial = obsHigh;
            obstacleFullMaterial = obsFull;
            parrySentinelMaterial = parrySentinel;
            obstacleCrossDarkMaterial = obsCrossDark;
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

            // Wet asphalt road deck placed on layer 4 (Water) so RoadPlanarReflection excludes it
            var deck = CreateBoxPrimitive("RoadDeck", slot.root.transform, new Vector3(0f, -0.25f, segmentLength * 0.5f), new Vector3(10.0f, 0.5f, segmentLength), roadDeckMaterial, false);
            deck.layer = 4;

            // Concrete sidewalks & vintage metallic guardrails with gold post caps
            BuildSidewalksAndRails(slot.root.transform, index);

            // 3D storefronts, distant skyline, autumn ginkgo trees, and pedestrian overpasses
            BuildFlankingBuildings(slot.root.transform, index);
            BuildAutumnTreesAndLeaves(slot.root.transform, index);
            if (index == 1 || index % 3 == 2)
            {
                SampleStreetShops.Gantry(slot.root.transform, segmentLength * 0.5f, railMetalMaterial, warmWindowGlowMaterial);
            }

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

        private void BuildSidewalksAndRails(Transform parent, int seed)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Extend the block under shop fronts and the alleys between them.
                // The visible sidewalk ends at x=9.35; the lower platform laps beneath its edge.
                var blockGround = CreateBoxPrimitive("Block paving", parent,
                    new Vector3(side * 26.9f, -.13f, segmentLength * .5f),
                    new Vector3(37f, .39f, segmentLength), sidewalkMaterial, false);
                blockGround.layer = 4;
                // Sidewalk slab
                CreateBoxPrimitive(
                    $"Sidewalk_{(side < 0 ? "L" : "R")}",
                    parent,
                    new Vector3(side * 7.4f, -0.005f, segmentLength * 0.5f),
                    new Vector3(3.9f, 0.18f, segmentLength),
                    sidewalkMaterial,
                    false);

                // Keep the curb and gutter separate from the sidewalk paving.
                CreateBoxPrimitive("Curb", parent, new Vector3(side * 5.18f, 0.035f, segmentLength * 0.5f),
                    new Vector3(0.28f, 0.13f, segmentLength), overpassMaterial, false);
                CreateBoxPrimitive("Gutter", parent, new Vector3(side * 5.40f, 0.005f, segmentLength * 0.5f),
                    new Vector3(0.15f, 0.02f, segmentLength), railMetalMaterial, false);
                for (int joint = 1; joint < 6; joint++)
                {
                    float z = joint * segmentLength / 6f;
                    CreateBoxPrimitive("PavingJoint", parent, new Vector3(side * 7.4f, 0.088f, z),
                        new Vector3(3.84f, 0.006f, 0.026f), railMetalMaterial, false);
                }

                // Horizontal guardrail bars
                float railX = side * 5.08f;
                CreateBoxPrimitive($"RailTop_{(side < 0 ? "L" : "R")}", parent, new Vector3(railX, 0.72f, segmentLength * 0.5f), new Vector3(0.08f, 0.08f, segmentLength), railMetalMaterial, false);
                CreateBoxPrimitive($"RailMid_{(side < 0 ? "L" : "R")}", parent, new Vector3(railX, 0.42f, segmentLength * 0.5f), new Vector3(0.06f, 0.06f, segmentLength), railMetalMaterial, false);

                // Vertical posts with brass caps every 4m
                for (int p = 0; p < 6; p++)
                {
                    float z = 2f + p * 4f;
                    CreateBoxPrimitive($"RailPost_{(side < 0 ? "L" : "R")}_{p}", parent, new Vector3(railX, 0.46f, z), new Vector3(0.11f, 0.72f, 0.11f), railMetalMaterial, false);
                    CreateBoxPrimitive($"RailCap_{(side < 0 ? "L" : "R")}_{p}", parent, new Vector3(railX, 0.85f, z), new Vector3(0.13f, 0.08f, 0.13f), railCapGoldMaterial, false);
                }
            }
        }

        private Texture2D skylineWindows;

        private void BuildFlankingBuildings(Transform parent, int seed)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int block = 0; block < 2; block++)
                {
                    float zCenter = 6f + block * 12f;
                    int frontageVariant = (seed + block * 3 + (side > 0 ? 2 : 0)) % 5;
                    float height = 7.8f + frontageVariant * 1.05f;
                    float xCenter = side * 10.1f;
                    float width = 5.0f + .26f * frontageVariant;
                    float depth = 10.6f;

                    GameObject buildingPrefab = null;
                    if (assetCatalog != null)
                    {
                        int storefrontIndex = (seed * 2 + block + (side > 0 ? 1 : 0)) % 3;
                        buildingPrefab = storefrontIndex switch
                        {
                            0 => assetCatalog.buildingCafe,
                            1 => assetCatalog.buildingVideoStore,
                            _ => assetCatalog.buildingIndustrialOffice
                        };
                        if (buildingPrefab == null)
                        {
                            buildingPrefab = assetCatalog.buildingContainerShop;
                        }
                    }

                    bool firstShop = seed == 0 && block == 1;
                    if (firstShop && side < 0 && assetCatalog != null && assetCatalog.buildingCafe != null)
                        buildingPrefab = assetCatalog.buildingCafe;

                    string shopAsset = (seed, block, side) switch
                    {
                        (1, 0, 1) or (5, 1, -1) => "Laundromat",
                        (1, 1, -1) or (6, 0, 1) => "CornerCafe",
                        _ => null
                    };
                    if (shopAsset != null && Resources.Load<GameObject>("StreetBackdrop/" + shopAsset) is GameObject shop)
                    {
                        var frontage = new GameObject(shopAsset);
                        frontage.transform.SetParent(parent, false);
                        frontage.transform.localPosition = new Vector3(side * 12f, .085f, zCenter);
                        TripoAssetCatalog.TryInstantiateNormalized(shop, frontage.transform,
                            new Vector3(9f, 8f, 11.5f), -side * 90f);
                        var lamp = new GameObject("Pavement window light").AddComponent<Light>();
                        lamp.transform.SetParent(parent, false);
                        lamp.transform.localPosition = new Vector3(side * 7.45f, 1.9f, zCenter);
                        lamp.color = new Color(1f, .74f, .48f);
                        lamp.range = 4f;
                        lamp.intensity = 3f;
                        lamp.shadows = LightShadows.None;
                        CreateBoxPrimitive("Planter frame", parent, new Vector3(side * 6.15f, .34f, zCenter - 2.8f),
                            new Vector3(.52f, .50f, 1.25f), buildingDarkMaterial, false);
                        CreateBoxPrimitive("Planter foliage", parent, new Vector3(side * 6.15f, .62f, zCenter - 2.8f),
                            new Vector3(.43f, .22f, 1.12f), treeTrunkMaterial, false);
                    }
                    else if (seed == 2 && block == 1 && side < 0 && Resources.Load<GameObject>("StreetBackdrop/WindowWorkshop") is GameObject kiosk)
                    {
                        var corner = Instantiate(kiosk, parent);
                        corner.name = "Canal Corner Workshop";
                        corner.transform.localPosition = new Vector3(-9.4f, .085f, zCenter);
                        corner.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                        CanalAlley.Build(parent, zCenter, buildingDarkMaterial, warmWindowGlowMaterial);
                        var entryLamp = new GameObject("Alley entrance light").AddComponent<Light>();
                        entryLamp.transform.SetParent(parent, false);
                        entryLamp.transform.localPosition = new Vector3(-7.4f, 2.2f, zCenter-4.2f);
                        entryLamp.color = new Color(1f,.66f,.36f);
                        entryLamp.range = 5.2f;
                        entryLamp.intensity = 4f;
                        entryLamp.shadows = LightShadows.None;
                        var paneMaterial = Resources.Load<Material>("StreetBackdrop/KioskPane");
                        for (int bay = -1; bay <= 1; bay += 2)
                        {
                            var lamp = new GameObject("Canal display pendant").AddComponent<Light>();
                            lamp.transform.SetParent(parent, false);
                            lamp.transform.localPosition = corner.transform.localPosition + new Vector3(1.9f, 2.45f, bay * 1.4f);
                            lamp.type = LightType.Point;
                            lamp.color = new Color(1f, .66f, .35f);
                            lamp.intensity = 4.4f;
                            lamp.range = 4.2f;
                            lamp.shadows = LightShadows.None;
                        }
                        foreach (var part in corner.GetComponentsInChildren<MeshRenderer>())
                        {
                            if (part.name == "Pane" && paneMaterial != null)
                            {
                                part.sharedMaterial = paneMaterial;
                                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                                continue;
                            }
                            Color tint = part.name switch
                            {
                                "Wood" => new Color(.46f,.31f,.19f),
                                "Enamel" => new Color(.19f,.42f,.39f),
                                "Ivory" => new Color(.76f,.68f,.51f),
                                "Amber" => new Color(1f,.65f,.32f),
                                "Oxide" => new Color(.65f,.26f,.15f),
                                "Glass" => new Color(.43f,.53f,.52f),
                                "Iron" => new Color(.16f,.19f,.20f),
                                _ => new Color(.46f,.51f,.51f)
                            };
                            part.sharedMaterial = part.name == "Amber" ? warmWindowGlowMaterial : buildingDarkMaterial;
                            var finish = new MaterialPropertyBlock();
                            finish.SetColor("_BaseColor", tint);
                            if (part.name == "Amber") finish.SetColor("_EmissionColor", tint * .85f);
                            part.SetPropertyBlock(finish);
                        }
                    }
                    else if (firstShop && (side > 0 || buildingPrefab == null))
                    {
                        SampleStreetShops.Build(parent, side, zCenter, buildingDarkMaterial, railMetalMaterial, warmWindowGlowMaterial);
                    }
                    else if (buildingPrefab != null)
                    {
                        var anchor = new GameObject($"BuildingAnchor_{(side < 0 ? "L" : "R")}_{block}");
                        anchor.transform.SetParent(parent, false);
                        anchor.transform.localPosition = new Vector3(xCenter, 0.08f, zCenter);
                        float modelFrontCorrection = buildingPrefab == assetCatalog.buildingCafe ? 90f : 0f;
                        float yaw = -side * 90f + modelFrontCorrection + assetCatalog.buildingYawOffset;
                        TripoAssetCatalog.TryInstantiateNormalized(buildingPrefab, anchor.transform, new Vector3(width, height, depth), yaw);
                    }
                    else
                    {
                        CreateBoxPrimitive(
                            $"Building_{(side < 0 ? "L" : "R")}_{block}",
                            parent,
                            new Vector3(xCenter, height * 0.5f, zCenter),
                            new Vector3(width, height, depth),
                            buildingDarkMaterial,
                            false);
                        Vector3 windowCenter = new Vector3(xCenter - side * (width * 0.5f + 0.05f), 1.8f, zCenter);
                        StreetscapePolish.BuildStorefront(parent, windowCenter, side, warmWindowGlowMaterial, railMetalMaterial);
                    }

                    if (firstShop && side < 0)
                        CafeEntrance.Build(parent, zCenter, railMetalMaterial, warmWindowGlowMaterial);

                    // Tall background city skyline silhouette fading into overcast mist
                    float skyH = 11f + ((seed + block * 2 + (side > 0 ? 1 : 0)) % 4) * 3.8f;
                    var tower = CreateBoxPrimitive(
                        $"Skyline_{(side < 0 ? "L" : "R")}_{block}",
                        parent,
                        new Vector3(side * (36f + block * 4.5f), skyH * 0.5f - 1f, zCenter + (block == 0 ? -0.8f : 0.8f)),
                        new Vector3(6.4f, skyH, block == 0 ? 7.6f : 9.0f),
                        overpassMaterial,
                        false);
                    if (!skylineWindows)
                        skylineWindows = Resources.Load<Texture2D>("StreetBackdrop/TowerWindows");
                    if (skylineWindows)
                    {
                        var backdrop = new MaterialPropertyBlock();
                        backdrop.SetTexture("_BaseMap", skylineWindows);
                        backdrop.SetColor("_BaseColor", new Color(.79f, .82f, .86f));
                        tower.GetComponent<MeshRenderer>().SetPropertyBlock(backdrop);
                    }
                    if ((seed + block) % 3 == 0)
                    {
                        Vector3 rooftop = tower.transform.localPosition + Vector3.up * (skyH * .5f + .63f);
                        CreateBoxPrimitive("Rooftop plant room", parent, rooftop, new Vector3(3.6f, 1.26f, 4.1f), overpassMaterial, false);
                    }
                }
            }
        }

        private void BuildAutumnTreesAndLeaves(Transform parent, int seed)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if ((seed + (side > 0 ? 1 : 0)) % 2 != 0)
                {
                    continue;
                }

                float z = side < 0 ? 20.6f : 5.2f;
                float treeX = side * 6.05f;

                var treeRoot = new GameObject($"AutumnTree_{(side < 0 ? "L" : "R")}");
                treeRoot.transform.SetParent(parent, false);
                treeRoot.transform.localPosition = new Vector3(treeX, 0.12f, z);

                StreetscapePolish.BuildTree(treeRoot.transform, seed * 2 + (side > 0 ? 1 : 0), treeTrunkMaterial, treeLeavesMaterial);

                // Scattered fallen yellow leaves near wet curb
                for (int l = 0; l < 5; l++)
                {
                    float lx = side * Random.Range(3.9f, 5.5f);
                    float lz = z + Random.Range(-3.2f, 3.2f);
                    var leaf = CreateBoxPrimitive($"Leaf_{l}", parent, new Vector3(lx, 0.02f, lz), new Vector3(0.18f, 0.015f, 0.14f), treeLeavesMaterial, false);
                    leaf.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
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
                    col.center = new Vector3(0f, 0.36f, 0f);
                    col.size = new Vector3(2.2f, 0.72f, 1.45f);
                    if (assetCatalog != null && assetCatalog.obstacleLowBarrier != null)
                    {
                        FitObstacleModel(assetCatalog.obstacleLowBarrier, obs.visualRoot, new Vector3(2.22f, 0.72f, 1.45f));
                    }
                    else
                    {
                        CreateBoxPrimitive("OrangeCrate", obs.visualRoot, new Vector3(0f, 0.34f, 0f), new Vector3(2.22f, 0.68f, 1.45f), obstacleLowMaterial, false);
                        CreateBoxPrimitive("TopTrim", obs.visualRoot, new Vector3(0f, 0.69f, 0f), new Vector3(2.26f, 0.06f, 1.45f), obstacleCrossDarkMaterial, false);
                    }
                    break;

                case ObstacleKind.HighGate:
                    col.center = new Vector3(0f, 1.68f, 0f);
                    col.size = new Vector3(2.3f, 0.84f, 0.64f);
                    if (assetCatalog != null && assetCatalog.obstacleHighGate != null)
                    {
                        FitObstacleModel(assetCatalog.obstacleHighGate, obs.visualRoot, new Vector3(2.5f, 2.1f, 0.64f));
                    }
                    else
                    {
                        // Rust-red riveted overhead steel gate matching reference
                        CreateBoxPrimitive("SteelCrossbar", obs.visualRoot, new Vector3(0f, 1.65f, 0f), new Vector3(2.42f, 0.86f, 0.56f), obstacleHighMaterial, false);
                        CreateBoxPrimitive("LeftLeg", obs.visualRoot, new Vector3(-1.12f, 1.05f, 0f), new Vector3(0.20f, 2.1f, 0.42f), obstacleCrossDarkMaterial, false);
                        CreateBoxPrimitive("RightLeg", obs.visualRoot, new Vector3(1.12f, 1.05f, 0f), new Vector3(0.20f, 2.1f, 0.42f), obstacleCrossDarkMaterial, false);
                    }
                    break;

                case ObstacleKind.FullBlocker:
                    col.center = new Vector3(0f, 1.2f, 0f);
                    col.size = new Vector3(2.15f, 2.4f, 2.2f);
                    if (LoadObstacleModel("PowerCabinet", obs.visualRoot, obstacleFullMaterial,
                        new Color(.31f, .30f, .28f)))
                    {
                        CreateBoxPrimitive("Orange safety band", obs.visualRoot, new Vector3(0f, 1.45f, -1.112f),
                            new Vector3(1.95f, .21f, .04f), obstacleLowMaterial, false);
                    }
                    else if (assetCatalog != null && assetCatalog.obstacleFullBlocker != null)
                    {
                        TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.obstacleFullBlocker, obs.visualRoot, new Vector3(2.3f, 2.5f, 2.65f), 180f);
                    }
                    else
                    {
                        CreateBoxPrimitive("SlateCrate", obs.visualRoot, new Vector3(0f, 1.2f, 0f), new Vector3(2.15f, 2.4f, 2.2f), obstacleFullMaterial, false);
                        CreateBoxPrimitive("HazardBand", obs.visualRoot, new Vector3(0f, 1.45f, -1.12f), new Vector3(2.0f, 0.24f, 0.05f), obstacleLowMaterial, false);
                    }
                    break;

                case ObstacleKind.ParrySentinel:
                    col.center = new Vector3(0f, 1.05f, 0f);
                    col.size = new Vector3(1.75f, 2.1f, 1.4f);
                    if (LoadObstacleModel("SignalBarricade", obs.visualRoot, obstacleFullMaterial,
                        new Color(.23f, .24f, .25f)))
                    {
                        var plate = CreateBoxPrimitive("Yellow strike plate", obs.visualRoot, new Vector3(0f, 1.13f, -.68f),
                            new Vector3(1.51f, 1.57f, .12f), parrySentinelMaterial, false);
                        obs.telegraphRenderer = plate.GetComponent<Renderer>();
                        for (int direction = -1; direction <= 1; direction += 2)
                        {
                            var stripe = CreateBoxPrimitive("Black strike marking", obs.visualRoot,
                                new Vector3(0f, 1.13f, -.75f), new Vector3(.20f, 1.58f, .026f),
                                obstacleCrossDarkMaterial, false);
                            stripe.transform.localRotation = Quaternion.Euler(0f, 0f, direction * 43f);
                        }
                    }
                    else if (assetCatalog != null && assetCatalog.obstacleParrySentinel != null)
                    {
                        var sentinel = TripoAssetCatalog.TryInstantiateNormalized(assetCatalog.obstacleParrySentinel, obs.visualRoot, new Vector3(1.65f, 2.1f, 1.4f), 180f);
                        obs.telegraphRenderer = sentinel != null ? sentinel.GetComponentInChildren<Renderer>() : null;
                    }
                    else
                    {
                        // Tall yellow industrial steel crate with bold dark 'X' cross bars
                        var body = CreateBoxPrimitive("YellowParryCrate", obs.visualRoot, new Vector3(0f, 1.08f, 0f), new Vector3(1.62f, 2.12f, 1.32f), parrySentinelMaterial, false);
                        obs.telegraphRenderer = body.GetComponent<Renderer>();
                        var barA = CreateBoxPrimitive("CrossBarA", obs.visualRoot, new Vector3(0f, 1.08f, -0.67f), new Vector3(0.22f, 2.15f, 0.08f), obstacleCrossDarkMaterial, false);
                        barA.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);
                        var barB = CreateBoxPrimitive("CrossBarB", obs.visualRoot, new Vector3(0f, 1.08f, -0.67f), new Vector3(0.22f, 2.15f, 0.08f), obstacleCrossDarkMaterial, false);
                        barB.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);
                    }

                    // ZZZ-style glowing yellow parry flash ring in front of enemy
                    var ringHolder = new GameObject("ParryFlashRing");
                    ringHolder.transform.SetParent(obs.visualRoot, false);
                    ringHolder.transform.localPosition = new Vector3(0f, 1.15f, -0.78f);
                    CreateBoxPrimitive("CrossH", ringHolder.transform, Vector3.zero, new Vector3(1.25f, 0.12f, 0.06f), edgeNeonYellowMaterial, false);
                    CreateBoxPrimitive("CrossV", ringHolder.transform, Vector3.zero, new Vector3(0.12f, 1.25f, 0.06f), edgeNeonYellowMaterial, false);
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
                        var gem = CreateBoxPrimitive("CyanDiamond", obs.visualRoot, new Vector3(0f, 0.95f, 0f), new Vector3(0.62f, 0.62f, 0.62f), collectibleMaterial, false);
                        gem.transform.localRotation = Quaternion.Euler(35f, 45f, 20f);
                    }
                    break;
            }

            obs.ResetObstacle();
        }

        private static void FitObstacleModel(GameObject prefab, Transform parent, Vector3 size)
        {
            // Scale a dedicated parent so the model retains the grounding offset
            // from normalization while matching the obstacle's gameplay envelope.
            var fit = new GameObject("ObstacleModelFit");
            fit.transform.SetParent(parent, false);
            var model = TripoAssetCatalog.TryInstantiateNormalized(prefab, fit.transform, size);
            var renderer = model != null ? model.GetComponentInChildren<MeshRenderer>() : null;
            if (renderer == null)
            {
                return;
            }

            Vector3 bounds = renderer.bounds.size;
            if (bounds.x > 0.001f && bounds.y > 0.001f && bounds.z > 0.001f)
            {
                fit.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, size.z / bounds.z);
            }
        }

        private static bool LoadObstacleModel(string name, Transform parent, Material material, Color tint)
        {
            var asset = Resources.Load<GameObject>("ObstacleModels/" + name);
            if (asset == null) return false;
            var model = Instantiate(asset, parent, false);
            if (name == "PowerCabinet") model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var finish = new MaterialPropertyBlock();
            finish.SetColor("_BaseColor", tint);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = material;
                renderer.SetPropertyBlock(finish);
            }
            return true;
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
