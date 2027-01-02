using UnityEngine;
using UnityEngine.Rendering;

public class WardenAttackVfxPool
{
    private const int MaxLaserSegments = 12;

    private Transform _root;
    private WardenSpecialVfxHelper _specialHelper;

    private Mesh _javelinMesh;
    private Mesh _spearMesh;
    private Mesh _sweepDiscMesh;
    private Mesh _sweepRingMesh;

    private Material _laserTelegraphMat;
    private Material _laserBeamCoreMat;
    private Material _laserBeamOuterMat;
    private Material _javelinGlintMat;
    private Material _javelinProjMat;
    private Material _spearThrustMat;
    private Material _sweepTelegraphMat;
    private Material _sweepWaveMat;
    private Material _thrownSpearMat;

    private Transform[] _laserTelegraphs;
    private Transform[] _laserBeamCores;
    private Transform[] _laserBeamOuters;
    private Transform _javelinGlint;
    private Transform _javelinProjectile;
    private Transform _spearThrust;
    private Transform _sweepTelegraph;
    private Transform _sweepWave;
    private Transform _thrownSpear;
    private bool _isInitialized;

    public void Initialize(Transform ownerRoot)
    {
        if (_isInitialized == true) { return; }
        GameObject rootObj = new GameObject("WardenAttackVfxPoolRoot");
        if (ownerRoot != null) { rootObj.transform.SetParent(ownerRoot.parent, false); }
        _root = rootObj.transform;

        BuildMeshes();
        BuildMaterials();
        BuildCoreObjects();
        _specialHelper = new WardenSpecialVfxHelper();
        _specialHelper.Initialize(_root);
        HideAll();
        _isInitialized = true;
    }

    public void HideAll()
    {
        HideLaser();
        HideJavelin();
        HideSpearEffects();
        if (_specialHelper != null) { _specialHelper.HideAll(); }
    }

    public void Dispose()
    {
        if (_specialHelper != null) { _specialHelper.Dispose(); _specialHelper = null; }
        DestroyRuntimeAsset(_javelinMesh); DestroyRuntimeAsset(_spearMesh);
        DestroyRuntimeAsset(_sweepDiscMesh); DestroyRuntimeAsset(_sweepRingMesh);
        BossVfxMaterialUtility.DestroyMaterial(ref _laserTelegraphMat); BossVfxMaterialUtility.DestroyMaterial(ref _laserBeamCoreMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _laserBeamOuterMat); BossVfxMaterialUtility.DestroyMaterial(ref _javelinGlintMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _javelinProjMat); BossVfxMaterialUtility.DestroyMaterial(ref _spearThrustMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _sweepTelegraphMat); BossVfxMaterialUtility.DestroyMaterial(ref _sweepWaveMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _thrownSpearMat);
        if (_root != null) { DestroyRuntimeAsset(_root.gameObject); _root = null; }
        _isInitialized = false;
    }

    public void SetLaserTelegraphSegments(Vector3[] points, int pointCount, float width, float pulse01)
    {
        if (_laserTelegraphs == null) { return; }
        int segCount = ComputeSegmentCount(points, pointCount);
        float p = Mathf.Clamp01(pulse01);
        float corridorWidth = Mathf.Max(0.15f, width);
        Color col = Color.Lerp(new Color(0.28f, 0.90f, 1.00f, 0.28f), new Color(1.00f, 0.44f, 0.22f, 0.68f), p);
        BossVfxMaterialUtility.SetPrimaryColor(_laserTelegraphMat, col);

        for (int i = 0; i < MaxLaserSegments; i++)
        {
            bool active = i < segCount;
            if (_laserTelegraphs[i].gameObject.activeSelf != active) { _laserTelegraphs[i].gameObject.SetActive(active); }
            if (active == true) { AlignFloorCorridorBetween(_laserTelegraphs[i], points[i], points[i + 1], corridorWidth); }
        }
    }

    public void SetLaserBeamSegments(Vector3[] points, int pointCount, float radius)
    {
        if (_laserBeamCores == null || _laserBeamOuters == null) { return; }
        int segCount = ComputeSegmentCount(points, pointCount);
        float coreDiam = Mathf.Max(0.06f, radius * 1.15f);
        float outerDiam = Mathf.Max(0.12f, radius * 2.20f);

        for (int i = 0; i < MaxLaserSegments; i++)
        {
            bool active = i < segCount;
            if (_laserBeamCores[i].gameObject.activeSelf != active) { _laserBeamCores[i].gameObject.SetActive(active); }
            if (_laserBeamOuters[i].gameObject.activeSelf != active) { _laserBeamOuters[i].gameObject.SetActive(active); }
            if (active == true)
            {
                AlignCylinderBetween(_laserBeamCores[i], points[i], points[i + 1], coreDiam);
                AlignCylinderBetween(_laserBeamOuters[i], points[i], points[i + 1], outerDiam);
            }
        }
    }

