using System;
using UnityEngine;

public class PracticeRunDirector : HaiMonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private PracticeSurvivalTimer survivalTimer;

    [SerializeField]
    private PracticeGameStateController gameStateController;

    [SerializeField]
    private PracticeEnemySpawner enemySpawner;

    [SerializeField]
    private PracticeFinalBossController bossController;

    [SerializeField]
    private PracticePlayerKillCounter killCounter;

    [Header("Multi-Wave & Flow Settings")]
    [Tooltip("Enable multi-wave flow: Wave 1 -> Mid-Boss (single phase) -> Wave 2 -> Final Boss (multi-phase).")]
    [SerializeField]
    private bool enableMultiWave = true;

    [Tooltip("Wave 1 survival duration in seconds before the Mid-Boss spawns.")]
    [SerializeField, Min(10f)]
    private float wave1SurvivalDuration = 120f;

    [Tooltip("Health multiplier for the Wave 1 Mid-Boss (single health bar).")]
    [SerializeField, Min(0.2f)]
    private float midBossHealthMultiplier = 0.6f;

    [Tooltip("Wave 2 survival duration in seconds before the Final Boss spawns.")]
    [SerializeField, Min(10f)]
    private float wave2SurvivalDuration = 150f;

    [Tooltip("Health multiplier for the Wave 2 Final Boss.")]
    [SerializeField, Min(0.2f)]
    private float finalBossHealthMultiplier = 1.2f;

    [Tooltip("Maximum phase index for the Final Boss (1 = 2 phases [0..1], 2 = 3 phases [0..2]).")]
    [SerializeField, Range(0, 3)]
    private int finalBossMaxPhaseIndex = 2;

    [Header("Dynamic Wave Events (Elite & Ambush Swarm)")]
    [SerializeField]
    private bool enableDynamicWaveEvents = true;

    [SerializeField, Range(6, 36)]
    private int wave1AmbushCount = 14;

    [SerializeField, Range(8, 48)]
    private int wave2AmbushCount = 22;

    [SerializeField, Min(4f)]
    private float ambushRingRadius = 7.5f;

    private PracticeRunPhase currentPhase;
    public event Action<PracticeRunPhase> RunPhaseChanged;
    public event Action<int> WaveChanged;

    public PracticeRunPhase CurrentPhase => currentPhase;
    public bool IsBossPhase => currentPhase == PracticeRunPhase.BossFight;
    public int CurrentWaveIndex => currentWaveIndex;

    private int currentWaveIndex = 1;
    private float currentWaveStartTime = 0f;
    private bool waveBossTriggered;
    private bool victoryRequested;
    private bool victoryPending;

    // Per-wave event trigger guards (each fires at most once per wave).
    private bool waveElite1Spawned;
    private bool waveAmbushTriggered;
    private bool waveElite2Spawned;

    public float RunDuration => CurrentWaveTargetDuration;

    public float CurrentWaveTargetDuration
    {
        get
        {
            if (!enableMultiWave)
            {
                return wave1SurvivalDuration + wave2SurvivalDuration;
            }

            return currentWaveIndex == 1 ? wave1SurvivalDuration : wave2SurvivalDuration;
        }
    }

    public float RemainingTime
    {
        get
        {
            if (currentPhase == PracticeRunPhase.BossFight || currentPhase == PracticeRunPhase.Completed)
            {
                return 0f;
            }

            if (survivalTimer == null)
            {
                return CurrentWaveTargetDuration;
            }

            float waveElapsed = survivalTimer.ElapsedTime - currentWaveStartTime;
            return Mathf.Max(0f, CurrentWaveTargetDuration - waveElapsed);
        }
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        ResolveReferences();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ResolveReferences();

        SubscribeBossEvents();
        SubscribeGameStateEvents();

        currentWaveIndex = 1;
        currentWaveStartTime = 0f;
        waveBossTriggered = false;
        victoryRequested = false;
        victoryPending = false;
        ResetWaveEventFlags();

        SetRunPhase(PracticeRunPhase.Survival);
    }

    protected override void OnDisable()
    {
        UnsubscribeBossEvents();
        UnsubscribeGameStateEvents();

        base.OnDisable();
    }

    protected override void Start()
    {
        base.Start();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"{name}: Run Director started. MultiWave = {enableMultiWave}, " +
            $"Wave 1 = {wave1SurvivalDuration}s, Wave 2 = {wave2SurvivalDuration}s.",
            this
        );
