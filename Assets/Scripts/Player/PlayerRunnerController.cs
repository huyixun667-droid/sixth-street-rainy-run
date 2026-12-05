using UnityEngine;
using UnityEngine.InputSystem;

namespace ZenlessRunner
{
    /// <summary>
    /// Kinematic 3-lane parkour character controller using Unity's New Input System.
    /// Keeps BoxCollider on root while delegating all visual tilt/squash/models to VisualRoot.
    /// </summary>
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public class PlayerRunnerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform cameraFollowProxy;
        [SerializeField] private Transform cameraLookProxy;
        [SerializeField] private ParryDodgeSystem parrySystem;
        [SerializeField] private RunnerCameraController cameraController;
        [SerializeField] private RunnerVfxController vfxController;
        [SerializeField] private RunnerAudioController audioController;

        [Header("Lane & Vertical Tuning")]
        [SerializeField] private float laneWidth = 3.0f;
        [SerializeField] private float laneSwitchSpeed = 16f;
        [SerializeField] private float maxTiltDegrees = 18f;
        [SerializeField] private float jumpVelocity = 14.5f;
        [SerializeField] private float gravity = -42f;
        [SerializeField] private float fastFallVelocity = -28f;
        [SerializeField] private float slideDuration = 0.65f;

        public int CurrentLane { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsSliding { get; private set; }
        public bool IsInvulnerable => invulnerableTimer > 0f;
        public float VerticalVelocity => verticalVelocity;

        private BoxCollider bodyCollider;
        private float currentX;
        private float currentY;
        private float verticalVelocity;
        private float slideTimer;
        private float invulnerableTimer;
        private float jumpBufferTimer;
        private bool fastFalling;
        private float squashY = 1f;
        private float rollAngle;

        private readonly Vector3 standingColliderCenter = new Vector3(0f, 0.9f, 0f);
        private readonly Vector3 standingColliderSize = new Vector3(0.9f, 1.8f, 0.9f);
        private readonly Vector3 slidingColliderCenter = new Vector3(0f, 0.425f, 0f);
        private readonly Vector3 slidingColliderSize = new Vector3(0.9f, 0.85f, 0.9f);

        private void Awake()
        {
            bodyCollider = GetComponent<BoxCollider>();
            bodyCollider.isTrigger = false;
            bodyCollider.center = standingColliderCenter;
            bodyCollider.size = standingColliderSize;

            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        public void ConfigureReferences(
            Transform visual,
            Transform followProxy,
            Transform lookProxy,
            ParryDodgeSystem parry,
            RunnerCameraController cam,
            RunnerVfxController vfx,
            RunnerAudioController audio)
        {
            visualRoot = visual;
            cameraFollowProxy = followProxy;
            cameraLookProxy = lookProxy;
            parrySystem = parry;
            cameraController = cam;
            vfxController = vfx;
            audioController = audio;
        }

        private void Update()
        {
            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Running)
            {
                UpdateCameraProxies();
                return;
            }

            HandleInputs();
            MoveCharacter(Time.deltaTime);
            UpdateVisualPresentation(Time.deltaTime);
            UpdateCameraProxies();
        }

        private void HandleInputs()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                {
                    TriggerLaneChange(-1);
                }
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    TriggerLaneChange(1);
                }
                if (kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                {
                    TriggerJump();
                }
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                {
                    TriggerSlide();
                }
                if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
                {
                    TriggerParry();
                }
            }

            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                TriggerParry();
            }
        }

        /// <summary>
        /// Public action hook for player input or automated tests.
        /// </summary>
        public void TriggerLaneChange(int delta)
        {
            int prev = CurrentLane;
            CurrentLane = Mathf.Clamp(CurrentLane + delta, -1, 1);
            if (CurrentLane != prev)
            {
                audioController?.PlayLaneWhoosh();
            }
        }

        /// <summary>
        /// Public jump action hook (buffered for responsive takeoff).
        /// </summary>
        public void TriggerJump()
        {
            jumpBufferTimer = 0.14f;
        }

        /// <summary>
        /// Public slide or airborne fast-fall action hook.
        /// </summary>
        public void TriggerSlide()
        {
            if (IsGrounded)
            {
                StartSlide();
            }
            else
            {
                fastFalling = true;
                verticalVelocity = Mathf.Min(verticalVelocity, fastFallVelocity);
            }
        }

        /// <summary>
        /// Public parry/dodge action hook.
        /// </summary>
        public bool TriggerParry()
        {
            return parrySystem != null && parrySystem.TryParryOrDodge();
        }

        public void GrantInvulnerability(float seconds)
        {
            invulnerableTimer = Mathf.Max(invulnerableTimer, seconds);
        }

        private void StartSlide()
        {
            IsSliding = true;
            slideTimer = slideDuration;
            bodyCollider.center = slidingColliderCenter;
            bodyCollider.size = slidingColliderSize;
            audioController?.PlaySlide();
            vfxController?.PlayLandingPuff(transform.position);
        }

        private void EndSlide()
        {
            IsSliding = false;
            bodyCollider.center = standingColliderCenter;
            bodyCollider.size = standingColliderSize;
        }

        private void MoveCharacter(float dt)
        {
            if (invulnerableTimer > 0f)
            {
                invulnerableTimer = Mathf.Max(0f, invulnerableTimer - dt);
            }

            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
            }

            // Buffered jump execution
            if (jumpBufferTimer > 0f && IsGrounded)
            {
                if (IsSliding)
                {
                    EndSlide();
                }

                IsGrounded = false;
                fastFalling = false;
                verticalVelocity = jumpVelocity;
                jumpBufferTimer = 0f;
                squashY = 1.24f;
                audioController?.PlayJump();
                vfxController?.PlayLandingPuff(transform.position);
            }

            // Slide timer
            if (IsSliding)
            {
                slideTimer -= dt;
                if (slideTimer <= 0f)
                {
                    EndSlide();
                }
            }

            // Vertical motion
            if (!IsGrounded)
            {
                verticalVelocity += gravity * dt;
                currentY += verticalVelocity * dt;
                if (currentY <= 0f)
                {
                    currentY = 0f;
                    verticalVelocity = 0f;
                    IsGrounded = true;
                    squashY = fastFalling ? 0.65f : 0.78f;
                    vfxController?.PlayLandingPuff(transform.position);

                    if (fastFalling)
                    {
                        fastFalling = false;
                        StartSlide();
                    }
                }
            }

            // Lateral lane movement
            float targetX = CurrentLane * laneWidth;
            float prevX = currentX;
            currentX = Mathf.Lerp(currentX, targetX, 1f - Mathf.Exp(-laneSwitchSpeed * dt));
            float lateralVel = dt > 0.0001f ? (currentX - prevX) / dt : 0f;
            rollAngle = Mathf.Lerp(rollAngle, Mathf.Clamp(-lateralVel * 1.4f, -maxTiltDegrees, maxTiltDegrees), 1f - Mathf.Exp(-18f * dt));

            // Forward progression along +Z
            float nextZ = transform.position.z + GameLoopManager.Instance.CurrentSpeed * dt;
            transform.position = new Vector3(currentX, currentY, nextZ);
        }

        private void UpdateVisualPresentation(float dt)
        {
            if (visualRoot == null)
            {
                return;
            }

            float targetSquash = IsSliding ? 0.48f : 1.0f;
            squashY = Mathf.Lerp(squashY, targetSquash, 1f - Mathf.Exp(-16f * dt));
            float xzCompensate = Mathf.Sqrt(1f / Mathf.Max(0.4f, squashY));
            visualRoot.localScale = new Vector3(xzCompensate, squashY, xzCompensate);

            float forwardLean = IsSliding ? -16f : 10f;
            visualRoot.localRotation = Quaternion.Euler(forwardLean, 0f, rollAngle);

            // Invulnerability pulse (keep VisualRoot visible at all times)
            if (invulnerableTimer > 0f)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 38f) * 0.08f;
                visualRoot.localScale *= pulse;
            }
            if (!visualRoot.gameObject.activeSelf)
            {
                visualRoot.gameObject.SetActive(true);
            }
        }

        private void UpdateCameraProxies()
        {
            Vector3 p = transform.position;
            if (cameraFollowProxy != null)
            {
                cameraFollowProxy.position = new Vector3(p.x * 0.45f, 1.0f + p.y * 0.25f, p.z);
            }

            if (cameraLookProxy != null)
            {
                cameraLookProxy.position = new Vector3(p.x * 0.35f, 1.4f + p.y * 0.2f, p.z + 7.5f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Running)
            {
                return;
            }

            var obs = other.GetComponentInParent<ObstacleBehavior>();
            if (obs == null || obs.IsConsumed)
            {
                return;
            }

            if (obs.kind == ObstacleKind.Collectible)
            {
                Vector3 burstPos = obs.transform.position;
                obs.ConsumeCollectible();
                GameLoopManager.Instance.AddScore(100, true);
                vfxController?.PlayPickupBurst(burstPos);
                audioController?.PlayPickup();
                return;
            }

            if (IsInvulnerable)
            {
                return;
            }

            obs.Shatter(new Vector3(Random.Range(-3f, 3f), 5f, 10f));
            GrantInvulnerability(1.1f);
            cameraController?.TriggerDamageFeedback();
            vfxController?.PlayDamageBurst(transform.position);
            audioController?.PlayDamage();
            GameLoopManager.Instance.ApplyDamage(1);
        }
    }
}
