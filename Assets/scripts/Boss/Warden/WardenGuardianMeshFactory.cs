using UnityEngine;

public static class WardenGuardianMeshFactory
{
    public static void PopulateGuardianBodyMeshes(Mesh[] meshes)
    {
        meshes[(int)WardenMeshId.CrownHelm] = BuildSculptedGuardianMask();
        meshes[(int)WardenMeshId.CrownSpire] = BuildAsymmetricGlowingEyes();
        meshes[(int)WardenMeshId.CrownCrest] = BuildSlenderGoldCrown();

        Mesh rightTorso;
        Mesh leftTorso;
        BuildLeanGuardianTorsoHalves(out rightTorso, out leftTorso);
        meshes[(int)WardenMeshId.TorsoRightHalf] = rightTorso;
        meshes[(int)WardenMeshId.TorsoLeftHalf] = leftTorso;

        meshes[(int)WardenMeshId.PelvisBlock] = BuildTaperedWaistAndApron();
        meshes[(int)WardenMeshId.BackCrystalSpike] = BuildAsymmetricBackShard();
        meshes[(int)WardenMeshId.PrismCore] = BuildGuardianHeartCore();

        WardenGuardianLimbMeshes.PopulateLimbMeshes(meshes);
    }

    private static Mesh BuildSculptedGuardianMask()
    {
        Mesh head = WardenMeshMath.BuildLoftedCrystal(
            "MaskCore",
            new Vector3[]
            {
                new Vector3(0.00f, -0.44f, 0.12f),
                new Vector3(0.00f, -0.22f, 0.06f),
                new Vector3(0.00f, 0.06f, 0.02f),
                new Vector3(0.00f, 0.34f, -0.02f),
                new Vector3(0.00f, 0.52f, -0.06f)
            },
            new Vector2[]
            {
                new Vector2(0.16f, 0.19f),
                new Vector2(0.31f, 0.33f),
                new Vector2(0.38f, 0.39f),
                new Vector2(0.35f, 0.37f),
                new Vector2(0.20f, 0.22f)
            },
            6
        );

        Mesh brow = WardenMeshMath.BuildBeveledSlab("MaskBrow", 0.82f, 0.14f, 0.40f, 0.03f);
        Mesh hornIntactR = WardenMeshMath.BuildTaperedSpike("MaskHornIntactR", 0.11f, 0.10f, 0.84f, 0.34f);
        Mesh hornBrokenL = WardenMeshMath.BuildBeveledSlab("MaskHornBrokenL", 0.16f, 0.24f, 0.15f, 0.04f);
        Mesh cheekGuardR = WardenMeshMath.BuildTaperedSpike("MaskCheekR", 0.11f, 0.13f, 0.50f, -0.08f);

        Mesh[] parts = new Mesh[] { head, brow, hornIntactR, hornBrokenL, cheekGuardR };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(0.00f, 0.20f, 0.25f), Quaternion.Euler(18f, 0f, -4f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0.34f, 0.44f, 0.02f), Quaternion.Euler(-14f, 0f, -28f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.30f, 0.33f, 0.04f), Quaternion.Euler(-12f, 0f, 34f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0.30f, -0.14f, 0.20f), Quaternion.Euler(162f, -14f, 12f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_SculptedMask", parts, xforms);
    }

    private static Mesh BuildAsymmetricGlowingEyes()
    {
        Mesh eyeR = WardenMeshMath.BuildBeveledSlab("EyeR", 0.21f, 0.06f, 0.10f, 0.015f);
        Mesh eyeL = WardenMeshMath.BuildBeveledSlab("EyeL", 0.23f, 0.07f, 0.11f, 0.015f);
        Mesh crackFlare = WardenMeshMath.BuildTaperedSpike("EyeCrackL", 0.035f, 0.045f, 0.26f, -0.07f);

        Mesh[] parts = new Mesh[] { eyeR, eyeL, crackFlare };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.TRS(new Vector3(0.18f, 0.04f, 0.37f), Quaternion.Euler(0f, -18f, 16f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.18f, 0.06f, 0.37f), Quaternion.Euler(0f, 18f, -18f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.25f, 0.19f, 0.35f), Quaternion.Euler(10f, 14f, 24f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_AsymmetricEyes", parts, xforms);
    }

    private static Mesh BuildSlenderGoldCrown()
    {
        Mesh circlet = WardenMeshMath.BuildBeveledSlab("CrownCirclet", 0.54f, 0.13f, 0.48f, 0.03f);
        Mesh crestSpire = WardenMeshMath.BuildTaperedSpike("CrownSpire", 0.14f, 0.11f, 0.84f, 0.07f);
        Mesh plumeR = WardenMeshMath.BuildTaperedSpike("CrownPlumeR", 0.065f, 0.055f, 0.92f, 0.36f);
        Mesh plumeL = WardenMeshMath.BuildTaperedSpike("CrownPlumeL", 0.055f, 0.055f, 0.50f, -0.20f);

        Mesh[] parts = new Mesh[] { circlet, crestSpire, plumeR, plumeL };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.TRS(new Vector3(0.00f, 0.00f, 0.00f), Quaternion.Euler(0f, 0f, -6f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0.04f, 0.42f, 0.02f), Quaternion.Euler(-8f, 0f, -8f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0.22f, 0.40f, -0.14f), Quaternion.Euler(-34f, 12f, -26f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.16f, 0.24f, -0.12f), Quaternion.Euler(-24f, -10f, 34f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_GoldCrown", parts, xforms);
    }

    private static void BuildLeanGuardianTorsoHalves(out Mesh rightHalf, out Mesh leftHalf)
    {
        // Lean V-tapered 6-sided Chinese general cuirass
        Mesh coreCuirass = WardenMeshMath.BuildLoftedCrystal(
            "CuirassLoft",
            new Vector3[]
            {
                new Vector3(0.00f, -1.04f, 0.00f),
                new Vector3(0.00f, -0.52f, 0.02f),
                new Vector3(0.00f, 0.14f, 0.06f),
                new Vector3(0.00f, 0.72f, 0.02f),
                new Vector3(0.00f, 1.06f, -0.04f)
            },
            new Vector2[]
            {
                new Vector2(0.46f, 0.35f),
                new Vector2(0.62f, 0.45f),
                new Vector2(0.94f, 0.54f),
                new Vector2(1.04f, 0.52f),
                new Vector2(0.56f, 0.40f)
            },
            6
        );

        Mesh rightBreastplate = WardenMeshMath.BuildLoftedCrystal(
            "RightBreastplate",
            new Vector3[] { new Vector3(0f, -0.42f, 0f), new Vector3(0.05f, 0.08f, 0.08f), new Vector3(0.02f, 0.46f, 0.02f) },
            new Vector2[] { new Vector2(0.30f, 0.14f), new Vector2(0.50f, 0.21f), new Vector2(0.36f, 0.15f) },
            6
        );
        Mesh rightHighCollar = WardenMeshMath.BuildBeveledSlab("RightHighCollar", 0.52f, 0.40f, 0.54f, 0.08f);

        Mesh[] torsoParts = new Mesh[] { coreCuirass, rightBreastplate, rightHighCollar };
        Matrix4x4[] torsoXforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(0.30f, 0.28f, 0.38f), Quaternion.Euler(-6f, -14f, 4f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0.40f, 0.94f, -0.16f), Quaternion.Euler(-14f, 12f, -14f), Vector3.one)
        };
        Mesh fullTorso = WardenMeshMath.CombineSubMeshes("Guardian_FullTorso", torsoParts, torsoXforms);

        // Push slice WAY out to upper-left shoulder corner (~88% intact jade, ONLY a tiny corner adjacent to left arm is crystal!)
        Vector3 planeNormal = new Vector3(0.84f, -0.54f, 0.00f).normalized;
        Vector3 planePoint = new Vector3(-0.62f, 0.56f, 0.00f);

        rightHalf = WardenMeshMath.SliceAndCapMesh("Guardian_TorsoRightJade", fullTorso, planePoint, planeNormal, true);
        Mesh rawCorner = WardenMeshMath.SliceAndCapMesh("Guardian_TorsoLeftCornerRaw", fullTorso, planePoint, planeNormal, false);

        // Intertwined parasitic crystal tendrils crawling across & digging INTO the green jade chest & collarbone!
        Mesh tendrilChest = WardenMeshMath.BuildLoftedCrystal(
            "InvadingTendrilChest",
            new Vector3[]
            {
                new Vector3(-0.78f, 0.64f, 0.26f),
                new Vector3(-0.46f, 0.44f, 0.52f),
                new Vector3(-0.14f, 0.26f, 0.58f),
                new Vector3(0.18f, 0.16f, 0.54f)
            },
            new Vector2[]
            {
                new Vector2(0.18f, 0.16f),
                new Vector2(0.12f, 0.10f),
                new Vector2(0.07f, 0.06f),
                new Vector2(0.015f, 0.015f)
            },
            4
        );
        Mesh tendrilCollar = WardenMeshMath.BuildLoftedCrystal(
            "InvadingTendrilCollar",
            new Vector3[]
            {
                new Vector3(-0.72f, 0.78f, 0.14f),
                new Vector3(-0.44f, 0.88f, 0.34f),
                new Vector3(-0.14f, 0.90f, 0.38f),
                new Vector3(0.08f, 0.78f, 0.40f)
            },
            new Vector2[]
            {
                new Vector2(0.14f, 0.13f),
                new Vector2(0.09f, 0.08f),
                new Vector2(0.055f, 0.05f),
                new Vector2(0.015f, 0.015f)
            },
            4
        );
        Mesh tendrilRib = WardenMeshMath.BuildLoftedCrystal(
            "InvadingTendrilRib",
            new Vector3[]
            {
                new Vector3(-0.84f, 0.44f, 0.20f),
                new Vector3(-0.62f, 0.10f, 0.48f),
                new Vector3(-0.34f, -0.18f, 0.48f),
                new Vector3(-0.12f, -0.34f, 0.40f)
            },
            new Vector2[]
            {
                new Vector2(0.14f, 0.12f),
                new Vector2(0.09f, 0.08f),
                new Vector2(0.05f, 0.045f),
                new Vector2(0.015f, 0.015f)
            },
            4
        );
        Mesh tendrilBack = WardenMeshMath.BuildLoftedCrystal(
            "InvadingTendrilBack",
            new Vector3[]
            {
                new Vector3(-0.74f, 0.68f, -0.24f),
                new Vector3(-0.42f, 0.56f, -0.50f),
                new Vector3(-0.08f, 0.38f, -0.52f)
            },
            new Vector2[]
            {
                new Vector2(0.15f, 0.13f),
                new Vector2(0.09f, 0.08f),
                new Vector2(0.02f, 0.02f)
            },
            4
        );

        Mesh[] leftParts = new Mesh[] { rawCorner, tendrilChest, tendrilCollar, tendrilRib, tendrilBack };
        Matrix4x4[] leftXforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.identity,
            Matrix4x4.identity,
            Matrix4x4.identity,
            Matrix4x4.identity
        };
        leftHalf = WardenMeshMath.CombineSubMeshes("Guardian_TorsoLeftInvadingCrystal", leftParts, leftXforms);
        Object.DestroyImmediate(fullTorso);
        Object.DestroyImmediate(rawCorner);
    }

    private static Mesh BuildTaperedWaistAndApron()
    {
        Mesh belt = WardenMeshMath.BuildLoftedCrystal(
            "ImperialWaist",
            new Vector3[] { new Vector3(0f, -0.26f, 0f), new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0.28f, 0f) },
            new Vector2[] { new Vector2(0.56f, 0.40f), new Vector2(0.62f, 0.44f), new Vector2(0.50f, 0.36f) },
            6
        );
        Mesh frontTasset = WardenMeshMath.BuildLoftedCrystal(
            "PointedApron",
            new Vector3[] { new Vector3(0f, 0.04f, 0.38f), new Vector3(0f, -0.46f, 0.44f), new Vector3(0f, -1.00f, 0.40f) },
            new Vector2[] { new Vector2(0.28f, 0.10f), new Vector2(0.22f, 0.08f), new Vector2(0.06f, 0.04f) },
            4
        );
        Mesh rearTasset = WardenMeshMath.BuildLoftedCrystal(
            "RearApron",
            new Vector3[] { new Vector3(0f, 0.04f, -0.38f), new Vector3(0f, -0.48f, -0.46f), new Vector3(0f, -0.92f, -0.42f) },
            new Vector2[] { new Vector2(0.34f, 0.10f), new Vector2(0.26f, 0.08f), new Vector2(0.08f, 0.04f) },
            4
        );

        Mesh[] parts = new Mesh[] { belt, frontTasset, rearTasset };
        Matrix4x4[] xforms = new Matrix4x4[] { Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity };
        return WardenMeshMath.CombineSubMeshes("Guardian_LeanWaist", parts, xforms);
    }

    private static Mesh BuildAsymmetricBackShard()
    {
        // Compact hugging dual-tendril crystal/armor node (embeds cleanly into shoulder or right shin without sticking out awkwardly!)
        Mesh main = WardenMeshMath.BuildTaperedSpike("ShardMain", 0.18f, 0.15f, 1.18f, 0.16f);
        Mesh tendril = WardenMeshMath.BuildLoftedCrystal(
            "ShardTendril",
            new Vector3[]
            {
                new Vector3(0.00f, -0.20f, 0.02f),
                new Vector3(-0.18f, 0.10f, 0.14f),
                new Vector3(-0.34f, 0.36f, 0.10f)
            },
            new Vector2[] { new Vector2(0.11f, 0.10f), new Vector2(0.07f, 0.06f), new Vector2(0.015f, 0.015f) },
            4
        );
        Mesh[] parts = new Mesh[] { main, tendril };
        Matrix4x4[] xforms = new Matrix4x4[] { Matrix4x4.identity, Matrix4x4.identity };
        return WardenMeshMath.CombineSubMeshes("Guardian_AsymShard", parts, xforms);
    }

    private static Mesh BuildGuardianHeartCore()
    {
        return WardenMeshMath.BuildLoftedCrystal(
            "Guardian_HeartCore",
            new Vector3[] { new Vector3(0f, -0.64f, 0f), new Vector3(0f, 0.00f, 0f), new Vector3(0f, 0.64f, 0f) },
            new Vector2[] { new Vector2(0.04f, 0.04f), new Vector2(0.40f, 0.36f), new Vector2(0.04f, 0.04f) },
            6
        );
    }
}
