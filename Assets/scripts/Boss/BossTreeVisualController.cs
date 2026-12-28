using System;
using System.Collections.Generic;
using UnityEngine;

public class BossTreeVisualController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private Transform trunkAnchor;
    [SerializeField] private Transform upperTrunkPivot;
    [SerializeField] private Transform corePivot;
    [SerializeField] private Collider coreCollider;
    [SerializeField] private Transform orbitingBarkRing;
    [SerializeField] private Transform[] orbitingBarkSlabs;
    [SerializeField] private Transform rootsRoot;
    [SerializeField] private Renderer[] coreEnergyRenderers;
    [SerializeField] private Transform playerTransform;

    [Header("Idle Hover & Bark Orbit")]
    [SerializeField] private float upperHoverAmplitude = 0.14f;
    [SerializeField] private float upperHoverFrequency = 0.55f;
    [SerializeField] private float upperSwayDegrees = 1.6f;
    [SerializeField] private float coreHoverAmplitude = 0.12f;
    [SerializeField] private float coreSpinSpeed = 28f;
    [SerializeField] private float barkOrbitSpeedPhase1 = 52f;
    [SerializeField] private float barkOrbitSpeedPhase2 = 225f;
    [SerializeField] private float barkShieldedRadius = 1.15f;
    [SerializeField] private float barkExposedRadius = 2.35f;
    [SerializeField] private float barkStaggerRadius = 2.85f;
    [SerializeField] private float barkTransitionSpeed = 7.5f;

    [Header("Phase 2 Visual Escalation")]
    [SerializeField] private float phase2MinOrbitSpeed = 225f;
    [SerializeField] private float phase2PulseDuration = 0.48f;
    [SerializeField] private float phase2BarkBurstRadius = 1.25f;
    [SerializeField] private float phase2UpperHeaveHeight = 0.55f;
    [SerializeField] private float phase2BarkWaveAmplitude = 0.24f;
    [SerializeField] private float phase2BarkRadiusBonus = 0.40f;
    [SerializeField] private Color phase2CoreAccentColor = new Color(0.98f, 0.18f, 0.72f, 1f);
    [SerializeField] private Color phase2BarkGlowColor = new Color(1.0f, 0.20f, 0.62f, 1f);
    [SerializeField] private Color phase1BarkGlowColor = new Color(0.16f, 0.88f, 1.0f, 1f);

    [Header("Phase 2 Root Growth")]
    [SerializeField] private float phase2RootWidthMultiplier = 1.15f;
    [SerializeField] private float phase2RootHeightMultiplier = 1.22f;
    [SerializeField] private float phase2ForkLengthMultiplier = 1.25f;
    [SerializeField] private float phase2OffshootCascadeDuration = 0.70f;
    [SerializeField] private float phase2OffshootPopDuration = 0.55f;
    [SerializeField] private float phase2Gen2WaveOffset = 0.55f;
    [SerializeField] private float phase2Gen3WaveOffset = 1.15f;
    [SerializeField] private float phase2CascadeSpreadDuration = 1.50f;
    [SerializeField] private float minTendrilGrowDuration = 0.85f;
    [SerializeField] private float maxTendrilGrowDuration = 2.15f;
    [SerializeField] private float maxTendrilStartJitter = 0.50f;
    [SerializeField] private float minRootSpeedBias = 0.75f;
    [SerializeField] private float maxRootSpeedBias = 1.35f;
    [SerializeField] private Color phase1RootVeinColor = new Color(0.85f, 0.14f, 0.34f, 1f);
    [SerializeField] private Color phase2RootVeinColor = new Color(1.0f, 0.18f, 0.56f, 1f);

    [Header("Core Exposure Visuals")]
    [SerializeField] private Color coreShieldedColor = new Color(0.18f, 0.78f, 0.96f, 1f);
    [SerializeField] private Color coreExposedColor = new Color(0.45f, 0.96f, 1.0f, 1f);
    [SerializeField] private float coreShieldedEmission = 1.8f;
    [SerializeField] private float coreExposedEmission = 4.2f;

    [Header("Core Beacon & Aura Light")]
    [SerializeField] private float phase2CoreEmissionMultiplier = 1.0f;
    [SerializeField] private float coreLightDayIntensity = 1.8f;
    [SerializeField] private float coreLightEclipseIntensity = 15.0f;
    [SerializeField] private float coreLightRange = 20.0f;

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

    private const float TwoPi = Mathf.PI * 2f;

    private BossTreeBarkOrbitRig _barkOrbitRig;
    private BossTreeRootGrowthRig _rootGrowthRig;
    private BossTreeStaggerRig _staggerRig;
    private BossTreeGlowController _glowController;
    private BossBarkBlastController _barkBlastController;
    private BossDebugOverlay _debugOverlay;
    private BossBrain _bossBrain;
    private Renderer[] _coreHaloRenderers;
    private Renderer[] _allCorruptionVeinRenderers;

    private bool _isCoreExposed;
    private bool _isCorePunishWindow;
    private bool _isPhase2;
    private bool _isUpperTrunkExternallyControlled;
    private bool _hasCachedRestTransforms;
    private float _elapsedIdleTime;
    private float _phase2Blend;
    private float _phase2PulseTimer;

    private Vector3 _upperRestWorldPos;
    private Quaternion _upperRestWorldRot;
    private Vector3 _coreRestWorldPos;
    private Vector3 _coreRestScale;

    public bool IsCoreExposed
    {
        get { return _isCoreExposed; }
    }

    public bool IsCorePunishWindow
    {
        get { return _isCorePunishWindow; }
    }

    public bool IsStaggered
    {
        get
        {
            if (_staggerRig == null)
            {
                return false;
            }

            return _staggerRig.IsStaggered;
        }
    }

    public bool IsPhase2
    {
        get { return _isPhase2; }
    }

    public bool IsBarkBlasted
    {
        get
        {
            if (_barkBlastController == null)
            {
                return false;
            }

            return _barkBlastController.IsBlastedOut;
        }
    }

    public string VisualStateName
    {
        get
        {
            if (_staggerRig == null)
            {
                return BossTreeVisualState.Idle.ToString();
            }

            return _staggerRig.State.ToString();
        }
    }

    public Transform TrunkAnchor
    {
        get { return trunkAnchor; }
    }

    public Transform UpperTrunkPivot
    {
        get { return upperTrunkPivot; }
    }

    public Vector3 UpperRestWorldPos
    {
        get
        {
            CacheRestTransforms();
            return _upperRestWorldPos;
        }
    }

    public Quaternion UpperRestWorldRot
    {
        get
        {
            CacheRestTransforms();
            return _upperRestWorldRot;
        }
    }

    public Transform CorePivot
    {
        get { return corePivot; }
    }

    public Vector3 CoreRestWorldPos
    {
        get
        {
            CacheRestTransforms();
            return _coreRestWorldPos;
        }
    }

    public float FloorY
    {
        get { return floorY; }
    }

    public bool IsPreviewControlsVisible
    {
        get { return showPreviewControls; }
    }

    public void SetPreviewControlsVisible(bool visible)
    {
        showPreviewControls = visible;
    }

    public void SetUpperTrunkExternallyControlled(bool isControlled)
    {
        _isUpperTrunkExternallyControlled = isControlled;
    }

    public void ResetUpperTrunkToRest()
    {
        _isUpperTrunkExternallyControlled = false;

        if (_barkBlastController != null)
        {
            _barkBlastController.CancelImmediate();
        }

        if (_hasCachedRestTransforms == false)
        {
            return;
        }

        if (upperTrunkPivot != null)
        {
            upperTrunkPivot.position = _upperRestWorldPos;
            upperTrunkPivot.rotation = _upperRestWorldRot;
        }
    }

    public event Action<bool> OnCoreExposureChanged;
    public event Action<bool> OnPhase2StateChanged;
    public event Action OnStaggerRecovered;
    public event Action<Vector3> OnCoreCritTriggered;
    public event Action<Vector3> OnBarkRetractedByRanged;
    public event Action<Vector3> OnTrunkCollapseImpact;
    public event Action<int, float, Vector3> OnCoreBounceImpact;

    private void Awake()
    {
        ResolveFallbackReferences();
        CacheRestTransforms();
        InitializeVisualRigs();
        ApplyCoreColliderState();
    }

    private void OnDestroy()
    {
        if (_glowController != null)
        {
            _glowController.Dispose();
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _elapsedIdleTime = _elapsedIdleTime + dt;

        UpdatePhase2State(dt);
        float pulseArc = GetPhase2PulseArc();

        if (_rootGrowthRig != null)
        {
            _rootGrowthRig.UpdateGrowth(
                dt,
                _isPhase2,
                pulseArc,
                phase2CascadeSpreadDuration,
                phase2RootWidthMultiplier,
                phase2RootHeightMultiplier,
                phase2ForkLengthMultiplier
            );
        }

        UpdateCurrentVisualState(dt, pulseArc);
        UpdateGlows(dt, pulseArc);
    }

    public void SetCoreExposed(bool exposed)
    {
        if (exposed == false)
        {
            _isCorePunishWindow = false;
        }

        if (_isCoreExposed == exposed)
        {
            return;
        }

        _isCoreExposed = exposed;
        ApplyCoreColliderState();

        if (_isCoreExposed == false && _barkBlastController != null && _barkBlastController.IsBlastedOut == true)
        {
            _barkBlastController.BeginRecall(orbitingBarkSlabs);
        }

        if (OnCoreExposureChanged != null)
        {
            OnCoreExposureChanged.Invoke(_isCoreExposed);
        }
    }

    public void SetCorePunishWindow(bool isPunishWindow)
    {
        _isCorePunishWindow = isPunishWindow;
    }

    public bool HandleCoreShotByRanged()
    {
        if (_isCoreExposed == false || _isCorePunishWindow == false || IsStaggered == true)
        {
            return false;
        }

        _isCorePunishWindow = false;
        SetCoreExposed(false);

        if (OnBarkRetractedByRanged != null)
        {
            Vector3 corePos = _coreRestWorldPos;
            if (corePivot != null)
            {
                corePos = corePivot.position;
            }
            OnBarkRetractedByRanged.Invoke(corePos);
        }

        return true;
    }

    public void SetCoreChargeShake(float intensity)
    {
        if (_barkBlastController != null)
        {
            _barkBlastController.SetChargeShakeIntensity(intensity);
        }
    }

    public void TriggerBarkBlastOutward(float blastRadius)
    {
        if (_barkBlastController == null)
        {
            return;
        }

        CacheRestTransforms();
        Vector3 blastCenter = _coreRestWorldPos;
        if (corePivot != null)
        {
            blastCenter = corePivot.position;
        }

        _barkBlastController.TriggerBlastOutward(orbitingBarkSlabs, blastCenter, blastRadius, floorY);
    }

    public void RecallBlastedBark()
    {
        if (_barkBlastController != null)
        {
            _barkBlastController.BeginRecall(orbitingBarkSlabs);
        }
    }

    public void SetPhase2(bool phase2Active)
    {
        bool wasPhase2 = _isPhase2;
        _isPhase2 = phase2Active;

        if (_isPhase2 == true && wasPhase2 == false)
        {
            _phase2PulseTimer = phase2PulseDuration;
            if (_rootGrowthRig != null && _rootGrowthRig.RootGrowthProgress <= 0.01f)
            {
                _rootGrowthRig.RandomizeCreepingRootTimings(
                    phase2CascadeSpreadDuration,
                    phase2Gen2WaveOffset,
                    phase2Gen3WaveOffset,
                    minTendrilGrowDuration,
                    maxTendrilGrowDuration,
                    maxTendrilStartJitter,
                    minRootSpeedBias,
                    maxRootSpeedBias
                );
            }
        }

        if (_isPhase2 != wasPhase2)
        {
            if (OnPhase2StateChanged != null)
            {
                OnPhase2StateChanged.Invoke(_isPhase2);
            }
        }
    }

    public void PlayCoreCritFeedback()
    {
        if (_glowController != null)
        {
            _glowController.TriggerCoreCritFlash();
        }

        if (OnCoreCritTriggered != null)
        {
            Vector3 corePos = _coreRestWorldPos;
            if (corePivot != null)
            {
                corePos = corePivot.position;
            }
            OnCoreCritTriggered.Invoke(corePos);
        }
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
        if (_staggerRig == null)
        {
            return;
        }

        CacheRestTransforms();
        _isUpperTrunkExternallyControlled = false;

        if (_barkBlastController != null)
        {
            _barkBlastController.CancelImmediate();
        }

        _staggerRig.BeginStagger(
            transform,
            trunkAnchor,
            upperTrunkPivot,
            corePivot,
            _coreRestWorldPos,
            _coreRestScale,
            instigator,
            coreBounceAngleOffset,
            coreDropRadius,
            floorY,
            _barkOrbitRig
        );

        SetCoreExposed(true);
    }

    public void RecoverFromStagger()
    {
        if (_staggerRig == null)
        {
            return;
        }

        _staggerRig.BeginRecovery(upperTrunkPivot, corePivot, _coreRestScale, _barkOrbitRig);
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

        if (rootsRoot == null)
        {
            rootsRoot = transform.Find("model/roots");
        }
    }

    private void CacheRestTransforms()
    {
        if (_hasCachedRestTransforms == true)
        {
            return;
        }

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

        _hasCachedRestTransforms = true;
    }

    private void InitializeVisualRigs()
    {
        _barkOrbitRig = new BossTreeBarkOrbitRig();
        _barkOrbitRig.Initialize(orbitingBarkRing, orbitingBarkSlabs, barkShieldedRadius);

        _rootGrowthRig = new BossTreeRootGrowthRig();
        _rootGrowthRig.Initialize(
            rootsRoot,
            phase2CascadeSpreadDuration,
            phase2Gen2WaveOffset,
            phase2Gen3WaveOffset,
            minTendrilGrowDuration,
            maxTendrilGrowDuration,
            maxTendrilStartJitter,
            minRootSpeedBias,
            maxRootSpeedBias
        );

        _staggerRig = new BossTreeStaggerRig();
        _staggerRig.OnTrunkCollapseImpact += HandleStaggerTrunkImpact;
        _staggerRig.OnCoreBounceImpact += HandleStaggerCoreBounceImpact;

        _glowController = new BossTreeGlowController();
        _glowController.Initialize();

        _barkBlastController = new BossBarkBlastController();
        int slabCount = 0;
        if (orbitingBarkSlabs != null)
        {
            slabCount = orbitingBarkSlabs.Length;
        }
        _barkBlastController.Initialize(slabCount);

        _bossBrain = GetComponent<BossBrain>();
        if (_bossBrain == null)
        {
            _bossBrain = GetComponentInParent<BossBrain>();
        }

        _debugOverlay = new BossDebugOverlay();
        CollectCoreHaloRenderers();
        CollectAllCorruptionVeinRenderers();
        if (_glowController != null)
        {
            Renderer[] barkGlowRenderers = null;
            if (_barkOrbitRig != null)
            {
                barkGlowRenderers = _barkOrbitRig.BarkGlowRenderers;
            }

            _glowController.InitializeCoreMaterial(coreEnergyRenderers);
            _glowController.InitializeCoreHaloMaterial(_coreHaloRenderers);
            _glowController.InitializeBarkGlowMaterial(barkGlowRenderers);
            _glowController.InitializeVeinMaterial(_allCorruptionVeinRenderers);
            _glowController.InitializeCoreAuraLight(corePivot, coreLightDayIntensity, coreLightRange);
            _glowController.InitializeCoreAuraSpheres(corePivot);
        }
    }

    private void CollectCoreHaloRenderers()
    {
        if (corePivot == null)
        {
            _coreHaloRenderers = new Renderer[0];
            return;
        }

        List<Renderer> collected = new List<Renderer>(4);
        Renderer[] candidates = corePivot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            Renderer r = candidates[i];
            if (r == null)
            {
                continue;
            }

            if (r.gameObject.name.StartsWith("CoreCorruptionHalo") == true)
            {
                collected.Add(r);
            }
        }

        _coreHaloRenderers = collected.ToArray();
    }

    private void CollectAllCorruptionVeinRenderers()
    {
        List<Renderer> collected = new List<Renderer>(64);

        if (_rootGrowthRig != null && _rootGrowthRig.RootVeinRenderers != null)
        {
            Renderer[] rootVeins = _rootGrowthRig.RootVeinRenderers;
            for (int i = 0; i < rootVeins.Length; i++)
            {
                if (rootVeins[i] != null)
                {
                    collected.Add(rootVeins[i]);
                }
            }
        }

        CollectCorruptionRenderersUnder(trunkAnchor, collected);
        CollectCorruptionRenderersUnder(upperTrunkPivot, collected);

        _allCorruptionVeinRenderers = collected.ToArray();
    }

    private void CollectCorruptionRenderersUnder(Transform root, List<Renderer> destination)
    {
        if (root == null || destination == null)
        {
            return;
        }

        Renderer[] candidates = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            Renderer r = candidates[i];
            if (r == null)
            {
                continue;
            }

            string objName = r.gameObject.name;
            bool isCorruptionPart = objName.StartsWith("CorruptionCrack_") == true
                || objName.StartsWith("CorruptionStreak_") == true
                || objName.StartsWith("CorruptionPod_") == true;
            if (isCorruptionPart == true)
            {
                destination.Add(r);
            }
        }
    }

    private void ApplyCoreColliderState()
    {
        if (coreCollider != null)
        {
            coreCollider.enabled = _isCoreExposed;
        }
    }

    private void UpdatePhase2State(float dt)
    {
        float targetPhase2 = 0f;
        if (_isPhase2 == true)
        {
            targetPhase2 = 1f;
        }

        _phase2Blend = Mathf.MoveTowards(_phase2Blend, targetPhase2, dt * 3.5f);

        if (_phase2PulseTimer > 0f)
        {
            _phase2PulseTimer = _phase2PulseTimer - dt;
            if (_phase2PulseTimer < 0f)
            {
                _phase2PulseTimer = 0f;
            }
        }
    }

    private float GetPhase2PulseArc()
    {
        if (_phase2PulseTimer <= 0f || phase2PulseDuration <= 0.01f)
        {
            return 0f;
        }

        float progress = 1f - Mathf.Clamp01(_phase2PulseTimer / phase2PulseDuration);
        return Mathf.Sin(progress * Mathf.PI);
    }

    private void UpdateCurrentVisualState(float dt, float pulseArc)
    {
        BossTreeVisualState state = BossTreeVisualState.Idle;
        if (_staggerRig != null)
        {
            state = _staggerRig.State;
        }

        if (state == BossTreeVisualState.Idle)
        {
            UpdateIdleMotion(dt, pulseArc);

            bool barkBlasted = _barkBlastController != null && _barkBlastController.IsControllingBark == true;
            if (barkBlasted == true)
            {
                _barkBlastController.Update(
                    dt,
                    _elapsedIdleTime,
                    orbitingBarkSlabs,
                    orbitingBarkRing,
                    barkShieldedRadius,
                    _phase2Blend,
                    phase2BarkRadiusBonus
                );
            }
            else if (_barkOrbitRig != null)
            {
                float inwardPull = 0f;
                if (_barkBlastController != null)
                {
                    inwardPull = _barkBlastController.GetChargeInwardPull();
                }

                float effectiveShieldedRadius = barkShieldedRadius - inwardPull;
                if (effectiveShieldedRadius < 0.72f)
                {
                    effectiveShieldedRadius = 0.72f;
                }

                _barkOrbitRig.UpdateIdleOrbit(
                    dt,
                    _elapsedIdleTime,
                    _phase2Blend,
                    pulseArc,
                    _isCoreExposed,
                    barkOrbitSpeedPhase1,
                    barkOrbitSpeedPhase2,
                    phase2MinOrbitSpeed,
                    effectiveShieldedRadius,
                    barkExposedRadius,
                    phase2BarkRadiusBonus,
                    phase2BarkBurstRadius,
                    phase2BarkWaveAmplitude,
                    barkTransitionSpeed
                );
            }
        }
        else if (state == BossTreeVisualState.StaggerFalling)
        {
            _staggerRig.UpdateFalling(
                dt,
                upperTrunkPivot,
                corePivot,
                _upperRestWorldPos,
                _upperRestWorldRot,
                _coreRestWorldPos,
                _coreRestScale,
                floorY,
                upperFallOutwardOffset,
                upperFallGroundedY,
                upperDropDuration,
                upperTipDuration,
                upperReboundDuration,
                coreDropRadius,
                coreVisualRadius,
                bounce1Height,
                bounce2Height,
                bounce3Height
            );

            if (_barkOrbitRig != null)
            {
                if (_staggerRig.State == BossTreeVisualState.StaggerGrounded)
                {
                    _barkOrbitRig.KeepGrounded();
                }
                else
                {
                    _barkOrbitRig.UpdateStaggerFall(_staggerRig.StaggerElapsed);
                }
            }
        }
        else if (state == BossTreeVisualState.StaggerGrounded)
        {
            bool shouldRecover = _staggerRig.UpdateGrounded(
                dt,
                _elapsedIdleTime,
                corePivot,
                _coreRestScale,
                staggerHoldDuration
            );

            if (_barkOrbitRig != null)
            {
                _barkOrbitRig.KeepGrounded();
            }

            if (shouldRecover == true)
            {
                RecoverFromStagger();
            }
        }
        else if (state == BossTreeVisualState.StaggerRecovering)
        {
            bool finishedRecovery = _staggerRig.UpdateRecovering(
                dt,
                upperTrunkPivot,
                corePivot,
                _upperRestWorldPos,
                _upperRestWorldRot,
                _coreRestWorldPos,
                _coreRestScale,
                staggerRecoveryDuration
            );

            if (_barkOrbitRig != null)
            {
                _barkOrbitRig.UpdateStaggerRecovery(
                    dt,
                    _staggerRig.RecoveryElapsed,
                    staggerRecoveryDuration,
                    _phase2Blend,
                    barkOrbitSpeedPhase1,
                    barkOrbitSpeedPhase2,
                    phase2MinOrbitSpeed,
                    barkShieldedRadius,
                    phase2BarkRadiusBonus
                );
            }

            if (finishedRecovery == true)
            {
                SetCoreExposed(false);

                if (OnStaggerRecovered != null)
                {
                    OnStaggerRecovered.Invoke();
                }
            }
        }
    }

    private void UpdateIdleMotion(float dt, float pulseArc)
    {
        float freqMult = Mathf.Lerp(1f, 1.85f, _phase2Blend);
        float swayMult = Mathf.Lerp(1f, 2.2f, _phase2Blend);

        if (upperTrunkPivot != null && _isUpperTrunkExternallyControlled == false)
        {
            float hoverY = Mathf.Sin(_elapsedIdleTime * upperHoverFrequency * freqMult * TwoPi) * upperHoverAmplitude;
            float heaveY = pulseArc * phase2UpperHeaveHeight;
            float swayX = Mathf.Sin(_elapsedIdleTime * 0.42f * freqMult * TwoPi) * (upperSwayDegrees * swayMult);
            float swayZ = Mathf.Cos(_elapsedIdleTime * 0.35f * freqMult * TwoPi) * (upperSwayDegrees * swayMult);

            upperTrunkPivot.position = _upperRestWorldPos + new Vector3(0f, hoverY + heaveY, 0f);
            upperTrunkPivot.rotation = _upperRestWorldRot * Quaternion.Euler(swayX, 0f, swayZ);
        }

        if (corePivot != null)
        {
            float coreHoverY = Mathf.Sin((_elapsedIdleTime * upperHoverFrequency * freqMult * TwoPi) + 1.1f) * coreHoverAmplitude;
            float spinMult = Mathf.Lerp(1f, 3.2f, _phase2Blend);
            Vector3 shakeOffset = Vector3.zero;
            float shakeScale = 1f;

            if (_barkBlastController != null)
            {
                shakeOffset = _barkBlastController.GetCoreShakeOffset(_elapsedIdleTime);
                shakeScale = _barkBlastController.GetCoreShakeScaleMultiplier(_elapsedIdleTime);
                spinMult = spinMult * _barkBlastController.GetCoreSpinBoostMultiplier();
            }

            corePivot.position = _coreRestWorldPos + new Vector3(0f, coreHoverY, 0f) + shakeOffset;
            corePivot.Rotate(Vector3.up * (coreSpinSpeed * spinMult * dt), Space.World);

            float scalePulse = (1f + (pulseArc * 0.22f)) * shakeScale;
            corePivot.localScale = _coreRestScale * scalePulse;
        }
    }

    private void UpdateGlows(float dt, float pulseArc)
    {
        if (_glowController == null)
        {
            return;
        }

        bool isSquashing = false;
        if (_staggerRig != null)
        {
            isSquashing = _staggerRig.IsSquashing;
        }

        Renderer[] barkGlowRenderers = null;
        if (_barkOrbitRig != null)
        {
            barkGlowRenderers = _barkOrbitRig.BarkGlowRenderers;
        }

        Renderer[] veinRenderers = _allCorruptionVeinRenderers;
        if (veinRenderers == null && _rootGrowthRig != null)
        {
            veinRenderers = _rootGrowthRig.RootVeinRenderers;
        }

        _glowController.UpdateGlows(
            dt,
            _elapsedIdleTime,
            _isCoreExposed,
            _phase2Blend,
            pulseArc,
            isSquashing,
            corePivot,
            _coreRestScale,
            coreEnergyRenderers,
            _coreHaloRenderers,
            barkGlowRenderers,
            veinRenderers,
            coreShieldedColor,
            coreExposedColor,
            phase2CoreAccentColor,
            coreShieldedEmission,
            coreExposedEmission,
            phase2CoreEmissionMultiplier,
            phase1BarkGlowColor,
            phase2BarkGlowColor,
            phase1RootVeinColor,
            phase2RootVeinColor,
            coreLightDayIntensity,
            coreLightEclipseIntensity,
            coreLightRange
        );
    }

    private void OnGUI()
    {
        if (showPreviewControls == false)
        {
            return;
        }

        if (_debugOverlay != null)
        {
            _debugOverlay.Draw(this, _bossBrain, playerTransform);
        }
    }

    private void HandleStaggerTrunkImpact(Vector3 impactPosition)
    {
        if (OnTrunkCollapseImpact != null)
        {
            OnTrunkCollapseImpact.Invoke(impactPosition);
        }
    }

    private void HandleStaggerCoreBounceImpact(int bounceIndex, float strength, Vector3 impactPosition)
    {
        if (OnCoreBounceImpact != null)
        {
            OnCoreBounceImpact.Invoke(bounceIndex, strength, impactPosition);
        }
    }
}
