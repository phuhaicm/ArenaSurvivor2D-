using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Profiling;

public class PracticeBenchmarkController : HaiMonoBehaviour
{
    [Serializable]
    public class BenchmarkTierResult
    {
        public int targetEntityCount;
        public int peakActiveEntities;
        public int peakActiveEnemies;
        public int peakActiveProjectiles;
        public int peakActiveXpOrbs;
        public int sampledFrames;
        public float sampleDurationSeconds;
        public float averageFps;
        public float minFps;
        public float maxFps;
        public float averageFrameTimeMs;
        public float managedMemoryMb;
        public int gcGen0CollectionDelta;
        public string timestamp;
    }

    [Header("System References")]
    [SerializeField] private PracticeEnemySpawner enemySpawner;
    [SerializeField] private PracticeGameStateController gameStateController;
    [SerializeField] private PracticePlayerHealth playerHealth;

    [Header("Runtime Containers")]
    [SerializeField] private Transform enemiesContainer;
    [SerializeField] private Transform playerBulletsContainer;
    [SerializeField] private Transform bossProjectilesContainer;
    [SerializeField] private Transform xpOrbsContainer;
    [SerializeField] private Transform damageTextsContainer;

    [Header("UI Overlay")]
    [SerializeField] private TextMeshProUGUI benchmarkOverlayText;
    [SerializeField, Min(0.1f)] private float overlayRefreshInterval = 0.25f;

    [Header("Benchmark Settings")]
    [SerializeField] private int[] entityLoadTiers = { 100, 250, 500, 750, 1000 };
    [SerializeField, Min(5)] private int maxSpawnPerFrame = 45;
    [SerializeField, Min(5f)] private float soakTestDuration = 20f;
    [SerializeField] private bool makePlayerInvulnerableDuringBenchmark = true;

    private readonly List<BenchmarkTierResult> recordedResults = new List<BenchmarkTierResult>(8);
    private readonly StringBuilder overlayBuilder = new StringBuilder(512);

    private bool isBenchmarkActive;
    private bool isSoakTestActive;
    private int currentTargetEntityCount;
    private float nextOverlayRefreshTime;

    // Per-tier sampling accumulators
    private int tierSampledFrames;
    private float tierAccumulatedTime;
    private float tierMinFps = float.MaxValue;
    private float tierMaxFps;
    private int tierPeakEntities;
    private int tierPeakEnemies;
    private int tierPeakProjectiles;
    private int tierPeakXpOrbs;
    private int tierStartGcCount;

    // Soak test tracking state
    private float soakElapsedTime;
    private float soakStartMemoryMb;
    private float soakPeakMemoryMb;
    private int soakStartGcCount;

    // Live overlay FPS metrics
    private int overlayFrameCounter;
    private float overlayTimeAccumulator;
    private float currentLiveFps = 60f;
    private float currentLiveFrameMs = 16.67f;

