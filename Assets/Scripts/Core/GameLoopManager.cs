using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ZenlessRunner
{
    /// <summary>
    /// High-level run state for the parkour loop.
    /// </summary>
    public enum RunState
    {
        Ready,
        Running,
        Lost
    }

    /// <summary>
    /// Single owner of run state, speed progression, score, combo, health, and restart lifecycle.
    /// </summary>
    public class GameLoopManager : MonoBehaviour
    {
        public static GameLoopManager Instance { get; private set; }

        [Header("Speed Progression")]
        [SerializeField] private float baseSpeed = 16f;
        [SerializeField] private float maxSpeed = 36f;
        [SerializeField] private float speedRampPerSecond = 0.35f;

        [Header("Survival & Scoring")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float distanceScorePerMeter = 10f;

        public RunState State { get; private set; } = RunState.Ready;
        public int Score { get; private set; }
        public float Distance { get; private set; }
        public int Combo { get; private set; } = 1;
        public int MaxCombo { get; private set; } = 1;
        public float CurrentSpeed { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth => maxHealth;
        public int ParryCount { get; private set; }
        public float ParryEnergy { get; private set; }
        public float ElapsedRunTime { get; private set; }

        public event Action<RunState> StateChanged;
        public event Action StatsChanged;
        public event Action<int> ParrySucceeded;
        public event Action<int> HealthChanged;

        private float distanceScoreAccumulator;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RestoreDefaultTimeScale();
            ResetStatsToReady();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            RestoreDefaultTimeScale();
        }

        private void Update()
        {
            var kb = Keyboard.current;

            switch (State)
            {
                case RunState.Ready:
                    if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                    {
                        StartRun();
                    }
                    break;

                case RunState.Running:
                    float dt = Time.deltaTime;
                    ElapsedRunTime += dt;
                    CurrentSpeed = Mathf.Min(maxSpeed, baseSpeed + ElapsedRunTime * speedRampPerSecond);

                    float stepDist = CurrentSpeed * dt;
                    Distance += stepDist;

                    distanceScoreAccumulator += stepDist * distanceScorePerMeter;
                    if (distanceScoreAccumulator >= 1f)
                    {
                        int wholePoints = Mathf.FloorToInt(distanceScoreAccumulator);
                        distanceScoreAccumulator -= wholePoints;
                        Score += wholePoints;
                    }

                    StatsChanged?.Invoke();
                    break;

                case RunState.Lost:
                    if (kb != null && (kb.rKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                    {
                        RestartRun();
                    }
                    break;
            }
        }

        /// <summary>
        /// Transitions from Ready to Running and initializes run stats.
        /// </summary>
        public void StartRun()
        {
            if (State == RunState.Running)
            {
                return;
            }

            RestoreDefaultTimeScale();
            ResetStatsToReady();
            SetState(RunState.Running);
            StatsChanged?.Invoke();
        }

        /// <summary>
        /// Adds score scaled by current combo multiplier.
        /// </summary>
        public void AddScore(int basePoints, bool incrementCombo = true)
        {
            if (State != RunState.Running)
            {
                return;
            }

            if (incrementCombo)
            {
                Combo++;
                if (Combo > MaxCombo)
                {
                    MaxCombo = Combo;
                }
            }

            int gained = basePoints * Mathf.Max(1, Combo);
            Score += gained;
            StatsChanged?.Invoke();
        }

        /// <summary>
        /// Rewards a successful ZZZ-style yellow-flash parry.
        /// </summary>
        public void RegisterParry(int bonusPoints = 500)
        {
            if (State != RunState.Running)
            {
                return;
            }

            ParryCount++;
            Combo += 2;
            if (Combo > MaxCombo)
            {
                MaxCombo = Combo;
            }

            ParryEnergy = Mathf.Clamp01(ParryEnergy + 0.35f);
            int gained = bonusPoints * Mathf.Max(1, Combo);
            Score += gained;

            ParrySucceeded?.Invoke(gained);
            StatsChanged?.Invoke();
        }

        /// <summary>
        /// Applies damage on obstacle impact, resets combo, and ends run at 0 health.
        /// </summary>
        public void ApplyDamage(int amount = 1)
        {
            if (State != RunState.Running)
            {
                return;
            }

            Health = Mathf.Max(0, Health - amount);
            Combo = 1;
            HealthChanged?.Invoke(Health);
            StatsChanged?.Invoke();

            if (Health <= 0)
            {
                Lose();
            }
        }

        /// <summary>
        /// Ends the active run in the Lost state.
        /// </summary>
        public void Lose()
        {
            if (State != RunState.Running)
            {
                return;
            }

            RestoreDefaultTimeScale();
            SetState(RunState.Lost);
        }

        /// <summary>
        /// Restores time scale and reloads the active scene cleanly.
        /// </summary>
        public void RestartRun()
        {
            RestoreDefaultTimeScale();
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex);
        }

        private void ResetStatsToReady()
        {
            Score = 0;
            Distance = 0f;
            Combo = 1;
            MaxCombo = 1;
            CurrentSpeed = baseSpeed;
            Health = maxHealth;
            ParryCount = 0;
            ParryEnergy = 0f;
            ElapsedRunTime = 0f;
            distanceScoreAccumulator = 0f;
        }

        private void SetState(RunState next)
        {
            State = next;
            StateChanged?.Invoke(next);
        }

        public static void RestoreDefaultTimeScale()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }
}
