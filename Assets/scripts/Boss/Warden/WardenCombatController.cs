using System;
using System.Collections;
using UnityEngine;

public class WardenCombatController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WardenVisualController visualController;
    [SerializeField] private WardenGateSealController gateSealController;
    [SerializeField] private Resources bossResources;

    [Header("Plaza Bounds & Movement")]
    [SerializeField] private float arenaFloorY = 0f;
    [SerializeField] private Vector2 plazaCenterXZ = new Vector2(0f, -1.5f);
    [SerializeField] private float plazaSafeRadius = 18.5f;
    [SerializeField] private float walkMoveSpeed = 3.6f;

    [Header("Stagger Tuning")]
    [SerializeField] private float staggerDuration = 4.0f;
    [SerializeField] private float staggerDamageMultiplier = 1.5f;

    private WardenMirrorManager _mirrorManager;
    private WardenAttackVfxPool _vfxPool;
    private WardenNeutralSteering _neutralSteering;
    private WardenTwinBladeAnimator _twinBladeAnimator;

    private Vector3 _homePosition;
    private Quaternion _homeRotation;
    private bool _hasCapturedHome;
    private bool _isInitialized;
    private bool _isPhase2;
    private bool _isStaggered;
    private bool _isBarrierInvulnerable;
    private float _incomingDamageMultiplier = 1.0f;
    private float _incomingPoiseMultiplier = 1.0f;

    private Coroutine _staggerCoroutine;
    private Transform _cachedRigRoot;
    private float _staggerDropAmount;
    private float _hitRecoilTimer;
    private float _barrierFlareTimer;
    private Vector3 _commandRigPosOffset;
    private Quaternion _commandRigRotOffset = Quaternion.identity;

    public WardenVisualController Visuals { get { return visualController; } }
    public WardenGateSealController GateSeal { get { return gateSealController; } }
    public WardenMirrorManager MirrorManager { get { return _mirrorManager; } }
    public WardenAttackVfxPool VfxPool { get { return _vfxPool; } }
    public WardenTwinBladeAnimator TwinBladeAnimator { get { return _twinBladeAnimator; } }
    public Resources BossResources { get { return bossResources; } }
    public Vector3 ArenaCenterWorld { get { return new Vector3(plazaCenterXZ.x, arenaFloorY, plazaCenterXZ.y); } }
    public float ArenaFloorY { get { return arenaFloorY; } }
    public float PlazaSafeRadius { get { return plazaSafeRadius; } }
    public float WalkMoveSpeed { get { return walkMoveSpeed; } }
    public bool IsPhase2 { get { return _isPhase2; } }
    public bool IsStaggered { get { return _isStaggered; } }
    public bool IsBarrierInvulnerable { get { return _isBarrierInvulnerable; } }
    public float IncomingDamageMultiplier { get { return _incomingDamageMultiplier; } }
    public float IncomingPoiseMultiplier { get { return _incomingPoiseMultiplier; } }

    public event Action OnStaggerRecovered;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void Update()
    {
        if (_isInitialized == false) { return; }
        float dt = Time.deltaTime;
        if (_mirrorManager != null) { _mirrorManager.Tick(dt); }
        TickFeedbackOffsets(dt);
    }

    private void LateUpdate()
    {
        if (_isInitialized == false || _twinBladeAnimator == null) { return; }
        _twinBladeAnimator.ApplyLateUpdate(visualController);
    }

    private void OnDestroy()
    {
        if (_staggerCoroutine != null) { StopCoroutine(_staggerCoroutine); _staggerCoroutine = null; }
        if (_mirrorManager != null) { _mirrorManager.Dispose(); _mirrorManager = null; }
        if (_vfxPool != null) { _vfxPool.Dispose(); _vfxPool = null; }
    }

    public void EnsureInitialized()
    {
        if (_hasCapturedHome == false)
        {
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _hasCapturedHome = true;
        }

        if (visualController == null) { visualController = GetComponent<WardenVisualController>(); }
        if (bossResources == null)
        {
            bossResources = GetComponent<Resources>();
            if (bossResources == null) { bossResources = GetComponentInParent<Resources>(); }
        }
        if (gateSealController == null) { gateSealController = UnityEngine.Object.FindAnyObjectByType<WardenGateSealController>(); }
        if (visualController != null) { visualController.EnsureBuilt(); }
        if (_isInitialized == true) { return; }

        _mirrorManager = new WardenMirrorManager();
        _mirrorManager.Initialize(transform, arenaFloorY, plazaSafeRadius);
        _mirrorManager.SetPlazaCenter(plazaCenterXZ);

        _vfxPool = new WardenAttackVfxPool();
        _vfxPool.Initialize(transform);

        _neutralSteering = new WardenNeutralSteering();
        _twinBladeAnimator = new WardenTwinBladeAnimator();
        _isInitialized = true;
    }

    public void SetCombatStateModifiers(bool barrierInvulnerable, float damageMult, float poiseMult)
    {
        _isBarrierInvulnerable = barrierInvulnerable;
        _incomingDamageMultiplier = Mathf.Max(0f, damageMult);
        _incomingPoiseMultiplier = Mathf.Max(0f, poiseMult);
    }

    public void ResetCombatStateModifiers()
    {
        _isBarrierInvulnerable = false;
        if (_isStaggered == true)
        {
            _incomingDamageMultiplier = staggerDamageMultiplier;
            _incomingPoiseMultiplier = 0f;
            return;
        }
        _incomingDamageMultiplier = 1.0f;
        _incomingPoiseMultiplier = 1.0f;
    }

    public void SetPhase2(bool isPhase2)
    {
        EnsureInitialized();
        _isPhase2 = isPhase2;
        if (visualController != null) { visualController.SetEnrageGlowPreview(isPhase2); }
        else if (gateSealController != null) { gateSealController.SetEnrageAbsorbed(isPhase2, null); }
    }

    public void TriggerStagger(float customDuration = -1f)
    {
        EnsureInitialized();
        ResetNeutralSteering();
        ClearCommandRigOffset();
        if (_twinBladeAnimator != null) { _twinBladeAnimator.Reset(visualController); }
        if (_staggerCoroutine != null) { StopCoroutine(_staggerCoroutine); _staggerCoroutine = null; }

        float duration = staggerDuration;
        if (customDuration > 0f) { duration = customDuration; }
        _staggerCoroutine = StartCoroutine(StaggerRoutine(duration));
    }

    public void NotifyHitReceived(float damage, float poise, PlayerAttackKind attackKind)
    {
        float intensity = 0.14f;
        if (attackKind == PlayerAttackKind.OverheadHeavy) { intensity = 0.24f; }
        if (intensity > _hitRecoilTimer) { _hitRecoilTimer = intensity; }
    }

    public void NotifyBarrierBlockedHit()
    {
        _barrierFlareTimer = 0.22f;
        if (_vfxPool != null) { _vfxPool.SetAscensionBarrier(GetLockWorldPosition(), 3.65f, 1.0f, true); }
    }

    public Vector3 ClampToPlaza(Vector3 worldPos, float margin)
    {
        float maxRadius = Mathf.Max(1.0f, plazaSafeRadius - Mathf.Max(0f, margin));
        Vector2 delta = new Vector2(worldPos.x - plazaCenterXZ.x, worldPos.z - plazaCenterXZ.y);
        float dist = delta.magnitude;
        if (dist > maxRadius && dist > 0.0001f) { delta = (delta / dist) * maxRadius; }
        return new Vector3(plazaCenterXZ.x + delta.x, arenaFloorY, plazaCenterXZ.y + delta.y);
    }

    public void MoveTowardsOnPlaza(Vector3 targetWorldPos, float speed, float deltaTime, bool faceMovement)
    {
        if (deltaTime <= 0f || speed <= 0f) { return; }

        Vector3 clampedTarget = ClampToPlaza(targetWorldPos, 1.25f);
        Vector3 current = new Vector3(transform.position.x, arenaFloorY, transform.position.z);
        Vector3 delta = clampedTarget - current;
        delta.y = 0f;

        float dist = delta.magnitude;
        if (dist < 0.001f) { return; }

        Vector3 dir = delta / dist;
        transform.position = ClampToPlaza(current + (dir * Mathf.Min(dist, speed * deltaTime)), 1.25f);

        if (faceMovement == true)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 320f * deltaTime);
        }
    }

    public void TickNeutralMovement(Transform playerTransform, bool isPhase2, float deltaTime)
    {
        if (_isInitialized == false || _isStaggered == true || _neutralSteering == null)
        {
            return;
        }

        _neutralSteering.Tick(transform, playerTransform, this, _mirrorManager, isPhase2, deltaTime);
    }

    public void SetCommandRigOffset(Vector3 localPosOffset, Quaternion localRotOffset)
    {
        _commandRigPosOffset = localPosOffset;
        _commandRigRotOffset = localRotOffset;
    }

    public void ClearCommandRigOffset()
    {
        _commandRigPosOffset = Vector3.zero;
        _commandRigRotOffset = Quaternion.identity;
    }

    public void ResetNeutralSteering()
    {
        if (_neutralSteering != null)
        {
            _neutralSteering.Reset();
        }
    }

    public void FaceTargetOnPlaza(Vector3 targetWorldPos, float turnSpeedDeg, float deltaTime)
    {
        if (deltaTime <= 0f || turnSpeedDeg <= 0f) { return; }

        Vector3 toTarget = targetWorldPos - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f) { return; }

        Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeedDeg * deltaTime);
    }

    public Vector3 GetLockWorldPosition()
    {
        float height = 3.45f;
        if (_isStaggered == true) { height = 2.05f; }
        return transform.position + (Vector3.up * height);
    }

    public Vector3 GetEnergyOrbHandWorldPosition()
    {
        if (visualController != null && visualController.CurrentModelArchetype == WardenModelArchetype.SwordArray)
        {
            return transform.TransformPoint(new Vector3(0.0f, 3.95f, 0.0f));
        }

        return transform.TransformPoint(new Vector3(0.0f, 3.95f, 1.48f));
    }

    public void ClearAllEffects()
    {
        if (_mirrorManager != null) { _mirrorManager.ClearAllImmediate(); }
        if (_vfxPool != null) { _vfxPool.HideAll(); }
    }

    public void ResetForStop()
    {
        EnsureInitialized();
        if (_staggerCoroutine != null) { StopCoroutine(_staggerCoroutine); _staggerCoroutine = null; }

        _isStaggered = false;
        _staggerDropAmount = 0f;
        _hitRecoilTimer = 0f;
        _barrierFlareTimer = 0f;
        ResetNeutralSteering();
        ClearCommandRigOffset();
        if (_twinBladeAnimator != null) { _twinBladeAnimator.Reset(visualController); }
        ApplyRigVisualOffset(Vector3.zero, Quaternion.identity);

        ResetCombatStateModifiers();
        SetPhase2(false);
        if (gateSealController != null) { gateSealController.ResetToGateImmediate(); }
        ClearAllEffects();

        if (_hasCapturedHome == true)
        {
            transform.position = _homePosition;
            transform.rotation = _homeRotation;
        }

        if (visualController != null) { visualController.ApplyFormImmediate(WardenFormId.Sentinel); }
    }

    private IEnumerator StaggerRoutine(float duration)
    {
        _isStaggered = true;
        _isBarrierInvulnerable = false;
        _incomingDamageMultiplier = staggerDamageMultiplier;
        _incomingPoiseMultiplier = 0f;

        if (visualController != null) { visualController.TransitionToForm(WardenFormId.Sentinel); }

        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.4f, duration);
        while (elapsed < safeDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float dropIn = Mathf.Clamp01(elapsed / 0.25f);
            float riseOut = 1.0f;
            if (elapsed > safeDuration - 0.35f) { riseOut = Mathf.Clamp01((safeDuration - elapsed) / 0.35f); }
            _staggerDropAmount = Mathf.Min(dropIn, riseOut);
            yield return null;
        }

        _staggerDropAmount = 0f;
        ApplyRigVisualOffset(Vector3.zero, Quaternion.identity);
        _isStaggered = false;
        _incomingDamageMultiplier = 1.0f;
        _incomingPoiseMultiplier = 1.0f;
        _staggerCoroutine = null;

        if (bossResources != null && bossResources.IsDead() == false) { bossResources.RestorePoise(); }
        if (OnStaggerRecovered != null) { OnStaggerRecovered.Invoke(); }
    }

    private void TickFeedbackOffsets(float deltaTime)
    {
        if (_hitRecoilTimer > 0f) { _hitRecoilTimer = Mathf.Max(0f, _hitRecoilTimer - deltaTime); }

        if (_barrierFlareTimer > 0f)
        {
            _barrierFlareTimer = Mathf.Max(0f, _barrierFlareTimer - deltaTime);
            if (_barrierFlareTimer <= 0f && _isBarrierInvulnerable == false && _vfxPool != null)
            {
                _vfxPool.SetAscensionBarrier(GetLockWorldPosition(), 3.65f, 0f, false);
            }
        }

        Vector3 offset = _commandRigPosOffset;
        Quaternion rotOffset = _commandRigRotOffset;

        if (_staggerDropAmount > 0.001f)
        {
            float fx = Mathf.Sin(Time.time * 34f) * 0.055f * _staggerDropAmount;
            float fz = Mathf.Cos(Time.time * 29f) * 0.045f * _staggerDropAmount;
            offset = offset + new Vector3(fx, -1.15f * _staggerDropAmount, fz);
            rotOffset = rotOffset * Quaternion.Euler(22f * _staggerDropAmount, 0f, Mathf.Sin(Time.time * 24f) * 3.5f * _staggerDropAmount);
        }

        if (_hitRecoilTimer > 0.001f)
        {
            float shake = (_hitRecoilTimer / 0.24f) * 0.09f;
            offset = offset + new Vector3(Mathf.Sin(Time.time * 88f) * shake, 0f, -shake * 0.8f);
        }

        ApplyRigVisualOffset(offset, rotOffset);
    }

    private void ApplyRigVisualOffset(Vector3 localOffset, Quaternion localRotOffset)
    {
        if (_cachedRigRoot == null) { _cachedRigRoot = transform.Find("WardenRigRoot"); }
        if (_cachedRigRoot != null)
        {
            _cachedRigRoot.localPosition = localOffset;
            _cachedRigRoot.localRotation = localRotOffset;
        }
    }
}
