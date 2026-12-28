using UnityEngine;
using UnityEngine.Rendering;

public class BossBloomVariantHazards
{
    private const int MaxMines = 6;
    private const float PursuitOrbRadius = 0.78f;
    private const float PursuitOrbHoverHeight = 1.35f;
    private const float PursuitOrbSpeed = 6.80f;
    private const float PursuitOrbTurnAccel = 14.0f;
    private const float PursuitOrbLifetime = 7.50f;
    private const float PursuitOrbDissolveDuration = 0.45f;
    private const float PursuitOrbHitRadius = 1.05f;
    private const float PursuitOrbHitCooldown = 0.55f;

    private const float MineLifetime = 10.0f;
    private const float MineTriggerRadius = 2.30f;
    private const float MineArmingFuseDuration = 0.24f;
    private const float MineBlastRadius = 3.00f;
    private const float MineBlastFlashDuration = 0.26f;

    private GameObject _rootObject;
    private Material _pursuitCoreMat;
    private Material _pursuitRingMat;
    private Material _mineBarkMat;
    private Material _mineBudMat;
    private Material _mineRingMat;
    private Material _mineBlastMat;

    // Single Pursuit Orb slot (hard cap = 1)
    private Transform _pursuitRoot;
    private Transform _pursuitRingA;
    private Transform _pursuitRingB;
    private bool _pursuitActive;
    private Vector3 _pursuitPos;
    private Vector3 _pursuitVel;
    private float _pursuitAge;
    private float _pursuitHitTimer;
    private float _pursuitDamage;
    private float _pursuitPoise;
    private float _pursuitKnockback;
    private float _pursuitKnockbackUp;

    // Pooled stationary proximity mines (hard cap = 6)
    private Transform[] _mineRoots;
    private Transform[] _mineBuds;
    private Renderer[] _mineBudRenderers;
    private Transform[] _mineBlastSpheres;
    private Renderer[] _mineBlastRenderers;
    private int[] _mineStates; // 0=Inactive, 1=Armed, 2=Fusing, 3=BlastFlash
    private Vector3[] _minePositions;
    private float[] _mineTimers;
    private float[] _mineDamages;
    private float[] _minePoises;
    private float[] _mineKnockbacks;
    private float[] _mineKnockbackUps;

    public bool HasActivePursuitOrb
    {
        get { return _pursuitActive; }
    }

    public int ActiveMineCount
    {
        get
        {
            if (_mineStates == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < _mineStates.Length; i++)
            {
                if (_mineStates[i] != 0)
                {
                    count = count + 1;
                }
            }
            return count;
        }
    }

    public int RemainingMineCapacity
    {
        get
        {
            int remaining = MaxMines - ActiveMineCount;
            if (remaining < 0)
            {
                return 0;
            }
            return remaining;
        }
    }

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _rootObject = new GameObject(ownerName + "_BloomVariantHazards");
        if (parentTransform != null)
        {
            _rootObject.transform.SetParent(parentTransform, true);
        }

