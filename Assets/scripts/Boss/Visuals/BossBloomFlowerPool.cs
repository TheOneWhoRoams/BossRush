using UnityEngine;

public class BossBloomFlowerPool
{
    private const int PetalsPerFlower = BossBloomFlowerBuilder.PetalsPerFlower;
    private const float StowedDepthOffset = -1.35f;

    private GameObject _poolRoot;
    private readonly BossBloomFlowerBuilder _builder = new BossBloomFlowerBuilder();

    private Vector3[] _outerSocketPositions;
    private Vector3[] _innerSocketPositions;

    private Transform[] _flowerRoots;
    private Transform[][] _flowerPetals;
    private Transform[] _flowerBuds;
    private Renderer[] _flowerBudRenderers;
    private bool[] _flowerActive;

    public int OuterSocketCount
    {
        get
        {
            if (_outerSocketPositions == null)
            {
                return 0;
            }

            return _outerSocketPositions.Length;
        }
    }

    public int InnerSocketCount
    {
        get
        {
            if (_innerSocketPositions == null)
            {
                return 0;
            }

            return _innerSocketPositions.Length;
        }
    }

    public int TotalFlowerCapacity
    {
        get
        {
            if (_flowerRoots == null)
            {
                return 0;
            }

            return _flowerRoots.Length;
        }
    }

    public void Initialize(
        Transform parentTransform,
        string ownerName,
        Transform[] spawnPoints,
        Vector3 trunkCenterXZ,
        float floorY)
    {
        Dispose();

        _poolRoot = new GameObject(ownerName + "_BloomFlowersPool");
        if (parentTransform != null)
        {
            _poolRoot.transform.SetParent(parentTransform, true);
        }

        _builder.CreateMaterials();
        _builder.CategorizeSpawnSockets(spawnPoints, trunkCenterXZ, floorY, out _outerSocketPositions, out _innerSocketPositions);

        int poolCount = OuterSocketCount + InnerSocketCount;
        if (poolCount < 6)
        {
            poolCount = 6;
        }

        _flowerRoots = new Transform[poolCount];
        _flowerPetals = new Transform[poolCount][];
        _flowerBuds = new Transform[poolCount];
        _flowerBudRenderers = new Renderer[poolCount];
        _flowerActive = new bool[poolCount];

        for (int i = 0; i < poolCount; i++)
        {
            _builder.BuildSingleFlower(i, _poolRoot.transform, _flowerRoots, _flowerPetals, _flowerBuds, _flowerBudRenderers);
        }

        StowAllFlowers();
    }

    public Vector3 GetOuterSocketPosition(int index)
    {
        if (_outerSocketPositions == null || _outerSocketPositions.Length == 0)
        {
            return Vector3.zero;
        }

        int safeIdx = index % _outerSocketPositions.Length;
        if (safeIdx < 0)
        {
            safeIdx = safeIdx + _outerSocketPositions.Length;
        }

        return _outerSocketPositions[safeIdx];
    }

    public Vector3 GetInnerSocketPosition(int index)
    {
        if (_innerSocketPositions == null || _innerSocketPositions.Length == 0)
        {
            return Vector3.zero;
        }

        int safeIdx = index % _innerSocketPositions.Length;
        if (safeIdx < 0)
        {
            safeIdx = safeIdx + _innerSocketPositions.Length;
        }

        return _innerSocketPositions[safeIdx];
    }

    public void UpdateFlowerPose(
        int flowerIndex,
        Vector3 socketPos,
        float emergeProgress,
        float openProgress,
        bool useFollowUpAmberGlow,
        float glowIntensity)
    {
        if (_flowerRoots == null || flowerIndex < 0 || flowerIndex >= _flowerRoots.Length)
        {
            return;
        }

        Transform root = _flowerRoots[flowerIndex];
        if (root == null)
        {
            return;
        }

        if (_flowerActive[flowerIndex] == false)
        {
            _flowerActive[flowerIndex] = true;
            root.gameObject.SetActive(true);
        }

        float emergeU = Mathf.Clamp01(emergeProgress);
        float smoothEmerge = emergeU * emergeU * (3f - (2f * emergeU));
        float currentY = socketPos.y + Mathf.Lerp(StowedDepthOffset, 0.0f, smoothEmerge);
        root.position = new Vector3(socketPos.x, currentY, socketPos.z);

        float scaleBase = Mathf.Lerp(0.45f, 1.0f, smoothEmerge);
        root.localScale = new Vector3(scaleBase, scaleBase, scaleBase);

        float openU = Mathf.Clamp01(openProgress);
        float smoothOpen = openU * openU * (3f - (2f * openU));
        float petalPitch = Mathf.Lerp(-58f, 28f, smoothOpen);

        Transform[] petals = _flowerPetals[flowerIndex];
        if (petals != null)
        {
            for (int p = 0; p < petals.Length; p++)
            {
                Transform petalPivot = petals[p];
                if (petalPivot != null)
                {
                    float yaw = (360f / (float)PetalsPerFlower) * p;
                    petalPivot.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(petalPitch, 0f, 0f);
                }
            }
        }

        Transform bud = _flowerBuds[flowerIndex];
        if (bud != null)
        {
            float budScale = Mathf.Lerp(0.35f, 0.72f, smoothOpen);
            bud.localScale = new Vector3(budScale, budScale, budScale);
            bud.localPosition = new Vector3(0f, Mathf.Lerp(0.42f, 0.78f, smoothOpen), 0f);
        }

        Renderer budRenderer = _flowerBudRenderers[flowerIndex];
        if (budRenderer != null)
        {
            Material targetMat = _builder.BudGlowMat;
            if (useFollowUpAmberGlow == true)
            {
                targetMat = _builder.OuterFollowUpGlowMat;
            }

            if (budRenderer.sharedMaterial != targetMat)
            {
                budRenderer.sharedMaterial = targetMat;
            }

            _builder.ApplyGlowIntensity(useFollowUpAmberGlow, glowIntensity);
        }
    }

    public Vector3 GetFlowerBudWorldPosition(int flowerIndex)
    {
        if (_flowerBuds != null && flowerIndex >= 0 && flowerIndex < _flowerBuds.Length && _flowerBuds[flowerIndex] != null)
        {
            return _flowerBuds[flowerIndex].position;
        }

        if (_flowerRoots != null && flowerIndex >= 0 && flowerIndex < _flowerRoots.Length && _flowerRoots[flowerIndex] != null)
        {
            return _flowerRoots[flowerIndex].position + (Vector3.up * 0.85f);
        }

        return Vector3.up;
    }

    public void StowAllFlowers()
    {
        if (_flowerRoots == null)
        {
            return;
        }

        for (int i = 0; i < _flowerRoots.Length; i++)
        {
            _flowerActive[i] = false;
            if (_flowerRoots[i] != null)
            {
                _flowerRoots[i].gameObject.SetActive(false);
            }
        }
    }

    public void Dispose()
    {
        if (_poolRoot != null)
        {
            Object.Destroy(_poolRoot);
            _poolRoot = null;
        }

        _builder.DisposeMaterials();

        _flowerRoots = null;
        _flowerPetals = null;
        _flowerBuds = null;
        _flowerBudRenderers = null;
        _flowerActive = null;
    }
}
