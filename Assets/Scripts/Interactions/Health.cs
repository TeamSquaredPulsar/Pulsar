using System;
using NaughtyAttributes;
using UnityEngine;

namespace Pulsar.Interactions
{
/// <summary>
///     Represents the health of a GameObject, and notifies listeners for when
///     it takes damage, heals, or is destroyed.
///     @author Alfredo Luzardo
///     @version 1.0
/// </summary>
public class Health : MonoBehaviour
{
    private const float k_NoHealth = 0;
    private const float k_TenPercent = 0.1f;
    private const float k_TwentyFivePercent = 0.25f;
    private const float k_FiftyPercent = 0.5f;
    private const float k_SeventyFivePercent = 0.75f;

    [field: SerializeField]
    [Min(1)]
    [field: OnValueChanged("SetCurrentHealth")]
    public float MaxHealth { get; set; }

    [field: ProgressBar("MaxHealth", EColor.Red)]
    [MaxValue("MaxHealth")]
    [SerializeField]
    private float currentHealth;

    public float CurrentHealth
    {
        get => currentHealth;
        private set =>
            currentHealth = Mathf.Clamp(value, k_NoHealth, MaxHealth);
    }

    public HealthState CurrentHealthState { get; private set; }

    private void Awake()
    {
        SetCurrentHealth();
    }

    public event Action<Health> DestroyEvent;
    public event Action<HealthState> HealthStateChanged;

    private void SetCurrentHealth()
    {
        CurrentHealth = MaxHealth;
        CurrentHealthState = GetHealthState();
    }

    public void TakeDamage(float damage)
    {
        CurrentHealth -= damage;

        UpdateHealthState();

        if (CurrentHealth <= k_NoHealth)
        {
            DestroyEvent?.Invoke(this);
        }
    }

    public void AddHealth(float health)
    {
        CurrentHealth += health;

        UpdateHealthState();
    }

    private void UpdateHealthState()
    {
        HealthState newState = GetHealthState();

        if (newState == CurrentHealthState)
        {
            return;
        }

        CurrentHealthState = newState;

        HealthStateChanged?.Invoke(newState);
    }

    private HealthState GetHealthState()
    {
        float healthPerc = CurrentHealth / MaxHealth;

        return healthPerc switch
        {
            <= k_TenPercent => HealthState.LessOrEqualTo10Percent,
            <= k_TwentyFivePercent => HealthState.LessOrEqualTo25Percent,
            <= k_FiftyPercent => HealthState.LessOrEqualTo50Percent,
            <= k_SeventyFivePercent => HealthState.LessOrEqualTo75Percent,
            _ => HealthState.FullHealth,
        };
    }
}
}