        CreateMaterials();
        BuildPursuitOrb();
        BuildMinePool();
        ClearAll();
    }

    public bool TrySpawnPursuitOrb(
        Vector3 spawnPos,
        Vector3 launchVelocity,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (_pursuitRoot == null || _pursuitActive == true)
        {
            return false;
        }

        _pursuitActive = true;
        _pursuitPos = spawnPos;
        _pursuitVel = launchVelocity;
        _pursuitAge = 0f;
        _pursuitHitTimer = 0.25f;
        _pursuitDamage = damage;
        _pursuitPoise = poiseDamage;
        _pursuitKnockback = knockbackForce;
        _pursuitKnockbackUp = knockbackUpwardForce;

        _pursuitRoot.position = _pursuitPos;
        _pursuitRoot.localScale = Vector3.one;
        _pursuitRoot.gameObject.SetActive(true);
        return true;
    }

    public bool TrySpawnMine(
        Vector3 groundPos,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (_mineStates == null)
        {
            return false;
        }

        int freeSlot = -1;
        for (int i = 0; i < _mineStates.Length; i++)
        {
            if (_mineStates[i] == 0)
            {
                freeSlot = i;
                break;
            }
        }

        if (freeSlot < 0)
        {
            return false;
        }

        _mineStates[freeSlot] = 1;
        _minePositions[freeSlot] = groundPos;
        _mineTimers[freeSlot] = 0f;
        _mineDamages[freeSlot] = damage;
        _minePoises[freeSlot] = poiseDamage;
        _mineKnockbacks[freeSlot] = knockbackForce;
        _mineKnockbackUps[freeSlot] = knockbackUpwardForce;

        Transform root = _mineRoots[freeSlot];
        if (root != null)
        {
            root.position = groundPos;
            root.localScale = Vector3.one;
            root.gameObject.SetActive(true);
        }

        if (_mineBlastRenderers[freeSlot] != null)
        {
            _mineBlastRenderers[freeSlot].enabled = false;
        }

        return true;
    }

    public void Tick(float dt, BossContext context)
    {
        if (context == null)
        {
            return;
        }

        TickPursuitOrb(dt, context);
        TickMines(dt, context);
    }

    public void ClearAll()
    {
        _pursuitActive = false;
        if (_pursuitRoot != null)
        {
            _pursuitRoot.gameObject.SetActive(false);
        }

        if (_mineStates != null)
        {
            for (int i = 0; i < _mineStates.Length; i++)
            {
                _mineStates[i] = 0;
                if (_mineRoots[i] != null)
                {
                    _mineRoots[i].gameObject.SetActive(false);
                }
                if (_mineBlastRenderers[i] != null)
                {
                    _mineBlastRenderers[i].enabled = false;
                }
            }
        }
    }

    public void Dispose()
    {
        if (_rootObject != null)
        {
            Object.Destroy(_rootObject);
            _rootObject = null;
        }

        DestroyMaterial(ref _pursuitCoreMat);
        DestroyMaterial(ref _pursuitRingMat);
        DestroyMaterial(ref _mineBarkMat);
        DestroyMaterial(ref _mineBudMat);
        DestroyMaterial(ref _mineRingMat);
        DestroyMaterial(ref _mineBlastMat);

        _pursuitRoot = null;
        _pursuitRingA = null;
        _pursuitRingB = null;
        _mineRoots = null;
        _mineBuds = null;
        _mineBudRenderers = null;
        _mineBlastSpheres = null;
        _mineBlastRenderers = null;
        _mineStates = null;
    }

    private void TickPursuitOrb(float dt, BossContext context)
    {
        if (_pursuitActive == false || _pursuitRoot == null)
        {
            return;
        }

        _pursuitAge = _pursuitAge + dt;
        if (_pursuitHitTimer > 0f)
        {
            _pursuitHitTimer = _pursuitHitTimer - dt;
        }

        if (_pursuitAge >= PursuitOrbLifetime)
        {
            _pursuitActive = false;
            _pursuitRoot.gameObject.SetActive(false);
            return;
        }

        float hoverY = context.ArenaFloorY + PursuitOrbHoverHeight;
        if (context.PlayerTransform != null)
        {
            Vector3 target = new Vector3(
                context.PlayerTransform.position.x,
                hoverY,
                context.PlayerTransform.position.z
            );
            Vector3 toTarget = target - _pursuitPos;
            Vector3 desiredVel = Vector3.zero;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                desiredVel = toTarget.normalized * PursuitOrbSpeed;
            }
            _pursuitVel = Vector3.MoveTowards(_pursuitVel, desiredVel, PursuitOrbTurnAccel * dt);
        }

        _pursuitPos = _pursuitPos + (_pursuitVel * dt);
        _pursuitPos.y = Mathf.Lerp(_pursuitPos.y, hoverY, Mathf.Clamp01(dt * 5f));

        float timeLeft = PursuitOrbLifetime - _pursuitAge;
        float scale = 1.0f + (0.09f * Mathf.Sin(_pursuitAge * 10f));
        if (timeLeft < PursuitOrbDissolveDuration)
        {
            scale = scale * Mathf.Clamp01(timeLeft / PursuitOrbDissolveDuration);
        }

        _pursuitRoot.position = _pursuitPos;
        _pursuitRoot.localScale = new Vector3(scale, scale, scale);

        if (_pursuitRingA != null)
        {
            _pursuitRingA.Rotate(new Vector3(115f, 180f, 55f) * dt, Space.Self);
        }
        if (_pursuitRingB != null)
        {
            _pursuitRingB.Rotate(new Vector3(-90f, -145f, 130f) * dt, Space.Self);
        }

        if (_pursuitHitTimer <= 0f && timeLeft > PursuitOrbDissolveDuration)
        {
            BossCombatHitHelper.ClearHitTargets(context);
            bool hit = BossCombatHitHelper.ApplyOverlapSphereHit(
                context,
                _pursuitPos,
                PursuitOrbHitRadius,
                _pursuitPos,
                _pursuitDamage,
                _pursuitPoise,
                _pursuitKnockback,
                _pursuitKnockbackUp,
                true
            );
            if (hit == true)
            {
                _pursuitHitTimer = PursuitOrbHitCooldown;
            }
        }
    }

    private void TickMines(float dt, BossContext context)
    {
        if (_mineStates == null)
        {
            return;
        }

        Vector3 playerPos = Vector3.zero;
        bool hasPlayer = context.PlayerTransform != null;
        if (hasPlayer == true)
        {
            playerPos = context.PlayerTransform.position;
        }

        float triggerSq = MineTriggerRadius * MineTriggerRadius;

        for (int i = 0; i < _mineStates.Length; i++)
        {
            int state = _mineStates[i];
            if (state == 0)
            {
                continue;
            }

            _mineTimers[i] = _mineTimers[i] + dt;

            if (state == 1)
            {
                // Armed stationary proximity mine
                float pulse = 0.55f + (0.08f * Mathf.Sin(_mineTimers[i] * 7f));
                if (_mineBuds[i] != null)
                {
                    _mineBuds[i].localScale = new Vector3(pulse, pulse, pulse);
                }

                if (_mineTimers[i] >= MineLifetime)
                {
                    DeactivateMine(i);
                    continue;
                }

                if (hasPlayer == true)
                {
                    float dx = playerPos.x - _minePositions[i].x;
                    float dz = playerPos.z - _minePositions[i].z;
                    if (((dx * dx) + (dz * dz)) <= triggerSq)
                    {
                        _mineStates[i] = 2;
                        _mineTimers[i] = 0f;
                        context.PlayAudioAt(CombatAudioCueId.BossVolatileArmBeep, _minePositions[i]);
                    }
                }
            }
            else if (state == 2)
            {
                // Short arming fuse (0.24s) so player can intentionally bait & i-frame through mines
                float fuseU = Mathf.Clamp01(_mineTimers[i] / MineArmingFuseDuration);
                float swell = Mathf.Lerp(0.65f, 1.15f, fuseU);
                if (_mineBuds[i] != null)
                {
                    _mineBuds[i].localScale = new Vector3(swell, swell, swell);
                }

                if (_mineTimers[i] >= MineArmingFuseDuration)
                {
                    DetonateMine(i, context);
                }
            }
            else if (state == 3)
            {
                // Expanding blast flash
                float flashU = Mathf.Clamp01(_mineTimers[i] / MineBlastFlashDuration);
                float blastScale = Mathf.Lerp(0.8f, MineBlastRadius * 2f, flashU);
                if (_mineBlastSpheres[i] != null)
                {
                    _mineBlastSpheres[i].localScale = new Vector3(blastScale, blastScale * 0.55f, blastScale);
                }

                if (_mineTimers[i] >= MineBlastFlashDuration)
                {
                    DeactivateMine(i);
                }
            }
        }
    }

    private void DetonateMine(int index, BossContext context)
    {
        Vector3 blastCenter = _minePositions[index] + (Vector3.up * 0.75f);
        context.PlayAudioAt(CombatAudioCueId.BossVolatileExplode, blastCenter);
        BossCombatHitHelper.ClearHitTargets(context);
        BossCombatHitHelper.ApplyOverlapSphereHit(
            context,
            blastCenter,
            MineBlastRadius,
            _minePositions[index],
            _mineDamages[index],
            _minePoises[index],
            _mineKnockbacks[index],
            _mineKnockbackUps[index],
            true
        );

        _mineStates[index] = 3;
        _mineTimers[index] = 0f;

        if (_mineBlastRenderers[index] != null)
        {
            _mineBlastRenderers[index].enabled = true;
        }
    }

    private void DeactivateMine(int index)
    {
        _mineStates[index] = 0;
        if (_mineRoots[index] != null)
        {
            _mineRoots[index].gameObject.SetActive(false);
        }
        if (_mineBlastRenderers[index] != null)
        {
            _mineBlastRenderers[index].enabled = false;
        }
    }

    private void BuildPursuitOrb()
    {
        GameObject orbObj = new GameObject("PursuitOrb");
        orbObj.transform.SetParent(_rootObject.transform, false);
        _pursuitRoot = orbObj.transform;

        Transform core = CreateNoColPrimitive("CoreSphere", PrimitiveType.Sphere, _pursuitRoot, _pursuitCoreMat);
        core.localScale = new Vector3(PursuitOrbRadius * 2f, PursuitOrbRadius * 2f, PursuitOrbRadius * 2f);

        GameObject ringAObj = new GameObject("OrbitRingA");
        ringAObj.transform.SetParent(_pursuitRoot, false);
        _pursuitRingA = ringAObj.transform;

        GameObject ringBObj = new GameObject("OrbitRingB");
        ringBObj.transform.SetParent(_pursuitRoot, false);
        _pursuitRingB = ringBObj.transform;

        for (int i = 0; i < 6; i++)
        {
            float angle = (Mathf.PI * 2f / 6f) * i;
            float r = PursuitOrbRadius * 1.25f;

            Transform shardA = CreateNoColPrimitive("ShardA_" + i.ToString(), PrimitiveType.Cube, _pursuitRingA, _pursuitRingMat);
            shardA.localPosition = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            shardA.localRotation = Quaternion.Euler(20f, -angle * Mathf.Rad2Deg, 35f);
            shardA.localScale = new Vector3(0.22f, 0.16f, 0.52f);

            Transform shardB = CreateNoColPrimitive("ShardB_" + i.ToString(), PrimitiveType.Cube, _pursuitRingB, _pursuitRingMat);
            shardB.localPosition = new Vector3(0f, Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            shardB.localRotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 30f, 15f);
            shardB.localScale = new Vector3(0.18f, 0.22f, 0.46f);
        }

        orbObj.SetActive(false);
    }

    private void BuildMinePool()
    {
        _mineRoots = new Transform[MaxMines];
        _mineBuds = new Transform[MaxMines];
        _mineBudRenderers = new Renderer[MaxMines];
        _mineBlastSpheres = new Transform[MaxMines];
        _mineBlastRenderers = new Renderer[MaxMines];
        _mineStates = new int[MaxMines];
        _minePositions = new Vector3[MaxMines];
        _mineTimers = new float[MaxMines];
        _mineDamages = new float[MaxMines];
        _minePoises = new float[MaxMines];
        _mineKnockbacks = new float[MaxMines];
        _mineKnockbackUps = new float[MaxMines];

        for (int i = 0; i < MaxMines; i++)
        {
            GameObject mineObj = new GameObject("BloomMine_" + i.ToString());
            mineObj.transform.SetParent(_rootObject.transform, false);
            _mineRoots[i] = mineObj.transform;

            Transform calyx = CreateNoColPrimitive("MineCalyx", PrimitiveType.Cylinder, mineObj.transform, _mineBarkMat);
            calyx.localPosition = new Vector3(0f, 0.22f, 0f);
            calyx.localScale = new Vector3(0.95f, 0.22f, 0.95f);

            for (int p = 0; p < 5; p++)
            {
                float yaw = (360f / 5f) * p;
                Transform petal = CreateNoColPrimitive("MinePetal_" + p.ToString(), PrimitiveType.Cube, mineObj.transform, _mineBarkMat);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(28f, 0f, 0f);
                petal.localRotation = rot;
                petal.localPosition = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.58f, 0.34f, Mathf.Cos(yaw * Mathf.Deg2Rad) * 0.58f);
                petal.localScale = new Vector3(0.36f, 0.12f, 0.85f);
            }

            Transform bud = CreateNoColPrimitive("MineBud", PrimitiveType.Sphere, mineObj.transform, _mineBudMat);
            bud.localPosition = new Vector3(0f, 0.52f, 0f);
            bud.localScale = new Vector3(0.62f, 0.62f, 0.62f);
            _mineBuds[i] = bud;
            _mineBudRenderers[i] = bud.GetComponent<Renderer>();

            // Flat proximity boundary indicator ring on the floor
            Transform ringDisc = CreateNoColPrimitive("TriggerRing", PrimitiveType.Cylinder, mineObj.transform, _mineRingMat);
            ringDisc.localPosition = new Vector3(0f, 0.04f, 0f);
            ringDisc.localScale = new Vector3(MineTriggerRadius * 2f, 0.02f, MineTriggerRadius * 2f);

            Transform blast = CreateNoColPrimitive("BlastFlash", PrimitiveType.Sphere, mineObj.transform, _mineBlastMat);
            blast.localPosition = new Vector3(0f, 0.5f, 0f);
            blast.localScale = Vector3.one;
            _mineBlastSpheres[i] = blast;
            _mineBlastRenderers[i] = blast.GetComponent<Renderer>();
            if (_mineBlastRenderers[i] != null)
            {
                _mineBlastRenderers[i].enabled = false;
            }

            mineObj.SetActive(false);
        }
    }

    private void CreateMaterials()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        _pursuitCoreMat = new Material(litShader);
        _pursuitCoreMat.name = "Bloom_PursuitOrbCoreMat";
        _pursuitCoreMat.EnableKeyword("_EMISSION");
        SetColorAndEmission(_pursuitCoreMat, new Color(0.72f, 0.06f, 0.42f, 1f), 2.4f);

        _pursuitRingMat = new Material(litShader);
        _pursuitRingMat.name = "Bloom_PursuitOrbRingMat";
        _pursuitRingMat.EnableKeyword("_EMISSION");
        SetColorAndEmission(_pursuitRingMat, new Color(0.18f, 0.08f, 0.22f, 1f), 0.35f);

        _mineBarkMat = new Material(litShader);
        _mineBarkMat.name = "Bloom_MineBarkMat";
        SetColorAndEmission(_mineBarkMat, new Color(0.18f, 0.11f, 0.14f, 1f), 0f);

        _mineBudMat = new Material(litShader);
        _mineBudMat.name = "Bloom_MineBudMat";
        _mineBudMat.EnableKeyword("_EMISSION");
        SetColorAndEmission(_mineBudMat, new Color(1.0f, 0.28f, 0.06f, 1f), 2.2f);

        _mineRingMat = CreateTransparentUnlit("Bloom_MineTriggerRingMat", new Color(1.0f, 0.28f, 0.08f, 0.24f));
        _mineBlastMat = CreateTransparentUnlit("Bloom_MineBlastMat", new Color(1.0f, 0.42f, 0.08f, 0.65f));
    }

    private Material CreateTransparentUnlit(string matName, Color col)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material mat = new Material(shader);
        mat.name = matName;
        if (mat.HasProperty("_Surface") == true) { mat.SetFloat("_Surface", 1f); }
        if (mat.HasProperty("_Blend") == true) { mat.SetFloat("_Blend", 0f); }
        if (mat.HasProperty("_SrcBlend") == true) { mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); }
        if (mat.HasProperty("_DstBlend") == true) { mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); }
        if (mat.HasProperty("_ZWrite") == true) { mat.SetFloat("_ZWrite", 0f); }
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;

        if (mat.HasProperty("_BaseColor") == true) { mat.SetColor("_BaseColor", col); }
        else if (mat.HasProperty("_Color") == true) { mat.SetColor("_Color", col); }
        return mat;
    }

    private void SetColorAndEmission(Material mat, Color col, float emissionIntensity)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty("_BaseColor") == true) { mat.SetColor("_BaseColor", col); }
        else if (mat.HasProperty("_Color") == true) { mat.SetColor("_Color", col); }

        if (emissionIntensity > 0f && mat.HasProperty("_EmissionColor") == true)
        {
            mat.SetColor("_EmissionColor", col * emissionIntensity);
        }
    }

    private Transform CreateNoColPrimitive(string name, PrimitiveType type, Transform parent, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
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
