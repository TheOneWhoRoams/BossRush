using UnityEngine;
using UnityEngine.Rendering;

public class WardenMirrorVisualSlot
{
    public Transform Root;
    public Transform BodyPivot;
    public Transform CrackRoot;
    public Transform CoverWedgeRoot;
    public Renderer SlabRenderer;
    public Renderer[] CrackRenderers;
    public bool IsActive;
    public float SpawnAge;
    public float CrackLevel;
    public Vector3 Position;
    public Vector3 Normal;
    public int SpawnSequence;
}

public class WardenMirrorShatterBurst
{
    public const int ShardCount = 8;
    public Transform Root;
    public Transform[] Shards;
    public Vector3[] Velocities;
    public Vector3[] SpinAxes;
    public float Elapsed;
    public float Duration;
    public bool IsActive;
}

public class WardenMirrorVisuals
{
    public const float MirrorWidth = 3.4f;
    public const float MirrorHeight = 4.4f;
    public const float MirrorDepth = 0.28f;
    private const int BurstPoolCount = 12;

    private Transform _poolRoot;
    private Mesh _slabMesh;
    private Mesh _pillarMesh;
    private Mesh _crossbarMesh;
    private Mesh _crestMesh;
    private Mesh _shardMesh;
    private Mesh _wedgeFillMesh;
    private Mesh _wedgeBorderMesh;

    private Material _mirrorGlassMat;
    private Material _jadeFrameMat;
    private Material _goldTrimMat;
    private Material _crackMat;
    private Material _coverFillMat;
    private Material _coverBorderMat;
    private Material _shardMat;

    private WardenMirrorShatterBurst[] _bursts;
    private int _nextBurstCursor;
    private bool _isInitialized;

    public Transform PoolRoot { get { return _poolRoot; } }

    public void Initialize(Transform ownerRoot)
    {
        if (_isInitialized == true) { return; }
        GameObject rootObj = new GameObject("WardenMirrorPoolRoot");
        if (ownerRoot != null) { rootObj.transform.SetParent(ownerRoot.parent, false); }
        _poolRoot = rootObj.transform;
        BuildMeshes();
        BuildMaterials();
        BuildBurstPool();
        _isInitialized = true;
    }

    public WardenMirrorVisualSlot CreateMirrorSlot(string slotName, bool includeCoverWedge)
    {
        WardenMirrorVisualSlot slot = new WardenMirrorVisualSlot();
        GameObject rootObj = new GameObject(slotName);
        rootObj.transform.SetParent(_poolRoot, false);
        slot.Root = rootObj.transform;

        GameObject pivotObj = new GameObject("BodyPivot");
        pivotObj.transform.SetParent(slot.Root, false);
        slot.BodyPivot = pivotObj.transform;

        GameObject slabObj = CreateMeshChild("CrystalMirrorSlab", slot.BodyPivot, _slabMesh, _mirrorGlassMat);
        slabObj.transform.localPosition = new Vector3(0f, MirrorHeight * 0.5f, 0f);
        slot.SlabRenderer = slabObj.GetComponent<Renderer>();

        CreateMeshChild("JadePillarL", slot.BodyPivot, _pillarMesh, _jadeFrameMat).transform.localPosition = new Vector3(-1.82f, 2.34f, 0f);
        CreateMeshChild("JadePillarR", slot.BodyPivot, _pillarMesh, _jadeFrameMat).transform.localPosition = new Vector3(1.82f, 2.34f, 0f);
        CreateMeshChild("GoldTopArch", slot.BodyPivot, _crossbarMesh, _goldTrimMat).transform.localPosition = new Vector3(0f, 4.58f, 0f);
        CreateMeshChild("GoldBasePlinth", slot.BodyPivot, _crossbarMesh, _goldTrimMat).transform.localPosition = new Vector3(0f, 0.18f, 0f);
        CreateMeshChild("JadeTopCrest", slot.BodyPivot, _crestMesh, _goldTrimMat).transform.localPosition = new Vector3(0f, 5.18f, 0f);

        BuildCrackOverlay(slot);
        if (includeCoverWedge == true) { BuildCoverWedge(slot); }

        slot.Root.gameObject.SetActive(false);
        return slot;
    }

    public void UpdateSlotVisuals(WardenMirrorVisualSlot slot, float deltaTime)
    {
        if (slot == null || slot.IsActive == false || slot.BodyPivot == null) { return; }
        slot.SpawnAge = slot.SpawnAge + deltaTime;
        float inv = 1f - Mathf.Clamp01(slot.SpawnAge / 0.24f);
        slot.BodyPivot.localScale = new Vector3(1f, Mathf.Lerp(0.08f, 1.0f, 1f - (inv * inv * inv)), 1f);

        if (slot.CrackLevel > 0.35f)
        {
            float amp = (slot.CrackLevel - 0.35f) * 0.08f;
            slot.BodyPivot.localPosition = new Vector3(Mathf.Sin(slot.SpawnAge * 72f) * amp, 0f, Mathf.Cos(slot.SpawnAge * 84f) * amp);
        }
        else { slot.BodyPivot.localPosition = Vector3.zero; }
    }

