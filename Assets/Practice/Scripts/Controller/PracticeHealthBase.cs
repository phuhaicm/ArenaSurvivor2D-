using System;
using UnityEngine;

public abstract class PracticeHealthBase
    : HaiMonoBehaviour, IPracticeDamageable
{
    [Header("Health Settings")]
    [SerializeField, Min(1f)]
    protected float maxHealth = 100f;

    [SerializeField, Min(0f)]
    protected float currentHealth;

    protected bool isDead;

    public event Action<float> DamageTaken;
    public event Action<float, float> HealthChanged;
    public event Action Died;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float NormalizedHealth =>
        maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
    public bool IsDead => isDead;

    protected override void Awake()
    {
        base.Awake();

        ResetHealth();
    }

    public virtual void ResetHealth()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = maxHealth;
        isDead = false;

        NotifyHealthChanged();
    }

    public virtual void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        if (damage <= 0f)
        {
            return;
        }

        float previousHealth = currentHealth;

        currentHealth = Mathf.Clamp(
            currentHealth - damage,
            0f,
            maxHealth
        );

        float appliedDamage = previousHealth - currentHealth;

        if (appliedDamage <= 0f)
        {
            return;
        }

        // Only notify listeners when health actually decreased.
        DamageTaken?.Invoke(appliedDamage);
        NotifyHealthChanged();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public virtual void Heal(float healAmount)
    {
        if (isDead)
        {
            return;
        }

        if (healAmount <= 0f)
        {
            return;
        }

        float previousHealth = currentHealth;

        currentHealth = Mathf.Clamp(
            currentHealth + healAmount,
            0f,
            maxHealth
        );

        float actualHealed = currentHealth - previousHealth;

        if (actualHealed <= 0f)
        {
            return;
        }

        NotifyHealthChanged();
    }

    public virtual void AddMaxHealth(float addedMaxHealth, bool healAddedAmount = true)
    {
        if (isDead)
        {
            return;
        }

        if (addedMaxHealth <= 0f)
        {
            return;
        }

        maxHealth += addedMaxHealth;

        if (healAddedAmount)
        {
            currentHealth = Mathf.Clamp(
                currentHealth + addedMaxHealth,
                0f,
                maxHealth
            );
        }

        NotifyHealthChanged();
    }

    protected void NotifyHealthChanged()
    {
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    protected virtual void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        Died?.Invoke();
    }
}