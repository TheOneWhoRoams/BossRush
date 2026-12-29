using UnityEngine;

public class BossTreeRootGrowthRig
{
    private Transform _rootsRoot;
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
    private bool[] _enrageOffshootSettled;
    private readonly float[] _rootSpeedBiases = new float[16];
    private Renderer[] _rootVeinRenderers;

    private bool _hasAppliedMainSegments;
    private float _lastSmoothGrow = -1f;
    private float _lastPulseArc = -1f;
    private float _lastWidthMult = -1f;
    private float _lastHeightMult = -1f;
    private float _lastForkLenMult = -1f;

    private bool _hasAppliedTendrils;
    private float _lastTendrilProgress = -1f;

    public float RootGrowthProgress
    {
        get { return _rootGrowthProgress; }
    }

    public Renderer[] RootVeinRenderers
    {
        get { return _rootVeinRenderers; }
    }

    public void Initialize(
        Transform rootsRoot,
        float cascadeSpreadDuration,
        float gen2WaveOffset,
        float gen3WaveOffset,
        float minTendrilGrowDuration,
        float maxTendrilGrowDuration,
        float maxTendrilStartJitter,
        float minRootSpeedBias,
        float maxRootSpeedBias)
    {
        _rootsRoot = rootsRoot;
        _rootGrowthProgress = 0f;
        _hasAppliedMainSegments = false;
        _hasAppliedTendrils = false;

        if (_rootsRoot == null)
        {
            InitializeEmptyArrays();
            return;
        }

        Transform[] all = _rootsRoot.GetComponentsInChildren<Transform>(true);
        int growCount;
        int offshootCount;
        int veinCount;
        BossTreeRootGrowthSetup.CountHierarchyTargets(all, out growCount, out offshootCount, out veinCount);

        AllocateArrays(growCount, offshootCount, veinCount);
        BossTreeRootGrowthSetup.PopulateTargets(
            _rootsRoot,
            all,
            _rootSpeedBiases.Length,
            _rootGrowSegments,
            _rootGrowBaseScales,
            _rootGrowBasePositions,
            _rootGrowIsFork,
            _enrageOffshoots,
            _enrageOffshootBaseScales,
            _enrageOffshootDistNorms,
            _enrageOffshootAttachFractions,
            _enrageOffshootParentIndices,
            _enrageOffshootGenerations,
            _enrageOffshootRootGroups,
            _rootVeinRenderers
        );

        BossTreeRootGrowthSetup.LinkCreepingTendrilParents(
            _enrageOffshoots,
            _enrageOffshootGenerations,
            _enrageOffshootParentIndices
        );

        RandomizeCreepingRootTimings(
            cascadeSpreadDuration,
            gen2WaveOffset,
            gen3WaveOffset,
            minTendrilGrowDuration,
            maxTendrilGrowDuration,
            maxTendrilStartJitter,
            minRootSpeedBias,
            maxRootSpeedBias
        );
    }

    public void RandomizeCreepingRootTimings(
        float cascadeSpreadDuration,
        float gen2WaveOffset,
        float gen3WaveOffset,
        float minTendrilGrowDuration,
        float maxTendrilGrowDuration,
        float maxTendrilStartJitter,
        float minRootSpeedBias,
        float maxRootSpeedBias)
    {
        _maxRootGrowthTime = BossTreeRootTimingBuilder.ComputeRandomizedTimings(
            _enrageOffshoots,
            _enrageOffshootGenerations,
            _enrageOffshootRootGroups,
            _enrageOffshootParentIndices,
            _enrageOffshootDistNorms,
            _enrageOffshootAttachFractions,
            _enrageOffshootDelays,
            _enrageOffshootGrowDurations,
            _rootSpeedBiases,
            cascadeSpreadDuration,
            gen2WaveOffset,
            gen3WaveOffset,
            minTendrilGrowDuration,
            maxTendrilGrowDuration,
            maxTendrilStartJitter,
            minRootSpeedBias,
            maxRootSpeedBias
        );

        ResetTendrilSettledFlags();
        _hasAppliedTendrils = false;
    }

