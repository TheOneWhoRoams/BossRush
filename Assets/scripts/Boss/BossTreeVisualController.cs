using System;
using UnityEngine;

public class BossTreeVisualController : MonoBehaviour
{
    private enum TreeVisualState
    {
        Idle,
        StaggerFalling,
        StaggerGrounded,
        StaggerRecovering
    }

    [Header("Core References")]
    [SerializeField] private Transform trunkAnchor;
    [SerializeField] private Transform upperTrunkPivot;
    [SerializeField] private Transform corePivot;
    [SerializeField] private Collider coreCollider;
    [SerializeField] private Transform orbitingBarkRing;
    [SerializeField] private Transform[] orbitingBarkSlabs;
    [SerializeField] private Renderer[] coreEnergyRenderers;
    [SerializeField] private Transform playerTransform;

    [Header("Idle Hover & Bark Orbit")]
    [SerializeField] private float upperHoverAmplitude = 0.14f;
    [SerializeField] private float upperHoverFrequency = 0.55f;
    [SerializeField] private float upperSwayDegrees = 1.6f;
    [SerializeField] private float coreHoverAmplitude = 0.12f;
    [SerializeField] private float coreSpinSpeed = 28f;
    [SerializeField] private float barkOrbitSpeedPhase1 = 52f;
    [SerializeField] private float barkOrbitSpeedPhase2 = 115f;
    [SerializeField] private float barkShieldedRadius = 1.15f;
    [SerializeField] private float barkExposedRadius = 2.35f;
    [SerializeField] private float barkStaggerRadius = 2.85f;
    [SerializeField] private float barkTransitionSpeed = 7.5f;

    [Header("Core Exposure Visuals")]
    [SerializeField] private Color coreShieldedColor = new Color(0.18f, 0.78f, 0.96f, 1f);
    [SerializeField] private Color coreExposedColor = new Color(0.45f, 0.96f, 1.0f, 1f);
    [SerializeField] private float coreShieldedEmission = 1.8f;
    [SerializeField] private float coreExposedEmission = 4.2f;

    [Header("Stagger Fall & Constrained Ping-Pong Bounce")]
    [SerializeField] private float floorY = 0f;
    [SerializeField] private float upperFallOutwardOffset = 2.15f;
    [SerializeField] private float upperFallGroundedY = 1.18f;
    [SerializeField] private float upperDropDuration = 0.14f;
    [SerializeField] private float upperTipDuration = 0.42f;
    [SerializeField] private float upperReboundDuration = 0.16f;
    [SerializeField] private float coreDropRadius = 3.2f;
    [SerializeField] private float coreBounceAngleOffset = 90f;
    [SerializeField] private float coreVisualRadius = 0.68f;
    [SerializeField] private float bounce1Height = 1.15f;
    [SerializeField] private float bounce2Height = 0.36f;
    [SerializeField] private float bounce3Height = 0.09f;
    [SerializeField] private float staggerHoldDuration = 4.5f;
    [SerializeField] private float staggerRecoveryDuration = 0.85f;

    [Header("Preview Controls")]
    [SerializeField] private bool showPreviewControls = true;

    private const float CoreDropEnd = 0.42f;
    private const float CoreBounce1End = 0.70f;
    private const float CoreBounce2End = 0.88f;
    private const float CoreBounce3End = 0.98f;
    private const float SquashDecayDuration = 0.11f;
    private const float TwoPi = Mathf.PI * 2f;

    private TreeVisualState _state = TreeVisualState.Idle;
    private bool _isCoreExposed;
    private bool _isPhase2;

    private Vector3 _upperRestWorldPos;
    private Quaternion _upperRestWorldRot;
    private Vector3 _coreRestWorldPos;
    private Vector3 _coreRestScale;
    private Vector3 _barkRingRestWorldPos;
    private Vector3[] _barkSlabBaseDirs;
    private float[] _barkSlabBaseHeights;

    private float _elapsedIdleTime;
    private float _barkOrbitAngle;
    private float _currentBarkRadius;
    private float _currentBarkTilt;
    private float _exposureBlend;

    private float _staggerElapsed;
    private float _recoveryElapsed;
    private Vector3 _fallDirXZ = Vector3.forward;
    private Vector3 _bounceDirXZ = Vector3.right;
    private Vector3 _upperFallStartPos;
    private Quaternion _upperFallStartRot;
    private Vector3 _upperSettledPos;
    private Quaternion _upperSettledRot;
    private Vector3 _coreFallStartPos;
    private Vector3 _coreSettledPos;
    private Quaternion _coreSettledRot;
    private float _coreRollAngle;
    private int _lastBounceImpactIndex;
    private float _squashTimer;
    private float _squashStrength;

