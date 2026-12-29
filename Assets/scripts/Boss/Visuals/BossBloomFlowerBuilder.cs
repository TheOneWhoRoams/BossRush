using System.Collections.Generic;
using UnityEngine;

public class BossBloomFlowerBuilder
{
    public const int PetalsPerFlower = 5;
    private const float OuterSocketMinDistance = 16f;

    private Material _stemBarkMat;
    private Material _petalMat;
    private Material _budGlowMat;
    private Material _outerFollowUpGlowMat;

    private bool _budHasBaseColor;
    private bool _budHasLegacyColor;
    private bool _budHasEmission;
    private float _lastBudIntensity = -1f;

    private bool _amberHasBaseColor;
    private bool _amberHasLegacyColor;
    private bool _amberHasEmission;
    private float _lastAmberIntensity = -1f;

    public Material BudGlowMat
    {
        get { return _budGlowMat; }
    }

    public Material OuterFollowUpGlowMat
    {
        get { return _outerFollowUpGlowMat; }
    }

    public void CreateMaterials()
    {
        Shader litShader = BossVfxMaterialUtility.FindLitShader();

        _stemBarkMat = new Material(litShader);
        _stemBarkMat.name = "Bloom_StemBarkMat";
        BossVfxMaterialUtility.SetPrimaryColor(_stemBarkMat, new Color(0.14f, 0.12f, 0.14f, 1f));

        _petalMat = new Material(litShader);
        _petalMat.name = "Bloom_PetalMat";
        BossVfxMaterialUtility.SetPrimaryColor(_petalMat, new Color(0.34f, 0.08f, 0.24f, 1f));

        _budGlowMat = new Material(litShader);
        _budGlowMat.name = "Bloom_CrimsonBudMat";
        _budGlowMat.EnableKeyword("_EMISSION");
        _budHasBaseColor = _budGlowMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        _budHasLegacyColor = _budGlowMat.HasProperty(BossVfxMaterialUtility.PropColor);
        _budHasEmission = _budGlowMat.HasProperty(BossVfxMaterialUtility.PropEmissionColor);
        _lastBudIntensity = -1f;
        ApplyGlowIntensity(false, 1.8f);

        _outerFollowUpGlowMat = new Material(litShader);
        _outerFollowUpGlowMat.name = "Bloom_OuterRuptureGlowMat";
        _outerFollowUpGlowMat.EnableKeyword("_EMISSION");
        _amberHasBaseColor = _outerFollowUpGlowMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        _amberHasLegacyColor = _outerFollowUpGlowMat.HasProperty(BossVfxMaterialUtility.PropColor);
        _amberHasEmission = _outerFollowUpGlowMat.HasProperty(BossVfxMaterialUtility.PropEmissionColor);
        _lastAmberIntensity = -1f;
        ApplyGlowIntensity(true, 2.2f);
    }

    public void CategorizeSpawnSockets(
        Transform[] spawnPoints,
        Vector3 trunkCenterXZ,
        float floorY,
        out Vector3[] outerSockets,
        out Vector3[] innerSockets)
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

