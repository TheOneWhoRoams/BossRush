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

    private CharacterController _controller;
    private PlayerStateMachine _stateMachine;
    private PlayerCombat _combat;
    private PlayerMotor _motor;

    private readonly PlayerVisualRigCoordinator _coordinator = new PlayerVisualRigCoordinator();
    private PlayerLocomotionSettings _locomotionSettings;
    private PlayerVisualFrameConfig _frameConfig;

    public float LocomotionIntensity
    {
        get { return _coordinator.LocomotionIntensity; }
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _combat = GetComponent<PlayerCombat>();
        _motor = GetComponent<PlayerMotor>();

        if (weaponPivot == null && _combat != null)
        {
            weaponPivot = _combat.WeaponPivot;
        }

        if (chargeCubeRoot == null && _combat != null)
        {
            chargeCubeRoot = _combat.ChargeCubeTransform;
        }

        _coordinator.Initialize(
            gameObject.name, transform, torsoPivot, headPivot, scarfTailPivot, leftHandPivot, rightHandPivot,
            leftFootPivot, rightFootPivot, weaponPivot, chargeCubeRoot, chargeCore, chargeOuterRing,
            chargeReadyHalo, shotBeamMaterial, swordIdleEuler, attackHandLocalOffset, attackSnapSpeed
        );
    }

    private void OnEnable()
    {
        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged += HandleStateChanged;
        }

        if (_combat != null)
        {
            _combat.OnRangedShotFired += HandleRangedShotFired;
            _combat.OnHeavySlamGroundImpact += HandleHeavySlamGroundImpact;
            _combat.OnMeleeHitLanded += HandleMeleeHitLanded;
        }

        _coordinator.ResetOnEnable(transform);
    }

    private void OnDisable()
    {
        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged -= HandleStateChanged;
        }

        if (_combat != null)
        {
            _combat.OnRangedShotFired -= HandleRangedShotFired;
            _combat.OnHeavySlamGroundImpact -= HandleHeavySlamGroundImpact;
            _combat.OnMeleeHitLanded -= HandleMeleeHitLanded;
        }

        _coordinator.HideOnDisable(transform, visualRoot);
    }

    private void OnDestroy()
    {
        _coordinator.Dispose();
    }

    private void LateUpdate()
    {
        SyncRuntimeSettings();
        _coordinator.TickLateUpdate(
            Time.deltaTime, transform, _controller, _stateMachine, _combat, _motor,
            ref _locomotionSettings, ref _frameConfig
        );
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        _coordinator.HandleStateChanged(previousState, newState);
    }

    private void HandleRangedShotFired(Vector3 startPoint, Vector3 endPoint)
    {
        _coordinator.HandleRangedShotFired(startPoint, endPoint, shotBeamDuration, shotBeamThickness);
    }

    private void HandleHeavySlamGroundImpact(Vector3 worldImpactPos, float chargeRatio)
    {
        _coordinator.HandleHeavySlamGroundImpact(worldImpactPos, chargeRatio);
    }

    private void HandleMeleeHitLanded(Vector3 worldHitPos)
    {
        if (_coordinator.MeleeVisuals != null)
        {
            _coordinator.MeleeVisuals.SpawnHitSparks(worldHitPos);
        }
    }

    private void SyncRuntimeSettings()
    {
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

        _frameConfig.VisualRoot = visualRoot;
        _frameConfig.SwordIdleEuler = swordIdleEuler;
        _frameConfig.AttackHandLocalOffset = attackHandLocalOffset;
        _frameConfig.AttackSnapSpeed = attackSnapSpeed;
        _frameConfig.PoseBlendSpeed = poseBlendSpeed;
        _frameConfig.HealAnimationDuration = healAnimationDuration;
        _frameConfig.HealDrinkPeakTime = healDrinkPeakTime;
        _frameConfig.HealHandLocalPos = healHandLocalPos;
        _frameConfig.HealHandDrinkEuler = healHandDrinkEuler;
        _frameConfig.AimLeftHandPos = aimLeftHandPos;
        _frameConfig.AimRightHandPos = aimRightHandPos;
        _frameConfig.ChargeHandOffset = chargeHandOffset;
        _frameConfig.ChargingStartColor = chargingStartColor;
        _frameConfig.ChargingEndColor = chargingEndColor;
        _frameConfig.ChargedReadyColor = chargedReadyColor;
        _frameConfig.ShotBeamDuration = shotBeamDuration;
        _frameConfig.ShotBeamThickness = shotBeamThickness;
    }
}
