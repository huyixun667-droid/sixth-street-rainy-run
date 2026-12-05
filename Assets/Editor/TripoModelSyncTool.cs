using System;
using UnityEditor;
using UnityEngine;

namespace ZenlessRunner.Editor
{
    /// <summary>
    /// Scans Assets/Models/Tripo for .fbx/.glb/.prefab assets, binds them to TripoAssetCatalog,
    /// and rebuilds the scene automatically.
    /// </summary>
    public static class TripoModelSyncTool
    {
        public const string TripoFolder = "Assets/Models/Tripo";
        public const string CatalogPath = "Assets/Settings/TripoAssetCatalog.asset";

        [MenuItem("ZenlessRunner/Sync Tripo Models & Rebuild Scene")]
        public static void SyncFromMenu()
        {
            string result = SyncCatalogAndRebuild();
            Debug.Log(result);
        }

        public static TripoAssetCatalog LoadOrCreateCatalog()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<TripoAssetCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TripoAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                AssetDatabase.SaveAssets();
            }

            return catalog;
        }

        public static string SyncCatalogAndRebuild()
        {
            AssetDatabase.Refresh();
            var catalog = LoadOrCreateCatalog();

            int matched = 0;
            if (AssetDatabase.IsValidFolder(TripoFolder))
            {
                string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { TripoFolder });
                for (int i = 0; i < guids.Length; i++)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab == null)
                    {
                        continue;
                    }

                    string name = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
                    if (AssignSlotByName(catalog, name, prefab))
                    {
                        matched++;
                    }
                }
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            string sceneResult = GreyboxSceneBuilder.BuildAndSaveScene();
            return $"Synced {matched} Tripo model(s) into {CatalogPath}. {sceneResult}";
        }

        private static bool AssignSlotByName(TripoAssetCatalog catalog, string lowerName, GameObject prefab)
        {
            if (MatchesAny(lowerName, "player", "bangboo", "hero", "character"))
            {
                catalog.playerModel = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "videostore", "video", "building_a", "shop_a"))
            {
                catalog.buildingVideoStore = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "container", "ramen", "building_b", "shop_b"))
            {
                catalog.buildingContainerShop = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "lamp", "streetlamp", "sign", "prop"))
            {
                catalog.propStreetLamp = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "lowbarrier", "barrier", "low"))
            {
                catalog.obstacleLowBarrier = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "highgate", "gate", "laser", "arch"))
            {
                catalog.obstacleHighGate = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "van", "blocker", "truck", "full"))
            {
                catalog.obstacleFullBlocker = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "parry", "sentinel", "mech", "drone", "enemy"))
            {
                catalog.obstacleParrySentinel = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "tape", "vhs", "pickup", "coin", "gear"))
            {
                catalog.pickupRetroTape = prefab;
                return true;
            }

            return false;
        }

        private static bool MatchesAny(string input, params string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (input.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
