using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerVisualsBuilder
{
    private const string MaterialFolder = "Assets/Materials/Player";

    [MenuItem("BossRush/Build Rayman Player Visuals")]
    public static void BuildPlayerVisualsMenu()
    {
        BuildPlayerVisualsInActiveScene();
    }

    public static string BuildPlayerVisualsInActiveScene()
    {
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null)
        {
            return "ERROR: Could not find Player GameObject in active scene.";
        }

        Transform visualsTransform = playerObj.transform.Find("Visuals");
        if (visualsTransform == null)
        {
            return "ERROR: Could not find Player/Visuals child.";
        }

        EnsureMaterialFolder();

        Material tunicMat = CreateOrUpdateMaterial("Player_Tunic_Mat.mat", new Color(0.18f, 0.44f, 0.88f, 1f), 0.1f, 0.32f, false, Color.black);
        Material goldTrimMat = CreateOrUpdateMaterial("Player_GoldTrim_Mat.mat", new Color(0.94f, 0.71f, 0.17f, 1f), 0.55f, 0.62f, false, Color.black);
        Material scarfMat = CreateOrUpdateMaterial("Player_Scarf_Mat.mat", new Color(0.85f, 0.27f, 0.23f, 1f), 0.0f, 0.25f, false, Color.black);
        Material darkSlateMat = CreateOrUpdateMaterial("Player_DarkSlate_Mat.mat", new Color(0.15f, 0.18f, 0.23f, 1f), 0.12f, 0.35f, false, Color.black);
        Material soleMat = CreateOrUpdateMaterial("Player_Sole_Mat.mat", new Color(0.32f, 0.36f, 0.44f, 1f), 0.05f, 0.25f, false, Color.black);
        Material headSkinMat = CreateOrUpdateMaterial("Player_HeadSkin_Mat.mat", new Color(0.95f, 0.81f, 0.63f, 1f), 0.0f, 0.28f, false, Color.black);
        Material hairMat = CreateOrUpdateMaterial("Player_Hair_Mat.mat", new Color(0.24f, 0.16f, 0.11f, 1f), 0.0f, 0.22f, false, Color.black);
        Material gloveMat = CreateOrUpdateMaterial("Player_Glove_Mat.mat", new Color(0.94f, 0.95f, 0.98f, 1f), 0.0f, 0.35f, false, Color.black);
        Material bladeSteelMat = CreateOrUpdateMaterial("Player_SwordSteel_Mat.mat", new Color(0.86f, 0.90f, 0.96f, 1f), 0.72f, 0.76f, false, Color.black);
        Material bladeRidgeMat = CreateOrUpdateMaterial("Player_SwordRidge_Mat.mat", new Color(0.55f, 0.62f, 0.72f, 1f), 0.65f, 0.68f, false, Color.black);
        Material potionLiquidMat = CreateOrUpdateMaterial("Player_PotionLiquid_Mat.mat", new Color(0.18f, 0.90f, 0.48f, 1f), 0.05f, 0.80f, true, new Color(0.10f, 0.65f, 0.30f, 1f));
        Material potionGlassMat = CreateOrUpdateMaterial("Player_PotionGlass_Mat.mat", new Color(0.78f, 0.91f, 0.97f, 1f), 0.15f, 0.88f, false, Color.black);
        Material potionCorkMat = CreateOrUpdateMaterial("Player_PotionCork_Mat.mat", new Color(0.62f, 0.42f, 0.26f, 1f), 0.0f, 0.20f, false, Color.black);
        Material chargeCoreMat = CreateOrUpdateMaterial("Player_ChargeCore_Mat.mat", new Color(0.15f, 0.85f, 1.0f, 1f), 0.1f, 0.85f, true, new Color(0.20f, 0.95f, 1.2f, 1f));
        Material chargeHaloMat = CreateOrUpdateMaterial("Player_ChargeHalo_Mat.mat", new Color(1.0f, 0.80f, 0.15f, 1f), 0.1f, 0.85f, true, new Color(2.4f, 1.8f, 0.3f, 1f));
        Material shotBeamMat = CreateOrUpdateMaterial("Player_ShotBeam_Mat.mat", new Color(1.0f, 0.88f, 0.35f, 1f), 0.0f, 0.90f, true, new Color(2.6f, 2.0f, 0.5f, 1f));

        int visualLayer = visualsTransform.gameObject.layer;

        Transform existingFaceProps = FindFaceProps(visualsTransform);
        if (existingFaceProps != null)
        {
            existingFaceProps.SetParent(playerObj.transform, true);
        }

        RemoveRootCapsuleVisual(visualsTransform.gameObject);
        ClearChildren(visualsTransform);

        visualsTransform.localPosition = Vector3.zero;
        visualsTransform.localRotation = Quaternion.identity;
        visualsTransform.localScale = Vector3.one;

        Transform torsoPivot = CreateEmptyChild(visualsTransform, "TorsoPivot", new Vector3(0f, -0.05f, 0f), visualLayer);
        BuildTorso(torsoPivot, visualLayer, tunicMat, goldTrimMat, scarfMat, darkSlateMat);
        Transform scarfTailPivot = torsoPivot.Find("ScarfTailPivot");

        Transform headPivot = CreateEmptyChild(visualsTransform, "HeadPivot", new Vector3(0f, 0.64f, 0f), visualLayer);
        BuildHead(headPivot, visualLayer, headSkinMat, hairMat, existingFaceProps);

        Transform leftFootPivot = CreateEmptyChild(visualsTransform, "LeftFootPivot", new Vector3(-0.22f, -0.84f, 0.02f), visualLayer);
        BuildBoot(leftFootPivot, visualLayer, darkSlateMat, soleMat, goldTrimMat);

        Transform rightFootPivot = CreateEmptyChild(visualsTransform, "RightFootPivot", new Vector3(0.22f, -0.84f, 0.02f), visualLayer);
        BuildBoot(rightFootPivot, visualLayer, darkSlateMat, soleMat, goldTrimMat);

        Transform rightHandPivot = CreateEmptyChild(visualsTransform, "RightHandPivot", new Vector3(0.56f, -0.08f, 0.12f), visualLayer);
        rightHandPivot.localRotation = Quaternion.Euler(-28f, 14f, -8f);
        BuildGloveHand(rightHandPivot, visualLayer, true, gloveMat, goldTrimMat);
        BuildSwordVisual(rightHandPivot, visualLayer, bladeSteelMat, bladeRidgeMat, goldTrimMat, darkSlateMat);

        Transform leftHandPivot = CreateEmptyChild(visualsTransform, "LeftHandPivot", new Vector3(-0.56f, -0.08f, 0.10f), visualLayer);
        BuildGloveHand(leftHandPivot, visualLayer, false, gloveMat, goldTrimMat);
        Transform potionFlask = BuildPotionFlask(leftHandPivot, visualLayer, potionLiquidMat, potionGlassMat, potionCorkMat, goldTrimMat);

        HideOldHealingCone(playerObj.transform);
        DisableBladeHitboxRenderer(playerObj.transform);

        Transform chargeCube = UpgradeChargeCube(playerObj.transform, visualLayer, chargeCoreMat, chargeHaloMat);
        Transform chargeCore = null;
        Transform chargeOuterRing = null;
        Transform chargeReadyHalo = null;
        if (chargeCube != null)
        {
            chargeCore = chargeCube.Find("ChargeCore");
            chargeOuterRing = chargeCube.Find("ChargeOuterRing");
            chargeReadyHalo = chargeCube.Find("ChargeReadyHalo");
        }

        WireHealingComponent(playerObj, potionFlask);
        WireVisualAnimator(
            playerObj,
            visualsTransform,
            torsoPivot,
            headPivot,
            scarfTailPivot,
            leftHandPivot,
            rightHandPivot,
            leftFootPivot,
            rightFootPivot,
            chargeCube,
            chargeCore,
            chargeOuterRing,
            chargeReadyHalo,
            shotBeamMat
        );

        EditorUtility.SetDirty(playerObj);
        EditorSceneManager.MarkSceneDirty(playerObj.scene);
        AssetDatabase.SaveAssets();

        return "OK: Built Rayman player visuals and wired PlayerVisualAnimator on " + playerObj.name + ".";
    }

    private static void EnsureMaterialFolder()
    {
        if (AssetDatabase.IsValidFolder("Assets/Materials") == false)
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        if (AssetDatabase.IsValidFolder(MaterialFolder) == false)
        {
            AssetDatabase.CreateFolder("Assets/Materials", "Player");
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

    private static Transform FindFaceProps(Transform visualsRoot)
    {
        Transform direct = visualsRoot.Find("FaceProps");
        if (direct != null)
        {
            return direct;
        }

        Transform[] all = visualsRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == "FaceProps")
            {
                return all[i];
            }
        }

        return null;
    }

    private static void RemoveRootCapsuleVisual(GameObject visualsObj)
    {
        MeshRenderer mr = visualsObj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Object.DestroyImmediate(mr);
        }

        MeshFilter mf = visualsObj.GetComponent<MeshFilter>();
        if (mf != null)
        {
            Object.DestroyImmediate(mf);
        }

        Collider col = visualsObj.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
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

    private static void BuildTorso(
        Transform torsoPivot,
        int layer,
        Material tunicMat,
        Material goldTrimMat,
        Material scarfMat,
        Material darkSlateMat)
    {
        // First child renderer uses tunicMat so PlayerDeath death shards inherit the hero tunic color
        CreatePart(torsoPivot, "TorsoUpper", PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), Vector3.zero, new Vector3(0.56f, 0.40f, 0.34f), tunicMat, layer);
        CreatePart(torsoPivot, "TorsoLower", PrimitiveType.Cube, new Vector3(0f, -0.17f, 0f), Vector3.zero, new Vector3(0.46f, 0.24f, 0.30f), tunicMat, layer);
        CreatePart(torsoPivot, "ChestStripe", PrimitiveType.Cube, new Vector3(0f, 0.10f, 0.165f), Vector3.zero, new Vector3(0.13f, 0.28f, 0.04f), goldTrimMat, layer);
        CreatePart(torsoPivot, "BackEmblem", PrimitiveType.Cube, new Vector3(0f, 0.10f, -0.165f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.04f), goldTrimMat, layer);
        CreatePart(torsoPivot, "Belt", PrimitiveType.Cube, new Vector3(0f, -0.13f, 0f), Vector3.zero, new Vector3(0.52f, 0.09f, 0.34f), darkSlateMat, layer);
        CreatePart(torsoPivot, "BeltBuckle", PrimitiveType.Cube, new Vector3(0f, -0.13f, 0.175f), Vector3.zero, new Vector3(0.13f, 0.11f, 0.05f), goldTrimMat, layer);
        CreatePart(torsoPivot, "ShoulderPadLeft", PrimitiveType.Cube, new Vector3(-0.31f, 0.23f, 0f), new Vector3(0f, 0f, 14f), new Vector3(0.12f, 0.14f, 0.28f), goldTrimMat, layer);
        CreatePart(torsoPivot, "ShoulderPadRight", PrimitiveType.Cube, new Vector3(0.31f, 0.23f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.12f, 0.14f, 0.28f), goldTrimMat, layer);
        CreatePart(torsoPivot, "ScarfCollar", PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), Vector3.zero, new Vector3(0.52f, 0.11f, 0.38f), scarfMat, layer);

        Transform scarfTailPivot = CreateEmptyChild(torsoPivot, "ScarfTailPivot", new Vector3(0f, 0.29f, -0.18f), layer);
        scarfTailPivot.localRotation = Quaternion.Euler(22f, 0f, 0f);
        CreatePart(scarfTailPivot, "ScarfTailMain", PrimitiveType.Cube, new Vector3(-0.05f, -0.18f, -0.05f), new Vector3(8f, 0f, -6f), new Vector3(0.16f, 0.36f, 0.05f), scarfMat, layer);
        CreatePart(scarfTailPivot, "ScarfTailAccent", PrimitiveType.Cube, new Vector3(0.08f, -0.14f, -0.04f), new Vector3(12f, 0f, 10f), new Vector3(0.12f, 0.28f, 0.045f), scarfMat, layer);
    }

    private static void BuildHead(
        Transform headPivot,
        int layer,
        Material headSkinMat,
        Material hairMat,
        Transform existingFaceProps)
    {
        CreatePart(headPivot, "HeadBlock", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.46f, 0.44f, 0.44f), headSkinMat, layer);
        CreatePart(headPivot, "HairTop", PrimitiveType.Cube, new Vector3(0f, 0.22f, -0.01f), Vector3.zero, new Vector3(0.50f, 0.11f, 0.48f), hairMat, layer);
        CreatePart(headPivot, "HairBack", PrimitiveType.Cube, new Vector3(0f, 0.03f, -0.22f), Vector3.zero, new Vector3(0.48f, 0.33f, 0.09f), hairMat, layer);
        CreatePart(headPivot, "HairSideLeft", PrimitiveType.Cube, new Vector3(-0.235f, 0.10f, -0.05f), Vector3.zero, new Vector3(0.07f, 0.18f, 0.30f), hairMat, layer);
        CreatePart(headPivot, "HairSideRight", PrimitiveType.Cube, new Vector3(0.235f, 0.10f, -0.05f), Vector3.zero, new Vector3(0.07f, 0.18f, 0.30f), hairMat, layer);
        CreatePart(headPivot, "HairTuft", PrimitiveType.Cube, new Vector3(0.04f, 0.29f, 0.05f), new Vector3(-12f, 16f, -10f), new Vector3(0.18f, 0.09f, 0.16f), hairMat, layer);

        if (existingFaceProps != null)
        {
            existingFaceProps.SetParent(headPivot, false);
            existingFaceProps.localPosition = new Vector3(0f, -0.17f, 0f);
            existingFaceProps.localRotation = Quaternion.identity;
            existingFaceProps.localScale = new Vector3(0.48f, 0.48f, 0.48f);
            SetLayerRecursive(existingFaceProps.gameObject, layer);
        }
    }

    private static void BuildBoot(
        Transform footPivot,
        int layer,
        Material darkSlateMat,
        Material soleMat,
        Material goldTrimMat)
    {
        CreatePart(footPivot, "BootBody", PrimitiveType.Cube, new Vector3(0f, -0.03f, 0.03f), Vector3.zero, new Vector3(0.24f, 0.18f, 0.36f), darkSlateMat, layer);
        CreatePart(footPivot, "BootToe", PrimitiveType.Cube, new Vector3(0f, -0.06f, 0.21f), Vector3.zero, new Vector3(0.21f, 0.12f, 0.10f), darkSlateMat, layer);
        CreatePart(footPivot, "BootSole", PrimitiveType.Cube, new Vector3(0f, -0.135f, 0.04f), Vector3.zero, new Vector3(0.26f, 0.05f, 0.42f), soleMat, layer);
        CreatePart(footPivot, "BootCuff", PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.03f), Vector3.zero, new Vector3(0.22f, 0.07f, 0.24f), goldTrimMat, layer);
    }

    private static void BuildGloveHand(
        Transform handPivot,
        int layer,
        bool isRightHand,
        Material gloveMat,
        Material goldTrimMat)
    {
        float thumbSideX = -0.11f;
        if (isRightHand == false)
        {
            thumbSideX = 0.11f;
        }

        CreatePart(handPivot, "GlovePalm", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.19f, 0.19f, 0.21f), gloveMat, layer);
        CreatePart(handPivot, "GloveThumb", PrimitiveType.Cube, new Vector3(thumbSideX, 0.04f, 0.04f), new Vector3(0f, 0f, 0f), new Vector3(0.08f, 0.08f, 0.10f), gloveMat, layer);
        CreatePart(handPivot, "GloveCuff", PrimitiveType.Cube, new Vector3(0f, 0f, -0.12f), Vector3.zero, new Vector3(0.21f, 0.21f, 0.06f), goldTrimMat, layer);
    }

    private static void BuildSwordVisual(
        Transform rightHandPivot,
        int layer,
        Material bladeSteelMat,
        Material bladeRidgeMat,
        Material goldTrimMat,
        Material darkSlateMat)
    {
        Transform swordRoot = CreateEmptyChild(rightHandPivot, "SwordVisual", Vector3.zero, layer);
        CreatePart(swordRoot, "SwordPommel", PrimitiveType.Cube, new Vector3(0f, 0f, -0.18f), new Vector3(0f, 0f, 45f), new Vector3(0.11f, 0.11f, 0.09f), goldTrimMat, layer);
        CreatePart(swordRoot, "SwordGrip", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.28f), darkSlateMat, layer);
        CreatePart(swordRoot, "SwordCrossguard", PrimitiveType.Cube, new Vector3(0f, 0f, 0.17f), Vector3.zero, new Vector3(0.42f, 0.10f, 0.09f), goldTrimMat, layer);
        CreatePart(swordRoot, "SwordBladeMain", PrimitiveType.Cube, new Vector3(0f, 0f, 1.03f), Vector3.zero, new Vector3(0.15f, 0.05f, 1.64f), bladeSteelMat, layer);
        CreatePart(swordRoot, "SwordBladeRidge", PrimitiveType.Cube, new Vector3(0f, 0f, 0.96f), Vector3.zero, new Vector3(0.06f, 0.07f, 1.44f), bladeRidgeMat, layer);
        CreatePart(swordRoot, "SwordBladeTip", PrimitiveType.Cube, new Vector3(0f, 0f, 1.845f), new Vector3(0f, 45f, 0f), new Vector3(0.106f, 0.049f, 0.106f), bladeSteelMat, layer);
    }

    private static Transform BuildPotionFlask(
        Transform leftHandPivot,
        int layer,
        Material liquidMat,
        Material glassMat,
        Material corkMat,
        Material goldTrimMat)
    {
        Transform flaskRoot = CreateEmptyChild(leftHandPivot, "PotionFlask", new Vector3(0.02f, 0.12f, 0.10f), layer);
        CreatePart(flaskRoot, "FlaskLiquid", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), liquidMat, layer);
        CreatePart(flaskRoot, "FlaskBand", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.25f, 0.06f, 0.25f), goldTrimMat, layer);
        CreatePart(flaskRoot, "FlaskNeck", PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.09f, 0.07f, 0.09f), glassMat, layer);
        CreatePart(flaskRoot, "FlaskRim", PrimitiveType.Cylinder, new Vector3(0f, 0.20f, 0f), Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), glassMat, layer);
        CreatePart(flaskRoot, "FlaskCork", PrimitiveType.Cylinder, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.07f, 0.045f, 0.07f), corkMat, layer);

        flaskRoot.gameObject.SetActive(false);
        return flaskRoot;
    }

    private static void HideOldHealingCone(Transform playerRoot)
    {
        Transform oldCone = playerRoot.Find("HealingCone");
        if (oldCone != null)
        {
            oldCone.gameObject.SetActive(false);
        }
    }

    private static void DisableBladeHitboxRenderer(Transform playerRoot)
    {
        Transform pivot = playerRoot.Find("WeaponPivot");
        if (pivot == null)
        {
            return;
        }

        Transform blade = pivot.Find("blade");
        if (blade == null)
        {
            return;
        }

        MeshRenderer bladeRenderer = blade.GetComponent<MeshRenderer>();
        if (bladeRenderer != null)
        {
            bladeRenderer.enabled = false;
        }
    }

    private static Transform UpgradeChargeCube(
        Transform playerRoot,
        int layer,
        Material chargeCoreMat,
        Material chargeHaloMat)
    {
        PlayerCombat combat = playerRoot.GetComponent<PlayerCombat>();
        Transform chargeCube = null;
        if (combat != null)
        {
            SerializedObject combatSo = new SerializedObject(combat);
            SerializedProperty cubeProp = combatSo.FindProperty("chargeCube");
            if (cubeProp != null && cubeProp.objectReferenceValue != null)
            {
                chargeCube = cubeProp.objectReferenceValue as Transform;
            }
        }

        if (chargeCube == null)
        {
            chargeCube = playerRoot.Find("Cube");
        }

        if (chargeCube == null)
        {
            return null;
        }

        RemoveRootCapsuleVisual(chargeCube.gameObject);
        ClearChildren(chargeCube);

        chargeCube.gameObject.layer = layer;
        chargeCube.localPosition = new Vector3(-0.34f, 0.16f, 0.94f);
        chargeCube.localRotation = Quaternion.identity;
        chargeCube.localScale = Vector3.one;

        Transform corePivot = CreateEmptyChild(chargeCube, "ChargeCore", Vector3.zero, layer);
        CreatePart(corePivot, "CoreDiamondA", PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 45f, 0f), new Vector3(0.18f, 0.18f, 0.18f), chargeCoreMat, layer);
        CreatePart(corePivot, "CoreDiamondB", PrimitiveType.Cube, Vector3.zero, new Vector3(-45f, 0f, 45f), new Vector3(0.15f, 0.15f, 0.15f), chargeCoreMat, layer);

        Transform outerRing = CreateEmptyChild(chargeCube, "ChargeOuterRing", Vector3.zero, layer);
        BuildRingFrame(outerRing, layer, 0.24f, 0.032f, chargeCoreMat);

        Transform readyHalo = CreateEmptyChild(chargeCube, "ChargeReadyHalo", Vector3.zero, layer);
        BuildRingFrame(readyHalo, layer, 0.30f, 0.042f, chargeHaloMat);
        readyHalo.gameObject.SetActive(false);

        return chargeCube;
    }

    private static void BuildRingFrame(Transform parent, int layer, float radius, float thickness, Material mat)
    {
        float sideLength = radius * 2f;
        CreatePart(parent, "BarTop", PrimitiveType.Cube, new Vector3(0f, radius, 0f), Vector3.zero, new Vector3(sideLength, thickness, thickness), mat, layer);
        CreatePart(parent, "BarBottom", PrimitiveType.Cube, new Vector3(0f, -radius, 0f), Vector3.zero, new Vector3(sideLength, thickness, thickness), mat, layer);
        CreatePart(parent, "BarLeft", PrimitiveType.Cube, new Vector3(-radius, 0f, 0f), Vector3.zero, new Vector3(thickness, sideLength, thickness), mat, layer);
        CreatePart(parent, "BarRight", PrimitiveType.Cube, new Vector3(radius, 0f, 0f), Vector3.zero, new Vector3(thickness, sideLength, thickness), mat, layer);
    }

    private static void WireHealingComponent(GameObject playerObj, Transform potionFlask)
    {
        PlayerHealing healing = playerObj.GetComponent<PlayerHealing>();
        if (healing == null || potionFlask == null)
        {
            return;
        }

        SerializedObject healingSo = new SerializedObject(healing);
        SerializedProperty flaskProp = healingSo.FindProperty("flaskVisual");
        if (flaskProp != null)
        {
            flaskProp.objectReferenceValue = potionFlask;
            healingSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireVisualAnimator(
        GameObject playerObj,
        Transform visualsRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform scarfTailPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform chargeCube,
        Transform chargeCore,
        Transform chargeOuterRing,
        Transform chargeReadyHalo,
        Material shotBeamMat)
    {
        PlayerVisualAnimator anim = playerObj.GetComponent<PlayerVisualAnimator>();
        if (anim == null)
        {
            anim = playerObj.AddComponent<PlayerVisualAnimator>();
        }

        Transform weaponPivot = playerObj.transform.Find("WeaponPivot");

        SerializedObject animSo = new SerializedObject(anim);
        SetObjectRef(animSo, "visualRoot", visualsRoot);
        SetObjectRef(animSo, "torsoPivot", torsoPivot);
        SetObjectRef(animSo, "headPivot", headPivot);
        SetObjectRef(animSo, "scarfTailPivot", scarfTailPivot);
        SetObjectRef(animSo, "leftHandPivot", leftHandPivot);
        SetObjectRef(animSo, "rightHandPivot", rightHandPivot);
        SetObjectRef(animSo, "leftFootPivot", leftFootPivot);
        SetObjectRef(animSo, "rightFootPivot", rightFootPivot);
        SetObjectRef(animSo, "weaponPivot", weaponPivot);
        SetObjectRef(animSo, "chargeCubeRoot", chargeCube);
        SetObjectRef(animSo, "chargeCore", chargeCore);
        SetObjectRef(animSo, "chargeOuterRing", chargeOuterRing);
        SetObjectRef(animSo, "chargeReadyHalo", chargeReadyHalo);
        SetObjectRef(animSo, "shotBeamMaterial", shotBeamMat);
        animSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectRef(SerializedObject so, string propName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
    }

    private static void SetLayerRecursive(GameObject obj, int layer)
    {
        obj.layer = layer;
        Transform t = obj.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            SetLayerRecursive(t.GetChild(i).gameObject, layer);
        }
    }
}
