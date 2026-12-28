using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStateMachine))]
public class PlayerVisualAnimator : MonoBehaviour
{
    [Header("Body Part Pivots")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform torsoPivot;
    [SerializeField] private Transform headPivot;
    [SerializeField] private Transform scarfTailPivot;
    [SerializeField] private Transform leftHandPivot;
    [SerializeField] private Transform rightHandPivot;
    [SerializeField] private Transform leftFootPivot;
    [SerializeField] private Transform rightFootPivot;

    [Header("Combat & Charge References")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform chargeCubeRoot;
    [SerializeField] private Transform chargeCore;
    [SerializeField] private Transform chargeOuterRing;
    [SerializeField] private Transform chargeReadyHalo;
    [SerializeField] private Material shotBeamMaterial;

    [Header("Gait & Motion Tuning")]
    [SerializeField] private float referenceMoveSpeed = 6f;
#pragma warning disable CS0414
    [SerializeField] private float stepFrequency = 2.6f;
    [SerializeField] private float footStrideLength = 0.34f;
    [SerializeField] private float footLiftHeight = 0.16f;
#pragma warning restore CS0414
    [SerializeField] private float handSwingLength = 0.24f;
    [SerializeField] private float walkBobAmplitude = 0.055f;
    [SerializeField] private float idleBobAmplitude = 0.03f;
    [SerializeField] private float idleBobFrequency = 1.6f;
#pragma warning disable CS0414
    [SerializeField] private float moveLeanAngle = 9f;
#pragma warning restore CS0414
    [SerializeField] private float poseBlendSpeed = 14f;

    [Header("Locomotion Tier Tuning")]
    [SerializeField] private float walkReferenceSpeed = 2.8f;
    [SerializeField] private float walkCadenceHz = 1.10f;
    [SerializeField] private float runCadenceHz = 1.48f;
    [SerializeField] private float sprintCadenceHz = 1.92f;
    [SerializeField] private float walkHalfStride = 0.26f;
    [SerializeField] private float runHalfStride = 0.46f;
    [SerializeField] private float sprintHalfStride = 0.68f;
    [SerializeField] private float walkLiftHeight = 0.15f;
    [SerializeField] private float runLiftHeight = 0.22f;
    [SerializeField] private float sprintLiftHeight = 0.30f;
    [SerializeField] private float walkLeanAngle = 6f;
    [SerializeField] private float runLeanAngle = 13f;
    [SerializeField] private float sprintLeanAngle = 23f;
    [SerializeField] private float sprintCrouchDrop = 0.10f;
    [SerializeField] private float turnBankMaxAngle = 10f;

    [Header("Sword & Attack Pose")]
    [SerializeField] private Vector3 swordIdleEuler = new Vector3(-20f, 8f, -88f);
    [SerializeField] private Vector3 attackHandLocalOffset = new Vector3(0f, 0f, 0.65f);
    [SerializeField] private float attackSnapSpeed = 32f;

    [Header("Healing Pose")]
    [SerializeField] private float healAnimationDuration = 1.5f;
    [SerializeField] private float healDrinkPeakTime = 0.7f;
    [SerializeField] private Vector3 healHandLocalPos = new Vector3(-0.08f, 0.50f, 0.44f);
    [SerializeField] private Vector3 healHandDrinkEuler = new Vector3(-110f, 12f, -22f);

    [Header("Shooting & Charge Telegraph")]
    [SerializeField] private Vector3 aimLeftHandPos = new Vector3(-0.34f, 0.14f, 0.52f);
    [SerializeField] private Vector3 aimRightHandPos = new Vector3(0.54f, -0.06f, -0.08f);
    [SerializeField] private Vector3 chargeHandOffset = new Vector3(0f, 0.02f, 0.42f);
    [SerializeField] private Color chargingStartColor = new Color(0.15f, 0.85f, 1.0f, 1f);
    [SerializeField] private Color chargingEndColor = new Color(1.0f, 0.92f, 0.45f, 1f);
    [SerializeField] private Color chargedReadyColor = new Color(1.0f, 0.78f, 0.12f, 1f);
    [SerializeField] private float shotBeamDuration = 0.14f;
    [SerializeField] private float shotBeamThickness = 0.085f;

    private const float LandingSquashDuration = 0.14f;

    private CharacterController _controller;
    private PlayerStateMachine _stateMachine;
    private PlayerCombat _combat;
    private PlayerMotor _motor;

    private Vector3 _torsoRestPos;
    private Vector3 _headRestPos;
    private Vector3 _leftHandRestPos;
    private Vector3 _rightHandRestPos;
    private Vector3 _leftFootRestPos;
    private Vector3 _rightFootRestPos;
    private Quaternion _scarfRestRot;

    private float _idleTime;
    private float _healTimer;
    private float _landingSquashTimer;
    private bool _wasAirborne;

    private PlayerRangedVisuals _rangedVisuals;
    private PlayerRollVisuals _rollVisuals;
    private PlayerMeleeVisuals _meleeVisuals;
    private PlayerMeleeRig _meleeRig;
    private PlayerLocomotionVisuals _locomotionVisuals;
    private PlayerLocomotionRig _locomotionRig;
    private PlayerLocomotionSettings _locomotionSettings;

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

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _combat = GetComponent<PlayerCombat>();
        _motor = GetComponent<PlayerMotor>();

        if (weaponPivot == null && _combat != null) { weaponPivot = _combat.WeaponPivot; }
        if (chargeCubeRoot == null && _combat != null) { chargeCubeRoot = _combat.ChargeCubeTransform; }

        CacheRestPoses();

        _rangedVisuals = new PlayerRangedVisuals();
        _rangedVisuals.Initialize(gameObject.name, chargeCubeRoot, chargeCore, chargeOuterRing, chargeReadyHalo, shotBeamMaterial);

        _rollVisuals = new PlayerRollVisuals();
        _rollVisuals.Initialize(gameObject.name);

        _meleeVisuals = new PlayerMeleeVisuals();
        _meleeVisuals.Initialize(gameObject.name);

        _locomotionVisuals = new PlayerLocomotionVisuals();
        _locomotionVisuals.Reset(transform);
    }

    private void OnEnable()
    {
        if (_stateMachine != null) { _stateMachine.OnStateChanged += HandleStateChanged; }

        if (_combat != null)
        {
            _combat.OnRangedShotFired += HandleRangedShotFired;
            _combat.OnHeavySlamGroundImpact += HandleHeavySlamGroundImpact;
        }

        if (_locomotionVisuals != null) { _locomotionVisuals.Reset(transform); }
    }

    private void OnDisable()
    {
        if (_stateMachine != null) { _stateMachine.OnStateChanged -= HandleStateChanged; }

        if (_combat != null)
        {
            _combat.OnRangedShotFired -= HandleRangedShotFired;
            _combat.OnHeavySlamGroundImpact -= HandleHeavySlamGroundImpact;
        }

        if (_rangedVisuals != null) { _rangedVisuals.HideShotBeam(); }
        if (_rollVisuals != null)
        {
            _rollVisuals.HideDust();
            _rollVisuals.EnsureResetFromRoll(visualRoot);
        }
        if (_meleeVisuals != null) { _meleeVisuals.HideAll(); }
        if (_locomotionVisuals != null) { _locomotionVisuals.Reset(transform); }
    }

    private void OnDestroy()
    {
        if (_rangedVisuals != null) { _rangedVisuals.Dispose(); _rangedVisuals = null; }
        if (_rollVisuals != null) { _rollVisuals.Dispose(); _rollVisuals = null; }
        if (_meleeVisuals != null) { _meleeVisuals.Dispose(); _meleeVisuals = null; }
        _locomotionVisuals = null;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (_rangedVisuals != null) { _rangedVisuals.UpdateShotBeam(dt, shotBeamDuration, shotBeamThickness); }
        if (_rollVisuals != null) { _rollVisuals.TickDust(dt); }
        if (_meleeVisuals != null) { _meleeVisuals.TickVfx(dt); }

        if (_stateMachine == null) { return; }

        if (_stateMachine.IsDead == true)
        {
            if (_rollVisuals != null) { _rollVisuals.EnsureResetFromRoll(visualRoot); }
            if (_meleeVisuals != null) { _meleeVisuals.NotifyAttackInactive(); }
            if (_locomotionVisuals != null) { _locomotionVisuals.NotifyNonLocomotionState(transform, dt); }
            return;
        }

        _idleTime = _idleTime + dt;
        SyncLocomotionSettings();
        UpdateSpeedAndLanding(dt);

        PlayerState state = _stateMachine.CurrentState;
        if (state != PlayerState.Rolling && _rollVisuals != null) { _rollVisuals.EnsureResetFromRoll(visualRoot); }
        if (state != PlayerState.Attacking && _meleeVisuals != null) { _meleeVisuals.NotifyAttackInactive(); }

        if (state == PlayerState.Rolling) { AnimateRollPose(dt); }
        else if (state == PlayerState.Staggered) { AnimateStaggerPose(dt); }
        else if (state == PlayerState.Airborne) { AnimateAirbornePose(dt); }
        else if (state == PlayerState.Healing) { AnimateHealingPose(dt); }
        else if (state == PlayerState.Shooting) { AnimateShootingPose(dt); }
        else if (state == PlayerState.Attacking) { AnimateAttackPose(dt); }
        else { AnimateLocomotionPose(dt); }

        UpdateChargeVisuals(dt, state == PlayerState.Shooting);
        if (state != PlayerState.Rolling) { ApplyLandingSquash(dt); }
    }

    private void CacheRestPoses()
    {
        if (torsoPivot != null) { _torsoRestPos = torsoPivot.localPosition; }
        if (headPivot != null) { _headRestPos = headPivot.localPosition; }
        if (leftHandPivot != null) { _leftHandRestPos = leftHandPivot.localPosition; }
        if (rightHandPivot != null) { _rightHandRestPos = rightHandPivot.localPosition; }
        if (leftFootPivot != null) { _leftFootRestPos = leftFootPivot.localPosition; }
        if (rightFootPivot != null) { _rightFootRestPos = rightFootPivot.localPosition; }
        if (scarfTailPivot != null) { _scarfRestRot = scarfTailPivot.localRotation; }

        _meleeRig.PlayerTransform = transform;
        _meleeRig.TorsoPivot = torsoPivot;
        _meleeRig.HeadPivot = headPivot;
        _meleeRig.ScarfTailPivot = scarfTailPivot;
        _meleeRig.LeftHandPivot = leftHandPivot;
        _meleeRig.RightHandPivot = rightHandPivot;
        _meleeRig.LeftFootPivot = leftFootPivot;
        _meleeRig.RightFootPivot = rightFootPivot;
        _meleeRig.WeaponPivot = weaponPivot;
        _meleeRig.TorsoRestPos = _torsoRestPos;
        _meleeRig.HeadRestPos = _headRestPos;
        _meleeRig.LeftHandRestPos = _leftHandRestPos;
        _meleeRig.RightHandRestPos = _rightHandRestPos;
        _meleeRig.LeftFootRestPos = _leftFootRestPos;
        _meleeRig.RightFootRestPos = _rightFootRestPos;
        _meleeRig.ScarfRestRot = _scarfRestRot;
        _meleeRig.SwordIdleEuler = swordIdleEuler;
        _meleeRig.AttackHandOffset = attackHandLocalOffset;
        _meleeRig.AttackSnapSpeed = attackSnapSpeed;

        _locomotionRig.TorsoPivot = torsoPivot;
        _locomotionRig.HeadPivot = headPivot;
        _locomotionRig.ScarfTailPivot = scarfTailPivot;
        _locomotionRig.LeftHandPivot = leftHandPivot;
        _locomotionRig.RightHandPivot = rightHandPivot;
        _locomotionRig.LeftFootPivot = leftFootPivot;
        _locomotionRig.RightFootPivot = rightFootPivot;
        _locomotionRig.TorsoRestPos = _torsoRestPos;
        _locomotionRig.HeadRestPos = _headRestPos;
        _locomotionRig.LeftHandRestPos = _leftHandRestPos;
        _locomotionRig.RightHandRestPos = _rightHandRestPos;
        _locomotionRig.LeftFootRestPos = _leftFootRestPos;
        _locomotionRig.RightFootRestPos = _rightFootRestPos;
        _locomotionRig.ScarfRestRot = _scarfRestRot;
        _locomotionRig.SwordIdleEuler = swordIdleEuler;
    }

    private void SyncLocomotionSettings()
    {
        _locomotionRig.SwordIdleEuler = swordIdleEuler;
        _locomotionSettings.WalkSpeed = walkReferenceSpeed;
        _locomotionSettings.FallbackRunSpeed = referenceMoveSpeed;
        _locomotionSettings.FallbackSprintSpeed = 9.5f;
        _locomotionSettings.WalkCadenceHz = walkCadenceHz;
        _locomotionSettings.RunCadenceHz = runCadenceHz;
        _locomotionSettings.SprintCadenceHz = sprintCadenceHz;
        _locomotionSettings.WalkHalfStride = walkHalfStride;
        _locomotionSettings.RunHalfStride = runHalfStride;
        _locomotionSettings.SprintHalfStride = sprintHalfStride;
        _locomotionSettings.WalkLiftHeight = walkLiftHeight;
        _locomotionSettings.RunLiftHeight = runLiftHeight;
        _locomotionSettings.SprintLiftHeight = sprintLiftHeight;
        _locomotionSettings.HandSwingLength = handSwingLength;
        _locomotionSettings.WalkBobAmplitude = walkBobAmplitude;
        _locomotionSettings.IdleBobAmplitude = idleBobAmplitude;
        _locomotionSettings.IdleBobFrequency = idleBobFrequency;
        _locomotionSettings.WalkLeanAngle = walkLeanAngle;
        _locomotionSettings.RunLeanAngle = runLeanAngle;
        _locomotionSettings.SprintLeanAngle = sprintLeanAngle;
        _locomotionSettings.SprintCrouchDrop = sprintCrouchDrop;
        _locomotionSettings.TurnBankMaxAngle = turnBankMaxAngle;
        _locomotionSettings.PoseBlendSpeed = poseBlendSpeed;
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Healing) { _healTimer = 0f; }
        if (newState == PlayerState.Shooting && _rangedVisuals != null) { _rangedVisuals.ResetChargeSpin(); }
        if (previousState == PlayerState.Airborne && newState != PlayerState.Airborne && newState != PlayerState.Dead)
        {
            _landingSquashTimer = LandingSquashDuration;
        }
    }

