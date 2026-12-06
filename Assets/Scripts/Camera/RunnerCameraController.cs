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
        private ColorAdjustments colorAdjustments;
        private Vignette vignette;
        private CinemachineFollow followComponent;

        private Vector3 defaultFollowOffset = new Vector3(0f, 3.6f, -6.8f);
        private float extremeTimer;
        private float extremeDuration = 0.50f;
        private bool extremeIsSlide;
        private float baseVignette = 0.18f;
        private float baseExposure = 0.05f;
        private float baseContrast = 8f;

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
            if (vcam != null)
            {
                followComponent = vcam.GetComponent<CinemachineFollow>();
                if (followComponent != null)
                {
                    defaultFollowOffset = followComponent.FollowOffset;
                }
            }
            if (globalVolume != null && globalVolume.sharedProfile != null)
            {
                globalVolume.sharedProfile.TryGet(out chromaticAberration);
                globalVolume.sharedProfile.TryGet(out colorAdjustments);
                globalVolume.sharedProfile.TryGet(out vignette);
                if (vignette != null) baseVignette = vignette.intensity.value;
                if (colorAdjustments != null)
                {
                    baseExposure = colorAdjustments.postExposure.value;
                    baseContrast = colorAdjustments.contrast.value;
                }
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

            float focusWeight = 0f;
            if (extremeTimer > 0f)
            {
                extremeTimer = Mathf.Max(0f, extremeTimer - dt);
                float norm = extremeDuration > 0.001f ? extremeTimer / extremeDuration : 0f;
                focusWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(norm * 1.15f));
            }

            if (vcam != null)
            {
                float speedRatio = 0f;
                if (GameLoopManager.Instance != null)
                {
                    speedRatio = Mathf.InverseLerp(16f, 36f, GameLoopManager.Instance.CurrentSpeed);
                }

                float targetFov = Mathf.Lerp(baseFov, maxSpeedFov, speedRatio) + fovPunch - focusWeight * 14f;
                var lens = vcam.Lens;
                lens.FieldOfView = targetFov;
                vcam.Lens = lens;

                if (followComponent == null)
                {
                    followComponent = vcam.GetComponent<CinemachineFollow>();
                }
                if (followComponent != null)
                {
                    Vector3 targetOffset = extremeIsSlide
                        ? new Vector3(-0.95f, 1.55f, -3.9f)
                        : new Vector3(0.95f, 2.25f, -4.1f);
                    Vector3 desiredOffset = Vector3.Lerp(defaultFollowOffset, targetOffset, focusWeight);
                    followComponent.FollowOffset = Vector3.Lerp(followComponent.FollowOffset, desiredOffset, 1f - Mathf.Exp(-18f * dt));
                }
            }

            if (colorAdjustments != null)
            {
                colorAdjustments.saturation.Override(Mathf.Lerp(0f, -72f, focusWeight));
                colorAdjustments.postExposure.Override(Mathf.Lerp(baseExposure, -0.45f, focusWeight));
                colorAdjustments.contrast.Override(Mathf.Lerp(baseContrast, 22f, focusWeight));
            }

            if (vignette != null)
            {
                vignette.intensity.Override(Mathf.Lerp(baseVignette, 0.52f, focusWeight));
            }

            if (chromaticAberration != null)
            {
                if (focusWeight > 0.05f)
                {
                    chromaticAberration.intensity.Override(Mathf.Max(chromaticAberration.intensity.value, 0.62f * focusWeight));
                }
                else if (chromaticAberration.intensity.value > 0.005f)
                {
                    float next = Mathf.Lerp(chromaticAberration.intensity.value, 0f, 1f - Mathf.Exp(-10f * dt));
                    chromaticAberration.intensity.Override(next);
                }
            }
        }

        public void TriggerExtremeFocus(bool isSlide, float realDuration = 0.50f)
        {
            extremeDuration = Mathf.Max(0.1f, realDuration);
            extremeTimer = extremeDuration;
            extremeIsSlide = isSlide;
            impulseSource?.GenerateImpulse(new Vector3(isSlide ? -0.25f : 0.25f, 0.2f, -0.35f));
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
