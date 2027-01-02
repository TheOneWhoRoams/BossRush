using UnityEngine;
using UnityEngine.Rendering;

public class WardenAscensionSetpieceRig : MonoBehaviour
{
    public const int PlatformCount = 7;
    public const float OrbitRadius = 6.2f;
    public const float OrbHeightAboveFloor = 7.65f;
    public const float OrbColliderRadius = 1.45f;
    public const float DefaultOrbHealth = 45.0f;

    private const float Platform5OrbitRadius = 5.45f;
    private const float TopPlatformOrbitRadius = 4.25f;
    private const float PlatformWidth = 3.2f;
    private const float PlatformThickness = 0.36f;
    private const float PlatformDepth = 3.2f;
    private const float FirstPlatformHeight = 0.90f;
    private const float PlatformHeightStep = 0.92f;
    private const float PlatformAngleStepDeg = 40.0f;
    private const float StartAngleSideOffsetDeg = 18.0f;
    private const float PlatformRiseOffsetY = 0.80f;

    private GameObject _rigRootObject;
    private Transform _rigRoot;
    private Transform[] _platformRoots;
    private BoxCollider[] _platformColliders;
    private Vector3[] _platformTargetPositions;
    private Transform _orbRoot;
    private Transform _sigilRingOuter;
    private Transform _sigilRingInner;
    private Light _orbLight;
    private WardenAscensionOrbTarget _orbTarget;
    private Transform _pillarOuter;
    private Transform _pillarInner;
    private Mesh[] _ownedMeshes;
    private Material[] _ownedMaterials;

    private Vector3 _arenaCenterWorld;
    private float _floorY;
    private Vector3 _orbWorldPosition;
    private bool _isBuilt;

    public WardenAscensionOrbTarget OrbTarget { get { return _orbTarget; } }
    public Vector3 OrbWorldPosition { get { return _orbWorldPosition; } }

    public static WardenAscensionSetpieceRig GetOrCreateFor(WardenCombatController owner)
    {
        if (owner == null) { return null; }
        WardenAscensionSetpieceRig rig = owner.GetComponent<WardenAscensionSetpieceRig>();
        if (rig == null) { rig = owner.gameObject.AddComponent<WardenAscensionSetpieceRig>(); }
        rig.EnsureBuilt();
        return rig;
    }

    public void EnsureBuilt()
    {
        if (_isBuilt == true && _rigRootObject != null) { return; }
        Dispose();
        _rigRootObject = new GameObject("WardenAscensionRig");
        _rigRoot = _rigRootObject.transform;
        BuildAssets();
        BuildPlatforms();
        BuildHolyOrb();
        _pillarOuter = BossVfxMaterialUtility.CreateVfxPrimitive("LightPillarOuter", PrimitiveType.Cylinder, _rigRoot, _ownedMaterials[6]);
        _pillarInner = BossVfxMaterialUtility.CreateVfxPrimitive("LightPillarInner", PrimitiveType.Cylinder, _rigRoot, _ownedMaterials[7]);
        HideAll();
        _isBuilt = true;
    }

    public void BeginSetpiece(Vector3 arenaCenterWorld, float floorY, Vector3 playerWorldPos, float orbMaxHealth)
    {
        EnsureBuilt();
        _arenaCenterWorld = new Vector3(arenaCenterWorld.x, floorY, arenaCenterWorld.z);
        _floorY = floorY;
        _orbWorldPosition = _arenaCenterWorld + (Vector3.up * OrbHeightAboveFloor);
        PositionSpiralPlatforms(playerWorldPos);

        if (_orbRoot != null)
        {
            _orbRoot.position = _orbWorldPosition;
            _orbRoot.localScale = Vector3.one;
            _orbRoot.gameObject.SetActive(true);
        }
        if (_orbTarget != null)
        {
            _orbTarget.ResetOrb(orbMaxHealth);
            _orbTarget.SetInteractable(true);
        }
        if (_rigRootObject != null) { _rigRootObject.SetActive(true); }
        UpdateSetpieceVisuals(0f, 0f, 0f, true);
    }

    public void UpdateSetpieceVisuals(float reveal01, float raceProgress01, float elapsedSec, bool orbVisible)
    {
        if (_isBuilt == false || _rigRootObject == null) { return; }
        float reveal = Mathf.Clamp01(reveal01);
        float progress = Mathf.Clamp01(raceProgress01);
        UpdatePlatformsRise(reveal);
        UpdateOrbAndSigils(reveal, progress, elapsedSec, orbVisible);
        UpdateLightPillar(reveal, progress, elapsedSec, orbVisible);
    }

