using UnityEngine;

public struct PlayerRangedAttackConfig
{
    public float Damage;
    public float PoiseDamage;
    public float StaminaCost;
    public float ChargeTime;
    public float Range;
    public float CubeSpinSpeed;

    public PlayerRangedAttackConfig(
        float damage,
        float poiseDamage,
        float staminaCost,
        float chargeTime,
        float range,
        float cubeSpinSpeed)
    {
        Damage = damage;
        PoiseDamage = poiseDamage;
        StaminaCost = staminaCost;
        ChargeTime = chargeTime;
        Range = range;
        CubeSpinSpeed = cubeSpinSpeed;
    }
}

public class PlayerRangedAttackRunner
{
    private const float ChargedCubeScaleMultiplier = 1.4f;
    private const float CrosshairSize = 6f;

    private float _chargeTimer;
    private float _staminaSpentDuringCharge;
    private bool _isCharged;
    private Vector3 _cubeBaseScale;

    public bool IsCharged
    {
        get { return _isCharged; }
    }

    public void Initialize(Transform chargeCube)
    {
        if (chargeCube != null)
        {
            _cubeBaseScale = chargeCube.localScale;
            chargeCube.gameObject.SetActive(false);
        }
    }

    public float GetChargeProgress(PlayerStateMachine stateMachine, float chargeTime)
    {
        if (stateMachine == null || stateMachine.IsShooting == false)
        {
            return 0f;
        }

        if (chargeTime <= 0f)
        {
            return 1f;
        }

        return Mathf.Clamp01(_chargeTimer / chargeTime);
    }

    public void ResetChargeState()
    {
        _chargeTimer = 0f;
        _staminaSpentDuringCharge = 0f;
        _isCharged = false;
    }

    public void BeginCharge(PlayerCombat owner, PlayerStateMachine stateMachine, Resources resources, Transform chargeCube)
    {
        stateMachine.SetState(PlayerState.Shooting);
        _chargeTimer = 0f;
        _staminaSpentDuringCharge = 0f;
        _isCharged = false;

        if (resources != null)
        {
            resources.ResetStaminaRegenDelay();
        }

        if (chargeCube != null)
        {
            chargeCube.localScale = _cubeBaseScale;
            chargeCube.gameObject.SetActive(true);
        }

        owner.NotifyRangedChargeStarted();
    }

    public void UpdateCharge(
        PlayerCombat owner,
        PlayerStateMachine stateMachine,
        Resources resources,
        Transform chargeCube,
        float chargeTime,
        float rangedStaminaCost,
        float cubeSpinSpeed)
    {
        if (stateMachine.IsShooting == false)
        {
            return;
        }

        if (resources != null)
        {
            resources.ResetStaminaRegenDelay();
        }

        if (_isCharged == true)
        {
            return;
        }

        float dt = Time.deltaTime;
        _chargeTimer = _chargeTimer + dt;
        DrainChargeStamina(resources, chargeTime, rangedStaminaCost, dt);

        if (chargeCube != null)
        {
            float spinAmount = cubeSpinSpeed * dt;
            chargeCube.Rotate(Vector3.up * spinAmount, Space.Self);
        }

        if (_chargeTimer >= chargeTime)
        {
            FlushRemainingChargeStamina(resources, rangedStaminaCost);
            _isCharged = true;

            if (chargeCube != null)
            {
                chargeCube.localScale = _cubeBaseScale * ChargedCubeScaleMultiplier;
            }

            owner.NotifyRangedChargeReady();
        }
    }

    public void ReleaseCharge(
        PlayerCombat owner,
        PlayerStateMachine stateMachine,
        Resources resources,
        Transform chargeCube,
        LayerMask targetLayers,
        PlayerRangedAttackConfig config)
    {
        if (stateMachine.IsShooting == false)
        {
            return;
        }

        if (chargeCube != null)
        {
            chargeCube.gameObject.SetActive(false);
        }

        owner.NotifyRangedChargeStopped();

        if (_isCharged == true)
        {
            FlushRemainingChargeStamina(resources, config.StaminaCost);
            FireRaycast(owner, chargeCube, targetLayers, config);
        }

        _staminaSpentDuringCharge = 0f;
        owner.ReturnToLocomotionState();
    }

