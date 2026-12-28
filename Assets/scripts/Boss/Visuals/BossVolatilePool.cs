using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class BossVolatilePool
{
    private enum VolatileState
    {
        Inactive = 0,
        Launching = 1,
        Pursuing = 2,
        Arming = 3,
        BlastFlash = 4
    }

    private const int PoolCapacity = 12;
    private const int MaxActiveCap = 8;
    private const float LaunchDuration = 0.34f;
    private const float ClosePursuitSpeed = 6.8f;
    private const float FarPursuitSpeed = 19.5f;
    private const float SlowdownStartDistance = 6.0f;
    private const float MaxSpeedDistance = 20.0f;
    private const float ClosePursuitAccel = 5.5f;
    private const float FarPursuitAccel = 8.5f;
    private const float HoverTargetHeight = 1.15f;
    private const float ProximityArmRadius = 1.65f;
    private const float ArmingFuseDuration = 0.26f;
    private const float DetonationBlastRadius = 2.55f;
    private const float BlastFlashDuration = 0.20f;
    private const float BaseOrbScale = 0.56f;
    private const float MildSiblingSpacing = 0.72f;

    private GameObject _poolRoot;
    private Material _orbCoreMat;
    private Material _orbRingMat;
    private Material _blastFlashMat;
    private MaterialPropertyBlock _orbPropBlock;
    private int _baseColorId;
    private int _emissionColorId;
    private int _legacyColorId;

    private readonly Transform[] _orbRoots = new Transform[PoolCapacity];
    private readonly Transform[] _orbRingA = new Transform[PoolCapacity];
    private readonly Transform[] _orbRingB = new Transform[PoolCapacity];
    private readonly Renderer[] _orbCoreRenderers = new Renderer[PoolCapacity];
    private readonly Transform[] _blastSpheres = new Transform[PoolCapacity];

    private readonly VolatileState[] _states = new VolatileState[PoolCapacity];
    private readonly Vector3[] _positions = new Vector3[PoolCapacity];
    private readonly Vector3[] _velocities = new Vector3[PoolCapacity];
    private readonly float[] _timers = new float[PoolCapacity];
    private readonly float[] _damages = new float[PoolCapacity];
    private readonly float[] _poiseDamages = new float[PoolCapacity];
    private readonly float[] _knockbackForces = new float[PoolCapacity];
    private readonly float[] _knockbackUpForces = new float[PoolCapacity];
    private readonly float[] _spinAngles = new float[PoolCapacity];

    public int ActiveCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < PoolCapacity; i++)
            {
                if (_states[i] == VolatileState.Launching
                    || _states[i] == VolatileState.Pursuing
                    || _states[i] == VolatileState.Arming)
                {
                    count = count + 1;
                }
            }

            return count;
        }
    }

    public int RemainingCapacity
    {
        get
        {
            int remaining = MaxActiveCap - ActiveCount;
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

        _poolRoot = new GameObject(ownerName + "_VolatileOrbsPool");
        if (parentTransform != null)
        {
            _poolRoot.transform.SetParent(parentTransform, true);
        }

        _orbPropBlock = new MaterialPropertyBlock();
        _baseColorId = Shader.PropertyToID("_BaseColor");
        _emissionColorId = Shader.PropertyToID("_EmissionColor");
        _legacyColorId = Shader.PropertyToID("_Color");

        CreateMaterials();

        for (int i = 0; i < PoolCapacity; i++)
        {
            BuildOrbInstance(i);
            _states[i] = VolatileState.Inactive;
        }

        ClearAll();
    }

    public bool TrySpawnVolatile(
        Vector3 spawnPosition,
        Vector3 launchVelocity,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (ActiveCount >= MaxActiveCap)
        {
            return false;
        }

        int slot = FindInactiveSlot();
        if (slot < 0)
        {
            return false;
        }

        _states[slot] = VolatileState.Launching;
        _positions[slot] = spawnPosition;
        _velocities[slot] = launchVelocity;
        _timers[slot] = 0f;
        _damages[slot] = damage;
        _poiseDamages[slot] = poiseDamage;
        _knockbackForces[slot] = knockbackForce;
        _knockbackUpForces[slot] = knockbackUpwardForce;
        _spinAngles[slot] = slot * 45f;

        if (_orbRoots[slot] != null)
        {
            _orbRoots[slot].position = spawnPosition;
            _orbRoots[slot].localScale = new Vector3(BaseOrbScale, BaseOrbScale, BaseOrbScale);
            _orbRoots[slot].gameObject.SetActive(true);
        }

        if (_blastSpheres[slot] != null)
        {
            _blastSpheres[slot].gameObject.SetActive(false);
        }

        ApplyOrbColor(slot, new Color(0.88f, 0.04f, 0.06f, 1f), 1.8f);
        return true;
    }

    public void Tick(float dt, BossContext context)
    {
        if (context == null || dt <= 0f)
        {
            return;
        }

        Transform player = context.PlayerTransform;
        float floorY = context.ArenaFloorY;

        for (int i = 0; i < PoolCapacity; i++)
        {
            VolatileState state = _states[i];
            if (state == VolatileState.Inactive)
            {
                continue;
            }

            if (state == VolatileState.Launching)
            {
                StepLaunching(i, dt, floorY);
            }
            else if (state == VolatileState.Pursuing)
            {
                StepPursuing(i, dt, player, floorY, context);
            }
            else if (state == VolatileState.Arming)
            {
                StepArming(i, dt, context);
            }
            else if (state == VolatileState.BlastFlash)
            {
                StepBlastFlash(i, dt);
            }
        }
    }

    public void ClearAll()
    {
        for (int i = 0; i < PoolCapacity; i++)
        {
            _states[i] = VolatileState.Inactive;
            _timers[i] = 0f;

            if (_orbRoots[i] != null)
            {
                _orbRoots[i].gameObject.SetActive(false);
            }

            if (_blastSpheres[i] != null)
            {
                _blastSpheres[i].gameObject.SetActive(false);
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

        DestroyMaterial(ref _orbCoreMat);
        DestroyMaterial(ref _orbRingMat);
        DestroyMaterial(ref _blastFlashMat);
    }

    private void StepLaunching(int i, float dt, float floorY)
    {
        _timers[i] = _timers[i] + dt;
        _positions[i] = _positions[i] + (_velocities[i] * dt);
        _velocities[i] = Vector3.Lerp(_velocities[i], Vector3.zero, Mathf.Clamp01(dt * 3.5f));

        if (_positions[i].y < floorY + 0.65f)
        {
            _positions[i].y = floorY + 0.65f;
        }

        UpdateOrbTransform(i, dt, 140f, BaseOrbScale);

        if (_timers[i] >= LaunchDuration)
        {
            _timers[i] = 0f;
            _states[i] = VolatileState.Pursuing;
        }
    }

    private void StepPursuing(int i, float dt, Transform player, float floorY, BossContext context)
    {
        if (player == null)
        {
            UpdateOrbTransform(i, dt, 160f, BaseOrbScale);
            return;
        }

        Vector3 targetPos = new Vector3(player.position.x, floorY + HoverTargetHeight, player.position.z);
        Vector3 toPlayer = targetPos - _positions[i];
        float dist = toPlayer.magnitude;

        if (dist <= ProximityArmRadius)
        {
            _states[i] = VolatileState.Arming;
            _timers[i] = 0f;
            if (context != null)
            {
                context.PlayAudioAt(CombatAudioCueId.BossVolatileArmBeep, _positions[i]);
            }
            return;
        }

        float speedBandT = 0f;
        if (MaxSpeedDistance > SlowdownStartDistance)
        {
            speedBandT = Mathf.Clamp01((dist - SlowdownStartDistance) / (MaxSpeedDistance - SlowdownStartDistance));
        }

        float currentSpeed = Mathf.Lerp(ClosePursuitSpeed, FarPursuitSpeed, speedBandT);
        float currentAccel = Mathf.Lerp(ClosePursuitAccel, FarPursuitAccel, speedBandT);

        Vector3 desiredVel = Vector3.zero;
        if (dist > 0.01f)
        {
            desiredVel = (toPlayer / dist) * currentSpeed;
        }

        // Mild sibling separation prevents z-fighting while still allowing tight herding packs
        Vector3 separation = ComputeMildSeparation(i);
        desiredVel = desiredVel + separation;

        _velocities[i] = Vector3.Lerp(_velocities[i], desiredVel, Mathf.Clamp01(dt * currentAccel));
        _positions[i] = _positions[i] + (_velocities[i] * dt);
        _positions[i].y = Mathf.Lerp(_positions[i].y, floorY + HoverTargetHeight, Mathf.Clamp01(dt * 4f));

        float pulse = 1f + (Mathf.Sin((Time.time * 8f) + i) * 0.06f);
        float spinSpeed = Mathf.Lerp(190f, 380f, speedBandT);
        UpdateOrbTransform(i, dt, spinSpeed, BaseOrbScale * pulse);
        ApplyOrbColor(i, new Color(0.88f, 0.04f, 0.06f, 1f), Mathf.Lerp(1.85f, 2.45f, speedBandT));
    }

    private void StepArming(int i, float dt, BossContext context)
    {
        _timers[i] = _timers[i] + dt;
        float progress = Mathf.Clamp01(_timers[i] / ArmingFuseDuration);

        // Decelerate sharply during the 0.26s arming fuse so rolling cleanly clears the blast
        _velocities[i] = Vector3.Lerp(_velocities[i], Vector3.zero, Mathf.Clamp01(dt * 12f));
        _positions[i] = _positions[i] + (_velocities[i] * dt);

        float swellScale = BaseOrbScale * Mathf.Lerp(1.05f, 1.62f, progress);
        UpdateOrbTransform(i, dt, 780f, swellScale);

        float flash = 0.5f + (0.5f * Mathf.Sin(_timers[i] * 70f));
        Color armColor = Color.Lerp(new Color(1.0f, 0.22f, 0.06f, 1f), Color.white, flash * progress);
        ApplyOrbColor(i, armColor, Mathf.Lerp(2.2f, 4.2f, progress));

        if (_timers[i] >= ArmingFuseDuration)
        {
            DetonateVolatile(i, context);
        }
    }

    private void DetonateVolatile(int i, BossContext context)
    {
        Vector3 blastCenter = _positions[i];

        if (context != null)
        {
            context.PlayAudioAt(CombatAudioCueId.BossVolatileExplode, blastCenter);
        }

        if (_orbRoots[i] != null)
        {
            _orbRoots[i].gameObject.SetActive(false);
        }

        if (_blastSpheres[i] != null)
        {
            _blastSpheres[i].position = blastCenter;
            _blastSpheres[i].localScale = new Vector3(0.8f, 0.8f, 0.8f);
            _blastSpheres[i].gameObject.SetActive(true);
        }

        ApplyBlastSphereDamage(context, blastCenter, i);

        _states[i] = VolatileState.BlastFlash;
        _timers[i] = 0f;
    }

    private void StepBlastFlash(int i, float dt)
    {
        _timers[i] = _timers[i] + dt;
        float progress = Mathf.Clamp01(_timers[i] / BlastFlashDuration);

        if (_blastSpheres[i] != null)
        {
            float diameter = DetonationBlastRadius * 2f;
            float scale = Mathf.Lerp(0.9f, diameter * 0.85f, progress);
            if (progress > 0.65f)
            {
                float shrinkU = Mathf.Clamp01((progress - 0.65f) / 0.35f);
                scale = Mathf.Lerp(diameter * 0.85f, 0.1f, shrinkU);
            }

            _blastSpheres[i].localScale = new Vector3(scale, scale, scale);
        }

        if (_timers[i] >= BlastFlashDuration)
        {
            _states[i] = VolatileState.Inactive;
            if (_blastSpheres[i] != null)
            {
                _blastSpheres[i].gameObject.SetActive(false);
            }
        }
    }

    private void ApplyBlastSphereDamage(BossContext context, Vector3 blastCenter, int slot)
    {
        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return;
        }

        List<IDamageable> hitTargets = context.HitTargetsBuffer;
        if (hitTargets != null)
        {
            hitTargets.Clear();
        }

        int hitCount = Physics.OverlapSphereNonAlloc(
            blastCenter,
            DetonationBlastRadius,
            overlapBuffer,
            context.DamageableLayers
        );

        for (int h = 0; h < hitCount; h++)
        {
            Collider col = overlapBuffer[h];
            if (col == null)
            {
                continue;
            }

            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                continue;
            }

            if (context.IsBossCollider(col, damageable) == true)
            {
                continue;
            }

            if (hitTargets != null)
            {
                if (hitTargets.Contains(damageable) == true)
                {
                    continue;
                }

                hitTargets.Add(damageable);
            }

            Resources targetRes = col.GetComponentInParent<Resources>();
            if (targetRes != null && targetRes.CanTakeDamage() == false)
            {
                continue;
            }

            damageable.TakeDamage(_damages[slot]);

            if (targetRes != null && targetRes.IsDead() == false)
            {
                if (_poiseDamages[slot] > 0f)
                {
                    targetRes.TakePoiseDamage(_poiseDamages[slot]);
                }

                PlayerMotor motor = col.GetComponentInParent<PlayerMotor>();
                if (motor != null && (_knockbackForces[slot] > 0f || _knockbackUpForces[slot] > 0f))
                {
                    Vector3 pushDir = motor.transform.position - blastCenter;
                    pushDir.y = 0f;
                    motor.ApplyKnockback(pushDir, _knockbackForces[slot], _knockbackUpForces[slot]);
                }
            }
        }
    }

    private Vector3 ComputeMildSeparation(int index)
    {
        Vector3 push = Vector3.zero;
        Vector3 myPos = _positions[index];

        for (int j = 0; j < PoolCapacity; j++)
        {
            if (j == index || _states[j] != VolatileState.Pursuing)
            {
                continue;
            }

            Vector3 diff = myPos - _positions[j];
            diff.y = 0f;
            float distSq = diff.sqrMagnitude;
            if (distSq > 0.0001f && distSq < (MildSiblingSpacing * MildSiblingSpacing))
            {
                float dist = Mathf.Sqrt(distSq);
                push = push + ((diff / dist) * ((MildSiblingSpacing - dist) * 2.2f));
            }
        }

        return push;
    }

    private void UpdateOrbTransform(int i, float dt, float spinSpeed, float scale)
    {
        Transform root = _orbRoots[i];
        if (root == null)
        {
            return;
        }

        root.position = _positions[i];
        root.localScale = new Vector3(scale, scale, scale);

        _spinAngles[i] = _spinAngles[i] + (spinSpeed * dt);
        if (_spinAngles[i] > 360f)
        {
            _spinAngles[i] = _spinAngles[i] - 360f;
        }

        if (_orbRingA[i] != null)
        {
            _orbRingA[i].localRotation = Quaternion.Euler(_spinAngles[i], _spinAngles[i] * 0.6f, 0f);
        }

        if (_orbRingB[i] != null)
        {
            _orbRingB[i].localRotation = Quaternion.Euler(-_spinAngles[i] * 0.7f, 0f, _spinAngles[i]);
        }
    }

    private void ApplyOrbColor(int slot, Color color, float emissionIntensity)
    {
        Renderer r = _orbCoreRenderers[slot];
        if (r == null || _orbPropBlock == null)
        {
            return;
        }

        _orbPropBlock.Clear();
        _orbPropBlock.SetColor(_baseColorId, color);
        _orbPropBlock.SetColor(_legacyColorId, color);
        _orbPropBlock.SetColor(_emissionColorId, color * emissionIntensity);
        r.SetPropertyBlock(_orbPropBlock);
    }

    private int FindInactiveSlot()
    {
        for (int i = 0; i < PoolCapacity; i++)
        {
            if (_states[i] == VolatileState.Inactive)
            {
                return i;
            }
        }

        return -1;
    }

    private void BuildOrbInstance(int index)
    {
        GameObject rootObj = new GameObject("VolatileOrb_" + index.ToString());
        rootObj.transform.SetParent(_poolRoot.transform, false);
        _orbRoots[index] = rootObj.transform;

        Transform core = CreatePrimitive("Core", PrimitiveType.Sphere, rootObj.transform, _orbCoreMat);
        core.localScale = Vector3.one;
        _orbCoreRenderers[index] = core.GetComponent<Renderer>();

        Transform ringA = CreatePrimitive("ThornBandA", PrimitiveType.Cube, rootObj.transform, _orbRingMat);
        ringA.localScale = new Vector3(1.42f, 0.14f, 0.20f);
        _orbRingA[index] = ringA;

        Transform ringB = CreatePrimitive("ThornBandB", PrimitiveType.Cube, rootObj.transform, _orbRingMat);
        ringB.localScale = new Vector3(0.20f, 0.14f, 1.42f);
        _orbRingB[index] = ringB;

        Transform blast = CreatePrimitive("VolatileBlast_" + index.ToString(), PrimitiveType.Sphere, _poolRoot.transform, _blastFlashMat);
        blast.gameObject.SetActive(false);
        _blastSpheres[index] = blast;
    }

    private void CreateMaterials()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        _orbCoreMat = new Material(litShader);
        _orbCoreMat.name = "Volatile_CoreMat";
        _orbCoreMat.EnableKeyword("_EMISSION");
        SetColor(_orbCoreMat, new Color(0.88f, 0.04f, 0.06f, 1f), 1.8f);

        _orbRingMat = new Material(litShader);
        _orbRingMat.name = "Volatile_RingMat";
        SetColor(_orbRingMat, new Color(0.14f, 0.11f, 0.13f, 1f), 0f);

        _blastFlashMat = new Material(litShader);
        _blastFlashMat.name = "Volatile_BlastMat";
        _blastFlashMat.EnableKeyword("_EMISSION");
        SetColor(_blastFlashMat, new Color(1.0f, 0.24f, 0.06f, 1f), 2.8f);
    }

    private void SetColor(Material mat, Color color, float emissionIntensity)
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

        if (emissionIntensity > 0f && mat.HasProperty("_EmissionColor") == true)
        {
            mat.SetColor("_EmissionColor", color * emissionIntensity);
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