    private MaterialPropertyBlock _corePropertyBlock;
    private int _baseColorPropId;
    private int _emissionColorPropId;
    private int _legacyColorPropId;

    public bool IsCoreExposed
    {
        get { return _isCoreExposed; }
    }

    public bool IsStaggered
    {
        get { return _state != TreeVisualState.Idle; }
    }

    public bool IsPhase2
    {
        get { return _isPhase2; }
    }

    public event Action<bool> OnCoreExposureChanged;

    private void Awake()
    {
        ResolveFallbackReferences();
        CacheRestTransforms();
        InitializeCoreMaterialBlock();
        ApplyCoreColliderState();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _elapsedIdleTime = _elapsedIdleTime + dt;

        if (_state == TreeVisualState.Idle)
        {
            UpdateIdleMotion(dt);
        }
        else if (_state == TreeVisualState.StaggerFalling)
        {
            UpdateStaggerFall(dt);
        }
        else if (_state == TreeVisualState.StaggerGrounded)
        {
            UpdateStaggerGrounded(dt);
        }
        else if (_state == TreeVisualState.StaggerRecovering)
        {
            UpdateStaggerRecovery(dt);
        }

        UpdateOrbitingBark(dt);
        UpdateCoreGlow(dt);
    }

    public void SetCoreExposed(bool exposed)
    {
        if (_isCoreExposed == exposed)
        {
            return;
        }

        _isCoreExposed = exposed;
        ApplyCoreColliderState();

        if (OnCoreExposureChanged != null)
        {
            OnCoreExposureChanged.Invoke(_isCoreExposed);
        }
    }

    public void SetPhase2(bool phase2Active)
    {
        _isPhase2 = phase2Active;
    }

    [ContextMenu("Preview: Trigger Stagger Fall + Ping-Pong Bounce")]
    public void TriggerStaggerPreview()
    {
        TriggerStagger(playerTransform);
    }

    [ContextMenu("Preview: Toggle Core Exposed")]
    public void ToggleCoreExposedPreview()
    {
        if (_isCoreExposed == true)
        {
            SetCoreExposed(false);
        }
        else
        {
            SetCoreExposed(true);
        }
    }

    [ContextMenu("Preview: Recover From Stagger")]
    public void RecoverFromStaggerPreview()
    {
        RecoverFromStagger();
    }

    public void TriggerStagger(Transform instigator)
    {
        ComputeStaggerDirections(instigator);

        _state = TreeVisualState.StaggerFalling;
        _staggerElapsed = 0f;
        _coreRollAngle = 0f;
        _lastBounceImpactIndex = 0;
        _squashTimer = 0f;
        _squashStrength = 0f;

        if (upperTrunkPivot != null)
        {
            _upperFallStartPos = upperTrunkPivot.position;
            _upperFallStartRot = upperTrunkPivot.rotation;
        }

        if (corePivot != null)
        {
            _coreFallStartPos = corePivot.position;
            corePivot.localScale = _coreRestScale;
        }

        SetCoreExposed(true);
    }

    public void RecoverFromStagger()
    {
        if (_state == TreeVisualState.Idle)
        {
            return;
        }

        if (_state == TreeVisualState.StaggerRecovering)
        {
            return;
        }

        if (upperTrunkPivot != null)
        {
            _upperSettledPos = upperTrunkPivot.position;
            _upperSettledRot = upperTrunkPivot.rotation;
        }

        if (corePivot != null)
        {
            _coreSettledPos = corePivot.position;
            _coreSettledRot = corePivot.rotation;
            corePivot.localScale = _coreRestScale;
        }

        _recoveryElapsed = 0f;
        _state = TreeVisualState.StaggerRecovering;
    }

