using System.Collections.Generic;
using UnityEngine;

public class PracticeShooterWithDamage : HaiMonoBehaviour
{
    [SerializeField]
    protected PracticeBulletMovement bulletPrefab;

    [SerializeField]
    protected Transform firePoint;

    [SerializeField]
    protected Transform bulletContainer;

    [SerializeField]
    protected float shootInterval = 0.5f;

    [SerializeField]
    protected int bulletDamage = 10;

    [SerializeField]
    protected int projectileCount = 1;

    [SerializeField]
    protected float projectileSpreadAngle = 12f;

    [Header("Ship Aiming & Rotation")]
    [Tooltip("Automatically rotate the ship toward the nearest enemy, or along the movement direction when idle.")]
    [SerializeField]
    protected bool autoRotateShip = true;

    [Tooltip("Ship rotation speed in degrees per second.")]
    [SerializeField, Min(180f)]
    protected float rotationSpeed = 900f;

    [SerializeField]
    protected PracticePlayerMovement playerMovement;

    protected float nextShootTime;

    public int BulletDamage => bulletDamage;
    public float ShootInterval => shootInterval;
    public int ProjectileCount => projectileCount;
    public bool AutoRotateShip => autoRotateShip;
    public float RotationSpeed => rotationSpeed;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        LoadBulletContainer();
        LoadPlayerMovement();
    }

    protected override void Awake()
    {
        base.Awake();
        LoadBulletContainer();
        LoadPlayerMovement();
        nextShootTime = Time.time;
    }

    private void LoadPlayerMovement()
    {
        if (playerMovement != null) return;
        playerMovement = GetComponent<PracticePlayerMovement>();
    }

    protected override void ResetValues()
    {
        base.ResetValues();
        shootInterval = 0.5f;
        projectileCount = 1;
        projectileSpreadAngle = 12f;
        autoRotateShip = true;
        rotationSpeed = 900f;
    }

    private void LoadBulletContainer()
    {
        if (bulletContainer != null)
        {
            return;
        }

        GameObject containerObj = GameObject.Find("RuntimePlayerBullets");

        if (containerObj != null)
        {
            bulletContainer = containerObj.transform;
        }
    }

    private PracticeEnemyHealth currentAimTarget;

    private void Update()
    {
        currentAimTarget = FindTarget();

        if (!CanShoot()) return;
        if (currentAimTarget == null) return;

        ShootAt(currentAimTarget);
    }

    private void LateUpdate()
    {
        // Rotate in LateUpdate after Rigidbody2D interpolation to avoid visual jitter.
        if (autoRotateShip)
        {
            UpdateShipRotation(currentAimTarget);
        }
    }

    private void UpdateShipRotation(PracticeEnemyHealth target)
    {
        Vector2 aimDirection = Vector2.zero;

        // Priority 1: aim at the active target.
        if (target != null && !target.IsDead && target.gameObject.activeInHierarchy)
        {
            aimDirection = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
        }
        // Priority 2: face the current movement direction when no target is in range.
        else if (playerMovement != null && playerMovement.CurrentVelocity.sqrMagnitude > 0.01f)
        {
            aimDirection = playerMovement.CurrentVelocity.normalized;
        }
        else if (playerMovement != null && playerMovement.MovementInput.sqrMagnitude > 0.01f)
        {
            aimDirection = playerMovement.MovementInput.normalized;
        }

        if (aimDirection.sqrMagnitude > 0.001f)
        {
            // Offset by -90 degrees because the ship sprite faces +Y by default.
            float targetAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg - 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    protected virtual bool CanShoot()
    {
        if (bulletPrefab == null || firePoint == null || Time.time < nextShootTime)
        {
            return false;
        }

        return true;
    }

    protected virtual PracticeEnemyHealth FindTarget()
    {
        return PracticeNearestEnemyFinder.FindNearest(firePoint.position);
    }

    protected void ShootAt(PracticeEnemyHealth target)
    {
        Vector2 spawnPosition = firePoint.position;
        Vector2 baseDirection = (target.transform.position - firePoint.position).normalized;

        if (projectileCount <= 1)
        {
            SpawnSingleProjectile(spawnPosition, baseDirection);
        }
        else
        {
            float startAngle = -projectileSpreadAngle * (projectileCount - 1) * 0.5f;

            for (int i = 0; i < projectileCount; i++)
            {
                float currentAngle = startAngle + projectileSpreadAngle * i;
                Vector2 direction = RotationDirection(baseDirection, currentAngle);

                SpawnSingleProjectile(spawnPosition, direction);
            }
        }

        // Play shoot SFX once per volley regardless of projectile count.
        PracticeAudioManager.Instance?.PlayShootSfx();

        nextShootTime = Time.time + shootInterval;
    }

    private readonly Dictionary<PracticeBulletMovement, PracticeBulletDamageDealer> bulletDamageDealerCache =
        new Dictionary<PracticeBulletMovement, PracticeBulletDamageDealer>(64);

    private void SpawnSingleProjectile(Vector2 spawnPosition, Vector2 baseDirection)
    {
        LoadBulletContainer();

        PracticeBulletMovement bullet =
            PracticeObjectPoolManager.SpawnOrInstantiate(
                bulletPrefab,
                spawnPosition,
                Quaternion.identity,
                bulletContainer
            );

        if (bullet == null)
        {
            return;
        }

        bullet.SetDirection(baseDirection);

        if (!bulletDamageDealerCache.TryGetValue(bullet, out PracticeBulletDamageDealer dealer) ||
            dealer == null)
        {
            dealer = bullet.GetComponent<PracticeBulletDamageDealer>();
            if (dealer != null)
            {
                bulletDamageDealerCache[bullet] = dealer;
            }
        }

        if (dealer != null)
        {
            dealer.SetDamage(bulletDamage);
        }
    }

    private Vector2 RotationDirection(Vector2 baseDirection, float currentAngle)
    {
        Quaternion rotation = Quaternion.Euler(0f, 0f, currentAngle);
        return rotation * baseDirection;
    }

    public void AddBulletDamage(int amount)
    {
        if (amount <= 0) return;

        bulletDamage += amount;
    }

    public void ReduceShootInterval(float amount)
    {
        if (amount <= 0) return;

        shootInterval = Mathf.Max(0.1f, shootInterval - amount);
    }

    public void AddProjectileCount(int amount)
    {
        if (amount <= 0) return;

        projectileCount += amount;
    }
}
