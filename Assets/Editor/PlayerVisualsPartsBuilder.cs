using UnityEngine;

public struct WardenMaterialSet
{
    public Material SurcoatMat;
    public Material ArmorMat;
    public Material BronzeTrimMat;
    public Material CloakMat;
    public Material LeatherMat;
    public Material SteelMat;
    public Material SteelEdgeMat;
    public Material WoodMat;
    public Material RuneGlowMat;
    public Material PotionLiquidMat;
    public Material PotionGlassMat;
    public Material PotionCorkMat;
    public Material ChargeCoreMat;
    public Material ChargeHaloMat;
}

public static class PlayerVisualsPartsBuilder
{
    public static Transform CreateEmptyChild(Transform parent, string childName, Vector3 localPos, int layer)
    {
        GameObject obj = new GameObject(childName);
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;
        return obj.transform;
    }

    public static void BuildTorso(Transform torsoPivot, int layer, WardenMaterialSet mats)
    {
        // First child renderer uses SurcoatMat so PlayerDeath shatter shards inherit weathered bone-parchment.
        CreatePart(torsoPivot, "SurcoatCore", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.52f, 0.44f, 0.32f), mats.SurcoatMat, layer);
        CreatePart(torsoPivot, "SurcoatSkirtFront", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0.055f), new Vector3(-5f, 0f, 0f), new Vector3(0.38f, 0.28f, 0.17f), mats.SurcoatMat, layer);
        CreatePart(torsoPivot, "SurcoatSkirtBack", PrimitiveType.Cube, new Vector3(0f, -0.26f, -0.055f), new Vector3(7f, 0f, 0f), new Vector3(0.40f, 0.30f, 0.17f), mats.SurcoatMat, layer);
        CreatePart(torsoPivot, "SurcoatFrontHemTrim", PrimitiveType.Cube, new Vector3(0f, -0.37f, 0.065f), new Vector3(-5f, 0f, 0f), new Vector3(0.39f, 0.035f, 0.18f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "SurcoatBackHemTrim", PrimitiveType.Cube, new Vector3(0f, -0.39f, -0.07f), new Vector3(7f, 0f, 0f), new Vector3(0.41f, 0.035f, 0.18f), mats.BronzeTrimMat, layer);

        CreatePart(torsoPivot, "CuirassFront", PrimitiveType.Cube, new Vector3(0f, 0.13f, 0.155f), new Vector3(-4f, 0f, 0f), new Vector3(0.44f, 0.30f, 0.08f), mats.ArmorMat, layer);
        CreatePart(torsoPivot, "CuirassCenterRidge", PrimitiveType.Cube, new Vector3(0f, 0.13f, 0.195f), new Vector3(-4f, 0f, 0f), new Vector3(0.10f, 0.27f, 0.035f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "CuirassChestClasp", PrimitiveType.Cube, new Vector3(0f, 0.21f, 0.212f), new Vector3(0f, 0f, 45f), new Vector3(0.095f, 0.095f, 0.03f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "CuirassBackPlate", PrimitiveType.Cube, new Vector3(0f, 0.12f, -0.155f), new Vector3(4f, 0f, 0f), new Vector3(0.44f, 0.30f, 0.08f), mats.ArmorMat, layer);
        CreatePart(torsoPivot, "HipTassetLeft", PrimitiveType.Cube, new Vector3(-0.24f, -0.22f, 0f), new Vector3(0f, 0f, -10f), new Vector3(0.07f, 0.22f, 0.26f), mats.ArmorMat, layer);
        CreatePart(torsoPivot, "HipTassetRight", PrimitiveType.Cube, new Vector3(0.24f, -0.22f, 0f), new Vector3(0f, 0f, 10f), new Vector3(0.07f, 0.22f, 0.26f), mats.ArmorMat, layer);

        BuildBackRuneCrest(torsoPivot, layer, mats);
        BuildPauldron(torsoPivot, -1f, "Left", layer, mats);
        BuildPauldron(torsoPivot, 1f, "Right", layer, mats);
        BuildBeltAndPouch(torsoPivot, layer, mats);
        BuildMantleAndCloakTails(torsoPivot, layer, mats);
    }

    public static void BuildHoodedHead(Transform headPivot, int layer, WardenMaterialSet mats)
    {
        // Shadowed iron face-plate and twin glowing cyan eye slits recessed beneath the hood brow.
        CreatePart(headPivot, "VisorCore", PrimitiveType.Cube, new Vector3(0f, 0.01f, 0.02f), Vector3.zero, new Vector3(0.34f, 0.34f, 0.34f), mats.ArmorMat, layer);
        CreatePart(headPivot, "VisorLowerMask", PrimitiveType.Cube, new Vector3(0f, -0.095f, 0.175f), new Vector3(8f, 0f, 0f), new Vector3(0.27f, 0.17f, 0.06f), mats.ArmorMat, layer);
        CreatePart(headPivot, "VisorNoseBridge", PrimitiveType.Cube, new Vector3(0f, -0.025f, 0.208f), new Vector3(6f, 0f, 0f), new Vector3(0.038f, 0.18f, 0.04f), mats.BronzeTrimMat, layer);
        CreatePart(headPivot, "EyeSlitLeft", PrimitiveType.Cube, new Vector3(-0.075f, 0.045f, 0.202f), new Vector3(0f, 0f, -10f), new Vector3(0.088f, 0.030f, 0.030f), mats.RuneGlowMat, layer);
        CreatePart(headPivot, "EyeSlitRight", PrimitiveType.Cube, new Vector3(0.075f, 0.045f, 0.202f), new Vector3(0f, 0f, 10f), new Vector3(0.088f, 0.030f, 0.030f), mats.RuneGlowMat, layer);

        // Deep pointed layered geometric cowl framing the shadowed face-plate.
        CreatePart(headPivot, "HoodCrown", PrimitiveType.Cube, new Vector3(0f, 0.20f, -0.01f), new Vector3(-10f, 0f, 0f), new Vector3(0.46f, 0.14f, 0.50f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodBrowPeak", PrimitiveType.Cube, new Vector3(0f, 0.175f, 0.238f), new Vector3(14f, 0f, 45f), new Vector3(0.15f, 0.15f, 0.10f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodBrowTrimLeft", PrimitiveType.Cube, new Vector3(-0.125f, 0.135f, 0.245f), new Vector3(8f, 0f, 22f), new Vector3(0.21f, 0.036f, 0.055f), mats.BronzeTrimMat, layer);
        CreatePart(headPivot, "HoodBrowTrimRight", PrimitiveType.Cube, new Vector3(0.125f, 0.135f, 0.245f), new Vector3(8f, 0f, -22f), new Vector3(0.21f, 0.036f, 0.055f), mats.BronzeTrimMat, layer);
        CreatePart(headPivot, "HoodSideLeft", PrimitiveType.Cube, new Vector3(-0.22f, -0.01f, 0.01f), new Vector3(0f, -8f, -8f), new Vector3(0.10f, 0.40f, 0.48f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodSideRight", PrimitiveType.Cube, new Vector3(0.22f, -0.01f, 0.01f), new Vector3(0f, 8f, 8f), new Vector3(0.10f, 0.40f, 0.48f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodBackUpper", PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.22f), new Vector3(14f, 0f, 0f), new Vector3(0.44f, 0.34f, 0.14f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodBackDrape", PrimitiveType.Cube, new Vector3(0f, -0.14f, -0.21f), new Vector3(18f, 0f, 0f), new Vector3(0.42f, 0.20f, 0.12f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodPointedTail", PrimitiveType.Cube, new Vector3(0f, 0.23f, -0.26f), new Vector3(-32f, 0f, 0f), new Vector3(0.22f, 0.18f, 0.28f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodPointedTip", PrimitiveType.Cube, new Vector3(0f, 0.18f, -0.37f), new Vector3(-44f, 0f, 0f), new Vector3(0.12f, 0.11f, 0.18f), mats.CloakMat, layer);
        CreatePart(headPivot, "HoodCrestTrim", PrimitiveType.Cube, new Vector3(0f, 0.26f, -0.12f), new Vector3(-22f, 0f, 0f), new Vector3(0.045f, 0.045f, 0.36f), mats.BronzeTrimMat, layer);
        CreatePart(headPivot, "HoodGorgetBase", PrimitiveType.Cube, new Vector3(0f, -0.20f, 0.02f), Vector3.zero, new Vector3(0.42f, 0.09f, 0.40f), mats.ArmorMat, layer);
    }

    public static void BuildBoot(Transform footPivot, int layer, WardenMaterialSet mats)
    {
        CreatePart(footPivot, "BootSole", PrimitiveType.Cube, new Vector3(0f, -0.135f, 0.04f), Vector3.zero, new Vector3(0.25f, 0.05f, 0.42f), mats.ArmorMat, layer);
        CreatePart(footPivot, "BootLeatherBody", PrimitiveType.Cube, new Vector3(0f, -0.025f, 0.02f), Vector3.zero, new Vector3(0.22f, 0.19f, 0.34f), mats.LeatherMat, layer);
        CreatePart(footPivot, "BootToeCap", PrimitiveType.Cube, new Vector3(0f, -0.055f, 0.205f), new Vector3(12f, 0f, 0f), new Vector3(0.20f, 0.125f, 0.12f), mats.SteelMat, layer);
        CreatePart(footPivot, "BootShinPlate", PrimitiveType.Cube, new Vector3(0f, 0.065f, 0.11f), new Vector3(-10f, 0f, 0f), new Vector3(0.21f, 0.22f, 0.09f), mats.ArmorMat, layer);
        CreatePart(footPivot, "BootShinRidge", PrimitiveType.Cube, new Vector3(0f, 0.075f, 0.155f), new Vector3(-10f, 0f, 0f), new Vector3(0.045f, 0.19f, 0.03f), mats.BronzeTrimMat, layer);
        CreatePart(footPivot, "BootCuff", PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.02f), Vector3.zero, new Vector3(0.24f, 0.065f, 0.25f), mats.BronzeTrimMat, layer);
    }

    public static void BuildGauntletHand(Transform handPivot, int layer, bool isRightHand, WardenMaterialSet mats)
    {
        float thumbSideX = -0.11f;
        if (isRightHand == false)
        {
            thumbSideX = 0.11f;
        }

        CreatePart(handPivot, "GauntletPalm", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.17f, 0.20f), mats.LeatherMat, layer);
        CreatePart(handPivot, "GauntletBackplate", PrimitiveType.Cube, new Vector3(0f, 0.055f, 0.01f), Vector3.zero, new Vector3(0.195f, 0.095f, 0.21f), mats.ArmorMat, layer);
        CreatePart(handPivot, "GauntletKnuckleGuard", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.095f), Vector3.zero, new Vector3(0.205f, 0.085f, 0.065f), mats.ArmorMat, layer);
        CreatePart(handPivot, "GauntletThumb", PrimitiveType.Cube, new Vector3(thumbSideX, 0.02f, 0.04f), Vector3.zero, new Vector3(0.075f, 0.08f, 0.105f), mats.LeatherMat, layer);
        CreatePart(handPivot, "GauntletBracer", PrimitiveType.Cube, new Vector3(0f, 0f, -0.14f), Vector3.zero, new Vector3(0.20f, 0.20f, 0.11f), mats.ArmorMat, layer);
        CreatePart(handPivot, "GauntletBronzeTrim", PrimitiveType.Cube, new Vector3(0f, 0f, -0.105f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.045f), mats.BronzeTrimMat, layer);

        if (isRightHand == false)
        {
            CreatePart(handPivot, "CastingRuneInset", PrimitiveType.Cube, new Vector3(0f, 0.103f, 0.01f), new Vector3(0f, 45f, 0f), new Vector3(0.068f, 0.018f, 0.068f), mats.RuneGlowMat, layer);
        }
    }

    public static void BuildBattleAxeVisual(Transform rightHandPivot, int layer, WardenMaterialSet mats)
    {
        Transform axeRoot = CreateEmptyChild(rightHandPivot, "AxeVisual", Vector3.zero, layer);

        // Haft runs along local +Z from -0.22 (pommel) to +1.85 (spear finial tip).
        CreatePart(axeRoot, "AxePommelSpike", PrimitiveType.Cube, new Vector3(0f, 0f, -0.22f), new Vector3(0f, 45f, 0f), new Vector3(0.075f, 0.075f, 0.075f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxePommelCap", PrimitiveType.Cube, new Vector3(0f, 0f, -0.16f), new Vector3(0f, 0f, 45f), new Vector3(0.095f, 0.095f, 0.07f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxeGripGuardLower", PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(0.105f, 0.105f, 0.04f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxeLeatherGrip", PrimitiveType.Cube, new Vector3(0f, 0f, 0.14f), Vector3.zero, new Vector3(0.088f, 0.088f, 0.30f), mats.LeatherMat, layer);
        CreatePart(axeRoot, "AxeGripGuardUpper", PrimitiveType.Cube, new Vector3(0f, 0f, 0.30f), Vector3.zero, new Vector3(0.115f, 0.105f, 0.045f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxeWoodHaft", PrimitiveType.Cube, new Vector3(0f, 0f, 0.78f), Vector3.zero, new Vector3(0.072f, 0.072f, 1.02f), mats.WoodMat, layer);
        CreatePart(axeRoot, "AxeHaftMidBand", PrimitiveType.Cube, new Vector3(0f, 0f, 0.76f), Vector3.zero, new Vector3(0.088f, 0.088f, 0.06f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxeHeadLowerCollar", PrimitiveType.Cube, new Vector3(0f, 0f, 1.16f), Vector3.zero, new Vector3(0.12f, 0.10f, 0.06f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxeHeadSocket", PrimitiveType.Cube, new Vector3(0f, 0f, 1.42f), Vector3.zero, new Vector3(0.16f, 0.092f, 0.48f), mats.SteelMat, layer);
        CreatePart(axeRoot, "AxeHeadUpperCollar", PrimitiveType.Cube, new Vector3(0f, 0f, 1.67f), Vector3.zero, new Vector3(0.115f, 0.095f, 0.055f), mats.BronzeTrimMat, layer);
        CreatePart(axeRoot, "AxeSpearFinialBase", PrimitiveType.Cube, new Vector3(0f, 0f, 1.74f), Vector3.zero, new Vector3(0.095f, 0.058f, 0.14f), mats.SteelMat, layer);
        CreatePart(axeRoot, "AxeSpearFinialTip", PrimitiveType.Cube, new Vector3(0f, 0f, 1.81f), new Vector3(0f, 45f, 0f), new Vector3(0.078f, 0.050f, 0.078f), mats.SteelEdgeMat, layer);

        // Symmetric double-bit bearded blades fanning along local -X and +X (thickness along Y).
        BuildAxeBladeWing(axeRoot, -1f, "Left", layer, mats);
        BuildAxeBladeWing(axeRoot, 1f, "Right", layer, mats);
    }

    public static Transform BuildPotionFlask(Transform leftHandPivot, int layer, WardenMaterialSet mats)
    {
        Transform flaskRoot = CreateEmptyChild(leftHandPivot, "PotionFlask", new Vector3(0.02f, 0.12f, 0.10f), layer);
        CreatePart(flaskRoot, "FlaskLiquid", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), mats.PotionLiquidMat, layer);
        CreatePart(flaskRoot, "FlaskBand", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.25f, 0.06f, 0.25f), mats.BronzeTrimMat, layer);
        CreatePart(flaskRoot, "FlaskNeck", PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.09f, 0.07f, 0.09f), mats.PotionGlassMat, layer);
        CreatePart(flaskRoot, "FlaskRim", PrimitiveType.Cylinder, new Vector3(0f, 0.20f, 0f), Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), mats.PotionGlassMat, layer);
        CreatePart(flaskRoot, "FlaskCork", PrimitiveType.Cylinder, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.07f, 0.045f, 0.07f), mats.PotionCorkMat, layer);

        flaskRoot.gameObject.SetActive(false);
        return flaskRoot;
    }

    public static void BuildChargeOrbChildren(Transform chargeCube, int layer, WardenMaterialSet mats)
    {
        if (chargeCube == null)
        {
            return;
        }

        Transform corePivot = CreateEmptyChild(chargeCube, "ChargeCore", Vector3.zero, layer);
        CreatePart(corePivot, "CoreDiamondA", PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 45f, 0f), new Vector3(0.18f, 0.18f, 0.18f), mats.ChargeCoreMat, layer);
        CreatePart(corePivot, "CoreDiamondB", PrimitiveType.Cube, Vector3.zero, new Vector3(-45f, 0f, 45f), new Vector3(0.15f, 0.15f, 0.15f), mats.ChargeCoreMat, layer);

        Transform outerRing = CreateEmptyChild(chargeCube, "ChargeOuterRing", Vector3.zero, layer);
        BuildRingFrame(outerRing, layer, 0.24f, 0.032f, mats.ChargeCoreMat);

        Transform readyHalo = CreateEmptyChild(chargeCube, "ChargeReadyHalo", Vector3.zero, layer);
        BuildRingFrame(readyHalo, layer, 0.30f, 0.042f, mats.ChargeHaloMat);
        readyHalo.gameObject.SetActive(false);
    }

    private static void BuildBackRuneCrest(Transform torsoPivot, int layer, WardenMaterialSet mats)
    {
        CreatePart(torsoPivot, "BackRuneFrame", PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.200f), new Vector3(4f, 0f, 45f), new Vector3(0.17f, 0.17f, 0.024f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "BackRuneDiamond", PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.213f), new Vector3(4f, 0f, 45f), new Vector3(0.115f, 0.115f, 0.022f), mats.RuneGlowMat, layer);
        CreatePart(torsoPivot, "BackRuneSpine", PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.210f), new Vector3(4f, 0f, 0f), new Vector3(0.032f, 0.23f, 0.018f), mats.RuneGlowMat, layer);
        CreatePart(torsoPivot, "BackRuneCrossbar", PrimitiveType.Cube, new Vector3(0f, 0.11f, -0.208f), new Vector3(4f, 0f, 0f), new Vector3(0.16f, 0.028f, 0.016f), mats.RuneGlowMat, layer);
    }

    private static void BuildPauldron(Transform torsoPivot, float sideSign, string sideTag, int layer, WardenMaterialSet mats)
    {
        CreatePart(torsoPivot, "PauldronUpper" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.32f, 0.24f, 0f), new Vector3(0f, 0f, -sideSign * 22f), new Vector3(0.20f, 0.12f, 0.34f), mats.ArmorMat, layer);
        CreatePart(torsoPivot, "PauldronTrim" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.35f, 0.21f, 0f), new Vector3(0f, 0f, -sideSign * 22f), new Vector3(0.16f, 0.035f, 0.36f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "PauldronLower" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.38f, 0.13f, 0f), new Vector3(0f, 0f, -sideSign * 34f), new Vector3(0.10f, 0.13f, 0.28f), mats.ArmorMat, layer);
    }

    private static void BuildBeltAndPouch(Transform torsoPivot, int layer, WardenMaterialSet mats)
    {
        CreatePart(torsoPivot, "LeatherBelt", PrimitiveType.Cube, new Vector3(0f, -0.10f, 0f), Vector3.zero, new Vector3(0.55f, 0.085f, 0.36f), mats.LeatherMat, layer);
        CreatePart(torsoPivot, "BeltBuckle", PrimitiveType.Cube, new Vector3(0f, -0.10f, 0.185f), Vector3.zero, new Vector3(0.12f, 0.11f, 0.04f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "BeltSidePouch", PrimitiveType.Cube, new Vector3(-0.27f, -0.15f, 0.07f), new Vector3(0f, 0f, -8f), new Vector3(0.09f, 0.13f, 0.13f), mats.LeatherMat, layer);
        CreatePart(torsoPivot, "BeltPouchClasp", PrimitiveType.Cube, new Vector3(-0.315f, -0.13f, 0.07f), new Vector3(0f, 0f, -8f), new Vector3(0.025f, 0.045f, 0.06f), mats.BronzeTrimMat, layer);
    }

    private static void BuildMantleAndCloakTails(Transform torsoPivot, int layer, WardenMaterialSet mats)
    {
        CreatePart(torsoPivot, "MantleCollar", PrimitiveType.Cube, new Vector3(0f, 0.30f, -0.01f), Vector3.zero, new Vector3(0.54f, 0.10f, 0.38f), mats.CloakMat, layer);
        CreatePart(torsoPivot, "MantleClasp", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0.185f), new Vector3(0f, 0f, 45f), new Vector3(0.075f, 0.075f, 0.035f), mats.BronzeTrimMat, layer);
        CreatePart(torsoPivot, "MantleDrapeLeft", PrimitiveType.Cube, new Vector3(-0.22f, 0.27f, -0.15f), new Vector3(14f, 0f, 12f), new Vector3(0.20f, 0.12f, 0.12f), mats.CloakMat, layer);
        CreatePart(torsoPivot, "MantleDrapeRight", PrimitiveType.Cube, new Vector3(0.22f, 0.27f, -0.15f), new Vector3(14f, 0f, -12f), new Vector3(0.20f, 0.12f, 0.12f), mats.CloakMat, layer);

        // Preserve exact ScarfTailPivot name and rest offset so PlayerVisualAnimator flutters the cloak tails.
        Transform scarfTailPivot = CreateEmptyChild(torsoPivot, "ScarfTailPivot", new Vector3(0f, 0.29f, -0.18f), layer);
        scarfTailPivot.localRotation = Quaternion.Euler(22f, 0f, 0f);

        CreatePart(scarfTailPivot, "CloakTailLeftUpper", PrimitiveType.Cube, new Vector3(-0.14f, -0.20f, -0.04f), new Vector3(8f, 0f, -7f), new Vector3(0.17f, 0.42f, 0.042f), mats.CloakMat, layer);
        CreatePart(scarfTailPivot, "CloakTailLeftTip", PrimitiveType.Cube, new Vector3(-0.17f, -0.44f, -0.08f), new Vector3(14f, 0f, -11f), new Vector3(0.11f, 0.20f, 0.034f), mats.CloakMat, layer);
        CreatePart(scarfTailPivot, "CloakTailLeftTrim", PrimitiveType.Cube, new Vector3(-0.215f, -0.22f, -0.045f), new Vector3(8f, 0f, -7f), new Vector3(0.025f, 0.40f, 0.046f), mats.BronzeTrimMat, layer);

        CreatePart(scarfTailPivot, "CloakTailRightUpper", PrimitiveType.Cube, new Vector3(0.14f, -0.18f, -0.04f), new Vector3(10f, 0f, 8f), new Vector3(0.15f, 0.38f, 0.042f), mats.CloakMat, layer);
        CreatePart(scarfTailPivot, "CloakTailRightTip", PrimitiveType.Cube, new Vector3(0.17f, -0.39f, -0.08f), new Vector3(16f, 0f, 12f), new Vector3(0.09f, 0.18f, 0.034f), mats.CloakMat, layer);
        CreatePart(scarfTailPivot, "CloakTailRightTrim", PrimitiveType.Cube, new Vector3(0.205f, -0.20f, -0.045f), new Vector3(10f, 0f, 8f), new Vector3(0.025f, 0.36f, 0.046f), mats.BronzeTrimMat, layer);
    }

    private static void BuildAxeBladeWing(Transform axeRoot, float sideSign, string sideTag, int layer, WardenMaterialSet mats)
    {
        CreatePart(axeRoot, "AxeBladeNeck" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.19f, 0f, 1.42f), Vector3.zero, new Vector3(0.26f, 0.064f, 0.30f), mats.SteelMat, layer);
        CreatePart(axeRoot, "AxeBladeUpperLobe" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.225f, 0f, 1.555f), new Vector3(0f, -sideSign * 18f, 0f), new Vector3(0.165f, 0.056f, 0.20f), mats.SteelMat, layer);
        CreatePart(axeRoot, "AxeBladeLowerBeard" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.225f, 0f, 1.275f), new Vector3(0f, sideSign * 18f, 0f), new Vector3(0.170f, 0.058f, 0.23f), mats.SteelMat, layer);

        CreatePart(axeRoot, "AxeEdgeCenter" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.352f, 0f, 1.42f), Vector3.zero, new Vector3(0.072f, 0.046f, 0.25f), mats.SteelEdgeMat, layer);
        CreatePart(axeRoot, "AxeEdgeUpper" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.322f, 0f, 1.595f), new Vector3(0f, -sideSign * 18f, 0f), new Vector3(0.068f, 0.044f, 0.20f), mats.SteelEdgeMat, layer);
        CreatePart(axeRoot, "AxeEdgeLower" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.322f, 0f, 1.235f), new Vector3(0f, sideSign * 18f, 0f), new Vector3(0.068f, 0.044f, 0.23f), mats.SteelEdgeMat, layer);

        // Dual-cheek rune inlays protrude cleanly on both +Y and -Y blade faces.
        CreatePart(axeRoot, "AxeRuneBar" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.20f, 0f, 1.42f), Vector3.zero, new Vector3(0.030f, 0.076f, 0.16f), mats.RuneGlowMat, layer);
        CreatePart(axeRoot, "AxeRuneDiamond" + sideTag, PrimitiveType.Cube, new Vector3(sideSign * 0.20f, 0f, 1.42f), new Vector3(0f, 45f, 0f), new Vector3(0.062f, 0.082f, 0.062f), mats.RuneGlowMat, layer);
    }

    private static void BuildRingFrame(Transform parent, int layer, float radius, float thickness, Material mat)
    {
        float sideLength = radius * 2f;
        float verticalLength = sideLength - thickness;
        CreatePart(parent, "BarTop", PrimitiveType.Cube, new Vector3(0f, radius, 0f), Vector3.zero, new Vector3(sideLength, thickness, thickness), mat, layer);
        CreatePart(parent, "BarBottom", PrimitiveType.Cube, new Vector3(0f, -radius, 0f), Vector3.zero, new Vector3(sideLength, thickness, thickness), mat, layer);
        CreatePart(parent, "BarLeft", PrimitiveType.Cube, new Vector3(-radius, 0f, 0f), Vector3.zero, new Vector3(thickness, verticalLength, thickness), mat, layer);
        CreatePart(parent, "BarRight", PrimitiveType.Cube, new Vector3(radius, 0f, 0f), Vector3.zero, new Vector3(thickness, verticalLength, thickness), mat, layer);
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

        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && mat != null)
        {
            renderer.sharedMaterial = mat;
        }

        return obj.transform;
    }
}
