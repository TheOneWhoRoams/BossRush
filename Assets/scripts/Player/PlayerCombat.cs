using System;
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
    [SerializeField] private float lightAttackBufferWindow = 0.16f;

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

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;
    private CharacterController _controller;

    private readonly PlayerMeleeTelemetry _meleeTelemetry = new PlayerMeleeTelemetry();
    private readonly PlayerMeleeHitDetector _meleeHitDetector = new PlayerMeleeHitDetector();
    private readonly PlayerHeavyChargeRunner _heavyChargeRunner = new PlayerHeavyChargeRunner();
    private readonly PlayerRangedAttackRunner _rangedAttackRunner = new PlayerRangedAttackRunner();
    private float _lightAttackBufferTimer;

    public PlayerMeleePhase ActiveMeleePhase { get { return _meleeTelemetry.ActiveMeleePhase; } }
    public PlayerAttackKind ActiveAttackKind { get { return _meleeTelemetry.ActiveAttackKind; } }
    public float ActivePhaseProgress { get { return _meleeTelemetry.ActivePhaseProgress; } }
    public bool IsActiveSwingRightToLeft { get { return _meleeTelemetry.IsActiveSwingRightToLeft; } }
    public float HeavyChargeProgress { get { return _heavyChargeRunner.HeavyChargeProgress; } }
    public bool IsHeavyFullyCharged { get { return _heavyChargeRunner.IsHeavyFullyCharged; } }
    public float ActiveSwingBlend { get { return _meleeTelemetry.ActiveSwingBlend; } }
    public float RangedChargeProgress { get { return _rangedAttackRunner.GetChargeProgress(_stateMachine, chargeTime); } }
    public bool IsRangedCharged { get { return _rangedAttackRunner.IsCharged; } }
    public float RangedRange { get { return rangedRange; } }
    public Transform WeaponPivot { get { return weaponPivot; } }
    public Transform BladeTransform { get { return blade; } }
    public Transform ChargeCubeTransform { get { return chargeCube; } }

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

        _rangedAttackRunner.Initialize(chargeCube);
    }

    private void OnEnable()
    {
        _input.OnLightAttackPressed += TriggerLightAttack;
        _input.OnHeavyAttackPressed += BeginHeavyAttack;
        _input.OnHeavyAttackReleased += ReleaseHeavyAttack;
        _input.OnShootPressed += HandleShootPressed;
        _input.OnShootReleased += HandleShootReleased;
        _resources.OnDied += InterruptCombatActions;
        _stateMachine.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _input.OnLightAttackPressed -= TriggerLightAttack;
        _input.OnHeavyAttackPressed -= BeginHeavyAttack;
        _input.OnHeavyAttackReleased -= ReleaseHeavyAttack;
        _input.OnShootPressed -= HandleShootPressed;
        _input.OnShootReleased -= HandleShootReleased;
        _resources.OnDied -= InterruptCombatActions;
        _stateMachine.OnStateChanged -= HandleStateChanged;

        _heavyChargeRunner.StopChargeIfActive(this);
        _lightAttackBufferTimer = 0f;
        ResetMeleeTelemetry();
    }

    private void Update()
    {
        _rangedAttackRunner.UpdateCharge(this, _stateMachine, _resources, chargeCube, chargeTime, rangedStaminaCost, cubeSpinSpeed);
        TickLightAttackBuffer();
    }

    private void OnGUI()
    {
        _rangedAttackRunner.DrawLegacyCrosshair(showLegacyOnGuiCrosshair, _stateMachine);
    }

    public void TriggerLightAttack()
    {
        if (CanStartAttack() == false)
        {
            if (_stateMachine != null && _stateMachine.CurrentState == PlayerState.Attacking && lightAttackBufferWindow > 0f)
            {
                _lightAttackBufferTimer = lightAttackBufferWindow;
            }
            return;
        }

        _lightAttackBufferTimer = 0f;
        Quaternion startRotation;
        Quaternion endRotation;
        _meleeHitDetector.PrepareNextLightSwing(swingAngle, _meleeTelemetry, out startRotation, out endRotation);

        PlayerLightAttackConfig config = new PlayerLightAttackConfig(
            damage, lightPoiseDamage, staminaCost, windupTime, activeTime, recoveryTime, lightHitStopDuration
        );

        StartCoroutine(_meleeHitDetector.RunLightAttackRoutine(
            this, _stateMachine, _resources, _meleeTelemetry, _heavyChargeRunner,
            weaponPivot, blade, targetLayers, startRotation, endRotation, config
        ));
    }

    public void BeginHeavyAttack()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        _lightAttackBufferTimer = 0f;
        _stateMachine.SetState(PlayerState.Attacking);
        _meleeTelemetry.ActiveAttackKind = PlayerAttackKind.OverheadHeavy;
        _heavyChargeRunner.PrepareHeavyAttack();

        PlayerHeavyAttackConfig config = new PlayerHeavyAttackConfig(
            heavyDamage, heavyPoiseDamage, heavyStaminaCost, heavyWindup, heavyActive, heavyRecovery,
            heavyMinHoldForCharge, heavyMaxChargeTime, chargedHeavyDamageMultiplier, chargedHeavyPoiseMultiplier,
            chargedHeavyExtraStamina, heavyHitStopDuration, chargedHeavyHitStopDuration
        );

        StartCoroutine(_heavyChargeRunner.RunHeavyAttackRoutine(
            this, _resources, _meleeTelemetry, _meleeHitDetector,
            weaponPivot, blade, targetLayers, config
        ));
    }

    public void ReleaseHeavyAttack()
    {
        if (_stateMachine == null || _stateMachine.CurrentState != PlayerState.Attacking)
        {
            return;
        }

        if (_meleeTelemetry.ActiveAttackKind != PlayerAttackKind.OverheadHeavy)
        {
            return;
        }

        _heavyChargeRunner.RequestRelease();
    }

    internal void ResetMeleeTelemetry()
    {
        _meleeTelemetry.Reset();
        _heavyChargeRunner.ResetState();
    }

    internal void ReturnToLocomotionState()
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

    internal void NotifyMeleeSwingStarted(PlayerAttackKind attackKind)
    {
        if (OnMeleeSwingStarted != null)
        {
            OnMeleeSwingStarted.Invoke(attackKind);
        }
    }

    internal void NotifyMeleeHitLanded(Vector3 hitPosition)
    {
        if (OnMeleeHitLanded != null)
        {
            OnMeleeHitLanded.Invoke(hitPosition);
        }
    }

    internal void NotifyHeavyChargeStarted()
    {
        if (OnHeavyChargeStarted != null)
        {
            OnHeavyChargeStarted.Invoke();
        }
    }

    internal void NotifyHeavyChargeReady()
    {
        if (OnHeavyChargeReady != null)
        {
            OnHeavyChargeReady.Invoke();
        }
    }

    internal void NotifyHeavyChargeStopped()
    {
        if (OnHeavyChargeStopped != null)
        {
            OnHeavyChargeStopped.Invoke();
        }
    }

    internal void NotifyHeavySlamGroundImpact()
    {
        if (OnHeavySlamGroundImpact == null)
        {
            return;
        }

        Vector3 impactPos = _meleeHitDetector.GetHeavySlamImpactPosition(transform, _controller);
        OnHeavySlamGroundImpact.Invoke(impactPos, _heavyChargeRunner.HeavyChargeProgress);
    }

    internal void NotifyRangedChargeStarted()
    {
        if (OnRangedChargeStarted != null)
        {
            OnRangedChargeStarted.Invoke();
        }
    }

    internal void NotifyRangedChargeReady()
    {
        if (OnRangedChargeReady != null)
        {
            OnRangedChargeReady.Invoke();
        }
    }

    internal void NotifyRangedChargeStopped()
    {
        if (OnRangedChargeStopped != null)
        {
            OnRangedChargeStopped.Invoke();
        }
    }

    internal void NotifyRangedShotFired(Vector3 shotStart, Vector3 shotEnd)
    {
        if (OnRangedShotFired != null)
        {
            OnRangedShotFired.Invoke(shotStart, shotEnd);
        }
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Staggered)
        {
            InterruptCombatActions();
        }
    }

    private void InterruptCombatActions()
    {
        StopAllCoroutines();
        _meleeHitDetector.ClearHits();
        _rangedAttackRunner.ResetChargeState();

        _heavyChargeRunner.StopChargeIfActive(this);
        _lightAttackBufferTimer = 0f;
        ResetMeleeTelemetry();
        NotifyRangedChargeStopped();

        if (blade != null)
        {
            blade.gameObject.SetActive(false);
        }

        if (chargeCube != null)
        {
            chargeCube.gameObject.SetActive(false);
        }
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

    private void TickLightAttackBuffer()
    {
        if (_lightAttackBufferTimer <= 0f)
        {
            return;
        }

        _lightAttackBufferTimer = _lightAttackBufferTimer - Time.deltaTime;
        if (_lightAttackBufferTimer < 0f)
        {
            _lightAttackBufferTimer = 0f;
        }

        if (CanStartAttack() == true)
        {
            _lightAttackBufferTimer = 0f;
            TriggerLightAttack();
        }
    }

    private void HandleShootPressed()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        _lightAttackBufferTimer = 0f;
        _rangedAttackRunner.BeginCharge(this, _stateMachine, _resources, chargeCube);
    }

    private void HandleShootReleased()
    {
        PlayerRangedAttackConfig config = new PlayerRangedAttackConfig(
            rangedDamage, rangedPoiseDamage, rangedStaminaCost, chargeTime, rangedRange, cubeSpinSpeed
        );
        _rangedAttackRunner.ReleaseCharge(this, _stateMachine, _resources, chargeCube, targetLayers, config);
    }
}
