using System.Collections.Generic;
using UnityEngine;

public class PracticeTargetRegistry : HaiMonoBehaviour
{
    public static PracticeTargetRegistry Instance { get; private set; }

    [Header("Runtime Debug (Read-Only)")]
    [SerializeField]
    private int activeTargetCount;

    // Pre-sized to avoid repeated array reallocations during dense waves.
    private static readonly List<PracticeEnemyHealth> activeTargets =
        new List<PracticeEnemyHealth>(256);

    // Maps each active target to its index in activeTargets for O(1) Swap-and-Pop removal.
    private static readonly Dictionary<PracticeEnemyHealth, int> targetIndices =
        new Dictionary<PracticeEnemyHealth, int>(256);

    public static IReadOnlyList<PracticeEnemyHealth> ActiveTargets => activeTargets;
    public static int Count => activeTargets.Count;

    protected override void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        base.Awake();
        SyncDebugCount();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            ClearAll();
            Instance = null;
        }
    }

    public static void RegisterTarget(PracticeEnemyHealth target)
    {
        if (target == null || target.IsDead)
        {
            return;
        }

        if (targetIndices.ContainsKey(target))
        {
            return;
        }

        int newIndex = activeTargets.Count;
        activeTargets.Add(target);
        targetIndices[target] = newIndex;

        SyncDebugCount();
    }

    public static void UnregisterTarget(PracticeEnemyHealth target)
    {
        if (ReferenceEquals(target, null))
        {
            return;
        }

        if (!targetIndices.TryGetValue(target, out int removeIndex))
        {
            return;
        }

        UnregisterAt(removeIndex);
    }

    public static void UnregisterAt(int removeIndex)
    {
        if (removeIndex < 0 || removeIndex >= activeTargets.Count)
        {
            return;
        }

        PracticeEnemyHealth target = activeTargets[removeIndex];
        int lastIndex = activeTargets.Count - 1;
        PracticeEnemyHealth lastTarget = activeTargets[lastIndex];

        // O(1) Swap-and-Pop: move the last element into the removed slot to avoid shifting the list.
        if (removeIndex < lastIndex)
        {
            activeTargets[removeIndex] = lastTarget;
            if (!ReferenceEquals(lastTarget, null))
            {
                targetIndices[lastTarget] = removeIndex;
            }
        }

        activeTargets.RemoveAt(lastIndex);
        if (!ReferenceEquals(target, null))
        {
            targetIndices.Remove(target);
        }

        SyncDebugCount();
    }

    public static void ClearAll()
    {
        activeTargets.Clear();
        targetIndices.Clear();
        SyncDebugCount();
    }

    private static void SyncDebugCount()
    {
        if (Instance != null)
        {
            Instance.activeTargetCount = activeTargets.Count;
        }
    }
}