    private void HandleRangedShotFired(Vector3 startPoint, Vector3 endPoint)
    {
        if (_rangedVisuals != null) { _rangedVisuals.HandleRangedShotFired(startPoint, endPoint, shotBeamDuration, shotBeamThickness); }
    }

    private void HandleHeavySlamGroundImpact(Vector3 worldImpactPos, float chargeRatio)
    {
        if (_meleeVisuals != null) { _meleeVisuals.SpawnGroundImpact(worldImpactPos, chargeRatio); }
    }

    private void UpdateSpeedAndLanding(float dt)
    {
        if (_locomotionVisuals != null)
        {
            _locomotionVisuals.UpdateLocomotionState(dt, _controller, _stateMachine, _motor, transform, ref _locomotionSettings);
        }

        bool isAirborneNow = _stateMachine.CurrentState == PlayerState.Airborne;
        if (_wasAirborne == true && isAirborneNow == false)
        {
            _landingSquashTimer = LandingSquashDuration;
        }
        _wasAirborne = isAirborneNow;
    }

    private void AnimateLocomotionPose(float dt)
    {
        if (_locomotionVisuals == null) { return; }

        bool suppressRightHand = _stateMachine.CurrentState == PlayerState.Attacking;
        _locomotionVisuals.AnimateLocomotionPose(dt, _idleTime, suppressRightHand, ref _locomotionRig, ref _locomotionSettings);
    }

