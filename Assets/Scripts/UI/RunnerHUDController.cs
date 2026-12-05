using UnityEngine;
using UnityEngine.UI;

namespace ZenlessRunner
{
    /// <summary>
    /// Stylized uGUI HUD controller displaying score, distance, combo, health, parry alert, and run screens.
    /// </summary>
    public class RunnerHUDController : MonoBehaviour
    {
        [Header("Runtime Sources")]
        [SerializeField] private ParryDodgeSystem parrySystem;

        [Header("HUD Elements")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text distanceText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text comboText;
        [SerializeField] private Image parryEnergyFill;
        [SerializeField] private Image[] healthBars;
        [SerializeField] private GameObject parryAlertBanner;
        [SerializeField] private Text perfectSlamText;

        [Header("Overlay Screens")]
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject lostPanel;
        [SerializeField] private Text lostSummaryText;
        [SerializeField] private Button restartButton;

        private float slamTimer;
        private float comboPunchScale = 1f;

        public void ConfigureReferences(
            ParryDodgeSystem parry,
            Text score,
            Text distance,
            Text speed,
            Text combo,
            Image energyFill,
            Image[] hpBars,
            GameObject parryAlert,
            Text perfectSlam,
            GameObject readyRoot,
            Button startBtn,
            GameObject lostRoot,
            Text lostSummary,
            Button restartBtn)
        {
            parrySystem = parry;
            scoreText = score;
            distanceText = distance;
            speedText = speed;
            comboText = combo;
            parryEnergyFill = energyFill;
            healthBars = hpBars;
            parryAlertBanner = parryAlert;
            perfectSlamText = perfectSlam;
            readyPanel = readyRoot;
            startButton = startBtn;
            lostPanel = lostRoot;
            lostSummaryText = lostSummary;
            restartButton = restartBtn;
        }

        private void Start()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(() => GameLoopManager.Instance?.StartRun());
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() => GameLoopManager.Instance?.RestartRun());
            }

            if (GameLoopManager.Instance != null)
            {
                GameLoopManager.Instance.StateChanged += HandleStateChanged;
                GameLoopManager.Instance.StatsChanged += RefreshStats;
                GameLoopManager.Instance.HealthChanged += _ => RefreshStats();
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
        }

        private void OnDestroy()
        {
            if (GameLoopManager.Instance != null)
            {
                GameLoopManager.Instance.StateChanged -= HandleStateChanged;
                GameLoopManager.Instance.StatsChanged -= RefreshStats;
            }

            if (parrySystem != null)
            {
                parrySystem.OnPerfectParry -= HandlePerfectParry;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (parryAlertBanner != null)
            {
                bool showAlert = GameLoopManager.Instance != null
                    && GameLoopManager.Instance.State == RunState.Running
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
            comboPunchScale = 1.45f;
            if (perfectSlamText != null)
            {
                perfectSlamText.text = $"PERFECT PARRY!  +{gainedPoints}";
                perfectSlamText.gameObject.SetActive(true);
                slamTimer = 0.85f;
            }
            RefreshStats();
        }

        private void RefreshStats()
        {
            var g = GameLoopManager.Instance;
            if (g == null)
            {
                return;
            }

            if (scoreText != null)
            {
                scoreText.text = $"SCORE  {g.Score:N0}";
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

            if (parryEnergyFill != null)
            {
                parryEnergyFill.fillAmount = g.ParryEnergy;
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
