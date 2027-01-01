using UnityEngine;

public static class WardenCavalryAndOrbPoses
{
    public static void PopulateCavalry(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Tall, lean, diagonally-cloven Warden seated astride the razor-angular crystal warhorse!
        float riderLift = 0.72f;
        corePos = new Vector3(-0.12f, 3.64f + riderLift, 0.08f);
        coreScale = new Vector3(0.72f, 1.04f, 0.64f);

        // --- CONNECTED RIDER PARTS THAT STAY ---
        p[0] = Pose(new Vector3(0.00f, 4.50f + riderLift, 0.16f), new Vector3(10f, 0f, 0f), Vector3.one, false, 0.15f, 0.06f, WardenMeshId.CrownHelm);
        p[1] = Pose(new Vector3(0.06f, 5.22f + riderLift, 0.24f), new Vector3(6f, 0f, -5f), Vector3.one, false, 0.2f, 0.08f, WardenMeshId.CrownSpire);
        p[2] = Pose(new Vector3(-0.22f, 4.74f + riderLift, 0.12f), new Vector3(8f, 0f, 10f), Vector3.one, false, -0.25f, 0.10f, WardenMeshId.CrownCrest);

        // ONLY Right Diagonal Torso Half + Towering Right Back Spire + Pinched Pelvis stay -> Razor Diagonal Cleave!
        p[3] = Pose(new Vector3(0.00f, 3.68f + riderLift, 0.06f), new Vector3(10f, 0f, 0f), Vector3.one, false, 0.25f, 0.14f, WardenMeshId.TorsoRightHalf);
        p[4] = Pose(new Vector3(0.62f, 4.72f + riderLift, -0.22f), new Vector3(-24f, 18f, -26f), new Vector3(1.05f, 1.24f, 1.05f), false, 0.45f, 0.18f, WardenMeshId.BackCrystalSpike);
        p[7] = Pose(new Vector3(0.00f, 2.74f + riderLift, -0.02f), Vector3.zero, Vector3.one, false, 0.1f, 0.18f, WardenMeshId.PelvisBlock);

        // Connected Right Arm swept out holding the sleek curved crystal glaive
        p[10] = Pose(new Vector3(1.06f, 4.24f + riderLift, 0.08f), new Vector3(6f, 14f, -10f), Vector3.one, false, 0.45f, 0.22f, WardenMeshId.PauldronCap);
        p[11] = Pose(new Vector3(1.52f, 3.68f + riderLift, 0.06f), new Vector3(-16f, 12f, 24f), Vector3.one, false, 0.45f, 0.26f, WardenMeshId.UpperArmBlock);
        p[12] = Pose(new Vector3(1.76f, 3.30f + riderLift, 0.78f), new Vector3(74f, 6f, 12f), new Vector3(0.95f, 0.88f, 0.95f), false, 0.50f, 0.30f, WardenMeshId.ForearmBlade);
        p[13] = Pose(new Vector3(1.82f, 3.24f + riderLift, 1.62f), new Vector3(84f, 0f, 0f), Vector3.one, false, 0.50f, 0.34f, WardenMeshId.HandClaw);

        // Long gaunt rider legs straddling the horse flanks
        p[20] = Pose(new Vector3(0.62f, 2.94f, 0.06f), new Vector3(-20f, 10f, 32f), Vector3.one, false, 0.35f, 0.24f, WardenMeshId.ThighBlock);
        p[21] = Pose(new Vector3(0.84f, 1.84f, -0.10f), new Vector3(14f, 8f, 6f), Vector3.one, false, 0.35f, 0.28f, WardenMeshId.ShinGreave);
        p[23] = Pose(new Vector3(0.88f, 1.14f, -0.22f), new Vector3(156f, 0f, -6f), Vector3.one, false, 0.35f, 0.32f, WardenMeshId.FootPoint);

        p[24] = Pose(new Vector3(-0.62f, 2.94f, 0.06f), new Vector3(-20f, -10f, -32f), Vector3.one, false, -0.35f, 0.24f, WardenMeshId.ThighBlock);
        p[25] = Pose(new Vector3(-0.84f, 1.84f, -0.10f), new Vector3(14f, -8f, -6f), Vector3.one, false, -0.35f, 0.28f, WardenMeshId.ShinGreave);
        p[27] = Pose(new Vector3(-0.88f, 1.14f, -0.22f), new Vector3(156f, 0f, 6f), Vector3.one, false, -0.35f, 0.32f, WardenMeshId.FootPoint);

        // --- CANNIBALIZED INTO SLEEK CURVED CRYSTAL GLAIVE (Left Glaive Hand 18 literally flies across to become the Glaive Blade!) ---
        p[5] = Pose(new Vector3(1.82f, 3.96f, 1.56f), new Vector3(78f, 0f, 0f), new Vector3(1.00f, 1.28f, 1.00f), true, 1.35f, 0.14f, WardenMeshId.WeaponShaft);
        p[18] = Pose(new Vector3(1.82f, 4.46f, 4.02f), new Vector3(78f, 0f, 0f), new Vector3(1.18f, 1.22f, 1.18f), true, 1.45f, 0.24f, WardenMeshId.GlaiveCurvedBlade);

        // --- CANNIBALIZED INTO SLEEK RAZOR-ANGULAR CRYSTAL WARHORSE (10 solid lofted pieces!) ---
        p[6] = Pose(new Vector3(0.00f, 2.66f, 1.34f), Vector3.zero, Vector3.one, true, -1.30f, 0.08f, WardenMeshId.HorseChest);
        p[15] = Pose(new Vector3(0.00f, 2.62f, 0.00f), Vector3.zero, Vector3.one, true, -1.20f, 0.14f, WardenMeshId.HorseBarrel);
        p[16] = Pose(new Vector3(0.00f, 2.74f, -1.32f), Vector3.zero, Vector3.one, true, -1.25f, 0.20f, WardenMeshId.HorseCroup);
        p[8] = Pose(new Vector3(0.00f, 3.56f, 2.02f), Vector3.zero, Vector3.one, true, -1.40f, 0.24f, WardenMeshId.HorseNeckMane);
        p[9] = Pose(new Vector3(0.00f, 4.38f, 2.86f), new Vector3(14f, 0f, 0f), Vector3.one, true, -1.45f, 0.30f, WardenMeshId.HorseHead);
        p[17] = Pose(new Vector3(0.00f, 2.58f, -2.44f), Vector3.zero, Vector3.one, true, -1.30f, 0.36f, WardenMeshId.HorseTail);
        p[26] = Pose(new Vector3(-0.42f, 1.62f, 1.88f), Vector3.zero, Vector3.one, true, -1.25f, 0.42f, WardenMeshId.HorseForelegReached);
        p[22] = Pose(new Vector3(0.42f, 1.62f, 1.76f), Vector3.zero, Vector3.one, true, 1.25f, 0.46f, WardenMeshId.HorseForelegTucked);
        p[14] = Pose(new Vector3(0.44f, 1.56f, -1.92f), Vector3.zero, Vector3.one, true, 1.20f, 0.50f, WardenMeshId.HorseHindlegDrive);
        p[19] = Pose(new Vector3(-0.44f, 1.70f, -1.60f), new Vector3(-12f, 0f, 0f), Vector3.one, true, -1.20f, 0.54f, WardenMeshId.HorseHindlegDrive);
    }