    public void DrawLegacyCrosshair(bool showLegacyOnGuiCrosshair, PlayerStateMachine stateMachine)
    {
        if (showLegacyOnGuiCrosshair == false)
        {
            return;
        }

        if (stateMachine == null || stateMachine.IsShooting == false)
        {
            return;
        }

        float halfSize = CrosshairSize * 0.5f;
        float posX = (Screen.width * 0.5f) - halfSize;
        float posY = (Screen.height * 0.5f) - halfSize;

        Rect crosshairRect = new Rect(posX, posY, CrosshairSize, CrosshairSize);
        GUI.Box(crosshairRect, GUIContent.none);
    }

    private void DrainChargeStamina(Resources resources, float chargeTime, float rangedStaminaCost, float dt)
    {
        if (resources == null || rangedStaminaCost <= 0f)
        {
            return;
        }

        float remaining = rangedStaminaCost - _staminaSpentDuringCharge;
        if (remaining <= 0f)
        {
            return;
        }

        float spendAmount = remaining;
        if (chargeTime > 0f)
        {
            spendAmount = (rangedStaminaCost / chargeTime) * dt;
        }

        if (spendAmount > remaining)
        {
            spendAmount = remaining;
        }

        if (spendAmount > 0f)
        {
            _staminaSpentDuringCharge = _staminaSpentDuringCharge + spendAmount;
            resources.SpendStamina(spendAmount);
        }
    }

    private void FlushRemainingChargeStamina(Resources resources, float rangedStaminaCost)
    {
        if (resources == null || rangedStaminaCost <= 0f)
        {
            return;
        }

        float remaining = rangedStaminaCost - _staminaSpentDuringCharge;
        if (remaining > 0.0001f)
        {
            _staminaSpentDuringCharge = rangedStaminaCost;
            resources.SpendStamina(remaining);
        }
    }

    private void FireRaycast(
        PlayerCombat owner,
        Transform chargeCube,
        LayerMask targetLayers,
        PlayerRangedAttackConfig config)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }

        Vector3 screenCenter = new Vector3(0.5f, 0.5f, 0f);
        Ray ray = mainCamera.ViewportPointToRay(screenCenter);

        RaycastHit hit;
        bool hitSomething = Physics.Raycast(ray, out hit, config.Range, targetLayers);

        Vector3 shotStart = owner.transform.position + (Vector3.up * 0.25f);
        if (chargeCube != null)
        {
            shotStart = chargeCube.position;
        }

        Vector3 shotEnd = ray.origin + (ray.direction * config.Range);
        if (hitSomething == true)
        {
            shotEnd = hit.point;
        }

        owner.NotifyRangedShotFired(shotStart, shotEnd);

        if (hitSomething == false)
        {
            return;
        }

        ApplyRaycastHit(hit.collider, config.Damage, config.PoiseDamage);
    }

    private void ApplyRaycastHit(Collider hitCollider, float rangedDamage, float rangedPoiseDamage)
    {
        BossHurtbox hurtbox = hitCollider.GetComponent<BossHurtbox>();
        if (hurtbox == null)
        {
            hurtbox = hitCollider.GetComponentInParent<BossHurtbox>();
        }

        if (hurtbox != null)
        {
            hurtbox.ApplyHit(rangedDamage, rangedPoiseDamage, PlayerAttackKind.Ranged);
            return;
        }

        IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(rangedDamage);

            Resources targetResources = hitCollider.GetComponentInParent<Resources>();
            if (targetResources != null && rangedPoiseDamage > 0f)
            {
                targetResources.TakePoiseDamage(rangedPoiseDamage);
            }
        }
    }
}
