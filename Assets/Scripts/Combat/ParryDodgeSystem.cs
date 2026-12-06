using System;
using UnityEngine;

namespace ZenlessRunner
{
    /// <summary>
    /// Handles ZZZ-inspired yellow-flash parry windows, bullet-time slow motion, and phase-dodge fallback.
    /// </summary>
    public class ParryDodgeSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerRunnerController player;
        [SerializeField] private TrackGenerator trackGenerator;
        [SerializeField] private RunnerCameraController cameraController;
        [SerializeField] private RunnerVfxController vfxController;
        [SerializeField] private RunnerAudioController audioController;

        [Header("Parry & Bullet-Time Tuning")]
        [SerializeField] private float parryDetectRange = 12f;
        [SerializeField] private float parryMinZOffset = -1.2f;
        [SerializeField] private float parryLaneTolerance = 3.4f;
        [SerializeField] private float bulletTimeScale = 0.22f;
        [SerializeField] private float bulletTimeRealDuration = 0.32f;
        [SerializeField] private float dodgeCooldown = 0.9f;

        public bool IsTargetInParryWindow => CurrentParryTarget != null;
        public ObstacleBehavior CurrentParryTarget { get; private set; }

        public event Action<int> OnPerfectParry;
        public event Action OnPhaseDodge;
        public event Action<string, int> OnExtremeDodge;

        private float bulletTimeRemaining;
        private float activeBulletDuration = 0.32f;
        private float dodgeCooldownRemaining;
        private float extremeCooldownRemaining;
        private ObstacleBehavior lastHighlighted;

        public void ConfigureReferences(
            PlayerRunnerController runner,
            TrackGenerator track,
            RunnerCameraController cam,
            RunnerVfxController vfx,
            RunnerAudioController audio)
        {
            player = runner;
            trackGenerator = track;
            cameraController = cam;
            vfxController = vfx;
            audioController = audio;
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            if (dodgeCooldownRemaining > 0f)
            {
                dodgeCooldownRemaining = Mathf.Max(0f, dodgeCooldownRemaining - unscaledDt);
            }

            if (extremeCooldownRemaining > 0f)
            {
                extremeCooldownRemaining = Mathf.Max(0f, extremeCooldownRemaining - unscaledDt);
            }

            if (bulletTimeRemaining > 0f)
            {
                bulletTimeRemaining -= unscaledDt;
                if (bulletTimeRemaining <= 0f)
                {
                    GameLoopManager.RestoreDefaultTimeScale();
                }
                else
                {
                    float denom = Mathf.Max(0.05f, activeBulletDuration);
                    float t = Mathf.Clamp01(1f - bulletTimeRemaining / denom);
                    Time.timeScale = Mathf.Lerp(bulletTimeScale, 1f, t * t);
                    Time.fixedDeltaTime = 0.02f * Time.timeScale;
                }
            }

            ScanForParryTarget();
        }

        private void ScanForParryTarget()
        {
            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Running || player == null || trackGenerator == null)
            {
                ClearHighlight();
                CurrentParryTarget = null;
                return;
            }

            Vector3 p = player.transform.position;
            ObstacleBehavior best = null;
            float bestZDist = float.MaxValue;

            var list = trackGenerator.ActiveParryTargets;
            for (int i = 0; i < list.Count; i++)
            {
                var candidate = list[i];
                if (candidate == null || !candidate.gameObject.activeInHierarchy || candidate.IsConsumed)
                {
                    continue;
                }

                Vector3 tp = candidate.transform.position;
                float dz = tp.z - p.z;
                if (dz < parryMinZOffset || dz > parryDetectRange)
                {
                    continue;
                }

                if (Mathf.Abs(tp.x - p.x) > parryLaneTolerance)
                {
                    continue;
                }

                if (dz < bestZDist)
                {
                    bestZDist = dz;
                    best = candidate;
                }
            }

            if (lastHighlighted != null && lastHighlighted != best)
            {
                lastHighlighted.SetTelegraphHighlight(false);
            }

            CurrentParryTarget = best;
            lastHighlighted = best;

            if (lastHighlighted != null)
            {
                lastHighlighted.SetTelegraphHighlight(true);
            }
        }

        private void ClearHighlight()
        {
            if (lastHighlighted != null)
            {
                lastHighlighted.SetTelegraphHighlight(false);
                lastHighlighted = null;
            }
        }

        /// <summary>
        /// Triggers a Perfect Parry if a yellow-flash sentinel is inside range, or a short phase dodge otherwise.
        /// </summary>
        public bool TryParryOrDodge()
        {
            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Running || player == null)
            {
                return false;
            }

            ScanForParryTarget();

            if (CurrentParryTarget != null && !CurrentParryTarget.IsConsumed)
            {
                var target = CurrentParryTarget;
                Vector3 hitPos = target.transform.position;
                target.Shatter(new Vector3(UnityEngine.Random.Range(-4f, 4f), 11f, 26f));
                CurrentParryTarget = null;
                lastHighlighted = null;

                activeBulletDuration = bulletTimeRealDuration;
                bulletTimeRemaining = bulletTimeRealDuration;
                Time.timeScale = bulletTimeScale;
                Time.fixedDeltaTime = 0.02f * Time.timeScale;

                player.GrantInvulnerability(0.55f);

                int prevScore = GameLoopManager.Instance.Score;
                GameLoopManager.Instance.RegisterParry(500);
                int deltaScore = GameLoopManager.Instance.Score - prevScore;

                cameraController?.TriggerParryFeedback();
                vfxController?.PlayParryBurst(hitPos);
                vfxController?.PulseSpeedLines();
                audioController?.PlayParry();
                OnPerfectParry?.Invoke(deltaScore);
                return true;
            }

            if (dodgeCooldownRemaining <= 0f)
            {
                dodgeCooldownRemaining = dodgeCooldown;
                player.GrantInvulnerability(0.28f);
                cameraController?.TriggerDashFeedback();
                vfxController?.PulseSpeedLines();
                audioController?.PlayLaneWhoosh();
                OnPhaseDodge?.Invoke();
            }

            return false;
        }

        public bool TryTriggerExtremeAction(bool isSlide, bool forceTrigger = false)
        {
            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Running || player == null)
            {
                return false;
            }

            if (extremeCooldownRemaining > 0f)
            {
                return false;
            }

            ObstacleKind requiredKind = isSlide ? ObstacleKind.HighGate : ObstacleKind.LowBarrier;
            bool nearMiss = forceTrigger || (trackGenerator != null && trackGenerator.HasNearMissObstacle(player.transform.position, requiredKind, 6.5f, 1.65f));
            if (!nearMiss)
            {
                return false;
            }

            extremeCooldownRemaining = 0.75f;
            activeBulletDuration = 0.68f;
            bulletTimeRemaining = 0.68f;
            Time.timeScale = 0.20f;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;

            cameraController?.TriggerExtremeFocus(isSlide, 0.78f);
            vfxController?.PlayPickupBurst(player.transform.position);
            audioController?.PlayParry();
            GameLoopManager.Instance.AddScore(300, true);
            OnExtremeDodge?.Invoke(isSlide ? "极限滑铲！" : "极限跳跃！", 300);
            return true;
        }
    }
}
