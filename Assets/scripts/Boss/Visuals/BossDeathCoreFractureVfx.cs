using UnityEngine;
using UnityEngine.Rendering;

public class BossDeathCoreFractureVfx
{
    public const int FractureFinCount = 16;
    public const int CrystalShardCount = 32;

    private const float ShardGravity = -18.5f;
    private const float ShardBounceDamping = 0.42f;
    private const float ShardLifetimeSeconds = 2.60f;
    private const float FlashSphereDuration = 0.16f;

    private struct CrystalShard
    {
        public Transform Transform;
        public Vector3 Velocity;
        public Vector3 AngularVelocity;
        public Vector3 BaseScale;
        public float Elapsed;
        public bool IsActive;
    }

    private GameObject _rootObj;
    private Transform _fractureParent;
    private Transform[] _fractureSeams;
    private Transform[] _fractureBranches;
    private Transform[] _fractureGlows;
    private Vector3[] _fractureBaseScales;
    private int[] _fractureStageThresholds;

    private CrystalShard[] _shards;
    private Transform _flashSphere;
    private float _flashElapsed;
    private bool _flashActive;
    private bool _shardsActive;
    private float _floorY;

    private Material _seamDarkMat;
    private Material _fractureGlowMat;
    private Material _shardPrimaryMat;
    private Material _shardAccentMat;
    private Material _flashMat;
    private Mesh _crystalShardMesh;
    private Color _stressGlowColor;

    public void Initialize(Vector3 corePosition, float coreRadius, float floorY, bool isPhase2)
    {
        Dispose();

        _floorY = floorY;
        _rootObj = new GameObject("BossDeathCoreFractureVfx");
        _rootObj.transform.position = corePosition;

        Color primaryColor = new Color(0.42f, 0.94f, 1.0f, 1f);
        Color accentColor = new Color(0.82f, 0.22f, 1.0f, 1f);
        _stressGlowColor = new Color(1.0f, 0.22f, 0.34f, 1f);
        if (isPhase2 == true)
        {
            primaryColor = new Color(1.0f, 0.24f, 0.56f, 1f);
            accentColor = new Color(0.55f, 0.96f, 1.0f, 1f);
            _stressGlowColor = new Color(1.0f, 0.92f, 0.65f, 1f);
        }

        CreateMaterials(primaryColor, accentColor);
        BuildFractureWeb(Mathf.Max(0.48f, coreRadius));
        BuildCrystalShards();
        BuildFlashSphere();
    }

    public void UpdateCoreAnchor(Vector3 coreWorldPos, Quaternion coreWorldRot, float tensionProgress)
    {
        if (_fractureParent == null) { return; }

        _fractureParent.position = coreWorldPos;
        _fractureParent.rotation = coreWorldRot;

        if (_fractureGlowMat != null)
        {
            Color hot = Color.Lerp(_stressGlowColor, new Color(1.0f, 0.72f, 0.78f, 1f), tensionProgress * 0.40f);
            float intensity = 0.85f + (tensionProgress * tensionProgress * 0.95f);
            ApplyUnlitColor(_fractureGlowMat, hot * intensity);
        }
    }

    public void SetCrackStage(int stage)
    {
        if (_fractureSeams == null || _fractureGlows == null) { return; }

        float seamWidthMult = 0.95f + (stage * 0.28f);
        float glowWidthMult = 0.20f + (stage * 0.10f);

        for (int i = 0; i < FractureFinCount; i++)
        {
            bool visible = stage >= _fractureStageThresholds[i];
            Vector3 baseScale = _fractureBaseScales[i];

            if (_fractureSeams[i] != null)
            {
                _fractureSeams[i].gameObject.SetActive(visible);
                _fractureSeams[i].localScale = new Vector3(baseScale.x * seamWidthMult, baseScale.y, baseScale.z);
            }
            if (_fractureBranches[i] != null)
            {
                _fractureBranches[i].gameObject.SetActive(visible && stage >= 2);
                _fractureBranches[i].localScale = new Vector3(baseScale.x * seamWidthMult * 0.76f, baseScale.y * 0.58f, baseScale.z);
            }
            if (_fractureGlows[i] != null)
            {
                bool showInnerGlow = visible && stage >= 3;
                _fractureGlows[i].gameObject.SetActive(showInnerGlow);
                _fractureGlows[i].localScale = new Vector3(baseScale.x * glowWidthMult, baseScale.y * 0.68f, baseScale.z * 1.06f);
            }
        }
    }

