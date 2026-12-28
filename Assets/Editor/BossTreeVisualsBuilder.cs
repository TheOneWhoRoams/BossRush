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
        Transform flowerBedsTransform = treeObj.transform.Find("model/FlowerBeds");
        Transform glyphDangerTransform = treeObj.transform.Find("attacks/Glyph_danger");

        if (modelTransform == null || hittablesTransform == null || trunkTransform == null || sphereTransform == null || pivotCenterTransform == null)
        {
            return "ERROR: Missing expected hierarchy under tree/model.";
        }

        EnsureMaterialFolder();

        Material barkDarkMat = CreateOrUpdateMaterial("BossTree_BarkDark_Mat.mat", new Color(0.17f, 0.12f, 0.10f, 1f), 0.04f, 0.16f, false, Color.black);
        Material barkRidgeMat = CreateOrUpdateMaterial("BossTree_BarkRidge_Mat.mat", new Color(0.28f, 0.20f, 0.16f, 1f), 0.04f, 0.20f, false, Color.black);
        Material barkMossMat = CreateOrUpdateMaterial("BossTree_BarkMoss_Mat.mat", new Color(0.14f, 0.19f, 0.17f, 1f), 0.02f, 0.14f, false, Color.black);
        Material heartwoodMat = CreateOrUpdateMaterial("BossTree_Heartwood_Mat.mat", new Color(0.43f, 0.34f, 0.28f, 1f), 0.02f, 0.15f, false, Color.black);
        Material soilDarkMat = CreateOrUpdateMaterial("BossTree_SoilDark_Mat.mat", new Color(0.13f, 0.10f, 0.12f, 1f), 0.0f, 0.08f, false, Color.black);
        Material soilMossMat = CreateOrUpdateMaterial("BossTree_SoilMoss_Mat.mat", new Color(0.17f, 0.15f, 0.21f, 1f), 0.0f, 0.12f, false, Color.black);
        Material foliageDeepMat = CreateOrUpdateMaterial("BossTree_FoliageDeep_Mat.mat", new Color(0.10f, 0.23f, 0.24f, 1f), 0.0f, 0.15f, false, Color.black);
        Material foliageMidMat = CreateOrUpdateMaterial("BossTree_FoliageMid_Mat.mat", new Color(0.15f, 0.31f, 0.30f, 1f), 0.0f, 0.18f, false, Color.black);
        Material foliageVioletMat = CreateOrUpdateMaterial("BossTree_FoliageViolet_Mat.mat", new Color(0.30f, 0.18f, 0.38f, 1f), 0.05f, 0.24f, false, Color.black);
        Material arcaneSapMat = CreateOrUpdateMaterial("BossTree_ArcaneSap_Mat.mat", new Color(0.16f, 0.88f, 1.0f, 1f), 0.10f, 0.82f, true, new Color(0.28f, 1.45f, 1.85f, 1f));
        Material coreShellMat = CreateOrUpdateMaterial("BossTree_CoreShell_Mat.mat", new Color(0.08f, 0.06f, 0.14f, 1f), 0.38f, 0.78f, true, new Color(0.12f, 0.05f, 0.24f, 1f));
        Material coreEnergyMat = CreateOrUpdateMaterial("BossTree_CoreEnergy_Mat.mat", new Color(0.20f, 0.88f, 1.0f, 1f), 0.10f, 0.90f, true, new Color(0.35f, 1.65f, 2.0f, 1f));
        Material corruptionMagentaMat = CreateOrUpdateMaterial("BossTree_CorruptionMagenta_Mat.mat", new Color(1.0f, 0.16f, 0.38f, 1f), 0.08f, 0.76f, true, new Color(2.4f, 0.28f, 0.80f, 1f));

        Vector3 bossCenterWorld = new Vector3(trunkTransform.position.x, 0f, trunkTransform.position.z);
        int trunkLayer = trunkTransform.gameObject.layer;

        RebuildLowerTrunk(
            trunkTransform,
            bossCenterWorld,
            trunkLayer,
            barkDarkMat,
            barkRidgeMat,
            barkMossMat,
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
            barkMossMat,
            heartwoodMat,
            arcaneSapMat,
            out barkSlabs
        );

        RebuildUpperTrunkAndCanopy(
            pivotCenterTransform,
            bossCenterWorld,
            trunkLayer,
            barkDarkMat,
            barkRidgeMat,
            barkMossMat,
            heartwoodMat,
            arcaneSapMat,
            foliageDeepMat,
            foliageMidMat,
            foliageVioletMat,
            corruptionMagentaMat
        );

        if (rootsTransform != null)
        {
            RebuildSprawlingRootsAndFlowerbeds(
                rootsTransform,
                flowerBedsTransform,
                bossCenterWorld,
                trunkLayer,
                barkDarkMat,
                barkRidgeMat,
                barkMossMat,
                soilDarkMat,
                soilMossMat,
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

        return "OK: Built organic Corrupted Arcane Tree bark, full-arena roots, and flowerbed cradles on " + treeObj.name + ".";
    }

    private static float Hash01(int seed)
    {
        float val = Mathf.Sin((seed * 127.1f) + 311.7f) * 43758.5453f;
        return val - Mathf.Floor(val);
    }

    private static float HashRange(int seed, float minVal, float maxVal)
    {
        return Mathf.Lerp(minVal, maxVal, Hash01(seed));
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
        Material barkMossMat,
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
        trunkCollider.radius = 1.44f;
        trunkCollider.height = LowerTrunkHeight;
        trunkCollider.direction = 1;

        float baseY = -LowerTrunkHeight * 0.5f;
        float topY = LowerTrunkHeight * 0.5f;

        // Slightly offset organic inner trunk mass (breaks smooth cylindrical symmetry)
        CreatePart(trunkTransform, "LowerTrunkCore", PrimitiveType.Cylinder, new Vector3(0f, -0.02f, 0f), new Vector3(1.5f, 0f, -1.2f), new Vector3(2.38f, LowerTrunkHeight * 0.49f, 2.26f), barkDarkMat, layer);
        CreatePart(trunkTransform, "LowerTrunkSwell", PrimitiveType.Cylinder, new Vector3(0.08f, baseY + 0.65f, -0.06f), new Vector3(-2f, 22f, 2.5f), new Vector3(2.68f, 0.72f, 2.52f), barkDarkMat, layer);
        CreatePart(trunkTransform, "LowerCutHeartwood", PrimitiveType.Cylinder, new Vector3(0f, topY - 0.05f, 0f), new Vector3(2.2f, 0f, -1.8f), new Vector3(2.08f, 0.07f, 1.98f), heartwoodMat, layer);
        CreatePart(trunkTransform, "LowerCutArcanePool", PrimitiveType.Cylinder, new Vector3(0.05f, topY + 0.01f, -0.04f), new Vector3(1.5f, 0f, -1.2f), new Vector3(1.42f, 0.04f, 1.32f), arcaneSapMat, layer);

        // Staggered, slightly twisted gnarled bark slabs wrapping organically around the trunk
        int slabCount = 20;
        for (int i = 0; i < slabCount; i++)
        {
            int seed = 100 + (i * 17);
            float baseAngle = ((360f / slabCount) * i) + HashRange(seed + 1, -11f, 11f);
            float angleRad = baseAngle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float slabHeight = HashRange(seed + 2, 1.05f, 2.55f);
            float slabWidth = HashRange(seed + 3, 0.28f, 0.66f);
            float slabDepth = HashRange(seed + 4, 0.20f, 0.42f);
            float verticalPos = baseY + (slabHeight * 0.5f) + HashRange(seed + 5, 0.0f, Mathf.Max(0.1f, LowerTrunkHeight - slabHeight - 0.08f));
            float radialDist = HashRange(seed + 6, 1.04f, 1.24f);

            // Slight spiral lean and pitch variation so bark looks grown, not machined
            float spiralRoll = HashRange(seed + 7, 3.5f, 10.5f);
            float radialPitch = HashRange(seed + 8, -7f, 8f);
            float yawJitter = HashRange(seed + 9, -10f, 10f);

            Material slabMat = PickBarkMaterial(seed + 10, barkDarkMat, barkRidgeMat, barkMossMat);

            Vector3 pos = new Vector3(dir.x * radialDist, verticalPos, dir.z * radialDist);
            Vector3 euler = new Vector3(radialPitch, -baseAngle + 90f + yawJitter, spiralRoll);
            CreatePart(trunkTransform, "GnarledBark_" + i.ToString(), PrimitiveType.Cube, pos, euler, new Vector3(slabWidth, slabHeight, slabDepth), slabMat, layer);
        }

        // Irregular base root flares & knots/burls
        int flareCount = 7;
        for (int i = 0; i < flareCount; i++)
        {
            int seed = 300 + (i * 19);
            float angleDeg = ((360f / flareCount) * i) + HashRange(seed + 1, -16f, 16f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float flareH = HashRange(seed + 2, 0.85f, 1.55f);
            float flareW = HashRange(seed + 3, 0.44f, 0.78f);
            float flareD = HashRange(seed + 4, 0.42f, 0.70f);
            float flarePitch = HashRange(seed + 5, 22f, 38f);
            float flareDist = HashRange(seed + 6, 1.32f, 1.60f);

            Material flareMat = PickBarkMaterial(seed + 7, barkDarkMat, barkRidgeMat, barkMossMat);
            Vector3 pos = new Vector3(dir.x * flareDist, baseY + (flareH * 0.36f), dir.z * flareDist);
            CreatePart(trunkTransform, "BaseFlare_" + i.ToString(), PrimitiveType.Cube, pos, new Vector3(flarePitch, -angleDeg + 90f, HashRange(seed + 8, -8f, 8f)), new Vector3(flareW, flareH, flareD), flareMat, layer);
        }

        // Protruding organic burls / knots
        int knotCount = 5;
        for (int i = 0; i < knotCount; i++)
        {
            int seed = 420 + (i * 23);
            float angleDeg = HashRange(seed + 1, 0f, 360f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float knotY = baseY + HashRange(seed + 2, 0.75f, 2.45f);
            Vector3 pos = new Vector3(dir.x * 1.24f, knotY, dir.z * 1.24f);
            Vector3 scl = new Vector3(HashRange(seed + 3, 0.34f, 0.56f), HashRange(seed + 4, 0.28f, 0.48f), HashRange(seed + 5, 0.24f, 0.40f));
            CreatePart(trunkTransform, "TrunkBurl_" + i.ToString(), PrimitiveType.Cube, pos, new Vector3(HashRange(seed + 6, -20f, 20f), -angleDeg + 90f, HashRange(seed + 7, -18f, 18f)), scl, barkRidgeMat, layer);
        }

        // Subtle crooked corruption sap cracks peeking between bark slabs
        int crackCount = 5;
        for (int i = 0; i < crackCount; i++)
        {
            int seed = 510 + (i * 13);
            float angleDeg = ((360f / crackCount) * i) + HashRange(seed + 1, -20f, 20f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            Vector3 pos = new Vector3(dir.x * 1.26f, baseY + HashRange(seed + 2, 0.55f, 1.35f), dir.z * 1.26f);
            Vector3 euler = new Vector3(HashRange(seed + 3, 4f, 12f), -angleDeg + 90f, HashRange(seed + 4, -14f, 14f));
            CreatePart(trunkTransform, "CorruptionCrack_" + i.ToString(), PrimitiveType.Cube, pos, euler, new Vector3(0.07f, HashRange(seed + 5, 0.65f, 1.25f), 0.07f), corruptionMagentaMat, layer);
        }

        // 3 asymmetric organic corruption wound clusters embedded into lower trunk bark crevices
        BossTreeCorruptionVeinBuilder.BuildLowerTrunkCorruptionStreaks(trunkTransform, baseY, corruptionMagentaMat, layer);

        // Jagged snapped wood splinters around the severed cut edge
        int splinterCount = 15;
        for (int i = 0; i < splinterCount; i++)
        {
            int seed = 600 + (i * 29);
            float angleDeg = ((360f / splinterCount) * i) + HashRange(seed + 1, -10f, 10f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float h = HashRange(seed + 2, 0.22f, 0.82f);
            float w = HashRange(seed + 3, 0.14f, 0.34f);
            float d = HashRange(seed + 4, 0.10f, 0.22f);
            float dist = HashRange(seed + 5, 0.96f, 1.18f);
            float tiltX = HashRange(seed + 6, -26f, 10f);
            float tiltZ = HashRange(seed + 7, -14f, 14f);

            Material mat = barkRidgeMat;
            float roll = Hash01(seed + 8);
            if (roll < 0.35f)
            {
                mat = barkDarkMat;
            }
            else if (roll > 0.78f)
            {
                mat = heartwoodMat;
            }

            Vector3 pos = new Vector3(dir.x * dist, topY + (h * 0.34f), dir.z * dist);
            CreatePart(trunkTransform, "LowerSplinter_" + i.ToString(), PrimitiveType.Cube, pos, new Vector3(tiltX, -angleDeg + 90f, tiltZ), new Vector3(w, h, d), mat, layer);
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

        CreatePart(sphereTransform, "CoreShellA", PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 45f, 0f), new Vector3(0.68f, 0.68f, 0.68f), coreShellMat, layer);
        CreatePart(sphereTransform, "CoreShellB", PrimitiveType.Cube, Vector3.zero, new Vector3(-35f, 15f, 45f), new Vector3(0.64f, 0.64f, 0.64f), coreShellMat, layer);

        Transform energyA = CreatePart(sphereTransform, "CoreEnergyInner", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(1.06f, 1.06f, 1.06f), coreEnergyMat, layer);
        Transform energyB = CreatePart(sphereTransform, "CoreEnergyBandX", PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 45f, 0f), new Vector3(1.22f, 0.16f, 1.22f), coreEnergyMat, layer);
        Transform energyC = CreatePart(sphereTransform, "CoreEnergyBandY", PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 0f, 45f), new Vector3(0.16f, 1.22f, 1.22f), coreEnergyMat, layer);
        DisableShadows(energyA);
        DisableShadows(energyB);
        DisableShadows(energyC);

        Transform haloA = CreatePart(sphereTransform, "CoreCorruptionHaloA", PrimitiveType.Cube, Vector3.zero, new Vector3(18f, 22f, 12f), new Vector3(1.34f, 0.10f, 0.20f), corruptionMagentaMat, layer);
        Transform haloB = CreatePart(sphereTransform, "CoreCorruptionHaloB", PrimitiveType.Cube, Vector3.zero, new Vector3(-18f, 112f, -12f), new Vector3(1.34f, 0.10f, 0.20f), corruptionMagentaMat, layer);
        DisableShadows(haloA);
        DisableShadows(haloB);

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
        Material barkMossMat,
        Material heartwoodMat,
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
            int seed = 800 + (i * 37);
            float angle = ((Mathf.PI * 2f) / slabCount) * i;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float heightOffset = HashRange(seed + 1, -0.22f, 0.22f);

            GameObject slabPivot = new GameObject("BarkChunk_" + i.ToString());
            slabPivot.layer = layer;
            slabPivot.transform.SetParent(ringObj.transform, false);
            slabPivot.transform.localPosition = new Vector3(dir.x * 1.15f, heightOffset, dir.z * 1.15f);
            slabPivot.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(-14f, 0f, 0f);
            slabPivot.transform.localScale = Vector3.one;

            // Unique asymmetrical torn bark silhouette per chunk (3-4 jagged shards instead of uniform plank)
            float mainW = HashRange(seed + 2, 0.36f, 0.68f);
            float mainH = HashRange(seed + 3, 0.72f, 1.32f);
            float mainD = HashRange(seed + 4, 0.16f, 0.28f);
            Material mainMat = PickBarkMaterial(seed + 5, barkDarkMat, barkRidgeMat, barkMossMat);

            CreatePart(
                slabPivot.transform,
                "ChunkMain",
                PrimitiveType.Cube,
                Vector3.zero,
                new Vector3(HashRange(seed + 6, -7f, 7f), HashRange(seed + 7, -10f, 10f), HashRange(seed + 8, -14f, 14f)),
                new Vector3(mainW, mainH, mainD),
                mainMat,
                layer
            );

            // Secondary offset bark layer creating ragged stepped edge
            float secSignX = 1f;
            if (Hash01(seed + 9) < 0.5f)
            {
                secSignX = -1f;
            }
            float secSignY = 1f;
            if (Hash01(seed + 10) < 0.5f)
            {
                secSignY = -1f;
            }

            Vector3 secPos = new Vector3(secSignX * HashRange(seed + 11, 0.12f, 0.24f), secSignY * HashRange(seed + 12, 0.10f, 0.28f), HashRange(seed + 13, 0.04f, 0.10f));
            Vector3 secEuler = new Vector3(HashRange(seed + 14, -12f, 12f), HashRange(seed + 15, -18f, 18f), HashRange(seed + 16, -24f, 24f));
            Vector3 secScale = new Vector3(HashRange(seed + 17, 0.22f, 0.42f), HashRange(seed + 18, 0.48f, 0.92f), HashRange(seed + 19, 0.11f, 0.20f));
            Material secMat = PickBarkMaterial(seed + 20, barkRidgeMat, barkDarkMat, barkMossMat);
            CreatePart(slabPivot.transform, "ChunkSideShard", PrimitiveType.Cube, secPos, secEuler, secScale, secMat, layer);

            // Broken tapered top/bottom splinter tip
            Vector3 tipPos = new Vector3(HashRange(seed + 21, -0.14f, 0.14f), -secSignY * (mainH * 0.46f), HashRange(seed + 22, -0.04f, 0.05f));
            Vector3 tipEuler = new Vector3(HashRange(seed + 23, -18f, 18f), HashRange(seed + 24, -16f, 16f), HashRange(seed + 25, -30f, 30f));
            Vector3 tipScale = new Vector3(HashRange(seed + 26, 0.12f, 0.24f), HashRange(seed + 27, 0.34f, 0.64f), HashRange(seed + 28, 0.08f, 0.15f));
            Material tipMat = heartwoodMat;
            if (Hash01(seed + 29) < 0.5f)
            {
                tipMat = barkRidgeMat;
            }
            CreatePart(slabPivot.transform, "ChunkSplinterTip", PrimitiveType.Cube, tipPos, tipEuler, tipScale, tipMat, layer);

            // Chipped irregular inner arcane sap vein (named InnerArcaneGlow so controller drives Phase 2 color)
            Vector3 glowPos = new Vector3(HashRange(seed + 30, -0.08f, 0.08f), HashRange(seed + 31, -0.12f, 0.12f), -(mainD * 0.50f) - 0.01f);
            Vector3 glowEuler = new Vector3(0f, 0f, HashRange(seed + 32, -22f, 22f));
            Vector3 glowScale = new Vector3(HashRange(seed + 33, 0.10f, 0.24f), mainH * HashRange(seed + 34, 0.35f, 0.62f), 0.05f);
            CreatePart(slabPivot.transform, "InnerArcaneGlow", PrimitiveType.Cube, glowPos, glowEuler, glowScale, arcaneSapMat, layer);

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
        Material barkMossMat,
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
        CreatePart(pivotCenterTransform, "UpperTrunkCore", PrimitiveType.Cylinder, new Vector3(0f, upperTrunkHeight * 0.5f, 0f), new Vector3(-1.4f, 0f, 1.8f), new Vector3(2.26f, upperTrunkHeight * 0.49f, 2.18f), barkDarkMat, layer);
        CreatePart(pivotCenterTransform, "UpperCutHeartwood", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(-1.8f, 0f, 1.4f), new Vector3(2.02f, 0.07f, 1.94f), heartwoodMat, layer);
        CreatePart(pivotCenterTransform, "UpperCutArcaneSeam", PrimitiveType.Cylinder, new Vector3(-0.04f, -0.01f, 0.04f), new Vector3(-1.4f, 0f, 1.2f), new Vector3(1.38f, 0.04f, 1.28f), arcaneSapMat, layer);

        // Staggered, organic gnarled bark slabs wrapping the upper trunk
        int slabCount = 18;
        for (int i = 0; i < slabCount; i++)
        {
            int seed = 1100 + (i * 19);
            float angleDeg = ((360f / slabCount) * i) + HashRange(seed + 1, -12f, 12f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float h = HashRange(seed + 2, 0.95f, 2.25f);
            float w = HashRange(seed + 3, 0.26f, 0.62f);
            float d = HashRange(seed + 4, 0.18f, 0.36f);
            float yPos = (h * 0.5f) + HashRange(seed + 5, 0.05f, Mathf.Max(0.1f, upperTrunkHeight - h - 0.05f));
            float dist = HashRange(seed + 6, 1.00f, 1.20f);
            float roll = HashRange(seed + 7, 3.5f, 10f);
            float pitch = HashRange(seed + 8, -7f, 7f);

            Material mat = PickBarkMaterial(seed + 9, barkDarkMat, barkRidgeMat, barkMossMat);
            Vector3 pos = new Vector3(dir.x * dist, yPos, dir.z * dist);
            CreatePart(pivotCenterTransform, "UpperBark_" + i.ToString(), PrimitiveType.Cube, pos, new Vector3(pitch, -angleDeg + 90f, roll), new Vector3(w, h, d), mat, layer);
        }

        // Jagged downward-pointing severed splinters
        int splinterCount = 15;
        for (int i = 0; i < splinterCount; i++)
        {
            int seed = 1300 + (i * 23);
            float angleDeg = ((360f / splinterCount) * i) + HashRange(seed + 1, -10f, 10f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float h = HashRange(seed + 2, 0.22f, 0.84f);
            float w = HashRange(seed + 3, 0.14f, 0.34f);
            float d = HashRange(seed + 4, 0.10f, 0.20f);
            float dist = HashRange(seed + 5, 0.94f, 1.16f);
            float tiltX = HashRange(seed + 6, -10f, 26f);
            float tiltZ = HashRange(seed + 7, -14f, 14f);

            Material mat = barkRidgeMat;
            float roll = Hash01(seed + 8);
            if (roll < 0.35f)
            {
                mat = barkDarkMat;
            }
            else if (roll > 0.78f)
            {
                mat = heartwoodMat;
            }

            Vector3 pos = new Vector3(dir.x * dist, -h * 0.34f, dir.z * dist);
            CreatePart(pivotCenterTransform, "UpperSplinter_" + i.ToString(), PrimitiveType.Cube, pos, new Vector3(tiltX, -angleDeg + 90f, tiltZ), new Vector3(w, h, d), mat, layer);
        }

        // Crooked 2-segment upper boughs + glowing corruption pods
        int boughCount = 6;
        for (int i = 0; i < boughCount; i++)
        {
            int seed = 1500 + (i * 31);
            float angleDeg = ((360f / boughCount) * i) + HashRange(seed + 1, -14f, 14f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float pitchA = HashRange(seed + 2, 34f, 52f);
            Vector3 boughPos = new Vector3(dir.x * 1.48f, upperTrunkHeight + HashRange(seed + 3, 0.15f, 0.48f), dir.z * 1.48f);
            CreatePart(pivotCenterTransform, "UpperBough_" + i.ToString(), PrimitiveType.Cube, boughPos, new Vector3(pitchA, -angleDeg + 90f, HashRange(seed + 4, -10f, 10f)), new Vector3(HashRange(seed + 5, 0.48f, 0.70f), HashRange(seed + 6, 2.0f, 2.65f), 0.52f), barkDarkMat, layer);

            if ((i % 2) == 0)
            {
                Vector3 podPos = new Vector3(dir.x * 2.25f, upperTrunkHeight + 0.58f, dir.z * 2.25f);
                CreatePart(pivotCenterTransform, "CorruptionPod_" + i.ToString(), PrimitiveType.Sphere, podPos, Vector3.zero, new Vector3(0.36f, 0.48f, 0.36f), corruptionMagentaMat, layer);
            }
        }

        // 3 asymmetric organic upper corruption wound clusters + select crooked bough streaks
        BossTreeCorruptionVeinBuilder.BuildUpperTrunkCorruptionStreaks(pivotCenterTransform, upperTrunkHeight, boughCount, corruptionMagentaMat, layer);

        Transform canopyRoot = CreateEmptyChild(pivotCenterTransform, "Canopy", new Vector3(0f, upperTrunkHeight + 0.65f, 0f), layer);

        CreatePart(canopyRoot, "CanopyCore", PrimitiveType.Cube, new Vector3(0f, 0.65f, 0f), new Vector3(3f, 18f, -2f), new Vector3(4.7f, 1.65f, 4.5f), foliageDeepMat, layer);
        CreatePart(canopyRoot, "CanopyCrownTop", PrimitiveType.Cube, new Vector3(-0.18f, 1.55f, 0.12f), new Vector3(-4f, 41f, 5f), new Vector3(3.2f, 1.15f, 3.0f), foliageMidMat, layer);
        CreatePart(canopyRoot, "CanopyPeak", PrimitiveType.Cube, new Vector3(0.24f, 2.18f, -0.14f), new Vector3(8f, 12f, -6f), new Vector3(1.9f, 0.76f, 1.75f), foliageVioletMat, layer);

        int outerClusterCount = 9;
        for (int i = 0; i < outerClusterCount; i++)
        {
            int seed = 1700 + (i * 23);
            float angleDeg = ((360f / outerClusterCount) * i) + HashRange(seed + 1, -12f, 12f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            float dist = HashRange(seed + 2, 2.20f, 3.15f);
            float yOff = HashRange(seed + 3, 0.12f, 0.92f);
            Vector3 pos = new Vector3(dir.x * dist, yOff, dir.z * dist);
            Vector3 scale = new Vector3(HashRange(seed + 4, 1.85f, 2.65f), HashRange(seed + 5, 1.05f, 1.55f), HashRange(seed + 6, 1.75f, 2.45f));
            Vector3 euler = new Vector3(HashRange(seed + 7, -10f, 12f), -angleDeg + HashRange(seed + 8, -18f, 18f), HashRange(seed + 9, -10f, 10f));

            Material clusterMat = foliageDeepMat;
            int matPick = i % 3;
            if (matPick == 1)
            {
                clusterMat = foliageMidMat;
            }
            else if (matPick == 2)
            {
                clusterMat = foliageVioletMat;
            }

            CreatePart(canopyRoot, "CanopyCluster_" + i.ToString(), PrimitiveType.Cube, pos, euler, scale, clusterMat, layer);
        }
    }

    private static void RebuildSprawlingRootsAndFlowerbeds(
        Transform rootsTransform,
        Transform flowerBedsTransform,
        Vector3 bossCenterWorld,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material barkMossMat,
        Material soilDarkMat,
        Material soilMossMat,
        Material corruptionMagentaMat)
    {
        ClearChildren(rootsTransform);

        rootsTransform.position = new Vector3(bossCenterWorld.x, 0f, bossCenterWorld.z);
        rootsTransform.rotation = Quaternion.identity;
        rootsTransform.localScale = Vector3.one;

        Vector3[] bedTargetsWorld = CollectFlowerbedTargets(flowerBedsTransform, bossCenterWorld);
        HideLegacyFlowerbedRenderers(flowerBedsTransform);

        for (int i = 0; i < bedTargetsWorld.Length; i++)
        {
            Vector3 targetWorld = new Vector3(bedTargetsWorld[i].x, 0f, bedTargetsWorld[i].z);
            Vector3 delta = targetWorld - bossCenterWorld;
            delta.y = 0f;

            float totalDist = delta.magnitude;
            if (totalDist < 4f)
            {
                continue;
            }

            Vector3 forwardDir = delta / totalDist;
            Vector3 rightDir = new Vector3(-forwardDir.z, 0f, forwardDir.x);

            Transform singleRoot = CreateEmptyChild(rootsTransform, "Root_" + i.ToString(), Vector3.zero, layer);
            int rootSeed = 2000 + (i * 97);

            // Build 8 meandering gnarled segments from trunk edge (1.2m) out to the flowerbed (~23-26.4m)
            int segCount = 8;
            float startDist = 1.15f;
            float endDist = totalDist - 1.05f;
            float meanderAmp = HashRange(rootSeed + 1, 1.05f, 1.85f);
            float meanderPhase = HashRange(rootSeed + 2, 0f, Mathf.PI * 2f);
            float meanderSide = 1f;
            if ((i % 2) == 1)
            {
                meanderSide = -1f;
            }

            Vector3 prevPoint = (forwardDir * startDist) + new Vector3(0f, 0.34f, 0f);

            for (int s = 0; s < segCount; s++)
            {
                int segSeed = rootSeed + 10 + (s * 13);
                float u = (float)(s + 1) / segCount;
                float dist = Mathf.Lerp(startDist, endDist, u);

                // Sine meander tapers to 0 at trunk and right at the flowerbed so endpoints align cleanly
                float envelope = Mathf.Sin(u * Mathf.PI);
                float lateral = Mathf.Sin((u * Mathf.PI * 1.65f) + meanderPhase) * meanderAmp * envelope * meanderSide;

                float width = Mathf.Lerp(1.12f, 0.42f, u) * HashRange(segSeed + 1, 0.90f, 1.12f);
                float height = Mathf.Lerp(0.58f, 0.22f, u) * HashRange(segSeed + 2, 0.88f, 1.15f);
                float centerY = (height * 0.45f) + (Mathf.Sin((u * Mathf.PI * 3.0f) + segSeed) * 0.04f);
                if (centerY < height * 0.35f)
                {
                    centerY = height * 0.35f;
                }

                Vector3 nextPoint = (forwardDir * dist) + (rightDir * lateral) + new Vector3(0f, centerY, 0f);
                Vector3 segDelta = nextPoint - prevPoint;
                float segLen = segDelta.magnitude;
                Vector3 midPoint = (prevPoint + nextPoint) * 0.5f;

                Quaternion segRot = Quaternion.LookRotation(segDelta.normalized, Vector3.up);
                Vector3 segEuler = segRot.eulerAngles;
                segEuler.z = HashRange(segSeed + 3, -9f, 9f);

                Material segMat = PickBarkMaterial(segSeed + 4, barkDarkMat, barkRidgeMat, barkMossMat);
                CreatePart(singleRoot, "Seg_" + s.ToString(), PrimitiveType.Cube, midPoint, segEuler, new Vector3(width, height, segLen + 0.38f), segMat, layer);

                // Occasional raised root knuckle bump on segment joints
                if (s > 0 && s < segCount - 1 && Hash01(segSeed + 5) > 0.45f)
                {
                    Vector3 knuckleScale = new Vector3(width * 0.82f, height * 1.12f, width * 0.95f);
                    CreatePart(singleRoot, "Knuckle_" + s.ToString(), PrimitiveType.Cube, prevPoint + new Vector3(0f, height * 0.14f, 0f), segEuler + new Vector3(12f, 14f, -8f), knuckleScale, barkRidgeMat, layer);
                }

                // Subtle crooked corruption fleck on selected inner/mid segments (not a straight laser stripe)
                if (s < 5 && ((s + i) % 2) == 0)
                {
                    Vector3 fleckPos = midPoint + new Vector3(0f, (height * 0.48f), 0f);
                    CreatePart(singleRoot, "RootVein_" + s.ToString(), PrimitiveType.Cube, fleckPos, segEuler + new Vector3(0f, HashRange(segSeed + 6, -12f, 12f), 0f), new Vector3(0.08f, 0.045f, segLen * 0.48f), corruptionMagentaMat, layer);
                }

                // Side-fork offshoot tapering into the ground on 2 mid-arena segments
                if (s == 2 || s == 5)
                {
                    float forkSign = 1f;
                    if (((s + i) % 2) == 1)
                    {
                        forkSign = -1f;
                    }

                    Vector3 forkDir = (Quaternion.AngleAxis(forkSign * HashRange(segSeed + 7, 32f, 48f), Vector3.up) * segDelta.normalized);
                    forkDir.y = 0f;
                    forkDir.Normalize();

                    float forkLen = HashRange(segSeed + 8, 2.4f, 4.2f);
                    Vector3 forkMid = prevPoint + (forkDir * (forkLen * 0.5f));
                    forkMid.y = height * 0.32f;
                    Quaternion forkRot = Quaternion.LookRotation(forkDir, Vector3.up);
                    CreatePart(singleRoot, "Fork_" + s.ToString(), PrimitiveType.Cube, forkMid, forkRot.eulerAngles + new Vector3(5f, 0f, 0f), new Vector3(width * 0.52f, height * 0.62f, forkLen), barkDarkMat, layer);
                }

                // Pre-pooled Phase 2 3-generation creeping root web (stowed inactive in Phase 1)
                if (s >= 1 && s <= 6)
                {
                    BuildCreepingEnrageWebBranch(
                        singleRoot,
                        i,
                        s,
                        prevPoint,
                        segDelta.normalized,
                        layer,
                        barkDarkMat,
                        barkRidgeMat,
                        barkMossMat,
                        corruptionMagentaMat
                    );
                }

                prevPoint = nextPoint;
            }

            // Build clean grounded root-cradled flowerbed patch right at the target FlowerBed coordinate
            Vector3 localBedCenter = targetWorld - bossCenterWorld;
            localBedCenter.y = 0f;
            BuildNaturalFlowerbedCradle(
                singleRoot,
                i,
                localBedCenter,
                forwardDir,
                layer,
                barkDarkMat,
                barkRidgeMat,
                soilDarkMat,
                soilMossMat
            );
        }
    }

    private static void BuildCreepingEnrageWebBranch(
        Transform singleRoot,
        int rootIndex,
        int segIndex,
        Vector3 anchorLocal,
        Vector3 rootForward,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material barkMossMat,
        Material corruptionMagentaMat)
    {
        int seed = 4500 + (rootIndex * 131) + (segIndex * 29);

        float sideSign = 1f;
        if (((rootIndex + segIndex) % 2) == 1)
        {
            sideSign = -1f;
        }

        Vector3 gen1Dir = Quaternion.AngleAxis(sideSign * HashRange(seed + 1, 42f, 76f), Vector3.up) * rootForward;
        gen1Dir.y = 0f;
        if (gen1Dir.sqrMagnitude < 0.001f)
        {
            gen1Dir = Vector3.right;
        }
        gen1Dir.Normalize();

        Vector3 gen1Start = new Vector3(anchorLocal.x, 0f, anchorLocal.z);
        float gen1Len = HashRange(seed + 2, 4.2f, 6.8f);
        float gen1W = HashRange(seed + 3, 0.22f, 0.30f);
        float gen1H = HashRange(seed + 4, 0.12f, 0.18f);
        Material gen1Mat = PickBarkMaterial(seed + 5, barkDarkMat, barkRidgeMat, barkMossMat);

        bool gen1HasVein = ((rootIndex + segIndex) % 2) == 0;
        CreateCreepingTendril(
            singleRoot,
            "EnrageGen1_" + segIndex.ToString(),
            gen1Start,
            gen1Dir,
            gen1Len,
            gen1W,
            gen1H,
            gen1Mat,
            gen1HasVein,
            corruptionMagentaMat,
            layer
        );

        // Two Gen 2 secondary tendrils branching from Gen 1 mid-point and tip into open arena wedges
        for (int g2 = 0; g2 < 2; g2++)
        {
            int g2Seed = seed + 40 + (g2 * 23);
            float attachFrac = 0.52f;
            float turnSign = -sideSign;
            if (g2 == 1)
            {
                attachFrac = 0.94f;
                turnSign = sideSign;
            }

            Vector3 gen2Start = gen1Start + (gen1Dir * (gen1Len * attachFrac));
            float gen2Angle = turnSign * HashRange(g2Seed + 1, 28f, 62f);
            Vector3 gen2Dir = Quaternion.AngleAxis(gen2Angle, Vector3.up) * gen1Dir;
            gen2Dir.y = 0f;
            gen2Dir.Normalize();

            float gen2Len = HashRange(g2Seed + 2, 3.2f, 5.6f);
            float gen2W = HashRange(g2Seed + 3, 0.15f, 0.22f);
            float gen2H = HashRange(g2Seed + 4, 0.09f, 0.13f);
            Material gen2Mat = PickBarkMaterial(g2Seed + 5, barkRidgeMat, barkDarkMat, barkMossMat);

            bool gen2HasVein = ((rootIndex + segIndex + g2) % 3) == 0;
            CreateCreepingTendril(
                singleRoot,
                "EnrageGen2_" + segIndex.ToString() + "_" + g2.ToString(),
                gen2Start,
                gen2Dir,
                gen2Len,
                gen2W,
                gen2H,
                gen2Mat,
                gen2HasVein,
                corruptionMagentaMat,
                layer
            );

            // Gen 3 fine creeping runner spiderwebbing further across the floor from Gen 2 tip
            int g3Seed = g2Seed + 100;
            float gen3Attach = HashRange(g3Seed + 1, 0.68f, 0.94f);
            Vector3 gen3Start = gen2Start + (gen2Dir * (gen2Len * gen3Attach));
            float gen3TurnSign = -turnSign;
            if (Hash01(g3Seed + 2) < 0.45f)
            {
                gen3TurnSign = turnSign;
            }

            Vector3 gen3Dir = Quaternion.AngleAxis(gen3TurnSign * HashRange(g3Seed + 3, 24f, 58f), Vector3.up) * gen2Dir;
            gen3Dir.y = 0f;
            gen3Dir.Normalize();

            float gen3Len = HashRange(g3Seed + 4, 2.6f, 4.6f);
            float gen3W = HashRange(g3Seed + 5, 0.10f, 0.15f);
            float gen3H = HashRange(g3Seed + 6, 0.06f, 0.09f);
            Material gen3Mat = PickBarkMaterial(g3Seed + 7, barkDarkMat, barkMossMat, barkRidgeMat);

            CreateCreepingTendril(
                singleRoot,
                "EnrageGen3_" + segIndex.ToString() + "_" + g2.ToString(),
                gen3Start,
                gen3Dir,
                gen3Len,
                gen3W,
                gen3H,
                gen3Mat,
                false,
                corruptionMagentaMat,
                layer
            );
        }
    }

    private static void CreateCreepingTendril(
        Transform parent,
        string tendrilName,
        Vector3 startLocal,
        Vector3 dirLocal,
        float length,
        float width,
        float height,
        Material barkMat,
        bool addCorruptionVein,
        Material veinMat,
        int layer)
    {
        Transform pivot = CreateEmptyChild(parent, tendrilName, startLocal, layer);
        pivot.localRotation = Quaternion.LookRotation(dirLocal, Vector3.up);

        // Two slightly angled half-segments so each creeping tendril curves naturally instead of looking ruler-straight
        float halfLen = length * 0.52f;
        Transform segA = CreatePart(pivot, "StemA", PrimitiveType.Cube, new Vector3(0f, height * 0.44f, halfLen * 0.5f), new Vector3(0f, 4f, 0f), new Vector3(width, height, halfLen), barkMat, layer);
        DisableShadows(segA);

        Transform segB = CreatePart(pivot, "StemB", PrimitiveType.Cube, new Vector3(0.08f, height * 0.34f, length * 0.74f), new Vector3(1.5f, -7f, 0f), new Vector3(width * 0.72f, height * 0.76f, length * 0.54f), barkMat, layer);
        DisableShadows(segB);

        if (addCorruptionVein == true && veinMat != null)
        {
            Transform vein = CreatePart(pivot, "RootVein_Web", PrimitiveType.Cube, new Vector3(0f, height * 0.88f, length * 0.42f), Vector3.zero, new Vector3(0.055f, 0.035f, length * 0.52f), veinMat, layer);
            DisableShadows(vein);
        }

        pivot.gameObject.SetActive(false);
    }

    private static void DisableShadows(Transform part)
    {
        if (part == null)
        {
            return;
        }

        Renderer r = part.GetComponent<Renderer>();
        if (r != null)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static void BuildNaturalFlowerbedCradle(
        Transform parentRoot,
        int index,
        Vector3 localCenter,
        Vector3 approachDir,
        int layer,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material soilDarkMat,
        Material soilMossMat)
    {
        Transform bedRoot = CreateEmptyChild(parentRoot, "FlowerbedCradle_" + index.ToString(), localCenter, layer);
        int seed = 3100 + (index * 41);

        // Low-profile natural soil/moss patch (~2.6m wide, barely raised off floor, sized cleanly for spawning flowers)
        CreatePart(bedRoot, "SoilPatchMain", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), new Vector3(0f, HashRange(seed + 1, 0f, 180f), 0f), new Vector3(2.65f, 0.025f, 2.45f), soilDarkMat, layer);
        CreatePart(bedRoot, "SoilPatchInner", PrimitiveType.Cylinder, new Vector3(0.08f, 0.045f, -0.06f), new Vector3(0f, HashRange(seed + 2, 0f, 180f), 0f), new Vector3(2.05f, 0.025f, 1.92f), soilMossMat, layer);

        // Two embracing root arms splitting around the bed and tapering ~2.4m past it into the ground
        for (int side = -1; side <= 1; side += 2)
        {
            int armSeed = seed + 20 + (side * 7);
            Vector3 sideVec = new Vector3(-approachDir.z, 0f, approachDir.x) * side;

            Vector3 armEntry = (-approachDir * 0.95f) + (sideVec * 0.65f) + new Vector3(0f, 0.12f, 0f);
            Vector3 armMid = (sideVec * 1.28f) + new Vector3(0f, 0.11f, 0f);
            Vector3 armTail = (approachDir * 2.15f) + (sideVec * 0.72f) + new Vector3(0f, 0.04f, 0f);

            string sideTag = "L";
            if (side > 0)
            {
                sideTag = "R";
            }

            CreateRootSpan(bedRoot, "EmbraceA_" + sideTag, armEntry, armMid, 0.34f, 0.22f, barkDarkMat, layer);
            CreateRootSpan(bedRoot, "EmbraceB_" + sideTag, armMid, armTail, 0.24f, 0.14f, barkRidgeMat, layer);
        }

        // 4 small low root tendrils gripping the soil rim organically
        int tendrilCount = 4;
        for (int t = 0; t < tendrilCount; t++)
        {
            int tSeed = seed + 50 + (t * 11);
            float ang = ((360f / tendrilCount) * t) + HashRange(tSeed + 1, -22f, 22f);
            float rad = ang * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));

            Vector3 tPos = new Vector3(d.x * HashRange(tSeed + 2, 1.15f, 1.40f), 0.07f, d.z * HashRange(tSeed + 2, 1.15f, 1.40f));
            Vector3 tEuler = new Vector3(HashRange(tSeed + 3, 6f, 16f), -ang + 90f + HashRange(tSeed + 4, -24f, 24f), HashRange(tSeed + 5, -10f, 10f));
            CreatePart(bedRoot, "RimTendril_" + t.ToString(), PrimitiveType.Cube, tPos, tEuler, new Vector3(0.24f, 0.14f, HashRange(tSeed + 6, 0.85f, 1.45f)), barkDarkMat, layer);
        }
    }

    private static void CreateRootSpan(
        Transform parent,
        string name,
        Vector3 startLocal,
        Vector3 endLocal,
        float width,
        float height,
        Material mat,
        int layer)
    {
        Vector3 delta = endLocal - startLocal;
        float len = delta.magnitude;
        if (len < 0.05f)
        {
            return;
        }

        Vector3 mid = (startLocal + endLocal) * 0.5f;
        Quaternion rot = Quaternion.LookRotation(delta / len, Vector3.up);
        CreatePart(parent, name, PrimitiveType.Cube, mid, rot.eulerAngles, new Vector3(width, height, len + 0.22f), mat, layer);
    }

    private static Vector3[] CollectFlowerbedTargets(Transform flowerBedsTransform, Vector3 bossCenterWorld)
    {
        if (flowerBedsTransform != null && flowerBedsTransform.childCount > 0)
        {
            int count = flowerBedsTransform.childCount;
            Vector3[] results = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                results[i] = flowerBedsTransform.GetChild(i).position;
            }
            return results;
        }

        Vector3[] fallback = new Vector3[6];
        for (int i = 0; i < 6; i++)
        {
            float ang = ((360f / 6f) * i + 15f) * Mathf.Deg2Rad;
            fallback[i] = bossCenterWorld + new Vector3(Mathf.Cos(ang) * 24f, 0f, Mathf.Sin(ang) * 24f);
        }
        return fallback;
    }

    private static void HideLegacyFlowerbedRenderers(Transform flowerBedsTransform)
    {
        if (flowerBedsTransform == null)
        {
            return;
        }

        Renderer[] renderers = flowerBedsTransform.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = false;
            }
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
        float glyphRadius = 1.50f;

        for (int i = 0; i < glyphCount; i++)
        {
            float angleDeg = (360f / glyphCount) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));

            Transform glyphRoot = CreateEmptyChild(glyphDangerTransform, "RuneGlyph_" + i.ToString(), new Vector3(dir.x * glyphRadius, 0f, dir.z * glyphRadius), layer);
            glyphRoot.localRotation = Quaternion.LookRotation(dir, Vector3.up);

            CreatePart(glyphRoot, "RuneStem", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.16f, 0.88f, 0.08f), corruptionMagentaMat, layer);
            CreatePart(glyphRoot, "RuneDot", PrimitiveType.Cube, new Vector3(0f, -0.44f, 0f), new Vector3(0f, 0f, 45f), new Vector3(0.20f, 0.20f, 0.08f), corruptionMagentaMat, layer);
            CreatePart(glyphRoot, "RuneWingLeft", PrimitiveType.Cube, new Vector3(-0.24f, 0.08f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.08f, 0.44f, 0.07f), corruptionMagentaMat, layer);
            CreatePart(glyphRoot, "RuneWingRight", PrimitiveType.Cube, new Vector3(0.24f, 0.08f, 0f), new Vector3(0f, 0f, -22f), new Vector3(0.08f, 0.44f, 0.07f), corruptionMagentaMat, layer);
        }
    }

    private static Material PickBarkMaterial(int seed, Material darkMat, Material ridgeMat, Material mossMat)
    {
        float r = Hash01(seed);
        if (r < 0.48f)
        {
            return darkMat;
        }
        else if (r < 0.84f)
        {
            return ridgeMat;
        }
        else
        {
            return mossMat;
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
        Transform rootsTransform = treeObj.transform.Find("model/roots");
        SetObjectRef(so, "trunkAnchor", trunkTransform);
        SetObjectRef(so, "upperTrunkPivot", pivotCenterTransform);
        SetObjectRef(so, "corePivot", sphereTransform);
        SetObjectRef(so, "coreCollider", coreCollider);
        SetObjectRef(so, "orbitingBarkRing", barkRingRoot);
        SetObjectRef(so, "rootsRoot", rootsTransform);
        SetObjectRef(so, "playerTransform", playerTransform);
        SetFloatProp(so, "phase2BarkRadiusBonus", 0.40f);
        SetFloatProp(so, "coreLightEclipseIntensity", 15.0f);
        SetFloatProp(so, "coreLightRange", 20.0f);
        SetFloatProp(so, "phase2RootWidthMultiplier", 1.15f);
        SetFloatProp(so, "phase2RootHeightMultiplier", 1.22f);
        SetFloatProp(so, "phase2ForkLengthMultiplier", 1.25f);
        SetFloatProp(so, "phase2OffshootCascadeDuration", 0.70f);
        SetFloatProp(so, "phase2OffshootPopDuration", 0.55f);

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

        Resources bossResources = treeObj.GetComponentInChildren<Resources>();
        WireHurtbox(trunkTransform.gameObject, BossHurtboxZone.LowerTrunk, bossResources, ctrl);
        WireHurtbox(sphereTransform.gameObject, BossHurtboxZone.Core, bossResources, ctrl);

        BossBrain brain = treeObj.GetComponent<BossBrain>();
        if (brain != null)
        {
            SerializedObject brainSo = new SerializedObject(brain);
            SetObjectRef(brainSo, "treeVisuals", ctrl);
            brainSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireHurtbox(
        GameObject targetObj,
        BossHurtboxZone zone,
        Resources bossResources,
        BossTreeVisualController visualController)
    {
        if (targetObj == null)
        {
            return;
        }

        BossHurtbox hurtbox = targetObj.GetComponent<BossHurtbox>();
        if (hurtbox == null)
        {
            hurtbox = targetObj.AddComponent<BossHurtbox>();
        }

        SerializedObject hbSo = new SerializedObject(hurtbox);
        SerializedProperty zoneProp = hbSo.FindProperty("hurtboxZone");
        if (zoneProp != null)
        {
            zoneProp.enumValueIndex = (int)zone;
        }

        SetObjectRef(hbSo, "bossResources", bossResources);
        SetObjectRef(hbSo, "visualController", visualController);
        hbSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectRef(SerializedObject so, string propName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
    }

    private static void SetFloatProp(SerializedObject so, string propName, float value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.floatValue = value;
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