    public void ApplyCrackVisual(WardenMirrorVisualSlot slot, float crack01)
    {
        if (slot == null) { return; }
        float clamped = Mathf.Clamp01(crack01);
        slot.CrackLevel = clamped;

        if (slot.CrackRoot != null)
        {
            bool showCracks = clamped > 0.04f;
            if (slot.CrackRoot.gameObject.activeSelf != showCracks) { slot.CrackRoot.gameObject.SetActive(showCracks); }
            slot.CrackRoot.localScale = new Vector3(Mathf.Lerp(0.35f, 1.25f, clamped), 1f, 1f);
        }

        if (_crackMat != null)
        {
            Color col = Color.Lerp(new Color(0.75f, 0.98f, 1.00f, 0.72f), new Color(1.00f, 0.92f, 0.62f, 0.98f), clamped);
            BossVfxMaterialUtility.SetColorAndEmission(_crackMat, col, 1.6f + (clamped * 2.4f));
        }
    }

    public void SetCoverWedgeState(WardenMirrorVisualSlot slot, Vector3 threatOrigin, bool enabled)
    {
        if (slot == null || slot.CoverWedgeRoot == null) { return; }
        bool show = enabled == true && slot.IsActive == true;
        if (slot.CoverWedgeRoot.gameObject.activeSelf != show) { slot.CoverWedgeRoot.gameObject.SetActive(show); }
        if (show == false) { return; }

        Vector3 awayDir = slot.Position - threatOrigin;
        awayDir.y = 0f;
        if (awayDir.sqrMagnitude < 0.001f) { awayDir = -slot.Normal; }
        else { awayDir = awayDir.normalized; }

        slot.CoverWedgeRoot.position = new Vector3(slot.Position.x, slot.Position.y + 0.055f, slot.Position.z);
        slot.CoverWedgeRoot.rotation = Quaternion.LookRotation(awayDir, Vector3.up);
    }

    public void TriggerShatterBurst(Vector3 worldPos, Quaternion worldRot)
    {
        if (_bursts == null || _bursts.Length == 0) { return; }
        WardenMirrorShatterBurst burst = _bursts[_nextBurstCursor];
        _nextBurstCursor = (_nextBurstCursor + 1) % _bursts.Length;

        burst.IsActive = true;
        burst.Elapsed = 0f;
        burst.Duration = 0.68f;
        burst.Root.position = worldPos;
        burst.Root.rotation = worldRot;
        burst.Root.gameObject.SetActive(true);

        for (int i = 0; i < WardenMirrorShatterBurst.ShardCount; i++)
        {
            float fracX = ((i % 4) - 1.5f) * 0.78f;
            float fracY = 1.0f + ((i / 4) * 1.95f);
            Transform shard = burst.Shards[i];
            shard.localPosition = new Vector3(fracX, fracY, 0f);
            shard.localRotation = Quaternion.Euler(i * 37f, i * 53f, i * 29f);
            shard.localScale = Vector3.one;

            float fwdVel = 2.6f + ((i % 3) * 1.3f);
            if ((i % 2) == 1) { fwdVel = -fwdVel * 0.85f; }
            burst.Velocities[i] = new Vector3(fracX * 2.4f, 2.8f + ((i % 4) * 0.9f), fwdVel);
            burst.SpinAxes[i] = new Vector3(260f + (i * 35f), 310f - (i * 22f), 190f + (i * 41f));
        }
    }

    public void TickShatterBursts(float deltaTime)
    {
        if (_bursts == null) { return; }
        for (int b = 0; b < _bursts.Length; b++)
        {
            WardenMirrorShatterBurst burst = _bursts[b];
            if (burst.IsActive == false) { continue; }
            burst.Elapsed = burst.Elapsed + deltaTime;
            float t = Mathf.Clamp01(burst.Elapsed / burst.Duration);
            float scale = Mathf.Lerp(1.0f, 0.04f, t * t);

            for (int i = 0; i < WardenMirrorShatterBurst.ShardCount; i++)
            {
                burst.Velocities[i].y = burst.Velocities[i].y - (13.5f * deltaTime);
                Transform shard = burst.Shards[i];
                shard.localPosition = shard.localPosition + (burst.Velocities[i] * deltaTime);
                shard.localRotation = shard.localRotation * Quaternion.Euler(burst.SpinAxes[i] * deltaTime);
                shard.localScale = new Vector3(scale, scale, scale);
            }
            if (t >= 1f) { burst.IsActive = false; burst.Root.gameObject.SetActive(false); }
        }
    }

