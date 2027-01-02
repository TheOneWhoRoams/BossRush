using UnityEngine;

public static class WardenGuardianPoses
{
    public static void PopulateFormPoses(WardenFormId formId, WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        if (formId == WardenFormId.SpearRush) { PopulateSpearRush(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.JavelinThrow) { PopulateJavelinThrow(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.Cavalry) { PopulateCavalry(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.ShardAssault) { WardenCavalryAndOrbPoses.PopulateShardAssault(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.Ascension)
        {
            WardenSetpiecePoses.PopulateAscension(p, out corePos, out coreScale);
            return;
        }

        if (formId == WardenFormId.FinalMeasure)
        {
            WardenSetpiecePoses.PopulateFinalMeasure(p, out corePos, out coreScale);
            return;
        }

        PopulateSentinel(p, out corePos, out coreScale);
    }

    public static void PopulateSentinel(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        corePos = new Vector3(-0.24f, 4.42f, 0.06f);
        coreScale = new Vector3(0.62f, 0.88f, 0.56f);

        // 0..2: Sculpted angular jade guardian mask + asymmetric glowing eyes + tilted pale-gold imperial crown
        p[0] = Pose(new Vector3(0.02f, 5.42f, 0.12f), new Vector3(6f, -6f, -3f), Vector3.one, false, 0.1f, 0.05f, WardenMeshId.CrownHelm);
        p[1] = Pose(new Vector3(0.02f, 5.42f, 0.12f), new Vector3(6f, -6f, -3f), Vector3.one, false, 0.1f, 0.06f, WardenMeshId.CrownSpire);
        p[2] = Pose(new Vector3(0.04f, 5.86f, 0.06f), new Vector3(2f, -6f, -5f), Vector3.one, false, 0.15f, 0.08f, WardenMeshId.CrownCrest);

        // 3, 6, 7: ~88% intact jade cuirass + tiny adjacent crystal shoulder corner with invading tendrils + lean waist
        p[3] = Pose(new Vector3(0.00f, 4.18f, 0.00f), new Vector3(2f, -6f, 0f), Vector3.one, false, 0.3f, 0.14f, WardenMeshId.TorsoRightHalf);
        p[6] = Pose(new Vector3(0.00f, 4.18f, 0.00f), new Vector3(2f, -6f, 0f), Vector3.one, false, -0.3f, 0.14f, WardenMeshId.TorsoLeftHalf);
        p[7] = Pose(new Vector3(0.00f, 3.04f, 0.00f), new Vector3(0f, -4f, 0f), Vector3.one, false, 0.0f, 0.18f, WardenMeshId.PelvisBlock);

        // 4: Right jade shoulder mantle | 5: Right asymmetrical hip-skirt | 8: Compact crystal burst behind left shoulder | 9: Carved dark armor fin
        p[4] = Pose(new Vector3(0.70f, 5.02f, -0.34f), new Vector3(-20f, 14f, -20f), new Vector3(0.84f, 0.96f, 0.84f), false, 0.55f, 0.20f, WardenMeshId.BackCrystalSpike);
        p[5] = Pose(new Vector3(0.68f, 2.54f, 0.08f), new Vector3(172f, 14f, 22f), new Vector3(0.92f, 0.86f, 0.72f), false, 0.60f, 0.24f, WardenMeshId.BackCrystalSpike);
        p[8] = Pose(new Vector3(-0.84f, 5.18f, -0.26f), new Vector3(-22f, -18f, 34f), new Vector3(0.84f, 1.06f, 0.84f), false, -0.60f, 0.20f, WardenMeshId.BackCrystalSpike);
        p[9] = Pose(new Vector3(-0.62f, 3.44f, -0.38f), new Vector3(-16f, -24f, 52f), new Vector3(0.62f, 0.68f, 0.62f), false, -0.65f, 0.24f, WardenMeshId.BackCrystalSpike);

        // 10..14: Mathematically aligned Right Jade Arm chain (coaxial joints with crisp 0.09m floating gaps!)
        Vector3 rShoulder = new Vector3(1.16f, 4.74f, 0.00f);
        p[10] = Pose(rShoulder + new Vector3(0.02f, 0.06f, 0.00f), new Vector3(2f, -4f, -6f), Vector3.one, false, 0.6f, 0.28f, WardenMeshId.PauldronCap);
        Vector3 rElbow;
        Vector3 rWrist;
        PlaceArmChain(
            p,
            11, 12, 13,
            WardenMeshId.UpperArmBlock, WardenMeshId.ForearmBlade, WardenMeshId.HandClaw,
            rShoulder + new Vector3(0.16f, -0.14f, 0.02f),
            new Vector3(6f, -4f, 10f), 0.60f,
            new Vector3(-18f, -4f, 6f), 0.70f,
            new Vector3(-16f, -4f, 4f), 0.32f,
            0.09f, 0.65f,
            out rElbow, out rWrist
        );
        Vector3 rCollarPos = Vector3.Lerp(rElbow, rWrist, 0.84f);
        p[14] = Pose(rCollarPos, new Vector3(-18f, -4f, 6f), Vector3.one, false, 0.85f, 0.50f, WardenMeshId.GlaiveHandBlade);

        // 15..19: Mathematically aligned Left Corrupted Cyan Crystal Arm chain (wrist + 4 curved claws dead-on axis!)
        Vector3 lShoulder = new Vector3(-1.18f, 4.80f, 0.04f);
        p[15] = Pose(lShoulder, new Vector3(4f, -10f, 12f), Vector3.one, false, -0.6f, 0.28f, WardenMeshId.LeftPauldronCap);
        Vector3 lElbow;
        Vector3 lWrist;
        PlaceArmChain(
            p,
            16, 17, 18,
            WardenMeshId.LeftUpperArmCrystal, WardenMeshId.LeftForearmBlade, WardenMeshId.LeftCrystalClaw,
            lShoulder + new Vector3(-0.18f, -0.16f, 0.02f),
            new Vector3(8f, -8f, -14f), 0.64f,
            new Vector3(-16f, -10f, -8f), 0.82f,
            new Vector3(-12f, -12f, -6f), 0.40f,
            0.10f, -0.65f,
            out lElbow, out lWrist
        );
        p[19] = Pose(lElbow, new Vector3(-4f, -10f, -10f), Vector3.one, false, -0.90f, 0.50f, WardenMeshId.AccentSplinter);

        // 20..27: Mathematically aligned Staggered Warrior Legs + tiny intertwined crystal node on OPPOSITE (right) shin (22)!
        Vector3 rKnee;
        Vector3 rAnkle;
        PlaceLegChain(
            p, 20, 21, 23,
            new Vector3(0.40f, 2.94f, 0.06f),
            new Vector3(-12f, 10f, 5f), 0.68f,
            new Vector3(8f, 12f, 2f), 0.74f,
            new Vector3(0f, 14f, 0f),
            0.07f, 0.40f,
            out rKnee, out rAnkle
        );
        Vector3 rShinMid = Vector3.Lerp(rKnee, rAnkle, 0.58f);
        p[22] = Pose(rShinMid + new Vector3(0.18f, 0.04f, 0.08f), new Vector3(-10f, 22f, -34f), new Vector3(0.56f, 0.58f, 0.56f), false, 0.6f, 0.66f, WardenMeshId.BackCrystalSpike);

        Vector3 lKnee;
        Vector3 lAnkle;
        PlaceLegChain(
            p, 24, 25, 27,
            new Vector3(-0.42f, 2.94f, -0.06f),
            new Vector3(12f, -12f, -5f), 0.68f,
            new Vector3(10f, -14f, -2f), 0.74f,
            new Vector3(0f, -18f, 0f),
            0.07f, -0.40f,
            out lKnee, out lAnkle
        );
        p[26] = Pose(lKnee + new Vector3(-0.18f, -0.04f, 0.08f), new Vector3(-14f, -16f, 24f), new Vector3(0.46f, 0.38f, 0.48f), false, -0.6f, 0.66f, WardenMeshId.BackCrystalSpike);
    }

    public static void PlaceArmChain(
        WardenPlatePose[] p,
        int upperIdx, int lowerIdx, int handIdx,
        WardenMeshId upperMesh, WardenMeshId lowerMesh, WardenMeshId handMesh,
        Vector3 startJoint,
        Vector3 upperEuler, float upperHalfLen,
        Vector3 lowerEuler, float lowerHalfLen,
        Vector3 handEuler, float handWristOffset,
        float gap, float arcSign,
        out Vector3 elbowJoint, out Vector3 wristJoint)
    {
        Quaternion qUpper = Quaternion.Euler(upperEuler);
        Vector3 upperCenter = startJoint + (qUpper * new Vector3(0f, -upperHalfLen, 0f));
        elbowJoint = startJoint + (qUpper * new Vector3(0f, -(upperHalfLen * 2f) - gap, 0f));

        Quaternion qLower = Quaternion.Euler(lowerEuler);
        Vector3 lowerCenter = elbowJoint + (qLower * new Vector3(0f, -lowerHalfLen, 0f));
        wristJoint = elbowJoint + (qLower * new Vector3(0f, -(lowerHalfLen * 2f) - (gap * 0.8f), 0f));

        Quaternion qHand = Quaternion.Euler(handEuler);
        Vector3 handCenter = wristJoint + (qHand * new Vector3(0f, -handWristOffset, 0f));

        p[upperIdx] = Pose(upperCenter, upperEuler, Vector3.one, false, arcSign, 0.34f, upperMesh);
        p[lowerIdx] = Pose(lowerCenter, lowerEuler, Vector3.one, false, arcSign * 1.1f, 0.40f, lowerMesh);
        p[handIdx] = Pose(handCenter, handEuler, Vector3.one, false, arcSign * 1.2f, 0.46f, handMesh);
    }

    public static void PlaceLegChain(
        WardenPlatePose[] p,
        int thighIdx, int shinIdx, int footIdx,
        Vector3 hipJoint,
        Vector3 thighEuler, float thighHalfLen,
        Vector3 shinEuler, float shinHalfLen,
        Vector3 footEuler,
        float gap, float arcSign,
        out Vector3 kneeJoint, out Vector3 ankleJoint)
    {
        Quaternion qThigh = Quaternion.Euler(thighEuler);
        Vector3 thighCenter = hipJoint + (qThigh * new Vector3(0f, -thighHalfLen, 0f));
        kneeJoint = hipJoint + (qThigh * new Vector3(0f, -(thighHalfLen * 2f) - gap, 0f));

        Quaternion qShin = Quaternion.Euler(shinEuler);
        Vector3 shinCenter = kneeJoint + (qShin * new Vector3(0f, -shinHalfLen, 0f));
        ankleJoint = kneeJoint + (qShin * new Vector3(0f, -(shinHalfLen * 2f) - (gap * 0.7f), 0f));

        Vector3 footPos = new Vector3(ankleJoint.x, Mathf.Max(0.02f, ankleJoint.y - 0.16f), ankleJoint.z);
        p[thighIdx] = Pose(thighCenter, thighEuler, Vector3.one, false, arcSign, 0.56f, WardenMeshId.ThighBlock);
        p[shinIdx] = Pose(shinCenter, shinEuler, Vector3.one, false, arcSign * 1.1f, 0.62f, WardenMeshId.ShinGreave);
        p[footIdx] = Pose(footPos, footEuler, Vector3.one, false, arcSign * 1.1f, 0.70f, WardenMeshId.FootPoint);
    }

    private static void PopulateSpearRush(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        PopulateSentinel(p, out corePos, out coreScale);

        Vector3 rElbow;
        Vector3 rWrist;
        PlaceArmChain(
            p, 11, 12, 13,
            WardenMeshId.UpperArmBlock, WardenMeshId.ForearmBlade, WardenMeshId.HandClaw,
            new Vector3(1.26f, 4.58f, 0.16f),
            new Vector3(22f, 6f, 8f), 0.60f,
            new Vector3(-86f, 0f, 4f), 0.70f,
            new Vector3(-88f, 0f, 0f), 0.32f,
            0.08f, 0.45f,
            out rElbow, out rWrist
        );
        p[14] = Pose(Vector3.Lerp(rElbow, rWrist, 0.80f), new Vector3(-86f, 0f, 4f), Vector3.one, false, 0.6f, 0.32f, WardenMeshId.GlaiveHandBlade);

        Vector3 handPos = p[13].LocalPosition;
        p[15] = Pose(handPos + new Vector3(0f, 0f, -0.10f), new Vector3(90f, 0f, 0f), new Vector3(1.12f, 1.44f, 1.12f), true, -1.25f, 0.08f, WardenMeshId.WeaponShaft);
        p[16] = Pose(handPos + new Vector3(0f, 0f, 2.58f), new Vector3(90f, 0f, 0f), new Vector3(1.32f, 1.38f, 1.32f), true, -1.40f, 0.18f, WardenMeshId.SpearHeadGuard);
        p[17] = Pose(handPos + new Vector3(0f, 0f, -2.86f), new Vector3(-90f, 0f, 0f), new Vector3(0.95f, 1.18f, 0.95f), true, -1.10f, 0.28f, WardenMeshId.BackCrystalSpike);
        p[18] = Pose(handPos + new Vector3(0f, 0.34f, 1.62f), new Vector3(72f, 0f, 0f), new Vector3(1.00f, 1.02f, 1.00f), true, 1.15f, 0.36f, WardenMeshId.AccentSplinter);
        p[19] = Pose(handPos + new Vector3(0f, 0f, 1.48f), new Vector3(90f, 0f, 0f), new Vector3(0.72f, 0.85f, 0.72f), true, -1.15f, 0.42f, WardenMeshId.GlaiveHandBlade);
    }

    private static void PopulateJavelinThrow(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        PopulateSentinel(p, out corePos, out coreScale);

        Vector3 rElbow;
        Vector3 rWrist;
        PlaceArmChain(
            p, 11, 12, 13,
            WardenMeshId.UpperArmBlock, WardenMeshId.ForearmBlade, WardenMeshId.HandClaw,
            new Vector3(1.26f, 4.92f, -0.06f),
            new Vector3(-14f, 8f, -158f), 0.60f,
            new Vector3(8f, 6f, -172f), 0.70f,
            new Vector3(18f, 0f, -176f), 0.32f,
            0.08f, 0.45f,
            out rElbow, out rWrist
        );
        p[14] = Pose(Vector3.Lerp(rElbow, rWrist, 0.80f), new Vector3(8f, 6f, -172f), Vector3.one, false, 0.6f, 0.32f, WardenMeshId.GlaiveHandBlade);

        Vector3 javOrigin = p[13].LocalPosition + new Vector3(0f, 0.56f, 0.24f);
        p[15] = Pose(javOrigin, new Vector3(92f, 0f, 0f), new Vector3(0.96f, 1.48f, 0.96f), true, -1.35f, 0.08f, WardenMeshId.WeaponShaft);
        p[16] = Pose(javOrigin + new Vector3(0f, -0.08f, 2.66f), new Vector3(92f, 0f, 0f), new Vector3(1.34f, 1.38f, 1.34f), true, -1.45f, 0.18f, WardenMeshId.JavelinTipWings);
        p[17] = Pose(javOrigin + new Vector3(0f, 0.08f, -2.76f), new Vector3(-88f, 0f, 0f), new Vector3(1.04f, 1.34f, 1.04f), true, -1.20f, 0.26f, WardenMeshId.JavelinTipWings);
        p[18] = Pose(javOrigin + new Vector3(0.36f, -0.02f, 1.26f), new Vector3(92f, 0f, -24f), new Vector3(1.00f, 1.18f, 1.00f), true, 1.25f, 0.34f, WardenMeshId.AccentSplinter);
        p[19] = Pose(javOrigin + new Vector3(-0.36f, -0.02f, 1.26f), new Vector3(92f, 0f, 24f), new Vector3(1.00f, 1.18f, 1.00f), true, -1.25f, 0.40f, WardenMeshId.AccentSplinter);
    }

    private static void PopulateCavalry(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        float lift = 0.78f;
        corePos = new Vector3(-0.22f, 4.30f + lift, 0.10f);
        coreScale = new Vector3(0.72f, 1.00f, 0.66f);

        p[0] = Pose(new Vector3(0.02f, 5.40f + lift, 0.22f), new Vector3(10f, 0f, -2f), Vector3.one, false, 0.15f, 0.06f, WardenMeshId.CrownHelm);
        p[1] = Pose(new Vector3(0.02f, 5.40f + lift, 0.22f), new Vector3(10f, 0f, -2f), Vector3.one, false, 0.15f, 0.07f, WardenMeshId.CrownSpire);
        p[2] = Pose(new Vector3(0.04f, 5.84f + lift, 0.16f), new Vector3(6f, 0f, -4f), Vector3.one, false, 0.20f, 0.09f, WardenMeshId.CrownCrest);

        p[3] = Pose(new Vector3(0.00f, 4.18f + lift, 0.06f), new Vector3(8f, 0f, 0f), Vector3.one, false, 0.25f, 0.14f, WardenMeshId.TorsoRightHalf);
        p[4] = Pose(new Vector3(0.70f, 5.02f + lift, -0.28f), new Vector3(-18f, 16f, -22f), new Vector3(0.84f, 0.96f, 0.84f), false, 0.45f, 0.18f, WardenMeshId.BackCrystalSpike);
        p[7] = Pose(new Vector3(0.00f, 3.04f + lift, -0.02f), Vector3.zero, Vector3.one, false, 0.10f, 0.18f, WardenMeshId.PelvisBlock);

        p[10] = Pose(new Vector3(1.16f, 4.76f + lift, 0.08f), new Vector3(8f, 10f, -8f), Vector3.one, false, 0.45f, 0.22f, WardenMeshId.PauldronCap);
        Vector3 rElbow;
        Vector3 rWrist;
        PlaceArmChain(
            p, 11, 12, 13,
            WardenMeshId.UpperArmBlock, WardenMeshId.ForearmBlade, WardenMeshId.HandClaw,
            new Vector3(1.26f, 4.62f + lift, 0.10f),
            new Vector3(14f, 8f, 18f), 0.60f,
            new Vector3(-76f, 6f, 10f), 0.70f,
            new Vector3(-84f, 0f, 0f), 0.32f,
            0.08f, 0.45f,
            out rElbow, out rWrist
        );

        Vector3 rK;
        Vector3 rA;
        PlaceLegChain(p, 20, 21, 23, new Vector3(0.56f, 3.74f, 0.08f), new Vector3(-18f, 10f, 22f), 0.68f, new Vector3(12f, 8f, 4f), 0.74f, new Vector3(18f, 8f, 0f), 0.07f, 0.35f, out rK, out rA);
        Vector3 lK;
        Vector3 lA;
        PlaceLegChain(p, 24, 25, 27, new Vector3(-0.56f, 3.74f, 0.08f), new Vector3(-18f, -10f, -22f), 0.68f, new Vector3(12f, -8f, -4f), 0.74f, new Vector3(18f, -8f, 0f), 0.07f, -0.35f, out lK, out lA);

        // Colossal Guandao Crescent Glaive held directly in the aligned right hand!
        Vector3 grip = p[13].LocalPosition;
        p[5] = Pose(grip + new Vector3(0f, 0.14f, -0.06f), new Vector3(78f, 0f, 0f), new Vector3(1.16f, 1.48f, 1.16f), true, 1.35f, 0.14f, WardenMeshId.WeaponShaft);
        p[18] = Pose(grip + new Vector3(0f, 0.72f, 2.74f), new Vector3(78f, 0f, 0f), new Vector3(1.38f, 1.42f, 1.38f), true, 1.45f, 0.24f, WardenMeshId.GlaiveCurvedBlade);

        // Translucent Cyan Crystal Warhorse (pure cyan head + neck + body, dark stone flowing tail!)
        Vector3 hs = new Vector3(1.20f, 1.20f, 1.20f);
        p[6] = Pose(new Vector3(0.00f, 2.98f, 1.58f), Vector3.zero, hs, true, -1.30f, 0.08f, WardenMeshId.HorseChest);
        p[15] = Pose(new Vector3(0.00f, 2.94f, 0.00f), Vector3.zero, hs, true, -1.20f, 0.14f, WardenMeshId.HorseBarrel);
        p[16] = Pose(new Vector3(0.00f, 3.08f, -1.56f), Vector3.zero, hs, true, -1.25f, 0.20f, WardenMeshId.HorseCroup);
        p[17] = Pose(new Vector3(0.00f, 4.06f, 2.40f), Vector3.zero, hs, true, -1.40f, 0.24f, WardenMeshId.HorseNeckMane);
        p[8] = Pose(new Vector3(0.00f, 5.02f, 3.38f), new Vector3(14f, 0f, 0f), hs, true, -1.45f, 0.30f, WardenMeshId.HorseHead);
        p[9] = Pose(new Vector3(0.00f, 2.90f, -2.88f), Vector3.zero, hs, true, -1.30f, 0.36f, WardenMeshId.HorseTail);
        p[22] = Pose(new Vector3(0.48f, 1.74f, 2.10f), Vector3.zero, hs, true, 1.25f, 0.42f, WardenMeshId.HorseForelegTucked);
        p[26] = Pose(new Vector3(-0.48f, 1.74f, 2.24f), Vector3.zero, hs, true, -1.25f, 0.46f, WardenMeshId.HorseForelegReached);
        p[14] = Pose(new Vector3(0.52f, 1.68f, -2.24f), Vector3.zero, hs, true, 1.20f, 0.50f, WardenMeshId.HorseHindlegDrive);
        p[19] = Pose(new Vector3(-0.52f, 1.84f, -1.92f), new Vector3(-12f, 0f, 0f), hs, true, -1.20f, 0.54f, WardenMeshId.HorseHindlegDrive);
    }

    public static WardenPlatePose Pose(Vector3 pos, Vector3 euler, Vector3 scale, bool detached, float arcBias, float peelOrder, WardenMeshId meshId)
    {
        return new WardenPlatePose(pos, euler, scale, detached, arcBias, peelOrder, meshId);
    }
}
