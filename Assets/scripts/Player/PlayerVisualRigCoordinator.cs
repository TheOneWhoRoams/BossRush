using UnityEngine;

public struct PlayerVisualFrameConfig
{
    public Transform VisualRoot;
    public Vector3 SwordIdleEuler;
    public Vector3 AttackHandLocalOffset;
    public float AttackSnapSpeed;
    public float PoseBlendSpeed;
    public float HealAnimationDuration;
    public float HealDrinkPeakTime;
    public Vector3 HealHandLocalPos;
    public Vector3 HealHandDrinkEuler;
    public Vector3 AimLeftHandPos;
    public Vector3 AimRightHandPos;
    public Vector3 ChargeHandOffset;
    public Color ChargingStartColor;
    public Color ChargingEndColor;
    public Color ChargedReadyColor;
    public float ShotBeamDuration;
    public float ShotBeamThickness;
}

public class PlayerVisualRigCoordinator
{
    private const float LandingSquashDuration = 0.14f;

    private float _idleTime;
    private float _healTimer;
    private float _landingSquashTimer;
    private bool _wasAirborne;

    private PlayerRangedVisuals _rangedVisuals;
    private PlayerRollVisuals _rollVisuals;
    private PlayerMeleeVisuals _meleeVisuals;
    private PlayerLocomotionVisuals _locomotionVisuals;
    private PlayerMeleeRig _meleeRig;
    private PlayerLocomotionRig _locomotionRig;
    private readonly PlayerActionPoseHelper _actionPoseHelper = new PlayerActionPoseHelper();

    public PlayerMeleeVisuals MeleeVisuals { get { return _meleeVisuals; } }

    public float LocomotionIntensity
    {
        get
        {
            if (_locomotionVisuals != null)
            {
                return _locomotionVisuals.LocomotionIntensity;
            }

            return 0f;
        }
    }

    public void Initialize(
        string ownerName,
        Transform playerTransform,
        Transform torsoPivot,
        Transform headPivot,
        Transform scarfTailPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform weaponPivot,
        Transform chargeCubeRoot,
        Transform chargeCore,
        Transform chargeOuterRing,
        Transform chargeReadyHalo,
        Material shotBeamMaterial,
        Vector3 swordIdleEuler,
        Vector3 attackHandLocalOffset,
        float attackSnapSpeed)
    {
        _actionPoseHelper.PopulateRigs(
            playerTransform, torsoPivot, headPivot, scarfTailPivot, leftHandPivot, rightHandPivot,
            leftFootPivot, rightFootPivot, weaponPivot, swordIdleEuler, attackHandLocalOffset,
            attackSnapSpeed, out _locomotionRig, out _meleeRig
        );

        _rangedVisuals = new PlayerRangedVisuals();
        _rangedVisuals.Initialize(ownerName, chargeCubeRoot, chargeCore, chargeOuterRing, chargeReadyHalo, shotBeamMaterial);

        _rollVisuals = new PlayerRollVisuals();
        _rollVisuals.Initialize(ownerName);

        _meleeVisuals = new PlayerMeleeVisuals();
        _meleeVisuals.Initialize(ownerName);

        _locomotionVisuals = new PlayerLocomotionVisuals();
        _locomotionVisuals.Reset(playerTransform);
    }

    public void ResetOnEnable(Transform playerTransform)
    {
        if (_locomotionVisuals != null)
        {
            _locomotionVisuals.Reset(playerTransform);
        }
    }

    public void HideOnDisable(Transform playerTransform, Transform visualRoot)
    {
        if (_rangedVisuals != null)
        {
            _rangedVisuals.HideShotBeam();
        }

        if (_rollVisuals != null)
        {
            _rollVisuals.HideDust();
            _rollVisuals.EnsureResetFromRoll(visualRoot);
        }

        if (_meleeVisuals != null)
        {
            _meleeVisuals.HideAll();
        }

        if (_locomotionVisuals != null)
        {
            _locomotionVisuals.Reset(playerTransform);
        }
    }

    public void Dispose()
    {
        if (_rangedVisuals != null)
        {
            _rangedVisuals.Dispose();
            _rangedVisuals = null;
        }

        if (_rollVisuals != null)
        {
            _rollVisuals.Dispose();
            _rollVisuals = null;
        }

        if (_meleeVisuals != null)
        {
            _meleeVisuals.Dispose();
            _meleeVisuals = null;
        }

        _locomotionVisuals = null;
    }

