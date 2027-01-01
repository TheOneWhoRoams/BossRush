using UnityEngine;

public static class WardenBodyMeshFactory
{
    public static void PopulateBodyMeshes(Mesh[] meshTable)
    {
        meshTable[(int)WardenMeshId.CrownHelm] = BuildNecklessSpireBase();
        meshTable[(int)WardenMeshId.CrownSpire] = WardenMeshMath.BuildTaperedSpike("Warden_CrownSpire", 0.13f, 0.11f, 1.44f, 0.04f);
        meshTable[(int)WardenMeshId.CrownCrest] = BuildCrownStepBlock();

        // Tall, explosively tapered asymmetric 4-sided diamond torso sliced flush along a razor diagonal plane!
        Mesh fullTorso = BuildAsymmetricHeroicTorso();
        Vector3 planePoint = new Vector3(0.04f, 0.06f, 0.00f);
        Vector3 planeNormal = new Vector3(0.74f, 0.67f, 0.00f).normalized;
        meshTable[(int)WardenMeshId.TorsoRightHalf] = WardenMeshMath.SliceAndCapMesh("Warden_TorsoRightHalf", fullTorso, planePoint, planeNormal, true);
        meshTable[(int)WardenMeshId.TorsoLeftHalf] = WardenMeshMath.SliceAndCapMesh("Warden_TorsoLeftHalf", fullTorso, planePoint, planeNormal, false);
        Object.DestroyImmediate(fullTorso);

        meshTable[(int)WardenMeshId.PelvisBlock] = BuildPinchedPelvis();
        meshTable[(int)WardenMeshId.BackCrystalSpike] = WardenMeshMath.BuildTaperedSpike("Warden_BackSpike", 0.14f, 0.16f, 1.28f, 0.18f);
        meshTable[(int)WardenMeshId.PauldronCap] = BuildRightPauldronWing();
        meshTable[(int)WardenMeshId.LeftPauldronCap] = BuildLeftPauldronHook();
        meshTable[(int)WardenMeshId.UpperArmBlock] = BuildSlenderUpperArm();
        meshTable[(int)WardenMeshId.ForearmBlade] = BuildRightScytheForearm();
        meshTable[(int)WardenMeshId.LeftForearmBlade] = BuildLeftJaggedForearm();
        meshTable[(int)WardenMeshId.HandClaw] = WardenMeshMath.BuildTaperedSpike("Warden_HandClaw", 0.12f, 0.10f, 0.86f, -0.10f);
        meshTable[(int)WardenMeshId.GlaiveHandBlade] = BuildArmSpearOrnament();
        meshTable[(int)WardenMeshId.ThighBlock] = BuildLeanThigh();
        meshTable[(int)WardenMeshId.ShinGreave] = BuildNeedleShin();
        meshTable[(int)WardenMeshId.FootPoint] = WardenMeshMath.BuildTaperedSpike("Warden_FootPoint", 0.09f, 0.14f, 0.72f, 0.06f);
        meshTable[(int)WardenMeshId.AccentSplinter] = WardenMeshMath.BuildTaperedSpike("Warden_AccentSplinter", 0.07f, 0.07f, 1.18f, 0.04f);
        meshTable[(int)WardenMeshId.PrismCore] = BuildPrismCore();
    }

    private static Mesh BuildAsymmetricHeroicTorso()
    {
        // Extreme bottom-to-top flare: razor-pinched waist (0.22) -> explosive jagged broad chest (1.02) on sharp 4-sided diamond facets!
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.86f, 0.00f),
            new Vector3(-0.02f, -0.58f, 0.02f),
            new Vector3(0.04f, -0.10f, 0.08f),
            new Vector3(0.06f, 0.42f, 0.08f),
            new Vector3(0.02f, 0.74f, 0.00f),
            new Vector3(-0.02f, 0.88f, -0.02f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.22f, 0.16f),
            new Vector2(0.27f, 0.20f),
            new Vector2(0.54f, 0.30f),
            new Vector2(1.04f, 0.42f),
            new Vector2(0.76f, 0.30f),
            new Vector2(0.58f, 0.28f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_FullTorsoTemp", centers, radii, 4);
    }