    public void UpdateGrowth(
        float dt,
        bool isPhase2,
        float pulseArc,
        float cascadeSpreadDuration,
        float rootWidthMultiplier,
        float rootHeightMultiplier,
        float forkLengthMultiplier)
    {
        float maxCascadeTime = _maxRootGrowthTime;
        if (maxCascadeTime < 0.5f)
        {
            maxCascadeTime = 0.5f;
        }

        float previousProgress = _rootGrowthProgress;
        if (isPhase2 == true)
        {
            if (_rootGrowthProgress < maxCascadeTime)
            {
                _rootGrowthProgress = _rootGrowthProgress + dt;
                if (_rootGrowthProgress > maxCascadeTime)
                {
                    _rootGrowthProgress = maxCascadeTime;
                }
            }
        }
        else
        {
            if (_rootGrowthProgress > 0f)
            {
                _rootGrowthProgress = _rootGrowthProgress - (dt * 2.8f);
                if (_rootGrowthProgress < 0f)
                {
                    _rootGrowthProgress = 0f;
                }
            }
        }

        if (_rootGrowthProgress < previousProgress)
        {
            ResetTendrilSettledFlags();
        }

        float mainGrowDuration = Mathf.Max(0.4f, cascadeSpreadDuration);
        float globalGrow = Mathf.Clamp01(_rootGrowthProgress / mainGrowDuration);
        float smoothGrow = globalGrow * globalGrow * (3f - (2f * globalGrow));

        float eps = BossVfxMaterialUtility.ChangeEpsilon;
        bool mainChanged = _hasAppliedMainSegments == false
            || BossVfxMaterialUtility.FloatsAreClose(smoothGrow, _lastSmoothGrow, eps) == false
            || BossVfxMaterialUtility.FloatsAreClose(pulseArc, _lastPulseArc, eps) == false
            || BossVfxMaterialUtility.FloatsAreClose(rootWidthMultiplier, _lastWidthMult, eps) == false
            || BossVfxMaterialUtility.FloatsAreClose(rootHeightMultiplier, _lastHeightMult, eps) == false
            || BossVfxMaterialUtility.FloatsAreClose(forkLengthMultiplier, _lastForkLenMult, eps) == false;

        if (mainChanged == true)
        {
            UpdateMainRootSegments(smoothGrow, pulseArc, rootWidthMultiplier, rootHeightMultiplier, forkLengthMultiplier);
            _hasAppliedMainSegments = true;
            _lastSmoothGrow = smoothGrow;
            _lastPulseArc = pulseArc;
            _lastWidthMult = rootWidthMultiplier;
            _lastHeightMult = rootHeightMultiplier;
            _lastForkLenMult = forkLengthMultiplier;
        }

        bool tendrilsChanged = _hasAppliedTendrils == false
            || BossVfxMaterialUtility.FloatsAreClose(_rootGrowthProgress, _lastTendrilProgress, eps) == false;

        if (tendrilsChanged == true)
        {
            UpdateEnrageTendrils();
            _hasAppliedTendrils = true;
            _lastTendrilProgress = _rootGrowthProgress;
        }
    }

    private void InitializeEmptyArrays()
    {
        AllocateArrays(0, 0, 0);
    }

    private void AllocateArrays(int growCount, int offshootCount, int veinCount)
    {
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
        _enrageOffshootSettled = new bool[offshootCount];

        _rootVeinRenderers = new Renderer[veinCount];
    }

    private void ResetTendrilSettledFlags()
    {
        if (_enrageOffshootSettled == null)
        {
            return;
        }

        for (int i = 0; i < _enrageOffshootSettled.Length; i++)
        {
            _enrageOffshootSettled[i] = false;
        }
    }

    private void UpdateMainRootSegments(
        float smoothGrow,
        float pulseArc,
        float rootWidthMultiplier,
        float rootHeightMultiplier,
        float forkLengthMultiplier)
    {
        if (_rootGrowSegments == null)
        {
            return;
        }

        float widthMult = Mathf.Lerp(1f, rootWidthMultiplier, smoothGrow) + (pulseArc * 0.06f);
        float heightMult = Mathf.Lerp(1f, rootHeightMultiplier, smoothGrow) + (pulseArc * 0.08f);
        float forkLenMult = Mathf.Lerp(1f, forkLengthMultiplier, smoothGrow);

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

    private void UpdateEnrageTendrils()
    {
        if (_enrageOffshoots == null || _enrageOffshootGrowDurations == null || _enrageOffshootDelays == null || _enrageOffshootBaseScales == null)
        {
            return;
        }

        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            if (_enrageOffshootSettled[i] == true)
            {
                continue;
            }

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

            if (u >= 1f)
            {
                _enrageOffshootSettled[i] = true;
            }
        }
    }
}
