using UnityEngine;

public static class WardenMorphMeshFactory
{
    public static void PopulateMorphMeshes(Mesh[] meshTable)
    {
        meshTable[(int)WardenMeshId.HorseHead] = BuildHorseHead();
        meshTable[(int)WardenMeshId.HorseNeckMane] = BuildHorseNeckMane();
        meshTable[(int)WardenMeshId.HorseChest] = BuildHorseChest();
        meshTable[(int)WardenMeshId.HorseBarrel] = BuildHorseBarrel();
        meshTable[(int)WardenMeshId.HorseCroup] = BuildHorseCroup();
        meshTable[(int)WardenMeshId.HorseTail] = BuildHorseTail();
        meshTable[(int)WardenMeshId.HorseForelegReached] = BuildHorseForelegReached();
        meshTable[(int)WardenMeshId.HorseForelegTucked] = BuildHorseForelegTucked();
        meshTable[(int)WardenMeshId.HorseHindlegDrive] = BuildHorseHindlegDrive();

        meshTable[(int)WardenMeshId.WeaponShaft] = BuildWeaponShaft();
        meshTable[(int)WardenMeshId.SpearHeadGuard] = BuildSpearHeadGuard();
        meshTable[(int)WardenMeshId.GlaiveCurvedBlade] = BuildGlaiveCurvedBlade();
        meshTable[(int)WardenMeshId.JavelinTipWings] = BuildJavelinTipWings();
        meshTable[(int)WardenMeshId.OrbShellFacet] = BuildOrbShellFacet();
        meshTable[(int)WardenMeshId.OrbLongSpike] = WardenMeshMath.BuildTaperedSpike("Warden_OrbSpike", 0.14f, 0.14f, 2.55f, 0.00f);
        meshTable[(int)WardenMeshId.MirrorSlab] = BuildMirrorSlab();
        meshTable[(int)WardenMeshId.HaloChevron] = BuildHaloChevron();
    }

