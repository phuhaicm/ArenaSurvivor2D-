using System.Collections.Generic;
using UnityEngine;

public static class PracticeNearestEnemyFinder
{
    private const float DefaultRetargetInterval = 0.08f;

    private static PracticeEnemyHealth cachedNearestTarget;
    private static float nextSearchTime;

    public static PracticeEnemyHealth FindNearest(Vector2 origin)
    {
        return FindNearest(origin, float.MaxValue, true);
    }

    public static PracticeEnemyHealth FindNearest(
        Vector2 origin,
        float maxRange,
        bool prioritizeBoss = true
    )
    {
        if (PracticeTargetRegistry.Count == 0)
        {
            cachedNearestTarget = null;
            return null;
        }

        // Reuse the cached target while it stays valid within the retarget interval.
        if (Time.time < nextSearchTime &&
            IsTargetValid(cachedNearestTarget, origin, maxRange))
        {
            return cachedNearestTarget;
        }

        nextSearchTime = Time.time + DefaultRetargetInterval;
        cachedNearestTarget = QueryNearestFromRegistry(origin, maxRange, prioritizeBoss);

        return cachedNearestTarget;
    }

    private static PracticeEnemyHealth QueryNearestFromRegistry(
        Vector2 origin,
        float maxRange,
        bool prioritizeBoss
    )
    {
        IReadOnlyList<PracticeEnemyHealth> targets = PracticeTargetRegistry.ActiveTargets;
        int count = targets.Count;

        if (count == 0)
        {
            return null;
        }

        float maxRangeSqr = maxRange >= float.MaxValue * 0.5f
            ? float.MaxValue
            : maxRange * maxRange;

        PracticeEnemyHealth nearestNormal = null;
        float nearestNormalDistSqr = maxRangeSqr;

        PracticeEnemyHealth nearestBoss = null;
        float nearestBossDistSqr = maxRangeSqr;

        // Reverse iteration allows safe in-place pruning of destroyed/inactive entries with zero allocations.
        for (int i = count - 1; i >= 0; i--)
        {
            PracticeEnemyHealth enemy = targets[i];

            if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy)
            {
                PracticeTargetRegistry.UnregisterAt(i);
                continue;
            }

            Vector2 offset = (Vector2)enemy.transform.position - origin;

            // Compare squared distances to avoid Mathf.Sqrt overhead.
            float distanceSqr = offset.sqrMagnitude;

            if (prioritizeBoss && enemy.IsBossTarget)
            {
                if (distanceSqr < nearestBossDistSqr)
                {
                    nearestBossDistSqr = distanceSqr;
                    nearestBoss = enemy;
                }
            }

            if (distanceSqr < nearestNormalDistSqr)
            {
                nearestNormalDistSqr = distanceSqr;
                nearestNormal = enemy;
            }
        }

        if (prioritizeBoss && nearestBoss != null)
        {
            return nearestBoss;
        }

        return nearestNormal;
    }

    private static bool IsTargetValid(
        PracticeEnemyHealth target,
        Vector2 origin,
        float maxRange
    )
    {
        if (target == null || target.IsDead || !target.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (maxRange >= float.MaxValue * 0.5f)
        {
            return true;
        }

        Vector2 offset = (Vector2)target.transform.position - origin;
        return offset.sqrMagnitude <= (maxRange * maxRange);
    }
}