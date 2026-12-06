using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZenlessRunner
{
    /// <summary>
    /// Renders an upside-down planar reflection across Y = 0 into global _RoadReflectionTex
    /// for the rain-wet Sixth Street asphalt shader.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class RoadPlanarReflection : MonoBehaviour
    {
        [SerializeField] private Camera mainCamera;
        [SerializeField] private int textureWidth = 640;
        [SerializeField] private int textureHeight = 360;

        private Camera reflectionCamera;
        private RenderTexture reflectionRT;
        // The generated road and UI live on the Water and UI layers.
        private const int ExcludedLayers = (1 << 4) | (1 << 5);
        private static readonly int RoadReflectionTexId = Shader.PropertyToID("_RoadReflectionTex");

        public void ConfigureReferences(Camera sourceCam)
        {
            mainCamera = sourceCam;
        }

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            CreateReflectionResources();
        }

        private void OnDestroy()
        {
            if (reflectionRT != null)
            {
                reflectionRT.Release();
                Destroy(reflectionRT);
                reflectionRT = null;
            }
        }

        private void CreateReflectionResources()
        {
            RenderTextureFormat rtFormat = Application.platform == RuntimePlatform.WebGLPlayer
                ? RenderTextureFormat.ARGB32
                : RenderTextureFormat.DefaultHDR;
            reflectionRT = new RenderTexture(textureWidth, textureHeight, 16, rtFormat)
            {
                name = "RoadPlanarReflectionRT",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            reflectionRT.Create();

            var reflGo = new GameObject("RoadReflectionCamera");
            reflGo.transform.SetParent(transform, false);
            reflectionCamera = reflGo.AddComponent<Camera>();
            reflectionCamera.enabled = true;
            reflectionCamera.depth = -10f;
            reflectionCamera.targetTexture = reflectionRT;
            reflectionCamera.clearFlags = CameraClearFlags.Skybox;

            reflectionCamera.cullingMask &= ~ExcludedLayers;

            var urpData = reflGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = false;
            urpData.renderShadows = false;

            Shader.SetGlobalTexture(RoadReflectionTexId, reflectionRT);
        }

        private void LateUpdate()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            if (mainCamera == null || reflectionCamera == null)
            {
                return;
            }

            Transform src = mainCamera.transform;
            Vector3 srcPos = src.position;
            Vector3 srcFwd = src.forward;
            Vector3 srcRight = src.right;

            Vector3 reflPos = new Vector3(srcPos.x, -srcPos.y, srcPos.z);
            Vector3 reflFwd = new Vector3(srcFwd.x, -srcFwd.y, srcFwd.z).normalized;
            Vector3 reflUp = Vector3.Cross(reflFwd, srcRight).normalized;

            reflectionCamera.transform.SetPositionAndRotation(reflPos, Quaternion.LookRotation(reflFwd, reflUp));
            reflectionCamera.fieldOfView = mainCamera.fieldOfView;
            reflectionCamera.nearClipPlane = mainCamera.nearClipPlane;
            reflectionCamera.farClipPlane = mainCamera.farClipPlane;
            reflectionCamera.aspect = mainCamera.aspect;
            reflectionCamera.cullingMask = mainCamera.cullingMask & ~ExcludedLayers;

            Shader.SetGlobalTexture(RoadReflectionTexId, reflectionRT);
        }
    }
}
