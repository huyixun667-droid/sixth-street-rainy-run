using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZenlessRunner
{
    /// <summary>
    /// Kinematic 3-lane parkour character controller using Unity's New Input System.
    /// Supports C-key live Bangboo roster swapping, optional Generic rigged Animator,
    /// and a glowing hoverboard + Q-bounce waddle fallback for static models.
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
        [SerializeField] private TripoAssetCatalog assetCatalog;
        [SerializeField] private Material hoverboardTrimMaterial;
        [SerializeField] private Material hoverboardBodyMaterial;
        [SerializeField] private RuntimeAnimatorController riggedAnimatorController;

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
        public int CurrentCharacterIndex { get; private set; }
        public string CurrentCharacterName { get; private set; } = "GULLIVER";
        public bool IsUsingRiggedAnimator { get; private set; }

        public event Action<string> CharacterChanged;

        private BoxCollider bodyCollider;
        private Animator riggedAnimator;
        private float currentX;

        private static readonly int AnimIsRunning = Animator.StringToHash("IsRunning");
        private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int AnimIsSliding = Animator.StringToHash("IsSliding");
        private static readonly int AnimJump = Animator.StringToHash("Jump");
        private static readonly int AnimHit = Animator.StringToHash("Hit");
        private float currentY;
        private float verticalVelocity;
        private float slideTimer;
        private float invulnerableTimer;
        private float jumpBufferTimer;
        private bool fastFalling;
        private float squashY = 1f;
        private float rollAngle;
        private float swapPopScale = 1f;
        private float footstepTimer;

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

            DetectInitialCharacterState();
        }

        public void ConfigureReferences(
            Transform visual,
            Transform followProxy,
            Transform lookProxy,
            ParryDodgeSystem parry,
            RunnerCameraController cam,
            RunnerVfxController vfx,
            RunnerAudioController audio,
            TripoAssetCatalog catalog,
            Material boardTrimMat,
            Material boardBodyMat,
            RuntimeAnimatorController animCtrl)
        {
            visualRoot = visual;
            cameraFollowProxy = followProxy;
            cameraLookProxy = lookProxy;
            parrySystem = parry;
            cameraController = cam;
            vfxController = vfx;
            audioController = audio;
            assetCatalog = catalog;
            hoverboardTrimMaterial = boardTrimMat;
            hoverboardBodyMaterial = boardBodyMat;
            riggedAnimatorController = animCtrl;
            DetectInitialCharacterState();
        }

        private void DetectInitialCharacterState()
        {
            if (assetCatalog != null && assetCatalog.playerRosterNames != null && assetCatalog.playerRosterNames.Length > 0)
            {
                CurrentCharacterName = assetCatalog.playerRosterNames[0];
            }

            if (visualRoot != null)
            {
                riggedAnimator = visualRoot.GetComponentInChildren<Animator>(true);
                IsUsingRiggedAnimator = riggedAnimator != null && riggedAnimator.runtimeAnimatorController != null;
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                SwitchNextCharacter();
            }

            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Running)
            {
                SyncRiggedAnimator(false);
                UpdateIdleVisual(Time.unscaledDeltaTime);
                UpdateCameraProxies();
                return;
            }

            HandleInputs();
            MoveCharacter(Time.deltaTime);
            SyncRiggedAnimator(true);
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
        /// Cycles through available 3D Bangboo models inside VisualRoot live without disrupting physics.
        /// </summary>
        public void SelectCharacter(int idx)
        {
            if (assetCatalog == null || assetCatalog.playerRosterModels == null || assetCatalog.playerRosterModels.Length == 0 || visualRoot == null)
            {
                return;
            }

            RebuildVisualForIndex(idx);
            CharacterChanged?.Invoke(CurrentCharacterName);
        }

        public void SetVisualVisible(bool visible)
        {
            if (visualRoot != null && visualRoot.gameObject.activeSelf != visible)
            {
                visualRoot.gameObject.SetActive(visible);
            }
        }

        public void SwitchNextCharacter()
        {
            if (assetCatalog == null || assetCatalog.playerRosterModels == null || assetCatalog.playerRosterModels.Length == 0 || visualRoot == null)
            {
                return;
            }

            CurrentCharacterIndex = (CurrentCharacterIndex + 1) % assetCatalog.playerRosterModels.Length;
            RebuildVisualForIndex(CurrentCharacterIndex);
            swapPopScale = 1.28f;
            vfxController?.PlayPickupBurst(transform.position);
            audioController?.PlayUiClick();
            CharacterChanged?.Invoke(CurrentCharacterName);
        }

        public void RebuildVisualForIndex(int idx)
        {
            if (visualRoot == null || assetCatalog == null || assetCatalog.playerRosterModels == null || assetCatalog.playerRosterModels.Length == 0)
            {
                return;
            }

            idx = Mathf.Clamp(idx, 0, assetCatalog.playerRosterModels.Length - 1);
            CurrentCharacterIndex = idx;

            for (int i = visualRoot.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                {
                    Destroy(visualRoot.GetChild(i).gameObject);
                }
                else
                {
                    DestroyImmediate(visualRoot.GetChild(i).gameObject);
                }
            }

            CurrentCharacterName = (assetCatalog.playerRosterNames != null && idx < assetCatalog.playerRosterNames.Length)
                ? assetCatalog.playerRosterNames[idx]
                : $"AGENT_{idx + 1}";

            bool useHumanoid = string.Equals(CurrentCharacterName, "SUNBRINGER", StringComparison.OrdinalIgnoreCase)
                && assetCatalog.humanoidPlayerModel != null;
            bool useRig = string.Equals(CurrentCharacterName, "EOUS", StringComparison.OrdinalIgnoreCase)
                && assetCatalog.useRiggedPlayer && assetCatalog.playerRiggedModel != null;

            GameObject prefab = useHumanoid
                ? assetCatalog.humanoidPlayerModel
                : (useRig ? assetCatalog.playerRiggedModel : assetCatalog.playerRosterModels[idx]);

            if (prefab == null)
            {
                return;
            }

            if (useHumanoid)
            {
                var inst = TripoAssetCatalog.TryInstantiateNormalized(
                    prefab,
                    visualRoot,
                    new Vector3(1.45f, 2.35f, 1.45f),
                    assetCatalog.humanoidYawOffset);

                var humanCtrl = assetCatalog.humanoidAnimatorController != null
                    ? assetCatalog.humanoidAnimatorController
                    : riggedAnimatorController;

                if (inst != null && humanCtrl != null)
                {
                    GameObject animTarget = inst.transform.childCount > 0 ? inst.transform.GetChild(0).gameObject : inst;
                    var anim = animTarget.GetComponent<Animator>();
                    if (anim == null) anim = animTarget.AddComponent<Animator>();
                    anim.runtimeAnimatorController = humanCtrl;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    riggedAnimator = anim;
                }
                else
                {
                    riggedAnimator = null;
                }
                IsUsingRiggedAnimator = riggedAnimator != null;
            }
            else if (useRig)
            {
                var inst = TripoAssetCatalog.TryInstantiateNormalized(
                    prefab,
                    visualRoot,
                    new Vector3(1.68f, 2.38f, 1.68f),
                    assetCatalog.playerYawOffset);

                if (inst != null && riggedAnimatorController != null)
                {
                    GameObject animTarget = inst.transform.childCount > 0 ? inst.transform.GetChild(0).gameObject : inst;
                    var anim = animTarget.GetComponent<Animator>();
                    if (anim == null) anim = animTarget.AddComponent<Animator>();
                    anim.runtimeAnimatorController = riggedAnimatorController;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    riggedAnimator = anim;
                }
                else
                {
                    riggedAnimator = null;
                }
                IsUsingRiggedAnimator = riggedAnimator != null;
            }
            else
            {
                riggedAnimator = null;
                // Static Bangboo riding a glowing neon hoverboard
                BuildHoverboardVisual(visualRoot, hoverboardBodyMaterial, hoverboardTrimMaterial);
                var standAnchor = new GameObject("BangbooStandAnchor");
                standAnchor.transform.SetParent(visualRoot, false);
                standAnchor.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                TripoAssetCatalog.TryInstantiateNormalized(
                    prefab,
                    standAnchor.transform,
                    new Vector3(1.05f, 1.56f, 1.05f),
                    assetCatalog.playerYawOffset);
                IsUsingRiggedAnimator = false;
            }
        }

        public static void BuildHoverboardVisual(Transform parent, Material bodyMat, Material trimMat)
        {
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "NeonHoverboard";
            deck.transform.SetParent(parent, false);
            deck.transform.localPosition = new Vector3(0f, 0.11f, 0.04f);
            deck.transform.localScale = new Vector3(0.68f, 0.08f, 1.24f);
            var c1 = deck.GetComponent<Collider>();
            if (c1 != null)
            {
                if (Application.isPlaying) Destroy(c1); else DestroyImmediate(c1);
            }
            if (bodyMat != null) deck.GetComponent<Renderer>().sharedMaterial = bodyMat;

            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "NeonHoverboardTrim";
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = new Vector3(0f, 0.105f, 0.04f);
            rail.transform.localScale = new Vector3(0.74f, 0.05f, 1.12f);
            var c2 = rail.GetComponent<Collider>();
            if (c2 != null)
            {
                if (Application.isPlaying) Destroy(c2); else DestroyImmediate(c2);
            }
            if (trimMat != null) rail.GetComponent<Renderer>().sharedMaterial = trimMat;
        }

        public void TriggerLaneChange(int delta)
        {
            int prev = CurrentLane;
            CurrentLane = Mathf.Clamp(CurrentLane + delta, -1, 1);
            if (CurrentLane != prev)
            {
                audioController?.PlayLaneWhoosh();
            }
        }

        public void TriggerJump()
        {
            jumpBufferTimer = 0.14f;
        }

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
            footstepTimer = 0.08f;
            parrySystem?.TryTriggerExtremeAction(true);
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
                footstepTimer = 0.08f;
                if (IsUsingRiggedAnimator && riggedAnimator != null)
                {
                    riggedAnimator.SetTrigger(AnimJump);
                }
                parrySystem?.TryTriggerExtremeAction(false);
                audioController?.PlayJump();
                vfxController?.PlayLandingPuff(transform.position);
            }

            if (IsSliding)
            {
                slideTimer -= dt;
                if (slideTimer <= 0f)
                {
                    EndSlide();
                }
            }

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

            float targetX = CurrentLane * laneWidth;
            float prevX = currentX;
            currentX = Mathf.Lerp(currentX, targetX, 1f - Mathf.Exp(-laneSwitchSpeed * dt));
            float lateralVel = dt > 0.0001f ? (currentX - prevX) / dt : 0f;
            rollAngle = Mathf.Lerp(rollAngle, Mathf.Clamp(-lateralVel * 1.4f, -maxTiltDegrees, maxTiltDegrees), 1f - Mathf.Exp(-18f * dt));

            float nextZ = transform.position.z + GameLoopManager.Instance.CurrentSpeed * dt;
            transform.position = new Vector3(currentX, currentY, nextZ);

            if (IsGrounded && !IsSliding)
            {
                footstepTimer -= dt;
                if (footstepTimer <= 0f)
                {
                    audioController?.PlayFootstep();
                    float spd = Mathf.Max(12f, GameLoopManager.Instance.CurrentSpeed);
                    footstepTimer = Mathf.Clamp(0.29f * (16f / spd), 0.16f, 0.29f);
                }
            }
        }

        private void SyncRiggedAnimator(bool isRunning)
        {
            if (!IsUsingRiggedAnimator || riggedAnimator == null || !riggedAnimator.isActiveAndEnabled)
            {
                return;
            }

            riggedAnimator.SetBool(AnimIsRunning, isRunning);
            riggedAnimator.SetBool(AnimIsGrounded, IsGrounded);
            riggedAnimator.SetBool(AnimIsSliding, IsSliding);
        }

        private void UpdateIdleVisual(float dt)
        {
            if (visualRoot == null) return;
            swapPopScale = Mathf.Lerp(swapPopScale, 1f, 1f - Mathf.Exp(-14f * dt));
            float idleBob = IsUsingRiggedAnimator ? 0f : Mathf.Sin(Time.unscaledTime * 3.2f) * 0.04f;
            visualRoot.localPosition = new Vector3(0f, idleBob, 0f);
            visualRoot.localScale = Vector3.one * swapPopScale;
            visualRoot.localRotation = Quaternion.identity;
        }

        private void UpdateVisualPresentation(float dt)
        {
            if (visualRoot == null)
            {
                return;
            }

            swapPopScale = Mathf.Lerp(swapPopScale, 1f, 1f - Mathf.Exp(-14f * dt));

            if (IsUsingRiggedAnimator)
            {
                squashY = Mathf.Lerp(squashY, 1.0f, 1f - Mathf.Exp(-14f * dt));
                float rigY = IsSliding ? 1.0f : Mathf.Clamp(squashY, 0.84f, 1.18f);
                float rigXZ = Mathf.Sqrt(1f / rigY);
                visualRoot.localScale = new Vector3(rigXZ, rigY, rigXZ) * swapPopScale;
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, rollAngle * 0.4f);
            }
            else
            {
                float targetSquash = IsSliding ? 0.48f : 1.0f;
                squashY = Mathf.Lerp(squashY, targetSquash, 1f - Mathf.Exp(-16f * dt));
                float xzCompensate = Mathf.Sqrt(1f / Mathf.Max(0.4f, squashY));
                visualRoot.localScale = new Vector3(xzCompensate, squashY, xzCompensate) * swapPopScale;

                // Lively Q-bounce hover/waddle when using static hoverboard Bangboo
                float bounceY = 0f;
                float waddleZ = 0f;
                if (IsGrounded && !IsSliding)
                {
                    bounceY = Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.075f;
                    waddleZ = Mathf.Sin(Time.time * 12f) * 4.5f;
                }

                visualRoot.localPosition = new Vector3(0f, bounceY, 0f);
                float forwardLean = IsSliding ? -16f : 8f;
                visualRoot.localRotation = Quaternion.Euler(forwardLean, 0f, rollAngle + waddleZ);
            }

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

            obs.Shatter(new Vector3(UnityEngine.Random.Range(-3f, 3f), 5f, 10f));
            GrantInvulnerability(1.1f);
            if (IsUsingRiggedAnimator && riggedAnimator != null)
            {
                riggedAnimator.SetTrigger(AnimHit);
            }
            cameraController?.TriggerDamageFeedback();
            vfxController?.PlayDamageBurst(transform.position);
            audioController?.PlayDamage();
            GameLoopManager.Instance.ApplyDamage(1);
        }
    }
}