    private void AnimateFeetLocomotion(float blend, float intensityScale)
    {
        if (_locomotionVisuals == null) { return; }

        _locomotionVisuals.AnimateFeetLocomotion(blend, intensityScale, ref _locomotionRig, ref _locomotionSettings);
    }

    private void AnimateAirbornePose(float dt)
    {
        float blend = Mathf.Clamp01(poseBlendSpeed * dt);
        float riseFactor = Mathf.Clamp(_controller.velocity.y / 8f, -1f, 1f);

        SetPivotTarget(torsoPivot, _torsoRestPos + new Vector3(0f, 0.05f * riseFactor, 0f), Quaternion.Euler(-8f * riseFactor, 0f, 0f), blend);
        SetPivotTarget(headPivot, _headRestPos + new Vector3(0f, 0.07f * riseFactor, 0f), Quaternion.Euler(-6f * riseFactor, 0f, 0f), blend);
        AnimateScarf(dt, 1f);
        SetPivotTarget(leftFootPivot, _leftFootRestPos + new Vector3(0f, 0.16f, -0.10f), Quaternion.Euler(28f, 0f, 0f), blend);
        SetPivotTarget(rightFootPivot, _rightFootRestPos + new Vector3(0f, 0.10f, 0.14f), Quaternion.Euler(-18f, 0f, 0f), blend);
        SetPivotTarget(leftHandPivot, _leftHandRestPos + new Vector3(-0.08f, 0.22f, 0.06f), Quaternion.Euler(-35f, 0f, 18f), blend);

        if (_stateMachine.CurrentState != PlayerState.Attacking)
        {
            SetPivotTarget(
                rightHandPivot,
                _rightHandRestPos + new Vector3(0.08f, 0.18f, 0.04f),
                Quaternion.Euler(swordIdleEuler.x - 16f, swordIdleEuler.y, swordIdleEuler.z - 12f),
                blend
            );
        }
    }