        outerSockets = outerList.ToArray();
        innerSockets = innerList.ToArray();
    }

    public void BuildSingleFlower(
        int index,
        Transform poolParent,
        Transform[] flowerRoots,
        Transform[][] flowerPetals,
        Transform[] flowerBuds,
        Renderer[] flowerBudRenderers)
    {
        GameObject flowerObj = new GameObject("CorruptedFlower_" + index.ToString());
        flowerObj.transform.SetParent(poolParent, false);
        flowerRoots[index] = flowerObj.transform;

        Transform stem = BossVfxMaterialUtility.CreateVfxPrimitive("Stem", PrimitiveType.Cylinder, flowerObj.transform, _stemBarkMat);
        stem.localPosition = new Vector3(0f, 0.24f, 0f);
        stem.localScale = new Vector3(0.62f, 0.26f, 0.62f);

        Transform calyx = BossVfxMaterialUtility.CreateVfxPrimitive("Calyx", PrimitiveType.Cube, flowerObj.transform, _stemBarkMat);
        calyx.localPosition = new Vector3(0f, 0.44f, 0f);
        calyx.localRotation = Quaternion.Euler(0f, 22f, 0f);
        calyx.localScale = new Vector3(0.76f, 0.22f, 0.76f);

        Transform[] petals = new Transform[PetalsPerFlower];
        for (int p = 0; p < PetalsPerFlower; p++)
        {
            GameObject pivotObj = new GameObject("PetalPivot_" + p.ToString());
            pivotObj.transform.SetParent(flowerObj.transform, false);
            pivotObj.transform.localPosition = new Vector3(0f, 0.48f, 0f);

            Transform petalBlade = BossVfxMaterialUtility.CreateVfxPrimitive("PetalBlade", PrimitiveType.Cube, pivotObj.transform, _petalMat);
            petalBlade.localPosition = new Vector3(0f, 0.08f, 0.46f);
            petalBlade.localScale = new Vector3(0.42f, 0.10f, 0.88f);

            Transform petalTip = BossVfxMaterialUtility.CreateVfxPrimitive("PetalTip", PrimitiveType.Cube, pivotObj.transform, _stemBarkMat);
            petalTip.localPosition = new Vector3(0f, 0.12f, 0.96f);
            petalTip.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            petalTip.localScale = new Vector3(0.24f, 0.08f, 0.36f);

            petals[p] = pivotObj.transform;
        }

        flowerPetals[index] = petals;

        Transform bud = BossVfxMaterialUtility.CreateVfxPrimitive("FlowerBud", PrimitiveType.Sphere, flowerObj.transform, _budGlowMat);
        bud.localPosition = new Vector3(0f, 0.62f, 0f);
        bud.localScale = new Vector3(0.55f, 0.55f, 0.55f);
        flowerBuds[index] = bud;
        flowerBudRenderers[index] = bud.GetComponent<Renderer>();
    }

    public void ApplyGlowIntensity(bool isAmberFollowUp, float intensity)
    {
        if (isAmberFollowUp == true)
        {
            if (_outerFollowUpGlowMat == null)
            {
                return;
            }
            if (_lastAmberIntensity >= 0f && BossVfxMaterialUtility.FloatsAreClose(_lastAmberIntensity, intensity, BossVfxMaterialUtility.ChangeEpsilon) == true)
            {
                return;
            }

            Color amberCol = new Color(1.0f, 0.36f, 0.06f, 1f);
            if (_lastAmberIntensity < 0f)
            {
                WriteCachedBaseColor(_outerFollowUpGlowMat, _amberHasBaseColor, _amberHasLegacyColor, amberCol);
            }
            if (_amberHasEmission == true)
            {
                _outerFollowUpGlowMat.SetColor(BossVfxMaterialUtility.PropEmissionColor, amberCol * intensity);
            }
            _lastAmberIntensity = intensity;
        }
        else
        {
            if (_budGlowMat == null)
            {
                return;
            }
            if (_lastBudIntensity >= 0f && BossVfxMaterialUtility.FloatsAreClose(_lastBudIntensity, intensity, BossVfxMaterialUtility.ChangeEpsilon) == true)
            {
                return;
            }

            Color crimsonCol = new Color(0.86f, 0.04f, 0.06f, 1f);
            if (_lastBudIntensity < 0f)
            {
                WriteCachedBaseColor(_budGlowMat, _budHasBaseColor, _budHasLegacyColor, crimsonCol);
            }
            if (_budHasEmission == true)
            {
                _budGlowMat.SetColor(BossVfxMaterialUtility.PropEmissionColor, crimsonCol * intensity);
            }
            _lastBudIntensity = intensity;
        }
    }

    public void DisposeMaterials()
    {
        BossVfxMaterialUtility.DestroyMaterial(ref _stemBarkMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _petalMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _budGlowMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _outerFollowUpGlowMat);
        _lastBudIntensity = -1f;
        _lastAmberIntensity = -1f;
    }

    private void WriteCachedBaseColor(Material mat, bool hasBaseColor, bool hasLegacyColor, Color col)
    {
        if (hasBaseColor == true)
        {
            mat.SetColor(BossVfxMaterialUtility.PropBaseColor, col);
        }
        else if (hasLegacyColor == true)
        {
            mat.SetColor(BossVfxMaterialUtility.PropColor, col);
        }
    }
}
