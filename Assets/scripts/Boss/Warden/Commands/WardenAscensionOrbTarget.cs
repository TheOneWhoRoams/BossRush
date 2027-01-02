using System;
using UnityEngine;

public class WardenAscensionOrbTarget : MonoBehaviour, IDamageable
{
    private const float DefaultMaxHealth = 45.0f;
    private const float HitFlashDuration = 0.22f;
    private const float HitScalePulseAmount = 0.24f;

    [SerializeField] private float maxOrbHealth = DefaultMaxHealth;

    private float _currentOrbHealth;
    private bool _isDestroyed;
    private Transform _visualRoot;
    private Material _coreMaterial;
    private Material _auraMaterial;
    private Light _orbLight;
    private Collider _hitCollider;

    private Color _baseCoreColor = new Color(1.00f, 0.96f, 0.72f, 1.00f);
    private Color _baseAuraColor = new Color(1.00f, 0.80f, 0.28f, 0.48f);
    private Vector3 _baseVisualScale = Vector3.one;
    private float _baseLightIntensity = 5.5f;
    private float _hitFlashTimer;
    private bool _isHitFlashing;

    public float MaxOrbHealth
    {
        get { return maxOrbHealth; }
    }

    public float CurrentOrbHealth
    {
        get { return _currentOrbHealth; }
    }

    public bool IsDestroyed
    {
        get { return _isDestroyed; }
    }

    public float HealthRatio
    {
        get
        {
            if (maxOrbHealth <= 0.001f)
            {
                return 0f;
            }

            return Mathf.Clamp01(_currentOrbHealth / maxOrbHealth);
        }
    }

    public event Action<float, float> OnOrbHit;
    public event Action OnOrbDestroyed;

    public void ConfigureVisuals(
        Transform visualRoot,
        Material coreMaterial,
        Material auraMaterial,
        Light orbLight,
        Color baseCoreColor,
        Color baseAuraColor,
        float baseLightIntensity,
        Collider hitCollider)
    {
        _visualRoot = visualRoot;
        _coreMaterial = coreMaterial;
        _auraMaterial = auraMaterial;
        _orbLight = orbLight;
        _baseCoreColor = baseCoreColor;
        _baseAuraColor = baseAuraColor;
        _baseLightIntensity = baseLightIntensity;
        _hitCollider = hitCollider;

        if (_visualRoot != null)
        {
            _baseVisualScale = _visualRoot.localScale;
        }
        else
        {
            _baseVisualScale = Vector3.one;
        }
    }

    public void ResetOrb(float maxHealth)
    {
        if (maxHealth > 0.01f)
        {
            maxOrbHealth = maxHealth;
        }
        else
        {
            maxOrbHealth = DefaultMaxHealth;
        }

        _currentOrbHealth = maxOrbHealth;
        _isDestroyed = false;
        _hitFlashTimer = 0f;
        _isHitFlashing = false;

        if (_hitCollider != null)
        {
            _hitCollider.enabled = true;
        }

        ApplyHitFlashVisual(0f);
    }

    public void SetInteractable(bool isInteractable)
    {
        if (_hitCollider != null)
        {
            bool shouldEnable = false;
            if (isInteractable == true && _isDestroyed == false)
            {
                shouldEnable = true;
            }

            _hitCollider.enabled = shouldEnable;
        }
    }

    public void TakeDamage(float amount)
    {
        if (_isDestroyed == true || amount <= 0f)
        {
            return;
        }

        _currentOrbHealth = _currentOrbHealth - amount;
        if (_currentOrbHealth < 0f)
        {
            _currentOrbHealth = 0f;
        }

        _hitFlashTimer = HitFlashDuration;
        _isHitFlashing = true;
        ApplyHitFlashVisual(1.0f);

        if (OnOrbHit != null)
        {
            OnOrbHit.Invoke(_currentOrbHealth, maxOrbHealth);
        }

        if (_currentOrbHealth <= 0f)
        {
            _isDestroyed = true;
            if (_hitCollider != null)
            {
                _hitCollider.enabled = false;
            }

            if (OnOrbDestroyed != null)
            {
                OnOrbDestroyed.Invoke();
            }
        }
    }

    private void Update()
    {
        if (_isHitFlashing == false)
        {
            return;
        }

        _hitFlashTimer = _hitFlashTimer - Time.deltaTime;
        if (_hitFlashTimer <= 0f)
        {
            _hitFlashTimer = 0f;
            _isHitFlashing = false;
            ApplyHitFlashVisual(0f);
            return;
        }

        float normalized = Mathf.Clamp01(_hitFlashTimer / HitFlashDuration);
        ApplyHitFlashVisual(normalized);
    }

    private void ApplyHitFlashVisual(float flash01)
    {
        float clamped = Mathf.Clamp01(flash01);

        if (_visualRoot != null)
        {
            float scaleBoost = 1.0f + (HitScalePulseAmount * clamped);
            _visualRoot.localScale = _baseVisualScale * scaleBoost;
        }

        if (_coreMaterial != null)
        {
            Color coreCol = Color.Lerp(_baseCoreColor, Color.white, clamped);
            BossVfxMaterialUtility.SetPrimaryColor(_coreMaterial, coreCol);
        }

        if (_auraMaterial != null)
        {
            Color flashAura = new Color(1.00f, 0.98f, 0.84f, 0.90f);
            Color auraCol = Color.Lerp(_baseAuraColor, flashAura, clamped);
            BossVfxMaterialUtility.SetPrimaryColor(_auraMaterial, auraCol);
        }

        if (_orbLight != null)
        {
            _orbLight.intensity = _baseLightIntensity * (1.0f + (0.95f * clamped));
        }
    }
}
