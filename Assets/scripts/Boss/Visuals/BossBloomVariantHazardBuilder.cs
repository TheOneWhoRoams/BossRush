using UnityEngine;

public class BossBloomVariantHazardBuilder
{
    public const int MaxMines = 6;
    public const float PursuitOrbRadius = 0.78f;
    public const float MineTriggerRadius = 2.30f;

    private Material _pursuitCoreMat;
    private Material _pursuitRingMat;
    private Material _mineBarkMat;
    private Material _mineBudMat;
    private Material _mineRingMat;
    private Material _mineBlastMat;

    public void CreateMaterials()
    {
        Shader litShader = BossVfxMaterialUtility.FindLitShader();

        _pursuitCoreMat = new Material(litShader);
        _pursuitCoreMat.name = "Bloom_PursuitOrbCoreMat";
        _pursuitCoreMat.EnableKeyword("_EMISSION");
        BossVfxMaterialUtility.SetColorAndEmission(_pursuitCoreMat, new Color(0.72f, 0.06f, 0.42f, 1f), 2.4f);

        _pursuitRingMat = new Material(litShader);
        _pursuitRingMat.name = "Bloom_PursuitOrbRingMat";
        _pursuitRingMat.EnableKeyword("_EMISSION");
        BossVfxMaterialUtility.SetColorAndEmission(_pursuitRingMat, new Color(0.18f, 0.08f, 0.22f, 1f), 0.35f);

        _mineBarkMat = new Material(litShader);
        _mineBarkMat.name = "Bloom_MineBarkMat";
        BossVfxMaterialUtility.SetColorAndEmission(_mineBarkMat, new Color(0.18f, 0.11f, 0.14f, 1f), 0f);

        _mineBudMat = new Material(litShader);
        _mineBudMat.name = "Bloom_MineBudMat";
        _mineBudMat.EnableKeyword("_EMISSION");
        BossVfxMaterialUtility.SetColorAndEmission(_mineBudMat, new Color(1.0f, 0.28f, 0.06f, 1f), 2.2f);

        _mineRingMat = CreateTransparentUnlit("Bloom_MineTriggerRingMat", new Color(1.0f, 0.28f, 0.08f, 0.24f));
        _mineBlastMat = CreateTransparentUnlit("Bloom_MineBlastMat", new Color(1.0f, 0.42f, 0.08f, 0.65f));
    }

    public void BuildPursuitOrb(
        Transform rootParent,
        out Transform pursuitRoot,
        out Transform pursuitRingA,
        out Transform pursuitRingB)
    {
        GameObject orbObj = new GameObject("PursuitOrb");
        orbObj.transform.SetParent(rootParent, false);
        pursuitRoot = orbObj.transform;

        Transform core = BossVfxMaterialUtility.CreateVfxPrimitive("CoreSphere", PrimitiveType.Sphere, pursuitRoot, _pursuitCoreMat);
        core.localScale = new Vector3(PursuitOrbRadius * 2f, PursuitOrbRadius * 2f, PursuitOrbRadius * 2f);

        GameObject ringAObj = new GameObject("OrbitRingA");
        ringAObj.transform.SetParent(pursuitRoot, false);
        pursuitRingA = ringAObj.transform;

        GameObject ringBObj = new GameObject("OrbitRingB");
        ringBObj.transform.SetParent(pursuitRoot, false);
        pursuitRingB = ringBObj.transform;

        for (int i = 0; i < 6; i++)
        {
            float angle = (Mathf.PI * 2f / 6f) * i;
            float r = PursuitOrbRadius * 1.25f;

            Transform shardA = BossVfxMaterialUtility.CreateVfxPrimitive("ShardA_" + i.ToString(), PrimitiveType.Cube, pursuitRingA, _pursuitRingMat);
            shardA.localPosition = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            shardA.localRotation = Quaternion.Euler(20f, -angle * Mathf.Rad2Deg, 35f);
            shardA.localScale = new Vector3(0.22f, 0.16f, 0.52f);

            Transform shardB = BossVfxMaterialUtility.CreateVfxPrimitive("ShardB_" + i.ToString(), PrimitiveType.Cube, pursuitRingB, _pursuitRingMat);
            shardB.localPosition = new Vector3(0f, Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            shardB.localRotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 30f, 15f);
            shardB.localScale = new Vector3(0.18f, 0.22f, 0.46f);
        }

        orbObj.SetActive(false);
    }

    public void BuildMinePool(
        Transform rootParent,
        Transform[] mineRoots,
        Transform[] mineBuds,
        Transform[] mineBlastSpheres,
        Renderer[] mineBlastRenderers)
    {
        for (int i = 0; i < MaxMines; i++)
        {
            GameObject mineObj = new GameObject("BloomMine_" + i.ToString());
            mineObj.transform.SetParent(rootParent, false);
            mineRoots[i] = mineObj.transform;

            Transform calyx = BossVfxMaterialUtility.CreateVfxPrimitive("MineCalyx", PrimitiveType.Cylinder, mineObj.transform, _mineBarkMat);
            calyx.localPosition = new Vector3(0f, 0.22f, 0f);
            calyx.localScale = new Vector3(0.95f, 0.22f, 0.95f);

            for (int p = 0; p < 5; p++)
            {
                float yaw = (360f / 5f) * p;
                Transform petal = BossVfxMaterialUtility.CreateVfxPrimitive("MinePetal_" + p.ToString(), PrimitiveType.Cube, mineObj.transform, _mineBarkMat);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(28f, 0f, 0f);
                petal.localRotation = rot;
                petal.localPosition = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.58f, 0.34f, Mathf.Cos(yaw * Mathf.Deg2Rad) * 0.58f);
                petal.localScale = new Vector3(0.36f, 0.12f, 0.85f);
            }

            Transform bud = BossVfxMaterialUtility.CreateVfxPrimitive("MineBud", PrimitiveType.Sphere, mineObj.transform, _mineBudMat);
            bud.localPosition = new Vector3(0f, 0.52f, 0f);
            bud.localScale = new Vector3(0.62f, 0.62f, 0.62f);
            mineBuds[i] = bud;

            Transform ringDisc = BossVfxMaterialUtility.CreateVfxPrimitive("TriggerRing", PrimitiveType.Cylinder, mineObj.transform, _mineRingMat);
            ringDisc.localPosition = new Vector3(0f, 0.04f, 0f);
            ringDisc.localScale = new Vector3(MineTriggerRadius * 2f, 0.02f, MineTriggerRadius * 2f);

            Transform blast = BossVfxMaterialUtility.CreateVfxPrimitive("BlastFlash", PrimitiveType.Sphere, mineObj.transform, _mineBlastMat);
            blast.localPosition = new Vector3(0f, 0.5f, 0f);
            blast.localScale = Vector3.one;
            mineBlastSpheres[i] = blast;

            Renderer blastRenderer = blast.GetComponent<Renderer>();
            mineBlastRenderers[i] = blastRenderer;
            if (blastRenderer != null)
            {
                blastRenderer.enabled = false;
            }

            mineObj.SetActive(false);
        }
    }

    public void DisposeMaterials()
    {
        BossVfxMaterialUtility.DestroyMaterial(ref _pursuitCoreMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _pursuitRingMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _mineBarkMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _mineBudMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _mineRingMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _mineBlastMat);
    }

    private Material CreateTransparentUnlit(string matName, Color col)
    {
        Shader shader = BossVfxMaterialUtility.FindUnlitShader(false);
        Material mat = new Material(shader);
        mat.name = matName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, false, 0);
        BossVfxMaterialUtility.SetPrimaryColor(mat, col);
        return mat;
    }
}