    public void TriggerShatterExplosion(Vector3 coreWorldPos)
    {
        if (_fractureParent != null) { _fractureParent.gameObject.SetActive(false); }

        if (_flashSphere != null)
        {
            _flashSphere.position = coreWorldPos;
            _flashSphere.localScale = new Vector3(0.95f, 0.95f, 0.95f);
            _flashSphere.gameObject.SetActive(true);
            _flashElapsed = 0f;
            _flashActive = true;
        }

        if (_shards == null) { return; }

        _shardsActive = true;
        uint seed = 5179u;
        for (int i = 0; i < CrystalShardCount; i++)
        {
            CrystalShard shard = _shards[i];
            if (shard.Transform == null) { continue; }

            Vector3 dir = NextSphereDirection(ref seed);
            float speed = Mathf.Lerp(5.5f, 15.5f, NextUnit(ref seed));
            Vector3 vel = dir * speed;
            vel.y = vel.y + Mathf.Lerp(1.8f, 5.4f, NextUnit(ref seed));

            shard.Transform.position = coreWorldPos + (dir * (0.18f + (NextUnit(ref seed) * 0.42f)));
            shard.Transform.rotation = Quaternion.Euler(NextUnit(ref seed) * 360f, NextUnit(ref seed) * 360f, NextUnit(ref seed) * 360f);
            shard.Transform.localScale = shard.BaseScale;
            shard.Transform.gameObject.SetActive(true);

            shard.Velocity = vel;
            shard.AngularVelocity = new Vector3(
                (NextUnit(ref seed) - 0.5f) * 920f, (NextUnit(ref seed) - 0.5f) * 920f, (NextUnit(ref seed) - 0.5f) * 920f
            );
            shard.Elapsed = 0f;
            shard.IsActive = true;
            _shards[i] = shard;
        }
    }

    public void Tick(float dt)
    {
        if (dt <= 0f) { return; }

        if (_flashActive == true && _flashSphere != null)
        {
            _flashElapsed = _flashElapsed + dt;
            float u = Mathf.Clamp01(_flashElapsed / FlashSphereDuration);
            float radius = Mathf.Lerp(0.95f, 5.4f, 1f - ((1f - u) * (1f - u)));
            _flashSphere.localScale = new Vector3(radius, radius, radius);
            if (_flashMat != null)
            {
                Color c = Color.Lerp(Color.white, new Color(0.55f, 0.96f, 1.0f, 1f), u);
                c.a = (1f - u) * (1f - u) * 0.48f;
                ApplyUnlitColor(_flashMat, c);
            }
            if (u >= 1f) { _flashActive = false; _flashSphere.gameObject.SetActive(false); }
        }

        if (_shardsActive == false || _shards == null) { return; }

        bool anyAlive = false;
        float floorLimit = _floorY + 0.08f;
        for (int i = 0; i < CrystalShardCount; i++)
        {
            CrystalShard shard = _shards[i];
            if (shard.IsActive == false || shard.Transform == null) { continue; }

            shard.Elapsed = shard.Elapsed + dt;
            if (shard.Elapsed >= ShardLifetimeSeconds)
            {
                shard.IsActive = false;
                shard.Transform.gameObject.SetActive(false);
                _shards[i] = shard;
                continue;
            }

            anyAlive = true;
            shard.Velocity = shard.Velocity + (Vector3.up * (ShardGravity * dt));
            Vector3 nextPos = shard.Transform.position + (shard.Velocity * dt);
            if (nextPos.y < floorLimit)
            {
                nextPos.y = floorLimit;
                if (shard.Velocity.y < 0f) { shard.Velocity.y = -shard.Velocity.y * ShardBounceDamping; }
                shard.Velocity.x = shard.Velocity.x * 0.72f;
                shard.Velocity.z = shard.Velocity.z * 0.72f;
                shard.AngularVelocity = shard.AngularVelocity * 0.65f;
            }

            shard.Transform.position = nextPos;
            shard.Transform.Rotate(shard.AngularVelocity * dt, Space.Self);
            float lifeU = shard.Elapsed / ShardLifetimeSeconds;
            if (lifeU > 0.62f)
            {
                float shrink = 1f - Mathf.Clamp01((lifeU - 0.62f) / 0.38f);
                shard.Transform.localScale = shard.BaseScale * shrink;
            }
            _shards[i] = shard;
        }
        _shardsActive = anyAlive;
    }