    private static Mesh BuildNecklessSpireBase()
    {
        // Wide neckless triangular monolith rising straight out of the upper torso with sawtooth notches (matching Untitled.png!)
        Mesh mainPeak = WardenMeshMath.BuildLoftedCrystal(
            "Warden_SpireBaseCore",
            new Vector3[]
            {
                new Vector3(0.00f, -0.46f, 0.00f),
                new Vector3(0.04f, -0.12f, 0.02f),
                new Vector3(0.08f, 0.24f, 0.02f),
                new Vector3(0.04f, 0.62f, 0.00f)
            },
            new Vector2[]
            {
                new Vector2(0.62f, 0.32f),
                new Vector2(0.46f, 0.26f),
                new Vector2(0.26f, 0.18f),
                new Vector2(0.05f, 0.05f)
            },
            4
        );
        // Two sharp stepped sawtooth teeth climbing the left (+X on camera-left) slope into the spire
        Mesh notch1 = WardenMeshMath.BuildTaperedSpike("Warden_CrownNotch1", 0.11f, 0.10f, 0.56f, 0.02f);
        Mesh notch2 = WardenMeshMath.BuildTaperedSpike("Warden_CrownNotch2", 0.09f, 0.08f, 0.44f, 0.02f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_NecklessSpireBase",
            new Mesh[] { mainPeak, notch1, notch2 },
            new Matrix4x4[]
            {
                Matrix4x4.identity,
                Matrix4x4.TRS(new Vector3(0.30f, -0.02f, 0.02f), Quaternion.Euler(0f, 0f, -14f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0.20f, 0.22f, 0.02f), Quaternion.Euler(0f, 0f, -10f), Vector3.one)
            }
        );

        Object.DestroyImmediate(mainPeak);
        Object.DestroyImmediate(notch1);
        Object.DestroyImmediate(notch2);
        return combined;
    }

    private static Mesh BuildCrownStepBlock()
    {
        // Angular stepped crystal block jutting sharply off the right (-X) flank of the spire before sweeping to the shoulder!
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.08f, -0.34f, 0.00f),
            new Vector3(-0.04f, 0.00f, 0.02f),
            new Vector3(-0.22f, 0.28f, 0.00f),
            new Vector3(-0.06f, 0.44f, -0.02f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.26f, 0.22f),
            new Vector2(0.28f, 0.22f),
            new Vector2(0.18f, 0.16f),
            new Vector2(0.04f, 0.05f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_CrownStepBlock", centers, radii, 4);
    }

    private static Mesh BuildPinchedPelvis()
    {
        // Razor-narrow diamond waist/hip bridge so silhouette explodes sharply upward
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.36f, 0.00f),
            new Vector3(0.00f, -0.06f, 0.04f),
            new Vector3(0.00f, 0.22f, 0.03f),
            new Vector3(0.00f, 0.34f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.10f, 0.10f),
            new Vector2(0.32f, 0.22f),
            new Vector2(0.28f, 0.20f),
            new Vector2(0.24f, 0.18f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_Pelvis", centers, radii, 4);
    }

    private static Mesh BuildRightPauldronWing()
    {
        // Towering razor-peaked right shoulder wing soaring high and angling down aggressively!
        Vector3[] centers = new Vector3[]
        {
            new Vector3(-0.42f, -0.20f, 0.00f),
            new Vector3(-0.02f, 0.28f, 0.02f),
            new Vector3(0.38f, 0.44f, 0.02f),
            new Vector3(0.60f, -0.02f, 0.00f),
            new Vector3(0.46f, -0.44f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.18f, 0.24f),
            new Vector2(0.30f, 0.32f),
            new Vector2(0.24f, 0.28f),
            new Vector2(0.22f, 0.22f),
            new Vector2(0.14f, 0.16f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_RightPauldronWing", centers, radii, 4);
    }

    private static Mesh BuildLeftPauldronHook()
    {
        // Distinctly ASYMMETRIC left shoulder: wider, lower, jutting sharp outward crystalline hook!
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.40f, -0.14f, 0.00f),
            new Vector3(0.02f, 0.16f, 0.02f),
            new Vector3(-0.56f, 0.22f, 0.00f),
            new Vector3(-0.78f, -0.18f, -0.02f),
            new Vector3(-0.46f, -0.48f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.18f, 0.22f),
            new Vector2(0.26f, 0.28f),
            new Vector2(0.28f, 0.26f),
            new Vector2(0.18f, 0.20f),
            new Vector2(0.14f, 0.15f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_LeftPauldronHook", centers, radii, 4);
    }

    private static Mesh BuildSlenderUpperArm()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.56f, 0.00f),
            new Vector3(0.02f, 0.18f, 0.02f),
            new Vector3(-0.02f, -0.24f, 0.02f),
            new Vector3(0.00f, -0.56f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.17f, 0.17f),
            new Vector2(0.20f, 0.19f),
            new Vector2(0.15f, 0.15f),
            new Vector2(0.12f, 0.12f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_UpperArm", centers, radii, 4);
    }

    private static Mesh BuildRightScytheForearm()
    {
        // Razor-long, blade-thin sweeping weapon forearm matching the double-edged sweep in Untitled.png!
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.92f, 0.00f),
            new Vector3(0.06f, 0.40f, 0.04f),
            new Vector3(0.12f, -0.22f, 0.06f),
            new Vector3(0.04f, -0.76f, 0.02f),
            new Vector3(-0.06f, -1.14f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.13f, 0.14f),
            new Vector2(0.26f, 0.17f),
            new Vector2(0.28f, 0.15f),
            new Vector2(0.14f, 0.10f),
            new Vector2(0.02f, 0.03f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_RightForearmBlade", centers, radii, 4);
    }

    private static Mesh BuildLeftJaggedForearm()
    {
        // Distinctly ASYMMETRIC left forearm: kinked jagged elbow barb + ultra-long tapered crystal scythe!
        Mesh mainBlade = WardenMeshMath.BuildLoftedCrystal(
            "Warden_LeftArmCore",
            new Vector3[]
            {
                new Vector3(0.00f, 0.92f, 0.00f),
                new Vector3(-0.08f, 0.34f, 0.04f),
                new Vector3(-0.14f, -0.30f, 0.06f),
                new Vector3(-0.04f, -0.84f, 0.02f),
                new Vector3(0.06f, -1.24f, 0.00f)
            },
            new Vector2[]
            {
                new Vector2(0.13f, 0.13f),
                new Vector2(0.22f, 0.16f),
                new Vector2(0.24f, 0.14f),
                new Vector2(0.12f, 0.09f),
                new Vector2(0.02f, 0.02f)
            },
            4
        );
        Mesh elbowBarb = WardenMeshMath.BuildTaperedSpike("Warden_LeftElbowBarb", 0.10f, 0.09f, 0.86f, -0.10f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_LeftForearmBlade",
            new Mesh[] { mainBlade, elbowBarb },
            new Matrix4x4[]
            {
                Matrix4x4.identity,
                Matrix4x4.TRS(new Vector3(-0.22f, 0.56f, -0.06f), Quaternion.Euler(-10f, 0f, 34f), Vector3.one)
            }
        );

        Object.DestroyImmediate(mainBlade);
        Object.DestroyImmediate(elbowBarb);
        return combined;
    }

    private static Mesh BuildLeanThigh()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.64f, 0.00f),
            new Vector3(0.00f, 0.22f, 0.03f),
            new Vector3(0.00f, -0.32f, 0.02f),
            new Vector3(0.00f, -0.64f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.19f, 0.20f),
            new Vector2(0.21f, 0.22f),
            new Vector2(0.15f, 0.16f),
            new Vector2(0.12f, 0.13f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_Thigh", centers, radii, 4);
    }

