using UnityEngine;

namespace ZenlessRunner
{
    /// <summary>
    /// Holds optional Tripo 3D model prefabs and normalizes imported meshes to fit greybox bounds.
    /// </summary>
    [CreateAssetMenu(fileName = "TripoAssetCatalog", menuName = "ZenlessRunner/Tripo Asset Catalog")]
    public class TripoAssetCatalog : ScriptableObject
    {
        [Header("Player & Roster")]
        public GameObject playerModel;
        public GameObject playerRiggedModel;
        public bool useRiggedPlayer;
        public GameObject humanoidPlayerModel;
        public RuntimeAnimatorController humanoidAnimatorController;
        public float humanoidYawOffset;
        public GameObject[] playerRosterModels;
        public string[] playerRosterNames;
        public float playerYawOffset;

        [Header("Flanking Environment")]
        public GameObject buildingVideoStore;
        public GameObject buildingCafe;
        public GameObject buildingIndustrialOffice;
        public GameObject buildingContainerShop;
        public GameObject propStreetLamp;
        public float buildingYawOffset;

        [Header("Track Obstacles & Pickups")]
        public GameObject obstacleLowBarrier;
        public GameObject obstacleHighGate;
        public GameObject obstacleFullBlocker;
        public GameObject obstacleParrySentinel;
        public GameObject pickupRetroTape;

        /// <summary>
        /// Instantiates a Tripo model under parent, strips imported colliders, uniformly scales to fit
        /// targetSize, and grounds its renderer bounds at parent.position (bottom Y = 0, centered X/Z).
        /// </summary>
        public static GameObject TryInstantiateNormalized(
            GameObject prefab,
            Transform parent,
            Vector3 targetSize,
            float yawDegrees = 0f)
        {
            if (prefab == null || parent == null)
            {
                return null;
            }

            // Preserve the FBX prefab's native axis-conversion rotation & scale (e.g. -90 deg X from Blender/Tripo)
            var pivot = new GameObject(prefab.name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            pivot.transform.localScale = Vector3.one;

            GameObject instance = Object.Instantiate(prefab, pivot.transform, false);
            instance.name = prefab.name + "_Mesh";

            // Root BoxCollider owns physics; strip any colliders from imported AI meshes
            Collider[] importedColliders = pivot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < importedColliders.Length; i++)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(importedColliders[i]);
                }
                else
                {
                    Object.DestroyImmediate(importedColliders[i]);
                }
            }

            if (!TryComputeRendererBounds(pivot, out Bounds bounds))
            {
                return pivot;
            }

            Vector3 size = bounds.size;
            float sx = size.x > 0.0001f ? targetSize.x / size.x : 1f;
            float sy = size.y > 0.0001f ? targetSize.y / size.y : 1f;
            float sz = size.z > 0.0001f ? targetSize.z / size.z : 1f;
            float uniformScale = Mathf.Min(sx, sy, sz);
            pivot.transform.localScale = Vector3.one * uniformScale;

            if (TryComputeRendererBounds(pivot, out Bounds scaledBounds))
            {
                Vector3 anchor = parent.position;
                Vector3 delta = new Vector3(
                    anchor.x - scaledBounds.center.x,
                    anchor.y - scaledBounds.min.y,
                    anchor.z - scaledBounds.center.z);
                pivot.transform.position += delta;
            }

            return pivot;
        }

        private static bool TryComputeRendererBounds(GameObject root, out Bounds combined)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            combined = default;
            bool hasAny = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer)
                {
                    continue;
                }

                if (!hasAny)
                {
                    combined = r.bounds;
                    hasAny = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            return hasAny;
        }
    }
}