    public void UpdateDissolveOut(float dissolve01)
    {
        if (_isBuilt == false || _rigRootObject == null) { return; }
        float t = Mathf.Clamp01(dissolve01);
        float remaining = 1.0f - t;
        float smooth = remaining * remaining;
        for (int i = 0; i < PlatformCount; i++)
        {
            if (_platformColliders[i] != null) { _platformColliders[i].enabled = false; }
            Transform plat = _platformRoots[i];
            if (plat != null)
            {
                Vector3 target = _platformTargetPositions[i];
                plat.position = new Vector3(target.x, target.y - (t * 0.65f), target.z);
                float xzScale = Mathf.Max(0.01f, smooth);
                plat.localScale = new Vector3(xzScale, Mathf.Max(0.01f, remaining), xzScale);
            }
        }
        if (_orbRoot != null && _orbRoot.gameObject.activeSelf == true)
        {
            float orbScale = Mathf.Max(0.01f, smooth);
            _orbRoot.localScale = new Vector3(orbScale, orbScale, orbScale);
            if (_orbLight != null) { _orbLight.intensity = 5.5f * smooth; }
        }
        UpdateLightPillar(smooth, 0f, 0f, smooth > 0.02f);
    }

    public void HideOrbImmediate()
    {
        if (_orbTarget != null) { _orbTarget.SetInteractable(false); }
        if (_orbRoot != null) { _orbRoot.gameObject.SetActive(false); }
    }

    public void HideAll()
    {
        if (_platformColliders != null)
        {
            for (int i = 0; i < _platformColliders.Length; i++)
            {
                if (_platformColliders[i] != null) { _platformColliders[i].enabled = false; }
            }
        }
        HideOrbImmediate();
        if (_pillarOuter != null) { _pillarOuter.gameObject.SetActive(false); }
        if (_pillarInner != null) { _pillarInner.gameObject.SetActive(false); }
        if (_rigRootObject != null) { _rigRootObject.SetActive(false); }
    }

    public void Dispose()
    {
        if (_ownedMeshes != null)
        {
            for (int i = 0; i < _ownedMeshes.Length; i++) { DestroyRuntimeAsset(_ownedMeshes[i]); }
            _ownedMeshes = null;
        }
        if (_ownedMaterials != null)
        {
            for (int i = 0; i < _ownedMaterials.Length; i++)
            {
                Material mat = _ownedMaterials[i];
                BossVfxMaterialUtility.DestroyMaterial(ref mat);
            }
            _ownedMaterials = null;
        }
        if (_rigRootObject != null)
        {
            DestroyRuntimeAsset(_rigRootObject);
            _rigRootObject = null;
            _rigRoot = null;
        }
        _orbTarget = null;
        _isBuilt = false;
    }

    private void OnDestroy() { Dispose(); }

