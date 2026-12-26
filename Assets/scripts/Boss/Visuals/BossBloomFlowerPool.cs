using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class BossBloomFlowerPool
{
    private const int PetalsPerFlower = 5;
    private const float OuterSocketMinDistance = 16f;
    private const float StowedDepthOffset = -1.35f;

    private GameObject _poolRoot;
    private Material _stemBarkMat;
    private Material _petalMat;
    private Material _budGlowMat;
    private Material _outerFollowUpGlowMat;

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

        CreateMaterials();
        CategorizeSpawnSockets(spawnPoints, trunkCenterXZ, floorY);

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
            BuildSingleFlower(i);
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
            Material targetMat = _budGlowMat;
            if (useFollowUpAmberGlow == true)
            {
                targetMat = _outerFollowUpGlowMat;
            }

            if (budRenderer.sharedMaterial != targetMat)
            {
                budRenderer.sharedMaterial = targetMat;
            }

            ApplyGlowIntensity(targetMat, useFollowUpAmberGlow, glowIntensity);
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

        DestroyMaterial(ref _stemBarkMat);
        DestroyMaterial(ref _petalMat);
        DestroyMaterial(ref _budGlowMat);
        DestroyMaterial(ref _outerFollowUpGlowMat);

        _flowerRoots = null;
        _flowerPetals = null;
        _flowerBuds = null;
        _flowerBudRenderers = null;
        _flowerActive = null;
    }

    private void CategorizeSpawnSockets(Transform[] spawnPoints, Vector3 trunkCenterXZ, float floorY)
    {
        List<Vector3> outerList = new List<Vector3>();
        List<Vector3> innerList = new List<Vector3>();

        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform pt = spawnPoints[i];
                if (pt == null)
                {
                    continue;
                }

                Vector3 groundPos = new Vector3(pt.position.x, floorY, pt.position.z);
                float dx = groundPos.x - trunkCenterXZ.x;
                float dz = groundPos.z - trunkCenterXZ.z;
                float dist = Mathf.Sqrt((dx * dx) + (dz * dz));

                if (dist >= OuterSocketMinDistance)
                {
                    outerList.Add(groundPos);
                }
                else
                {
                    innerList.Add(groundPos);
                }
            }
        }

        // Fallback ring if a custom scene has no Bloom/SpawnPoints authored
        if (outerList.Count == 0)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = (Mathf.PI * 2f / 6f) * i;
                outerList.Add(new Vector3(
                    trunkCenterXZ.x + (Mathf.Cos(angle) * 22f),
                    floorY,
                    trunkCenterXZ.z + (Mathf.Sin(angle) * 22f)
                ));
            }
        }

        _outerSocketPositions = outerList.ToArray();
        _innerSocketPositions = innerList.ToArray();
    }

    private void BuildSingleFlower(int index)
    {
        GameObject flowerObj = new GameObject("CorruptedFlower_" + index.ToString());
        flowerObj.transform.SetParent(_poolRoot.transform, false);
        _flowerRoots[index] = flowerObj.transform;

        // Gnarled woody calyx base
        Transform stem = CreatePrimitive("Stem", PrimitiveType.Cylinder, flowerObj.transform, _stemBarkMat);
        stem.localPosition = new Vector3(0f, 0.24f, 0f);
        stem.localScale = new Vector3(0.62f, 0.26f, 0.62f);

        Transform calyx = CreatePrimitive("Calyx", PrimitiveType.Cube, flowerObj.transform, _stemBarkMat);
        calyx.localPosition = new Vector3(0f, 0.44f, 0f);
        calyx.localRotation = Quaternion.Euler(0f, 22f, 0f);
        calyx.localScale = new Vector3(0.76f, 0.22f, 0.76f);

        // 5 unfolding corrupted petals arranged around calyx rim
        Transform[] petals = new Transform[PetalsPerFlower];
        for (int p = 0; p < PetalsPerFlower; p++)
        {
            GameObject pivotObj = new GameObject("PetalPivot_" + p.ToString());
            pivotObj.transform.SetParent(flowerObj.transform, false);
            pivotObj.transform.localPosition = new Vector3(0f, 0.48f, 0f);

            Transform petalBlade = CreatePrimitive("PetalBlade", PrimitiveType.Cube, pivotObj.transform, _petalMat);
            petalBlade.localPosition = new Vector3(0f, 0.08f, 0.46f);
            petalBlade.localScale = new Vector3(0.42f, 0.10f, 0.88f);

            Transform petalTip = CreatePrimitive("PetalTip", PrimitiveType.Cube, pivotObj.transform, _stemBarkMat);
            petalTip.localPosition = new Vector3(0f, 0.12f, 0.96f);
            petalTip.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            petalTip.localScale = new Vector3(0.24f, 0.08f, 0.36f);

            petals[p] = pivotObj.transform;
        }

        _flowerPetals[index] = petals;

        // Glowing central crimson bud
        Transform bud = CreatePrimitive("FlowerBud", PrimitiveType.Sphere, flowerObj.transform, _budGlowMat);
        bud.localPosition = new Vector3(0f, 0.62f, 0f);
        bud.localScale = new Vector3(0.55f, 0.55f, 0.55f);
        _flowerBuds[index] = bud;
        _flowerBudRenderers[index] = bud.GetComponent<Renderer>();
    }

    private void CreateMaterials()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        _stemBarkMat = new Material(litShader);
        _stemBarkMat.name = "Bloom_StemBarkMat";
        SetBaseColor(_stemBarkMat, new Color(0.14f, 0.12f, 0.14f, 1f));

        _petalMat = new Material(litShader);
        _petalMat.name = "Bloom_PetalMat";
        SetBaseColor(_petalMat, new Color(0.34f, 0.08f, 0.24f, 1f));

        _budGlowMat = new Material(litShader);
        _budGlowMat.name = "Bloom_CrimsonBudMat";
        _budGlowMat.EnableKeyword("_EMISSION");
        ApplyGlowIntensity(_budGlowMat, false, 1.8f);

        _outerFollowUpGlowMat = new Material(litShader);
        _outerFollowUpGlowMat.name = "Bloom_OuterRuptureGlowMat";
        _outerFollowUpGlowMat.EnableKeyword("_EMISSION");
        ApplyGlowIntensity(_outerFollowUpGlowMat, true, 2.2f);
    }

    private void ApplyGlowIntensity(Material mat, bool isAmberFollowUp, float intensity)
    {
        if (mat == null)
        {
            return;
        }

        Color baseCol = new Color(0.86f, 0.04f, 0.06f, 1f);
        if (isAmberFollowUp == true)
        {
            baseCol = new Color(1.0f, 0.36f, 0.06f, 1f);
        }

        SetBaseColor(mat, baseCol);
        if (mat.HasProperty("_EmissionColor") == true)
        {
            mat.SetColor("_EmissionColor", baseCol * intensity);
        }
    }

    private void SetBaseColor(Material mat, Color color)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", color);
        }
        else if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", color);
        }
    }

    private Transform CreatePrimitive(string objectName, PrimitiveType type, Transform parent, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = objectName;
        obj.transform.SetParent(parent, false);

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Object.Destroy(col);
        }

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        return obj.transform;
    }

    private void DestroyMaterial(ref Material mat)
    {
        if (mat != null)
        {
            Object.Destroy(mat);
            mat = null;
        }
    }
}
