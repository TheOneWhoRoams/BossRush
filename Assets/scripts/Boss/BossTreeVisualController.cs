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
    [SerializeField] private float phase2BarkRadiusBonus = 0.24f;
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
    private const float BarkClatterDuration = 0.22f;
    private const float BarkCoreClearance = 1.45f;
    private const float CoreCritFlashDuration = 0.24f;
    private const float SquashDecayDuration = 0.11f;
    private const float TwoPi = Mathf.PI * 2f;

    private static readonly float[] BarkDropRadii = new float[] { 2.25f, 3.65f, 2.75f, 3.90f, 2.15f, 3.40f, 2.95f };
    private static readonly float[] BarkAngleJitters = new float[] { -19f, 22f, -13f, 17f, -24f, 15f, -9f };
    private static readonly float[] BarkDropDelays = new float[] { 0.00f, 0.09f, 0.03f, 0.13f, 0.05f, 0.11f, 0.02f };
    private static readonly float[] BarkFallDurations = new float[] { 0.38f, 0.52f, 0.43f, 0.56f, 0.40f, 0.49f, 0.45f };
    private static readonly float[] BarkClatterHeights = new float[] { 0.28f, 0.16f, 0.34f, 0.20f, 0.25f, 0.14f, 0.30f };
    private static readonly float[] BarkRestPitches = new float[] { 88f, -86f, 75f, -82f, 85f, -89f, 72f };
    private static readonly float[] BarkRestRolls = new float[] { 14f, -22f, 31f, -15f, 27f, -11f, 19f };
    private static readonly float[] BarkRestYawOffsets = new float[] { 24f, -38f, 52f, -19f, 41f, -55f, 12f };
    private static readonly float[] BarkRestGroundOffsets = new float[] { 0.14f, 0.13f, 0.21f, 0.15f, 0.14f, 0.12f, 0.23f };
    private static readonly float[] BarkOrbitRadiusOffsets = new float[] { -0.10f, 0.14f, -0.05f, 0.18f, -0.12f, 0.08f, 0.02f };
    private static readonly float[] BarkOrbitPitchOffsets = new float[] { -8f, 12f, -14f, 9f, 16f, -11f, 6f };
    private static readonly float[] BarkOrbitYawOffsets = new float[] { 11f, -16f, 8f, -12f, 18f, -9f, 14f };
    private static readonly float[] BarkOrbitRollOffsets = new float[] { -15f, 19f, -9f, 22f, -18f, 13f, -21f };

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
    private Renderer[] _barkGlowRenderers;

    private Vector3[] _barkStartWorldPos;
    private Quaternion[] _barkStartWorldRot;
    private Vector3[] _barkTargetWorldPos;
    private Quaternion[] _barkTargetWorldRot;
    private Vector3[] _barkSettledWorldPos;
    private Quaternion[] _barkSettledWorldRot;
    private float[] _barkSlabDelays;
    private float[] _barkSlabFallDurations;
    private float[] _barkSlabClatterHeights;

    private float _elapsedIdleTime;
    private float _barkOrbitAngle;
    private float _currentBarkRadius;
    private float _currentBarkTilt;
    private float _exposureBlend;
    private float _phase2Blend;
    private float _phase2PulseTimer;
    private float _coreCritFlashTimer;
    private float _rootGrowthProgress;
    private float _maxRootGrowthTime = 4.5f;

    private Transform[] _rootGrowSegments;
    private Vector3[] _rootGrowBaseScales;
    private Vector3[] _rootGrowBasePositions;
    private bool[] _rootGrowIsFork;
    private Transform[] _enrageOffshoots;
    private Vector3[] _enrageOffshootBaseScales;
    private float[] _enrageOffshootDelays;
    private float[] _enrageOffshootGrowDurations;
    private float[] _enrageOffshootDistNorms;
    private float[] _enrageOffshootAttachFractions;
    private int[] _enrageOffshootParentIndices;
    private int[] _enrageOffshootGenerations;
    private int[] _enrageOffshootRootGroups;
    private readonly float[] _rootSpeedBiases = new float[16];
    private Renderer[] _rootVeinRenderers;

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
    private MaterialPropertyBlock _barkGlowPropertyBlock;
    private MaterialPropertyBlock _rootVeinPropertyBlock;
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
    public event Action OnStaggerRecovered;

    private void Awake()
    {
        ResolveFallbackReferences();
        CacheRestTransforms();
        InitializeMaterialBlocks();
        ApplyCoreColliderState();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _elapsedIdleTime = _elapsedIdleTime + dt;

        UpdatePhase2State(dt);
        UpdatePhase2RootGrowth(dt);

        if (_state == TreeVisualState.Idle)
        {
            UpdateIdleMotion(dt);
            UpdateIdleOrbitingBark(dt);
        }
        else if (_state == TreeVisualState.StaggerFalling)
        {
            UpdateStaggerFall(dt);
            UpdateStaggerBarkFall(_staggerElapsed);
        }
        else if (_state == TreeVisualState.StaggerGrounded)
        {
            UpdateStaggerGrounded(dt);
            KeepBarkGrounded();
        }
        else if (_state == TreeVisualState.StaggerRecovering)
        {
            UpdateStaggerRecovery(dt);
            UpdateStaggerBarkRecovery(dt);
        }

        UpdateCoreAndBarkGlow(dt);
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
        bool wasPhase2 = _isPhase2;
        _isPhase2 = phase2Active;

        if (_isPhase2 == true && wasPhase2 == false)
        {
            _phase2PulseTimer = phase2PulseDuration;
            if (_rootGrowthProgress <= 0.01f)
            {
                RandomizeCreepingRootTimings();
            }
        }
    }

    public void PlayCoreCritFeedback()
    {
        _coreCritFlashTimer = CoreCritFlashDuration;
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

        ComputeBarkScatterTargets();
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

        CaptureSettledBarkTransforms();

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

        if (rootsRoot == null)
        {
            rootsRoot = transform.Find("model/roots");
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

        int count = 0;
        if (orbitingBarkSlabs != null)
        {
            count = orbitingBarkSlabs.Length;
        }

        _barkSlabBaseDirs = new Vector3[count];
        _barkSlabBaseHeights = new float[count];
        _barkGlowRenderers = new Renderer[count];
        _barkStartWorldPos = new Vector3[count];
        _barkStartWorldRot = new Quaternion[count];
        _barkTargetWorldPos = new Vector3[count];
        _barkTargetWorldRot = new Quaternion[count];
        _barkSettledWorldPos = new Vector3[count];
        _barkSettledWorldRot = new Quaternion[count];
        _barkSlabDelays = new float[count];
        _barkSlabFallDurations = new float[count];
        _barkSlabClatterHeights = new float[count];

        for (int i = 0; i < count; i++)
        {
            float angle = (TwoPi / Mathf.Max(1, count)) * i;
            _barkSlabBaseDirs[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            float heightOffset = 0f;
            Transform slab = orbitingBarkSlabs[i];
            if (slab != null)
            {
                heightOffset = slab.localPosition.y;
                Transform glowChild = slab.Find("InnerArcaneGlow");
                if (glowChild != null)
                {
                    _barkGlowRenderers[i] = glowChild.GetComponent<Renderer>();
                }
            }

            _barkSlabBaseHeights[i] = heightOffset;
        }

        CacheRootGrowthTargets();
    }

    private void CacheRootGrowthTargets()
    {
        if (rootsRoot == null)
        {
            _rootGrowSegments = new Transform[0];
            _rootGrowBaseScales = new Vector3[0];
            _rootGrowBasePositions = new Vector3[0];
            _rootGrowIsFork = new bool[0];
            _enrageOffshoots = new Transform[0];
            _enrageOffshootBaseScales = new Vector3[0];
            _enrageOffshootDelays = new float[0];
            _enrageOffshootGrowDurations = new float[0];
            _enrageOffshootDistNorms = new float[0];
            _enrageOffshootAttachFractions = new float[0];
            _enrageOffshootParentIndices = new int[0];
            _enrageOffshootGenerations = new int[0];
            _enrageOffshootRootGroups = new int[0];
            _rootVeinRenderers = new Renderer[0];
            return;
        }

        Transform[] all = rootsRoot.GetComponentsInChildren<Transform>(true);
        int growCount = 0;
        int offshootCount = 0;
        int veinCount = 0;

        for (int i = 0; i < all.Length; i++)
        {
            string n = all[i].name;
            if (n.StartsWith("Seg_") == true || n.StartsWith("Knuckle_") == true || n.StartsWith("Fork_") == true)
            {
                growCount = growCount + 1;
            }
            else if (IsEnrageTendrilName(n) == true)
            {
                offshootCount = offshootCount + 1;
            }
            else if (n.StartsWith("RootVein_") == true)
            {
                veinCount = veinCount + 1;
            }
        }

        _rootGrowSegments = new Transform[growCount];
        _rootGrowBaseScales = new Vector3[growCount];
        _rootGrowBasePositions = new Vector3[growCount];
        _rootGrowIsFork = new bool[growCount];

        _enrageOffshoots = new Transform[offshootCount];
        _enrageOffshootBaseScales = new Vector3[offshootCount];
        _enrageOffshootDelays = new float[offshootCount];
        _enrageOffshootGrowDurations = new float[offshootCount];
        _enrageOffshootDistNorms = new float[offshootCount];
        _enrageOffshootAttachFractions = new float[offshootCount];
        _enrageOffshootParentIndices = new int[offshootCount];
        _enrageOffshootGenerations = new int[offshootCount];
        _enrageOffshootRootGroups = new int[offshootCount];

        _rootVeinRenderers = new Renderer[veinCount];

        Vector3 centerXZ = new Vector3(rootsRoot.position.x, 0f, rootsRoot.position.z);
        int gi = 0;
        int oi = 0;
        int vi = 0;

        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            string n = t.name;

            if (n.StartsWith("Seg_") == true || n.StartsWith("Knuckle_") == true || n.StartsWith("Fork_") == true)
            {
                _rootGrowSegments[gi] = t;
                _rootGrowBaseScales[gi] = t.localScale;
                _rootGrowBasePositions[gi] = t.localPosition;
                _rootGrowIsFork[gi] = n.StartsWith("Fork_");
                gi = gi + 1;
            }
            else if (IsEnrageTendrilName(n) == true)
            {
                _enrageOffshoots[oi] = t;
                _enrageOffshootBaseScales[oi] = t.localScale;

                Vector3 offXZ = new Vector3(t.position.x, 0f, t.position.z);
                _enrageOffshootDistNorms[oi] = Mathf.Clamp01(Vector3.Distance(centerXZ, offXZ) / 26f);
                _enrageOffshootParentIndices[oi] = -1;
                _enrageOffshootAttachFractions[oi] = 0f;
                _enrageOffshootRootGroups[oi] = ResolveRootGroupIndex(t.parent);

                if (n.StartsWith("EnrageGen2_") == true)
                {
                    _enrageOffshootGenerations[oi] = 2;
                    if (n.EndsWith("_1") == true)
                    {
                        _enrageOffshootAttachFractions[oi] = 0.92f;
                    }
                    else
                    {
                        _enrageOffshootAttachFractions[oi] = 0.52f;
                    }
                }
                else if (n.StartsWith("EnrageGen3_") == true)
                {
                    _enrageOffshootGenerations[oi] = 3;
                    _enrageOffshootAttachFractions[oi] = 0.80f;
                }
                else
                {
                    _enrageOffshootGenerations[oi] = 1;
                }

                t.localScale = Vector3.zero;
                t.gameObject.SetActive(false);
                oi = oi + 1;
            }
            else if (n.StartsWith("RootVein_") == true)
            {
                _rootVeinRenderers[vi] = t.GetComponent<Renderer>();
                vi = vi + 1;
            }
        }

        LinkCreepingTendrilParents();
        RandomizeCreepingRootTimings();
    }

    private int ResolveRootGroupIndex(Transform rootParent)
    {
        if (rootParent == null || rootsRoot == null)
        {
            return 0;
        }

        int idx = rootParent.GetSiblingIndex();
        if (idx < 0)
        {
            idx = 0;
        }

        return idx % _rootSpeedBiases.Length;
    }

    private void LinkCreepingTendrilParents()
    {
        if (_enrageOffshoots == null)
        {
            return;
        }

        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            int gen = _enrageOffshootGenerations[i];
            if (gen <= 1)
            {
                _enrageOffshootParentIndices[i] = -1;
                continue;
            }

            Transform current = _enrageOffshoots[i];
            if (current == null)
            {
                continue;
            }

            string targetParentName = BuildExpectedParentTendrilName(current.name, gen);
            if (string.IsNullOrEmpty(targetParentName) == true)
            {
                continue;
            }

            Transform sharedRoot = current.parent;
            for (int j = 0; j < _enrageOffshoots.Length; j++)
            {
                Transform candidate = _enrageOffshoots[j];
                if (candidate == null)
                {
                    continue;
                }

                if (candidate.parent == sharedRoot && candidate.name == targetParentName)
                {
                    _enrageOffshootParentIndices[i] = j;
                    break;
                }
            }
        }
    }

    private string BuildExpectedParentTendrilName(string childName, int generation)
    {
        if (generation == 2 && childName.StartsWith("EnrageGen2_") == true)
        {
            string suffix = childName.Substring("EnrageGen2_".Length);
            int underscore = suffix.IndexOf('_');
            if (underscore > 0)
            {
                string segPart = suffix.Substring(0, underscore);
                return "EnrageGen1_" + segPart;
            }
        }
        else if (generation == 3 && childName.StartsWith("EnrageGen3_") == true)
        {
            string suffix = childName.Substring("EnrageGen3_".Length);
            return "EnrageGen2_" + suffix;
        }

        return "";
    }

    private void RandomizeCreepingRootTimings()
    {
        if (_enrageOffshoots == null || _enrageOffshoots.Length == 0)
        {
            _maxRootGrowthTime = 1.5f;
            return;
        }

        float safeMinBias = Mathf.Max(0.35f, minRootSpeedBias);
        float safeMaxBias = Mathf.Max(safeMinBias, maxRootSpeedBias);
        for (int r = 0; r < _rootSpeedBiases.Length; r++)
        {
            _rootSpeedBiases[r] = UnityEngine.Random.Range(safeMinBias, safeMaxBias);
        }

        float safeMinDur = Mathf.Max(0.25f, minTendrilGrowDuration);
        float safeMaxDur = Mathf.Max(safeMinDur, maxTendrilGrowDuration);
        float safeJitter = Mathf.Max(0f, maxTendrilStartJitter);
        float spread = Mathf.Max(0.4f, phase2CascadeSpreadDuration);

        // Pass 1: Gen 1 tendrils (clamped random duration + per-root bias + organic start jitter)
        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            if (_enrageOffshootGenerations[i] != 1)
            {
                continue;
            }

            float bias = _rootSpeedBiases[_enrageOffshootRootGroups[i]];
            float rawDur = UnityEngine.Random.Range(safeMinDur, safeMaxDur) * bias;
            float clampedDur = Mathf.Clamp(rawDur, safeMinDur, safeMaxDur * 1.25f);

            float jitter = UnityEngine.Random.Range(0f, safeJitter);
            _enrageOffshootDelays[i] = (_enrageOffshootDistNorms[i] * spread * bias) + jitter;
            _enrageOffshootGrowDurations[i] = clampedDur;
        }

        // Pass 2: Gen 2 tendrils start right as their parent Gen 1 reaches the branch point
        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            if (_enrageOffshootGenerations[i] != 2)
            {
                continue;
            }

            float bias = _rootSpeedBiases[_enrageOffshootRootGroups[i]];
            float rawDur = UnityEngine.Random.Range(safeMinDur * 0.90f, safeMaxDur * 0.95f) * bias;
            float clampedDur = Mathf.Clamp(rawDur, safeMinDur * 0.85f, safeMaxDur * 1.20f);
            _enrageOffshootGrowDurations[i] = clampedDur;

            int parentIdx = _enrageOffshootParentIndices[i];
            if (parentIdx >= 0)
            {
                _enrageOffshootDelays[i] = _enrageOffshootDelays[parentIdx]
                    + (_enrageOffshootGrowDurations[parentIdx] * _enrageOffshootAttachFractions[i]);
            }
            else
            {
                _enrageOffshootDelays[i] = (_enrageOffshootDistNorms[i] * spread) + phase2Gen2WaveOffset;
            }
        }

        // Pass 3: Gen 3 runners start right as their parent Gen 2 reaches its outer branch point
        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            if (_enrageOffshootGenerations[i] != 3)
            {
                continue;
            }

            float bias = _rootSpeedBiases[_enrageOffshootRootGroups[i]];
            float rawDur = UnityEngine.Random.Range(safeMinDur * 0.85f, safeMaxDur * 0.90f) * bias;
            float clampedDur = Mathf.Clamp(rawDur, safeMinDur * 0.80f, safeMaxDur * 1.15f);
            _enrageOffshootGrowDurations[i] = clampedDur;

            int parentIdx = _enrageOffshootParentIndices[i];
            if (parentIdx >= 0)
            {
                _enrageOffshootDelays[i] = _enrageOffshootDelays[parentIdx]
                    + (_enrageOffshootGrowDurations[parentIdx] * _enrageOffshootAttachFractions[i]);
            }
            else
            {
                _enrageOffshootDelays[i] = (_enrageOffshootDistNorms[i] * spread) + phase2Gen3WaveOffset;
            }
        }

        float maxEnd = 1.5f;
        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            float endTime = _enrageOffshootDelays[i] + _enrageOffshootGrowDurations[i];
            if (endTime > maxEnd)
            {
                maxEnd = endTime;
            }
        }

        _maxRootGrowthTime = maxEnd;
    }

    private void InitializeMaterialBlocks()
    {
        _corePropertyBlock = new MaterialPropertyBlock();
        _barkGlowPropertyBlock = new MaterialPropertyBlock();
        _rootVeinPropertyBlock = new MaterialPropertyBlock();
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

    private bool IsEnrageTendrilName(string objectName)
    {
        if (objectName.StartsWith("EnrageGen1_") == true)
        {
            return true;
        }

        if (objectName.StartsWith("EnrageGen2_") == true)
        {
            return true;
        }

        if (objectName.StartsWith("EnrageGen3_") == true)
        {
            return true;
        }

        if (objectName.StartsWith("EnrageOffshoot_") == true)
        {
            return true;
        }

        return false;
    }

    private void UpdatePhase2RootGrowth(float dt)
    {
        float maxCascadeTime = _maxRootGrowthTime;
        if (maxCascadeTime < 0.5f)
        {
            maxCascadeTime = 0.5f;
        }

        if (_isPhase2 == true)
        {
            _rootGrowthProgress = _rootGrowthProgress + dt;
            if (_rootGrowthProgress > maxCascadeTime)
            {
                _rootGrowthProgress = maxCascadeTime;
            }
        }
        else
        {
            _rootGrowthProgress = _rootGrowthProgress - (dt * 2.8f);
            if (_rootGrowthProgress < 0f)
            {
                _rootGrowthProgress = 0f;
            }
        }

        float mainGrowDuration = Mathf.Max(0.4f, phase2CascadeSpreadDuration);
        float globalGrow = Mathf.Clamp01(_rootGrowthProgress / mainGrowDuration);
        float smoothGrow = globalGrow * globalGrow * (3f - (2f * globalGrow));
        float pulseArc = GetPhase2PulseArc();

        if (_rootGrowSegments != null)
        {
            float widthMult = Mathf.Lerp(1f, phase2RootWidthMultiplier, smoothGrow) + (pulseArc * 0.06f);
            float heightMult = Mathf.Lerp(1f, phase2RootHeightMultiplier, smoothGrow) + (pulseArc * 0.08f);
            float forkLenMult = Mathf.Lerp(1f, phase2ForkLengthMultiplier, smoothGrow);

            for (int i = 0; i < _rootGrowSegments.Length; i++)
            {
                Transform seg = _rootGrowSegments[i];
                if (seg == null)
                {
                    continue;
                }

                Vector3 baseScale = _rootGrowBaseScales[i];
                Vector3 basePos = _rootGrowBasePositions[i];

                float zMult = 1f;
                if (_rootGrowIsFork[i] == true)
                {
                    zMult = forkLenMult;
                }

                seg.localScale = new Vector3(
                    baseScale.x * widthMult,
                    baseScale.y * heightMult,
                    baseScale.z * zMult
                );

                float extraHeight = baseScale.y * (heightMult - 1f) * 0.40f;
                seg.localPosition = new Vector3(basePos.x, basePos.y + extraHeight, basePos.z);
            }
        }

        if (_enrageOffshoots != null && _enrageOffshootGrowDurations != null && _enrageOffshootDelays != null && _enrageOffshootBaseScales != null)
        {
            for (int i = 0; i < _enrageOffshoots.Length; i++)
            {
                Transform offshoot = _enrageOffshoots[i];
                if (offshoot == null)
                {
                    continue;
                }

                float growDur = _enrageOffshootGrowDurations[i];
                if (growDur < 0.1f)
                {
                    growDur = 0.85f;
                }

                float localT = (_rootGrowthProgress - _enrageOffshootDelays[i]) / growDur;
                if (localT <= 0.001f)
                {
                    if (offshoot.gameObject.activeSelf == true)
                    {
                        offshoot.localScale = Vector3.zero;
                        offshoot.gameObject.SetActive(false);
                    }
                    continue;
                }

                if (offshoot.gameObject.activeSelf == false)
                {
                    offshoot.gameObject.SetActive(true);
                }

                float u = Mathf.Clamp01(localT);
                float lengthEase = u * u * (3f - (2f * u));
                float thicknessEase = Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01(u * 2.0f));

                Vector3 baseScl = _enrageOffshootBaseScales[i];
                offshoot.localScale = new Vector3(
                    baseScl.x * thicknessEase,
                    baseScl.y * thicknessEase,
                    baseScl.z * lengthEase
                );
            }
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

    private void ComputeBarkScatterTargets()
    {
        if (orbitingBarkSlabs == null)
        {
            return;
        }

        Vector3 centerXZ = new Vector3(_coreRestWorldPos.x, 0f, _coreRestWorldPos.z);
        Vector3 coreLandingXZ = centerXZ + (_bounceDirXZ * coreDropRadius);

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            _barkStartWorldPos[i] = slab.position;
            _barkStartWorldRot[i] = slab.rotation;

            int idx = i % BarkDropRadii.Length;
            float targetRadius = BarkDropRadii[idx];
            float angleJitter = BarkAngleJitters[idx];

            Vector3 currentOutward = new Vector3(slab.position.x - centerXZ.x, 0f, slab.position.z - centerXZ.z);
            if (currentOutward.sqrMagnitude < 0.001f)
            {
                currentOutward = _barkSlabBaseDirs[i];
            }
            currentOutward.Normalize();

            Vector3 scatterDir = (Quaternion.AngleAxis(angleJitter, Vector3.up) * currentOutward).normalized;
            Vector3 candidateXZ = centerXZ + (scatterDir * targetRadius);

            // Keep scattered bark clear of the Core's exact landing spot
            float distToCore = Vector3.Distance(candidateXZ, coreLandingXZ);
            if (distToCore < BarkCoreClearance)
            {
                scatterDir = (Quaternion.AngleAxis(42f, Vector3.up) * scatterDir).normalized;
                candidateXZ = centerXZ + (scatterDir * targetRadius);
            }

            _barkTargetWorldPos[i] = new Vector3(
                candidateXZ.x,
                floorY + BarkRestGroundOffsets[idx],
                candidateXZ.z
            );

            Quaternion facing = Quaternion.LookRotation(scatterDir, Vector3.up);
            Quaternion yawJitter = Quaternion.Euler(0f, BarkRestYawOffsets[idx], 0f);
            Quaternion restTilt = Quaternion.Euler(BarkRestPitches[idx], 0f, BarkRestRolls[idx]);
            _barkTargetWorldRot[i] = facing * yawJitter * restTilt;

            _barkSlabDelays[i] = BarkDropDelays[idx];
            _barkSlabFallDurations[i] = BarkFallDurations[idx];
            _barkSlabClatterHeights[i] = BarkClatterHeights[idx];
        }
    }

    private void CaptureSettledBarkTransforms()
    {
        if (orbitingBarkSlabs == null)
        {
            return;
        }

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab != null)
            {
                _barkSettledWorldPos[i] = slab.position;
                _barkSettledWorldRot[i] = slab.rotation;
            }
        }
    }

    private void UpdateIdleMotion(float dt)
    {
        float pulseArc = GetPhase2PulseArc();
        float freqMult = Mathf.Lerp(1f, 1.85f, _phase2Blend);
        float swayMult = Mathf.Lerp(1f, 2.2f, _phase2Blend);

        if (upperTrunkPivot != null)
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
            corePivot.position = _coreRestWorldPos + new Vector3(0f, coreHoverY, 0f);
            corePivot.Rotate(Vector3.up * (coreSpinSpeed * spinMult * dt), Space.World);

            float scalePulse = 1f + (pulseArc * 0.22f);
            corePivot.localScale = _coreRestScale * scalePulse;
        }
    }

    private void UpdateIdleOrbitingBark(float dt)
    {
        if (orbitingBarkRing == null || orbitingBarkSlabs == null)
        {
            return;
        }

        float p2Speed = Mathf.Max(barkOrbitSpeedPhase2, phase2MinOrbitSpeed);
        float targetOrbitSpeed = Mathf.Lerp(barkOrbitSpeedPhase1, p2Speed, _phase2Blend);
        float pulseArc = GetPhase2PulseArc();

        float targetRadius = barkShieldedRadius + (_phase2Blend * phase2BarkRadiusBonus);
        float targetTilt = Mathf.Lerp(-14f, 6f, _phase2Blend);

        if (_isCoreExposed == true)
        {
            targetRadius = barkExposedRadius + (_phase2Blend * 0.2f);
            targetTilt = 52f;
            targetOrbitSpeed = targetOrbitSpeed * 0.72f;
        }

        targetRadius = targetRadius + (pulseArc * phase2BarkBurstRadius);
        targetTilt = targetTilt + (pulseArc * 38f);

        float blend = Mathf.Clamp01(barkTransitionSpeed * dt);
        _currentBarkRadius = Mathf.Lerp(_currentBarkRadius, targetRadius, blend);
        _currentBarkTilt = Mathf.Lerp(_currentBarkTilt, targetTilt, blend);
        orbitingBarkRing.position = Vector3.Lerp(orbitingBarkRing.position, _barkRingRestWorldPos, blend);

        _barkOrbitAngle = _barkOrbitAngle + (targetOrbitSpeed * dt);
        if (_barkOrbitAngle > 360f)
        {
            _barkOrbitAngle = _barkOrbitAngle - 360f;
        }

        orbitingBarkRing.rotation = Quaternion.Euler(0f, _barkOrbitAngle, 0f);

        float waveFreq = Mathf.Lerp(2.2f, 6.8f, _phase2Blend);
        float waveAmp = Mathf.Lerp(0.08f, phase2BarkWaveAmplitude, _phase2Blend);

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            int idx = i % BarkOrbitRadiusOffsets.Length;
            Vector3 dir = _barkSlabBaseDirs[i];
            float phaseOffset = i * 1.15f;
            float wave = Mathf.Sin((_elapsedIdleTime * waveFreq) + phaseOffset) * waveAmp;
            float tiltJitter = Mathf.Cos((_elapsedIdleTime * waveFreq * 0.8f) + phaseOffset) * (13f * _phase2Blend);
            float radialJitter = Mathf.Sin((_elapsedIdleTime * waveFreq * 1.3f) + phaseOffset) * (0.14f * _phase2Blend);
            float baseH = _barkSlabBaseHeights[i];

            float slabRadius = _currentBarkRadius + BarkOrbitRadiusOffsets[idx] + radialJitter;
            slab.localPosition = new Vector3(
                dir.x * slabRadius,
                baseH + wave,
                dir.z * slabRadius
            );

            Quaternion outwardFacing = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion organicAttitude = Quaternion.Euler(
                _currentBarkTilt + BarkOrbitPitchOffsets[idx] + tiltJitter,
                BarkOrbitYawOffsets[idx],
                BarkOrbitRollOffsets[idx]
            );
            slab.localRotation = outwardFacing * organicAttitude;
        }
    }

    private void UpdateStaggerBarkFall(float elapsed)
    {
        if (orbitingBarkSlabs == null)
        {
            return;
        }

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            float delay = _barkSlabDelays[i];
            float fallDur = _barkSlabFallDurations[i];
            float clatterHeight = _barkSlabClatterHeights[i];
            float localElapsed = elapsed - delay;

            Vector3 startPos = _barkStartWorldPos[i];
            Vector3 targetPos = _barkTargetWorldPos[i];
            Quaternion startRot = _barkStartWorldRot[i];
            Quaternion targetRot = _barkTargetWorldRot[i];

            if (localElapsed <= 0f)
            {
                slab.position = startPos;
                slab.rotation = startRot;
            }
            else if (localElapsed < fallDur)
            {
                float u = Mathf.Clamp01(localElapsed / Mathf.Max(0.01f, fallDur));
                float horizU = u * 0.80f;
                float posX = Mathf.Lerp(startPos.x, targetPos.x, horizU);
                float posZ = Mathf.Lerp(startPos.z, targetPos.z, horizU);
                float posY = Mathf.Lerp(startPos.y, targetPos.y, u * u);

                slab.position = new Vector3(posX, posY, posZ);
                slab.rotation = Quaternion.Slerp(startRot, targetRot, u * 0.85f);
            }
            else if (localElapsed < fallDur + BarkClatterDuration)
            {
                float u = Mathf.Clamp01((localElapsed - fallDur) / BarkClatterDuration);
                float horizU = Mathf.Lerp(0.80f, 1.0f, u);
                float posX = Mathf.Lerp(startPos.x, targetPos.x, horizU);
                float posZ = Mathf.Lerp(startPos.z, targetPos.z, horizU);
                float posY = targetPos.y + (4f * clatterHeight * u * (1f - u));

                slab.position = new Vector3(posX, posY, posZ);
                slab.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Lerp(0.85f, 1.0f, u));
            }
            else
            {
                slab.position = targetPos;
                slab.rotation = targetRot;
            }
        }
    }

    private void KeepBarkGrounded()
    {
        if (orbitingBarkSlabs == null)
        {
            return;
        }

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab != null)
            {
                slab.position = _barkTargetWorldPos[i];
                slab.rotation = _barkTargetWorldRot[i];
            }
        }
    }

    private void UpdateStaggerBarkRecovery(float dt)
    {
        if (orbitingBarkRing == null || orbitingBarkSlabs == null)
        {
            return;
        }

        float p2Speed = Mathf.Max(barkOrbitSpeedPhase2, phase2MinOrbitSpeed);
        float orbitSpeed = Mathf.Lerp(barkOrbitSpeedPhase1, p2Speed, _phase2Blend);
        _barkOrbitAngle = _barkOrbitAngle + (orbitSpeed * dt);
        if (_barkOrbitAngle > 360f)
        {
            _barkOrbitAngle = _barkOrbitAngle - 360f;
        }

        orbitingBarkRing.position = _barkRingRestWorldPos;
        orbitingBarkRing.rotation = Quaternion.Euler(0f, _barkOrbitAngle, 0f);

        float duration = Mathf.Max(0.15f, staggerRecoveryDuration);
        float targetRadius = barkShieldedRadius + (_phase2Blend * phase2BarkRadiusBonus);
        float targetTilt = Mathf.Lerp(-14f, 6f, _phase2Blend);

        for (int i = 0; i < orbitingBarkSlabs.Length; i++)
        {
            Transform slab = orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            float slabDelay = _barkSlabDelays[i] * 0.85f;
            float effectiveDur = Mathf.Max(0.15f, duration - slabDelay);
            float u = Mathf.Clamp01((_recoveryElapsed - slabDelay) / effectiveDur);
            float smooth = u * u * (3f - (2f * u));

            int idx = i % BarkOrbitRadiusOffsets.Length;
            Vector3 dir = _barkSlabBaseDirs[i];
            float slabRadius = targetRadius + BarkOrbitRadiusOffsets[idx];
            Vector3 orbitLocalPos = new Vector3(dir.x * slabRadius, _barkSlabBaseHeights[i], dir.z * slabRadius);
            Vector3 orbitWorldPos = orbitingBarkRing.TransformPoint(orbitLocalPos);
            Quaternion organicAttitude = Quaternion.Euler(
                targetTilt + BarkOrbitPitchOffsets[idx],
                BarkOrbitYawOffsets[idx],
                BarkOrbitRollOffsets[idx]
            );
            Quaternion orbitWorldRot = orbitingBarkRing.rotation * Quaternion.LookRotation(dir, Vector3.up) * organicAttitude;

            Vector3 pos = Vector3.Lerp(_barkSettledWorldPos[i], orbitWorldPos, smooth);
            pos.y = pos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.55f);

            slab.position = pos;
            slab.rotation = Quaternion.Slerp(_barkSettledWorldRot[i], orbitWorldRot, smooth);
        }

        _currentBarkRadius = targetRadius;
        _currentBarkTilt = targetTilt;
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

            if (OnStaggerRecovered != null)
            {
                OnStaggerRecovered.Invoke();
            }
        }
    }

    private void UpdateCoreAndBarkGlow(float dt)
    {
        float targetExposure = 0f;
        if (_isCoreExposed == true)
        {
            targetExposure = 1f;
        }

        _exposureBlend = Mathf.MoveTowards(_exposureBlend, targetExposure, dt * 5f);

        float pulseArc = GetPhase2PulseArc();
        float pulseFreq = Mathf.Lerp(2.0f, 7.5f, _exposureBlend) + (_phase2Blend * 5.0f);
        float pulse = 0.5f + (0.5f * Mathf.Sin(_elapsedIdleTime * pulseFreq));

        float critFlashFactor = 0f;
        if (_coreCritFlashTimer > 0f)
        {
            _coreCritFlashTimer = _coreCritFlashTimer - dt;
            if (_coreCritFlashTimer < 0f)
            {
                _coreCritFlashTimer = 0f;
            }
            critFlashFactor = Mathf.Clamp01(_coreCritFlashTimer / CoreCritFlashDuration);
        }

        if (critFlashFactor > 0f && corePivot != null && _squashTimer <= 0f)
        {
            float popScale = 1f + (critFlashFactor * 0.32f);
            corePivot.localScale = _coreRestScale * popScale;
        }

        if (coreEnergyRenderers != null && _corePropertyBlock != null)
        {
            Color baseCoreColor = Color.Lerp(coreShieldedColor, coreExposedColor, _exposureBlend);
            float p2Shift = _phase2Blend * (0.45f + (0.40f * pulse));
            Color finalCoreColor = Color.Lerp(baseCoreColor, phase2CoreAccentColor, p2Shift);
            if (critFlashFactor > 0f)
            {
                finalCoreColor = Color.Lerp(finalCoreColor, new Color(1.0f, 0.96f, 0.65f, 1f), critFlashFactor);
            }

            float baseEmission = Mathf.Lerp(coreShieldedEmission, coreExposedEmission, _exposureBlend);
            float p2EmissionBoost = (_phase2Blend * 1.6f) + (pulseArc * 2.5f) + (critFlashFactor * 6.0f);
            float finalEmission = (baseEmission + p2EmissionBoost) * Mathf.Lerp(0.85f, 1.30f, pulse);

            _corePropertyBlock.Clear();
            _corePropertyBlock.SetColor(_baseColorPropId, finalCoreColor);
            _corePropertyBlock.SetColor(_legacyColorPropId, finalCoreColor);
            _corePropertyBlock.SetColor(_emissionColorPropId, finalCoreColor * finalEmission);

            for (int i = 0; i < coreEnergyRenderers.Length; i++)
            {
                Renderer r = coreEnergyRenderers[i];
                if (r != null)
                {
                    r.SetPropertyBlock(_corePropertyBlock);
                }
            }
        }

        if (_barkGlowRenderers != null && _barkGlowPropertyBlock != null)
        {
            Color barkGlowColor = Color.Lerp(phase1BarkGlowColor, phase2BarkGlowColor, _phase2Blend);
            float barkEmission = Mathf.Lerp(1.6f, 3.6f, _phase2Blend) + (pulseArc * 2.4f);
            barkEmission = barkEmission * Mathf.Lerp(0.82f, 1.25f, pulse);

            _barkGlowPropertyBlock.Clear();
            _barkGlowPropertyBlock.SetColor(_baseColorPropId, barkGlowColor);
            _barkGlowPropertyBlock.SetColor(_legacyColorPropId, barkGlowColor);
            _barkGlowPropertyBlock.SetColor(_emissionColorPropId, barkGlowColor * barkEmission);

            for (int i = 0; i < _barkGlowRenderers.Length; i++)
            {
                Renderer r = _barkGlowRenderers[i];
                if (r != null)
                {
                    r.SetPropertyBlock(_barkGlowPropertyBlock);
                }
            }
        }

        if (_rootVeinRenderers != null && _rootVeinPropertyBlock != null)
        {
            Color veinColor = Color.Lerp(phase1RootVeinColor, phase2RootVeinColor, _phase2Blend);
            float veinEmission = Mathf.Lerp(1.1f, 3.8f, _phase2Blend) + (pulseArc * 2.5f);
            veinEmission = veinEmission * Mathf.Lerp(0.85f, 1.30f, pulse);

            _rootVeinPropertyBlock.Clear();
            _rootVeinPropertyBlock.SetColor(_baseColorPropId, veinColor);
            _rootVeinPropertyBlock.SetColor(_legacyColorPropId, veinColor);
            _rootVeinPropertyBlock.SetColor(_emissionColorPropId, veinColor * veinEmission);

            for (int i = 0; i < _rootVeinRenderers.Length; i++)
            {
                Renderer r = _rootVeinRenderers[i];
                if (r != null)
                {
                    r.SetPropertyBlock(_rootVeinPropertyBlock);
                }
            }
        }
    }

    private void OnGUI()
    {
        if (showPreviewControls == false)
        {
            return;
        }

        float panelWidth = 230f;
        float panelHeight = 166f;
        Rect panelRect = new Rect(Screen.width - panelWidth - 15f, 15f, panelWidth, panelHeight);

        GUILayout.BeginArea(panelRect, GUI.skin.box);
        GUILayout.Label("Tree Visual Preview (Hold Alt)");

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

        string p2Label = "Phase 2 Enrage: OFF";
        if (_isPhase2 == true)
        {
            p2Label = "Phase 2 Enrage: ON";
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
