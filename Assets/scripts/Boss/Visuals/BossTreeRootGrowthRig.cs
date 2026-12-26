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
    private readonly float[] _rootSpeedBiases = new float[16];
    private Renderer[] _rootVeinRenderers;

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

        if (_rootsRoot == null)
        {
            InitializeEmptyArrays();
            return;
        }

        Transform[] all = _rootsRoot.GetComponentsInChildren<Transform>(true);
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

        AllocateArrays(growCount, offshootCount, veinCount);
        PopulateTargets(all);
        LinkCreepingTendrilParents();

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
        float spread = Mathf.Max(0.4f, cascadeSpreadDuration);

        AssignGen1Timings(safeMinDur, safeMaxDur, safeJitter, spread);
        AssignChildGenTimings(2, safeMinDur, safeMaxDur, spread, gen2WaveOffset, 0.90f, 0.95f, 0.85f, 1.20f);
        AssignChildGenTimings(3, safeMinDur, safeMaxDur, spread, gen3WaveOffset, 0.85f, 0.90f, 0.80f, 1.15f);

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

        if (isPhase2 == true)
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

        float mainGrowDuration = Mathf.Max(0.4f, cascadeSpreadDuration);
        float globalGrow = Mathf.Clamp01(_rootGrowthProgress / mainGrowDuration);
        float smoothGrow = globalGrow * globalGrow * (3f - (2f * globalGrow));

        UpdateMainRootSegments(smoothGrow, pulseArc, rootWidthMultiplier, rootHeightMultiplier, forkLengthMultiplier);
        UpdateEnrageTendrils();
    }

    private void InitializeEmptyArrays()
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

        _rootVeinRenderers = new Renderer[veinCount];
    }

    private void PopulateTargets(Transform[] all)
    {
        Vector3 centerXZ = new Vector3(_rootsRoot.position.x, 0f, _rootsRoot.position.z);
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
    }

    private void AssignGen1Timings(float safeMinDur, float safeMaxDur, float safeJitter, float spread)
    {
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
    }

    private void AssignChildGenTimings(
        int generation,
        float safeMinDur,
        float safeMaxDur,
        float spread,
        float fallbackWaveOffset,
        float rangeMinScale,
        float rangeMaxScale,
        float clampMinScale,
        float clampMaxScale)
    {
        for (int i = 0; i < _enrageOffshoots.Length; i++)
        {
            if (_enrageOffshootGenerations[i] != generation)
            {
                continue;
            }

            float bias = _rootSpeedBiases[_enrageOffshootRootGroups[i]];
            float rawDur = UnityEngine.Random.Range(safeMinDur * rangeMinScale, safeMaxDur * rangeMaxScale) * bias;
            float clampedDur = Mathf.Clamp(rawDur, safeMinDur * clampMinScale, safeMaxDur * clampMaxScale);
            _enrageOffshootGrowDurations[i] = clampedDur;

            int parentIdx = _enrageOffshootParentIndices[i];
            if (parentIdx >= 0)
            {
                _enrageOffshootDelays[i] = _enrageOffshootDelays[parentIdx]
                    + (_enrageOffshootGrowDurations[parentIdx] * _enrageOffshootAttachFractions[i]);
            }
            else
            {
                _enrageOffshootDelays[i] = (_enrageOffshootDistNorms[i] * spread) + fallbackWaveOffset;
            }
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

    private int ResolveRootGroupIndex(Transform rootParent)
    {
        if (rootParent == null || _rootsRoot == null)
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
}
