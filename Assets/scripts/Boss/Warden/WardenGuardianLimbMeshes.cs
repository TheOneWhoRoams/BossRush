using UnityEngine;

public static class WardenGuardianLimbMeshes
{
    public static void PopulateLimbMeshes(Mesh[] meshes)
    {
        meshes[(int)WardenMeshId.PauldronCap] = BuildSweepingLamellarPauldron();
        meshes[(int)WardenMeshId.LeftPauldronCap] = BuildWildCrystalShoulder();
        meshes[(int)WardenMeshId.UpperArmBlock] = BuildSculptedJadeBicep();
        meshes[(int)WardenMeshId.LeftUpperArmCrystal] = BuildTwistedCrystalBicep();
        meshes[(int)WardenMeshId.ForearmBlade] = BuildFlutedJadeVambrace();
        meshes[(int)WardenMeshId.LeftForearmBlade] = BuildOvergrownCrystalForearm();
        meshes[(int)WardenMeshId.HandClaw] = BuildSculptedWarriorGauntlet();
        meshes[(int)WardenMeshId.LeftCrystalClaw] = BuildRazorCrystalClaw();
        meshes[(int)WardenMeshId.GlaiveHandBlade] = BuildSlenderGoldCollar();
        meshes[(int)WardenMeshId.AccentSplinter] = BuildCrackedGoldShackle();
        meshes[(int)WardenMeshId.ThighBlock] = BuildTaperedJadeThigh();
        meshes[(int)WardenMeshId.ShinGreave] = BuildTaperedWarriorGreave();
        meshes[(int)WardenMeshId.FootPoint] = BuildPointedWarriorSabaton();
    }

    private static Mesh BuildSweepingLamellarPauldron()
    {
        Mesh upperTier = WardenMeshMath.BuildLoftedCrystal(
            "PauldronSweepTop",
            new Vector3[] { new Vector3(-0.28f, 0.16f, 0f), new Vector3(0.22f, 0.28f, 0f), new Vector3(0.76f, 0.16f, 0f), new Vector3(0.98f, 0.28f, 0f) },
            new Vector2[] { new Vector2(0.16f, 0.42f), new Vector2(0.20f, 0.52f), new Vector2(0.14f, 0.40f), new Vector2(0.05f, 0.15f) },
            6
        );
        Mesh lowerTier = WardenMeshMath.BuildLoftedCrystal(
            "PauldronSweepLow",
            new Vector3[] { new Vector3(-0.14f, -0.06f, 0f), new Vector3(0.30f, -0.16f, 0f), new Vector3(0.70f, -0.32f, 0f) },
            new Vector2[] { new Vector2(0.14f, 0.40f), new Vector2(0.15f, 0.46f), new Vector2(0.08f, 0.26f) },
            6
        );
        Mesh[] parts = new Mesh[] { upperTier, lowerTier };
        Matrix4x4[] xforms = new Matrix4x4[] { Matrix4x4.identity, Matrix4x4.identity };
        return WardenMeshMath.CombineSubMeshes("Guardian_SweepingPauldronR", parts, xforms);
    }