    private void BuildAssets()
    {
        _ownedMeshes = new Mesh[6];
        _ownedMeshes[0] = WardenMeshMath.BuildBeveledSlab("Ascension_PlatformSlab", PlatformWidth, PlatformThickness, PlatformDepth, 0.08f);
        _ownedMeshes[1] = WardenMeshMath.BuildBeveledSlab("Ascension_PlatformRim", PlatformWidth + 0.16f, 0.11f, PlatformDepth + 0.16f, 0.03f);
        _ownedMeshes[2] = WardenAttackVfxPool.BuildFlatRingMesh("Ascension_PlatformInlay", 0.92f, 1.24f, 24);
        _ownedMeshes[3] = WardenAttackVfxPool.BuildFlatRingMesh("Ascension_OrbSigilOuter", 1.48f, 1.76f, 32);
        _ownedMeshes[4] = WardenAttackVfxPool.BuildFlatRingMesh("Ascension_OrbSigilInner", 1.08f, 1.28f, 28);
        _ownedMeshes[5] = WardenMeshMath.BuildTaperedSpike("Ascension_SigilSpoke", 0.12f, 0.06f, 0.52f, 0f);

        // Materials: 0=Jade, 1=Gold, 2=Inlay, 3=OrbCore, 4=OrbAura, 5=Sigil, 6=PillarOuter, 7=PillarInner
        _ownedMaterials = new Material[8];
        _ownedMaterials[0] = CreateLitMat("Ascension_PlatformJadeMat", new Color(0.14f, 0.56f, 0.44f, 1f), 0.35f, 0.05f, 0.78f);
        _ownedMaterials[1] = CreateLitMat("Ascension_PlatformGoldMat", new Color(0.96f, 0.78f, 0.32f, 1f), 0.65f, 0.78f, 0.82f);
        _ownedMaterials[2] = CreateTransparentUnlit("Ascension_PlatformInlayMat", new Color(1.00f, 0.88f, 0.44f, 0.85f), 10);
        _ownedMaterials[3] = CreateTransparentUnlit("Ascension_OrbCoreMat", new Color(1.00f, 0.97f, 0.76f, 1.00f), 22);
        _ownedMaterials[4] = CreateTransparentUnlit("Ascension_OrbAuraMat", new Color(1.00f, 0.80f, 0.28f, 0.46f), 24);
        _ownedMaterials[5] = CreateTransparentUnlit("Ascension_OrbSigilMat", new Color(1.00f, 0.86f, 0.36f, 0.92f), 26);
        _ownedMaterials[6] = CreateTransparentUnlit("Ascension_PillarOuterMat", new Color(1.00f, 0.82f, 0.32f, 0.22f), 12);
        _ownedMaterials[7] = CreateTransparentUnlit("Ascension_PillarInnerMat", new Color(1.00f, 0.96f, 0.74f, 0.42f), 14);
    }

    private void BuildPlatforms()
    {
        _platformRoots = new Transform[PlatformCount];
        _platformColliders = new BoxCollider[PlatformCount];
        _platformTargetPositions = new Vector3[PlatformCount];
        for (int i = 0; i < PlatformCount; i++)
        {
            GameObject platObj = new GameObject("AscensionPlatform_" + i.ToString());
            platObj.layer = 0;
            platObj.transform.SetParent(_rigRoot, false);
            BoxCollider box = platObj.AddComponent<BoxCollider>();
            box.size = new Vector3(PlatformWidth, PlatformThickness, PlatformDepth);
            box.center = new Vector3(0f, -PlatformThickness * 0.5f, 0f);
            box.isTrigger = false;

            CreateMeshChild("CrystalSlab", platObj.transform, _ownedMeshes[0], _ownedMaterials[0], 0).transform.localPosition = new Vector3(0f, -PlatformThickness * 0.5f, 0f);
            CreateMeshChild("GoldBorder", platObj.transform, _ownedMeshes[1], _ownedMaterials[1], 0).transform.localPosition = new Vector3(0f, -0.09f, 0f);
            CreateMeshChild("TopRuneInlay", platObj.transform, _ownedMeshes[2], _ownedMaterials[2], 0).transform.localPosition = new Vector3(0f, 0.015f, 0f);
            _platformRoots[i] = platObj.transform;
            _platformColliders[i] = box;
        }
    }

    private void BuildHolyOrb()
    {
        int enemyLayer = LayerMask.NameToLayer("enemy");
        if (enemyLayer < 0) { enemyLayer = 6; }
        GameObject orbObj = new GameObject("HolyEnergyOrb");
        orbObj.layer = enemyLayer;
        orbObj.transform.SetParent(_rigRoot, false);
        _orbRoot = orbObj.transform;

        SphereCollider sphereCol = orbObj.AddComponent<SphereCollider>();
        sphereCol.radius = OrbColliderRadius;
        sphereCol.isTrigger = false;

        GameObject visualObj = new GameObject("OrbVisualRoot");
        visualObj.layer = enemyLayer;
        visualObj.transform.SetParent(_orbRoot, false);
        Transform visualRoot = visualObj.transform;

        Transform coreSphere = BossVfxMaterialUtility.CreateVfxPrimitive("OrbCoreSphere", PrimitiveType.Sphere, visualRoot, _ownedMaterials[3]);
        coreSphere.gameObject.layer = enemyLayer;
        coreSphere.localScale = new Vector3(1.36f, 1.36f, 1.36f);
        Transform auraSphere = BossVfxMaterialUtility.CreateVfxPrimitive("OrbAuraShell", PrimitiveType.Sphere, visualRoot, _ownedMaterials[4]);
        auraSphere.gameObject.layer = enemyLayer;
        auraSphere.localScale = new Vector3(2.15f, 2.15f, 2.15f);

        _sigilRingOuter = BuildSigilRing("SigilRingOuter", visualRoot, _ownedMeshes[3], 1.66f, 4, enemyLayer);
        _sigilRingInner = BuildSigilRing("SigilRingInner", visualRoot, _ownedMeshes[4], 1.20f, 4, enemyLayer);

        GameObject lightObj = new GameObject("HolyOrbLight");
        lightObj.transform.SetParent(visualRoot, false);
        _orbLight = lightObj.AddComponent<Light>();
        _orbLight.type = LightType.Point;
        _orbLight.color = new Color(1.00f, 0.86f, 0.44f, 1.00f);
        _orbLight.range = 16.5f;
        _orbLight.intensity = 5.5f;

        _orbTarget = orbObj.AddComponent<WardenAscensionOrbTarget>();
        _orbTarget.ConfigureVisuals(
            visualRoot, _ownedMaterials[3], _ownedMaterials[4], _orbLight,
            new Color(1.00f, 0.97f, 0.76f, 1.00f), new Color(1.00f, 0.80f, 0.28f, 0.46f), 5.5f, sphereCol
        );
    }