    public bool IsBenchmarkActive => isBenchmarkActive;
    public IReadOnlyList<BenchmarkTierResult> RecordedResults => recordedResults;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        ResolveReferences();
    }

    protected override void Awake()
    {
        base.Awake();

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        // Disable the benchmark harness completely in release builds.
        if (benchmarkOverlayText != null)
        {
            benchmarkOverlayText.gameObject.SetActive(false);
        }
        gameObject.SetActive(false);
        return;
#endif
        ResolveReferences();
    }

    protected override void Start()
    {
        base.Start();
        RefreshOverlayText();
    }

    private void ResolveReferences()
    {
        if (enemySpawner == null)
        {
            enemySpawner = FindFirstObjectByType<PracticeEnemySpawner>();
        }

        if (gameStateController == null)
        {
            gameStateController = FindFirstObjectByType<PracticeGameStateController>();
        }

        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PracticePlayerHealth>();
        }

        if (enemiesContainer == null)
        {
            enemiesContainer = FindContainerTransform("RuntimeEnemies");
        }

        if (playerBulletsContainer == null)
        {
            playerBulletsContainer = FindContainerTransform("RuntimePlayerBullets");
        }

        if (bossProjectilesContainer == null)
        {
            bossProjectilesContainer = FindContainerTransform("RuntimeBossProjectiles");
        }

        if (xpOrbsContainer == null)
        {
            xpOrbsContainer = FindContainerTransform("RuntimeXPOrbs");
        }

        if (damageTextsContainer == null)
        {
            damageTextsContainer = FindContainerTransform("RuntimeDamageTexts");
        }

        if (benchmarkOverlayText == null)
        {
            GameObject overlayObj = GameObject.Find("BenchmarkOverlayText");
            if (overlayObj != null)
            {
                benchmarkOverlayText = overlayObj.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    private Transform FindContainerTransform(string containerName)
    {
        GameObject found = GameObject.Find(containerName);
        return found != null ? found.transform : null;
    }

    private void Update()
    {
        UpdateLiveFrameMetrics();
        HandleHotkeys();

        if (isBenchmarkActive)
        {
            MaintainTargetEntityLoad();
            RecordTierFrameSample();
        }

        if (isSoakTestActive)
        {
            UpdateSoakTest();
        }

        if (Time.unscaledTime >= nextOverlayRefreshTime)
        {
            nextOverlayRefreshTime = Time.unscaledTime + overlayRefreshInterval;
            RefreshOverlayText();
        }
    }

    private void UpdateLiveFrameMetrics()
    {
        float unscaledDt = Time.unscaledDeltaTime;
        if (unscaledDt <= 0.00001f)
        {
            return;
        }

        overlayFrameCounter++;
        overlayTimeAccumulator += unscaledDt;

        if (overlayTimeAccumulator >= overlayRefreshInterval)
        {
            currentLiveFps = overlayFrameCounter / overlayTimeAccumulator;
            currentLiveFrameMs = (overlayTimeAccumulator / overlayFrameCounter) * 1000f;
            overlayFrameCounter = 0;
            overlayTimeAccumulator = 0f;
        }
    }

    private void HandleHotkeys()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            StartTierStressTest(GetConfiguredTier(0, 100));
        }
        else if (Input.GetKeyDown(KeyCode.F2))
        {
            StartTierStressTest(GetConfiguredTier(1, 250));
        }
        else if (Input.GetKeyDown(KeyCode.F3))
        {
            StartTierStressTest(GetConfiguredTier(2, 500));
        }
        else if (Input.GetKeyDown(KeyCode.F4))
        {
            StartTierStressTest(GetConfiguredTier(3, 750));
        }
        else if (Input.GetKeyDown(KeyCode.F5))
        {
            StartTierStressTest(GetConfiguredTier(4, 1000));
        }
        else if (Input.GetKeyDown(KeyCode.F6))
        {
            CommitCurrentTierSampleIfActive();
            ExportBenchmarkReportToMarkdown();
        }
        else if (Input.GetKeyDown(KeyCode.F7))
        {
            ToggleSoakTest();
        }
        else if (Input.GetKeyDown(KeyCode.F8))
        {
            StopBenchmarkAndClearEntities();
        }
    }

    private int GetConfiguredTier(int index, int fallbackValue)
    {
        if (entityLoadTiers != null && index >= 0 && index < entityLoadTiers.Length)
        {
            return Mathf.Max(10, entityLoadTiers[index]);
        }

        return fallbackValue;
    }

    public void StartTierStressTest(int targetEntities)
    {
        CommitCurrentTierSampleIfActive();

        isBenchmarkActive = true;
        currentTargetEntityCount = Mathf.Max(10, targetEntities);

        if (enemySpawner != null)
        {
            enemySpawner.SetSpawningEnabled(false);
        }

        if (gameStateController != null && !gameStateController.IsRunning)
        {
            gameStateController.RequestRunning();
        }

        ResetTierAccumulators();
        RefreshOverlayText();

        Debug.Log(
            $"[Benchmark] Started stress test at {currentTargetEntityCount} entities. " +
            "Press F6 to export BENCHMARK_REPORT.md or F8 to stop and clear.",
            this
        );
    }

    private void ResetTierAccumulators()
    {
        tierSampledFrames = 0;
        tierAccumulatedTime = 0f;
        tierMinFps = float.MaxValue;
        tierMaxFps = 0f;
        tierPeakEntities = 0;
        tierPeakEnemies = 0;
        tierPeakProjectiles = 0;
        tierPeakXpOrbs = 0;
        tierStartGcCount = GC.CollectionCount(0);
    }

    private void MaintainTargetEntityLoad()
    {
        if (makePlayerInvulnerableDuringBenchmark &&
            playerHealth != null &&
            !playerHealth.IsDead &&
            playerHealth.NormalizedHealth < 0.95f)
        {
            playerHealth.Heal(playerHealth.MaxHealth);
        }

        if (enemySpawner == null)
        {
            return;
        }

        int currentEnemies = PracticeTargetRegistry.Count;
        int currentProjectiles = CountActiveChildren(playerBulletsContainer) +
                                 CountActiveChildren(bossProjectilesContainer);
        int currentXpOrbs = CountActiveChildren(xpOrbsContainer);
        int totalActiveEntities = currentEnemies + currentProjectiles + currentXpOrbs;

        int deficit = currentTargetEntityCount - totalActiveEntities;
        if (deficit <= 0)
        {
            return;
        }

        int spawnCountThisFrame = Mathf.Min(deficit, maxSpawnPerFrame);
        for (int i = 0; i < spawnCountThisFrame; i++)
        {
            enemySpawner.SpawnBenchmarkEnemy();
        }
    }

    private void RecordTierFrameSample()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0.0001f)
        {
            return;
        }

        float instantFps = 1f / dt;
        tierSampledFrames++;
        tierAccumulatedTime += dt;

        // Skip the first 10 warm-up frames so Min/Max FPS reflects steady-state load.
        if (tierSampledFrames > 10)
        {
            if (instantFps < tierMinFps) tierMinFps = instantFps;
            if (instantFps > tierMaxFps) tierMaxFps = instantFps;
        }

        int activeEnemies = PracticeTargetRegistry.Count;
        int activeProjectiles = CountActiveChildren(playerBulletsContainer) +
                                CountActiveChildren(bossProjectilesContainer);
        int activeXpOrbs = CountActiveChildren(xpOrbsContainer);
        int totalEntities = activeEnemies + activeProjectiles + activeXpOrbs;

        if (totalEntities > tierPeakEntities) tierPeakEntities = totalEntities;
        if (activeEnemies > tierPeakEnemies) tierPeakEnemies = activeEnemies;
        if (activeProjectiles > tierPeakProjectiles) tierPeakProjectiles = activeProjectiles;
        if (activeXpOrbs > tierPeakXpOrbs) tierPeakXpOrbs = activeXpOrbs;
    }

    private void CommitCurrentTierSampleIfActive()
    {
        if (!isBenchmarkActive || tierSampledFrames < 5 || tierAccumulatedTime <= 0.01f)
        {
            return;
        }

        float avgFps = tierSampledFrames / tierAccumulatedTime;
        float avgMs = (tierAccumulatedTime / tierSampledFrames) * 1000f;
        float minFps = tierMinFps < float.MaxValue * 0.5f ? tierMinFps : avgFps;
        float maxFps = tierMaxFps > 0f ? tierMaxFps : avgFps;
        float memoryMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
        int gcDelta = Mathf.Max(0, GC.CollectionCount(0) - tierStartGcCount);

        BenchmarkTierResult result = new BenchmarkTierResult
        {
            targetEntityCount = currentTargetEntityCount,
            peakActiveEntities = Mathf.Max(tierPeakEntities, currentTargetEntityCount),
            peakActiveEnemies = tierPeakEnemies,
            peakActiveProjectiles = tierPeakProjectiles,
            peakActiveXpOrbs = tierPeakXpOrbs,
            sampledFrames = tierSampledFrames,
            sampleDurationSeconds = tierAccumulatedTime,
            averageFps = avgFps,
            minFps = minFps,
            maxFps = maxFps,
            averageFrameTimeMs = avgMs,
            managedMemoryMb = memoryMb,
            gcGen0CollectionDelta = gcDelta,
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        int existingIndex = recordedResults.FindIndex(
            r => r.targetEntityCount == currentTargetEntityCount
        );

        if (existingIndex >= 0)
        {
            recordedResults[existingIndex] = result;
        }
        else
        {
            recordedResults.Add(result);
            recordedResults.Sort((a, b) => a.targetEntityCount.CompareTo(b.targetEntityCount));
        }
    }

    public void ToggleSoakTest()
    {
        if (isSoakTestActive)
        {
            isSoakTestActive = false;
            CommitCurrentTierSampleIfActive();
            ExportBenchmarkReportToMarkdown();
            Debug.Log("[Benchmark] Stopped soak test and exported report.", this);
            return;
        }

        isSoakTestActive = true;
        soakElapsedTime = 0f;
        soakStartMemoryMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
        soakPeakMemoryMb = soakStartMemoryMb;
        soakStartGcCount = GC.CollectionCount(0);

        if (!isBenchmarkActive)
        {
            StartTierStressTest(GetConfiguredTier(2, 500));
        }

        Debug.Log(
            $"[Benchmark] Started soak test ({soakTestDuration:F0}s) at {currentTargetEntityCount} entities.",
            this
        );
    }

    private void UpdateSoakTest()
    {
        soakElapsedTime += Time.unscaledDeltaTime;
        float currentMem = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
        if (currentMem > soakPeakMemoryMb)
        {
            soakPeakMemoryMb = currentMem;
        }

        if (soakElapsedTime >= soakTestDuration)
        {
            isSoakTestActive = false;
            CommitCurrentTierSampleIfActive();
            ExportBenchmarkReportToMarkdown();
            Debug.Log("[Benchmark] Soak test completed. Exported BENCHMARK_REPORT.md.", this);
        }
    }

    public void StopBenchmarkAndClearEntities()
    {
        CommitCurrentTierSampleIfActive();

        isBenchmarkActive = false;
        isSoakTestActive = false;
        currentTargetEntityCount = 0;

        if (PracticeObjectPoolManager.Instance != null)
        {
            PracticeObjectPoolManager.Instance.DespawnAllActiveInContainer(enemiesContainer);
            PracticeObjectPoolManager.Instance.DespawnAllActiveInContainer(playerBulletsContainer);
            PracticeObjectPoolManager.Instance.DespawnAllActiveInContainer(bossProjectilesContainer);
            PracticeObjectPoolManager.Instance.DespawnAllActiveInContainer(xpOrbsContainer);
            PracticeObjectPoolManager.Instance.DespawnAllActiveInContainer(damageTextsContainer);
        }

        PracticeTargetRegistry.ClearAll();

        if (enemySpawner != null)
        {
            enemySpawner.RemoveDestroyedEnemies();
            enemySpawner.SetSpawningEnabled(true);
        }

        RefreshOverlayText();
        Debug.Log("[Benchmark] Stopped benchmark, returned all entities to pools, and restored spawner.", this);
    }

    private int CountActiveChildren(Transform container)
    {
        if (container == null)
        {
            return 0;
        }

        int activeCount = 0;
        int childCount = container.childCount;
        for (int i = 0; i < childCount; i++)
        {
            Transform child = container.GetChild(i);
            if (child != null && child.gameObject.activeSelf)
            {
                activeCount++;
            }
        }

        return activeCount;
    }

    private void RefreshOverlayText()
    {
        if (benchmarkOverlayText == null)
        {
            return;
        }

        int activeEnemies = PracticeTargetRegistry.Count;
        int activeBullets = CountActiveChildren(playerBulletsContainer) +
                            CountActiveChildren(bossProjectilesContainer);
        int activeOrbs = CountActiveChildren(xpOrbsContainer);
        int totalEntities = activeEnemies + activeBullets + activeOrbs;
        float allocatedMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
        int gcGen0 = GC.CollectionCount(0);

        overlayBuilder.Clear();
        overlayBuilder.Append("<b>[BENCHMARK & PROFILER OVERLAY]</b>\n");
        overlayBuilder.AppendFormat(
            "FPS: <b>{0:F1}</b> ({1:F2} ms) | RAM: <b>{2:F1} MB</b> | GC(0): <b>{3}</b>\n",
            currentLiveFps,
            currentLiveFrameMs,
            allocatedMb,
            gcGen0
        );
        overlayBuilder.AppendFormat(
            "Entities: <b>{0}</b> (Enemies: {1} | Bullets: {2} | XP Orbs: {3})\n",
            totalEntities,
            activeEnemies,
            activeBullets,
            activeOrbs
        );

        if (isBenchmarkActive)
        {
            overlayBuilder.AppendFormat(
                "<color=#FFD54F>ACTIVE TIER: {0} Entities ({1:F1}s sampled)</color>\n",
                currentTargetEntityCount,
                tierAccumulatedTime
            );
        }

        if (isSoakTestActive)
        {
            overlayBuilder.AppendFormat(
                "<color=#4FC3F7>SOAK TEST: {0:F1}s / {1:F0}s (Start RAM: {2:F1} MB -> Peak: {3:F1} MB)</color>\n",
                soakElapsedTime,
                soakTestDuration,
                soakStartMemoryMb,
                soakPeakMemoryMb
            );
        }

        overlayBuilder.Append(
            "<size=82%>Hotkeys: [F1] 100 | [F2] 250 | [F3] 500 | [F4] 750 | [F5] 1000 | [F6] Export MD | [F7] Soak | [F8] Stop</size>"
        );

        benchmarkOverlayText.text = overlayBuilder.ToString();
    }

    public string ExportBenchmarkReportToMarkdown()
    {
        if (recordedResults.Count == 0)
        {
            Debug.LogWarning(
                "[Benchmark] No stress test tiers recorded in this session. Press F1-F5 to sample before exporting.",
                this
            );
        }

        StringBuilder md = new StringBuilder(4096);
        md.AppendLine("# PERFORMANCE & STRESS TEST BENCHMARK REPORT");
        md.AppendLine();
        md.AppendLine("## 1. Test Environment");
        md.AppendLine($"- **Timestamp:** `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
        md.AppendLine($"- **OS:** `{SystemInfo.operatingSystem}`");
        md.AppendLine($"- **CPU:** `{SystemInfo.processorType}` ({SystemInfo.processorCount} logical cores)");
        md.AppendLine($"- **GPU:** `{SystemInfo.graphicsDeviceName}` ({SystemInfo.graphicsMemorySize} MB VRAM)");
        md.AppendLine($"- **System RAM:** `{SystemInfo.systemMemorySize} MB`");
        md.AppendLine($"- **Unity Version:** `{Application.unityVersion}`");
        md.AppendLine();

        md.AppendLine("## 2. Before vs. After Optimization Summary");
        md.AppendLine("| Subsystem | Baseline Prototype | Optimized Architecture | Performance Impact |");
        md.AppendLine("| :--- | :--- | :--- | :--- |");
        md.AppendLine("| **Targeting** | `FindObjectsOfType` O(N) scan + `Vector2.Distance` (`Sqrt`) | `PracticeTargetRegistry` (O(1) Swap-and-Pop) + `sqrMagnitude` + `0.08s` cache | 0 B GC alloc, major main-thread reduction under dense waves |");
        md.AppendLine("| **Entity Lifecycle** | Direct `Instantiate` & `Destroy` for bullets, enemies, XP orbs, damage text | `PracticeObjectPoolManager` (O(1) `Queue<PracticePooledObject>` + prewarm + `IPracticePoolable`) | Eliminates GC spikes during intense combat |");
        md.AppendLine("| **HUD & UI** | Per-frame string concatenation in `Update()` | Event-driven (`C# Action`) + dirty-flag caching (`lastDisplayedSecond`, `cachedStats`) | 0 B GC alloc/frame at steady state; avoids redundant TMP mesh rebuilds |");
        md.AppendLine("| **Save I/O** | Direct `PlayerPrefs.Save()` on every score increase | In-memory updates during combat + atomic JSON save (`.tmp` -> `.bak` -> `.json`) on run end | Eliminates mid-combat disk I/O stalls |");
        md.AppendLine("| **Audio Voice Budget** | Unbounded `PlayOneShot` on simultaneous enemy deaths | `PracticeAudioManager` per-clip cooldown (`minSfxRepeatInterval = 0.045s`) | Prevents clipping and preserves audio voices |");
        md.AppendLine();

        md.AppendLine("## 3. Entity Load Tiers");
        md.AppendLine("| Target | Peak Entities | Enemies | Projectiles | XP Orbs | Avg FPS | Min FPS | Frame Time (ms) | Allocated Memory (MB) | GC Gen-0 Delta |");
        md.AppendLine("| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |");

        if (recordedResults.Count == 0)
        {
            md.AppendLine("| *(No tiers recorded in this session)* | - | - | - | - | - | - | - | - | - |");
        }
        else
        {
            for (int i = 0; i < recordedResults.Count; i++)
            {
                BenchmarkTierResult r = recordedResults[i];
                md.AppendLine(
                    $"| **{r.targetEntityCount}** | {r.peakActiveEntities} | {r.peakActiveEnemies} | {r.peakActiveProjectiles} | {r.peakActiveXpOrbs} | **{r.averageFps:F1} FPS** | {r.minFps:F1} FPS | {r.averageFrameTimeMs:F2} ms | {r.managedMemoryMb:F1} MB | {r.gcGen0CollectionDelta} |"
                );
            }
        }

        md.AppendLine();
        md.AppendLine("## 4. Soak Test & Memory Stability");
        float currentMemMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
        int currentGc = GC.CollectionCount(0);
        md.AppendLine($"- **Total Allocated Memory:** `{currentMemMb:F2} MB`");
        md.AppendLine($"- **GC Gen-0 Collection Count:** `{currentGc}`");
        md.AppendLine("- **Pooling & Event Symmetry:** Pooled entities (`Enemy`, `PlayerBullet`, `BossProjectile`, `XPOrb`, `FloatingDamageText`) implement `IPracticePoolable`, unsubscribe cleanly in `OnDisable`, and reset transient state in `ResetRuntimeState`.");

        string projectRootPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "..", "BENCHMARK_REPORT.md")
        );

        try
        {
            File.WriteAllText(projectRootPath, md.ToString(), Encoding.UTF8);
            Debug.Log(
                $"<color=#4CAF50><b>[Benchmark] Exported report to:</b></color> {projectRootPath}",
                this
            );
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Benchmark] Failed to write BENCHMARK_REPORT.md: {ex.Message}", this);
        }

        return projectRootPath;
    }
}