    public void ClearBurstsImmediate()
    {
        if (_bursts == null) { return; }
        for (int i = 0; i < _bursts.Length; i++)
        {
            _bursts[i].IsActive = false;
            if (_bursts[i].Root != null) { _bursts[i].Root.gameObject.SetActive(false); }
        }
    }

    public void Dispose()
    {
        DestroyRuntimeObject(_slabMesh); DestroyRuntimeObject(_pillarMesh);
        DestroyRuntimeObject(_crossbarMesh); DestroyRuntimeObject(_crestMesh);
        DestroyRuntimeObject(_shardMesh); DestroyRuntimeObject(_wedgeFillMesh);
        DestroyRuntimeObject(_wedgeBorderMesh);
        BossVfxMaterialUtility.DestroyMaterial(ref _mirrorGlassMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _jadeFrameMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _goldTrimMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _crackMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _coverFillMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _coverBorderMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _shardMat);
        if (_poolRoot != null) { DestroyRuntimeObject(_poolRoot.gameObject); _poolRoot = null; }
        _isInitialized = false;
    }

    private void BuildMeshes()
    {
        _slabMesh = WardenMeshMath.BuildBeveledSlab("Mirror_CrystalSlab", MirrorWidth, MirrorHeight, MirrorDepth, 0.06f);
        _pillarMesh = WardenMeshMath.BuildBeveledSlab("Mirror_JadePillar", 0.34f, 4.68f, 0.42f, 0.06f);
        _crossbarMesh = WardenMeshMath.BuildBeveledSlab("Mirror_GoldBar", 4.10f, 0.34f, 0.48f, 0.06f);
        _crestMesh = WardenMeshMath.BuildTaperedSpike("Mirror_JadeCrest", 0.30f, 0.20f, 1.05f, 0f);
        _shardMesh = WardenMeshMath.BuildTaperedSpike("Mirror_ShatterShard", 0.32f, 0.14f, 1.15f, 0.08f);
        _wedgeFillMesh = BuildCoverWedgeMesh("Mirror_CoverWedgeFill", 1.72f, 3.25f, 11.8f);
        _wedgeBorderMesh = BuildCoverWedgeBorderMesh("Mirror_CoverWedgeBorder", 1.72f, 3.25f, 11.8f, 0.22f);
    }

    private void BuildMaterials()
    {
        Shader lit = BossVfxMaterialUtility.FindLitShader();
        Shader unlit = BossVfxMaterialUtility.FindUnlitShader(true);
        _mirrorGlassMat = CreateAlphaMat(unlit, "Mirror_CrystalGlassMat", new Color(0.76f, 0.97f, 1.00f, 0.62f), 12);
        _crackMat = CreateAlphaMat(unlit, "Mirror_CrackMat", new Color(0.88f, 0.98f, 1.00f, 0.88f), 16);
        _coverFillMat = CreateAlphaMat(unlit, "Mirror_CoverShadowFillMat", new Color(0.08f, 0.86f, 0.66f, 0.24f), 6);
        _coverBorderMat = CreateAlphaMat(unlit, "Mirror_CoverShadowBorderMat", new Color(0.42f, 1.00f, 0.84f, 0.86f), 8);
        _shardMat = CreateAlphaMat(unlit, "Mirror_ShatterShardMat", new Color(0.76f, 0.98f, 1.00f, 0.85f), 18);

        _jadeFrameMat = new Material(lit);
        _jadeFrameMat.name = "Mirror_JadeFrameMat";
        BossVfxMaterialUtility.SetColorAndEmission(_jadeFrameMat, new Color(0.14f, 0.44f, 0.36f, 1f), 0.35f);
        _jadeFrameMat.EnableKeyword("_EMISSION");

        _goldTrimMat = new Material(lit);
        _goldTrimMat.name = "Mirror_GoldTrimMat";
        BossVfxMaterialUtility.SetColorAndEmission(_goldTrimMat, new Color(0.92f, 0.74f, 0.30f, 1f), 0.55f);
        _goldTrimMat.EnableKeyword("_EMISSION");
        if (_goldTrimMat.HasProperty("_Metallic") == true) { _goldTrimMat.SetFloat("_Metallic", 0.75f); }
        if (_goldTrimMat.HasProperty("_Smoothness") == true) { _goldTrimMat.SetFloat("_Smoothness", 0.78f); }
    }