#endif
    }

    private void Update()
    {
        CheckRunProgress();
    }

    private void ResetWaveEventFlags()
    {
        waveElite1Spawned = false;
        waveAmbushTriggered = false;
        waveElite2Spawned = false;
    }

    private void ResolveReferences()
    {
        if (survivalTimer == null)
        {
            survivalTimer = FindFirstObjectByType<PracticeSurvivalTimer>();
        }

        if (gameStateController == null)
        {
            gameStateController = FindFirstObjectByType<PracticeGameStateController>();
        }

        if (enemySpawner == null)
        {
            enemySpawner = FindFirstObjectByType<PracticeEnemySpawner>();
        }

        if (bossController == null)
        {
            bossController = FindFirstObjectByType<PracticeFinalBossController>();
        }

        if (killCounter == null)
        {
            killCounter = FindFirstObjectByType<PracticePlayerKillCounter>();
        }
    }

    private void SubscribeGameStateEvents()
    {
        if (gameStateController == null) return;
        gameStateController.StateChanged -= HandleGameStateChanged;
        gameStateController.StateChanged += HandleGameStateChanged;
    }

    private void UnsubscribeGameStateEvents()
    {
        if (gameStateController == null) return;
        gameStateController.StateChanged -= HandleGameStateChanged;
    }

    private void HandleGameStateChanged(PracticeGameStates newState)
    {
        if (!victoryPending || newState != PracticeGameStates.Running)
        {
            return;
        }

        victoryPending = false;
        RequestVictory();
    }

    private void CheckRunProgress()
    {
        if (survivalTimer == null || gameStateController == null)
        {
            return;
        }

        if (!gameStateController.IsRunning)
        {
            return;
        }

        if (currentPhase != PracticeRunPhase.Survival || waveBossTriggered)
        {
            return;
        }

        float currentWaveElapsed = survivalTimer.ElapsedTime - currentWaveStartTime;
        float targetDuration = CurrentWaveTargetDuration;

        if (enableDynamicWaveEvents && targetDuration > 15f)
        {
            EvaluateDynamicWaveEvents(currentWaveElapsed, targetDuration);
        }

        if (currentWaveIndex == 1 && enableMultiWave)
        {
            if (currentWaveElapsed >= wave1SurvivalDuration)
            {
                StartMidBossPhase();
            }
        }
        else
        {
            if (currentWaveElapsed >= targetDuration)
            {
                StartFinalBossPhase();
            }
        }
    }

    private void EvaluateDynamicWaveEvents(float waveElapsed, float waveDuration)
    {
        if (enemySpawner == null) return;

        float progressRatio = waveElapsed / waveDuration;

        // 35% wave progress: spawn first Elite enemy.
        if (!waveElite1Spawned && progressRatio >= 0.35f)
        {
            waveElite1Spawned = true;
            enemySpawner.SpawnEliteEnemy();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"<color=#FF9100><b>[Wave {currentWaveIndex} Event]</b></color> ELITE ENEMY SPAWNED!", this);
#endif
        }

        // 60% wave progress: trigger 360-degree ambush ring swarm.
        if (!waveAmbushTriggered && progressRatio >= 0.60f)
        {
            waveAmbushTriggered = true;
            int ambushCount = currentWaveIndex == 1 ? wave1AmbushCount : wave2AmbushCount;
            int spawned = enemySpawner.SpawnAmbushRing(ambushCount, ambushRingRadius);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(
                $"<color=#FF1744><b>[Wave {currentWaveIndex} Event]</b></color> AMBUSH SWARM! {spawned} enemies surrounding the player.",
                this
            );
#endif
        }

        // 80% wave progress: spawn late-wave Elite reinforcement before the Boss.
        if (!waveElite2Spawned && progressRatio >= 0.80f)
        {
            waveElite2Spawned = true;
            enemySpawner.SpawnEliteEnemy();
            if (currentWaveIndex >= 2)
            {
                // Spawn a second Elite on Wave 2 to ramp up pre-boss pressure.
                enemySpawner.SpawnEliteEnemy();
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"<color=#FF9100><b>[Wave {currentWaveIndex} Event]</b></color> ELITE REINFORCEMENT SPAWNED!", this);
#endif
        }
    }

    protected void StartMidBossPhase()
    {
        if (waveBossTriggered) return;
        waveBossTriggered = true;

        if (enemySpawner != null)
        {
            enemySpawner.SetSpawningEnabled(false);
            enemySpawner.RemoveDestroyedEnemies();
        }

        if (bossController == null)
        {
            Debug.LogError($"{name}: PracticeFinalBossController not found.", this);
            return;
        }

        bool spawnedSuccessfully = bossController.SpawnBossEncounter(
            bossTitle: "MID-BOSS",
            healthMultiplier: midBossHealthMultiplier,
            allowedMaxPhaseIndex: 0
        );

        if (!spawnedSuccessfully)
        {
            Debug.LogWarning($"{name}: Failed to spawn Mid-Boss. Advancing to Wave 2.", this);
            TransitionToWave2();
            return;
        }

        SetRunPhase(PracticeRunPhase.BossFight);
    }

    protected void StartFinalBossPhase()
    {
        if (waveBossTriggered) return;
        waveBossTriggered = true;

        if (enemySpawner != null)
        {
            enemySpawner.SetSpawningEnabled(false);
            enemySpawner.RemoveDestroyedEnemies();
        }

        if (bossController == null)
        {
            Debug.LogError($"{name}: PracticeFinalBossController not found.", this);
            return;
        }

        bool spawnedSuccessfully = bossController.SpawnBossEncounter(
            bossTitle: "FINAL BOSS",
            healthMultiplier: finalBossHealthMultiplier,
            allowedMaxPhaseIndex: finalBossMaxPhaseIndex
        );

        if (!spawnedSuccessfully)
        {
            Debug.LogWarning($"{name}: Failed to start Final Boss phase. Proceeding to Victory.", this);
            RequestVictory();
            return;
        }

        SetRunPhase(PracticeRunPhase.BossFight);
    }

    private void SubscribeBossEvents()
    {
        if (bossController == null) return;
        bossController.BossDefeated -= HandleBossDefeated;
        bossController.BossDefeated += HandleBossDefeated;
    }

    private void UnsubscribeBossEvents()
    {
        if (bossController == null) return;
        bossController.BossDefeated -= HandleBossDefeated;
    }

    protected void HandleBossDefeated()
    {
        if (currentPhase != PracticeRunPhase.BossFight) return;
        if (gameStateController == null) return;
        if (gameStateController.IsGameOver) return;

        if (killCounter == null)
        {
            killCounter = FindFirstObjectByType<PracticePlayerKillCounter>();
        }
        killCounter?.RegisterKill(isBossKill: true);

        if (currentWaveIndex == 1 && enableMultiWave)
        {
            TransitionToWave2();
            return;
        }

        SetRunPhase(PracticeRunPhase.Completed);

        if (!gameStateController.IsRunning)
        {
            victoryPending = true;
            return;
        }

        RequestVictory();
    }

    private void TransitionToWave2()
    {
        currentWaveIndex = 2;
        currentWaveStartTime = survivalTimer != null ? survivalTimer.ElapsedTime : 0f;
        waveBossTriggered = false;
        ResetWaveEventFlags();

        if (enemySpawner != null)
        {
            enemySpawner.SetSpawningEnabled(true);
        }

        killCounter?.ResetBossKillCountedFlag();
        SetRunPhase(PracticeRunPhase.Survival);
        WaveChanged?.Invoke(currentWaveIndex);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"<color=#4CAF50><b>[Run Director]</b></color> MID-BOSS DEFEATED! " +
            $"Entering WAVE 2: survive {wave2SurvivalDuration}s before the Final Boss.",
            this
        );
#endif
    }

    protected void RequestVictory()
    {
        if (victoryRequested) return;

        if (gameStateController == null)
        {
            Debug.LogError($"{name}: PracticeGameStateController not found.", this);
            return;
        }

        victoryRequested = true;

        bool victoryStarted = gameStateController.RequestVictory();
        if (!victoryStarted && !gameStateController.IsVictory)
        {
            Debug.LogWarning($"{name}: Victory request was rejected.", this);
        }
    }

    private void SetRunPhase(PracticeRunPhase newPhase)
    {
        if (currentPhase == newPhase) return;

        currentPhase = newPhase;
        RunPhaseChanged?.Invoke(currentPhase);
    }
}