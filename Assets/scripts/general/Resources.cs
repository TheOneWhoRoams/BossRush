using System;
using UnityEngine;

public class Resources : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 25f;
    [SerializeField] private float staminaRegenDelay = 1f;

    [Header("Misc")]
    [SerializeField] private float flaskCount = 5f;
    [SerializeField] private float flaskRestoreAmount = 40f;

    [Header("Debug")]
    [SerializeField] private bool logDamage = true;

    private float _currentHealth;
    private float _currentFlasks;
    private float _currentStamina;
    private bool _isInvulnerable;
    private float _regenTimer;

    public float CurrentHealth
    {
        get { return _currentHealth; }
    }
    public float CurrentFlasks
    {
        get { return _currentFlasks; }
    }

    public float CurrentStamina
    {
        get { return _currentStamina; }
    }

    public bool IsInvulnerable
    {
        get { return _isInvulnerable; }
        set { _isInvulnerable = value; }
    }

    public event Action<float, float> OnHealthChanged;   // current, max
    public event Action<float, float> OnStaminaChanged;  // current, max
    public event Action OnDied;

    private void Awake()
    {
        _currentFlasks = flaskCount;
        _currentHealth = maxHealth;
        _currentStamina = maxStamina;
    }

    private void Update()
    {
        UpdateStaminaRegen();
    }

    public bool HasStamina()
    {
        return _currentStamina > 0f;
    }

    public bool IsDead()
    {
        return _currentHealth <= 0f;
    }

    private bool CanTakeDamage()
    {
        if (_isInvulnerable == true)
        {
            return false;
        }

        if (IsDead() == true)
        {
            return false;
        }

        return true;
    }

    private void UpdateStaminaRegen()
    {
        if (_regenTimer > 0f)
        {
            _regenTimer -= Time.deltaTime;
            return;
        }

        if (_currentStamina >= maxStamina)
        {
            return;
        }

        float regenAmount = staminaRegenRate * Time.deltaTime;
        _currentStamina = _currentStamina + regenAmount;

        if (_currentStamina > maxStamina)
        {
            _currentStamina = maxStamina;
        }

        if (OnStaminaChanged != null)
        {
            OnStaminaChanged.Invoke(_currentStamina, maxStamina);
        }
    }

    public void TakeDamage(float amount)
    {
        if (CanTakeDamage() == false)
        {
            return;
        }

        _currentHealth = _currentHealth - amount;

        if (_currentHealth < 0f)
        {
            _currentHealth = 0f;
        }

        if (logDamage == true)
        {
            Debug.Log(gameObject.name + " took " + amount + " damage. HP: " + _currentHealth + "/" + maxHealth);
        }

        if (OnHealthChanged != null)
        {
            OnHealthChanged.Invoke(_currentHealth, maxHealth);
        }

        if (IsDead() == true)
        {
            if (OnDied != null)
            {
                OnDied.Invoke();
            }
        }
    }
    public void Heal(float amount)
    {
        if (IsDead() == true)
        {
            return;
        }

        _currentHealth = _currentHealth + amount;

        if (_currentHealth > maxHealth)
        {
            _currentHealth = maxHealth;
        }

        if (logDamage == true)
        {
            Debug.Log(gameObject.name + " healed for " + amount + ". HP: " + _currentHealth + "/" + maxHealth);
        }

        if (OnHealthChanged != null)
        {
            OnHealthChanged.Invoke(_currentHealth, maxHealth);
        }
    }
    public void SpendStamina(float amount)
    {
        // Intentionally allowed to go negative (Soulslike stamina debt) so actions work with a sliver of stamina left
        _currentStamina = _currentStamina - amount;
        _regenTimer = staminaRegenDelay;

        if (OnStaminaChanged != null)
        {
            OnStaminaChanged.Invoke(_currentStamina, maxStamina);
        }
    }

    public void ResetResources()
    {
        _currentHealth = maxHealth;
        _currentStamina = maxStamina;
        _isInvulnerable = false;
        _regenTimer = 0f;

        if (OnHealthChanged != null)
        {
            OnHealthChanged.Invoke(_currentHealth, maxHealth);
        }

        if (OnStaminaChanged != null)
        {
            OnStaminaChanged.Invoke(_currentStamina, maxStamina);
        }
    }
}