    public void Dispose()
    {
        if (_rootObj != null) { Object.Destroy(_rootObj); _rootObj = null; }
        if (_crystalShardMesh != null) { Object.Destroy(_crystalShardMesh); _crystalShardMesh = null; }
        BossVfxMaterialUtility.DestroyMaterial(ref _seamDarkMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _fractureGlowMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _shardPrimaryMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _shardAccentMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _flashMat);

        _fractureParent = null;
        _fractureSeams = null;
        _fractureBranches = null;
        _fractureGlows = null;
        _fractureBaseScales = null;
        _fractureStageThresholds = null;
        _shards = null;
        _flashSphere = null;
        _flashActive = false;
        _shardsActive = false;
    }

    private void CreateMaterials(Color primaryColor, Color accentColor)
    {
        Shader unlit = BossVfxMaterialUtility.FindUnlitShader(false);
        _seamDarkMat = new Material(unlit);
        _seamDarkMat.name = "DeathCoreSeamMat";
        ApplyUnlitColor(_seamDarkMat, new Color(0.035f, 0.020f, 0.055f, 1f));

        _fractureGlowMat = new Material(unlit);
        _fractureGlowMat.name = "DeathCoreFractureGlowMat";
        ApplyUnlitColor(_fractureGlowMat, _stressGlowColor * 2.2f);

        _shardPrimaryMat = new Material(unlit);
        _shardPrimaryMat.name = "DeathCoreShardPrimaryMat";
        ApplyUnlitColor(_shardPrimaryMat, primaryColor * 1.9f);

        _shardAccentMat = new Material(unlit);
        _shardAccentMat.name = "DeathCoreShardAccentMat";
        ApplyUnlitColor(_shardAccentMat, accentColor * 1.6f);

        Shader transUnlit = BossVfxMaterialUtility.FindUnlitShader(true);
        _flashMat = new Material(transUnlit);
        _flashMat.name = "DeathCoreFlashMat";
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(_flashMat, true, 12);
        ApplyUnlitColor(_flashMat, new Color(1f, 1f, 1f, 0.85f));
    }

    private void BuildFractureWeb(float coreRadius)
    {
        GameObject webObj = new GameObject("FractureWeb");
        webObj.transform.SetParent(_rootObj.transform, false);
        _fractureParent = webObj.transform;

        _fractureSeams = new Transform[FractureFinCount];
        _fractureBranches = new Transform[FractureFinCount];
        _fractureGlows = new Transform[FractureFinCount];
        _fractureBaseScales = new Vector3[FractureFinCount];
        _fractureStageThresholds = new int[FractureFinCount];

        uint seed = 3191u;
        for (int i = 0; i < FractureFinCount; i++)
        {
            Vector3 normal = NextSphereDirection(ref seed);
            float rollAngle = NextUnit(ref seed) * 180f;
            Quaternion baseRot = Quaternion.LookRotation(normal, Vector3.up) * Quaternion.Euler(0f, 0f, rollAngle);
            float crackLen = Mathf.Lerp(0.42f, 0.92f, NextUnit(ref seed)) * (coreRadius / 0.68f);
            float crackW = Mathf.Lerp(0.024f, 0.048f, NextUnit(ref seed));
            Vector3 baseScale = new Vector3(crackW, crackLen, 0.09f);
            _fractureBaseScales[i] = baseScale;

            int threshold = 1;
            if (i >= 12) { threshold = 4; }
            else if (i >= 8) { threshold = 3; }
            else if (i >= 4) { threshold = 2; }
            _fractureStageThresholds[i] = threshold;

            Transform seam = CreateUnlitCube("CrackSeam_" + i.ToString(), _fractureParent, _seamDarkMat);
            seam.localPosition = normal * (coreRadius * 1.04f);
            seam.localRotation = baseRot;
            seam.localScale = baseScale;
            seam.gameObject.SetActive(false);
            _fractureSeams[i] = seam;

            float forkTilt = 38f;
            if ((i % 2) == 1) { forkTilt = -38f; }
            Transform branch = CreateUnlitCube("CrackBranch_" + i.ToString(), _fractureParent, _seamDarkMat);
            branch.localPosition = (normal * (coreRadius * 1.045f)) + ((baseRot * Vector3.up) * (crackLen * 0.22f));
            branch.localRotation = baseRot * Quaternion.Euler(0f, 0f, forkTilt);
            branch.localScale = new Vector3(crackW * 0.72f, crackLen * 0.56f, 0.09f);
            branch.gameObject.SetActive(false);
            _fractureBranches[i] = branch;

            Transform glow = CreateUnlitCube("CrackGlow_" + i.ToString(), _fractureParent, _fractureGlowMat);
            glow.localPosition = normal * (coreRadius * 1.06f);
            glow.localRotation = baseRot;
            glow.localScale = new Vector3(crackW * 0.40f, crackLen * 0.84f, 0.105f);
            glow.gameObject.SetActive(false);
            _fractureGlows[i] = glow;
        }
    }