    private void BuildCrackOverlay(WardenMirrorVisualSlot slot)
    {
        GameObject crackRoot = new GameObject("CrackOverlay");
        crackRoot.transform.SetParent(slot.BodyPivot, false);
        crackRoot.transform.localPosition = new Vector3(0f, MirrorHeight * 0.5f, 0f);
        slot.CrackRoot = crackRoot.transform;
        slot.CrackRenderers = new Renderer[4];
        float[] zOff = new float[] { 0.16f, 0.16f, -0.16f, -0.16f };
        float[] ang = new float[] { 28f, -34f, -26f, 36f };
        float[] xOff = new float[] { -0.25f, 0.28f, -0.22f, 0.24f };
        for (int i = 0; i < 4; i++)
        {
            Transform strip = BossVfxMaterialUtility.CreateVfxPrimitive("CrackStreak_" + i.ToString(), PrimitiveType.Quad, slot.CrackRoot, _crackMat);
            strip.localPosition = new Vector3(xOff[i], 0.05f, zOff[i]);
            strip.localRotation = Quaternion.Euler(0f, 0f, ang[i]);
            strip.localScale = new Vector3(0.14f, 3.65f, 1f);
            slot.CrackRenderers[i] = strip.GetComponent<Renderer>();
        }
        crackRoot.SetActive(false);
    }

    private void BuildCoverWedge(WardenMirrorVisualSlot slot)
    {
        GameObject wedgeObj = new GameObject("SafeCoverShadowWedge");
        wedgeObj.transform.SetParent(_poolRoot, false);
        slot.CoverWedgeRoot = wedgeObj.transform;
        CreateMeshChild("WedgeFill", slot.CoverWedgeRoot, _wedgeFillMesh, _coverFillMat);
        CreateMeshChild("WedgeBorder", slot.CoverWedgeRoot, _wedgeBorderMesh, _coverBorderMat);
        wedgeObj.SetActive(false);
    }

    private void BuildBurstPool()
    {
        _bursts = new WardenMirrorShatterBurst[BurstPoolCount];
        for (int b = 0; b < BurstPoolCount; b++)
        {
            WardenMirrorShatterBurst burst = new WardenMirrorShatterBurst();
            GameObject burstObj = new GameObject("MirrorShatterBurst_" + b.ToString());
            burstObj.transform.SetParent(_poolRoot, false);
            burst.Root = burstObj.transform;
            burst.Shards = new Transform[WardenMirrorShatterBurst.ShardCount];
            burst.Velocities = new Vector3[WardenMirrorShatterBurst.ShardCount];
            burst.SpinAxes = new Vector3[WardenMirrorShatterBurst.ShardCount];
            for (int i = 0; i < WardenMirrorShatterBurst.ShardCount; i++)
            {
                burst.Shards[i] = CreateMeshChild("Shard_" + i.ToString(), burst.Root, _shardMesh, _shardMat).transform;
            }
            burstObj.SetActive(false);
            _bursts[b] = burst;
        }
    }

    private static Material CreateAlphaMat(Shader shader, string matName, Color col, int queueOffset)
    {
        Material mat = new Material(shader);
        mat.name = matName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, queueOffset);
        BossVfxMaterialUtility.SetPrimaryColor(mat, col);
        return mat;
    }

    private static GameObject CreateMeshChild(string name, Transform parent, Mesh mesh, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return obj;
    }

    private static Mesh BuildCoverWedgeMesh(string name, float nearHalfW, float farHalfW, float length)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = new Vector3[] { new Vector3(-nearHalfW, 0f, 0.15f), new Vector3(nearHalfW, 0f, 0.15f), new Vector3(farHalfW, 0f, length), new Vector3(-farHalfW, 0f, length) };
        mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildCoverWedgeBorderMesh(string name, float nearHalfW, float farHalfW, float length, float t)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = new Vector3[]
        {
            new Vector3(-nearHalfW, 0.01f, 0.15f), new Vector3(-nearHalfW + t, 0.01f, 0.15f), new Vector3(-farHalfW + t, 0.01f, length), new Vector3(-farHalfW, 0.01f, length),
            new Vector3(nearHalfW - t, 0.01f, 0.15f), new Vector3(nearHalfW, 0.01f, 0.15f), new Vector3(farHalfW, 0.01f, length), new Vector3(farHalfW - t, 0.01f, length),
            new Vector3(-farHalfW, 0.01f, length - t), new Vector3(farHalfW, 0.01f, length - t), new Vector3(farHalfW, 0.01f, length), new Vector3(-farHalfW, 0.01f, length)
        };
        mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6, 8, 10, 9, 8, 11, 10 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void DestroyRuntimeObject(Object obj)
    {
        if (obj == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(obj); }
        else { Object.DestroyImmediate(obj); }
    }
}
