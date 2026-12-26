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
    [SerializeField] private float stepFrequency = 2.6f;
    [SerializeField] private float footStrideLength = 0.34f;
    [SerializeField] private float footLiftHeight = 0.16f;
    [SerializeField] private float handSwingLength = 0.24f;
    [SerializeField] private float walkBobAmplitude = 0.055f;
    [SerializeField] private float idleBobAmplitude = 0.03f;
    [SerializeField] private float idleBobFrequency = 1.6f;
    [SerializeField] private float moveLeanAngle = 9f;
    [SerializeField] private float poseBlendSpeed = 14f;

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

    private const float SpeedEpsilon = 0.05f;
    private const float LandingSquashDuration = 0.14f;
    private const float TwoPi = Mathf.PI * 2f;

    private CharacterController _controller;
    private PlayerStateMachine _stateMachine;
    private PlayerCombat _combat;

    private Vector3 _torsoRestPos;
    private Vector3 _headRestPos;
    private Vector3 _leftHandRestPos;
    private Vector3 _rightHandRestPos;
    private Vector3 _leftFootRestPos;
    private Vector3 _rightFootRestPos;
    private Quaternion _scarfRestRot;

    private float _gaitPhase;
    private float _idleTime;
    private float _smoothedSpeedNorm;
    private float _healTimer;
    private float _chargeSpinAngle;
    private float _landingSquashTimer;
    private bool _wasAirborne;

    private Renderer[] _chargeCoreRenderers;
    private Renderer[] _chargeRingRenderers;
    private MaterialPropertyBlock _chargePropertyBlock;
    private int _baseColorPropId;
    private int _emissionColorPropId;
    private int _legacyColorPropId;

    private Transform _shotBeamTransform;
    private float _shotBeamTimer;
    private float _shotBeamLength;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _combat = GetComponent<PlayerCombat>();

        if (weaponPivot == null && _combat != null)
        {
            weaponPivot = _combat.WeaponPivot;
        }

        if (chargeCubeRoot == null && _combat != null)
        {
            chargeCubeRoot = _combat.ChargeCubeTransform;
        }

        CacheRestPoses();
        InitializeChargeVisuals();
        InitializeShotBeam();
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
        }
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
        }

        HideShotBeam();
    }

    private void OnDestroy()
    {
        if (_shotBeamTransform != null)
        {
            Destroy(_shotBeamTransform.gameObject);
        }
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        UpdateShotBeam(dt);

        if (_stateMachine == null)
        {
            return;
        }

        if (_stateMachine.IsDead == true)
        {
            return;
        }

        _idleTime = _idleTime + dt;
        UpdateSpeedAndLanding(dt);

        PlayerState state = _stateMachine.CurrentState;

        if (state == PlayerState.Rolling)
        {
            AnimateRollPose(dt);
        }
        else if (state == PlayerState.Staggered)
        {
            AnimateStaggerPose(dt);
        }
        else if (state == PlayerState.Airborne)
        {
            AnimateAirbornePose(dt);
        }
        else if (state == PlayerState.Healing)
        {
            AnimateHealingPose(dt);
        }
        else if (state == PlayerState.Shooting)
        {
            AnimateShootingPose(dt);
        }
        else
        {
            AnimateLocomotionPose(dt);
        }

        if (state == PlayerState.Attacking)
        {
            AnimateAttackRightHand(dt);
        }

        UpdateChargeVisuals(dt, state == PlayerState.Shooting);
        ApplyLandingSquash(dt);
    }

    private void CacheRestPoses()
    {
        if (torsoPivot != null)
        {
            _torsoRestPos = torsoPivot.localPosition;
        }

        if (headPivot != null)
        {
            _headRestPos = headPivot.localPosition;
        }

        if (leftHandPivot != null)
        {
            _leftHandRestPos = leftHandPivot.localPosition;
        }

        if (rightHandPivot != null)
        {
            _rightHandRestPos = rightHandPivot.localPosition;
        }

        if (leftFootPivot != null)
        {
            _leftFootRestPos = leftFootPivot.localPosition;
        }

        if (rightFootPivot != null)
        {
            _rightFootRestPos = rightFootPivot.localPosition;
        }

        if (scarfTailPivot != null)
        {
            _scarfRestRot = scarfTailPivot.localRotation;
        }
    }

    private void InitializeChargeVisuals()
    {
        _chargePropertyBlock = new MaterialPropertyBlock();
        _baseColorPropId = Shader.PropertyToID("_BaseColor");
        _emissionColorPropId = Shader.PropertyToID("_EmissionColor");
        _legacyColorPropId = Shader.PropertyToID("_Color");

        if (chargeCore != null)
        {
            _chargeCoreRenderers = chargeCore.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            _chargeCoreRenderers = new Renderer[0];
        }

        if (chargeOuterRing != null)
        {
            _chargeRingRenderers = chargeOuterRing.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            _chargeRingRenderers = new Renderer[0];
        }

        if (chargeReadyHalo != null)
        {
            chargeReadyHalo.gameObject.SetActive(false);
        }
    }

    private void InitializeShotBeam()
    {
        GameObject beamObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beamObj.name = gameObject.name + "_RangedShotBeam";

        Collider beamCol = beamObj.GetComponent<Collider>();
        if (beamCol != null)
        {
            Destroy(beamCol);
        }

        Renderer beamRenderer = beamObj.GetComponent<Renderer>();
        if (beamRenderer != null && shotBeamMaterial != null)
        {
            beamRenderer.sharedMaterial = shotBeamMaterial;
        }

        beamObj.SetActive(false);
        _shotBeamTransform = beamObj.transform;
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Healing)
        {
            _healTimer = 0f;
        }

        if (newState == PlayerState.Shooting)
        {
            _chargeSpinAngle = 0f;
        }

        if (previousState == PlayerState.Airborne && newState != PlayerState.Airborne && newState != PlayerState.Dead)
        {
            _landingSquashTimer = LandingSquashDuration;
        }
    }

    private void HandleRangedShotFired(Vector3 startPoint, Vector3 endPoint)
    {
        if (_shotBeamTransform == null)
        {
            return;
        }

        Vector3 delta = endPoint - startPoint;
        float distance = delta.magnitude;
        if (distance < 0.05f)
        {
            return;
        }

        _shotBeamLength = distance;
        _shotBeamTimer = shotBeamDuration;

        _shotBeamTransform.position = startPoint + (delta * 0.5f);
        _shotBeamTransform.rotation = Quaternion.LookRotation(delta / distance);
        _shotBeamTransform.localScale = new Vector3(shotBeamThickness, shotBeamThickness, _shotBeamLength);
        _shotBeamTransform.gameObject.SetActive(true);
    }

    private void UpdateShotBeam(float dt)
    {
        if (_shotBeamTransform == null)
        {
            return;
        }

        if (_shotBeamTimer <= 0f)
        {
            return;
        }

        _shotBeamTimer = _shotBeamTimer - dt;
        if (_shotBeamTimer <= 0f)
        {
            HideShotBeam();
            return;
        }

        float ratio = Mathf.Clamp01(_shotBeamTimer / shotBeamDuration);
        float currentWidth = shotBeamThickness * ratio;
        _shotBeamTransform.localScale = new Vector3(currentWidth, currentWidth, _shotBeamLength);
    }

    private void HideShotBeam()
    {
        _shotBeamTimer = 0f;
        if (_shotBeamTransform != null)
        {
            _shotBeamTransform.gameObject.SetActive(false);
        }
    }

    private void UpdateSpeedAndLanding(float dt)
    {
        Vector3 velocity = _controller.velocity;
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        float horizontalSpeed = horizontalVelocity.magnitude;

        float denom = referenceMoveSpeed;
        if (denom < 0.1f)
        {
            denom = 6f;
        }

        float targetNorm = Mathf.Clamp01(horizontalSpeed / denom);
        if (horizontalSpeed < SpeedEpsilon)
        {
            targetNorm = 0f;
        }

        float blendRate = 10f * dt;
        _smoothedSpeedNorm = Mathf.Lerp(_smoothedSpeedNorm, targetNorm, Mathf.Clamp01(blendRate));

        if (_smoothedSpeedNorm > 0.02f)
        {
            float freq = stepFrequency * Mathf.Lerp(0.65f, 1.15f, _smoothedSpeedNorm);
            _gaitPhase = _gaitPhase + (dt * freq * TwoPi);
            if (_gaitPhase > TwoPi)
            {
                _gaitPhase = _gaitPhase - TwoPi;
            }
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
        float blend = Mathf.Clamp01(poseBlendSpeed * dt);
        float speedN = _smoothedSpeedNorm;

        float idleBob = Mathf.Sin(_idleTime * idleBobFrequency * TwoPi) * idleBobAmplitude;
        float walkBob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * walkBobAmplitude * speedN;
        float combinedBob = Mathf.Lerp(idleBob, walkBob, speedN);

        float torsoRoll = Mathf.Sin(_gaitPhase) * 3.5f * speedN;
        float torsoLean = moveLeanAngle * speedN;
        float torsoYaw = Mathf.Sin(_gaitPhase) * 6f * speedN;

        SetPivotTarget(
            torsoPivot,
            _torsoRestPos + new Vector3(0f, combinedBob, 0f),
            Quaternion.Euler(torsoLean, torsoYaw, torsoRoll),
            blend
        );

        float headBob = Mathf.Sin((_idleTime * idleBobFrequency * TwoPi) - 0.5f) * (idleBobAmplitude * 1.15f);
        float headWalkBob = Mathf.Abs(Mathf.Sin(_gaitPhase - 0.35f)) * (walkBobAmplitude * 0.9f) * speedN;
        float headOffsetY = Mathf.Lerp(headBob, headWalkBob, speedN);

        SetPivotTarget(
            headPivot,
            _headRestPos + new Vector3(0f, headOffsetY, 0.03f * speedN),
            Quaternion.Euler(torsoLean * 0.35f, -torsoYaw * 0.3f, -torsoRoll * 0.5f),
            blend
        );

        AnimateScarf(dt, speedN);
        AnimateFeetLocomotion(blend, speedN);

        float handSin = Mathf.Sin(_gaitPhase);
        float idleHandFloat = Mathf.Sin((_idleTime * idleBobFrequency * TwoPi) - 0.8f) * 0.035f;

        Vector3 leftHandOffset = new Vector3(
            0f,
            idleHandFloat + (Mathf.Abs(handSin) * 0.04f * speedN),
            handSin * handSwingLength * speedN
        );
        Quaternion leftHandRot = Quaternion.Euler(-handSin * 26f * speedN, 0f, 0f);
        SetPivotTarget(leftHandPivot, _leftHandRestPos + leftHandOffset, leftHandRot, blend);

        if (_stateMachine.CurrentState != PlayerState.Attacking)
        {
            Vector3 rightHandOffset = new Vector3(
                0f,
                idleHandFloat + (Mathf.Abs(handSin) * 0.03f * speedN),
                -handSin * (handSwingLength * 0.7f) * speedN
            );
            Quaternion rightHandRot = Quaternion.Euler(
                swordIdleEuler.x + (handSin * 14f * speedN),
                swordIdleEuler.y,
                swordIdleEuler.z
            );
            SetPivotTarget(rightHandPivot, _rightHandRestPos + rightHandOffset, rightHandRot, blend);
        }
    }

    private void AnimateFeetLocomotion(float blend, float speedN)
    {
        float leftSin = Mathf.Sin(_gaitPhase);
        float rightSin = Mathf.Sin(_gaitPhase + Mathf.PI);

        float leftLift = Mathf.Max(0f, Mathf.Cos(_gaitPhase)) * footLiftHeight * speedN;
        float rightLift = Mathf.Max(0f, Mathf.Cos(_gaitPhase + Mathf.PI)) * footLiftHeight * speedN;

        Vector3 leftFootTarget = _leftFootRestPos + new Vector3(0f, leftLift, -leftSin * footStrideLength * speedN);
        Vector3 rightFootTarget = _rightFootRestPos + new Vector3(0f, rightLift, -rightSin * footStrideLength * speedN);

        Quaternion leftFootRot = Quaternion.Euler(leftSin * 24f * speedN, 0f, 0f);
        Quaternion rightFootRot = Quaternion.Euler(rightSin * 24f * speedN, 0f, 0f);

        SetPivotTarget(leftFootPivot, leftFootTarget, leftFootRot, blend);
        SetPivotTarget(rightFootPivot, rightFootTarget, rightFootRot, blend);
    }

    private void AnimateAirbornePose(float dt)
    {
        float blend = Mathf.Clamp01(poseBlendSpeed * dt);
        float velY = _controller.velocity.y;
        float riseFactor = Mathf.Clamp(velY / 8f, -1f, 1f);

        SetPivotTarget(
            torsoPivot,
            _torsoRestPos + new Vector3(0f, 0.05f * riseFactor, 0f),
            Quaternion.Euler(-8f * riseFactor, 0f, 0f),
            blend
        );

        SetPivotTarget(
            headPivot,
            _headRestPos + new Vector3(0f, 0.07f * riseFactor, 0f),
            Quaternion.Euler(-6f * riseFactor, 0f, 0f),
            blend
        );

        AnimateScarf(dt, 1f);

        SetPivotTarget(
            leftFootPivot,
            _leftFootRestPos + new Vector3(0f, 0.16f, -0.10f),
            Quaternion.Euler(28f, 0f, 0f),
            blend
        );
        SetPivotTarget(
            rightFootPivot,
            _rightFootRestPos + new Vector3(0f, 0.10f, 0.14f),
            Quaternion.Euler(-18f, 0f, 0f),
            blend
        );

        SetPivotTarget(
            leftHandPivot,
            _leftHandRestPos + new Vector3(-0.08f, 0.22f, 0.06f),
            Quaternion.Euler(-35f, 0f, 18f),
            blend
        );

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
        float blend = Mathf.Clamp01(22f * dt);

        SetPivotTarget(torsoPivot, _torsoRestPos, Quaternion.Euler(18f, 0f, 0f), blend);
        SetPivotTarget(headPivot, _headRestPos + new Vector3(0f, -0.10f, 0.08f), Quaternion.Euler(20f, 0f, 0f), blend);
        SetPivotTarget(leftFootPivot, _leftFootRestPos + new Vector3(0f, 0.28f, 0.10f), Quaternion.Euler(-40f, 0f, 0f), blend);
        SetPivotTarget(rightFootPivot, _rightFootRestPos + new Vector3(0f, 0.28f, 0.10f), Quaternion.Euler(-40f, 0f, 0f), blend);
        SetPivotTarget(leftHandPivot, _leftHandRestPos + new Vector3(0.14f, 0.04f, 0.16f), Quaternion.Euler(25f, 0f, 0f), blend);
        SetPivotTarget(rightHandPivot, _rightHandRestPos + new Vector3(-0.12f, 0.04f, 0.10f), Quaternion.Euler(-55f, 10f, 0f), blend);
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
            float t = Mathf.Clamp01((_healTimer - lowerStart) / lowerDuration);
            drinkWeight = 1f - Mathf.SmoothStep(0f, 1f, t);
        }

        float gulpBob = Mathf.Sin(_healTimer * 10f) * 0.02f * drinkWeight;

        AnimateFeetLocomotion(blend, _smoothedSpeedNorm * 0.65f);
        AnimateScarf(dt, _smoothedSpeedNorm * 0.5f);

        SetPivotTarget(
            torsoPivot,
            _torsoRestPos + new Vector3(0f, gulpBob * 0.5f, 0f),
            Quaternion.Euler(-6f * drinkWeight, 0f, 0f),
            blend
        );

        SetPivotTarget(
            headPivot,
            _headRestPos + new Vector3(0f, 0.02f * drinkWeight, -0.04f * drinkWeight),
            Quaternion.Euler(-18f * drinkWeight, 0f, 0f),
            blend
        );

        Vector3 targetLeftPos = Vector3.Lerp(_leftHandRestPos, healHandLocalPos, drinkWeight);
        targetLeftPos.y = targetLeftPos.y + gulpBob;
        Quaternion targetLeftRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(healHandDrinkEuler), drinkWeight);
        SetPivotTarget(leftHandPivot, targetLeftPos, targetLeftRot, blend);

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

        AnimateFeetLocomotion(blend, _smoothedSpeedNorm * 0.6f);
        AnimateScarf(dt, 0.4f + (_smoothedSpeedNorm * 0.5f));

        float chargeProgress = 0f;
        bool isCharged = false;
        if (_combat != null)
        {
            chargeProgress = _combat.RangedChargeProgress;
            isCharged = _combat.IsRangedCharged;
        }

        float recoilJitter = 0f;
        if (isCharged == true)
        {
            recoilJitter = Mathf.Sin(_idleTime * 28f) * 0.012f;
        }

        SetPivotTarget(
            torsoPivot,
            _torsoRestPos + new Vector3(0f, 0.02f, 0f),
            Quaternion.Euler(4f, 18f, 0f),
            blend
        );

        SetPivotTarget(
            headPivot,
            _headRestPos + new Vector3(0f, 0.01f, 0.02f),
            Quaternion.Euler(2f, 0f, 0f),
            blend
        );

        Vector3 aimHandTarget = aimLeftHandPos + new Vector3(recoilJitter, recoilJitter, -0.05f * chargeProgress);
        SetPivotTarget(leftHandPivot, aimHandTarget, Quaternion.Euler(0f, 0f, 0f), blend);

        SetPivotTarget(
            rightHandPivot,
            aimRightHandPos,
            Quaternion.Euler(swordIdleEuler.x - 10f, swordIdleEuler.y + 18f, swordIdleEuler.z - 8f),
            blend
        );
    }

    private void AnimateAttackRightHand(float dt)
    {
        if (rightHandPivot == null || weaponPivot == null)
        {
            return;
        }

        Quaternion pivotRot = weaponPivot.localRotation;
        Vector3 swingPos = weaponPivot.localPosition + (pivotRot * attackHandLocalOffset);

        Vector3 pivotForward = pivotRot * Vector3.forward;
        float verticalComponent = Mathf.Abs(pivotForward.y);
        float edgeRoll = Mathf.Lerp(0f, 90f, Mathf.Clamp01(verticalComponent * 2f));
        Quaternion swingRot = pivotRot * Quaternion.Euler(0f, 0f, edgeRoll);

        float snap = Mathf.Clamp01(attackSnapSpeed * dt);
        rightHandPivot.localPosition = Vector3.Lerp(rightHandPivot.localPosition, swingPos, snap);
        rightHandPivot.localRotation = Quaternion.Slerp(rightHandPivot.localRotation, swingRot, snap);

        if (torsoPivot != null)
        {
            float swingYaw = Mathf.Clamp(pivotForward.x * 26f, -26f, 26f);
            Quaternion attackTorsoRot = Quaternion.Euler(8f, swingYaw, 0f);
            torsoPivot.localRotation = Quaternion.Slerp(torsoPivot.localRotation, attackTorsoRot, snap * 0.5f);
        }
    }

    private void AnimateScarf(float dt, float intensity)
    {
        if (scarfTailPivot == null)
        {
            return;
        }

        float flutterFreq = Mathf.Lerp(2.2f, 9.0f, intensity);
        float flutterPitch = Mathf.Lerp(4f, 26f, intensity) + (Mathf.Sin(_idleTime * flutterFreq * TwoPi) * Mathf.Lerp(3f, 10f, intensity));
        float flutterYaw = Mathf.Sin((_idleTime * flutterFreq * 0.7f) * TwoPi) * Mathf.Lerp(4f, 12f, intensity);
        Quaternion targetRot = _scarfRestRot * Quaternion.Euler(flutterPitch, flutterYaw, 0f);

        scarfTailPivot.localRotation = Quaternion.Slerp(scarfTailPivot.localRotation, targetRot, Mathf.Clamp01(12f * dt));
    }

    private void UpdateChargeVisuals(float dt, bool isShooting)
    {
        if (chargeCubeRoot == null)
        {
            return;
        }

        if (isShooting == false)
        {
            if (chargeReadyHalo != null && chargeReadyHalo.gameObject.activeSelf == true)
            {
                chargeReadyHalo.gameObject.SetActive(false);
            }
            return;
        }

        float progress = 0f;
        bool isCharged = false;
        if (_combat != null)
        {
            progress = _combat.RangedChargeProgress;
            isCharged = _combat.IsRangedCharged;
        }

        if (leftHandPivot != null)
        {
            Vector3 desiredWorldPos = leftHandPivot.TransformPoint(chargeHandOffset);
            if (chargeCubeRoot.parent != null)
            {
                chargeCubeRoot.localPosition = chargeCubeRoot.parent.InverseTransformPoint(desiredWorldPos);
            }
            else
            {
                chargeCubeRoot.position = desiredWorldPos;
            }
        }

        chargeCubeRoot.localRotation = Quaternion.identity;

        float spinRate = Mathf.Lerp(160f, 620f, progress);
        if (isCharged == true)
        {
            spinRate = 480f;
        }
        _chargeSpinAngle = _chargeSpinAngle + (spinRate * dt);

        Color activeColor;
        float emissionMultiplier;
        if (isCharged == true)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin(_idleTime * 22f));
            activeColor = Color.Lerp(chargedReadyColor, Color.white, pulse * 0.35f);
            emissionMultiplier = Mathf.Lerp(2.4f, 4.0f, pulse);
        }
        else
        {
            activeColor = Color.Lerp(chargingStartColor, chargingEndColor, progress);
            emissionMultiplier = Mathf.Lerp(0.8f, 2.0f, progress);
        }

        if (chargeCore != null)
        {
            float coreScale;
            if (isCharged == true)
            {
                float pulse = 0.5f + (0.5f * Mathf.Sin(_idleTime * 22f));
                coreScale = Mathf.Lerp(1.15f, 1.38f, pulse);
            }
            else
            {
                coreScale = Mathf.Lerp(0.45f, 1.05f, progress);
            }

            chargeCore.localScale = new Vector3(coreScale, coreScale, coreScale);
            chargeCore.localRotation = Quaternion.Euler(_chargeSpinAngle * 0.6f, _chargeSpinAngle, _chargeSpinAngle * 0.35f);
            ApplyChargeColor(_chargeCoreRenderers, activeColor, emissionMultiplier);
        }

        if (chargeOuterRing != null)
        {
            float ringScale;
            if (isCharged == true)
            {
                float pulse = 0.5f + (0.5f * Mathf.Sin(_idleTime * 18f));
                ringScale = Mathf.Lerp(1.15f, 1.32f, pulse);
            }
            else
            {
                ringScale = Mathf.Lerp(2.15f, 0.92f, progress);
            }

            chargeOuterRing.localScale = new Vector3(ringScale, ringScale, ringScale);
            chargeOuterRing.localRotation = Quaternion.Euler(0f, 0f, -_chargeSpinAngle * 0.85f);
            ApplyChargeColor(_chargeRingRenderers, activeColor, emissionMultiplier * 0.9f);
        }

        if (chargeReadyHalo != null)
        {
            if (chargeReadyHalo.gameObject.activeSelf != isCharged)
            {
                chargeReadyHalo.gameObject.SetActive(isCharged);
            }

            if (isCharged == true)
            {
                float pulse = 0.5f + (0.5f * Mathf.Sin((_idleTime * 18f) + 1.2f));
                float haloScale = Mathf.Lerp(1.25f, 1.50f, pulse);
                chargeReadyHalo.localScale = new Vector3(haloScale, haloScale, haloScale);
                chargeReadyHalo.localRotation = Quaternion.Euler(0f, 0f, (_chargeSpinAngle * 0.6f) + 45f);
            }
        }
    }

    private void ApplyChargeColor(Renderer[] renderers, Color color, float emissionIntensity)
    {
        if (renderers == null || _chargePropertyBlock == null)
        {
            return;
        }

        Color emissive = color * emissionIntensity;

        _chargePropertyBlock.Clear();
        _chargePropertyBlock.SetColor(_baseColorPropId, color);
        _chargePropertyBlock.SetColor(_legacyColorPropId, color);
        _chargePropertyBlock.SetColor(_emissionColorPropId, emissive);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(_chargePropertyBlock);
            }
        }
    }

    private void ApplyLandingSquash(float dt)
    {
        if (visualRoot == null)
        {
            return;
        }

        if (_landingSquashTimer > 0f)
        {
            _landingSquashTimer = _landingSquashTimer - dt;
            if (_landingSquashTimer < 0f)
            {
                _landingSquashTimer = 0f;
            }

            float t = _landingSquashTimer / LandingSquashDuration;
            float squashY = Mathf.Lerp(1f, 0.84f, t);
            float stretchXZ = Mathf.Lerp(1f, 1.12f, t);
            visualRoot.localScale = new Vector3(stretchXZ, squashY, stretchXZ);
        }
        else
        {
            if (visualRoot.localScale != Vector3.one)
            {
                visualRoot.localScale = Vector3.one;
            }
        }
    }

    private void SetPivotTarget(Transform pivot, Vector3 targetLocalPos, Quaternion targetLocalRot, float blend)
    {
        if (pivot == null)
        {
            return;
        }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, targetLocalPos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetLocalRot, blend);
    }
}