    private void AnimateRollPose(float dt)
    {
        if (_rollVisuals != null)
        {
            _rollVisuals.Animate(
                dt, _motor, transform, visualRoot, torsoPivot, headPivot,
                leftFootPivot, rightFootPivot, leftHandPivot, rightHandPivot,
                _torsoRestPos, _headRestPos, _leftFootRestPos, _rightFootRestPos,
                _leftHandRestPos, _rightHandRestPos, swordIdleEuler
            );
        }

        AnimateScarf(dt, 1f);
    }

    private void AnimateStaggerPose(float dt)
    {
        float blend = Mathf.Clamp01(18f * dt);
        float wobble = Mathf.Sin(_idleTime * 22f) * 6f;

        SetPivotTarget(torsoPivot, _torsoRestPos + new Vector3(0f, -0.04f, -0.08f), Quaternion.Euler(-16f, wobble, 0f), blend);
        SetPivotTarget(headPivot, _headRestPos + new Vector3(0f, -0.05f, -0.12f), Quaternion.Euler(-22f, -wobble, 0f), blend);
        SetPivotTarget(leftHandPivot, _leftHandRestPos + new Vector3(-0.14f, 0.12f, -0.12f), Quaternion.Euler(-40f, 0f, 25f), blend);
        SetPivotTarget(rightHandPivot, _rightHandRestPos + new Vector3(0.14f, 0.12f, -0.12f), Quaternion.Euler(-45f, 0f, -25f), blend);
        SetPivotTarget(leftFootPivot, _leftFootRestPos, Quaternion.identity, blend);
        SetPivotTarget(rightFootPivot, _rightFootRestPos, Quaternion.identity, blend);
        AnimateScarf(dt, 0.4f);
    }

