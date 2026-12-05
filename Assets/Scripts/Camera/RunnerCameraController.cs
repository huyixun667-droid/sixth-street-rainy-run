using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZenlessRunner
{
    /// <summary>
    /// Drives Cinemachine 3 FOV punch, camera impulse, and URP Chromatic Aberration feedback.
    /// </summary>
    public class RunnerCameraController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CinemachineCamera vcam;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private Volume globalVolume;

        [Header("Dynamic FOV")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxSpeedFov = 68f;
        [SerializeField] private float fovReturnSpeed = 7f;

        private float fovPunch;
        private ChromaticAberration chromaticAberration;

        public void ConfigureReferences(CinemachineCamera cam, CinemachineImpulseSource impulse, Volume volume)
        {
            vcam = cam;
            impulseSource = impulse;
            globalVolume = volume;
            CacheVolumeOverrides();
        }

        private void Awake()
        {
            CacheVolumeOverrides();
        }

        private void CacheVolumeOverrides()
        {
            if (globalVolume != null && globalVolume.sharedProfile != null)
            {
                globalVolume.sharedProfile.TryGet(out chromaticAberration);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (fovPunch > 0.01f)
            {
                fovPunch = Mathf.Lerp(fovPunch, 0f, 1f - Mathf.Exp(-fovReturnSpeed * dt));
            }
            else
            {
                fovPunch = 0f;
            }

            if (vcam != null)
            {
                float speedRatio = 0f;
                if (GameLoopManager.Instance != null)
                {
                    speedRatio = Mathf.InverseLerp(16f, 36f, GameLoopManager.Instance.CurrentSpeed);
                }

                float targetFov = Mathf.Lerp(baseFov, maxSpeedFov, speedRatio) + fovPunch;
                var lens = vcam.Lens;
                lens.FieldOfView = targetFov;
                vcam.Lens = lens;
            }

            if (chromaticAberration != null && chromaticAberration.intensity.value > 0.005f)
            {
                float next = Mathf.Lerp(chromaticAberration.intensity.value, 0f, 1f - Mathf.Exp(-10f * dt));
                chromaticAberration.intensity.Override(next);
            }
        }

        public void TriggerParryFeedback()
        {
            fovPunch = 12f;
            if (chromaticAberration != null)
            {
                chromaticAberration.intensity.Override(0.65f);
            }
            impulseSource?.GenerateImpulse(new Vector3(0.45f, 0.35f, -0.6f));
        }

        public void TriggerDashFeedback()
        {
            fovPunch = Mathf.Max(fovPunch, 5f);
        }

        public void TriggerDamageFeedback()
        {
            if (chromaticAberration != null)
            {
                chromaticAberration.intensity.Override(0.55f);
            }
            impulseSource?.GenerateImpulse(new Vector3(0.85f, 0.65f, -0.3f));
        }
    }
}
