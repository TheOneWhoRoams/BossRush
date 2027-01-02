using UnityEngine;

public static class WardenSetpiecePoses
{
    public static void PopulateAscension(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Hovering Full-Lotus Cross-Legged Meditation Pose + Pressed Anjali Mudra Prayer Hands over the Heart
        float lift = 1.15f;
        corePos = new Vector3(0.00f, 2.62f + lift, 0.10f);
        coreScale = new Vector3(0.66f, 0.90f, 0.62f);

        p[0] = WardenGuardianPoses.Pose(new Vector3(0.00f, 3.84f + lift, 0.16f), new Vector3(14f, 0f, 0f), Vector3.one, false, 0.1f, 0.06f, WardenMeshId.CrownHelm);
        p[1] = WardenGuardianPoses.Pose(new Vector3(0.00f, 3.84f + lift, 0.16f), new Vector3(14f, 0f, 0f), Vector3.one, false, 0.1f, 0.07f, WardenMeshId.CrownSpire);
        p[2] = WardenGuardianPoses.Pose(new Vector3(0.02f, 4.28f + lift, 0.10f), new Vector3(10f, 0f, -4f), Vector3.one, false, 0.15f, 0.10f, WardenMeshId.CrownCrest);

        p[3] = WardenGuardianPoses.Pose(new Vector3(0.00f, 2.60f + lift, 0.00f), Vector3.zero, Vector3.one, false, 0.2f, 0.16f, WardenMeshId.TorsoRightHalf);
        p[6] = WardenGuardianPoses.Pose(new Vector3(0.00f, 2.60f + lift, 0.00f), Vector3.zero, Vector3.one, false, -0.2f, 0.16f, WardenMeshId.TorsoLeftHalf);
        p[7] = WardenGuardianPoses.Pose(new Vector3(0.00f, 1.48f + lift, 0.02f), Vector3.zero, Vector3.one, false, 0.0f, 0.20f, WardenMeshId.PelvisBlock);

        // Right Jade Arm: tucked elbow beside ribs -> forearm angled up & in -> upright palm pressed at sternum
        Vector3 rSh = new Vector3(1.06f, 3.16f + lift, 0.06f);
        Vector3 rEl = new Vector3(1.16f, 2.02f + lift, 0.44f);
        Vector3 rWr = new Vector3(0.24f, 2.48f + lift, 0.96f);
        p[11] = PoseBetween(rSh, rEl, Vector3.forward, new Vector3(1.0f, 0.94f, 1.0f), 0.35f, 0.24f, WardenMeshId.UpperArmBlock);
        p[12] = PoseBetween(rEl, rWr, Vector3.forward, new Vector3(0.92f, 0.80f, 0.92f), 0.35f, 0.28f, WardenMeshId.ForearmBlade);
        p[13] = PoseBetween(new Vector3(0.18f, 2.52f + lift, 1.00f), new Vector3(0.12f, 3.18f + lift, 1.00f), Vector3.right, new Vector3(0.82f, 0.96f, 0.82f), 0.25f, 0.32f, WardenMeshId.HandClaw);

        // Left Crystal Arm: mirrored serene prayer -> translucent crystal claw pressed upright against jade palm
        Vector3 lSh = new Vector3(-1.06f, 3.16f + lift, 0.06f);
        Vector3 lEl = new Vector3(-1.16f, 2.02f + lift, 0.44f);
        Vector3 lWr = new Vector3(-0.24f, 2.48f + lift, 0.96f);
        p[16] = PoseBetween(lSh, lEl, Vector3.forward, new Vector3(0.96f, 0.90f, 0.96f), -0.35f, 0.24f, WardenMeshId.LeftUpperArmCrystal);
        p[17] = PoseBetween(lEl, lWr, Vector3.forward, new Vector3(0.84f, 0.72f, 0.84f), -0.35f, 0.28f, WardenMeshId.LeftForearmBlade);
        p[18] = PoseBetween(new Vector3(-0.18f, 2.52f + lift, 1.00f), new Vector3(-0.12f, 3.30f + lift, 1.00f), Vector3.left, new Vector3(0.76f, 0.76f, 0.76f), -0.25f, 0.32f, WardenMeshId.LeftCrystalClaw);

        // Full-Lotus Crossed Legs: thighs splayed wide outward, shins folded cleanly across front of lap
        Vector3 rHip = new Vector3(0.42f, 1.38f + lift, 0.04f);
        Vector3 rKnee = new Vector3(1.42f, 1.12f + lift, 0.56f);
        Vector3 rAnkle = new Vector3(-0.16f, 1.32f + lift, 0.88f);
        p[20] = PoseBetween(rHip, rKnee, Vector3.up, new Vector3(0.96f, 0.86f, 0.96f), 0.30f, 0.36f, WardenMeshId.ThighBlock);
        p[21] = PoseBetween(rKnee, rAnkle, Vector3.up, new Vector3(0.96f, 1.00f, 0.96f), 0.30f, 0.40f, WardenMeshId.ShinGreave);
        p[23] = WardenGuardianPoses.Pose(new Vector3(-0.34f, 1.24f + lift, 0.78f), new Vector3(14f, -74f, 16f), new Vector3(0.92f, 0.92f, 0.92f), false, 0.30f, 0.44f, WardenMeshId.FootPoint);

        Vector3 lHip = new Vector3(-0.42f, 1.38f + lift, 0.02f);
        Vector3 lKnee = new Vector3(-1.42f, 1.04f + lift, 0.46f);
        Vector3 lAnkle = new Vector3(0.16f, 1.14f + lift, 0.68f);
        p[24] = PoseBetween(lHip, lKnee, Vector3.up, new Vector3(0.96f, 0.86f, 0.96f), -0.30f, 0.36f, WardenMeshId.ThighBlock);
        p[25] = PoseBetween(lKnee, lAnkle, Vector3.up, new Vector3(0.96f, 1.00f, 0.96f), -0.30f, 0.40f, WardenMeshId.ShinGreave);
        p[27] = WardenGuardianPoses.Pose(new Vector3(0.34f, 1.08f + lift, 0.60f), new Vector3(14f, 74f, -16f), new Vector3(0.92f, 0.92f, 0.92f), false, -0.30f, 0.44f, WardenMeshId.FootPoint);

        // Orbiting 10-blade Celestial Deity Halo behind crown & shoulders
        int[] haloIds = new int[] { 4, 5, 8, 9, 10, 15, 14, 19, 22, 26 };
        Vector3 haloCenter = new Vector3(0.00f, 3.68f + lift, -0.78f);
        float haloRadius = 2.45f;
        for (int i = 0; i < haloIds.Length; i++)
        {
            float angleDeg = (360f / haloIds.Length) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = haloCenter + new Vector3(Mathf.Sin(angleRad) * haloRadius, Mathf.Cos(angleRad) * haloRadius, 0.00f);
            float bias = 1.25f;
            if ((i % 2) == 1)
            {
                bias = -1.25f;
            }

            p[haloIds[i]] = WardenGuardianPoses.Pose(
                pos,
                new Vector3(0f, 0f, -angleDeg),
                new Vector3(1.36f, 1.66f, 1.10f),
                true,
                bias,
                0.10f + (i * 0.055f),
                WardenMeshId.HaloChevron
            );
        }
    }

