using System.Collections.Generic;
using UnityEngine;

public class BossVolatilePoolVisuals
{
    private GameObject _poolRoot;
    private Material _orbCoreMat;
    private Material _orbRingMat;
    private Material _blastFlashMat;
    private MaterialPropertyBlock _orbPropBlock;

    private Transform[] _orbRoots;
    private Transform[] _orbRingA;
    private Transform[] _orbRingB;
    private Renderer[] _orbCoreRenderers;
    private Transform[] _blastSpheres;

    private Color[] _lastOrbColors;
    private float[] _lastOrbEmissions;
    private bool[] _hasOrbColor;
    private int _capacity;

    public void Build(Transform parentTransform, string ownerName, int poolCapacity)
    {
        Dispose();

        _capacity = poolCapacity;
        _poolRoot = new GameObject(ownerName + "_VolatileOrbsPool");
        if (parentTransform != null)
        {
            _poolRoot.transform.SetParent(parentTransform, true);
        }

        _orbPropBlock = new MaterialPropertyBlock();
        _orbRoots = new Transform[poolCapacity];
        _orbRingA = new Transform[poolCapacity];
        _orbRingB = new Transform[poolCapacity];
        _orbCoreRenderers = new Renderer[poolCapacity];
        _blastSpheres = new Transform[poolCapacity];
        _lastOrbColors = new Color[poolCapacity];
        _lastOrbEmissions = new float[poolCapacity];
        _hasOrbColor = new bool[poolCapacity];

        CreateMaterials();

        for (int i = 0; i < poolCapacity; i++)
        {
            BuildOrbInstance(i);
        }
    }

    public void ShowOrbForSpawn(int slot, Vector3 spawnPosition, float baseScale)
    {
        if (_orbRoots != null && _orbRoots[slot] != null)
        {
            _orbRoots[slot].position = spawnPosition;
            _orbRoots[slot].localScale = new Vector3(baseScale, baseScale, baseScale);
            _orbRoots[slot].gameObject.SetActive(true);
        }

        if (_blastSpheres != null && _blastSpheres[slot] != null)
        {
            _blastSpheres[slot].gameObject.SetActive(false);
        }

        _hasOrbColor[slot] = false;
        ApplyOrbColor(slot, new Color(0.88f, 0.04f, 0.06f, 1f), 1.8f);
    }

    public void UpdateOrbTransform(int slot, Vector3 position, float scale, float spinAngle)
    {
        if (_orbRoots == null || _orbRoots[slot] == null)
        {
            return;
        }

        _orbRoots[slot].position = position;
        _orbRoots[slot].localScale = new Vector3(scale, scale, scale);

        if (_orbRingA[slot] != null)
        {
            _orbRingA[slot].localRotation = Quaternion.Euler(spinAngle, spinAngle * 0.6f, 0f);
        }

        if (_orbRingB[slot] != null)
        {
            _orbRingB[slot].localRotation = Quaternion.Euler(-spinAngle * 0.7f, 0f, spinAngle);
        }
    }

    public void ApplyOrbColor(int slot, Color color, float emissionIntensity)
    {
        if (_orbCoreRenderers == null || _orbPropBlock == null)
        {
            return;
        }

        Renderer r = _orbCoreRenderers[slot];
        if (r == null)
        {
            return;
        }

        if (_hasOrbColor[slot] == true
            && BossVfxMaterialUtility.ColorsAreClose(_lastOrbColors[slot], color, BossVfxMaterialUtility.ChangeEpsilon) == true
            && BossVfxMaterialUtility.FloatsAreClose(_lastOrbEmissions[slot], emissionIntensity, BossVfxMaterialUtility.ChangeEpsilon) == true)
        {
            return;
        }

        _hasOrbColor[slot] = true;
        _lastOrbColors[slot] = color;
        _lastOrbEmissions[slot] = emissionIntensity;

        _orbPropBlock.Clear();
        _orbPropBlock.SetColor(BossVfxMaterialUtility.PropBaseColor, color);
        _orbPropBlock.SetColor(BossVfxMaterialUtility.PropColor, color);
        _orbPropBlock.SetColor(BossVfxMaterialUtility.PropEmissionColor, color * emissionIntensity);
        r.SetPropertyBlock(_orbPropBlock);
    }

    public void ShowDetonationFlash(int slot, Vector3 blastCenter)
    {
        if (_orbRoots != null && _orbRoots[slot] != null)
        {
            _orbRoots[slot].gameObject.SetActive(false);
        }

        if (_blastSpheres != null && _blastSpheres[slot] != null)
        {
            _blastSpheres[slot].position = blastCenter;
            _blastSpheres[slot].localScale = new Vector3(0.8f, 0.8f, 0.8f);
            _blastSpheres[slot].gameObject.SetActive(true);
        }
    }