    public static void PopulateShardAssault(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        Vector3 orbCenter = new Vector3(0.00f, 3.10f, 0.00f);
        corePos = orbCenter;
        coreScale = new Vector3(1.24f, 1.24f, 1.24f);

        int shellCount = 8;
        float goldenAngle = 2.39996323f;

        for (int i = 0; i < WardenPoseLibrary.PlateCount; i++)
        {
            if (i < shellCount)
            {
                float t = (i + 0.5f) / shellCount;
                float yDir = 1f - (2f * t);
                float rAtY = Mathf.Sqrt(Mathf.Max(0.001f, 1f - (yDir * yDir)));
                float theta = goldenAngle * i;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * rAtY, yDir, Mathf.Sin(theta) * rAtY).normalized;

                Vector3 shellPos = orbCenter + (dir * 0.72f);
                Quaternion orient = Quaternion.FromToRotation(Vector3.up, dir);
                float bias = 1.05f;
                if ((i % 2) == 1) { bias = -1.05f; }

                p[i] = Pose(shellPos, orient.eulerAngles, new Vector3(1.15f, 1.05f, 1.15f), true, bias, 0.04f + (i * 0.03f), WardenMeshId.OrbShellFacet);
            }
            else
            {
                int spikeIdx = i - shellCount;
                int spikeTotal = WardenPoseLibrary.PlateCount - shellCount;
                float t = (spikeIdx + 0.5f) / spikeTotal;
                float yDir = 1f - (2f * t);
                float rAtY = Mathf.Sqrt(Mathf.Max(0.001f, 1f - (yDir * yDir)));
                float theta = (goldenAngle * spikeIdx) + 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * rAtY, yDir, Mathf.Sin(theta) * rAtY).normalized;

                Vector3 spikePos = orbCenter + (dir * 1.56f);
                Quaternion orient = Quaternion.FromToRotation(Vector3.up, dir);
                float lenMult = 1.00f;
                if ((spikeIdx % 3) == 0) { lenMult = 1.28f; }

                float bias = 1.35f;
                if ((spikeIdx % 2) == 1) { bias = -1.35f; }

                p[i] = Pose(spikePos, orient.eulerAngles, new Vector3(1.00f, lenMult, 1.00f), true, bias, 0.14f + (spikeIdx * 0.025f), WardenMeshId.OrbLongSpike);
            }
        }
    }

    private static WardenPlatePose Pose(
        Vector3 localPosition,
        Vector3 localEuler,
        Vector3 localScale,
        bool isDetached,
        float arcBias,
        float peelOrder,
        WardenMeshId meshId)
    {
        return new WardenPlatePose(localPosition, localEuler, localScale, isDetached, arcBias, peelOrder, meshId);
    }
}