    public void HideLaser()
    {
        if (_laserTelegraphs == null) { return; }
        for (int i = 0; i < MaxLaserSegments; i++)
        {
            if (_laserTelegraphs[i] != null) { _laserTelegraphs[i].gameObject.SetActive(false); }
            if (_laserBeamCores[i] != null) { _laserBeamCores[i].gameObject.SetActive(false); }
            if (_laserBeamOuters[i] != null) { _laserBeamOuters[i].gameObject.SetActive(false); }
        }
    }

    public void SetJavelinGlint(Vector3 worldPos, float scale, bool visible)
    {
        if (_javelinGlint == null) { return; }
        if (_javelinGlint.gameObject.activeSelf != visible) { _javelinGlint.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        float s = Mathf.Max(0.1f, scale);
        _javelinGlint.position = worldPos;
        _javelinGlint.localScale = new Vector3(s, s, s);
    }

    public void SetJavelinProjectile(Vector3 worldPos, Vector3 direction, bool visible)
    {
        OrientProjectile(_javelinProjectile, worldPos, direction, visible);
    }

    public void HideJavelin()
    {
        if (_javelinGlint != null) { _javelinGlint.gameObject.SetActive(false); }
        if (_javelinProjectile != null) { _javelinProjectile.gameObject.SetActive(false); }
    }

    public void SetSpearThrust(Vector3 origin, Vector3 direction, float length, float alpha, bool visible)
    {
        if (_spearThrust == null) { return; }
        if (_spearThrust.gameObject.activeSelf != visible) { _spearThrust.gameObject.SetActive(visible); }
        if (visible == false) { return; }

        Vector3 dir = direction;
        if (dir.sqrMagnitude < 0.0001f) { dir = Vector3.forward; }
        else { dir = dir.normalized; }
        AlignCylinderBetween(_spearThrust, origin, origin + (dir * Mathf.Max(0.5f, length)), 0.42f);
        BossVfxMaterialUtility.SetPrimaryColor(_spearThrustMat, new Color(0.58f, 0.98f, 1.00f, Mathf.Clamp01(alpha) * 0.85f));
    }

    public void SetSweepKickTelegraph(Vector3 center, float floorY, float radius, float fill01, bool visible)
    {
        if (_sweepTelegraph == null) { return; }
        if (_sweepTelegraph.gameObject.activeSelf != visible) { _sweepTelegraph.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        float f = Mathf.Clamp01(fill01);
        float r = Mathf.Max(0.3f, radius) * Mathf.Lerp(0.35f, 1.0f, f);
        _sweepTelegraph.position = new Vector3(center.x, floorY + 0.06f, center.z);
        _sweepTelegraph.localScale = new Vector3(r, 1f, r);
        BossVfxMaterialUtility.SetPrimaryColor(_sweepTelegraphMat, Color.Lerp(new Color(0.28f, 0.90f, 0.95f, 0.22f), new Color(1.00f, 0.46f, 0.22f, 0.52f), f));
    }

    public void SetSweepKickWave(Vector3 center, float floorY, float radius, float alpha, bool visible)
    {
        if (_sweepWave == null) { return; }
        if (_sweepWave.gameObject.activeSelf != visible) { _sweepWave.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        float r = Mathf.Max(0.3f, radius);
        _sweepWave.position = new Vector3(center.x, floorY + 0.12f, center.z);
        _sweepWave.localScale = new Vector3(r, 1f, r);
        BossVfxMaterialUtility.SetPrimaryColor(_sweepWaveMat, new Color(0.62f, 0.98f, 1.00f, Mathf.Clamp01(alpha) * 0.86f));
    }

    public void SetThrownSpear(Vector3 worldPos, Vector3 direction, bool visible)
    {
        OrientProjectile(_thrownSpear, worldPos, direction, visible);
    }

    public void SetQuakeRuptureRing(Vector3 center, float floorY, float radius, float erupt01, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetQuakeRuptureRing(center, floorY, radius, erupt01, visible); }
    }

    public void HideSpearEffects()
    {
        if (_spearThrust != null) { _spearThrust.gameObject.SetActive(false); }
        if (_sweepTelegraph != null) { _sweepTelegraph.gameObject.SetActive(false); }
        if (_sweepWave != null) { _sweepWave.gameObject.SetActive(false); }
        if (_thrownSpear != null) { _thrownSpear.gameObject.SetActive(false); }
        if (_specialHelper != null) { _specialHelper.HideQuakeRupture(); }
    }

    public void SetShardChargeSpikes(Vector3 center, int activeSpikeCount, float charge01, float spinDeg)
    {
        if (_specialHelper != null) { _specialHelper.SetShardChargeSpikes(center, activeSpikeCount, charge01, spinDeg); }
    }

    public void SetShardWaveBurst(Vector3 center, float floorY, float radius, float alpha, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetShardWaveBurst(center, floorY, radius, alpha, visible); }
    }

    public void HideShardAssault() { if (_specialHelper != null) { _specialHelper.HideShardAssault(); } }

    public void SetCavalryLaneTelegraph(Vector3 startPos, Vector3 direction, float length, float width, float floorY, float pulse01, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetCavalryLaneTelegraph(startPos, direction, length, width, floorY, pulse01, visible); }
    }

