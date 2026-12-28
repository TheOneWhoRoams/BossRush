using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerVisualsBuilder
{
    private const string MaterialFolder = "Assets/Materials/Player";

    [MenuItem("BossRush/Build Sanctuary Warden Player Visuals")]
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

        WardenMaterialSet mats = CreateWardenMaterialSet();
        Material shotBeamMat = CreateOrUpdateMaterial("Player_ShotBeam_Mat.mat", new Color(1.0f, 0.88f, 0.35f, 1f), 0.0f, 0.90f, true, new Color(2.6f, 2.0f, 0.5f, 1f));

        int visualLayer = visualsTransform.gameObject.layer;

        RemoveRootCapsuleVisual(visualsTransform.gameObject);
        ClearChildren(visualsTransform);

        visualsTransform.localPosition = Vector3.zero;
        visualsTransform.localRotation = Quaternion.identity;
        visualsTransform.localScale = Vector3.one;

        Transform torsoPivot = PlayerVisualsPartsBuilder.CreateEmptyChild(visualsTransform, "TorsoPivot", new Vector3(0f, -0.05f, 0f), visualLayer);
        PlayerVisualsPartsBuilder.BuildTorso(torsoPivot, visualLayer, mats);
        Transform scarfTailPivot = torsoPivot.Find("ScarfTailPivot");

        Transform headPivot = PlayerVisualsPartsBuilder.CreateEmptyChild(visualsTransform, "HeadPivot", new Vector3(0f, 0.64f, 0f), visualLayer);
        PlayerVisualsPartsBuilder.BuildHoodedHead(headPivot, visualLayer, mats);

        Transform leftFootPivot = PlayerVisualsPartsBuilder.CreateEmptyChild(visualsTransform, "LeftFootPivot", new Vector3(-0.22f, -0.84f, 0.02f), visualLayer);
        PlayerVisualsPartsBuilder.BuildBoot(leftFootPivot, visualLayer, mats);

        Transform rightFootPivot = PlayerVisualsPartsBuilder.CreateEmptyChild(visualsTransform, "RightFootPivot", new Vector3(0.22f, -0.84f, 0.02f), visualLayer);
        PlayerVisualsPartsBuilder.BuildBoot(rightFootPivot, visualLayer, mats);

        Transform rightHandPivot = PlayerVisualsPartsBuilder.CreateEmptyChild(visualsTransform, "RightHandPivot", new Vector3(0.56f, -0.08f, 0.12f), visualLayer);
        rightHandPivot.localRotation = Quaternion.Euler(-20f, 8f, -88f);
        PlayerVisualsPartsBuilder.BuildGauntletHand(rightHandPivot, visualLayer, true, mats);
        PlayerVisualsPartsBuilder.BuildBattleAxeVisual(rightHandPivot, visualLayer, mats);

        Transform leftHandPivot = PlayerVisualsPartsBuilder.CreateEmptyChild(visualsTransform, "LeftHandPivot", new Vector3(-0.56f, -0.08f, 0.10f), visualLayer);
        PlayerVisualsPartsBuilder.BuildGauntletHand(leftHandPivot, visualLayer, false, mats);
        Transform potionFlask = PlayerVisualsPartsBuilder.BuildPotionFlask(leftHandPivot, visualLayer, mats);

        HideOldHealingCone(playerObj.transform);
        DisableBladeHitboxRenderer(playerObj.transform);

        Transform chargeCube = UpgradeChargeCube(playerObj.transform, visualLayer, mats);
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

        bool sceneSaved = false;
        if (string.IsNullOrEmpty(playerObj.scene.path) == false)
        {
            sceneSaved = EditorSceneManager.SaveScene(playerObj.scene);
        }

        return "OK: Built Sanctuary Warden visuals and wired PlayerVisualAnimator on "
            + playerObj.name
            + " (sceneSaved="
            + sceneSaved.ToString()
            + ").";
    }

    private static WardenMaterialSet CreateWardenMaterialSet()
    {
        WardenMaterialSet mats = new WardenMaterialSet();
        mats.SurcoatMat = CreateOrUpdateMaterial("Player_Surcoat_Mat.mat", new Color(0.68f, 0.65f, 0.58f, 1f), 0.04f, 0.24f, false, Color.black);
        mats.ArmorMat = CreateOrUpdateMaterial("Player_Armor_Mat.mat", new Color(0.17f, 0.19f, 0.24f, 1f), 0.45f, 0.42f, false, Color.black);
        mats.BronzeTrimMat = CreateOrUpdateMaterial("Player_BronzeTrim_Mat.mat", new Color(0.62f, 0.50f, 0.32f, 1f), 0.62f, 0.54f, false, Color.black);
        mats.CloakMat = CreateOrUpdateMaterial("Player_Cloak_Mat.mat", new Color(0.44f, 0.11f, 0.13f, 1f), 0.0f, 0.20f, false, Color.black);
        mats.LeatherMat = CreateOrUpdateMaterial("Player_Leather_Mat.mat", new Color(0.20f, 0.15f, 0.12f, 1f), 0.04f, 0.24f, false, Color.black);
        mats.SteelMat = CreateOrUpdateMaterial("Player_AxeSteel_Mat.mat", new Color(0.46f, 0.50f, 0.57f, 1f), 0.74f, 0.64f, false, Color.black);
        mats.SteelEdgeMat = CreateOrUpdateMaterial("Player_AxeEdge_Mat.mat", new Color(0.84f, 0.88f, 0.94f, 1f), 0.84f, 0.80f, false, Color.black);
        mats.WoodMat = CreateOrUpdateMaterial("Player_AxeWood_Mat.mat", new Color(0.26f, 0.19f, 0.13f, 1f), 0.0f, 0.20f, false, Color.black);
        mats.RuneGlowMat = CreateOrUpdateMaterial("Player_RuneGlow_Mat.mat", new Color(0.30f, 0.88f, 1.0f, 1f), 0.1f, 0.82f, true, new Color(0.25f * 1.35f, 0.85f * 1.35f, 1.15f * 1.35f, 1f));
        mats.PotionLiquidMat = CreateOrUpdateMaterial("Player_PotionLiquid_Mat.mat", new Color(0.18f, 0.90f, 0.48f, 1f), 0.05f, 0.80f, true, new Color(0.10f, 0.65f, 0.30f, 1f));
        mats.PotionGlassMat = CreateOrUpdateMaterial("Player_PotionGlass_Mat.mat", new Color(0.78f, 0.91f, 0.97f, 1f), 0.15f, 0.88f, false, Color.black);
        mats.PotionCorkMat = CreateOrUpdateMaterial("Player_PotionCork_Mat.mat", new Color(0.62f, 0.42f, 0.26f, 1f), 0.0f, 0.20f, false, Color.black);
        mats.ChargeCoreMat = CreateOrUpdateMaterial("Player_ChargeCore_Mat.mat", new Color(0.15f, 0.85f, 1.0f, 1f), 0.1f, 0.85f, true, new Color(0.20f, 0.95f, 1.2f, 1f));
        mats.ChargeHaloMat = CreateOrUpdateMaterial("Player_ChargeHalo_Mat.mat", new Color(1.0f, 0.80f, 0.15f, 1f), 0.1f, 0.85f, true, new Color(2.4f, 1.8f, 0.3f, 1f));
        return mats;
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

        mat.enableInstancing = true;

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

    private static Transform UpgradeChargeCube(Transform playerRoot, int layer, WardenMaterialSet mats)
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

        PlayerVisualsPartsBuilder.BuildChargeOrbChildren(chargeCube, layer, mats);
        chargeCube.gameObject.SetActive(false);
        return chargeCube;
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
}
