using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ZenlessRunner
{
    /// <summary>
    /// 3D dual-pedestal Character Select stage shown during RunState.Ready.
    /// Displays Sunbringer (Humanoid + Mixamo) on the left pedestal and Eous (22-bone Bangboo)
    /// on the right pedestal; supports A/D or mouse click selection before launching the run.
    /// </summary>
    public class CharacterSelectStage : MonoBehaviour
    {
        [Header("3D Stage References")]
        [SerializeField] private GameObject stageRoot;
        [SerializeField] private Transform leftModelPivot;
        [SerializeField] private Transform rightModelPivot;
        [SerializeField] private Renderer leftRingRenderer;
        [SerializeField] private Renderer rightRingRenderer;
        [SerializeField] private Material selectedRingMaterial;
        [SerializeField] private Material unselectedRingMaterial;

        [Header("UI References")]
        [SerializeField] private Button leftSelectButton;
        [SerializeField] private Button rightSelectButton;
        [SerializeField] private Image leftCardHighlight;
        [SerializeField] private Image rightCardHighlight;
        [SerializeField] private Image leftCardImage;
        [SerializeField] private Image rightCardImage;
        [SerializeField] private Sprite selectedCardSprite;
        [SerializeField] private Sprite unselectedCardSprite;
        [SerializeField] private GameObject leftSelectedBadge;
        [SerializeField] private GameObject rightSelectedBadge;
        [SerializeField] private PlayerRunnerController playerController;
        [SerializeField] private RunnerAudioController audioController;

        public int SelectedSlot { get; private set; }

        private readonly Color selectedCardColor = new Color(0.96f, 0.85f, 0f, 1f);
        private readonly Color unselectedCardColor = new Color(0.24f, 0.28f, 0.36f, 0.9f);

        public void ConfigureReferences(
            GameObject root,
            Transform leftPivot,
            Transform rightPivot,
            Renderer leftRing,
            Renderer rightRing,
            Material selRingMat,
            Material unselRingMat,
            Button leftBtn,
            Button rightBtn,
            Image leftHighlight,
            Image rightHighlight,
            PlayerRunnerController player,
            RunnerAudioController audio,
            Image leftBgImg = null,
            Image rightBgImg = null,
            Sprite selCardSprite = null,
            Sprite unselCardSprite = null,
            GameObject leftBadge = null,
            GameObject rightBadge = null)
        {
            stageRoot = root;
            leftModelPivot = leftPivot;
            rightModelPivot = rightPivot;
            leftRingRenderer = leftRing;
            rightRingRenderer = rightRing;
            selectedRingMaterial = selRingMat;
            unselectedRingMaterial = unselRingMat;
            leftSelectButton = leftBtn;
            rightSelectButton = rightBtn;
            leftCardHighlight = leftHighlight;
            rightCardHighlight = rightHighlight;
            leftCardImage = leftBgImg;
            rightCardImage = rightBgImg;
            selectedCardSprite = selCardSprite;
            unselectedCardSprite = unselCardSprite;
            leftSelectedBadge = leftBadge;
            rightSelectedBadge = rightBadge;
            playerController = player;
            audioController = audio;
        }

        private void Start()
        {
            if (leftSelectButton != null)
            {
                leftSelectButton.onClick.AddListener(() => SelectSlot(0, true));
            }
            if (rightSelectButton != null)
            {
                rightSelectButton.onClick.AddListener(() => SelectSlot(1, true));
            }

            if (GameLoopManager.Instance != null)
            {
                GameLoopManager.Instance.StateChanged += HandleRunStateChanged;
                HandleRunStateChanged(GameLoopManager.Instance.State);
            }

            SelectSlot(0, false);
        }

        private void OnDestroy()
        {
            if (GameLoopManager.Instance != null)
            {
                GameLoopManager.Instance.StateChanged -= HandleRunStateChanged;
            }
        }

        private void Update()
        {
            if (GameLoopManager.Instance == null || GameLoopManager.Instance.State != RunState.Ready)
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && rightModelPivot != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                {
                    SelectSlot(0, true);
                }
                else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    SelectSlot(1, true);
                }
            }

            float dt = Time.unscaledDeltaTime;
            float sway = Mathf.Sin(Time.unscaledTime * 1.4f) * 16f;

            if (leftModelPivot != null)
            {
                float targetScale = SelectedSlot == 0 ? 1.08f : 0.92f;
                leftModelPivot.localScale = Vector3.Lerp(leftModelPivot.localScale, Vector3.one * targetScale, 1f - Mathf.Exp(-10f * dt));
                leftModelPivot.localRotation = Quaternion.Euler(0f, SelectedSlot == 0 ? sway : 0f, 0f);
            }

            if (rightModelPivot != null)
            {
                float targetScale = SelectedSlot == 1 ? 1.08f : 0.92f;
                rightModelPivot.localScale = Vector3.Lerp(rightModelPivot.localScale, Vector3.one * targetScale, 1f - Mathf.Exp(-10f * dt));
                rightModelPivot.localRotation = Quaternion.Euler(0f, SelectedSlot == 1 ? sway : 0f, 0f);
            }
        }

        public void SelectSlot(int slot, bool playSound)
        {
            int maxSlot = rightModelPivot != null ? 1 : 0;
            SelectedSlot = Mathf.Clamp(slot, 0, maxSlot);

            if (leftRingRenderer != null)
            {
                leftRingRenderer.sharedMaterial = SelectedSlot == 0 ? selectedRingMaterial : unselectedRingMaterial;
            }
            if (rightRingRenderer != null)
            {
                rightRingRenderer.sharedMaterial = SelectedSlot == 1 ? selectedRingMaterial : unselectedRingMaterial;
            }
            if (leftCardHighlight != null)
            {
                leftCardHighlight.color = SelectedSlot == 0 ? selectedCardColor : unselectedCardColor;
            }
            if (rightCardHighlight != null)
            {
                rightCardHighlight.color = SelectedSlot == 1 ? selectedCardColor : unselectedCardColor;
            }
            if (leftCardImage != null && selectedCardSprite != null && unselectedCardSprite != null)
            {
                leftCardImage.sprite = SelectedSlot == 0 ? selectedCardSprite : unselectedCardSprite;
                leftCardImage.color = Color.white;
            }
            if (rightCardImage != null && selectedCardSprite != null && unselectedCardSprite != null)
            {
                rightCardImage.sprite = SelectedSlot == 1 ? selectedCardSprite : unselectedCardSprite;
                rightCardImage.color = Color.white;
            }
            if (leftSelectedBadge != null)
            {
                leftSelectedBadge.SetActive(SelectedSlot == 0);
            }
            if (rightSelectedBadge != null)
            {
                rightSelectedBadge.SetActive(SelectedSlot == 1);
            }

            playerController?.SelectCharacter(SelectedSlot);

            if (playSound)
            {
                audioController?.PlayUiClick();
            }
        }

        private void HandleRunStateChanged(RunState state)
        {
            bool isReady = state == RunState.Ready;
            if (stageRoot != null)
            {
                stageRoot.SetActive(isReady);
            }
            playerController?.SetVisualVisible(!isReady);
        }
    }
}