    private void BuildCrystalShards()
    {
        _crystalShardMesh = BossDeathCameraTimeline.BuildDiamondShardMesh();
        _shards = new CrystalShard[CrystalShardCount];
        uint seed = 6421u;
        for (int i = 0; i < CrystalShardCount; i++)
        {
            Material mat = _shardPrimaryMat;
            if ((i % 3) == 0) { mat = _shardAccentMat; }

            Transform t = CreateShardMeshObject("CoreCrystalShard_" + i.ToString(), _rootObj.transform, _crystalShardMesh, mat);
            Vector3 scale = new Vector3(Mathf.Lerp(0.11f, 0.28f, NextUnit(ref seed)), Mathf.Lerp(0.32f, 0.88f, NextUnit(ref seed)), Mathf.Lerp(0.08f, 0.20f, NextUnit(ref seed)));
            t.localScale = scale;
            t.gameObject.SetActive(false);

            CrystalShard shard = new CrystalShard();
            shard.Transform = t;
            shard.BaseScale = scale;
            _shards[i] = shard;
        }
    }

    private Transform CreateShardMeshObject(string objName, Transform parent, Mesh mesh, Material mat)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return obj.transform;
    }

    private void BuildFlashSphere()
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "CoreShatterFlash";
        obj.transform.SetParent(_rootObj.transform, false);
        Object.Destroy(obj.GetComponent<Collider>());
        Renderer r = obj.GetComponent<Renderer>();
        r.sharedMaterial = _flashMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        obj.SetActive(false);
        _flashSphere = obj.transform;
    }

    private Transform CreateUnlitCube(string objName, Transform parent, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = objName;
        obj.transform.SetParent(parent, false);
        Object.Destroy(obj.GetComponent<Collider>());
        Renderer r = obj.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return obj.transform;
    }

    private void ApplyUnlitColor(Material mat, Color color)
    {
        if (mat == null) { return; }
        if (mat.HasProperty(BossVfxMaterialUtility.PropBaseColor) == true) { mat.SetColor(BossVfxMaterialUtility.PropBaseColor, color); }
        if (mat.HasProperty(BossVfxMaterialUtility.PropColor) == true) { mat.SetColor(BossVfxMaterialUtility.PropColor, color); }
    }

    private Vector3 NextSphereDirection(ref uint seed)
    {
        float theta = NextUnit(ref seed) * Mathf.PI * 2f;
        float z = (NextUnit(ref seed) * 2f) - 1f;
        float r = Mathf.Sqrt(Mathf.Max(0f, 1f - (z * z)));
        return new Vector3(r * Mathf.Cos(theta), z, r * Mathf.Sin(theta)).normalized;
    }

    private float NextUnit(ref uint state)
    {
        state = (state * 1664525u) + 1013904223u;
        return (float)(state & 0x00FFFFFFu) / 16777216f;
    }
}