    private void ResolveFallbackReferences()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }
    }

    private void CacheRestTransforms()
    {
        if (upperTrunkPivot != null)
        {
            _upperRestWorldPos = upperTrunkPivot.position;
            _upperRestWorldRot = upperTrunkPivot.rotation;
        }

        if (corePivot != null)
        {
            _coreRestWorldPos = corePivot.position;
            _coreRestScale = corePivot.localScale;
        }

        if (orbitingBarkRing != null)
        {
            _barkRingRestWorldPos = orbitingBarkRing.position;
        }

        _currentBarkRadius = barkShieldedRadius;
        _currentBarkTilt = -14f;

        if (orbitingBarkSlabs != null)
        {
            int count = orbitingBarkSlabs.Length;
            _barkSlabBaseDirs = new Vector3[count];
            _barkSlabBaseHeights = new float[count];

            for (int i = 0; i < count; i++)
            {
                float angle = (TwoPi / Mathf.Max(1, count)) * i;
                _barkSlabBaseDirs[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                float heightOffset = 0f;
                if (orbitingBarkSlabs[i] != null)
                {
                    heightOffset = orbitingBarkSlabs[i].localPosition.y;
                }
                _barkSlabBaseHeights[i] = heightOffset;
            }
        }
        else
        {
            _barkSlabBaseDirs = new Vector3[0];
            _barkSlabBaseHeights = new float[0];
        }
    }

    private void InitializeCoreMaterialBlock()
    {
        _corePropertyBlock = new MaterialPropertyBlock();
        _baseColorPropId = Shader.PropertyToID("_BaseColor");
        _emissionColorPropId = Shader.PropertyToID("_EmissionColor");
        _legacyColorPropId = Shader.PropertyToID("_Color");
    }

    private void ApplyCoreColliderState()
    {
        if (coreCollider != null)
        {
            coreCollider.enabled = _isCoreExposed;
        }
    }

    private void ComputeStaggerDirections(Transform instigator)
    {
        Vector3 bossCenter = transform.position;
        if (trunkAnchor != null)
        {
            bossCenter = trunkAnchor.position;
        }
        else if (corePivot != null)
        {
            bossCenter = _coreRestWorldPos;
        }

        Vector3 awayFromPlayer = Vector3.forward;
        if (instigator != null)
        {
            Vector3 delta = bossCenter - instigator.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.001f)
            {
                awayFromPlayer = delta.normalized;
            }
        }

        _fallDirXZ = awayFromPlayer;
        Quaternion sidewaysRot = Quaternion.AngleAxis(coreBounceAngleOffset, Vector3.up);
        _bounceDirXZ = (sidewaysRot * _fallDirXZ).normalized;
    }

    private void UpdateIdleMotion(float dt)
    {
        if (upperTrunkPivot != null)
        {
            float hoverY = Mathf.Sin(_elapsedIdleTime * upperHoverFrequency * TwoPi) * upperHoverAmplitude;
            float swayX = Mathf.Sin(_elapsedIdleTime * 0.42f * TwoPi) * upperSwayDegrees;
            float swayZ = Mathf.Cos(_elapsedIdleTime * 0.35f * TwoPi) * upperSwayDegrees;

            upperTrunkPivot.position = _upperRestWorldPos + new Vector3(0f, hoverY, 0f);
            upperTrunkPivot.rotation = _upperRestWorldRot * Quaternion.Euler(swayX, 0f, swayZ);
        }

        if (corePivot != null)
        {
            float coreHoverY = Mathf.Sin((_elapsedIdleTime * upperHoverFrequency * TwoPi) + 1.1f) * coreHoverAmplitude;
            corePivot.position = _coreRestWorldPos + new Vector3(0f, coreHoverY, 0f);
            corePivot.Rotate(Vector3.up * (coreSpinSpeed * dt), Space.World);
            corePivot.localScale = _coreRestScale;
        }
    }

    private void UpdateStaggerFall(float dt)
    {
        _staggerElapsed = _staggerElapsed + dt;

        UpdateUpperTrunkCollapse(_staggerElapsed);
        UpdateCorePingPongBounce(_staggerElapsed, dt);

        float upperTotal = upperDropDuration + upperTipDuration + upperReboundDuration;
        float maxFallDuration = Mathf.Max(upperTotal, CoreBounce3End);

        if (_staggerElapsed >= maxFallDuration)
        {
            if (upperTrunkPivot != null)
            {
                _upperSettledPos = upperTrunkPivot.position;
                _upperSettledRot = upperTrunkPivot.rotation;
            }

            if (corePivot != null)
            {
                _coreSettledPos = corePivot.position;
                _coreSettledRot = corePivot.rotation;
            }

            _staggerElapsed = 0f;
            _state = TreeVisualState.StaggerGrounded;
        }
    }

    private void UpdateUpperTrunkCollapse(float elapsed)
    {
        if (upperTrunkPivot == null)
        {
            return;
        }

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, _fallDirXZ).normalized;
        Vector3 dropPos = new Vector3(_upperRestWorldPos.x, 3.55f, _upperRestWorldPos.z);
        Vector3 finalPos = new Vector3(
            _upperRestWorldPos.x + (_fallDirXZ.x * upperFallOutwardOffset),
            floorY + upperFallGroundedY,
            _upperRestWorldPos.z + (_fallDirXZ.z * upperFallOutwardOffset)
        );
        Quaternion finalRot = Quaternion.AngleAxis(90f, tiltAxis) * _upperRestWorldRot;

        float tipEnd = upperDropDuration + upperTipDuration;
        float reboundEnd = tipEnd + upperReboundDuration;

        if (elapsed < upperDropDuration)
        {
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, upperDropDuration));
            float gravityEase = u * u;
            upperTrunkPivot.position = Vector3.Lerp(_upperFallStartPos, dropPos, gravityEase);
            upperTrunkPivot.rotation = Quaternion.Slerp(_upperFallStartRot, Quaternion.AngleAxis(5f, tiltAxis) * _upperRestWorldRot, u);
        }
        else if (elapsed < tipEnd)
        {
            float u = Mathf.Clamp01((elapsed - upperDropDuration) / Mathf.Max(0.01f, upperTipDuration));
            float accelEase = u * u;
            float angle = Mathf.Lerp(5f, 90f, accelEase);

            upperTrunkPivot.position = Vector3.Lerp(dropPos, finalPos, accelEase);
            upperTrunkPivot.rotation = Quaternion.AngleAxis(angle, tiltAxis) * _upperRestWorldRot;
        }
        else if (elapsed < reboundEnd)
        {
            float u = Mathf.Clamp01((elapsed - tipEnd) / Mathf.Max(0.01f, upperReboundDuration));
            float thudArc = Mathf.Sin(u * Mathf.PI);
            float reboundAngle = 90f - (thudArc * 5.5f);
            Vector3 reboundPos = finalPos + new Vector3(0f, thudArc * 0.16f, 0f);

            upperTrunkPivot.position = reboundPos;
            upperTrunkPivot.rotation = Quaternion.AngleAxis(reboundAngle, tiltAxis) * _upperRestWorldRot;
        }
        else
        {
            upperTrunkPivot.position = finalPos;
            upperTrunkPivot.rotation = finalRot;
        }
    }

    private void UpdateCorePingPongBounce(float elapsed, float dt)
    {
        if (corePivot == null)
        {
            return;
        }

        float groundY = floorY + coreVisualRadius;
        float startY = _coreFallStartPos.y;
        float horizDistance = 0f;
        float posY = groundY;
        float rollSpeed = 0f;

        if (elapsed < CoreDropEnd)
        {
            float u = Mathf.Clamp01(elapsed / CoreDropEnd);
            horizDistance = Mathf.Lerp(0f, 0.60f, u) * coreDropRadius;
            posY = Mathf.Lerp(startY, groundY, u * u);
            rollSpeed = 420f;
        }
        else if (elapsed < CoreBounce1End)
        {
            TriggerBounceSquashOnce(1, 1.0f);
            float u = Mathf.Clamp01((elapsed - CoreDropEnd) / (CoreBounce1End - CoreDropEnd));
            horizDistance = Mathf.Lerp(0.60f, 0.86f, u) * coreDropRadius;
            posY = groundY + (4f * bounce1Height * u * (1f - u));
            rollSpeed = 320f;
        }
        else if (elapsed < CoreBounce2End)
        {
            TriggerBounceSquashOnce(2, 0.62f);
            float u = Mathf.Clamp01((elapsed - CoreBounce1End) / (CoreBounce2End - CoreBounce1End));
            horizDistance = Mathf.Lerp(0.86f, 0.96f, u) * coreDropRadius;
            posY = groundY + (4f * bounce2Height * u * (1f - u));
            rollSpeed = 190f;
        }
        else if (elapsed < CoreBounce3End)
        {
            TriggerBounceSquashOnce(3, 0.30f);
            float u = Mathf.Clamp01((elapsed - CoreBounce2End) / (CoreBounce3End - CoreBounce2End));
            horizDistance = Mathf.Lerp(0.96f, 1.0f, u) * coreDropRadius;
            posY = groundY + (4f * bounce3Height * u * (1f - u));
            rollSpeed = 75f;
        }
        else
        {
            horizDistance = coreDropRadius;
            posY = groundY;
            rollSpeed = 0f;
        }

        Vector3 targetPos = new Vector3(
            _coreRestWorldPos.x + (_bounceDirXZ.x * horizDistance),
            posY,
            _coreRestWorldPos.z + (_bounceDirXZ.z * horizDistance)
        );
        corePivot.position = targetPos;

        if (rollSpeed > 0f)
        {
            _coreRollAngle = _coreRollAngle + (rollSpeed * dt);
            Vector3 rollAxis = Vector3.Cross(Vector3.up, _bounceDirXZ).normalized;
            corePivot.rotation = Quaternion.AngleAxis(_coreRollAngle, rollAxis);
        }

        UpdateCoreSquash(dt);
    }

    private void TriggerBounceSquashOnce(int bounceIndex, float strength)
    {
        if (_lastBounceImpactIndex >= bounceIndex)
        {
            return;
        }

        _lastBounceImpactIndex = bounceIndex;
        _squashTimer = SquashDecayDuration;
        _squashStrength = strength;
    }

    private void UpdateCoreSquash(float dt)
    {
        if (corePivot == null)
        {
            return;
        }

        if (_squashTimer > 0f)
        {
            _squashTimer = _squashTimer - dt;
            if (_squashTimer < 0f)
            {
                _squashTimer = 0f;
            }

            float t = _squashTimer / SquashDecayDuration;
            float factor = t * _squashStrength;
            float scaleY = Mathf.Lerp(1f, 0.68f, factor);
            float scaleXZ = Mathf.Lerp(1f, 1.22f, factor);

            corePivot.localScale = new Vector3(
                _coreRestScale.x * scaleXZ,
                _coreRestScale.y * scaleY,
                _coreRestScale.z * scaleXZ
            );
        }
        else
        {
            corePivot.localScale = _coreRestScale;
        }
    }

    private void UpdateStaggerGrounded(float dt)
    {
        _staggerElapsed = _staggerElapsed + dt;
        UpdateCoreSquash(dt);

        if (corePivot != null && _squashTimer <= 0f)
        {
            float pulse = 1f + (Mathf.Sin(_elapsedIdleTime * 9f) * 0.045f);
            corePivot.localScale = _coreRestScale * pulse;
        }

        if (staggerHoldDuration > 0f && _staggerElapsed >= staggerHoldDuration)
        {
            RecoverFromStagger();
        }
    }

    private void UpdateStaggerRecovery(float dt)
    {
        _recoveryElapsed = _recoveryElapsed + dt;
        float duration = Mathf.Max(0.1f, staggerRecoveryDuration);
        float u = Mathf.Clamp01(_recoveryElapsed / duration);
        float smooth = u * u * (3f - (2f * u));

        if (upperTrunkPivot != null)
        {
            upperTrunkPivot.position = Vector3.Lerp(_upperSettledPos, _upperRestWorldPos, smooth);
            upperTrunkPivot.rotation = Quaternion.Slerp(_upperSettledRot, _upperRestWorldRot, smooth);
        }

        if (corePivot != null)
        {
            Vector3 linearPos = Vector3.Lerp(_coreSettledPos, _coreRestWorldPos, smooth);
            float liftArc = Mathf.Sin(smooth * Mathf.PI) * 0.65f;
            linearPos.y = linearPos.y + liftArc;

            corePivot.position = linearPos;
            corePivot.rotation = Quaternion.Slerp(_coreSettledRot, Quaternion.identity, smooth);
            corePivot.localScale = _coreRestScale;
        }

        if (u >= 1f)
        {
            _state = TreeVisualState.Idle;
            SetCoreExposed(false);
        }
    }

    private void UpdateOrbitingBark(float dt)
    {
        if (orbitingBarkRing == null || orbitingBarkSlabs == null)
        {
            return;
        }

        float targetOrbitSpeed = barkOrbitSpeedPhase1;
        if (_isPhase2 == true)
        {
            targetOrbitSpeed = barkOrbitSpeedPhase2;
        }

        float targetRadius = barkShieldedRadius;
        float targetTilt = -14f;
        Vector3 targetRingWorldPos = _barkRingRestWorldPos;

        if (_state == TreeVisualState.StaggerFalling || _state == TreeVisualState.StaggerGrounded)
        {
            targetRadius = barkStaggerRadius;
            targetTilt = 74f;
            targetOrbitSpeed = targetOrbitSpeed * 0.35f;
            targetRingWorldPos = _barkRingRestWorldPos + new Vector3(0f, -0.75f, 0f);
        }
        else if (_isCoreExposed == true)
        {
            targetRadius = barkExposedRadius;
            targetTilt = 52f;
            targetOrbitSpeed = targetOrbitSpeed * 0.65f;
        }

        float blend = Mathf.Clamp01(barkTransitionSpeed * dt);
        _currentBarkRadius = Mathf.Lerp(_currentBarkRadius, targetRadius, blend);
        _currentBarkTilt = Mathf.Lerp(_currentBarkTilt, targetTilt, blend);
        orbitingBarkRing.position = Vector3.Lerp(orbitingBarkRing.position, targetRingWorldPos, blend);

        _barkOrbitAngle = _barkOrbitAngle + (targetOrbitSpeed * dt);
        if (_barkOrbitAngle > 360f)
        {
            _barkOrbitAngle = _barkOrbitAngle - 360f;
        }

        orbitingBarkRing.rotation = Quaternion.Euler(0f, _barkOrbitAngle, 0f);

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            Vector3 dir = _barkSlabBaseDirs[i];
            float wave = Mathf.Sin((_elapsedIdleTime * 2.2f) + (i * 0.9f)) * 0.08f;
            float baseH = _barkSlabBaseHeights[i];

            slab.localPosition = new Vector3(
                dir.x * _currentBarkRadius,
                baseH + wave,
                dir.z * _currentBarkRadius
            );

            Quaternion outwardFacing = Quaternion.LookRotation(dir, Vector3.up);
            slab.localRotation = outwardFacing * Quaternion.Euler(_currentBarkTilt, 0f, 0f);
        }
    }

    private void UpdateCoreGlow(float dt)
    {
        if (coreEnergyRenderers == null || _corePropertyBlock == null)
        {
            return;
        }

        float targetExposure = 0f;
        if (_isCoreExposed == true)
        {
            targetExposure = 1f;
        }

        _exposureBlend = Mathf.MoveTowards(_exposureBlend, targetExposure, dt * 5f);

        float pulseFreq = Mathf.Lerp(2.0f, 7.5f, _exposureBlend);
        float pulse = 0.5f + (0.5f * Mathf.Sin(_elapsedIdleTime * pulseFreq));

        Color activeColor = Color.Lerp(coreShieldedColor, coreExposedColor, _exposureBlend);
        float baseEmission = Mathf.Lerp(coreShieldedEmission, coreExposedEmission, _exposureBlend);
        float finalEmission = baseEmission * Mathf.Lerp(0.85f, 1.25f, pulse);

        _corePropertyBlock.Clear();
        _corePropertyBlock.SetColor(_baseColorPropId, activeColor);
        _corePropertyBlock.SetColor(_legacyColorPropId, activeColor);
        _corePropertyBlock.SetColor(_emissionColorPropId, activeColor * finalEmission);

        for (int i = 0; i < coreEnergyRenderers.Length; i++)
        {
            Renderer r = coreEnergyRenderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(_corePropertyBlock);
            }
        }
    }

    private void OnGUI()
    {
        if (showPreviewControls == false)
        {
            return;
        }

        float panelWidth = 220f;
        float panelHeight = 148f;
        Rect panelRect = new Rect(Screen.width - panelWidth - 15f, 15f, panelWidth, panelHeight);

        GUILayout.BeginArea(panelRect, GUI.skin.box);
        GUILayout.Label("Tree Visual Preview");
        string coreLabel = "SHIELDED";
        if (_isCoreExposed == true)
        {
            coreLabel = "EXPOSED";
        }

        GUILayout.Label("State: " + _state.ToString() + " | Core: " + coreLabel);

        if (GUILayout.Button("Trigger Stagger Bounce") == true)
        {
            TriggerStagger(playerTransform);
        }

        if (GUILayout.Button("Toggle Core Expose") == true)
        {
            ToggleCoreExposedPreview();
        }

        string p2Label = "Phase 2 Bark: OFF";
        if (_isPhase2 == true)
        {
            p2Label = "Phase 2 Bark: ON";
        }

        if (GUILayout.Button(p2Label) == true)
        {
            if (_isPhase2 == true)
            {
                SetPhase2(false);
            }
            else
            {
                SetPhase2(true);
            }
        }

        GUILayout.EndArea();
    }
}