    private Transform BuildSigilRing(string ringName, Transform parent, Mesh ringMesh, float spokeRadius, int spokeCount, int layer)
    {
        Transform ringTransform = CreateMeshChild(ringName, parent, ringMesh, _ownedMaterials[5], layer).transform;
        for (int i = 0; i < spokeCount; i++)
        {
            float rad = ((360f / spokeCount) * i) * Mathf.Deg2Rad;
            Vector3 radialDir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            Transform spoke = CreateMeshChild("Spoke_" + i.ToString(), ringTransform, _ownedMeshes[5], _ownedMaterials[5], layer).transform;
            spoke.localPosition = radialDir * spokeRadius;
            spoke.localRotation = Quaternion.FromToRotation(Vector3.up, radialDir);
        }
        return ringTransform;
    }

    private void PositionSpiralPlatforms(Vector3 playerWorldPos)
    {
        Vector3 playerOffset = playerWorldPos - _arenaCenterWorld;
        playerOffset.y = 0f;
        float startAngleDeg = StartAngleSideOffsetDeg;
        if (playerOffset.sqrMagnitude >= 0.01f)
        {
            startAngleDeg = (Mathf.Atan2(playerOffset.x, playerOffset.z) * Mathf.Rad2Deg) + StartAngleSideOffsetDeg;
        }
        for (int i = 0; i < PlatformCount; i++)
        {
            float radius = OrbitRadius;
            if (i == PlatformCount - 2) { radius = Platform5OrbitRadius; }
            else if (i == PlatformCount - 1) { radius = TopPlatformOrbitRadius; }

            float angleRad = (startAngleDeg + (PlatformAngleStepDeg * i)) * Mathf.Deg2Rad;
            float topY = _floorY + FirstPlatformHeight + (PlatformHeightStep * i);
            Vector3 pos = new Vector3(_arenaCenterWorld.x + (Mathf.Sin(angleRad) * radius), topY, _arenaCenterWorld.z + (Mathf.Cos(angleRad) * radius));
            _platformTargetPositions[i] = pos;

            Transform plat = _platformRoots[i];
            Vector3 inward = new Vector3(_arenaCenterWorld.x - pos.x, 0f, _arenaCenterWorld.z - pos.z);
            if (inward.sqrMagnitude < 0.001f) { inward = Vector3.forward; }
            plat.rotation = Quaternion.LookRotation(inward.normalized, Vector3.up);
            plat.position = new Vector3(pos.x, pos.y - PlatformRiseOffsetY, pos.z);
            plat.localScale = new Vector3(0.05f, 0.05f, 0.05f);
        }
    }