    private static Mesh BuildNeedleShin()
    {
        // Tall razor-narrow crystal stilt shin tapering cleanly to a needle ankle
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.72f, 0.04f),
            new Vector3(0.02f, 0.30f, 0.05f),
            new Vector3(0.00f, -0.24f, 0.00f),
            new Vector3(0.00f, -0.72f, -0.02f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.14f, 0.16f),
            new Vector2(0.18f, 0.19f),
            new Vector2(0.11f, 0.12f),
            new Vector2(0.06f, 0.07f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_ShinGreave", centers, radii, 4);
    }

    private static Mesh BuildArmSpearOrnament()
    {
        // Crisp open crystal diamond collar + twin swept spear-guard fins hugging the right forearm like embedded armor trim!
        Mesh frontBar = WardenMeshMath.BuildTaperedSpike("Warden_OrnFront", 0.05f, 0.05f, 0.64f, 0.00f);
        Mesh backBar = WardenMeshMath.BuildTaperedSpike("Warden_OrnBack", 0.05f, 0.05f, 0.64f, 0.00f);
        Mesh wingOut = WardenMeshMath.BuildTaperedSpike("Warden_OrnWingOut", 0.07f, 0.06f, 0.72f, 0.06f);
        Mesh wingIn = WardenMeshMath.BuildTaperedSpike("Warden_OrnWingIn", 0.06f, 0.05f, 0.52f, -0.04f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_ArmSpearOrnament",
            new Mesh[] { frontBar, backBar, wingOut, wingIn },
            new Matrix4x4[]
            {
                Matrix4x4.TRS(new Vector3(0.02f, 0.04f, 0.22f), Quaternion.Euler(0f, 0f, 76f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0.02f, 0.04f, -0.22f), Quaternion.Euler(0f, 0f, 76f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0.32f, 0.16f, 0.00f), Quaternion.Euler(0f, 0f, -34f), Vector3.one),
                Matrix4x4.TRS(new Vector3(-0.26f, -0.04f, 0.00f), Quaternion.Euler(0f, 0f, 42f), Vector3.one)
            }
        );

        Object.DestroyImmediate(frontBar);
        Object.DestroyImmediate(backBar);
        Object.DestroyImmediate(wingOut);
        Object.DestroyImmediate(wingIn);
        return combined;
    }

    private static Mesh BuildPrismCore()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.58f, 0.00f),
            new Vector3(0.00f, 0.00f, 0.00f),
            new Vector3(0.00f, 0.58f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.02f, 0.02f),
            new Vector2(0.32f, 0.32f),
            new Vector2(0.02f, 0.02f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_PrismCore", centers, radii, 4);
    }
}
