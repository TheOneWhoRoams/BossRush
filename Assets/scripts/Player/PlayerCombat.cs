using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum PlayerMeleePhase
{
    None = 0,
    Windup = 1,
    Charging = 2,
    Active = 3,
    Recovery = 4
}

[RequireComponent(typeof(ReadInput))]
[RequireComponent(typeof(PlayerStateMachine))]
[RequireComponent(typeof(Resources))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Weapon Setup")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform blade;
    [SerializeField] private LayerMask targetLayers = ~0;

    [Header("Light Attack")]
    [SerializeField] private float damage = 20f;
    [SerializeField] private float lightPoiseDamage = 18f;
    [SerializeField] private float staminaCost = 20f;
    [SerializeField] private float windupTime = 0.12f;
    [SerializeField] private float activeTime = 0.18f;
    [SerializeField] private float recoveryTime = 0.15f;
    [SerializeField] private float swingAngle = 75f;

    [Header("Heavy Attack")]
    [SerializeField] private float heavyDamage = 45f;
    [SerializeField] private float heavyPoiseDamage = 42f;
    [SerializeField] private float heavyStaminaCost = 40f;
    [SerializeField] private float heavyWindup = 0.4f;
    [SerializeField] private float heavyActive = 0.2f;
    [SerializeField] private float heavyRecovery = 0.35f;
    [SerializeField] private float heavyMinHoldForCharge = 0.18f;
    [SerializeField] private float heavyMaxChargeTime = 1.05f;
    [SerializeField] private float chargedHeavyDamageMultiplier = 1.82f;
    [SerializeField] private float chargedHeavyPoiseMultiplier = 2.02f;
    [SerializeField] private float chargedHeavyExtraStamina = 12f;
    [SerializeField] private float lightHitStopDuration = 0.045f;
    [SerializeField] private float heavyHitStopDuration = 0.075f;
    [SerializeField] private float chargedHeavyHitStopDuration = 0.11f;

    [Header("Ranged Attack")]
    [SerializeField] private Transform chargeCube;
    [SerializeField] private float rangedDamage = 30f;
    [SerializeField] private float rangedPoiseDamage = 35f;
    [SerializeField] private float rangedStaminaCost = 25f;
    [SerializeField] private float chargeTime = 0.8f;
    [SerializeField] private float rangedRange = 50f;
    [SerializeField] private float cubeSpinSpeed = 360f;
    [SerializeField] private bool showLegacyOnGuiCrosshair = false;

    private const float HeavyStartAngleX = -95f;
    private const float HeavyEndAngleX = 45f;
    private const float HeavyLiftWindupFraction = 0.55f;
    private const float HeavyFullChargeThreshold = 0.99f;
    private const float HeavyPeakFlashHoldDuration = 0.06f;
    private const float HeavyGroundImpactBlendThreshold = 0.72f;
    private const float HeavyGroundImpactForwardDistance = 1.85f;
    private const float ChargedCubeScaleMultiplier = 1.4f;
    private const float CrosshairSize = 6f;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;
    private CharacterController _controller;

    private bool _swingRight = true;
    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
    private readonly Collider[] _hitboxResults = new Collider[16];

    private PlayerMeleePhase _activeMeleePhase = PlayerMeleePhase.None;
    private PlayerAttackKind _activeAttackKind = PlayerAttackKind.Light;
    private float _activePhaseProgress;
    private bool _activeSwingRightToLeft = true;
    private float _heavyChargeProgress;
    private float _activeSwingBlend;
    private bool _heavyReleaseRequested;
    private bool _isHeavyCharging;

    private float _chargeTimer;
    private bool _isCharged;
    private Vector3 _cubeBaseScale;

    public PlayerMeleePhase ActiveMeleePhase
    {
        get { return _activeMeleePhase; }
    }

    public PlayerAttackKind ActiveAttackKind
    {
        get { return _activeAttackKind; }
    }

    public float ActivePhaseProgress
    {
        get { return _activePhaseProgress; }
    }

    public bool IsActiveSwingRightToLeft
    {
        get { return _activeSwingRightToLeft; }
    }

    public float HeavyChargeProgress
    {
        get { return _heavyChargeProgress; }
    }

    public bool IsHeavyFullyCharged
    {
        get { return _heavyChargeProgress >= HeavyFullChargeThreshold; }
    }

    public float ActiveSwingBlend
    {
        get { return _activeSwingBlend; }
    }

    public float RangedChargeProgress
    {
        get
        {
            if (_stateMachine == null || _stateMachine.IsShooting == false)
            {
                return 0f;
            }

            if (chargeTime <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(_chargeTimer / chargeTime);
        }
    }

    public bool IsRangedCharged
    {
        get { return _isCharged; }
    }

    public float RangedRange
    {
        get { return rangedRange; }
    }

    public Transform WeaponPivot
    {
        get { return weaponPivot; }
    }

    public Transform BladeTransform
    {
        get { return blade; }
    }

    public Transform ChargeCubeTransform
    {
        get { return chargeCube; }
    }

    public event Action<PlayerAttackKind> OnMeleeSwingStarted;
    public event Action<Vector3> OnMeleeHitLanded;
    public event Action OnHeavyChargeStarted;
    public event Action OnHeavyChargeReady;
    public event Action OnHeavyChargeStopped;
    public event Action<Vector3, float> OnHeavySlamGroundImpact;
    public event Action OnRangedChargeStarted;
    public event Action OnRangedChargeReady;
    public event Action OnRangedChargeStopped;
    public event Action<Vector3, Vector3> OnRangedShotFired;

    private void Awake()
    {
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _resources = GetComponent<Resources>();
        _controller = GetComponent<CharacterController>();

        if (blade != null)
        {
            blade.gameObject.SetActive(false);
        }

        if (chargeCube != null)
        {
            _cubeBaseScale = chargeCube.localScale;
            chargeCube.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _input.OnLightAttackPressed += HandleLightAttack;
        _input.OnHeavyAttackPressed += HandleHeavyAttackPressed;
        _input.OnHeavyAttackReleased += HandleHeavyAttackReleased;
        _input.OnShootPressed += HandleShootPressed;
        _input.OnShootReleased += HandleShootReleased;
        _resources.OnDied += HandleDied;
        _stateMachine.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _input.OnLightAttackPressed -= HandleLightAttack;
        _input.OnHeavyAttackPressed -= HandleHeavyAttackPressed;
        _input.OnHeavyAttackReleased -= HandleHeavyAttackReleased;
        _input.OnShootPressed -= HandleShootPressed;
        _input.OnShootReleased -= HandleShootReleased;
        _resources.OnDied -= HandleDied;
        _stateMachine.OnStateChanged -= HandleStateChanged;

        StopHeavyChargeIfActive();
        ResetMeleeTelemetry();
    }

    private void Update()
    {
        UpdateRangedCharge();
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Staggered)
        {
            InterruptCombatActions();
        }
    }

    private void HandleDied()
    {
        InterruptCombatActions();
    }

    private void InterruptCombatActions()
    {
        StopAllCoroutines();
        _hitTargets.Clear();
        _chargeTimer = 0f;
        _isCharged = false;

        StopHeavyChargeIfActive();
        ResetMeleeTelemetry();

        if (OnRangedChargeStopped != null)
        {
            OnRangedChargeStopped.Invoke();
        }

        if (blade != null)
        {
            blade.gameObject.SetActive(false);
        }

        if (chargeCube != null)
        {
            chargeCube.gameObject.SetActive(false);
        }
    }

    private void StopHeavyChargeIfActive()
    {
        if (_isHeavyCharging == false)
        {
            return;
        }

        _isHeavyCharging = false;
        if (OnHeavyChargeStopped != null)
        {
            OnHeavyChargeStopped.Invoke();
        }
    }

    private void ResetMeleeTelemetry()
    {
        _activeMeleePhase = PlayerMeleePhase.None;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;
        _heavyChargeProgress = 0f;
        _heavyReleaseRequested = false;
        _isHeavyCharging = false;
    }

    private bool CanStartAttack()
    {
        if (_stateMachine.CanAttack == false)
        {
            return false;
        }

        if (_resources.HasStamina() == false)
        {
            return false;
        }

        return true;
    }

    public void TriggerLightAttack()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        float startAngleY;
        float endAngleY;

        if (_swingRight == true)
        {
            startAngleY = swingAngle;
            endAngleY = -swingAngle;
            _activeSwingRightToLeft = true;
            _swingRight = false;
        }
        else
        {
            startAngleY = -swingAngle;
            endAngleY = swingAngle;
            _activeSwingRightToLeft = false;
            _swingRight = true;
        }

        Quaternion startRotation = Quaternion.Euler(0f, startAngleY, 0f);
        Quaternion endRotation = Quaternion.Euler(0f, endAngleY, 0f);

        StartCoroutine(LightAttackRoutine(startRotation, endRotation));
    }

    public void BeginHeavyAttack()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        _stateMachine.SetState(PlayerState.Attacking);
        _activeAttackKind = PlayerAttackKind.OverheadHeavy;
        _heavyChargeProgress = 0f;
        _heavyReleaseRequested = false;
        _isHeavyCharging = false;

        StartCoroutine(HeavyAttackRoutine());
    }

    public void ReleaseHeavyAttack()
    {
        if (_stateMachine == null || _stateMachine.CurrentState != PlayerState.Attacking)
        {
            return;
        }

        if (_activeAttackKind != PlayerAttackKind.OverheadHeavy)
        {
            return;
        }

        _heavyReleaseRequested = true;
    }

    private void HandleLightAttack()
    {
        TriggerLightAttack();
    }

    private void HandleHeavyAttackPressed()
    {
        BeginHeavyAttack();
    }

    private void HandleHeavyAttackReleased()
    {
        ReleaseHeavyAttack();
    }

    private IEnumerator LightAttackRoutine(Quaternion startRotation, Quaternion endRotation)
    {
        _stateMachine.SetState(PlayerState.Attacking);
        _resources.SpendStamina(staminaCost);
        _hitTargets.Clear();

        _activeAttackKind = PlayerAttackKind.Light;
        _heavyChargeProgress = 0f;
        _heavyReleaseRequested = false;
        _isHeavyCharging = false;
        _activeMeleePhase = PlayerMeleePhase.Windup;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;

        if (weaponPivot != null)
        {
            weaponPivot.localRotation = startRotation;
        }

        SetBladeActive(false);

        float windupElapsed = 0f;
        while (windupElapsed < windupTime)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            _activePhaseProgress = ComputeNormalizedProgress(windupElapsed, windupTime);
            yield return null;
        }

        _activeMeleePhase = PlayerMeleePhase.Active;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;
        SetBladeActive(true);

        if (OnMeleeSwingStarted != null)
        {
            OnMeleeSwingStarted.Invoke(PlayerAttackKind.Light);
        }

        float activeElapsed = 0f;
        float hitStopRemaining = 0f;
        bool hasTriggeredHitStop = false;
        bool hasFiredGroundImpact = true;

        while (activeElapsed < activeTime || hitStopRemaining > 0f)
        {
            StepActiveSwingFrame(
                Time.deltaTime,
                activeTime,
                damage,
                lightPoiseDamage,
                PlayerAttackKind.Light,
                lightHitStopDuration,
                startRotation,
                endRotation,
                false,
                ref activeElapsed,
                ref hitStopRemaining,
                ref hasTriggeredHitStop,
                ref hasFiredGroundImpact
            );

            yield return null;
        }

        SetBladeActive(false);
        _activeMeleePhase = PlayerMeleePhase.Recovery;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 1f;

        float recoveryElapsed = 0f;
        while (recoveryElapsed < recoveryTime)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            _activePhaseProgress = ComputeNormalizedProgress(recoveryElapsed, recoveryTime);
            yield return null;
        }

        ResetMeleeTelemetry();
        ReturnToLocomotionState();
    }

    private IEnumerator HeavyAttackRoutine()
    {
        _hitTargets.Clear();
        _activeMeleePhase = PlayerMeleePhase.Windup;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;

        Quaternion startRotation = Quaternion.Euler(HeavyStartAngleX, 0f, 0f);
        Quaternion endRotation = Quaternion.Euler(HeavyEndAngleX, 0f, 0f);

        if (weaponPivot != null)
        {
            weaponPivot.localRotation = startRotation;
        }

        SetBladeActive(false);

        float liftDuration = ComputeHeavyLiftDuration();
        float windupElapsed = 0f;
        while (windupElapsed < liftDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            _activePhaseProgress = ComputeNormalizedProgress(windupElapsed, liftDuration);
            yield return null;
        }

        _activePhaseProgress = 1f;

        if (_heavyReleaseRequested == true)
        {
            float remainingWindup = heavyWindup - liftDuration;
            float apexElapsed = 0f;
            while (apexElapsed < remainingWindup)
            {
                apexElapsed = apexElapsed + Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            BeginHeavyChargePhase();

            float maxCharge = heavyMaxChargeTime;
            if (maxCharge < 0.05f)
            {
                maxCharge = 0.05f;
            }

            float chargeElapsed = 0f;
            bool hasFiredChargeReady = false;

            while (chargeElapsed < maxCharge && _heavyReleaseRequested == false)
            {
                chargeElapsed = chargeElapsed + Time.deltaTime;
                _heavyChargeProgress = Mathf.Clamp01(chargeElapsed / maxCharge);
                _activePhaseProgress = _heavyChargeProgress;
                NotifyHeavyChargeReadyIfReached(ref hasFiredChargeReady);
                yield return null;
            }

            if (_heavyReleaseRequested == false)
            {
                _heavyChargeProgress = 1f;
                _activePhaseProgress = 1f;
                NotifyHeavyChargeReadyIfReached(ref hasFiredChargeReady);

                float peakFlashElapsed = 0f;
                while (peakFlashElapsed < HeavyPeakFlashHoldDuration && _heavyReleaseRequested == false)
                {
                    peakFlashElapsed = peakFlashElapsed + Time.deltaTime;
                    yield return null;
                }
            }

            StopHeavyChargeIfActive();
        }

        float finalStaminaCost;
        float finalDamage;
        float finalPoise;
        float slamHitStopDuration;
        ComputeHeavyCommitStats(out finalStaminaCost, out finalDamage, out finalPoise, out slamHitStopDuration);
        _resources.SpendStamina(finalStaminaCost);

        _activeMeleePhase = PlayerMeleePhase.Active;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;
        SetBladeActive(true);

        if (OnMeleeSwingStarted != null)
        {
            OnMeleeSwingStarted.Invoke(PlayerAttackKind.OverheadHeavy);
        }

        float activeElapsed = 0f;
        float hitStopRemaining = 0f;
        bool hasTriggeredHitStop = false;
        bool hasFiredGroundImpact = false;

        while (activeElapsed < heavyActive || hitStopRemaining > 0f)
        {
            StepActiveSwingFrame(
                Time.deltaTime,
                heavyActive,
                finalDamage,
                finalPoise,
                PlayerAttackKind.OverheadHeavy,
                slamHitStopDuration,
                startRotation,
                endRotation,
                true,
                ref activeElapsed,
                ref hitStopRemaining,
                ref hasTriggeredHitStop,
                ref hasFiredGroundImpact
            );

            yield return null;
        }

        if (hasFiredGroundImpact == false)
        {
            hasFiredGroundImpact = true;
            InvokeHeavySlamGroundImpact();
        }

        SetBladeActive(false);
        _activeMeleePhase = PlayerMeleePhase.Recovery;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 1f;

        float recoveryElapsed = 0f;
        while (recoveryElapsed < heavyRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            _activePhaseProgress = ComputeNormalizedProgress(recoveryElapsed, heavyRecovery);
            yield return null;
        }

        ResetMeleeTelemetry();
        ReturnToLocomotionState();
    }

    private void BeginHeavyChargePhase()
    {
        _activeMeleePhase = PlayerMeleePhase.Charging;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;
        _heavyChargeProgress = 0f;
        _isHeavyCharging = true;

        if (OnHeavyChargeStarted != null)
        {
            OnHeavyChargeStarted.Invoke();
        }
    }

    private void NotifyHeavyChargeReadyIfReached(ref bool hasFiredChargeReady)
    {
        if (hasFiredChargeReady == true)
        {
            return;
        }

        if (_heavyChargeProgress < HeavyFullChargeThreshold)
        {
            return;
        }

        hasFiredChargeReady = true;
        if (OnHeavyChargeReady != null)
        {
            OnHeavyChargeReady.Invoke();
        }
    }

    private float ComputeHeavyLiftDuration()
    {
        float liftDuration = heavyWindup * HeavyLiftWindupFraction;
        if (heavyMinHoldForCharge > liftDuration)
        {
            liftDuration = heavyMinHoldForCharge;
        }
        if (liftDuration > heavyWindup)
        {
            liftDuration = heavyWindup;
        }
        if (liftDuration < 0.05f)
        {
            liftDuration = 0.05f;
        }

        return liftDuration;
    }

    private void ComputeHeavyCommitStats(
        out float finalStaminaCost,
        out float finalDamage,
        out float finalPoise,
        out float slamHitStopDuration)
    {
        finalStaminaCost = heavyStaminaCost + (chargedHeavyExtraStamina * _heavyChargeProgress);

        float damageMultiplier = Mathf.Lerp(1f, chargedHeavyDamageMultiplier, _heavyChargeProgress);
        float poiseMultiplier = Mathf.Lerp(1f, chargedHeavyPoiseMultiplier, _heavyChargeProgress);
        finalDamage = heavyDamage * damageMultiplier;
        finalPoise = heavyPoiseDamage * poiseMultiplier;
        slamHitStopDuration = Mathf.Lerp(heavyHitStopDuration, chargedHeavyHitStopDuration, _heavyChargeProgress);
    }

    private void StepActiveSwingFrame(
        float dt,
        float activeDuration,
        float attackDamage,
        float attackPoiseDamage,
        PlayerAttackKind attackKind,
        float hitStopDuration,
        Quaternion startRotation,
        Quaternion endRotation,
        bool useHeavySlamEase,
        ref float activeElapsed,
        ref float hitStopRemaining,
        ref bool hasTriggeredHitStop,
        ref bool hasFiredGroundImpact)
    {
        if (hitStopRemaining > 0f)
        {
            hitStopRemaining = hitStopRemaining - dt;
            if (hitStopRemaining < 0f)
            {
                hitStopRemaining = 0f;
            }

            return;
        }

        activeElapsed = activeElapsed + dt;
        float rawProgress = ComputeNormalizedProgress(activeElapsed, activeDuration);

        float eased;
        if (useHeavySlamEase == true)
        {
            eased = EvaluateHeavySlamEase(rawProgress);
        }
        else
        {
            eased = EvaluateEaseInOutCubic(rawProgress);
        }

        _activePhaseProgress = rawProgress;
        _activeSwingBlend = eased;

        if (weaponPivot != null)
        {
            weaponPivot.localRotation = Quaternion.Slerp(startRotation, endRotation, eased);
        }

        if (useHeavySlamEase == true && hasFiredGroundImpact == false && eased >= HeavyGroundImpactBlendThreshold)
        {
            hasFiredGroundImpact = true;
            InvokeHeavySlamGroundImpact();
        }

        bool landedHit = CheckHitbox(attackDamage, attackPoiseDamage, attackKind);
        if (landedHit == true && hasTriggeredHitStop == false && hitStopDuration > 0f)
        {
            hasTriggeredHitStop = true;
            hitStopRemaining = hitStopDuration;
        }
    }

    private float ComputeNormalizedProgress(float elapsed, float duration)
    {
        if (duration <= 0f)
        {
            return 1f;
        }

        return Mathf.Clamp01(elapsed / duration);
    }

    private void SetBladeActive(bool isActive)
    {
        if (blade != null)
        {
            blade.gameObject.SetActive(isActive);
        }
    }

    private void InvokeHeavySlamGroundImpact()
    {
        if (OnHeavySlamGroundImpact == null)
        {
            return;
        }

        Vector3 impactPos = GetHeavySlamImpactPosition();
        OnHeavySlamGroundImpact.Invoke(impactPos, _heavyChargeProgress);
    }

    private Vector3 GetHeavySlamImpactPosition()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
        {
            forward.Normalize();
        }
        else
        {
            forward = Vector3.forward;
        }

        float feetY = transform.position.y - 1.0f;
        if (_controller != null)
        {
            float halfHeightOffset = (_controller.center.y - (_controller.height * 0.5f)) * transform.lossyScale.y;
            feetY = transform.position.y + halfHeightOffset;
        }

        Vector3 impactPosition = transform.position + (forward * HeavyGroundImpactForwardDistance);
        impactPosition.y = feetY;
        return impactPosition;
    }

    private float EvaluateEaseInOutCubic(float t)
    {
        float clamped = Mathf.Clamp01(t);
        if (clamped < 0.5f)
        {
            return 4f * clamped * clamped * clamped;
        }

        float inv = (-2f * clamped) + 2f;
        return 1f - ((inv * inv * inv) * 0.5f);
    }

    private float EvaluateHeavySlamEase(float t)
    {
        float clamped = Mathf.Clamp01(t);
        float inv = 1f - clamped;
        return 1f - (inv * inv * inv);
    }

    private void HandleShootPressed()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        _stateMachine.SetState(PlayerState.Shooting);
        _chargeTimer = 0f;
        _isCharged = false;

        if (chargeCube != null)
        {
            chargeCube.localScale = _cubeBaseScale;
            chargeCube.gameObject.SetActive(true);
        }

        if (OnRangedChargeStarted != null)
        {
            OnRangedChargeStarted.Invoke();
        }
    }

    private void UpdateRangedCharge()
    {
        if (_stateMachine.IsShooting == false)
        {
            return;
        }

        if (_isCharged == true)
        {
            return;
        }

        _chargeTimer += Time.deltaTime;

        if (chargeCube != null)
        {
            float spinAmount = cubeSpinSpeed * Time.deltaTime;
            chargeCube.Rotate(Vector3.up * spinAmount, Space.Self);
        }

        if (_chargeTimer >= chargeTime)
        {
            _isCharged = true;

            if (chargeCube != null)
            {
                chargeCube.localScale = _cubeBaseScale * ChargedCubeScaleMultiplier;
            }

            if (OnRangedChargeReady != null)
            {
                OnRangedChargeReady.Invoke();
            }
        }
    }

    private void HandleShootReleased()
    {
        if (_stateMachine.IsShooting == false)
        {
            return;
        }

        if (chargeCube != null)
        {
            chargeCube.gameObject.SetActive(false);
        }

        if (OnRangedChargeStopped != null)
        {
            OnRangedChargeStopped.Invoke();
        }

        if (_isCharged == true)
        {
            _resources.SpendStamina(rangedStaminaCost);
            FireRaycast();
        }

        ReturnToLocomotionState();
    }

    private void ReturnToLocomotionState()
    {
        if (_controller != null && _controller.isGrounded == false)
        {
            _stateMachine.SetState(PlayerState.Airborne);
        }
        else
        {
            _stateMachine.SetState(PlayerState.Idle);
        }
    }

    private void FireRaycast()
    {
        if (Camera.main == null)
        {
            return;
        }

        Vector3 screenCenter = new Vector3(0.5f, 0.5f, 0f);
        Ray ray = Camera.main.ViewportPointToRay(screenCenter);

        RaycastHit hit;
        bool hitSomething = Physics.Raycast(ray, out hit, rangedRange, targetLayers);

        Vector3 shotStart = transform.position + (Vector3.up * 0.25f);
        if (chargeCube != null)
        {
            shotStart = chargeCube.position;
        }

        Vector3 shotEnd = ray.origin + (ray.direction * rangedRange);
        if (hitSomething == true)
        {
            shotEnd = hit.point;
        }

        if (OnRangedShotFired != null)
        {
            OnRangedShotFired.Invoke(shotStart, shotEnd);
        }

        if (hitSomething == false)
        {
            return;
        }

        BossHurtbox hurtbox = hit.collider.GetComponent<BossHurtbox>();
        if (hurtbox == null)
        {
            hurtbox = hit.collider.GetComponentInParent<BossHurtbox>();
        }

        if (hurtbox != null)
        {
            hurtbox.ApplyHit(rangedDamage, rangedPoiseDamage, PlayerAttackKind.Ranged);
            return;
        }

        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(rangedDamage);

            Resources targetResources = hit.collider.GetComponentInParent<Resources>();
            if (targetResources != null && rangedPoiseDamage > 0f)
            {
                targetResources.TakePoiseDamage(rangedPoiseDamage);
            }
        }
    }

    private bool CheckHitbox(float attackDamage, float attackPoiseDamage, PlayerAttackKind attackKind)
    {
        if (blade == null)
        {
            return false;
        }

        bool landedNewHit = false;
        Vector3 halfExtents = blade.lossyScale * 0.5f;

        // Reuses _hitboxResults instead of creating a new array every frame; hitCount tells us how many slots are valid this frame
        int hitCount = Physics.OverlapBoxNonAlloc(blade.position, halfExtents, _hitboxResults, blade.rotation, targetLayers);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _hitboxResults[i];

            bool isSelf = col.transform.root == transform;
            if (isSelf == false)
            {
                BossHurtbox hurtbox = col.GetComponent<BossHurtbox>();
                if (hurtbox == null)
                {
                    hurtbox = col.GetComponentInParent<BossHurtbox>();
                }

                if (hurtbox != null && hurtbox.TargetDamageable != null)
                {
                    IDamageable bossTarget = hurtbox.TargetDamageable;
                    bool alreadyHitBoss = _hitTargets.Contains(bossTarget);
                    if (alreadyHitBoss == false)
                    {
                        bool applied = hurtbox.ApplyHit(attackDamage, attackPoiseDamage, attackKind);
                        if (applied == true)
                        {
                            _hitTargets.Add(bossTarget);
                            landedNewHit = true;
                            if (OnMeleeHitLanded != null)
                            {
                                OnMeleeHitLanded.Invoke(blade.position);
                            }
                        }
                    }

                    continue;
                }

                IDamageable target = col.GetComponentInParent<IDamageable>();

                if (target != null)
                {
                    bool alreadyHitThisSwing = _hitTargets.Contains(target);

                    if (alreadyHitThisSwing == false)
                    {
                        _hitTargets.Add(target);
                        target.TakeDamage(attackDamage);
                        landedNewHit = true;

                        if (OnMeleeHitLanded != null)
                        {
                            OnMeleeHitLanded.Invoke(blade.position);
                        }

                        Resources targetResources = col.GetComponentInParent<Resources>();
                        if (targetResources != null && attackPoiseDamage > 0f)
                        {
                            targetResources.TakePoiseDamage(attackPoiseDamage);
                        }
                    }
                }
            }
        }

        return landedNewHit;
    }

    private void OnGUI()
    {
        if (showLegacyOnGuiCrosshair == false)
        {
            return;
        }

        if (_stateMachine.IsShooting == false)
        {
            return;
        }

        float halfSize = CrosshairSize * 0.5f;
        float posX = (Screen.width * 0.5f) - halfSize;
        float posY = (Screen.height * 0.5f) - halfSize;

        Rect crosshairRect = new Rect(posX, posY, CrosshairSize, CrosshairSize);
        GUI.Box(crosshairRect, GUIContent.none);
    }
}