    public void SetCavalryCleaveArc(Vector3 center, Vector3 forward, float radius, float alpha, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetCavalryCleaveArc(center, forward, radius, alpha, visible); }
    }

    public void HideCavalry() { if (_specialHelper != null) { _specialHelper.HideCavalry(); } }

    public void SetAscensionBarrier(Vector3 center, float radius, float pulse01, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetAscensionBarrier(center, radius, pulse01, visible); }
    }

    public void SetEnergyOrb(Vector3 worldPos, float radius, float charge01, float timeSec, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetEnergyOrb(worldPos, radius, charge01, timeSec, visible); }
    }

    public void SetEnergyOrbTethers(Vector3 orbPos, Vector3[] mirrorPositions, int mirrorCount, float charge01, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetEnergyOrbTethers(orbPos, mirrorPositions, mirrorCount, charge01, visible); }
    }

    public void SetFinalMeasureDetonation(Vector3 center, float radius, float alpha, bool visible)
    {
        if (_specialHelper != null) { _specialHelper.SetFinalMeasureDetonation(center, radius, alpha, visible); }
    }

    public void HideFinalMeasure() { if (_specialHelper != null) { _specialHelper.HideFinalMeasure(); } }

    public static void AlignFloorCorridorBetween(Transform strip, Vector3 a, Vector3 b, float corridorWidth)
    {
        Vector3 delta = new Vector3(b.x - a.x, 0f, b.z - a.z);
        float dist = delta.magnitude;
        if (dist < 0.01f) { strip.position = a; strip.localScale = new Vector3(corridorWidth, 0.06f, 0.01f); return; }
        Vector3 mid = (a + b) * 0.5f;
        strip.position = new Vector3(mid.x, 0.11f, mid.z);
        strip.rotation = Quaternion.LookRotation(delta / dist, Vector3.up);
        strip.localScale = new Vector3(corridorWidth, 0.08f, dist);
    }

    public static void AlignCylinderBetween(Transform cyl, Vector3 a, Vector3 b, float diameter)
    {
        Vector3 delta = b - a;
        float dist = delta.magnitude;
        if (dist < 0.001f) { cyl.position = a; cyl.localScale = new Vector3(diameter, 0.001f, diameter); return; }
        cyl.position = (a + b) * 0.5f;
        cyl.rotation = Quaternion.FromToRotation(Vector3.up, delta / dist);
        cyl.localScale = new Vector3(diameter, dist * 0.5f, diameter);
    }

    public static Mesh BuildFlatRingMesh(string name, float innerR, float outerR, int segments)
    {
        Vector3[] verts = new Vector3[(segments + 1) * 2];
        int[] tris = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float rad = (6.2831853f * i) / segments;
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

    private static int ComputeSegmentCount(Vector3[] points, int pointCount)
    {
        if (points == null || pointCount < 2) { return 0; }
        int segCount = Mathf.Min(pointCount - 1, MaxLaserSegments);
        if (segCount > points.Length - 1) { segCount = points.Length - 1; }
        return segCount;
    }

    private static void OrientProjectile(Transform proj, Vector3 worldPos, Vector3 direction, bool visible)
    {
        if (proj == null) { return; }
        if (proj.gameObject.activeSelf != visible) { proj.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        Vector3 dir = direction;
        if (dir.sqrMagnitude < 0.0001f) { dir = Vector3.forward; }
        else { dir = dir.normalized; }
        proj.position = worldPos;
        proj.rotation = Quaternion.FromToRotation(Vector3.up, dir);
    }

    private void BuildMeshes()
    {
        _javelinMesh = WardenMeshMath.BuildTaperedSpike("WardenVfx_JavelinProj", 0.24f, 0.24f, 4.4f, 0f);
        _spearMesh = WardenMeshMath.BuildTaperedSpike("WardenVfx_ThrownSpear", 0.28f, 0.24f, 4.9f, 0f);
        _sweepDiscMesh = BuildFlatRingMesh("WardenVfx_SweepDisc", 0.05f, 1.00f, 32);
        _sweepRingMesh = BuildFlatRingMesh("WardenVfx_SweepWave", 0.72f, 1.00f, 32);
    }

    private void BuildMaterials()
    {
        _laserTelegraphMat = CreateMat("WardenVfx_LaserTelegraph", new Color(0.55f, 0.96f, 1.00f, 0.45f), 10);
        _laserBeamCoreMat = CreateMat("WardenVfx_LaserCore", new Color(1.00f, 0.99f, 0.92f, 0.98f), 22);
        _laserBeamOuterMat = CreateMat("WardenVfx_LaserOuter", new Color(0.32f, 0.94f, 1.00f, 0.52f), 20);
        _javelinGlintMat = CreateMat("WardenVfx_JavGlint", new Color(1.00f, 0.95f, 0.70f, 0.95f), 24);
        _javelinProjMat = CreateMat("WardenVfx_JavProj", new Color(0.52f, 0.98f, 1.00f, 0.94f), 18);
        _spearThrustMat = CreateMat("WardenVfx_SpearThrust", new Color(0.58f, 0.98f, 1.00f, 0.80f), 16);
        _sweepTelegraphMat = CreateMat("WardenVfx_SweepTelegraph", new Color(0.30f, 0.90f, 0.95f, 0.30f), 8);
        _sweepWaveMat = CreateMat("WardenVfx_SweepWave", new Color(0.62f, 0.98f, 1.00f, 0.85f), 14);
        _thrownSpearMat = CreateMat("WardenVfx_ThrownSpear", new Color(0.70f, 0.98f, 1.00f, 0.94f), 18);
    }

    private void BuildCoreObjects()
    {
        _laserTelegraphs = new Transform[MaxLaserSegments];
        _laserBeamCores = new Transform[MaxLaserSegments];
        _laserBeamOuters = new Transform[MaxLaserSegments];
        for (int i = 0; i < MaxLaserSegments; i++)
        {
            _laserTelegraphs[i] = BossVfxMaterialUtility.CreateVfxPrimitive("LaserTelegraph_" + i.ToString(), PrimitiveType.Cube, _root, _laserTelegraphMat);
            _laserBeamCores[i] = BossVfxMaterialUtility.CreateVfxPrimitive("LaserBeamCore_" + i.ToString(), PrimitiveType.Cylinder, _root, _laserBeamCoreMat);
            _laserBeamOuters[i] = BossVfxMaterialUtility.CreateVfxPrimitive("LaserBeamOuter_" + i.ToString(), PrimitiveType.Cylinder, _root, _laserBeamOuterMat);
        }
        _javelinGlint = BossVfxMaterialUtility.CreateVfxPrimitive("JavelinGlint", PrimitiveType.Sphere, _root, _javelinGlintMat);
        _javelinProjectile = CreateMeshChild("JavelinProjectile", _root, _javelinMesh, _javelinProjMat);
        _spearThrust = BossVfxMaterialUtility.CreateVfxPrimitive("SpearThrustStreak", PrimitiveType.Cylinder, _root, _spearThrustMat);
        _sweepTelegraph = CreateMeshChild("SweepKickTelegraph", _root, _sweepDiscMesh, _sweepTelegraphMat);
        _sweepWave = CreateMeshChild("SweepKickWave", _root, _sweepRingMesh, _sweepWaveMat);
        _thrownSpear = CreateMeshChild("ThrownSpearProj", _root, _spearMesh, _thrownSpearMat);
    }

    private static Material CreateMat(string matName, Color col, int queueOffset)
    {
        Material mat = new Material(BossVfxMaterialUtility.FindUnlitShader(true));
        mat.name = matName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, queueOffset);
        BossVfxMaterialUtility.SetPrimaryColor(mat, col);
        return mat;
    }

    private static Transform CreateMeshChild(string name, Transform parent, Mesh mesh, Material mat)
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

    private static void DestroyRuntimeAsset(Object asset)
    {
        if (asset == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(asset); }
        else { Object.DestroyImmediate(asset); }
    }
}
