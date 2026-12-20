using UnityEngine;

public class PracticeEnemyDamageFeedback
    : HaiMonoBehaviour
{
    // Cache the container Transform statically so pooled enemies avoid repeated GameObject.Find calls.
    private static Transform cachedDamageTextContainer;

    [Header("References")]
    [SerializeField]
    private PracticeEnemyHealth enemyHealth;

    [SerializeField]
    private PracticeSpriteFlashFeedback flashFeedback;

    [Header("Hit Feedback Presentation Options")]
    [Tooltip("Toggle floating damage numbers above enemies.")]
    [SerializeField]
    private bool showFloatingDamageText = true;

    [Tooltip("Toggle hit spark VFX on bullet impact.")]
    [SerializeField]
    private bool showHitExplosionVFX = true;

    [Header("Floating Damage Text (Optional)")]
    [SerializeField]
    private PracticeFloatingDamageText damageTextPrefab;

    [SerializeField]
    private Transform damageTextContainer;

    public bool ShowFloatingDamageText
    {
        get => showFloatingDamageText;
        set => showFloatingDamageText = value;
    }

    public bool ShowHitExplosionVFX
    {
        get => showHitExplosionVFX;
        set => showHitExplosionVFX = value;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();

        LoadEnemyHealth();
        LoadFlashFeedback();
        LoadDamageTextContainer();
    }

    private void LoadEnemyHealth()
    {
        if (enemyHealth != null)
        {
            return;
        }

        enemyHealth =
            GetComponent<PracticeEnemyHealth>();
    }

    private void LoadFlashFeedback()
    {
        if (flashFeedback != null)
        {
            return;
        }

        flashFeedback =
            GetComponent<PracticeSpriteFlashFeedback>();
    }

    private void LoadDamageTextContainer()
    {
        if (damageTextContainer != null)
        {
            return;
        }

        if (cachedDamageTextContainer != null)
        {
            damageTextContainer = cachedDamageTextContainer;
            return;
        }

        GameObject containerObj = GameObject.Find("RuntimeDamageTexts");
        if (containerObj != null)
        {
            cachedDamageTextContainer = containerObj.transform;
            damageTextContainer = cachedDamageTextContainer;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        LoadEnemyHealth();
        LoadFlashFeedback();
        LoadDamageTextContainer();

        SubscribeEnemyEvents();
    }

    protected override void OnDisable()
    {
        UnsubscribeEnemyEvents();

        base.OnDisable();
    }

    private void SubscribeEnemyEvents()
    {
        if (enemyHealth == null)
        {
            return;
        }

        enemyHealth.DamageTaken -= HandleDamageTaken;
        enemyHealth.DamageTaken += HandleDamageTaken;

        enemyHealth.Died -= HandleEnemyDied;
        enemyHealth.Died += HandleEnemyDied;
    }

    private void UnsubscribeEnemyEvents()
    {
        if (enemyHealth == null)
        {
            return;
        }

        enemyHealth.DamageTaken -= HandleDamageTaken;
        enemyHealth.Died -= HandleEnemyDied;
    }

    private void HandleDamageTaken(float damageAmount)
    {
        flashFeedback?.PlayFlash();

        if (showFloatingDamageText)
        {
            SpawnFloatingDamageText(damageAmount);
        }

        if (showHitExplosionVFX)
        {
            PracticeVFXManager.Instance?.SpawnHitSpark(transform.position);
        }
    }

    private void HandleEnemyDied()
    {
        if (PracticeVFXManager.Instance == null)
        {
            return;
        }

        if (enemyHealth != null && enemyHealth.IsBossTarget)
        {
            PracticeVFXManager.Instance.SpawnBossDeathExplosion(transform.position);
            PracticeCameraShake2D.Instance?.Shake(0.42f, 0.55f);
            return;
        }

        PracticeVFXManager.Instance.SpawnEnemyDeathBurst(transform.position);
    }

    private void SpawnFloatingDamageText(float damageAmount)
    {
        if (damageTextPrefab == null)
        {
            return;
        }

        LoadDamageTextContainer();

        PracticeFloatingDamageText spawnedText =
            PracticeObjectPoolManager.SpawnOrInstantiate(
                damageTextPrefab,
                transform.position,
                Quaternion.identity,
                damageTextContainer
            );

        if (spawnedText != null)
        {
            spawnedText.Initialize(damageAmount, transform.position);
        }
    }
}
