using UnityEngine;

public static class WardenCavalryAndOrbPoses
{
    public static void PopulateCavalry(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Inner core stays exposed right along the diagonal slash gap of the cloven rider!
        float riderLift = 1.18f;
        corePos = new Vector3(-0.08f, 2.58f + riderLift, 0.06f);
        coreScale = new Vector3(0.72f, 0.96f, 0.64f);

        // --- RIDER PARTS THAT STAY ---
        // Crown tilted forward into the charge
        p[0] = Pose(new Vector3(0.02f, 3.86f + riderLift, 0.24f), new Vector3(18f, 8f, -4f), new Vector3(0.60f, 0.94f, 0.60f), false, 0.2f, 0.06f);
        p[1] = Pose(new Vector3(0.26f, 3.58f + riderLift, 0.16f), new Vector3(16f, 16f, -18f), new Vector3(0.58f, 0.70f, 0.56f), false, 0.25f, 0.10f);
        p[2] = Pose(new Vector3(-0.16f, 3.44f + riderLift, 0.18f), new Vector3(12f, -14f, 26f), new Vector3(0.46f, 0.54f, 0.46f), false, -0.25f, 0.12f);

        // Right Diagonal Torso Half stays intact (clean diagonal cleave from upper-left to lower-right!)
        p[3] = Pose(new Vector3(0.28f, 2.98f + riderLift, 0.18f), new Vector3(16f, 14f, -26f), new Vector3(0.92f, 0.98f, 0.76f), false, 0.35f, 0.14f);
        p[4] = Pose(new Vector3(0.48f, 3.24f + riderLift, 0.08f), new Vector3(14f, 20f, -48f), new Vector3(0.66f, 0.76f, 0.56f), false, 0.45f, 0.16f);
        p[5] = Pose(new Vector3(0.24f, 2.46f + riderLift, 0.16f), new Vector3(12f, 14f, -34f), new Vector3(0.76f, 0.92f, 0.66f), false, 0.35f, 0.20f);
        p[6] = Pose(new Vector3(0.18f, 1.98f + riderLift, 0.04f), new Vector3(8f, 10f, -22f), new Vector3(0.60f, 0.66f, 0.58f), false, 0.25f, 0.22f);

        // Right Arm stays, swept wide/back to swing the crystal glaive!
        p[11] = Pose(new Vector3(0.96f, 3.20f + riderLift, 0.04f), new Vector3(10f, 24f, -58f), new Vector3(1.12f, 1.04f, 0.72f), false, 0.55f, 0.24f);
        p[12] = Pose(new Vector3(1.28f, 2.74f + riderLift, -0.10f), new Vector3(-18f, 16f, -38f), new Vector3(0.72f, 0.96f, 0.62f), false, 0.50f, 0.28f);
        p[13] = Pose(new Vector3(1.52f, 2.46f + riderLift, 0.36f), new Vector3(64f, 14f, -20f), new Vector3(0.80f, 1.24f, 0.58f), false, 0.55f, 0.32f);
        p[14] = Pose(new Vector3(1.74f, 2.54f + riderLift, 0.24f), new Vector3(60f, 20f, -24f), new Vector3(0.44f, 0.88f, 0.42f), false, 0.65f, 0.36f);
        p[15] = Pose(new Vector3(1.60f, 2.38f + riderLift, 0.88f), new Vector3(82f, 10f, -12f), new Vector3(0.52f, 0.70f, 0.46f), false, 0.55f, 0.38f);

        // Both Legs stay, straddling the crystal horse flanks
        p[21] = Pose(new Vector3(0.64f, 2.48f, 0.02f), new Vector3(26f, 16f, -34f), new Vector3(0.66f, 0.98f, 0.56f), false, 0.40f, 0.26f);
        p[22] = Pose(new Vector3(0.74f, 1.76f, -0.16f), new Vector3(-18f, 14f, -10f), new Vector3(0.54f, 0.96f, 0.48f), false, 0.45f, 0.30f);
        p[24] = Pose(new Vector3(0.76f, 1.26f, -0.28f), new Vector3(-28f, 10f, -6f), new Vector3(0.38f, 0.54f, 0.36f), false, 0.40f, 0.34f);

        p[25] = Pose(new Vector3(-0.64f, 2.48f, 0.02f), new Vector3(26f, -16f, 34f), new Vector3(0.66f, 0.98f, 0.56f), false, -0.40f, 0.26f);
        p[26] = Pose(new Vector3(-0.74f, 1.76f, -0.16f), new Vector3(-18f, -14f, 10f), new Vector3(0.54f, 0.96f, 0.48f), false, -0.45f, 0.30f);
        p[28] = Pose(new Vector3(-0.76f, 1.26f, -0.28f), new Vector3(-28f, -10f, 6f), new Vector3(0.38f, 0.54f, 0.36f), false, -0.40f, 0.34f);

        // --- CANNIBALIZED INTO GLAIVE (4 plates: Left outer splinter 19, Left wrist 20, Motes 29, 30) ---
        // Sweeping crystal polearm gripped by right hand at (1.60, 3.56, 0.88) angled forward-up
        p[20] = Pose(new Vector3(1.62f, 3.44f, 0.72f), new Vector3(76f, 6f, 0f), new Vector3(0.38f, 2.18f, 0.38f), true, 1.35f, 0.14f);
        p[19] = Pose(new Vector3(1.66f, 3.88f, 2.46f), new Vector3(72f, 6f, -8f), new Vector3(0.84f, 1.88f, 0.46f), true, 1.45f, 0.24f);
        p[29] = Pose(new Vector3(1.64f, 3.72f, 1.74f), new Vector3(64f, 12f, -18f), new Vector3(0.54f, 0.82f, 0.44f), true, 1.20f, 0.32f);
        p[30] = Pose(new Vector3(1.56f, 3.04f, -0.86f), new Vector3(-104f, 6f, 0f), new Vector3(0.42f, 1.06f, 0.38f), true, -1.25f, 0.40f);

        // --- CANNIBALIZED INTO FLOATING MID-GALLOP STATUE HORSE (12 plates: Left Torso 7..10, Left Shoulder/Arm 16..18, Shin Spurs 23,27, Motes 31..33) ---
        // Note: Plate meshes are thin along local Z (0.30 thick) and wide along local X (0.68 wide),
        // so rotating body plates around Y=90 turns their broad faceted silhouette into a bold, unmistakable side-profile horse!
        // 7: Broad faceted horse chest / brisket (deep sculpted front chest)
        p[7] = Pose(new Vector3(0.00f, 2.02f, 1.06f), new Vector3(14f, 90f, 0f), new Vector3(1.55f, 1.38f, 2.85f), true, -1.30f, 0.08f);
        // 10: Mid-barrel saddle torso (solid core volume connecting chest & hindquarters)
        p[10] = Pose(new Vector3(0.00f, 2.06f, -0.04f), new Vector3(0f, 90f, 84f), new Vector3(1.36f, 1.72f, 2.55f), true, 1.20f, 0.14f);
        // 16: Muscular crystalline hindquarters / croup
        p[16] = Pose(new Vector3(0.00f, 2.16f, -1.12f), new Vector3(-10f, 90f, 0f), new Vector3(1.50f, 1.42f, 2.65f), true, -1.25f, 0.20f);
        // 8: Proud arched horse neck rising high from the chest
        p[8] = Pose(new Vector3(0.00f, 2.90f, 1.62f), new Vector3(0f, 90f, -34f), new Vector3(1.32f, 1.42f, 1.95f), true, -1.40f, 0.24f);
        // 9: Angular crystal horse head & pointed muzzle jutting forward-down
        p[9] = Pose(new Vector3(0.00f, 3.24f, 2.38f), new Vector3(0f, 90f, -118f), new Vector3(1.08f, 1.38f, 1.65f), true, -1.45f, 0.30f);
        // 17: Swept-back crystalline mane & horned crest along the arched neck
        p[17] = Pose(new Vector3(0.00f, 3.58f, 1.82f), new Vector3(0f, 90f, 44f), new Vector3(0.84f, 1.18f, 1.10f), true, -1.35f, 0.36f);
        // 18: Flowing swept crystalline tail plume streaming behind hindquarters
        p[18] = Pose(new Vector3(0.00f, 2.22f, -2.28f), new Vector3(0f, 90f, 58f), new Vector3(0.92f, 1.56f, 1.05f), true, -1.30f, 0.42f);
        // 23: Reared right foreleg bent dynamically mid-gallop
        p[23] = Pose(new Vector3(0.46f, 1.38f, 1.68f), new Vector3(0f, 90f, -48f), new Vector3(0.76f, 1.34f, 0.96f), true, 1.25f, 0.46f);
        // 27: Reaching left foreleg stretched forward mid-gallop
        p[27] = Pose(new Vector3(-0.46f, 1.26f, 2.02f), new Vector3(0f, 90f, -66f), new Vector3(0.76f, 1.44f, 0.96f), true, -1.25f, 0.50f);
        // 31: Driving right hindleg kicking far back
        p[31] = Pose(new Vector3(0.48f, 1.28f, -1.86f), new Vector3(0f, 90f, 52f), new Vector3(0.78f, 1.46f, 0.96f), true, 1.20f, 0.54f);
        // 32: Driving left hindleg driving back
        p[32] = Pose(new Vector3(-0.48f, 1.42f, -1.52f), new Vector3(0f, 90f, 38f), new Vector3(0.78f, 1.36f, 0.96f), true, -1.20f, 0.58f);
        // 33: Underbelly crystal keel tying brisket and croup into a crisp hovering warhorse statue
        p[33] = Pose(new Vector3(0.00f, 1.66f, 0.06f), new Vector3(0f, 90f, 92f), new Vector3(0.92f, 1.88f, 1.85f), true, 1.10f, 0.62f);
    }

