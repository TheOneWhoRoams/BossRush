using System;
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
#pragma warning disable CS0414
    [SerializeField] private float barkStaggerRadius = 2.85f;
#pragma warning restore CS0414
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
#pragma warning disable CS0414
    [SerializeField] private float phase2OffshootCascadeDuration = 0.70f;
    [SerializeField] private float phase2OffshootPopDuration = 0.55f;
#pragma warning restore CS0414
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

    private readonly BossTreeRigConfig _rigConfig = new BossTreeRigConfig();
    private BossTreeRigCoordinator _rigCoordinator;
    private BossDebugOverlay _debugOverlay;
    private BossBrain _bossBrain;
    private bool _isCoreExposed;
    private bool _isCorePunishWindow;
    private bool _isPhase2;
    private bool _isUpperTrunkExternallyControlled;
    private bool _isCoreAndBarkExternallyControlled;

    public bool IsCoreExposed { get { return _isCoreExposed; } }
    public bool IsCorePunishWindow { get { return _isCorePunishWindow; } }
    public bool IsPhase2 { get { return _isPhase2; } }
    public Transform TrunkAnchor { get { return trunkAnchor; } }
    public Transform UpperTrunkPivot { get { return upperTrunkPivot; } }
    public Transform CorePivot { get { return corePivot; } }
    public Transform OrbitingBarkRing { get { return orbitingBarkRing; } }
    public Transform[] OrbitingBarkSlabs { get { return orbitingBarkSlabs; } }
    public float FloorY { get { return floorY; } }
    public float UpperFallOutwardOffset { get { return upperFallOutwardOffset; } }
    public float UpperFallGroundedY { get { return upperFallGroundedY; } }
    public float CoreVisualRadius { get { return coreVisualRadius; } }
    public float BarkShieldedRadius { get { return barkShieldedRadius; } }
    public bool IsPreviewControlsVisible { get { return showPreviewControls; } }
    public bool IsStaggered { get { if (_rigCoordinator == null) { return false; } return _rigCoordinator.IsStaggered; } }
    public bool IsBarkBlasted { get { if (_rigCoordinator == null) { return false; } return _rigCoordinator.IsBarkBlasted; } }
    public string VisualStateName { get { if (_rigCoordinator == null) { return "Idle"; } return _rigCoordinator.VisualStateName; } }
    public Vector3 UpperRestWorldPos { get { _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot); return _rigConfig.UpperRestWorldPos; } }
    public Quaternion UpperRestWorldRot { get { _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot); return _rigConfig.UpperRestWorldRot; } }
    public Vector3 CoreRestWorldPos { get { _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot); return _rigConfig.CoreRestWorldPos; } }
    public Vector3 CoreRestScale { get { _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot); return _rigConfig.CoreRestScale; } }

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
        _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot);
        SyncRigConfig();

        _bossBrain = GetComponent<BossBrain>();
        if (_bossBrain == null)
        {
            _bossBrain = GetComponentInParent<BossBrain>();
        }

        _debugOverlay = new BossDebugOverlay();
        _rigCoordinator = new BossTreeRigCoordinator();
        _rigCoordinator.Initialize(_rigConfig, HandleStaggerTrunkImpact, HandleStaggerCoreBounceImpact);
        ApplyCoreColliderState();
    }

    private void OnDestroy()
    {
        if (_rigCoordinator != null)
        {
            _rigCoordinator.Dispose();
        }
    }

    private void Update()
    {
        if (_rigCoordinator == null)
        {
            return;
        }

        SyncRigConfig();
        bool staggerJustRecovered = _rigCoordinator.UpdateFrame(
            Time.deltaTime, _isPhase2, _isCoreExposed, _isUpperTrunkExternallyControlled, _isCoreAndBarkExternallyControlled, _rigConfig
        );

        if (staggerJustRecovered == true)
        {
            SetCoreExposed(false);
            if (OnStaggerRecovered != null)
            {
                OnStaggerRecovered.Invoke();
            }
        }
    }

    private void OnGUI()
    {
        if (showPreviewControls == true && _debugOverlay != null)
        {
            _debugOverlay.Draw(this, _bossBrain, playerTransform);
        }
    }

    public void SetPreviewControlsVisible(bool visible) { showPreviewControls = visible; }
    public void SetUpperTrunkExternallyControlled(bool isControlled) { _isUpperTrunkExternallyControlled = isControlled; }
    public void SetCoreAndBarkExternallyControlled(bool isControlled) { _isCoreAndBarkExternallyControlled = isControlled; }
    public void SetCorePunishWindow(bool isPunishWindow) { _isCorePunishWindow = isPunishWindow; }

    public void ResetUpperTrunkToRest()
    {
        _isUpperTrunkExternallyControlled = false;
        if (_rigCoordinator != null) { _rigCoordinator.CancelBarkBlastImmediate(); }
        if (_rigConfig.HasCachedRestTransforms == true && upperTrunkPivot != null)
        {
            upperTrunkPivot.position = _rigConfig.UpperRestWorldPos;
            upperTrunkPivot.rotation = _rigConfig.UpperRestWorldRot;
        }
    }

    public void ResetCoreAndBarkToRest()
    {
        _isCoreAndBarkExternallyControlled = false;
        if (_rigCoordinator != null) { _rigCoordinator.ResetBarkRingToRest(_rigConfig); }
        if (_rigConfig.HasCachedRestTransforms == true && corePivot != null)
        {
            corePivot.position = _rigConfig.CoreRestWorldPos;
            corePivot.rotation = Quaternion.identity;
            corePivot.localScale = _rigConfig.CoreRestScale;
        }
    }

    public void SetCoreExposed(bool exposed)
    {
        if (exposed == false) { _isCorePunishWindow = false; }
        if (_isCoreExposed == exposed) { return; }

        _isCoreExposed = exposed;
        ApplyCoreColliderState();

        if (_isCoreExposed == false && _rigCoordinator != null)
        {
            _rigCoordinator.RecallBlastedBarkIfOut(orbitingBarkSlabs);
        }

        if (OnCoreExposureChanged != null) { OnCoreExposureChanged.Invoke(_isCoreExposed); }
    }

    public bool HandleCoreShotByRanged()
    {
        if (_isCoreExposed == false || _isCorePunishWindow == false || IsStaggered == true)
        {
            return false;
        }

        _isCorePunishWindow = false;
        SetCoreExposed(false);

        if (OnBarkRetractedByRanged != null) { OnBarkRetractedByRanged.Invoke(GetCurrentCoreWorldPos()); }
        return true;
    }

    public void SetCoreChargeShake(float intensity)
    {
        if (_rigCoordinator != null) { _rigCoordinator.SetCoreChargeShake(intensity); }
    }

    public void TriggerBarkBlastOutward(float blastRadius)
    {
        if (_rigCoordinator == null) { return; }
        _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot);
        SyncRigConfig();
        _rigCoordinator.TriggerBarkBlastOutward(_rigConfig, blastRadius);
    }

    public void RecallBlastedBark()
    {
        if (_rigCoordinator != null) { _rigCoordinator.RecallBlastedBark(orbitingBarkSlabs); }
    }

    public void SetPhase2(bool phase2Active)
    {
        bool wasPhase2 = _isPhase2;
        _isPhase2 = phase2Active;

        if (_isPhase2 == true && wasPhase2 == false && _rigCoordinator != null)
        {
            SyncRigConfig();
            _rigCoordinator.OnPhase2Entered(_rigConfig);
        }

        if (_isPhase2 != wasPhase2 && OnPhase2StateChanged != null) { OnPhase2StateChanged.Invoke(_isPhase2); }
    }

    public void PlayCoreCritFeedback()
    {
        if (_rigCoordinator != null) { _rigCoordinator.PlayCoreCritFlash(); }
        if (OnCoreCritTriggered != null) { OnCoreCritTriggered.Invoke(GetCurrentCoreWorldPos()); }
    }

    public void PlayTrunkHitFeedback()
    {
        if (_rigCoordinator != null) { _rigCoordinator.PlayTrunkHitFlash(); }
    }

    [ContextMenu("Preview: Trigger Stagger Fall + Ping-Pong Bounce")]
    public void TriggerStaggerPreview() { TriggerStagger(playerTransform); }

    [ContextMenu("Preview: Toggle Core Exposed")]
    public void ToggleCoreExposedPreview()
    {
        if (_isCoreExposed == true) { SetCoreExposed(false); }
        else { SetCoreExposed(true); }
    }

    [ContextMenu("Preview: Recover From Stagger")]
    public void RecoverFromStaggerPreview() { RecoverFromStagger(); }

    public void TriggerStagger(Transform instigator)
    {
        if (_rigCoordinator == null) { return; }
        _rigConfig.CacheRestTransforms(upperTrunkPivot, corePivot);
        SyncRigConfig();
        _isUpperTrunkExternallyControlled = false;
        _isCoreAndBarkExternallyControlled = false;
        _rigCoordinator.BeginStagger(transform, instigator, _rigConfig);
        SetCoreExposed(true);
    }

    public void RecoverFromStagger()
    {
        if (_rigCoordinator != null)
        {
            SyncRigConfig();
            _rigCoordinator.BeginRecovery(_rigConfig);
        }
    }

    private void ResolveFallbackReferences()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null) { playerTransform = playerObj.transform; }
        }

        if (rootsRoot == null) { rootsRoot = transform.Find("model/roots"); }
    }

    private void ApplyCoreColliderState()
    {
        if (coreCollider != null) { coreCollider.enabled = _isCoreExposed; }
    }

    private Vector3 GetCurrentCoreWorldPos()
    {
        if (corePivot != null) { return corePivot.position; }
        return _rigConfig.CoreRestWorldPos;
    }

    private void SyncRigConfig()
    {
        _rigConfig.SetReferences(trunkAnchor, upperTrunkPivot, corePivot, orbitingBarkRing, orbitingBarkSlabs, rootsRoot, coreEnergyRenderers);
        _rigConfig.SetOrbitAndHover(
            upperHoverAmplitude, upperHoverFrequency, upperSwayDegrees, coreHoverAmplitude, coreSpinSpeed,
            barkOrbitSpeedPhase1, barkOrbitSpeedPhase2, barkShieldedRadius, barkExposedRadius, barkTransitionSpeed
        );
        _rigConfig.SetPhase2AndRootGrowth(
            phase2MinOrbitSpeed, phase2PulseDuration, phase2BarkBurstRadius, phase2UpperHeaveHeight,
            phase2BarkWaveAmplitude, phase2BarkRadiusBonus, phase2CoreAccentColor, phase2BarkGlowColor, phase1BarkGlowColor,
            phase2RootWidthMultiplier, phase2RootHeightMultiplier, phase2ForkLengthMultiplier,
            phase2Gen2WaveOffset, phase2Gen3WaveOffset, phase2CascadeSpreadDuration,
            minTendrilGrowDuration, maxTendrilGrowDuration, maxTendrilStartJitter,
            minRootSpeedBias, maxRootSpeedBias, phase1RootVeinColor, phase2RootVeinColor
        );
        _rigConfig.SetCoreAndLight(
            coreShieldedColor, coreExposedColor, coreShieldedEmission, coreExposedEmission,
            phase2CoreEmissionMultiplier, coreLightDayIntensity, coreLightEclipseIntensity, coreLightRange
        );
        _rigConfig.SetStagger(
            floorY, upperFallOutwardOffset, upperFallGroundedY, upperDropDuration, upperTipDuration, upperReboundDuration,
            coreDropRadius, coreBounceAngleOffset, coreVisualRadius, bounce1Height, bounce2Height, bounce3Height,
            staggerHoldDuration, staggerRecoveryDuration
        );
    }

    private void HandleStaggerTrunkImpact(Vector3 impactPosition)
    {
        if (OnTrunkCollapseImpact != null) { OnTrunkCollapseImpact.Invoke(impactPosition); }
    }

    private void HandleStaggerCoreBounceImpact(int bounceIndex, float strength, Vector3 impactPosition)
    {
        if (OnCoreBounceImpact != null) { OnCoreBounceImpact.Invoke(bounceIndex, strength, impactPosition); }
    }
}
