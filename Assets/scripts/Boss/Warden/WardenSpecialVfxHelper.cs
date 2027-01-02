using UnityEngine;
using UnityEngine.Rendering;

public class WardenSpecialVfxHelper
{
    private const int MaxShardSpikes = 24;
    private const int OrbArcCount = 6;
    private const int MaxTetherCount = 8;
    private const int MaxQuakeSlabs = 10;

    private Transform _root;
    private Mesh _spikeMesh;
    private Mesh _ringMesh;
    private Mesh _crescentMesh;

    private Material _shardSpikeMat;
    private Material _shardWaveMat;
    private Material _cavalryLaneMat;
    private Material _cavalryCleaveMat;
    private Material _barrierMat;
    private Material _orbCoreMat;
    private Material _orbShellMat;
    private Material _orbArcMat;
    private Material _tetherMat;
    private Material _detonationMat;
    private Material _quakeSlabMat;

    private Transform[] _shardSpikes;
    private Transform _shardWaveRing;
    private Transform _cavalryLane;
    private Transform _cavalryCleave;
    private Transform _ascensionBarrier;
    private Transform _orbRoot;
    private Transform _orbCore;
    private Transform _orbOuterShell;
    private Transform[] _orbArcs;
    private Light _orbLight;
    private Transform[] _tetherBeams;
    private Transform _detonationSphere;
    private Transform[] _quakeSlabs;

    public void Initialize(Transform vfxRoot)
    {
        _root = vfxRoot;
        _spikeMesh = WardenMeshMath.BuildTaperedSpike("WardenVfx_Spike", 0.22f, 0.22f, 2.2f, 0f);
        _ringMesh = WardenAttackVfxPool.BuildFlatRingMesh("WardenVfx_ShardRing", 0.84f, 1.00f, 36);
        _crescentMesh = BuildArcBandMesh("WardenVfx_CavalryCleave", 0.62f, 1.00f, 140f, 18);
        BuildMaterials();
        BuildObjects();
        HideAll();
    }

    public void SetShardChargeSpikes(Vector3 center, int activeSpikeCount, float charge01, float spinDeg)
    {
        if (_shardSpikes == null) { return; }
        int clampedCount = Mathf.Clamp(activeSpikeCount, 0, MaxShardSpikes);
        float c = Mathf.Clamp01(charge01);
        float orbitRadius = Mathf.Lerp(2.35f, 1.35f, c);

        for (int i = 0; i < MaxShardSpikes; i++)
        {
            Transform spike = _shardSpikes[i];
            bool active = i < clampedCount;
            if (spike.gameObject.activeSelf != active) { spike.gameObject.SetActive(active); }
            if (active == false) { continue; }
            float rad = (((360f / Mathf.Max(1, clampedCount)) * i) + spinDeg) * Mathf.Deg2Rad;
            Vector3 radialDir = new Vector3(Mathf.Sin(rad), 0.12f * Mathf.Sin(rad * 2f), Mathf.Cos(rad)).normalized;
            spike.position = center + (radialDir * orbitRadius);
            spike.rotation = Quaternion.FromToRotation(Vector3.up, radialDir);
            spike.localScale = new Vector3(0.85f, Mathf.Lerp(0.65f, 1.45f, c), 0.85f);
        }
        BossVfxMaterialUtility.SetPrimaryColor(_shardSpikeMat, Color.Lerp(new Color(0.42f, 0.94f, 1.00f, 0.82f), new Color(1.00f, 0.88f, 0.62f, 0.98f), c));
    }

