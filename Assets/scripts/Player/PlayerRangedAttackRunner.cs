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
    private const float MinAimConvergenceDistance = 3.0f;
    private const float CrosshairSize = 6f;

    private readonly PlayerThrowingAxePool _axePool = new PlayerThrowingAxePool();
    private readonly RaycastHit[] _aimRayBuffer = new RaycastHit[12];
    private float _chargeTimer;
    private float _staminaSpentDuringCharge;
    private bool _isCharged;
    private Vector3 _cubeBaseScale;

    public bool IsCharged
    {
        get { return _isCharged; }
    }

    public void Initialize(Transform ownerRoot, Transform chargeCube)
    {
        if (chargeCube != null)
        {
            _cubeBaseScale = chargeCube.localScale;
            chargeCube.gameObject.SetActive(false);
        }

        _axePool.Initialize(ownerRoot);
    }

    public void HideActiveProjectiles()
    {
        _axePool.HideAll();
    }

    public void DisposeProjectiles()
    {
        _axePool.Dispose();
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
        float dt = Time.deltaTime;
        _axePool.Tick(dt);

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

        _chargeTimer = _chargeTimer + dt;
        DrainChargeStamina(resources, chargeTime, rangedStaminaCost, dt);

        if (_chargeTimer >= chargeTime)
        {
            FlushRemainingChargeStamina(resources, rangedStaminaCost);
            _isCharged = true;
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
            LaunchThrowingAxe(owner, chargeCube, targetLayers, config);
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

    private void LaunchThrowingAxe(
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

        Vector3 launchOrigin = owner.transform.position + (Vector3.up * 1.15f);
        if (chargeCube != null)
        {
            launchOrigin = chargeCube.position;
        }

        Vector3 aimPoint = ResolveAimConvergencePoint(ray, owner.transform, config.Range, targetLayers);
        Vector3 launchDir = aimPoint - launchOrigin;
        if (launchDir.sqrMagnitude < 0.0001f)
        {
            launchDir = ray.direction;
        }
        launchDir.Normalize();

        owner.NotifyRangedShotFired(launchOrigin, aimPoint);
        _axePool.Launch(owner, launchOrigin, launchDir, config.Damage, config.PoiseDamage, targetLayers);
    }

    private Vector3 ResolveAimConvergencePoint(Ray cameraRay, Transform ownerRoot, float maxRange, LayerMask targetLayers)
    {
        int queryMask = targetLayers.value | Physics.DefaultRaycastLayers;
        int hitCount = Physics.RaycastNonAlloc(
            cameraRay, _aimRayBuffer, maxRange, queryMask, QueryTriggerInteraction.Collide
        );

        bool found = false;
        float bestDist = float.MaxValue;
        Vector3 bestPoint = cameraRay.origin + (cameraRay.direction * maxRange);

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit candidate = _aimRayBuffer[i];
            Collider col = candidate.collider;
            if (col == null || candidate.distance < MinAimConvergenceDistance)
            {
                continue;
            }

            if (ownerRoot != null && col.transform.IsChildOf(ownerRoot) == true)
            {
                continue;
            }

            if (col.isTrigger == true)
            {
                bool isDamageTrigger = col.GetComponentInParent<BossHurtbox>() != null
                    || col.GetComponentInParent<IDamageable>() != null;
                if (isDamageTrigger == false)
                {
                    continue;
                }
            }

            if (candidate.distance < bestDist)
            {
                bestDist = candidate.distance;
                bestPoint = candidate.point;
                found = true;
            }
        }

        if (found == true)
        {
            return bestPoint;
        }

        return cameraRay.origin + (cameraRay.direction * maxRange);
    }
}
