using TMPro;
using UnityEngine;

public class PracticeShooterStatsDebugUI : HaiMonoBehaviour
{
    [SerializeField]
    protected PracticeShooterWithDamage shooter;

    [SerializeField]
    protected TextMeshProUGUI statsText;

    // Cache last displayed stats to avoid per-frame string allocations in Update.
    private int cachedBulletDamage = -1;
    private float cachedShootInterval = -1f;
    private int cachedProjectileCount = -1;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (shooter == null)
        {
            shooter = GetComponent<PracticeShooterWithDamage>();
            if (shooter == null)
            {
                shooter = FindFirstObjectByType<PracticeShooterWithDamage>();
            }
        }

        if (statsText == null)
        {
            statsText = GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    protected override void Awake()
    {
        base.Awake();

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        // Automatically hide debug UI in release builds.
        gameObject.SetActive(false);
        return;
#endif
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        InvalidateCache();
        RefreshStatsTextIfNeeded();
    }

    private void Update()
    {
        RefreshStatsTextIfNeeded();
    }

    private void InvalidateCache()
    {
        cachedBulletDamage = -1;
        cachedShootInterval = -1f;
        cachedProjectileCount = -1;
    }

    private void RefreshStatsTextIfNeeded()
    {
        if (shooter == null || statsText == null)
        {
            return;
        }

        int currentDamage = shooter.BulletDamage;
        float currentInterval = shooter.ShootInterval;
        int currentProjectiles = shooter.ProjectileCount;

        // Skip formatting and TMP mesh rebuild when none of the stats changed.
        if (currentDamage == cachedBulletDamage &&
            Mathf.Approximately(currentInterval, cachedShootInterval) &&
            currentProjectiles == cachedProjectileCount)
        {
            return;
        }

        cachedBulletDamage = currentDamage;
        cachedShootInterval = currentInterval;
        cachedProjectileCount = currentProjectiles;

        statsText.text =
            $"Damage: {cachedBulletDamage}\n" +
            $"Fire Rate: {cachedShootInterval:F2}\n" +
            $"Projectiles: {cachedProjectileCount}";
    }
}