    private void UpdatePlatformsRise(float reveal01)
    {
        for (int i = 0; i < PlatformCount; i++)
        {
            float delay = i * 0.055f;
            float localT = Mathf.Clamp01((reveal01 - delay) / Mathf.Max(0.15f, 1.0f - (delay * 1.1f)));
            float inv = 1.0f - localT;
            float eased = 1.0f - (inv * inv * inv);
            Transform plat = _platformRoots[i];
            Vector3 target = _platformTargetPositions[i];
            plat.position = new Vector3(target.x, Mathf.Lerp(target.y - PlatformRiseOffsetY, target.y, eased), target.z);
            float scaleVal = Mathf.Lerp(0.12f, 1.0f, eased);
            plat.localScale = new Vector3(scaleVal, scaleVal, scaleVal);
            if (_platformColliders[i] != null)
            {
                bool enableCollider = localT >= 0.25f;
                if (_platformColliders[i].enabled != enableCollider) { _platformColliders[i].enabled = enableCollider; }
            }
        }
    }

    private void UpdateOrbAndSigils(float reveal01, float raceProgress01, float elapsedSec, bool orbVisible)
    {
        if (_orbRoot == null) { return; }
        if (_orbRoot.gameObject.activeSelf != orbVisible) { _orbRoot.gameObject.SetActive(orbVisible); }
        if (orbVisible == false) { return; }
        float scale = Mathf.Lerp(0.10f, 1.0f, reveal01);
        _orbRoot.localScale = new Vector3(scale, scale, scale);
        float spinMult = 1.0f + (raceProgress01 * 1.65f);
        if (_sigilRingOuter != null) { _sigilRingOuter.localRotation = Quaternion.Euler(22f, elapsedSec * 68f * spinMult, 14f); }
        if (_sigilRingInner != null) { _sigilRingInner.localRotation = Quaternion.Euler(-34f, -elapsedSec * 104f * spinMult, 28f); }
    }

    private void UpdateLightPillar(float visibility01, float raceProgress01, float elapsedSec, bool visible)
    {
        if (_pillarOuter == null || _pillarInner == null || _ownedMaterials == null) { return; }
        if (_pillarOuter.gameObject.activeSelf != visible) { _pillarOuter.gameObject.SetActive(visible); }
        if (_pillarInner.gameObject.activeSelf != visible) { _pillarInner.gameObject.SetActive(visible); }
        if (visible == false) { return; }
        float v = Mathf.Clamp01(visibility01);
        float pulse = 0.88f + (0.12f * Mathf.Sin(elapsedSec * 5.2f));
        Vector3 floorPoint = new Vector3(_arenaCenterWorld.x, _floorY, _arenaCenterWorld.z);
        WardenAttackVfxPool.AlignCylinderBetween(_pillarOuter, floorPoint, _orbWorldPosition, Mathf.Max(0.05f, Mathf.Lerp(3.35f, 2.55f, raceProgress01) * v * pulse));
        WardenAttackVfxPool.AlignCylinderBetween(_pillarInner, floorPoint, _orbWorldPosition, Mathf.Max(0.05f, Mathf.Lerp(1.30f, 1.65f, raceProgress01) * v * pulse));
        BossVfxMaterialUtility.SetPrimaryColor(_ownedMaterials[6], new Color(1.00f, 0.82f, 0.32f, (0.20f + (0.14f * raceProgress01)) * v));
        BossVfxMaterialUtility.SetPrimaryColor(_ownedMaterials[7], new Color(1.00f, 0.96f, 0.74f, (0.36f + (0.22f * raceProgress01)) * v));
    }

    private static Material CreateLitMat(string matName, Color col, float emission, float metallic, float smoothness)
    {
        Material mat = new Material(BossVfxMaterialUtility.FindLitShader());
        mat.name = matName;
        mat.EnableKeyword("_EMISSION");
        BossVfxMaterialUtility.SetColorAndEmission(mat, col, emission);
        if (mat.HasProperty("_Metallic") == true) { mat.SetFloat("_Metallic", metallic); }
        if (mat.HasProperty("_Smoothness") == true) { mat.SetFloat("_Smoothness", smoothness); }
        return mat;
    }

    private static Material CreateTransparentUnlit(string matName, Color color, int queueOffset)
    {
        Material mat = new Material(BossVfxMaterialUtility.FindUnlitShader(true));
        mat.name = matName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, queueOffset);
        BossVfxMaterialUtility.SetPrimaryColor(mat, color);
        return mat;
    }

    private static GameObject CreateMeshChild(string objName, Transform parent, Mesh mesh, Material mat, int layer)
    {
        GameObject obj = new GameObject(objName);
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return obj;
    }

    private static void DestroyRuntimeAsset(Object asset)
    {
        if (asset == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(asset); }
        else { Object.DestroyImmediate(asset); }
    }
}