    public static void PopulateFinalMeasure(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Wide, braced power stance leaning slightly forward, both arms thrust forward and curved inward
        // cupping a massive unstable energy sphere right between the palms while staring down into it.
        corePos = new Vector3(0.00f, 3.95f, 1.48f);
        coreScale = new Vector3(0.95f, 0.95f, 0.95f);

        // Head tilted down staring intensely into the orb at (0.0, 3.95, 1.48)
        p[0] = WardenGuardianPoses.Pose(new Vector3(0.00f, 5.10f, 0.40f), new Vector3(36f, 0f, 0f), Vector3.one, false, 0.12f, 0.06f, WardenMeshId.CrownHelm);
        p[1] = WardenGuardianPoses.Pose(new Vector3(0.00f, 5.10f, 0.40f), new Vector3(36f, 0f, 0f), Vector3.one, false, 0.12f, 0.07f, WardenMeshId.CrownSpire);
        p[2] = WardenGuardianPoses.Pose(new Vector3(0.02f, 5.44f, 0.66f), new Vector3(32f, 0f, -3f), Vector3.one, false, 0.16f, 0.09f, WardenMeshId.CrownCrest);

        // Broad braced torso leaning forward into the containment strain
        p[3] = WardenGuardianPoses.Pose(new Vector3(0.00f, 3.92f, 0.10f), new Vector3(14f, 0f, 0f), Vector3.one, false, 0.24f, 0.14f, WardenMeshId.TorsoRightHalf);
        p[6] = WardenGuardianPoses.Pose(new Vector3(0.00f, 3.92f, 0.10f), new Vector3(14f, 0f, 0f), Vector3.one, false, -0.24f, 0.14f, WardenMeshId.TorsoLeftHalf);
        p[7] = WardenGuardianPoses.Pose(new Vector3(0.00f, 2.76f, -0.14f), new Vector3(10f, 0f, 0f), Vector3.one, false, 0.00f, 0.18f, WardenMeshId.PelvisBlock);

        // Broad hunched pauldrons angled forward behind the straining shoulders
        p[10] = WardenGuardianPoses.Pose(new Vector3(1.22f, 4.46f, 0.24f), new Vector3(16f, -14f, -10f), Vector3.one, false, 0.35f, 0.20f, WardenMeshId.PauldronCap);
        p[15] = WardenGuardianPoses.Pose(new Vector3(-1.22f, 4.48f, 0.26f), new Vector3(16f, 14f, 12f), Vector3.one, false, -0.35f, 0.20f, WardenMeshId.LeftPauldronCap);

        // Right Jade Arm: thrust forward and curved inward around chest/face height cupping right side of orb
        Vector3 rSh = new Vector3(1.24f, 4.36f, 0.24f);
        Vector3 rEl = new Vector3(1.62f, 3.84f, 0.96f);
        Vector3 rWr = new Vector3(0.94f, 3.88f, 1.66f);
        p[11] = PoseBetween(rSh, rEl, Vector3.up, new Vector3(1.02f, 0.96f, 1.02f), 0.40f, 0.24f, WardenMeshId.UpperArmBlock);
        p[12] = PoseBetween(rEl, rWr, Vector3.up, new Vector3(0.98f, 0.88f, 0.98f), 0.42f, 0.28f, WardenMeshId.ForearmBlade);
        p[13] = PoseBetween(new Vector3(0.90f, 3.88f, 1.70f), new Vector3(0.56f, 3.96f, 2.02f), Vector3.left, new Vector3(0.96f, 0.98f, 0.96f), 0.38f, 0.32f, WardenMeshId.HandClaw);

        // Left Crystal Arm: mirrored forward curve cupping upper-left of the volatile energy sphere
        Vector3 lSh = new Vector3(-1.24f, 4.38f, 0.24f);
        Vector3 lEl = new Vector3(-1.64f, 4.00f, 0.96f);
        Vector3 lWr = new Vector3(-0.94f, 4.04f, 1.66f);
        p[16] = PoseBetween(lSh, lEl, Vector3.up, new Vector3(1.00f, 0.94f, 1.00f), -0.40f, 0.24f, WardenMeshId.LeftUpperArmCrystal);
        p[17] = PoseBetween(lEl, lWr, Vector3.up, new Vector3(0.92f, 0.82f, 0.92f), -0.42f, 0.28f, WardenMeshId.LeftForearmBlade);
        p[18] = PoseBetween(new Vector3(-0.90f, 4.04f, 1.70f), new Vector3(-0.54f, 4.14f, 2.04f), Vector3.right, new Vector3(0.92f, 0.88f, 0.92f), -0.38f, 0.32f, WardenMeshId.LeftCrystalClaw);

        // Wide, grounded, braced martial power stance legs
        Vector3 rk;
        Vector3 ra;
        WardenGuardianPoses.PlaceLegChain(
            p, 20, 21, 23,
            new Vector3(0.56f, 2.68f, -0.04f),
            new Vector3(-26f, 14f, 16f), 0.68f,
            new Vector3(12f, 16f, 4f), 0.74f,
            new Vector3(0f, 18f, 0f),
            0.07f, 0.35f,
            out rk, out ra
        );

        Vector3 lk;
        Vector3 la;
        WardenGuardianPoses.PlaceLegChain(
            p, 24, 25, 27,
            new Vector3(-0.56f, 2.68f, -0.14f),
            new Vector3(-20f, -16f, -18f), 0.68f,
            new Vector3(16f, -16f, -4f), 0.74f,
            new Vector3(0f, -20f, 0f),
            0.07f, -0.35f,
            out lk, out la
        );

        // 8 detached HaloChevron blades pulled behind the shoulders into a tight containment crown
        int[] crownIds = new int[] { 4, 5, 8, 9, 14, 19, 22, 26 };
        Vector3 crownCenter = new Vector3(0.00f, 4.42f, -0.95f);
        float crownRadius = 2.65f;
        for (int i = 0; i < crownIds.Length; i++)
        {
            float angleDeg = (360f / crownIds.Length) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = crownCenter + new Vector3(Mathf.Sin(angleRad) * crownRadius, Mathf.Cos(angleRad) * crownRadius, 0.00f);
            float bias = 1.25f;
            if ((i % 2) == 1)
            {
                bias = -1.25f;
            }

            p[crownIds[i]] = WardenGuardianPoses.Pose(
                pos,
                new Vector3(0f, 0f, -angleDeg),
                new Vector3(1.18f, 1.48f, 1.00f),
                true,
                bias,
                0.08f + (i * 0.055f),
                WardenMeshId.HaloChevron
            );
        }
    }

    public static WardenPlatePose PoseBetween(
        Vector3 fromJoint,
        Vector3 toJoint,
        Vector3 hintForward,
        Vector3 scale,
        float arcBias,
        float peelOrder,
        WardenMeshId meshId)
    {
        Vector3 delta = toJoint - fromJoint;
        Vector3 upVec = Vector3.up;
        if (delta.sqrMagnitude > 0.0001f)
        {
            upVec = -delta.normalized;
        }

        Vector3 fwdVec = Vector3.Cross(Vector3.Cross(upVec, hintForward), upVec);
        if (fwdVec.sqrMagnitude < 0.0001f)
        {
            fwdVec = Vector3.Cross(Vector3.Cross(upVec, Vector3.right), upVec);
        }

        Quaternion rot = Quaternion.LookRotation(fwdVec.normalized, upVec);
        Vector3 center = (fromJoint + toJoint) * 0.5f;
        return new WardenPlatePose(center, rot.eulerAngles, scale, false, arcBias, peelOrder, meshId);
    }
}