    public void SetShardWaveBurst(Vector3 center, float floorY, float radius, float alpha, bool visible)
    {
        if (_shardWaveRing == null) { return; }
        if (_shardWaveRing.gameObject.activeSelf != visible) { _shardWaveRing.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        float r = Mathf.Max(0.25f, radius);
        _shardWaveRing.position = new Vector3(center.x, floorY + 0.09f, center.z);
        _shardWaveRing.localScale = new Vector3(r, 1f, r);
        BossVfxMaterialUtility.SetPrimaryColor(_shardWaveMat, new Color(0.56f, 0.98f, 1.00f, Mathf.Clamp01(alpha) * 0.88f));
    }

    public void HideShardAssault()
    {
        if (_shardSpikes != null)
        {
            for (int i = 0; i < _shardSpikes.Length; i++) { if (_shardSpikes[i] != null) { _shardSpikes[i].gameObject.SetActive(false); } }
        }
        if (_shardWaveRing != null) { _shardWaveRing.gameObject.SetActive(false); }
    }

    public void SetCavalryLaneTelegraph(Vector3 startPos, Vector3 direction, float length, float width, float floorY, float pulse01, bool visible)
    {
        if (_cavalryLane == null) { return; }
        if (_cavalryLane.gameObject.activeSelf != visible) { _cavalryLane.gameObject.SetActive(visible); }
        if (visible == false) { return; }

        Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
        if (flatDir.sqrMagnitude < 0.001f) { flatDir = Vector3.forward; }
        else { flatDir = flatDir.normalized; }

        float safeLen = Mathf.Max(1.0f, length);
        _cavalryLane.position = new Vector3(startPos.x, floorY + 0.07f, startPos.z) + (flatDir * (safeLen * 0.5f));
        _cavalryLane.rotation = Quaternion.LookRotation(flatDir, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
        _cavalryLane.localScale = new Vector3(Mathf.Max(0.5f, width), safeLen, 1f);
        BossVfxMaterialUtility.SetPrimaryColor(_cavalryLaneMat, Color.Lerp(new Color(0.32f, 0.90f, 1.00f, 0.24f), new Color(1.00f, 0.42f, 0.22f, 0.62f), Mathf.Clamp01(pulse01)));
    }

    public void SetCavalryCleaveArc(Vector3 center, Vector3 forward, float radius, float alpha, bool visible)
    {
        if (_cavalryCleave == null) { return; }
        if (_cavalryCleave.gameObject.activeSelf != visible) { _cavalryCleave.gameObject.SetActive(visible); }
        if (visible == false) { return; }

        Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
        if (flatFwd.sqrMagnitude < 0.001f) { flatFwd = Vector3.forward; }
        else { flatFwd = flatFwd.normalized; }

        float r = Mathf.Max(0.5f, radius);
        _cavalryCleave.position = new Vector3(center.x, center.y + 1.35f, center.z);
        _cavalryCleave.rotation = Quaternion.LookRotation(flatFwd, Vector3.up);
        _cavalryCleave.localScale = new Vector3(r, 1f, r);
        BossVfxMaterialUtility.SetPrimaryColor(_cavalryCleaveMat, new Color(0.62f, 0.98f, 1.00f, Mathf.Clamp01(alpha) * 0.85f));
    }

    public void HideCavalry()
    {
        if (_cavalryLane != null) { _cavalryLane.gameObject.SetActive(false); }
        if (_cavalryCleave != null) { _cavalryCleave.gameObject.SetActive(false); }
    }

    public void SetAscensionBarrier(Vector3 center, float radius, float pulse01, bool visible)
    {
        if (_ascensionBarrier == null) { return; }
        if (_ascensionBarrier.gameObject.activeSelf != visible) { _ascensionBarrier.gameObject.SetActive(visible); }
        if (visible == false) { return; }

        float p = Mathf.Clamp01(pulse01);
        float d = Mathf.Max(0.5f, radius * 2.0f) * (1f + (p * 0.06f));
        _ascensionBarrier.position = center;
        _ascensionBarrier.localScale = new Vector3(d, d, d);
        BossVfxMaterialUtility.SetPrimaryColor(_barrierMat, Color.Lerp(new Color(0.24f, 0.88f, 0.84f, 0.28f), new Color(0.86f, 0.98f, 0.72f, 0.56f), p));
    }

    public void SetEnergyOrb(Vector3 worldPos, float radius, float charge01, float timeSec, bool visible)
    {
        if (_orbRoot == null) { return; }
        if (_orbRoot.gameObject.activeSelf != visible) { _orbRoot.gameObject.SetActive(visible); }
        if (visible == false) { return; }

        float c = Mathf.Clamp01(charge01);
        float r = Mathf.Max(0.2f, radius);
        float jAmp = 0.04f + (c * 0.09f);
        Vector3 jitter = new Vector3(
            ((Mathf.Sin(timeSec * 67f) * 0.6f) + (Mathf.Cos(timeSec * 103f) * 0.4f)) * jAmp,
            ((Mathf.Cos(timeSec * 73f) * 0.6f) + (Mathf.Sin(timeSec * 117f) * 0.4f)) * jAmp,
            ((Mathf.Sin(timeSec * 59f) * 0.6f) + (Mathf.Cos(timeSec * 91f) * 0.4f)) * jAmp
        );
        _orbRoot.position = worldPos + jitter;

        float coreD = r * 1.18f * (1.0f + (Mathf.Sin(timeSec * 49f) * 0.10f) + (Mathf.Cos(timeSec * 83f) * 0.07f));
        _orbCore.localScale = new Vector3(coreD, coreD, coreD);

        float shellD = r * 2.05f;
        _orbOuterShell.localScale = new Vector3(
            shellD * (1.0f + (Mathf.Sin(timeSec * 57f) * 0.12f)),
            shellD * (1.0f + (Mathf.Cos(timeSec * 63f) * 0.12f)),
            shellD * (1.0f + (Mathf.Sin(timeSec * 71f) * 0.12f))
        );
        _orbOuterShell.localRotation = Quaternion.Euler(timeSec * 190f, -timeSec * 250f, timeSec * 130f);

        BossVfxMaterialUtility.SetPrimaryColor(_orbCoreMat, Color.Lerp(new Color(0.95f, 0.99f, 1.00f, 1f), new Color(1.00f, 0.92f, 0.68f, 1f), c));
        BossVfxMaterialUtility.SetPrimaryColor(_orbShellMat, Color.Lerp(new Color(0.32f, 0.94f, 1.00f, 0.48f), new Color(1.00f, 0.24f, 0.16f, 0.68f), c));
        BossVfxMaterialUtility.SetPrimaryColor(_orbArcMat, Color.Lerp(new Color(0.68f, 0.98f, 1.00f, 0.92f), new Color(1.00f, 0.72f, 0.28f, 0.98f), c));

        for (int i = 0; i < OrbArcCount; i++)
        {
            float phase = i * 1.047f;
            _orbArcs[i].localRotation = Quaternion.Euler((timeSec * (160f + (i * 27f))) + (phase * 57f), (-timeSec * (195f - (i * 19f))) + (i * 44f), Mathf.Sin((timeSec * 41f) + phase) * 55f);
            float spikeLen = r * (1.55f + (c * 0.95f) + (Mathf.Sin((timeSec * 53f) + phase) * 0.35f));
            float w = 0.26f + (c * 0.16f);
            _orbArcs[i].localScale = new Vector3(w, spikeLen, w);
        }

        if (_orbLight != null)
        {
            _orbLight.color = Color.Lerp(new Color(0.45f, 0.92f, 1.00f, 1f), new Color(1.00f, 0.45f, 0.18f, 1f), c);
            _orbLight.range = 10f + (c * 14f);
            _orbLight.intensity = 4.5f + (c * 9.5f) + (Mathf.Sin(timeSec * 61f) * 1.8f);
        }
    }

    public void SetEnergyOrbTethers(Vector3 orbPos, Vector3[] mirrorPositions, int mirrorCount, float charge01, bool visible)
    {
        if (_tetherBeams == null) { return; }
        int count = 0;
        if (visible == true && mirrorPositions != null) { count = Mathf.Clamp(mirrorCount, 0, Mathf.Min(mirrorPositions.Length, MaxTetherCount)); }

        float c = Mathf.Clamp01(charge01);
        float thickness = Mathf.Lerp(0.09f, 0.26f, c);
        BossVfxMaterialUtility.SetPrimaryColor(_tetherMat, Color.Lerp(new Color(0.42f, 0.96f, 1.00f, 0.72f), new Color(1.00f, 0.56f, 0.24f, 0.95f), c));

        for (int i = 0; i < MaxTetherCount; i++)
        {
            bool active = i < count;
            if (_tetherBeams[i].gameObject.activeSelf != active) { _tetherBeams[i].gameObject.SetActive(active); }
            if (active == true) { WardenAttackVfxPool.AlignCylinderBetween(_tetherBeams[i], mirrorPositions[i] + new Vector3(0f, 2.35f, 0f), orbPos, thickness); }
        }
    }

    public void SetFinalMeasureDetonation(Vector3 center, float radius, float alpha, bool visible)
    {
        if (_detonationSphere == null) { return; }
        if (_detonationSphere.gameObject.activeSelf != visible) { _detonationSphere.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        float d = Mathf.Max(0.5f, radius * 2.0f);
        _detonationSphere.position = center;
        _detonationSphere.localScale = new Vector3(d, d, d);
        BossVfxMaterialUtility.SetPrimaryColor(_detonationMat, new Color(1.00f, 0.78f, 0.42f, Mathf.Clamp01(alpha) * 0.75f));
    }

    public void HideFinalMeasure()
    {
        if (_orbRoot != null) { _orbRoot.gameObject.SetActive(false); }
        if (_detonationSphere != null) { _detonationSphere.gameObject.SetActive(false); }
        if (_tetherBeams != null)
        {
            for (int i = 0; i < _tetherBeams.Length; i++) { if (_tetherBeams[i] != null) { _tetherBeams[i].gameObject.SetActive(false); } }
        }
    }

    public void SetQuakeRuptureRing(Vector3 center, float floorY, float radius, float erupt01, bool visible)
    {
        if (_quakeSlabs == null) { return; }
        float e = Mathf.Clamp01(erupt01);
        float heightScale = Mathf.Sin(e * Mathf.PI);
        float alpha = Mathf.Clamp01((1.0f - (e * 0.72f)) * (heightScale + 0.25f));
        BossVfxMaterialUtility.SetPrimaryColor(_quakeSlabMat, Color.Lerp(new Color(0.55f, 0.98f, 0.92f, alpha), new Color(1.00f, 0.80f, 0.44f, alpha), 1.0f - e));

        for (int i = 0; i < MaxQuakeSlabs; i++)
        {
            Transform slab = _quakeSlabs[i];
            if (slab.gameObject.activeSelf != visible) { slab.gameObject.SetActive(visible); }
            if (visible == false) { continue; }
            float angleDeg = (360f / MaxQuakeSlabs) * i;
            float rad = angleDeg * Mathf.Deg2Rad;
            float rOff = radius * (0.88f + ((i % 2) * 0.16f));
            Vector3 radial = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            float h = 0.55f + (heightScale * (0.95f + ((i % 3) * 0.24f)));
            slab.position = new Vector3(center.x + (radial.x * rOff), floorY - 0.15f + (h * 0.35f), center.z + (radial.z * rOff));
            slab.rotation = Quaternion.LookRotation(radial, Vector3.up) * Quaternion.Euler(26f + ((i % 2) * 10f), 0f, 0f);
            slab.localScale = new Vector3(1.65f, h, 1.35f);
        }
    }

    public void HideQuakeRupture()
    {
        if (_quakeSlabs == null) { return; }
        for (int i = 0; i < _quakeSlabs.Length; i++) { if (_quakeSlabs[i] != null) { _quakeSlabs[i].gameObject.SetActive(false); } }
    }

    public void HideAll()
    {
        HideShardAssault();
        HideCavalry();
        HideQuakeRupture();
        if (_ascensionBarrier != null) { _ascensionBarrier.gameObject.SetActive(false); }
        HideFinalMeasure();
    }

    public void Dispose()
    {
        DestroyRuntimeAsset(_spikeMesh); DestroyRuntimeAsset(_ringMesh); DestroyRuntimeAsset(_crescentMesh);
        BossVfxMaterialUtility.DestroyMaterial(ref _shardSpikeMat); BossVfxMaterialUtility.DestroyMaterial(ref _shardWaveMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _cavalryLaneMat); BossVfxMaterialUtility.DestroyMaterial(ref _cavalryCleaveMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _barrierMat); BossVfxMaterialUtility.DestroyMaterial(ref _orbCoreMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _orbShellMat); BossVfxMaterialUtility.DestroyMaterial(ref _orbArcMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _tetherMat); BossVfxMaterialUtility.DestroyMaterial(ref _detonationMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _quakeSlabMat);
    }

    private void BuildMaterials()
    {
        _shardSpikeMat = CreateTransparentUnlit("WardenVfx_ShardSpikeMat", new Color(0.50f, 0.96f, 1.00f, 0.85f), 14);
        _shardWaveMat = CreateTransparentUnlit("WardenVfx_ShardWaveMat", new Color(0.56f, 0.98f, 1.00f, 0.80f), 12);
        _cavalryLaneMat = CreateTransparentUnlit("WardenVfx_CavalryLaneMat", new Color(0.32f, 0.90f, 1.00f, 0.35f), 6);
        _cavalryCleaveMat = CreateTransparentUnlit("WardenVfx_CavalryCleaveMat", new Color(0.62f, 0.98f, 1.00f, 0.85f), 16);
        _barrierMat = CreateTransparentUnlit("WardenVfx_AscensionBarrierMat", new Color(0.30f, 0.92f, 0.86f, 0.34f), 20);
        _orbCoreMat = CreateTransparentUnlit("WardenVfx_OrbCoreMat", new Color(1.00f, 0.98f, 0.88f, 1.00f), 22);
        _orbShellMat = CreateTransparentUnlit("WardenVfx_OrbShellMat", new Color(0.36f, 0.94f, 1.00f, 0.52f), 24);
        _orbArcMat = CreateTransparentUnlit("WardenVfx_OrbArcMat", new Color(0.76f, 0.98f, 1.00f, 0.95f), 26);
        _tetherMat = CreateTransparentUnlit("WardenVfx_OrbTetherMat", new Color(0.45f, 0.96f, 1.00f, 0.80f), 18);
        _detonationMat = CreateTransparentUnlit("WardenVfx_DetonationMat", new Color(1.00f, 0.80f, 0.45f, 0.72f), 28);
        _quakeSlabMat = CreateTransparentUnlit("WardenVfx_QuakeSlabMat", new Color(0.62f, 0.98f, 0.90f, 0.88f), 15);
    }

    private void BuildObjects()
    {
        _shardSpikes = new Transform[MaxShardSpikes];
        for (int i = 0; i < MaxShardSpikes; i++) { _shardSpikes[i] = CreateMeshObj("ShardChargeSpike_" + i.ToString(), _root, _spikeMesh, _shardSpikeMat); }
        _quakeSlabs = new Transform[MaxQuakeSlabs];
        for (int i = 0; i < MaxQuakeSlabs; i++) { _quakeSlabs[i] = CreateMeshObj("QuakeRuptureSlab_" + i.ToString(), _root, _spikeMesh, _quakeSlabMat); }
        _shardWaveRing = CreateMeshObj("ShardWaveBurstRing", _root, _ringMesh, _shardWaveMat);
        _cavalryLane = BossVfxMaterialUtility.CreateVfxPrimitive("CavalryLaneTelegraph", PrimitiveType.Quad, _root, _cavalryLaneMat);
        _cavalryCleave = CreateMeshObj("CavalryCleaveArc", _root, _crescentMesh, _cavalryCleaveMat);
        _ascensionBarrier = BossVfxMaterialUtility.CreateVfxPrimitive("AscensionBarrierDome", PrimitiveType.Sphere, _root, _barrierMat);

        GameObject orbObj = new GameObject("FinalMeasureEnergyOrb");
        orbObj.transform.SetParent(_root, false);
        _orbRoot = orbObj.transform;
        _orbCore = BossVfxMaterialUtility.CreateVfxPrimitive("OrbPlasmaCore", PrimitiveType.Sphere, _orbRoot, _orbCoreMat);
        _orbOuterShell = BossVfxMaterialUtility.CreateVfxPrimitive("OrbUnstableShell", PrimitiveType.Sphere, _orbRoot, _orbShellMat);

        _orbArcs = new Transform[OrbArcCount];
        for (int i = 0; i < OrbArcCount; i++) { _orbArcs[i] = CreateMeshObj("OrbCracklingArc_" + i.ToString(), _orbRoot, _spikeMesh, _orbArcMat); }

        GameObject lightObj = new GameObject("OrbEnergyLight");
        lightObj.transform.SetParent(_orbRoot, false);
        _orbLight = lightObj.AddComponent<Light>();
        _orbLight.type = LightType.Point;
        _orbLight.range = 14f;
        _orbLight.intensity = 6f;

        _tetherBeams = new Transform[MaxTetherCount];
        for (int i = 0; i < MaxTetherCount; i++) { _tetherBeams[i] = BossVfxMaterialUtility.CreateVfxPrimitive("OrbMirrorTether_" + i.ToString(), PrimitiveType.Cylinder, _root, _tetherMat); }
        _detonationSphere = BossVfxMaterialUtility.CreateVfxPrimitive("FinalMeasureDetonation", PrimitiveType.Sphere, _root, _detonationMat);
    }

    private static Material CreateTransparentUnlit(string matName, Color color, int queueOffset)
    {
        Material mat = new Material(BossVfxMaterialUtility.FindUnlitShader(true));
        mat.name = matName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, queueOffset);
        BossVfxMaterialUtility.SetPrimaryColor(mat, color);
        return mat;
    }

    private static Transform CreateMeshObj(string name, Transform parent, Mesh mesh, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return obj.transform;
    }

    private static Mesh BuildArcBandMesh(string name, float innerR, float outerR, float arcDeg, int segments)
    {
        Vector3[] verts = new Vector3[(segments + 1) * 2];
        int[] tris = new int[segments * 6];
        float startDeg = -arcDeg * 0.5f;
        for (int i = 0; i <= segments; i++)
        {
            float rad = (startDeg + ((arcDeg * i) / segments)) * Mathf.Deg2Rad;
            float s = Mathf.Sin(rad);
            float c = Mathf.Cos(rad);
            verts[i * 2] = new Vector3(s * innerR, 0f, c * innerR);
            verts[(i * 2) + 1] = new Vector3(s * outerR, 0f, c * outerR);
        }
        for (int i = 0; i < segments; i++)
        {
            int vi = i * 2;
            int ti = i * 6;
            tris[ti] = vi; tris[ti + 1] = vi + 1; tris[ti + 2] = vi + 3;
            tris[ti + 3] = vi; tris[ti + 4] = vi + 3; tris[ti + 5] = vi + 2;
        }
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void DestroyRuntimeAsset(Object asset)
    {
        if (asset == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(asset); }
        else { Object.DestroyImmediate(asset); }
    }
}