    private void AnimateHealingPose(float dt)
    {
        float blend = Mathf.Clamp01(poseBlendSpeed * dt);
        _healTimer = _healTimer + dt;

        float raiseDuration = 0.32f;
        float lowerStart = Mathf.Max(healDrinkPeakTime + 0.35f, healAnimationDuration - 0.35f);
        float drinkWeight = 0f;
        if (_healTimer < raiseDuration)
        {
            drinkWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_healTimer / raiseDuration));
        }
        else if (_healTimer <= lowerStart)
        {
            drinkWeight = 1f;
        }
        else
        {
            float lowerDuration = Mathf.Max(0.1f, healAnimationDuration - lowerStart);
            drinkWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_healTimer - lowerStart) / lowerDuration));
        }

        float gulpBob = Mathf.Sin(_healTimer * 10f) * 0.02f * drinkWeight;

        AnimateFeetLocomotion(blend, 0.85f);
        AnimateScarf(dt, LocomotionIntensity * 0.65f);

        SetPivotTarget(torsoPivot, _torsoRestPos + new Vector3(0f, gulpBob * 0.5f, 0f), Quaternion.Euler(-6f * drinkWeight, 0f, 0f), blend);
        SetPivotTarget(headPivot, _headRestPos + new Vector3(0f, 0.02f * drinkWeight, -0.04f * drinkWeight), Quaternion.Euler(-18f * drinkWeight, 0f, 0f), blend);

        Vector3 targetLeftPos = Vector3.Lerp(_leftHandRestPos, healHandLocalPos, drinkWeight);
        targetLeftPos.y = targetLeftPos.y + gulpBob;
        SetPivotTarget(leftHandPivot, targetLeftPos, Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(healHandDrinkEuler), drinkWeight), blend);

        SetPivotTarget(
            rightHandPivot,
            _rightHandRestPos + new Vector3(0.06f * drinkWeight, -0.04f * drinkWeight, -0.04f * drinkWeight),
            Quaternion.Euler(swordIdleEuler.x + (12f * drinkWeight), swordIdleEuler.y, swordIdleEuler.z),
            blend
        );
    }

    private void AnimateShootingPose(float dt)
    {
        float blend = Mathf.Clamp01(16f * dt);

        AnimateFeetLocomotion(blend, 0.80f);
        AnimateScarf(dt, 0.35f + (LocomotionIntensity * 0.55f));

        float chargeProgress = 0f;
        bool isCharged = false;
        if (_combat != null)
        {
            chargeProgress = _combat.RangedChargeProgress;
            isCharged = _combat.IsRangedCharged;
        }

        float recoilJitter = 0f;
        if (isCharged == true) { recoilJitter = Mathf.Sin(_idleTime * 28f) * 0.012f; }

        SetPivotTarget(torsoPivot, _torsoRestPos + new Vector3(0f, 0.02f, 0f), Quaternion.Euler(4f, 18f, 0f), blend);
        SetPivotTarget(headPivot, _headRestPos + new Vector3(0f, 0.01f, 0.02f), Quaternion.Euler(2f, 0f, 0f), blend);
        SetPivotTarget(leftHandPivot, aimLeftHandPos + new Vector3(recoilJitter, recoilJitter, -0.05f * chargeProgress), Quaternion.identity, blend);
        SetPivotTarget(rightHandPivot, aimRightHandPos, Quaternion.Euler(swordIdleEuler.x - 10f, swordIdleEuler.y + 18f, swordIdleEuler.z - 8f), blend);
    }

    private void AnimateAttackPose(float dt)
    {
        if (_meleeVisuals == null) { return; }

        _meleeRig.SwordIdleEuler = swordIdleEuler;
        _meleeRig.AttackHandOffset = attackHandLocalOffset;
        _meleeRig.AttackSnapSpeed = attackSnapSpeed;
        _meleeVisuals.AnimateAttack(dt, _combat, ref _meleeRig);
    }

    private void AnimateScarf(float dt, float intensity)
    {
        if (_locomotionVisuals == null) { return; }

        _locomotionVisuals.AnimateScarf(dt, _idleTime, intensity, ref _locomotionRig);
    }

    private void UpdateChargeVisuals(float dt, bool isShooting)
    {
        if (_rangedVisuals == null) { return; }

        float progress = 0f;
        bool isCharged = false;
        if (_combat != null)
        {
            progress = _combat.RangedChargeProgress;
            isCharged = _combat.IsRangedCharged;
        }

        _rangedVisuals.UpdateChargeVisuals(
            dt, _idleTime, isShooting, progress, isCharged,
            leftHandPivot, chargeHandOffset, chargingStartColor, chargingEndColor, chargedReadyColor
        );
    }

    private void ApplyLandingSquash(float dt)
    {
        if (visualRoot == null) { return; }

        if (_landingSquashTimer > 0f)
        {
            _landingSquashTimer = _landingSquashTimer - dt;
            if (_landingSquashTimer < 0f) { _landingSquashTimer = 0f; }

            float t = _landingSquashTimer / LandingSquashDuration;
            float squashY = Mathf.Lerp(1f, 0.84f, t);
            float stretchXZ = Mathf.Lerp(1f, 1.12f, t);
            visualRoot.localScale = new Vector3(stretchXZ, squashY, stretchXZ);
        }
        else if (visualRoot.localScale != Vector3.one)
        {
            visualRoot.localScale = Vector3.one;
        }
    }

    private void SetPivotTarget(Transform pivot, Vector3 targetLocalPos, Quaternion targetLocalRot, float blend)
    {
        if (pivot == null) { return; }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, targetLocalPos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetLocalRot, blend);
    }
}