    private static Mesh BuildWildCrystalShoulder()
    {
        // Centered cleanly around the left shoulder socket (0,0,0) with unequal jagged spires erupting outward
        Mesh hub = WardenMeshMath.BuildLoftedCrystal(
            "CrystalShoulderHub",
            new Vector3[] { new Vector3(0.00f, -0.36f, 0f), new Vector3(-0.04f, 0.08f, 0.02f), new Vector3(-0.12f, 0.42f, -0.02f) },
            new Vector2[] { new Vector2(0.30f, 0.30f), new Vector2(0.46f, 0.44f), new Vector2(0.14f, 0.14f) },
            4
        );
        Mesh spireHigh = WardenMeshMath.BuildTaperedSpike("ShoulderSpireHigh", 0.22f, 0.20f, 1.92f, -0.32f);
        Mesh spireOut = WardenMeshMath.BuildTaperedSpike("ShoulderSpireOut", 0.18f, 0.18f, 1.32f, -0.44f);
        Mesh spireFwd = WardenMeshMath.BuildTaperedSpike("ShoulderSpireFwd", 0.13f, 0.13f, 0.96f, -0.10f);

        Mesh[] parts = new Mesh[] { hub, spireHigh, spireOut, spireFwd };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(-0.24f, 0.54f, -0.10f), Quaternion.Euler(-16f, 10f, 24f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.46f, 0.06f, 0.08f), Quaternion.Euler(10f, -12f, 62f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.14f, 0.14f, 0.36f), Quaternion.Euler(38f, 18f, 16f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_WildCrystalShoulderL", parts, xforms);
    }

    private static Mesh BuildSculptedJadeBicep()
    {
        // Strictly coaxial along Y: +0.60 (shoulder) to -0.60 (elbow)
        return WardenMeshMath.BuildLoftedCrystal(
            "Guardian_JadeBicepR",
            new Vector3[] { new Vector3(0f, 0.60f, 0f), new Vector3(0f, 0.12f, 0f), new Vector3(0f, -0.60f, 0f) },
            new Vector2[] { new Vector2(0.26f, 0.26f), new Vector2(0.30f, 0.29f), new Vector2(0.22f, 0.22f) },
            6
        );
    }

    private static Mesh BuildTwistedCrystalBicep()
    {
        // Strictly coaxial along Y: +0.64 (shoulder) to -0.64 (elbow) so elbow joint lines up dead-center!
        Mesh shaft = WardenMeshMath.BuildLoftedCrystal(
            "CrystalBicepShaft",
            new Vector3[] { new Vector3(0f, 0.64f, 0f), new Vector3(0f, 0.06f, 0f), new Vector3(0f, -0.64f, 0f) },
            new Vector2[] { new Vector2(0.26f, 0.25f), new Vector2(0.34f, 0.31f), new Vector2(0.23f, 0.22f) },
            4
        );
        Mesh barb = WardenMeshMath.BuildTaperedSpike("CrystalBicepBarb", 0.14f, 0.14f, 0.92f, -0.26f);
        Mesh[] parts = new Mesh[] { shaft, barb };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(-0.22f, 0.04f, -0.06f), Quaternion.Euler(-14f, 0f, 44f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_CrystalBicepL", parts, xforms);
    }

    private static Mesh BuildFlutedJadeVambrace()
    {
        // Strictly coaxial along Y: +0.70 (elbow) to -0.70 (wrist)
        Mesh core = WardenMeshMath.BuildLoftedCrystal(
            "VambraceLoft",
            new Vector3[] { new Vector3(0f, 0.70f, 0f), new Vector3(0f, 0.20f, 0f), new Vector3(0f, -0.30f, 0f), new Vector3(0f, -0.70f, 0f) },
            new Vector2[] { new Vector2(0.22f, 0.22f), new Vector2(0.32f, 0.30f), new Vector2(0.28f, 0.26f), new Vector2(0.20f, 0.20f) },
            6
        );
        Mesh elbowFin = WardenMeshMath.BuildTaperedSpike("VambraceElbowFin", 0.12f, 0.14f, 0.78f, 0.18f);
        Mesh[] parts = new Mesh[] { core, elbowFin };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(0.22f, 0.36f, -0.08f), Quaternion.Euler(-16f, 0f, -18f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_JadeVambraceR", parts, xforms);
    }

    private static Mesh BuildOvergrownCrystalForearm()
    {
        // Strictly coaxial along Y: +0.82 (elbow) to -0.82 (wrist) so wrist & claw align cleanly!
        Mesh core = WardenMeshMath.BuildLoftedCrystal(
            "CrystalArmCore",
            new Vector3[]
            {
                new Vector3(0f, 0.82f, 0f),
                new Vector3(0f, 0.24f, 0f),
                new Vector3(0f, -0.36f, 0f),
                new Vector3(0f, -0.82f, 0f)
            },
            new Vector2[]
            {
                new Vector2(0.24f, 0.23f),
                new Vector2(0.39f, 0.36f),
                new Vector2(0.32f, 0.30f),
                new Vector2(0.22f, 0.20f)
            },
            4
        );
        Mesh outerRidge = WardenMeshMath.BuildTaperedSpike("CrystalArmRidge", 0.15f, 0.20f, 1.48f, -0.24f);
        Mesh elbowBarb = WardenMeshMath.BuildTaperedSpike("CrystalElbowBarb", 0.14f, 0.14f, 0.94f, -0.20f);

        Mesh[] parts = new Mesh[] { core, outerRidge, elbowBarb };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(-0.24f, -0.10f, 0.02f), Quaternion.Euler(8f, 0f, 168f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.22f, 0.64f, -0.14f), Quaternion.Euler(-34f, 0f, 28f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_CrystalForearmL", parts, xforms);
    }

    private static Mesh BuildSculptedWarriorGauntlet()
    {
        // Strictly coaxial wrist socket at +0.32 down to -0.36 fist tip
        return WardenMeshMath.BuildLoftedCrystal(
            "Guardian_GauntletHandR",
            new Vector3[] { new Vector3(0f, 0.32f, 0f), new Vector3(0f, 0.02f, 0.02f), new Vector3(0f, -0.36f, 0.04f) },
            new Vector2[] { new Vector2(0.22f, 0.20f), new Vector2(0.28f, 0.25f), new Vector2(0.15f, 0.14f) },
            6
        );
    }

    private static Mesh BuildRazorCrystalClaw()
    {
        // Wrist socket strictly centered at (0, +0.40, 0) -> sculpted crystal palm -> 4 rooted curved talons!
        Mesh palm = WardenMeshMath.BuildLoftedCrystal(
            "CrystalClawPalm",
            new Vector3[]
            {
                new Vector3(0.00f, 0.40f, 0.00f),
                new Vector3(0.00f, 0.14f, 0.02f),
                new Vector3(0.00f, -0.06f, 0.04f)
            },
            new Vector2[]
            {
                new Vector2(0.20f, 0.18f),
                new Vector2(0.28f, 0.22f),
                new Vector2(0.26f, 0.16f)
            },
            4
        );

        // 3 fingers + opposing thumb built as continuous curved 3-ring claws rooted cleanly INSIDE the palm knuckles (y = 0.00)!
        Mesh indexFinger = BuildCurvedClawFinger("ClawIndex", new Vector3(0.14f, 0.00f, 0.06f), new Vector3(0.17f, -0.42f, 0.14f), new Vector3(0.10f, -0.82f, 0.04f), 0.075f);
        Mesh middleFinger = BuildCurvedClawFinger("ClawMiddle", new Vector3(0.00f, -0.02f, 0.06f), new Vector3(-0.01f, -0.50f, 0.16f), new Vector3(0.02f, -0.98f, 0.04f), 0.085f);
        Mesh outerFinger = BuildCurvedClawFinger("ClawOuter", new Vector3(-0.15f, 0.00f, 0.04f), new Vector3(-0.20f, -0.38f, 0.10f), new Vector3(-0.12f, -0.74f, 0.02f), 0.070f);
        Mesh thumb = BuildCurvedClawFinger("ClawThumb", new Vector3(0.20f, 0.14f, 0.08f), new Vector3(0.32f, -0.10f, 0.18f), new Vector3(0.22f, -0.36f, 0.14f), 0.070f);

        Mesh[] parts = new Mesh[] { palm, indexFinger, middleFinger, outerFinger, thumb };
        Matrix4x4[] xforms = new Matrix4x4[] { Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity };
        return WardenMeshMath.CombineSubMeshes("Guardian_CrystalClawL", parts, xforms);
    }

    private static Mesh BuildCurvedClawFinger(string name, Vector3 root, Vector3 knuckle, Vector3 tip, float baseRadius)
    {
        return WardenMeshMath.BuildLoftedCrystal(
            name,
            new Vector3[] { root, knuckle, tip },
            new Vector2[] { new Vector2(baseRadius, baseRadius * 0.9f), new Vector2(baseRadius * 0.72f, baseRadius * 0.68f), new Vector2(0.015f, 0.015f) },
            4
        );
    }

    private static Mesh BuildSlenderGoldCollar()
    {
        return WardenMeshMath.BuildLoftedCrystal(
            "Guardian_GoldCollar",
            new Vector3[] { new Vector3(0f, -0.13f, 0f), new Vector3(0f, 0.00f, 0f), new Vector3(0f, 0.13f, 0f) },
            new Vector2[] { new Vector2(0.28f, 0.28f), new Vector2(0.34f, 0.34f), new Vector2(0.28f, 0.28f) },
            6
        );
    }

    private static Mesh BuildCrackedGoldShackle()
    {
        Mesh arcA = WardenMeshMath.BuildBeveledSlab("ShackleArcA", 0.56f, 0.12f, 0.14f, 0.03f);
        Mesh arcB = WardenMeshMath.BuildBeveledSlab("ShackleArcB", 0.46f, 0.12f, 0.14f, 0.03f);
        Mesh[] parts = new Mesh[] { arcA, arcB };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.TRS(new Vector3(0.04f, 0.05f, 0.26f), Quaternion.Euler(14f, -16f, 16f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.06f, -0.07f, -0.26f), Quaternion.Euler(-16f, 18f, -20f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_CrackedShackle", parts, xforms);
    }

    private static Mesh BuildTaperedJadeThigh()
    {
        // Strictly coaxial: +0.68 (hip) to -0.68 (knee)
        return WardenMeshMath.BuildLoftedCrystal(
            "Guardian_TaperedThigh",
            new Vector3[] { new Vector3(0f, 0.68f, 0f), new Vector3(0f, 0.10f, 0.02f), new Vector3(0f, -0.68f, 0f) },
            new Vector2[] { new Vector2(0.33f, 0.33f), new Vector2(0.30f, 0.32f), new Vector2(0.23f, 0.25f) },
            6
        );
    }

    private static Mesh BuildTaperedWarriorGreave()
    {
        // Strictly coaxial: +0.74 (knee) to -0.74 (ankle)
        Mesh shin = WardenMeshMath.BuildLoftedCrystal(
            "GreaveLoft",
            new Vector3[]
            {
                new Vector3(0f, 0.74f, 0f),
                new Vector3(0f, 0.24f, 0f),
                new Vector3(0f, -0.28f, 0f),
                new Vector3(0f, -0.74f, 0f)
            },
            new Vector2[]
            {
                new Vector2(0.27f, 0.29f),
                new Vector2(0.29f, 0.31f),
                new Vector2(0.21f, 0.23f),
                new Vector2(0.15f, 0.16f)
            },
            6
        );
        Mesh kneeFin = WardenMeshMath.BuildTaperedSpike("KneeFin", 0.15f, 0.13f, 0.52f, 0.00f);
        Mesh[] parts = new Mesh[] { shin, kneeFin };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(0.00f, 0.56f, 0.26f), Quaternion.Euler(-14f, 0f, 0f), Vector3.one)
        };
        return WardenMeshMath.CombineSubMeshes("Guardian_WarriorGreave", parts, xforms);
    }

    private static Mesh BuildPointedWarriorSabaton()
    {
        // Ankle socket centered at (0, +0.26, 0), sole rests cleanly on y = 0
        return WardenMeshMath.BuildLoftedCrystal(
            "Guardian_WarriorSabaton",
            new Vector3[]
            {
                new Vector3(0.00f, 0.14f, -0.24f),
                new Vector3(0.00f, 0.14f, 0.10f),
                new Vector3(0.00f, 0.10f, 0.48f),
                new Vector3(0.00f, 0.20f, 0.72f)
            },
            new Vector2[]
            {
                new Vector2(0.17f, 0.15f),
                new Vector2(0.23f, 0.17f),
                new Vector2(0.17f, 0.12f),
                new Vector2(0.06f, 0.06f)
            },
            6
        );
    }
}
