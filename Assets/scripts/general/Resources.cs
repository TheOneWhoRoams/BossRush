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

    [Header("Poise")]
    [SerializeField] private float maxPoise = 100f;
    [SerializeField] private float poiseRegenRate = 20f;
    [SerializeField] private float poiseRegenDelay = 3f;

    [Header("Misc")]
    [SerializeField] private float flaskCount = 5f;
#pragma warning disable CS0414
    [SerializeField] private float flaskRestoreAmount = 40f;
#pragma warning restore CS0414

    [Header("Debug")]
    [SerializeField] private bool logDamage = false;

    private float _currentHealth;
    private float _currentFlasks;
    private float _currentStamina;
    private float _currentPoise;
    private bool _isInvulnerable;
    private float _regenTimer;
    private float _poiseRegenTimer;

    public float CurrentHealth
    {
        get { return _currentHealth; }
    }

    public float MaxHealth
    {
        get { return maxHealth; }
    }

    public float CurrentFlasks
    {
        get { return _currentFlasks; }
    }

    public float CurrentStamina
    {
        get { return _currentStamina; }
    }

    public float MaxStamina
    {
        get { return maxStamina; }
    }

    public float CurrentPoise
    {
        get { return _currentPoise; }
    }

    public float MaxPoise
    {
        get { return maxPoise; }
    }

    public bool IsInvulnerable
    {
        get { return _isInvulnerable; }
        set { _isInvulnerable = value; }
    }

    public event Action<float, float> OnHealthChanged;   // current, max
    public event Action<float, float> OnStaminaChanged;  // current, max
    public event Action<float, float> OnPoiseChanged;    // current, max
    public event Action OnPoiseBroken;
    public event Action OnDied;

    private void Awake()
    {
        _currentFlasks = flaskCount;
        _currentHealth = maxHealth;
        _currentStamina = maxStamina;
        _currentPoise = maxPoise;
    }

    private void Update()
    {
        UpdateStaminaRegen();
        UpdatePoiseRegen();
    }

    public bool HasStamina()
    {
        return _currentStamina > 0f;
    }

    public bool IsDead()
    {
        return _currentHealth <= 0f;
    }

    public bool IsPoiseBroken()
    {
        return _currentPoise <= 0f;
    }

    public bool CanTakeDamage()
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
            _regenTimer = _regenTimer - Time.deltaTime;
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

    private void UpdatePoiseRegen()
    {
        if (IsDead() == true)
        {
            return;
        }

        if (_currentPoise <= 0f)
        {
            return;
        }

        if (_poiseRegenTimer > 0f)
        {
            _poiseRegenTimer = _poiseRegenTimer - Time.deltaTime;
            return;
        }

        if (_currentPoise >= maxPoise)
        {
            return;
        }

        float regenAmount = poiseRegenRate * Time.deltaTime;
        _currentPoise = _currentPoise + regenAmount;

        if (_currentPoise > maxPoise)
        {
            _currentPoise = maxPoise;
        }

        if (OnPoiseChanged != null)
        {
            OnPoiseChanged.Invoke(_currentPoise, maxPoise);
        }
    }

    public void TakePoiseDamage(float amount)
    {
        if (CanTakeDamage() == false)
        {
            return;
        }

        if (amount <= 0f)
        {
            return;
        }

        _currentPoise = _currentPoise - amount;
        _poiseRegenTimer = poiseRegenDelay;

        if (_currentPoise < 0f)
        {
            _currentPoise = 0f;
        }

        if (logDamage == true)
        {
            Debug.Log(gameObject.name + " took " + amount.ToString("F0") + " poise damage. Poise: " + _currentPoise.ToString("F0") + "/" + maxPoise.ToString("F0"));
        }

        if (OnPoiseChanged != null)
        {
            OnPoiseChanged.Invoke(_currentPoise, maxPoise);
        }

        if (IsPoiseBroken() == true)
        {
            if (OnPoiseBroken != null)
            {
                OnPoiseBroken.Invoke();
            }
        }
    }

    public void RestorePoise()
    {
        _currentPoise = maxPoise;
        _poiseRegenTimer = 0f;

        if (OnPoiseChanged != null)
        {
            OnPoiseChanged.Invoke(_currentPoise, maxPoise);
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
            Debug.Log(gameObject.name + " took " + amount.ToString("F0") + " damage. HP: " + _currentHealth.ToString("F0") + "/" + maxHealth.ToString("F0"));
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
            Debug.Log(gameObject.name + " healed for " + amount.ToString("F0") + ". HP: " + _currentHealth.ToString("F0") + "/" + maxHealth.ToString("F0"));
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

    public void ResetStaminaRegenDelay()
    {
        _regenTimer = staminaRegenDelay;
    }

    public void ResetResources()
    {
        _currentHealth = maxHealth;
        _currentStamina = maxStamina;
        _currentPoise = maxPoise;
        _isInvulnerable = false;
        _regenTimer = 0f;
        _poiseRegenTimer = 0f;

        if (OnHealthChanged != null)
        {
            OnHealthChanged.Invoke(_currentHealth, maxHealth);
        }

        if (OnStaminaChanged != null)
        {
            OnStaminaChanged.Invoke(_currentStamina, maxStamina);
        }

        if (OnPoiseChanged != null)
        {
            OnPoiseChanged.Invoke(_currentPoise, maxPoise);
        }
    }
}