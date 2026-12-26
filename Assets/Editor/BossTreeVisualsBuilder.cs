using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BossTreeVisualsBuilder
{
    private const string MaterialFolder = "Assets/Materials/BossTree";
    private const float LowerTrunkHeight = 3.25f;
    private const float CoreCenterY = 4.20f;
    private const float UpperTrunkBaseY = 5.10f;

    [MenuItem("BossRush/Build Corrupted Tree Boss Visuals")]
    public static void BuildTreeVisualsMenu()
    {
        BuildTreeVisualsInActiveScene();
    }

    public static string BuildTreeVisualsInActiveScene()
    {
        GameObject treeObj = GameObject.Find("tree");
        if (treeObj == null)
        {
            return "ERROR: Could not find 'tree' GameObject in active scene.";
        }

        Transform modelTransform = treeObj.transform.Find("model");
        Transform hittablesTransform = treeObj.transform.Find("model/Hittables");
        Transform trunkTransform = treeObj.transform.Find("model/Hittables/trunk");
        Transform sphereTransform = treeObj.transform.Find("model/Hittables/Sphere");
        Transform pivotCenterTransform = treeObj.transform.Find("model/PivotCenter");
        Transform rootsTransform = treeObj.transform.Find("model/roots");
        Transform glyphDangerTransform = treeObj.transform.Find("attacks/Glyph_danger");

        if (modelTransform == null || hittablesTransform == null || trunkTransform == null || sphereTransform == null || pivotCenterTransform == null)
        {
            return "ERROR: Missing expected hierarchy under tree/model.";
        }

        EnsureMaterialFolder();

        Material barkDarkMat = CreateOrUpdateMaterial("BossTree_BarkDark_Mat.mat", new Color(0.18f, 0.13f, 0.11f, 1f), 0.05f, 0.18f, false, Color.black);
        Material barkRidgeMat = CreateOrUpdateMaterial("BossTree_BarkRidge_Mat.mat", new Color(0.29f, 0.21f, 0.18f, 1f), 0.05f, 0.22f, false, Color.black);
        Material heartwoodMat = CreateOrUpdateMaterial("BossTree_Heartwood_Mat.mat", new Color(0.43f, 0.34f, 0.29f, 1f), 0.02f, 0.16f, false, Color.black);
        Material foliageDeepMat = CreateOrUpdateMaterial("BossTree_FoliageDeep_Mat.mat", new Color(0.10f, 0.23f, 0.24f, 1f), 0.0f, 0.15f, false, Color.black);
        Material foliageMidMat = CreateOrUpdateMaterial("BossTree_FoliageMid_Mat.mat", new Color(0.15f, 0.31f, 0.30f, 1f), 0.0f, 0.18f, false, Color.black);
        Material foliageVioletMat = CreateOrUpdateMaterial("BossTree_FoliageViolet_Mat.mat", new Color(0.30f, 0.18f, 0.38f, 1f), 0.05f, 0.24f, false, Color.black);
        Material arcaneSapMat = CreateOrUpdateMaterial("BossTree_ArcaneSap_Mat.mat", new Color(0.16f, 0.88f, 1.0f, 1f), 0.10f, 0.82f, true, new Color(0.28f, 1.45f, 1.85f, 1f));
        Material coreShellMat = CreateOrUpdateMaterial("BossTree_CoreShell_Mat.mat", new Color(0.08f, 0.06f, 0.14f, 1f), 0.38f, 0.78f, true, new Color(0.12f, 0.05f, 0.24f, 1f));
        Material coreEnergyMat = CreateOrUpdateMaterial("BossTree_CoreEnergy_Mat.mat", new Color(0.20f, 0.88f, 1.0f, 1f), 0.10f, 0.90f, true, new Color(0.35f, 1.65f, 2.0f, 1f));
        Material corruptionMagentaMat = CreateOrUpdateMaterial("BossTree_CorruptionMagenta_Mat.mat", new Color(1.0f, 0.16f, 0.38f, 1f), 0.08f, 0.76f, true, new Color(2.4f, 0.28f, 0.80f, 1f));
        Material socketWoodMat = CreateOrUpdateMaterial("BossTree_SocketWood_Mat.mat", new Color(0.21f, 0.16f, 0.15f, 1f), 0.05f, 0.20f, false, Color.black);

        Vector3 bossCenterWorld = new Vector3(trunkTransform.position.x, 0f, trunkTransform.position.z);
        int trunkLayer = trunkTransform.gameObject.layer;

        RebuildLowerTrunk(
            trunkTransform,
            bossCenterWorld,
            trunkLayer,
            barkDarkMat,
            barkRidgeMat,
            heartwoodMat,
            arcaneSapMat,
            corruptionMagentaMat
        );

        Renderer[] coreEnergyRenderers = RebuildCore(
            sphereTransform,
            bossCenterWorld,
            trunkLayer,
            coreShellMat,
            coreEnergyMat,
            corruptionMagentaMat
        );

        Transform[] barkSlabs;
        Transform barkRingRoot = RebuildOrbitingBarkRing(
            modelTransform,
            bossCenterWorld,
            trunkLayer,
            barkDarkMat,
            barkRidgeMat,
            arcaneSapMat,
            out barkSlabs
        );

        RebuildUpperTrunkAndCanopy(
            pivotCenterTransform,
            bossCenterWorld,
            trunkLayer,
            barkDarkMat,
            barkRidgeMat,
            heartwoodMat,
            arcaneSapMat,
            foliageDeepMat,
            foliageMidMat,
            foliageVioletMat,
            corruptionMagentaMat
        );

        if (rootsTransform != null)
        {
            RebuildSprawlingRoots(
                rootsTransform,
                bossCenterWorld,
                trunkLayer,
                barkDarkMat,
                barkRidgeMat,
                socketWoodMat,
                corruptionMagentaMat
            );
        }

        if (glyphDangerTransform != null)
        {
            RebuildGlyphDangerRunes(
                glyphDangerTransform,
                bossCenterWorld,
                trunkLayer,
                corruptionMagentaMat
            );
        }

        HideLegacySpherePivot(modelTransform);

        WireVisualController(
            treeObj,
            trunkTransform,
            pivotCenterTransform,
            sphereTransform,
            barkRingRoot,
            barkSlabs,
            coreEnergyRenderers
        );

        EditorUtility.SetDirty(treeObj);
        EditorSceneManager.MarkSceneDirty(treeObj.scene);
        AssetDatabase.SaveAssets();

        return "OK: Built Corrupted Arcane Tree visuals and wired BossTreeVisualController on " + treeObj.name + ".";
    }

    private static void EnsureMaterialFolder()
    {
        if (AssetDatabase.IsValidFolder("Assets/Materials") == false)
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        if (AssetDatabase.IsValidFolder(MaterialFolder) == false)
        {
            AssetDatabase.CreateFolder("Assets/Materials", "BossTree");
        }
    }

    private static Material CreateOrUpdateMaterial(
        string fileName,
        Color baseColor,
        float metallic,
        float smoothness,
        bool enableEmission,
        Color emissionColor)
    {
        string assetPath = MaterialFolder + "/" + fileName;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

        if (mat == null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                urpLit = Shader.Find("Standard");
            }

            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, assetPath);
        }

        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", baseColor);
        }

        if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", baseColor);
        }

        if (mat.HasProperty("_Metallic") == true)
        {
            mat.SetFloat("_Metallic", metallic);
        }

        if (mat.HasProperty("_Smoothness") == true)
        {
            mat.SetFloat("_Smoothness", smoothness);
        }

        if (enableEmission == true)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor") == true)
            {
                mat.SetColor("_EmissionColor", emissionColor);
            }
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor") == true)
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void RebuildLowerTrunk(
        Transform trunkTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material heartwoodMat,
        Material arcaneSapMat,
        Material corruptionMagentaMat)
    {
        RemoveMeshAndProBuilderComponents(trunkTransform.gameObject);
        RemoveColliders(trunkTransform.gameObject);
        ClearChildren(trunkTransform);

        trunkTransform.position = new Vector3(bossCenterWorld.x, LowerTrunkHeight * 0.5f, bossCenterWorld.z);
        trunkTransform.rotation = Quaternion.identity;
        trunkTransform.localScale = Vector3.one;

        CapsuleCollider trunkCollider = trunkTransform.gameObject.AddComponent<CapsuleCollider>();
        trunkCollider.center = Vector3.zero;
        trunkCollider.radius = 1.42f;
        trunkCollider.height = LowerTrunkHeight;
        trunkCollider.direction = 1;

        float baseY = -LowerTrunkHeight * 0.5f;

        CreatePart(trunkTransform, "LowerTrunkCore", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(2.42f, LowerTrunkHeight * 0.5f, 2.42f), barkDarkMat, layer);
        CreatePart(trunkTransform, "LowerCutHeartwood", PrimitiveType.Cylinder, new Vector3(0f, (LowerTrunkHeight * 0.5f) - 0.04f, 0f), Vector3.zero, new Vector3(2.15f, 0.06f, 2.15f), heartwoodMat, layer);
        CreatePart(trunkTransform, "LowerCutArcanePool", PrimitiveType.Cylinder, new Vector3(0f, (LowerTrunkHeight * 0.5f) + 0.02f, 0f), Vector3.zero, new Vector3(1.52f, 0.04f, 1.52f), arcaneSapMat, layer);

        int ribCount = 8;
        for (int i = 0; i < ribCount; i++)
        {
            float angleDeg = (360f / ribCount) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float ribHeight = LowerTrunkHeight - 0.10f + ((i % 2) * 0.18f);
            Vector3 ribPos = new Vector3(dir.x * 1.18f, baseY + (ribHeight * 0.5f), dir.z * 1.18f);
            Vector3 ribScale = new Vector3(0.46f, ribHeight, 0.34f);
            Vector3 ribEuler = new Vector3(0f, -angleDeg + 90f, 0f);
            CreatePart(trunkTransform, "BarkRib_" + i.ToString(), PrimitiveType.Cube, ribPos, ribEuler, ribScale, barkRidgeMat, layer);

            Vector3 buttressPos = new Vector3(dir.x * 1.48f, baseY + 0.42f, dir.z * 1.48f);
            Vector3 buttressEuler = new Vector3(26f, -angleDeg + 90f, 0f);
            CreatePart(trunkTransform, "RootButtress_" + i.ToString(), PrimitiveType.Cube, buttressPos, buttressEuler, new Vector3(0.56f, 1.15f, 0.50f), barkDarkMat, layer);

            if ((i % 2) == 0)
            {
                Vector3 veinPos = new Vector3(dir.x * 1.32f, baseY + 0.85f, dir.z * 1.32f);
                CreatePart(trunkTransform, "CorruptionVein_" + i.ToString(), PrimitiveType.Cube, veinPos, new Vector3(6f, -angleDeg + 90f, 0f), new Vector3(0.08f, 1.35f, 0.08f), corruptionMagentaMat, layer);
            }
        }

        int splinterCount = 10;
        for (int i = 0; i < splinterCount; i++)
        {
            float angleDeg = (360f / splinterCount) * i + 12f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float splinterHeight = 0.42f + ((i % 3) * 0.16f);
            Vector3 pos = new Vector3(dir.x * 1.12f, (LowerTrunkHeight * 0.5f) + (splinterHeight * 0.35f), dir.z * 1.12f);
            Vector3 euler = new Vector3(-12f - ((i % 2) * 8f), -angleDeg + 90f, 0f);
            Material mat = barkRidgeMat;
            if ((i % 2) == 1)
            {
                mat = barkDarkMat;
            }
            CreatePart(trunkTransform, "LowerSplinter_" + i.ToString(), PrimitiveType.Cube, pos, euler, new Vector3(0.28f, splinterHeight, 0.18f), mat, layer);
        }
    }

    private static Renderer[] RebuildCore(
        Transform sphereTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material coreShellMat,
        Material coreEnergyMat,
        Material corruptionMagentaMat)
    {
        RemoveMeshAndProBuilderComponents(sphereTransform.gameObject);
        RemoveColliders(sphereTransform.gameObject);
        ClearChildren(sphereTransform);

        sphereTransform.position = new Vector3(bossCenterWorld.x, CoreCenterY, bossCenterWorld.z);
        sphereTransform.rotation = Quaternion.identity;
        sphereTransform.localScale = Vector3.one;

        SphereCollider coreCol = sphereTransform.gameObject.AddComponent<SphereCollider>();
        coreCol.center = Vector3.zero;
        coreCol.radius = 0.72f;

        CreatePart(sphereTransform, "CoreShellA", PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 45f, 0f), new Vector3(0.82f, 0.82f, 0.82f), coreShellMat, layer);
        CreatePart(sphereTransform, "CoreShellB", PrimitiveType.Cube, Vector3.zero, new Vector3(-35f, 15f, 45f), new Vector3(0.76f, 0.76f, 0.76f), coreShellMat, layer);

        Transform energyA = CreatePart(sphereTransform, "CoreEnergyInner", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.92f, 0.92f, 0.92f), coreEnergyMat, layer);
        Transform energyB = CreatePart(sphereTransform, "CoreEnergyBandX", PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 45f, 0f), new Vector3(1.06f, 0.14f, 1.06f), coreEnergyMat, layer);
        Transform energyC = CreatePart(sphereTransform, "CoreEnergyBandY", PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 0f, 45f), new Vector3(0.14f, 1.06f, 1.06f), coreEnergyMat, layer);

        CreatePart(sphereTransform, "CoreCorruptionHaloA", PrimitiveType.Cube, Vector3.zero, new Vector3(18f, 22f, 12f), new Vector3(1.14f, 0.08f, 0.18f), corruptionMagentaMat, layer);
        CreatePart(sphereTransform, "CoreCorruptionHaloB", PrimitiveType.Cube, Vector3.zero, new Vector3(-18f, 112f, -12f), new Vector3(1.14f, 0.08f, 0.18f), corruptionMagentaMat, layer);

        Renderer[] energyRenderers = new Renderer[3];
        energyRenderers[0] = energyA.GetComponent<Renderer>();
        energyRenderers[1] = energyB.GetComponent<Renderer>();
        energyRenderers[2] = energyC.GetComponent<Renderer>();
        return energyRenderers;
    }

    private static Transform RebuildOrbitingBarkRing(
        Transform modelTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material arcaneSapMat,
        out Transform[] slabs)
    {
        Transform existing = modelTransform.Find("OrbitingBarkRing");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        GameObject ringObj = new GameObject("OrbitingBarkRing");
        ringObj.layer = layer;
        ringObj.transform.SetParent(modelTransform, true);
        ringObj.transform.position = new Vector3(bossCenterWorld.x, CoreCenterY, bossCenterWorld.z);
        ringObj.transform.rotation = Quaternion.identity;
        ringObj.transform.localScale = Vector3.one;

        int slabCount = 7;
        slabs = new Transform[slabCount];

        for (int i = 0; i < slabCount; i++)
        {
            float angle = ((Mathf.PI * 2f) / slabCount) * i;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float heightOffset = -0.10f;
            if ((i % 2) == 0)
            {
                heightOffset = 0.10f;
            }

            GameObject slabPivot = new GameObject("BarkSlab_" + i.ToString());
            slabPivot.layer = layer;
            slabPivot.transform.SetParent(ringObj.transform, false);
            slabPivot.transform.localPosition = new Vector3(dir.x * 1.15f, heightOffset, dir.z * 1.15f);
            slabPivot.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(-14f, 0f, 0f);
            slabPivot.transform.localScale = Vector3.one;

            float slabHeight = 1.05f + ((i % 3) * 0.16f);
            CreatePart(slabPivot.transform, "OuterBark", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.56f, slabHeight, 0.22f), barkDarkMat, layer);
            CreatePart(slabPivot.transform, "BarkCrest", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0.11f), Vector3.zero, new Vector3(0.32f, slabHeight * 0.78f, 0.12f), barkRidgeMat, layer);
            CreatePart(slabPivot.transform, "InnerArcaneGlow", PrimitiveType.Cube, new Vector3(0f, 0f, -0.10f), Vector3.zero, new Vector3(0.34f, slabHeight * 0.55f, 0.06f), arcaneSapMat, layer);

            slabs[i] = slabPivot.transform;
        }

        return ringObj.transform;
    }

    private static void RebuildUpperTrunkAndCanopy(
        Transform pivotCenterTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material heartwoodMat,
        Material arcaneSapMat,
        Material foliageDeepMat,
        Material foliageMidMat,
        Material foliageVioletMat,
        Material corruptionMagentaMat)
    {
        ClearChildren(pivotCenterTransform);

        pivotCenterTransform.position = new Vector3(bossCenterWorld.x, UpperTrunkBaseY, bossCenterWorld.z);
        pivotCenterTransform.rotation = Quaternion.identity;
        pivotCenterTransform.localScale = Vector3.one;

        float upperTrunkHeight = 2.85f;
        CreatePart(pivotCenterTransform, "UpperTrunkCore", PrimitiveType.Cylinder, new Vector3(0f, upperTrunkHeight * 0.5f, 0f), Vector3.zero, new Vector3(2.34f, upperTrunkHeight * 0.5f, 2.34f), barkDarkMat, layer);
        CreatePart(pivotCenterTransform, "UpperCutHeartwood", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(2.08f, 0.06f, 2.08f), heartwoodMat, layer);
        CreatePart(pivotCenterTransform, "UpperCutArcaneSeam", PrimitiveType.Cylinder, new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(1.48f, 0.04f, 1.48f), arcaneSapMat, layer);

        int ribCount = 8;
        for (int i = 0; i < ribCount; i++)
        {
            float angleDeg = (360f / ribCount) * i + 22f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            Vector3 ribPos = new Vector3(dir.x * 1.14f, upperTrunkHeight * 0.5f, dir.z * 1.14f);
            CreatePart(pivotCenterTransform, "UpperBarkRib_" + i.ToString(), PrimitiveType.Cube, ribPos, new Vector3(0f, -angleDeg + 90f, 0f), new Vector3(0.42f, upperTrunkHeight - 0.1f, 0.30f), barkRidgeMat, layer);
        }

        int splinterCount = 10;
        for (int i = 0; i < splinterCount; i++)
        {
            float angleDeg = (360f / splinterCount) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float splinterHeight = 0.44f + ((i % 3) * 0.16f);
            Vector3 pos = new Vector3(dir.x * 1.10f, -splinterHeight * 0.32f, dir.z * 1.10f);
            Vector3 euler = new Vector3(14f + ((i % 2) * 8f), -angleDeg + 90f, 0f);
            Material mat = barkRidgeMat;
            if ((i % 2) == 1)
            {
                mat = barkDarkMat;
            }
            CreatePart(pivotCenterTransform, "UpperSplinter_" + i.ToString(), PrimitiveType.Cube, pos, euler, new Vector3(0.28f, splinterHeight, 0.18f), mat, layer);
        }

        int boughCount = 5;
        for (int i = 0; i < boughCount; i++)
        {
            float angleDeg = (360f / boughCount) * i + 18f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            Vector3 boughPos = new Vector3(dir.x * 1.55f, upperTrunkHeight + 0.35f, dir.z * 1.55f);
            Vector3 boughEuler = new Vector3(44f, -angleDeg + 90f, 0f);
            CreatePart(pivotCenterTransform, "UpperBough_" + i.ToString(), PrimitiveType.Cube, boughPos, boughEuler, new Vector3(0.62f, 2.35f, 0.56f), barkDarkMat, layer);

            Vector3 podPos = new Vector3(dir.x * 2.25f, upperTrunkHeight + 0.60f, dir.z * 2.25f);
            CreatePart(pivotCenterTransform, "CorruptionPod_" + i.ToString(), PrimitiveType.Sphere, podPos, Vector3.zero, new Vector3(0.36f, 0.48f, 0.36f), corruptionMagentaMat, layer);
        }

        Transform canopyRoot = CreateEmptyChild(pivotCenterTransform, "Canopy", new Vector3(0f, upperTrunkHeight + 0.65f, 0f), layer);

        CreatePart(canopyRoot, "CanopyCore", PrimitiveType.Cube, new Vector3(0f, 0.65f, 0f), new Vector3(0f, 18f, 0f), new Vector3(4.6f, 1.65f, 4.6f), foliageDeepMat, layer);
        CreatePart(canopyRoot, "CanopyCrownTop", PrimitiveType.Cube, new Vector3(0f, 1.55f, 0f), new Vector3(0f, 45f, 0f), new Vector3(3.1f, 1.15f, 3.1f), foliageMidMat, layer);
        CreatePart(canopyRoot, "CanopyPeak", PrimitiveType.Cube, new Vector3(0.15f, 2.15f, -0.10f), new Vector3(6f, 12f, -5f), new Vector3(1.8f, 0.72f, 1.8f), foliageVioletMat, layer);

        int outerClusterCount = 7;
        for (int i = 0; i < outerClusterCount; i++)
        {
            float angleDeg = (360f / outerClusterCount) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float dist = 2.45f + ((i % 2) * 0.45f);
            float yOff = 0.25f + ((i % 3) * 0.28f);
            Vector3 pos = new Vector3(dir.x * dist, yOff, dir.z * dist);
            Vector3 scale = new Vector3(2.25f, 1.25f + ((i % 2) * 0.25f), 2.15f);
            Vector3 euler = new Vector3(8f, -angleDeg, -6f);

            Material clusterMat = foliageDeepMat;
            if ((i % 3) == 1)
            {
                clusterMat = foliageMidMat;
            }
            else if ((i % 3) == 2)
            {
                clusterMat = foliageVioletMat;
            }

            CreatePart(canopyRoot, "CanopyCluster_" + i.ToString(), PrimitiveType.Cube, pos, euler, scale, clusterMat, layer);
        }
    }

    private static void RebuildSprawlingRoots(
        Transform rootsTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material socketWoodMat,
        Material corruptionMagentaMat)
    {
        ClearChildren(rootsTransform);

        rootsTransform.position = new Vector3(bossCenterWorld.x, 0f, bossCenterWorld.z);
        rootsTransform.rotation = Quaternion.identity;
        rootsTransform.localScale = Vector3.one;

        int rootCount = 6;
        for (int i = 0; i < rootCount; i++)
        {
            float angleDeg = (360f / rootCount) * i + 15f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            Transform singleRoot = CreateEmptyChild(rootsTransform, "Root_" + i.ToString(), Vector3.zero, layer);
            singleRoot.localRotation = Quaternion.Euler(0f, -angleDeg + 90f, 0f);

            CreatePart(singleRoot, "Seg0", PrimitiveType.Cube, new Vector3(0f, 0.24f, 2.55f), new Vector3(5f, 0f, 0f), new Vector3(0.84f, 0.48f, 2.95f), barkDarkMat, layer);
            CreatePart(singleRoot, "Seg1", PrimitiveType.Cube, new Vector3(0.18f, 0.18f, 5.25f), new Vector3(3f, 8f, 0f), new Vector3(0.64f, 0.36f, 2.95f), barkRidgeMat, layer);
            CreatePart(singleRoot, "Seg2", PrimitiveType.Cube, new Vector3(0.42f, 0.13f, 7.95f), new Vector3(2f, -6f, 0f), new Vector3(0.46f, 0.26f, 2.85f), barkDarkMat, layer);
            CreatePart(singleRoot, "Seg3", PrimitiveType.Cube, new Vector3(0.24f, 0.09f, 10.45f), new Vector3(0f, 4f, 0f), new Vector3(0.32f, 0.18f, 2.55f), barkRidgeMat, layer);

            CreatePart(singleRoot, "RootVein0", PrimitiveType.Cube, new Vector3(0f, 0.47f, 2.65f), new Vector3(5f, 0f, 0f), new Vector3(0.10f, 0.06f, 2.35f), corruptionMagentaMat, layer);
            CreatePart(singleRoot, "RootVein1", PrimitiveType.Cube, new Vector3(0.18f, 0.35f, 5.30f), new Vector3(3f, 8f, 0f), new Vector3(0.08f, 0.05f, 2.25f), corruptionMagentaMat, layer);

            Transform socket = CreateEmptyChild(singleRoot, "DormantFlowerSocket_" + i.ToString(), new Vector3(0.26f, 0f, 11.95f), layer);
            CreatePart(socket, "SocketBase", PrimitiveType.Cylinder, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(1.35f, 0.10f, 1.35f), socketWoodMat, layer);
            CreatePart(socket, "SocketRim", PrimitiveType.Cylinder, new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(1.10f, 0.08f, 1.10f), barkRidgeMat, layer);
            CreatePart(socket, "SocketBud", PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.54f, 0.28f, 0.54f), corruptionMagentaMat, layer);
        }
    }

    private static void RebuildGlyphDangerRunes(
        Transform glyphDangerTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material corruptionMagentaMat)
    {
        ClearChildren(glyphDangerTransform);

        glyphDangerTransform.position = new Vector3(bossCenterWorld.x, 1.62f, bossCenterWorld.z);
        glyphDangerTransform.rotation = Quaternion.identity;
        glyphDangerTransform.localScale = Vector3.one;

        int glyphCount = 6;
        float glyphRadius = 1.44f;

        for (int i = 0; i < glyphCount; i++)
        {
            float angleDeg = (360f / glyphCount) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            Transform glyphRoot = CreateEmptyChild(glyphDangerTransform, "RuneGlyph_" + i.ToString(), new Vector3(dir.x * glyphRadius, 0f, dir.z * glyphRadius), layer);
            glyphRoot.localRotation = Quaternion.LookRotation(dir, Vector3.up);

            // Carved arcane warning rune: tall exclamation core + diamond ward framing
            CreatePart(glyphRoot, "RuneStem", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.16f, 0.88f, 0.08f), corruptionMagentaMat, layer);
            CreatePart(glyphRoot, "RuneDot", PrimitiveType.Cube, new Vector3(0f, -0.44f, 0f), new Vector3(0f, 0f, 45f), new Vector3(0.20f, 0.20f, 0.08f), corruptionMagentaMat, layer);
            CreatePart(glyphRoot, "RuneWingLeft", PrimitiveType.Cube, new Vector3(-0.24f, 0.08f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.08f, 0.44f, 0.07f), corruptionMagentaMat, layer);
            CreatePart(glyphRoot, "RuneWingRight", PrimitiveType.Cube, new Vector3(0.24f, 0.08f, 0f), new Vector3(0f, 0f, -22f), new Vector3(0.08f, 0.44f, 0.07f), corruptionMagentaMat, layer);
        }
    }

    private static void HideLegacySpherePivot(Transform modelTransform)
    {
        Transform legacy = modelTransform.Find("sphere pivot");
        if (legacy != null)
        {
            legacy.gameObject.SetActive(false);
        }
    }

    private static void WireVisualController(
        GameObject treeObj,
        Transform trunkTransform,
        Transform pivotCenterTransform,
        Transform sphereTransform,
        Transform barkRingRoot,
        Transform[] barkSlabs,
        Renderer[] coreEnergyRenderers)
    {
        BossTreeVisualController ctrl = treeObj.GetComponent<BossTreeVisualController>();
        if (ctrl == null)
        {
            ctrl = treeObj.AddComponent<BossTreeVisualController>();
        }

        GameObject playerObj = GameObject.Find("Player");
        Transform playerTransform = null;
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }

        Collider coreCollider = sphereTransform.GetComponent<Collider>();

        SerializedObject so = new SerializedObject(ctrl);
        SetObjectRef(so, "trunkAnchor", trunkTransform);
        SetObjectRef(so, "upperTrunkPivot", pivotCenterTransform);
        SetObjectRef(so, "corePivot", sphereTransform);
        SetObjectRef(so, "coreCollider", coreCollider);
        SetObjectRef(so, "orbitingBarkRing", barkRingRoot);
        SetObjectRef(so, "playerTransform", playerTransform);

        SerializedProperty slabsProp = so.FindProperty("orbitingBarkSlabs");
        if (slabsProp != null)
        {
            slabsProp.arraySize = barkSlabs.Length;
            for (int i = 0; i < barkSlabs.Length; i++)
            {
                slabsProp.GetArrayElementAtIndex(i).objectReferenceValue = barkSlabs[i];
            }
        }

        SerializedProperty energyProp = so.FindProperty("coreEnergyRenderers");
        if (energyProp != null)
        {
            energyProp.arraySize = coreEnergyRenderers.Length;
            for (int i = 0; i < coreEnergyRenderers.Length; i++)
            {
                energyProp.GetArrayElementAtIndex(i).objectReferenceValue = coreEnergyRenderers[i];
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectRef(SerializedObject so, string propName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
    }

    private static void RemoveMeshAndProBuilderComponents(GameObject obj)
    {
        DestroyComponentsByTypeName(obj, "ProBuilderShape");
        DestroyComponentsByTypeName(obj, "ProBuilderMesh");
        DestroyComponentsByTypeName(obj, "MeshRenderer");
        DestroyComponentsByTypeName(obj, "MeshFilter");
    }

    private static void DestroyComponentsByTypeName(GameObject obj, string targetTypeName)
    {
        Component[] all = obj.GetComponents<Component>();
        for (int i = all.Length - 1; i >= 0; i--)
        {
            Component c = all[i];
            if (c == null)
            {
                continue;
            }

            if (c.GetType().Name == targetTypeName)
            {
                Object.DestroyImmediate(c);
            }
        }
    }

    private static void RemoveColliders(GameObject obj)
    {
        Collider[] cols = obj.GetComponents<Collider>();
        for (int i = cols.Length - 1; i >= 0; i--)
        {
            if (cols[i] != null)
            {
                Object.DestroyImmediate(cols[i]);
            }
        }
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            Object.DestroyImmediate(child.gameObject);
        }
    }

    private static Transform CreateEmptyChild(Transform parent, string childName, Vector3 localPos, int layer)
    {
        GameObject obj = new GameObject(childName);
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;
        return obj.transform;
    }

    private static Transform CreatePart(
        Transform parent,
        string partName,
        PrimitiveType primitive,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat,
        int layer)
    {
        GameObject obj = GameObject.CreatePrimitive(primitive);
        obj.name = partName;
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.Euler(localEuler);
        obj.transform.localScale = localScale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
        }

        return obj.transform;
    }
}