    public void UpdateBlastFlashScale(int slot, float scale)
    {
        if (_blastSpheres != null && _blastSpheres[slot] != null)
        {
            _blastSpheres[slot].localScale = new Vector3(scale, scale, scale);
        }
    }

    public void HideBlastFlash(int slot)
    {
        if (_blastSpheres != null && _blastSpheres[slot] != null)
        {
            _blastSpheres[slot].gameObject.SetActive(false);
        }
    }

    public void HideAll()
    {
        for (int i = 0; i < _capacity; i++)
        {
            if (_hasOrbColor != null)
            {
                _hasOrbColor[i] = false;
            }
            if (_orbRoots != null && _orbRoots[i] != null)
            {
                _orbRoots[i].gameObject.SetActive(false);
            }
            if (_blastSpheres != null && _blastSpheres[i] != null)
            {
                _blastSpheres[i].gameObject.SetActive(false);
            }
        }
    }

    public void ApplyBlastSphereDamage(
        BossContext context,
        Vector3 blastCenter,
        float blastRadius,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpForce)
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
            blastRadius,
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

            damageable.TakeDamage(damage);

            if (targetRes != null && targetRes.IsDead() == false)
            {
                if (poiseDamage > 0f)
                {
                    targetRes.TakePoiseDamage(poiseDamage);
                }

                PlayerMotor motor = col.GetComponentInParent<PlayerMotor>();
                if (motor != null && (knockbackForce > 0f || knockbackUpForce > 0f))
                {
                    Vector3 pushDir = motor.transform.position - blastCenter;
                    pushDir.y = 0f;
                    motor.ApplyKnockback(pushDir, knockbackForce, knockbackUpForce);
                }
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

        BossVfxMaterialUtility.DestroyMaterial(ref _orbCoreMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _orbRingMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _blastFlashMat);

        _orbPropBlock = null;
        _orbRoots = null;
        _orbRingA = null;
        _orbRingB = null;
        _orbCoreRenderers = null;
        _blastSpheres = null;
        _lastOrbColors = null;
        _lastOrbEmissions = null;
        _hasOrbColor = null;
        _capacity = 0;
    }

    private void BuildOrbInstance(int index)
    {
        GameObject rootObj = new GameObject("VolatileOrb_" + index.ToString());
        rootObj.transform.SetParent(_poolRoot.transform, false);
        _orbRoots[index] = rootObj.transform;

        Transform core = BossVfxMaterialUtility.CreateVfxPrimitive("Core", PrimitiveType.Sphere, rootObj.transform, _orbCoreMat);
        core.localScale = Vector3.one;
        _orbCoreRenderers[index] = core.GetComponent<Renderer>();

        Transform ringA = BossVfxMaterialUtility.CreateVfxPrimitive("ThornBandA", PrimitiveType.Cube, rootObj.transform, _orbRingMat);
        ringA.localScale = new Vector3(1.42f, 0.14f, 0.20f);
        _orbRingA[index] = ringA;

        Transform ringB = BossVfxMaterialUtility.CreateVfxPrimitive("ThornBandB", PrimitiveType.Cube, rootObj.transform, _orbRingMat);
        ringB.localScale = new Vector3(0.20f, 0.14f, 1.42f);
        _orbRingB[index] = ringB;

        Transform blast = BossVfxMaterialUtility.CreateVfxPrimitive("VolatileBlast_" + index.ToString(), PrimitiveType.Sphere, _poolRoot.transform, _blastFlashMat);
        blast.gameObject.SetActive(false);
        _blastSpheres[index] = blast;
    }

    private void CreateMaterials()
    {
        Shader litShader = BossVfxMaterialUtility.FindLitShader();

        _orbCoreMat = new Material(litShader);
        _orbCoreMat.name = "Volatile_CoreMat";
        _orbCoreMat.EnableKeyword("_EMISSION");
        BossVfxMaterialUtility.SetColorAndEmission(_orbCoreMat, new Color(0.88f, 0.04f, 0.06f, 1f), 1.8f);

        _orbRingMat = new Material(litShader);
        _orbRingMat.name = "Volatile_RingMat";
        BossVfxMaterialUtility.SetColorAndEmission(_orbRingMat, new Color(0.14f, 0.11f, 0.13f, 1f), 0f);

        _blastFlashMat = new Material(litShader);
        _blastFlashMat.name = "Volatile_BlastMat";
        _blastFlashMat.EnableKeyword("_EMISSION");
        BossVfxMaterialUtility.SetColorAndEmission(_blastFlashMat, new Color(1.0f, 0.24f, 0.06f, 1f), 2.8f);
    }
}