    public void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Healing)
        {
            _healTimer = 0f;
        }

        if (newState == PlayerState.Shooting && _rangedVisuals != null)
        {
            _rangedVisuals.ResetChargeSpin();
        }

        if (previousState == PlayerState.Airborne && newState != PlayerState.Airborne && newState != PlayerState.Dead)
        {
            _landingSquashTimer = LandingSquashDuration;
        }
    }

    public void HandleRangedShotFired(Vector3 startPoint, Vector3 endPoint, float shotBeamDuration, float shotBeamThickness)
    {
        if (_rangedVisuals != null)
        {
            _rangedVisuals.HandleRangedShotFired(startPoint, endPoint, shotBeamDuration, shotBeamThickness);
        }
    }

    public void HandleHeavySlamGroundImpact(Vector3 worldImpactPos, float chargeRatio)
    {
        if (_meleeVisuals != null)
        {
            _meleeVisuals.SpawnGroundImpact(worldImpactPos, chargeRatio);
        }
    }

    public void TickLateUpdate(
        float dt,
        Transform playerTransform,
        CharacterController controller,
        PlayerStateMachine stateMachine,
        PlayerCombat combat,
        PlayerMotor motor,
        ref PlayerLocomotionSettings locomotionSettings,
        ref PlayerVisualFrameConfig frameConfig)
    {
        TickActiveVfx(dt, frameConfig.ShotBeamDuration, frameConfig.ShotBeamThickness);

        if (stateMachine == null)
        {
            return;
        }

        if (stateMachine.IsDead == true)
        {
            HandleDeadVisualTick(dt, playerTransform, frameConfig.VisualRoot);
            return;
        }

        _idleTime = _idleTime + dt;
        _locomotionRig.SwordIdleEuler = frameConfig.SwordIdleEuler;
        UpdateSpeedAndLanding(dt, playerTransform, controller, stateMachine, motor, ref locomotionSettings);

        PlayerState state = stateMachine.CurrentState;
        if (state != PlayerState.Rolling && _rollVisuals != null)
        {
            _rollVisuals.EnsureResetFromRoll(frameConfig.VisualRoot);
        }

        if (state != PlayerState.Attacking && _meleeVisuals != null)
        {
            _meleeVisuals.NotifyAttackInactive();
        }

        DispatchStatePose(dt, state, playerTransform, controller, stateMachine, combat, motor, ref locomotionSettings, ref frameConfig);
        UpdateChargeVisuals(dt, state == PlayerState.Shooting, combat, ref frameConfig);

        if (state != PlayerState.Rolling)
        {
            _actionPoseHelper.ApplyLandingSquash(dt, LandingSquashDuration, ref _landingSquashTimer, frameConfig.VisualRoot);
        }
    }

    private void TickActiveVfx(float dt, float shotBeamDuration, float shotBeamThickness)
    {
        if (_rangedVisuals != null)
        {
            _rangedVisuals.UpdateShotBeam(dt, shotBeamDuration, shotBeamThickness);
        }

        if (_rollVisuals != null)
        {
            _rollVisuals.TickDust(dt);
        }

        if (_meleeVisuals != null)
        {
            _meleeVisuals.TickVfx(dt);
        }
    }

    private void HandleDeadVisualTick(float dt, Transform playerTransform, Transform visualRoot)
    {
        if (_rollVisuals != null)
        {
            _rollVisuals.EnsureResetFromRoll(visualRoot);
        }

        if (_meleeVisuals != null)
        {
            _meleeVisuals.NotifyAttackInactive();
        }

        if (_locomotionVisuals != null)
        {
            _locomotionVisuals.NotifyNonLocomotionState(playerTransform, dt);
        }
    }

    private void UpdateSpeedAndLanding(
        float dt,
        Transform playerTransform,
        CharacterController controller,
        PlayerStateMachine stateMachine,
        PlayerMotor motor,
        ref PlayerLocomotionSettings locomotionSettings)
    {
        if (_locomotionVisuals != null)
        {
            _locomotionVisuals.UpdateLocomotionState(dt, controller, stateMachine, motor, playerTransform, ref locomotionSettings);
        }

        bool isAirborneNow = stateMachine.CurrentState == PlayerState.Airborne;
        if (_wasAirborne == true && isAirborneNow == false)
        {
            _landingSquashTimer = LandingSquashDuration;
        }

        _wasAirborne = isAirborneNow;
    }

    private void DispatchStatePose(
        float dt,
        PlayerState state,
        Transform playerTransform,
        CharacterController controller,
        PlayerStateMachine stateMachine,
        PlayerCombat combat,
        PlayerMotor motor,
        ref PlayerLocomotionSettings locomotionSettings,
        ref PlayerVisualFrameConfig frameConfig)
    {
        if (state == PlayerState.Rolling)
        {
            AnimateRollPose(dt, playerTransform, motor, ref frameConfig);
        }
        else if (state == PlayerState.Staggered)
        {
            _actionPoseHelper.AnimateStaggerPose(dt, _idleTime, _locomotionVisuals, ref _locomotionRig);
        }
        else if (state == PlayerState.Airborne)
        {
            bool suppressRightHand = stateMachine.CurrentState == PlayerState.Attacking;
            _actionPoseHelper.AnimateAirbornePose(
                dt, _idleTime, frameConfig.PoseBlendSpeed, controller.velocity.y,
                suppressRightHand, frameConfig.SwordIdleEuler, _locomotionVisuals, ref _locomotionRig
            );
        }
        else if (state == PlayerState.Healing)
        {
            _actionPoseHelper.AnimateHealingPose(
                dt, _idleTime, ref _healTimer, frameConfig.PoseBlendSpeed, frameConfig.HealAnimationDuration,
                frameConfig.HealDrinkPeakTime, frameConfig.HealHandLocalPos, frameConfig.HealHandDrinkEuler,
                frameConfig.SwordIdleEuler, LocomotionIntensity, _locomotionVisuals, ref _locomotionRig, ref locomotionSettings
            );
        }
        else if (state == PlayerState.Shooting)
        {
            float chargeProgress = 0f;
            bool isCharged = false;
            if (combat != null)
            {
                chargeProgress = combat.RangedChargeProgress;
                isCharged = combat.IsRangedCharged;
            }

            _actionPoseHelper.AnimateShootingPose(
                dt, _idleTime, chargeProgress, isCharged, frameConfig.AimLeftHandPos, frameConfig.AimRightHandPos,
                frameConfig.SwordIdleEuler, LocomotionIntensity, _locomotionVisuals, ref _locomotionRig, ref locomotionSettings
            );
        }
        else if (state == PlayerState.Attacking)
        {
            if (_meleeVisuals != null)
            {
                _meleeRig.SwordIdleEuler = frameConfig.SwordIdleEuler;
                _meleeRig.AttackHandOffset = frameConfig.AttackHandLocalOffset;
                _meleeRig.AttackSnapSpeed = frameConfig.AttackSnapSpeed;
                _meleeVisuals.AnimateAttack(dt, combat, ref _meleeRig);
            }
        }
        else if (_locomotionVisuals != null)
        {
            bool suppressRightHand = stateMachine.CurrentState == PlayerState.Attacking;
            _locomotionVisuals.AnimateLocomotionPose(dt, _idleTime, suppressRightHand, ref _locomotionRig, ref locomotionSettings);
        }
    }

    private void AnimateRollPose(float dt, Transform playerTransform, PlayerMotor motor, ref PlayerVisualFrameConfig frameConfig)
    {
        if (_rollVisuals != null)
        {
            _rollVisuals.Animate(
                dt, motor, playerTransform, frameConfig.VisualRoot, _locomotionRig.TorsoPivot, _locomotionRig.HeadPivot,
                _locomotionRig.LeftFootPivot, _locomotionRig.RightFootPivot, _locomotionRig.LeftHandPivot, _locomotionRig.RightHandPivot,
                _locomotionRig.TorsoRestPos, _locomotionRig.HeadRestPos, _locomotionRig.LeftFootRestPos,
                _locomotionRig.RightFootRestPos, _locomotionRig.LeftHandRestPos, _locomotionRig.RightHandRestPos,
                frameConfig.SwordIdleEuler
            );
        }

        if (_locomotionVisuals != null)
        {
            _locomotionVisuals.AnimateScarf(dt, _idleTime, 1f, ref _locomotionRig);
        }
    }

    private void UpdateChargeVisuals(float dt, bool isShooting, PlayerCombat combat, ref PlayerVisualFrameConfig frameConfig)
    {
        if (_rangedVisuals == null)
        {
            return;
        }

        float progress = 0f;
        bool isCharged = false;
        if (combat != null)
        {
            progress = combat.RangedChargeProgress;
            isCharged = combat.IsRangedCharged;
        }

        _rangedVisuals.UpdateChargeVisuals(
            dt, _idleTime, isShooting, progress, isCharged,
            _locomotionRig.LeftHandPivot, frameConfig.ChargeHandOffset,
            frameConfig.ChargingStartColor, frameConfig.ChargingEndColor, frameConfig.ChargedReadyColor
        );
    }
}