    private static Mesh BuildHorseHead()
    {
        // Razor-creased 4-sided angular equine skull with long sharp muzzle & tall swept crystal ears
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.14f, -0.48f),
            new Vector3(0.00f, 0.08f, -0.16f),
            new Vector3(0.00f, -0.08f, 0.28f),
            new Vector3(0.00f, -0.26f, 0.74f),
            new Vector3(0.00f, -0.34f, 0.94f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.18f, 0.24f),
            new Vector2(0.24f, 0.30f),
            new Vector2(0.18f, 0.21f),
            new Vector2(0.11f, 0.14f),
            new Vector2(0.05f, 0.07f)
        };

        Mesh skull = WardenMeshMath.BuildLoftedCrystal("Warden_HorseSkullPart", centers, radii, 4);
        Mesh leftEar = WardenMeshMath.BuildTaperedSpike("Warden_EarL", 0.06f, 0.09f, 0.72f, -0.04f);
        Mesh rightEar = WardenMeshMath.BuildTaperedSpike("Warden_EarR", 0.06f, 0.09f, 0.66f, 0.04f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_HorseHead",
            new Mesh[] { skull, leftEar, rightEar },
            new Matrix4x4[]
            {
                Matrix4x4.identity,
                Matrix4x4.TRS(new Vector3(-0.14f, 0.48f, -0.34f), Quaternion.Euler(-34f, 0f, 16f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0.14f, 0.46f, -0.32f), Quaternion.Euler(-30f, 0f, -14f), Vector3.one)
            }
        );

        Object.DestroyImmediate(skull);
        Object.DestroyImmediate(leftEar);
        Object.DestroyImmediate(rightEar);
        return combined;
    }

    private static Mesh BuildHorseNeckMane()
    {
        // Tall, lean, razor-arched stallion neck + jagged uneven crystal mane spines
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.74f, -0.44f),
            new Vector3(0.00f, -0.20f, -0.14f),
            new Vector3(0.00f, 0.40f, 0.18f),
            new Vector3(0.00f, 0.86f, 0.44f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.36f, 0.48f),
            new Vector2(0.28f, 0.38f),
            new Vector2(0.22f, 0.30f),
            new Vector2(0.18f, 0.24f)
        };

        Mesh neck = WardenMeshMath.BuildLoftedCrystal("Warden_HorseNeckPart", centers, radii, 4);
        Mesh mane1 = WardenMeshMath.BuildTaperedSpike("Warden_Mane1", 0.09f, 0.18f, 0.96f, 0.00f);
        Mesh mane2 = WardenMeshMath.BuildTaperedSpike("Warden_Mane2", 0.08f, 0.16f, 0.84f, 0.00f);
        Mesh mane3 = WardenMeshMath.BuildTaperedSpike("Warden_Mane3", 0.08f, 0.14f, 0.72f, 0.00f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_HorseNeckMane",
            new Mesh[] { neck, mane1, mane2, mane3 },
            new Matrix4x4[]
            {
                Matrix4x4.identity,
                Matrix4x4.TRS(new Vector3(0f, 0.68f, -0.02f), Quaternion.Euler(-52f, 0f, 0f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0f, 0.20f, -0.34f), Quaternion.Euler(-56f, 0f, 0f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0f, -0.28f, -0.60f), Quaternion.Euler(-60f, 0f, 0f), Vector3.one)
            }
        );

        Object.DestroyImmediate(neck);
        Object.DestroyImmediate(mane1);
        Object.DestroyImmediate(mane2);
        Object.DestroyImmediate(mane3);
        return combined;
    }

    private static Mesh BuildHorseChest()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.02f, -0.68f),
            new Vector3(0.00f, 0.06f, -0.10f),
            new Vector3(0.00f, 0.00f, 0.50f),
            new Vector3(0.00f, -0.12f, 0.86f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.46f, 0.62f),
            new Vector2(0.56f, 0.72f),
            new Vector2(0.44f, 0.58f),
            new Vector2(0.20f, 0.30f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseChest", centers, radii, 4);
    }

    private static Mesh BuildHorseBarrel()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.00f, -0.92f),
            new Vector3(0.00f, -0.04f, 0.00f),
            new Vector3(0.00f, 0.02f, 0.92f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.46f, 0.56f),
            new Vector2(0.38f, 0.48f),
            new Vector2(0.48f, 0.60f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseBarrel", centers, radii, 4);
    }

    private static Mesh BuildHorseCroup()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.10f, -0.86f),
            new Vector3(0.00f, 0.08f, -0.36f),
            new Vector3(0.00f, 0.10f, 0.24f),
            new Vector3(0.00f, 0.00f, 0.68f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.24f, 0.36f),
            new Vector2(0.50f, 0.64f),
            new Vector2(0.52f, 0.62f),
            new Vector2(0.44f, 0.54f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseCroup", centers, radii, 4);
    }

    private static Mesh BuildHorseTail()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.22f, 0.54f),
            new Vector3(0.00f, 0.18f, 0.04f),
            new Vector3(0.00f, -0.08f, -0.58f),
            new Vector3(0.00f, -0.44f, -1.16f),
            new Vector3(0.00f, -0.72f, -1.58f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.10f, 0.14f),
            new Vector2(0.20f, 0.26f),
            new Vector2(0.24f, 0.28f),
            new Vector2(0.14f, 0.16f),
            new Vector2(0.02f, 0.03f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseTail", centers, radii, 4);
    }

    private static Mesh BuildHorseForelegReached()
    {
        // Long, lean, sharp bent crystalline stallion foreleg reaching high forward
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.72f, -0.38f),
            new Vector3(0.00f, 0.16f, 0.10f),
            new Vector3(0.00f, -0.26f, 0.56f),
            new Vector3(0.00f, -0.74f, 0.78f),
            new Vector3(0.00f, -0.98f, 0.92f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.16f, 0.20f),
            new Vector2(0.12f, 0.15f),
            new Vector2(0.10f, 0.12f),
            new Vector2(0.08f, 0.09f),
            new Vector2(0.13f, 0.16f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseForelegReached", centers, radii, 4);
    }

    private static Mesh BuildHorseForelegTucked()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.74f, -0.22f),
            new Vector3(0.00f, 0.12f, 0.34f),
            new Vector3(0.00f, -0.22f, 0.44f),
            new Vector3(0.00f, -0.58f, 0.04f),
            new Vector3(0.00f, -0.76f, -0.08f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.16f, 0.20f),
            new Vector2(0.12f, 0.15f),
            new Vector2(0.11f, 0.13f),
            new Vector2(0.08f, 0.09f),
            new Vector2(0.13f, 0.16f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseForelegTucked", centers, radii, 4);
    }

    private static Mesh BuildHorseHindlegDrive()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, 0.78f, 0.38f),
            new Vector3(0.00f, 0.24f, 0.06f),
            new Vector3(0.00f, -0.08f, -0.44f),
            new Vector3(0.00f, -0.68f, -0.74f),
            new Vector3(0.00f, -0.94f, -0.88f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.19f, 0.24f),
            new Vector2(0.14f, 0.18f),
            new Vector2(0.11f, 0.13f),
            new Vector2(0.08f, 0.09f),
            new Vector2(0.13f, 0.16f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HorseHindlegDrive", centers, radii, 4);
    }

    private static Mesh BuildWeaponShaft()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -1.90f, 0.00f),
            new Vector3(0.00f, -0.60f, 0.00f),
            new Vector3(0.00f, 0.60f, 0.00f),
            new Vector3(0.00f, 1.90f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.06f, 0.06f),
            new Vector2(0.08f, 0.08f),
            new Vector2(0.09f, 0.09f),
            new Vector2(0.07f, 0.07f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_WeaponShaft", centers, radii, 4);
    }

    private static Mesh BuildSpearHeadGuard()
    {
        Mesh blade = WardenMeshMath.BuildTaperedSpike("Warden_SpearBlade", 0.24f, 0.12f, 2.08f, 0.00f);
        Mesh guardL = WardenMeshMath.BuildTaperedSpike("Warden_GuardL", 0.09f, 0.08f, 0.88f, 0.00f);
        Mesh guardR = WardenMeshMath.BuildTaperedSpike("Warden_GuardR", 0.09f, 0.08f, 0.72f, 0.00f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_SpearHeadGuard",
            new Mesh[] { blade, guardL, guardR },
            new Matrix4x4[]
            {
                Matrix4x4.TRS(new Vector3(0f, 0.52f, 0f), Quaternion.identity, Vector3.one),
                Matrix4x4.TRS(new Vector3(-0.30f, -0.38f, 0f), Quaternion.Euler(0f, 0f, 54f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0.28f, -0.34f, 0f), Quaternion.Euler(0f, 0f, -46f), Vector3.one)
            }
        );

        Object.DestroyImmediate(blade);
        Object.DestroyImmediate(guardL);
        Object.DestroyImmediate(guardR);
        return combined;
    }

    private static Mesh BuildGlaiveCurvedBlade()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -1.04f, 0.00f),
            new Vector3(0.00f, -0.30f, 0.12f),
            new Vector3(0.00f, 0.44f, 0.26f),
            new Vector3(0.00f, 1.14f, 0.14f),
            new Vector3(0.00f, 1.66f, -0.18f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.05f, 0.11f),
            new Vector2(0.05f, 0.26f),
            new Vector2(0.04f, 0.29f),
            new Vector2(0.03f, 0.17f),
            new Vector2(0.01f, 0.02f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_GlaiveBlade", centers, radii, 4);
    }

    private static Mesh BuildJavelinTipWings()
    {
        Mesh tip = WardenMeshMath.BuildTaperedSpike("Warden_JavTip", 0.15f, 0.11f, 2.15f, 0.00f);
        Mesh finA = WardenMeshMath.BuildTaperedSpike("Warden_JavFinA", 0.08f, 0.08f, 0.98f, 0.00f);
        Mesh finB = WardenMeshMath.BuildTaperedSpike("Warden_JavFinB", 0.08f, 0.08f, 0.98f, 0.00f);

        Mesh combined = WardenMeshMath.CombineSubMeshes(
            "Warden_JavelinTipWings",
            new Mesh[] { tip, finA, finB },
            new Matrix4x4[]
            {
                Matrix4x4.TRS(new Vector3(0f, 0.42f, 0f), Quaternion.identity, Vector3.one),
                Matrix4x4.TRS(new Vector3(0f, -0.50f, 0.26f), Quaternion.Euler(34f, 0f, 0f), Vector3.one),
                Matrix4x4.TRS(new Vector3(0f, -0.50f, -0.26f), Quaternion.Euler(-34f, 0f, 0f), Vector3.one)
            }
        );

        Object.DestroyImmediate(tip);
        Object.DestroyImmediate(finA);
        Object.DestroyImmediate(finB);
        return combined;
    }

    private static Mesh BuildOrbShellFacet()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.34f, 0.00f),
            new Vector3(0.00f, 0.04f, 0.00f),
            new Vector3(0.00f, 0.34f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.46f, 0.46f),
            new Vector2(0.56f, 0.56f),
            new Vector2(0.18f, 0.18f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_OrbShell", centers, radii, 4);
    }

    private static Mesh BuildMirrorSlab()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -1.75f, 0.00f),
            new Vector3(0.00f, -1.16f, 0.00f),
            new Vector3(0.00f, 1.16f, 0.00f),
            new Vector3(0.00f, 1.75f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.16f, 0.04f),
            new Vector2(0.76f, 0.07f),
            new Vector2(0.76f, 0.07f),
            new Vector2(0.16f, 0.04f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_MirrorSlab", centers, radii, 4);
    }

    private static Mesh BuildHaloChevron()
    {
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0.00f, -0.48f, 0.00f),
            new Vector3(0.00f, 0.00f, 0.00f),
            new Vector3(0.00f, 0.56f, 0.00f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.10f, 0.08f),
            new Vector2(0.24f, 0.12f),
            new Vector2(0.03f, 0.03f)
        };
        return WardenMeshMath.BuildLoftedCrystal("Warden_HaloChevron", centers, radii, 4);
    }
}