    public static void PopulateShardAssault(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Entire Warden unravels into a dense hovering prism orb bristling with long radial glass spikes!
        Vector3 orbCenter = new Vector3(0.00f, 2.75f, 0.00f);
        corePos = orbCenter;
        coreScale = new Vector3(1.18f, 1.18f, 1.18f);

        // First 8 plates form a tight inner faceted crystal shell hugging the blazing core
        int innerShellCount = 8;
        float goldenAngle = 2.39996323f;

        for (int i = 0; i < WardenPoseLibrary.PlateCount; i++)
        {
            if (i < innerShellCount)
            {
                float t = (i + 0.5f) / innerShellCount;
                float yDir = 1f - (2f * t);
                float radiusAtY = Mathf.Sqrt(Mathf.Max(0.001f, 1f - (yDir * yDir)));
                float theta = goldenAngle * i;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * radiusAtY, yDir, Mathf.Sin(theta) * radiusAtY).normalized;

                Vector3 shellPos = orbCenter + (dir * 0.78f);
                Quaternion orient = Quaternion.FromToRotation(Vector3.up, dir);
                Vector3 scale = new Vector3(0.82f, 0.88f, 0.68f);
                float bias = 1.05f;
                if ((i % 2) == 1)
                {
                    bias = -1.05f;
                }

                p[i] = Pose(shellPos, orient.eulerAngles, scale, true, bias, 0.04f + (i * 0.025f));
            }
            else
            {
                // Remaining 26 plates become razor-long radially jutting glass spikes!
                int spikeIdx = i - innerShellCount;
                int spikeTotal = WardenPoseLibrary.PlateCount - innerShellCount;
                float t = (spikeIdx + 0.5f) / spikeTotal;
                float yDir = 1f - (2f * t);
                float radiusAtY = Mathf.Sqrt(Mathf.Max(0.001f, 1f - (yDir * yDir)));
                float theta = (goldenAngle * spikeIdx) + 0.45f;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * radiusAtY, yDir, Mathf.Sin(theta) * radiusAtY).normalized;

                float radialOffset = 1.48f;
                float spikeLength = 1.72f;
                if ((spikeIdx % 3) == 0)
                {
                    radialOffset = 1.66f;
                    spikeLength = 2.08f;
                }

                Vector3 spikePos = orbCenter + (dir * radialOffset);
                Quaternion orient = Quaternion.FromToRotation(Vector3.up, dir);
                Vector3 scale = new Vector3(0.38f, spikeLength, 0.36f);

                float bias = 1.35f;
                if ((spikeIdx % 2) == 1)
                {
                    bias = -1.35f;
                }

                p[i] = Pose(spikePos, orient.eulerAngles, scale, true, bias, 0.14f + (spikeIdx * 0.022f));
            }
        }
    }

    private static WardenPlatePose Pose(
        Vector3 localPosition,
        Vector3 localEuler,
        Vector3 localScale,
        bool isDetached,
        float arcBias,
        float peelOrder)
    {
        return new WardenPlatePose(localPosition, localEuler, localScale, isDetached, arcBias, peelOrder);
    }
}
