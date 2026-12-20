using System;
using UnityEngine;

public class Resources : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    public float CurrentHealth { get; private set; }

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 25f;
    [SerializeField] private float staminaRegenDelay = 1f;
    public float CurrentStamina { get; private set; }
    public bool IsInvulnerable { get; set; }
    private float _regenTimer;

    public event Action<float, float> OnHealthChanged;   // current, max
    public event Action<float, float> OnStaminaChanged;  // current, max
    public event Action OnDied;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        CurrentStamina = maxStamina;
    }

    private void Update()
    {
        if (_regenTimer > 0f)
        {
            _regenTimer -= Time.deltaTime;
            return;
        }

        if (CurrentStamina < maxStamina)
        {
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRegenRate * Time.deltaTime);
            OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsInvulnerable || CurrentHealth <= 0f) return;
        if (CurrentHealth <= 0f) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        Debug.Log($"{gameObject.name} took {amount} damage. HP: {CurrentHealth}/{maxHealth}");
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
            OnDied?.Invoke();
    }

    public bool HasStamina() => CurrentStamina > 0f;



    public void SpendStamina(float amount)
    {
        CurrentStamina -= amount;
        _regenTimer = staminaRegenDelay;
        OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);
    }
}