using UnityEngine;
using UnityEngine.UI;

namespace ZenlessRunner
{
    /// <summary>
    /// Stylized uGUI HUD controller with smooth score/bar tweens, unscaled hit-flash overlay,
    /// parry warning alert, audio mute toggle, and run state overlays.
    /// </summary>
    public class RunnerHUDController : MonoBehaviour
    {
        [Header("Runtime Sources")]
        [SerializeField] private ParryDodgeSystem parrySystem;
        [SerializeField] private RunnerAudioController audioController;

        [Header("HUD Elements")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text distanceText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text comboText;
        [SerializeField] private Image parryEnergyFill;
        [SerializeField] private Image[] healthBars;
        [SerializeField] private GameObject parryAlertBanner;
        [SerializeField] private Text perfectSlamText;
        [SerializeField] private Image flashOverlay;

        [Header("Overlay & Utility Controls")]
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject lostPanel;
        [SerializeField] private Text lostSummaryText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonLabel;

        public float DisplayedScore => displayedScore;
        public float DisplayedEnergyFill => parryEnergyFill != null ? parryEnergyFill.fillAmount : 0f;

        private float slamTimer;
        private float comboPunchScale = 1f;
        private float displayedScore;
        private float flashTimer;
        private float flashDuration = 0.2f;
        private float flashStartAlpha;
        private Color flashColor = Color.yellow;
        private int lastHealth = -1;

        public void ConfigureReferences(
            ParryDodgeSystem parry,
            RunnerAudioController audio,
            Text score,
            Text distance,
            Text speed,
            Text combo,
            Image energyFill,
            Image[] hpBars,
            GameObject parryAlert,
            Text perfectSlam,
            Image fullFlashOverlay,
            GameObject readyRoot,
            Button startBtn,
            GameObject lostRoot,
            Text lostSummary,
            Button restartBtn,
            Button muteBtn,
            Text muteLabel)
        {
            parrySystem = parry;
            audioController = audio;
            scoreText = score;
            distanceText = distance;
            speedText = speed;
            comboText = combo;
            parryEnergyFill = energyFill;
            healthBars = hpBars;
            parryAlertBanner = parryAlert;
            perfectSlamText = perfectSlam;
            flashOverlay = fullFlashOverlay;
            readyPanel = readyRoot;
            startButton = startBtn;
            lostPanel = lostRoot;
            lostSummaryText = lostSummary;
            restartButton = restartBtn;
            muteButton = muteBtn;
            muteButtonLabel = muteLabel;
        }

        private void Start()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(() =>
                {
                    audioController?.PlayUiClick();
                    GameLoopManager.Instance?.StartRun();
                });
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() =>
                {
                    audioController?.PlayUiClick();
                    GameLoopManager.Instance?.RestartRun();
                });
            }

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(() =>
                {
                    audioController?.PlayUiClick();
                    audioController?.ToggleMute();
                });
            }

            if (audioController != null)
            {
                audioController.MuteChanged += RefreshMuteLabel;
                RefreshMuteLabel(audioController.IsMuted);
            }

            if (GameLoopManager.Instance != null)
            {
                lastHealth = GameLoopManager.Instance.Health;
                GameLoopManager.Instance.StateChanged += HandleStateChanged;
                GameLoopManager.Instance.StatsChanged += RefreshStats;
                GameLoopManager.Instance.HealthChanged += HandleHealthChanged;
                HandleStateChanged(GameLoopManager.Instance.State);
                RefreshStats();
            }

            if (parrySystem != null)
            {
                parrySystem.OnPerfectParry += HandlePerfectParry;
            }

            if (perfectSlamText != null)
            {
                perfectSlamText.gameObject.SetActive(false);
            }

            if (flashOverlay != null)
            {
                flashOverlay.raycastTarget = false;
                flashOverlay.color = new Color(1f, 1f, 0f, 0f);
            }
        }

        private void OnDestroy()
        {
            if (GameLoopManager.Instance != null)
            {
                GameLoopManager.Instance.StateChanged -= HandleStateChanged;
                GameLoopManager.Instance.StatsChanged -= RefreshStats;
                GameLoopManager.Instance.HealthChanged -= HandleHealthChanged;
            }

            if (parrySystem != null)
            {
                parrySystem.OnPerfectParry -= HandlePerfectParry;
            }

            if (audioController != null)
            {
                audioController.MuteChanged -= RefreshMuteLabel;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var g = GameLoopManager.Instance;

            if (g != null)
            {
                if (g.State == RunState.Ready)
                {
                    displayedScore = 0f;
                }
                else
                {
                    displayedScore = Mathf.Lerp(displayedScore, g.Score, 1f - Mathf.Exp(-16f * dt));
                    if (Mathf.Abs(g.Score - displayedScore) < 1f)
                    {
                        displayedScore = g.Score;
                    }
                }

                if (scoreText != null)
                {
                    scoreText.text = $"SCORE  {Mathf.RoundToInt(displayedScore):N0}";
                }

                if (parryEnergyFill != null)
                {
                    parryEnergyFill.fillAmount = Mathf.Lerp(parryEnergyFill.fillAmount, g.ParryEnergy, 1f - Mathf.Exp(-14f * dt));
                }
            }

            if (parryAlertBanner != null)
            {
                bool showAlert = g != null
                    && g.State == RunState.Running
                    && parrySystem != null
                    && parrySystem.IsTargetInParryWindow;
                if (parryAlertBanner.activeSelf != showAlert)
                {
                    parryAlertBanner.SetActive(showAlert);
                }
            }

            if (comboPunchScale > 1f && comboText != null)
            {
                comboPunchScale = Mathf.Lerp(comboPunchScale, 1f, 1f - Mathf.Exp(-12f * dt));
                comboText.transform.localScale = Vector3.one * comboPunchScale;
            }

            if (slamTimer > 0f && perfectSlamText != null)
            {
                slamTimer -= dt;
                float scale = 1f + Mathf.Max(0f, slamTimer - 0.5f) * 0.9f;
                perfectSlamText.transform.localScale = Vector3.one * scale;
                if (slamTimer <= 0f)
                {
                    perfectSlamText.gameObject.SetActive(false);
                }
            }

            if (flashTimer > 0f && flashOverlay != null)
            {
                flashTimer = Mathf.Max(0f, flashTimer - dt);
                float t = 1f - (flashTimer / Mathf.Max(0.01f, flashDuration));
                float outCubic = 1f - Mathf.Pow(1f - t, 3f);
                float alpha = Mathf.Lerp(flashStartAlpha, 0f, outCubic);
                flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
            }
        }

        private void HandleStateChanged(RunState state)
        {
            if (readyPanel != null)
            {
                readyPanel.SetActive(state == RunState.Ready);
            }

            if (lostPanel != null)
            {
                lostPanel.SetActive(state == RunState.Lost);
                if (state == RunState.Lost && lostSummaryText != null && GameLoopManager.Instance != null)
                {
                    var g = GameLoopManager.Instance;
                    lostSummaryText.text = $"SCORE  {g.Score:N0}\nDIST   {g.Distance:F0} m\nMAX COMBO  x{g.MaxCombo}   |   PARRIES  {g.ParryCount}";
                }
            }

            RefreshStats();
        }

        private void HandlePerfectParry(int gainedPoints)
        {
            comboPunchScale = 1.48f;
            if (perfectSlamText != null)
            {
                perfectSlamText.text = $"PERFECT PARRY!  +{gainedPoints}";
                perfectSlamText.gameObject.SetActive(true);
                slamTimer = 0.85f;
            }
            TriggerScreenFlash(new Color(0.85f, 1f, 0f), 0.34f, 0.18f);
            RefreshStats();
        }

        private void HandleHealthChanged(int newHealth)
        {
            if (lastHealth >= 0 && newHealth < lastHealth)
            {
                TriggerScreenFlash(new Color(1f, 0.12f, 0.38f), 0.42f, 0.24f);
            }
            lastHealth = newHealth;
            RefreshStats();
        }

        private void TriggerScreenFlash(Color color, float startAlpha, float duration)
        {
            flashColor = color;
            flashStartAlpha = startAlpha;
            flashDuration = duration;
            flashTimer = duration;
            if (flashOverlay != null)
            {
                flashOverlay.color = new Color(color.r, color.g, color.b, startAlpha);
            }
        }

        private void RefreshMuteLabel(bool muted)
        {
            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = muted ? "[M] AUDIO: OFF" : "[M] AUDIO: ON";
            }
        }

        private void RefreshStats()
        {
            var g = GameLoopManager.Instance;
            if (g == null)
            {
                return;
            }

            if (distanceText != null)
            {
                distanceText.text = $"{g.Distance:0000} m";
            }

            if (speedText != null)
            {
                speedText.text = $"{g.CurrentSpeed:F1} m/s";
            }

            if (comboText != null)
            {
                comboText.text = $"COMBO  x{g.Combo}";
            }

            if (healthBars != null)
            {
                for (int i = 0; i < healthBars.Length; i++)
                {
                    if (healthBars[i] != null)
                    {
                        healthBars[i].color = i < g.Health
                            ? new Color(0.85f, 1f, 0.05f, 1f)
                            : new Color(0.22f, 0.24f, 0.30f, 0.6f);
                    }
                }
            }
        }
    }
}
