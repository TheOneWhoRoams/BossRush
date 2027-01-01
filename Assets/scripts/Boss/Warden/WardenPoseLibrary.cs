using UnityEngine;

public static class WardenPoseLibrary
{
    public const int PlateCount = 34;

    public static WardenPlateDefinition[] CreatePlateDefinitions()
    {
        WardenPlateDefinition[] defs = new WardenPlateDefinition[PlateCount];

        // 0..2: Crown / Head spire
        defs[0] = new WardenPlateDefinition("Crown_MainSpire", WardenPlateGroup.Crown, WardenMeshShape.SpireNeedle, false, 0.14f);
        defs[1] = new WardenPlateDefinition("Crown_RightCrest", WardenPlateGroup.Crown, WardenMeshShape.FacetWedge, true, 0.12f);
        defs[2] = new WardenPlateDefinition("Crown_LeftJawSpur", WardenPlateGroup.Crown, WardenMeshShape.BladeShard, false, 0.10f);

        // 3..6: Torso Right Diagonal Half (stays on rider in Cavalry)
        defs[3] = new WardenPlateDefinition("TorsoR_UpperChest", WardenPlateGroup.TorsoRightHalf, WardenMeshShape.FacetWedge, false, 0.18f);
        defs[4] = new WardenPlateDefinition("TorsoR_CollarSpur", WardenPlateGroup.TorsoRightHalf, WardenMeshShape.BladeShard, true, 0.14f);
        defs[5] = new WardenPlateDefinition("TorsoR_RibBlade", WardenPlateGroup.TorsoRightHalf, WardenMeshShape.KitePlate, false, 0.16f);
        defs[6] = new WardenPlateDefinition("TorsoR_WaistWedge", WardenPlateGroup.TorsoRightHalf, WardenMeshShape.FacetWedge, true, 0.14f);

        // 7..10: Torso Left Diagonal Half (detaches to form Horse in Cavalry)
        defs[7] = new WardenPlateDefinition("TorsoL_UpperChest", WardenPlateGroup.TorsoLeftHalf, WardenMeshShape.FacetWedge, false, 0.20f);
        defs[8] = new WardenPlateDefinition("TorsoL_CollarSpur", WardenPlateGroup.TorsoLeftHalf, WardenMeshShape.BladeShard, true, 0.16f);
        defs[9] = new WardenPlateDefinition("TorsoL_RibBlade", WardenPlateGroup.TorsoLeftHalf, WardenMeshShape.KitePlate, false, 0.18f);
        defs[10] = new WardenPlateDefinition("TorsoL_BackSpine", WardenPlateGroup.TorsoLeftHalf, WardenMeshShape.KitePlate, true, 0.18f);

        // 11..15: Right Shoulder & Weapon Arm (stays on Spear, Javelin, Cavalry)
        defs[11] = new WardenPlateDefinition("ArmR_Pauldron", WardenPlateGroup.RightArm, WardenMeshShape.FacetWedge, false, 0.18f);
        defs[12] = new WardenPlateDefinition("ArmR_UpperArm", WardenPlateGroup.RightArm, WardenMeshShape.BladeShard, true, 0.14f);
        defs[13] = new WardenPlateDefinition("ArmR_ForearmBlade", WardenPlateGroup.RightArm, WardenMeshShape.BladeShard, false, 0.16f);
        defs[14] = new WardenPlateDefinition("ArmR_OuterSplinter", WardenPlateGroup.RightArm, WardenMeshShape.SpireNeedle, true, 0.12f);
        defs[15] = new WardenPlateDefinition("ArmR_WristTip", WardenPlateGroup.RightArm, WardenMeshShape.SpireNeedle, false, 0.12f);

        // 16..20: Left Shoulder & Off-Hand Arm (cannibalized into Spear, Javelin, Horse/Glaive)
        defs[16] = new WardenPlateDefinition("ArmL_Pauldron", WardenPlateGroup.LeftArm, WardenMeshShape.FacetWedge, false, 0.20f);
        defs[17] = new WardenPlateDefinition("ArmL_UpperArm", WardenPlateGroup.LeftArm, WardenMeshShape.BladeShard, true, 0.16f);
        defs[18] = new WardenPlateDefinition("ArmL_ForearmBlade", WardenPlateGroup.LeftArm, WardenMeshShape.BladeShard, false, 0.18f);
        defs[19] = new WardenPlateDefinition("ArmL_OuterSplinter", WardenPlateGroup.LeftArm, WardenMeshShape.SpireNeedle, true, 0.14f);
        defs[20] = new WardenPlateDefinition("ArmL_WristTip", WardenPlateGroup.LeftArm, WardenMeshShape.SpireNeedle, false, 0.14f);

        // 21..24: Right Leg
        defs[21] = new WardenPlateDefinition("LegR_Thigh", WardenPlateGroup.RightLeg, WardenMeshShape.BladeShard, false, 0.14f);
        defs[22] = new WardenPlateDefinition("LegR_ShinNeedle", WardenPlateGroup.RightLeg, WardenMeshShape.SpireNeedle, false, 0.14f);
        defs[23] = new WardenPlateDefinition("LegR_ShinSpur", WardenPlateGroup.RightLeg, WardenMeshShape.BladeShard, true, 0.14f);
        defs[24] = new WardenPlateDefinition("LegR_FootPoint", WardenPlateGroup.RightLeg, WardenMeshShape.SpireNeedle, true, 0.10f);

        // 25..28: Left Leg
        defs[25] = new WardenPlateDefinition("LegL_Thigh", WardenPlateGroup.LeftLeg, WardenMeshShape.BladeShard, false, 0.14f);
        defs[26] = new WardenPlateDefinition("LegL_ShinNeedle", WardenPlateGroup.LeftLeg, WardenMeshShape.SpireNeedle, false, 0.14f);
        defs[27] = new WardenPlateDefinition("LegL_ShinSpur", WardenPlateGroup.LeftLeg, WardenMeshShape.BladeShard, true, 0.14f);
        defs[28] = new WardenPlateDefinition("LegL_FootPoint", WardenPlateGroup.LeftLeg, WardenMeshShape.SpireNeedle, true, 0.10f);

        // 29..33: Floating Prism Motes / Halo Shards
        defs[29] = new WardenPlateDefinition("Mote_RightHigh", WardenPlateGroup.Mote, WardenMeshShape.SpireNeedle, false, 0.11f);
        defs[30] = new WardenPlateDefinition("Mote_LeftLow", WardenPlateGroup.Mote, WardenMeshShape.SpireNeedle, true, 0.11f);
        defs[31] = new WardenPlateDefinition("Mote_AnkleLeft", WardenPlateGroup.Mote, WardenMeshShape.BladeShard, false, 0.12f);
        defs[32] = new WardenPlateDefinition("Mote_BackRight", WardenPlateGroup.Mote, WardenMeshShape.BladeShard, true, 0.12f);
        defs[33] = new WardenPlateDefinition("Mote_BackLeft", WardenPlateGroup.Mote, WardenMeshShape.KitePlate, false, 0.12f);

        return defs;
    }

    public static void PopulateFormPoses(WardenFormId formId, WardenPlatePose[] outputPoses, out Vector3 coreLocalPosition, out Vector3 coreLocalScale)
    {
        if (formId == WardenFormId.SpearRush)
        {
            PopulateSpearRush(outputPoses, out coreLocalPosition, out coreLocalScale);
            return;
        }

        if (formId == WardenFormId.JavelinThrow)
        {
            PopulateJavelinThrow(outputPoses, out coreLocalPosition, out coreLocalScale);
            return;
        }

        if (formId == WardenFormId.Cavalry)
        {
            WardenCavalryAndOrbPoses.PopulateCavalry(outputPoses, out coreLocalPosition, out coreLocalScale);
            return;
        }

        if (formId == WardenFormId.ShardAssault)
        {
            WardenCavalryAndOrbPoses.PopulateShardAssault(outputPoses, out coreLocalPosition, out coreLocalScale);
            return;
        }

        if (formId == WardenFormId.Ascension)
        {
            PopulateAscension(outputPoses, out coreLocalPosition, out coreLocalScale);
            return;
        }

        if (formId == WardenFormId.FinalMeasure)
        {
            PopulateFinalMeasure(outputPoses, out coreLocalPosition, out coreLocalScale);
            return;
        }

        PopulateSentinel(outputPoses, out coreLocalPosition, out coreLocalScale);
    }

    public static void PopulateSentinel(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        corePos = new Vector3(0.00f, 2.74f, 0.00f);
        coreScale = new Vector3(0.62f, 0.88f, 0.56f);

        // Crown (tall asymmetrical spire + right stepped block + left neck jaggedness)
        p[0] = Pose(new Vector3(-0.04f, 4.18f, 0.04f), new Vector3(4f, 8f, 5f), new Vector3(0.62f, 0.96f, 0.62f), false, 0.2f, 0.05f);
        p[1] = Pose(new Vector3(0.22f, 3.88f, 0.00f), new Vector3(6f, 18f, -16f), new Vector3(0.60f, 0.72f, 0.58f), false, 0.3f, 0.12f);
        p[2] = Pose(new Vector3(-0.24f, 3.66f, 0.06f), new Vector3(-4f, -15f, 24f), new Vector3(0.50f, 0.58f, 0.50f), false, -0.3f, 0.15f);

        // Torso Right Diagonal Half
        p[3] = Pose(new Vector3(0.26f, 3.16f, 0.12f), new Vector3(8f, 14f, -18f), new Vector3(0.92f, 0.98f, 0.78f), false, 0.4f, 0.20f);
        p[4] = Pose(new Vector3(0.46f, 3.44f, 0.02f), new Vector3(4f, 20f, -44f), new Vector3(0.64f, 0.74f, 0.56f), false, 0.5f, 0.22f);
        p[5] = Pose(new Vector3(0.18f, 2.58f, 0.14f), new Vector3(6f, 12f, -24f), new Vector3(0.78f, 0.92f, 0.68f), false, 0.35f, 0.26f);
        p[6] = Pose(new Vector3(0.10f, 2.12f, 0.04f), new Vector3(2f, 8f, -12f), new Vector3(0.62f, 0.66f, 0.60f), false, 0.25f, 0.30f);

        // Torso Left Diagonal Half
        p[7] = Pose(new Vector3(-0.28f, 3.14f, 0.12f), new Vector3(8f, -16f, 20f), new Vector3(0.94f, 0.96f, 0.78f), false, -0.4f, 0.20f);
        p[8] = Pose(new Vector3(-0.46f, 3.42f, 0.02f), new Vector3(4f, -20f, 46f), new Vector3(0.62f, 0.74f, 0.56f), false, -0.5f, 0.22f);
        p[9] = Pose(new Vector3(-0.20f, 2.54f, 0.12f), new Vector3(6f, -14f, 26f), new Vector3(0.76f, 0.88f, 0.68f), false, -0.35f, 0.28f);
        p[10] = Pose(new Vector3(0.00f, 2.94f, -0.24f), new Vector3(-12f, 180f, 0f), new Vector3(0.96f, 1.18f, 0.76f), false, 0.0f, 0.24f);

        // Right Shoulder & Elongated Blade Arm (sharp M-peak flowing seamlessly into long blade forearm)
        p[11] = Pose(new Vector3(0.76f, 3.34f, 0.04f), new Vector3(4f, 12f, -34f), new Vector3(0.84f, 1.12f, 0.68f), false, 0.8f, 0.34f);
        p[12] = Pose(new Vector3(1.06f, 2.86f, 0.06f), new Vector3(8f, 10f, -20f), new Vector3(0.68f, 1.08f, 0.60f), false, 0.7f, 0.40f);
        p[13] = Pose(new Vector3(1.26f, 1.98f, 0.12f), new Vector3(10f, 14f, -13f), new Vector3(0.82f, 1.48f, 0.62f), false, 0.85f, 0.46f);
        p[14] = Pose(new Vector3(1.50f, 2.04f, 0.08f), new Vector3(8f, 18f, -16f), new Vector3(0.42f, 1.02f, 0.42f), false, 0.95f, 0.52f);
        p[15] = Pose(new Vector3(1.48f, 1.16f, 0.18f), new Vector3(14f, 10f, -28f), new Vector3(0.54f, 0.88f, 0.48f), false, 0.9f, 0.58f);

        // Left Shoulder & Elongated Blade Arm
        p[16] = Pose(new Vector3(-0.78f, 3.32f, 0.04f), new Vector3(4f, -12f, 36f), new Vector3(0.86f, 1.14f, 0.68f), false, -0.8f, 0.34f);
        p[17] = Pose(new Vector3(-1.08f, 2.82f, 0.04f), new Vector3(8f, -12f, 22f), new Vector3(0.70f, 1.08f, 0.60f), false, -0.7f, 0.40f);
        p[18] = Pose(new Vector3(-1.30f, 1.94f, 0.10f), new Vector3(10f, -14f, 16f), new Vector3(0.84f, 1.48f, 0.62f), false, -0.85f, 0.46f);
        p[19] = Pose(new Vector3(-1.08f, 1.76f, 0.18f), new Vector3(8f, -20f, 12f), new Vector3(0.42f, 0.92f, 0.42f), false, -0.95f, 0.52f);
        p[20] = Pose(new Vector3(-1.54f, 1.18f, 0.14f), new Vector3(12f, -12f, 32f), new Vector3(0.54f, 0.86f, 0.48f), false, -0.9f, 0.58f);

        // Right Leg (continuous pointed needle + sharp outward shin spur)
        p[21] = Pose(new Vector3(0.24f, 1.66f, 0.02f), new Vector3(4f, 8f, -12f), new Vector3(0.66f, 1.18f, 0.62f), false, 0.4f, 0.64f);
        p[22] = Pose(new Vector3(0.40f, 0.88f, 0.00f), new Vector3(-4f, 10f, -10f), new Vector3(0.54f, 1.18f, 0.54f), false, 0.45f, 0.70f);
        p[23] = Pose(new Vector3(0.58f, 1.10f, 0.06f), new Vector3(6f, 18f, -34f), new Vector3(0.46f, 0.68f, 0.44f), false, 0.65f, 0.74f);
        p[24] = Pose(new Vector3(0.50f, 0.28f, 0.04f), new Vector3(-6f, 6f, -8f), new Vector3(0.38f, 0.66f, 0.38f), false, 0.5f, 0.78f);

        // Left Leg (continuous pointed needle + outer spur)
        p[25] = Pose(new Vector3(-0.22f, 1.64f, 0.02f), new Vector3(4f, -8f, 10f), new Vector3(0.66f, 1.18f, 0.62f), false, -0.4f, 0.64f);
        p[26] = Pose(new Vector3(-0.34f, 0.86f, 0.00f), new Vector3(-4f, -10f, 8f), new Vector3(0.54f, 1.18f, 0.54f), false, -0.45f, 0.70f);
        p[27] = Pose(new Vector3(-0.50f, 1.12f, 0.04f), new Vector3(6f, -18f, 32f), new Vector3(0.44f, 0.64f, 0.44f), false, -0.65f, 0.74f);
        p[28] = Pose(new Vector3(-0.40f, 0.26f, 0.04f), new Vector3(-6f, -6f, 6f), new Vector3(0.38f, 0.66f, 0.38f), false, -0.5f, 0.78f);

        // Floating Prism Motes
        p[29] = Pose(new Vector3(2.08f, 2.86f, 0.08f), new Vector3(14f, 26f, -22f), new Vector3(0.28f, 0.44f, 0.28f), false, 1.0f, 0.84f);
        p[30] = Pose(new Vector3(-1.30f, 1.32f, 0.28f), new Vector3(-10f, -20f, 24f), new Vector3(0.26f, 0.40f, 0.26f), false, -1.0f, 0.86f);
        p[31] = Pose(new Vector3(-0.84f, 0.54f, 0.14f), new Vector3(8f, -30f, 16f), new Vector3(0.26f, 0.42f, 0.26f), false, -0.8f, 0.88f);
        p[32] = Pose(new Vector3(1.06f, 2.24f, -0.64f), new Vector3(-16f, 38f, -18f), new Vector3(0.32f, 0.52f, 0.30f), false, 0.9f, 0.90f);
        p[33] = Pose(new Vector3(-1.02f, 2.30f, -0.60f), new Vector3(-14f, -34f, 20f), new Vector3(0.34f, 0.50f, 0.32f), false, -0.9f, 0.92f);
    }

    private static void PopulateSpearRush(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        PopulateSentinel(p, out corePos, out coreScale);

        // Forward lunging combat stance on body & right arm
        corePos = new Vector3(0.06f, 2.66f, 0.18f);
        p[0].LocalPosition = new Vector3(0.00f, 4.04f, 0.28f);
        p[0].LocalEuler = new Vector3(16f, 12f, 4f);
        p[1].LocalPosition = new Vector3(0.24f, 3.74f, 0.22f);
        p[2].LocalPosition = new Vector3(-0.20f, 3.54f, 0.24f);

        // Right arm coiled forward-right holding the spear shaft
        p[11] = Pose(new Vector3(0.96f, 3.24f, 0.10f), new Vector3(16f, 24f, -62f), new Vector3(1.12f, 1.02f, 0.72f), false, 0.5f, 0.18f);
        p[12] = Pose(new Vector3(1.16f, 2.68f, 0.24f), new Vector3(32f, 16f, -26f), new Vector3(0.72f, 0.96f, 0.62f), false, 0.5f, 0.22f);
        p[13] = Pose(new Vector3(1.18f, 2.18f, 0.74f), new Vector3(72f, 6f, -8f), new Vector3(0.80f, 1.28f, 0.60f), false, 0.5f, 0.26f);
        p[14] = Pose(new Vector3(1.40f, 2.26f, 0.64f), new Vector3(70f, 12f, -12f), new Vector3(0.44f, 0.90f, 0.42f), false, 0.6f, 0.30f);
        p[15] = Pose(new Vector3(1.14f, 2.10f, 1.26f), new Vector3(84f, 4f, -4f), new Vector3(0.54f, 0.74f, 0.48f), false, 0.5f, 0.32f);

        // Wide bracing leg stance
        p[21].LocalPosition = new Vector3(0.32f, 1.54f, 0.22f);
        p[22].LocalPosition = new Vector3(0.48f, 0.78f, 0.34f);
        p[24].LocalPosition = new Vector3(0.56f, 0.24f, 0.42f);
        p[25].LocalPosition = new Vector3(-0.34f, 1.52f, -0.22f);
        p[26].LocalPosition = new Vector3(-0.52f, 0.76f, -0.44f);
        p[28].LocalPosition = new Vector3(-0.62f, 0.22f, -0.56f);

        // CANNIBALIZED: Entire Left Arm + Left Shoulder (16..20) + 2 Motes (29,30) whip across into a 4.5m Crystal Spear!
        p[16] = Pose(new Vector3(1.12f, 2.14f, 2.18f), new Vector3(88f, 0f, 0f), new Vector3(0.66f, 0.88f, 0.54f), true, -1.15f, 0.08f);
        p[17] = Pose(new Vector3(1.12f, 2.12f, 0.74f), new Vector3(88f, 0f, 0f), new Vector3(0.42f, 1.66f, 0.42f), true, -1.05f, 0.16f);
        p[18] = Pose(new Vector3(1.12f, 2.15f, 1.72f), new Vector3(88f, 0f, 0f), new Vector3(0.44f, 1.54f, 0.44f), true, -1.25f, 0.24f);
        p[19] = Pose(new Vector3(1.12f, 2.18f, 3.04f), new Vector3(88f, 0f, 0f), new Vector3(0.68f, 1.78f, 0.58f), true, -1.35f, 0.34f);
        p[20] = Pose(new Vector3(1.12f, 2.09f, -0.42f), new Vector3(-92f, 0f, 0f), new Vector3(0.40f, 1.32f, 0.40f), true, -0.95f, 0.42f);
        p[29] = Pose(new Vector3(1.12f, 2.40f, 2.44f), new Vector3(64f, 0f, 0f), new Vector3(0.42f, 0.82f, 0.36f), true, 1.05f, 0.48f);
        p[30] = Pose(new Vector3(1.12f, 1.90f, 2.44f), new Vector3(114f, 0f, 0f), new Vector3(0.42f, 0.82f, 0.36f), true, -1.10f, 0.52f);
    }

    private static void PopulateJavelinThrow(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        PopulateSentinel(p, out corePos, out coreScale);

        corePos = new Vector3(-0.04f, 2.78f, -0.06f);

        // Right arm raised high like a human javelin thrower, hand open underneath floating weapon
        p[11] = Pose(new Vector3(0.90f, 3.54f, -0.06f), new Vector3(-16f, 24f, -34f), new Vector3(1.10f, 1.04f, 0.72f), false, 0.5f, 0.14f);
        p[12] = Pose(new Vector3(1.18f, 3.94f, -0.18f), new Vector3(-22f, 14f, -150f), new Vector3(0.70f, 0.96f, 0.60f), false, 0.5f, 0.18f);
        p[13] = Pose(new Vector3(1.24f, 4.58f, -0.22f), new Vector3(-8f, 12f, -172f), new Vector3(0.76f, 1.18f, 0.56f), false, 0.5f, 0.22f);
        p[14] = Pose(new Vector3(1.44f, 4.46f, -0.26f), new Vector3(-12f, 18f, -166f), new Vector3(0.42f, 0.84f, 0.40f), false, 0.6f, 0.26f);
        p[15] = Pose(new Vector3(1.18f, 5.02f, -0.10f), new Vector3(24f, 8f, -174f), new Vector3(0.48f, 0.64f, 0.44f), false, 0.5f, 0.30f);

        // Left upper shoulder stays partially stripped/angled forward as counterweight while forearm + back plates leave
        p[16] = Pose(new Vector3(-0.78f, 3.28f, 0.14f), new Vector3(14f, -26f, 42f), new Vector3(0.86f, 0.88f, 0.62f), false, -0.4f, 0.20f);
        p[17] = Pose(new Vector3(-0.98f, 2.74f, 0.48f), new Vector3(48f, -20f, 22f), new Vector3(0.66f, 0.86f, 0.56f), false, -0.4f, 0.24f);

        // CANNIBALIZED: Left forearm (18..20) + Back Spine (10) + Motes (29,32,33) form razor floating Javelin hovering above raised right hand!
        p[18] = Pose(new Vector3(1.18f, 5.44f, 0.64f), new Vector3(92f, 0f, 0f), new Vector3(0.44f, 1.88f, 0.44f), true, -1.35f, 0.10f);
        p[19] = Pose(new Vector3(1.18f, 5.42f, 2.10f), new Vector3(92f, 0f, 0f), new Vector3(0.62f, 1.92f, 0.54f), true, -1.45f, 0.18f);
        p[20] = Pose(new Vector3(1.18f, 5.46f, -0.82f), new Vector3(-88f, 0f, 0f), new Vector3(0.38f, 1.62f, 0.38f), true, -1.20f, 0.26f);
        p[10] = Pose(new Vector3(1.18f, 5.46f, -1.68f), new Vector3(-88f, 0f, 0f), new Vector3(0.56f, 0.86f, 0.46f), true, 1.10f, 0.34f);
        p[29] = Pose(new Vector3(1.52f, 5.44f, 1.24f), new Vector3(92f, 0f, -26f), new Vector3(0.36f, 0.94f, 0.32f), true, 1.20f, 0.42f);
        p[32] = Pose(new Vector3(0.84f, 5.44f, 1.24f), new Vector3(92f, 0f, 26f), new Vector3(0.36f, 0.94f, 0.32f), true, -1.20f, 0.46f);
        p[33] = Pose(new Vector3(1.18f, 5.72f, 1.24f), new Vector3(72f, 0f, 0f), new Vector3(0.34f, 0.84f, 0.34f), true, 0.95f, 0.50f);
    }

    private static void PopulateAscension(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Serene hovering kneeling prayer construct elevated gently off ground
        float lift = 0.72f;
        corePos = new Vector3(0.00f, 2.18f + lift, 0.04f);
        coreScale = new Vector3(0.70f, 1.02f, 0.64f);

        // Crown upright and serene
        p[0] = Pose(new Vector3(0.00f, 3.66f + lift, 0.02f), new Vector3(6f, 0f, 0f), new Vector3(0.60f, 0.96f, 0.60f), false, 0.1f, 0.08f);
        p[1] = Pose(new Vector3(0.22f, 3.38f + lift, 0.00f), new Vector3(4f, 12f, -14f), new Vector3(0.56f, 0.68f, 0.54f), false, 0.2f, 0.12f);
        p[2] = Pose(new Vector3(-0.22f, 3.38f + lift, 0.00f), new Vector3(4f, -12f, 14f), new Vector3(0.56f, 0.68f, 0.54f), false, -0.2f, 0.12f);

        // Upright composed torso
        p[3] = Pose(new Vector3(0.24f, 2.66f + lift, 0.12f), new Vector3(4f, 10f, -12f), new Vector3(0.84f, 0.90f, 0.72f), false, 0.2f, 0.18f);
        p[4] = Pose(new Vector3(0.38f, 2.94f + lift, 0.02f), new Vector3(2f, 16f, -34f), new Vector3(0.58f, 0.68f, 0.52f), false, 0.3f, 0.20f);
        p[5] = Pose(new Vector3(0.16f, 2.10f + lift, 0.14f), new Vector3(4f, 8f, -16f), new Vector3(0.72f, 0.84f, 0.64f), false, 0.2f, 0.22f);
        p[6] = Pose(new Vector3(0.08f, 1.66f + lift, 0.04f), new Vector3(0f, 6f, -8f), new Vector3(0.58f, 0.62f, 0.56f), false, 0.15f, 0.24f);

        p[7] = Pose(new Vector3(-0.24f, 2.66f + lift, 0.12f), new Vector3(4f, -10f, 12f), new Vector3(0.84f, 0.90f, 0.72f), false, -0.2f, 0.18f);
        p[8] = Pose(new Vector3(-0.38f, 2.94f + lift, 0.02f), new Vector3(2f, -16f, 34f), new Vector3(0.58f, 0.68f, 0.52f), false, -0.3f, 0.20f);
        p[9] = Pose(new Vector3(-0.16f, 2.10f + lift, 0.14f), new Vector3(4f, -8f, 16f), new Vector3(0.72f, 0.84f, 0.64f), false, -0.2f, 0.22f);
        p[10] = Pose(new Vector3(0.00f, 2.48f + lift, -0.24f), new Vector3(-8f, 180f, 0f), new Vector3(0.90f, 1.12f, 0.72f), false, 0.0f, 0.24f);

        // Arms folded gracefully into prayer hands directly in front of chest
        p[12] = Pose(new Vector3(0.54f, 2.38f + lift, 0.28f), new Vector3(36f, -24f, 22f), new Vector3(0.64f, 0.86f, 0.54f), false, 0.4f, 0.30f);
        p[13] = Pose(new Vector3(0.24f, 2.36f + lift, 0.64f), new Vector3(12f, -44f, 38f), new Vector3(0.64f, 0.98f, 0.50f), false, 0.35f, 0.34f);
        p[15] = Pose(new Vector3(0.06f, 2.74f + lift, 0.72f), new Vector3(-10f, -18f, 8f), new Vector3(0.44f, 0.72f, 0.40f), false, 0.25f, 0.38f);

        p[17] = Pose(new Vector3(-0.54f, 2.38f + lift, 0.28f), new Vector3(36f, 24f, -22f), new Vector3(0.64f, 0.86f, 0.54f), false, -0.4f, 0.30f);
        p[18] = Pose(new Vector3(-0.24f, 2.36f + lift, 0.64f), new Vector3(12f, 44f, -38f), new Vector3(0.64f, 0.98f, 0.50f), false, -0.35f, 0.34f);
        p[20] = Pose(new Vector3(-0.06f, 2.74f + lift, 0.72f), new Vector3(-10f, 18f, -8f), new Vector3(0.44f, 0.72f, 0.40f), false, -0.25f, 0.38f);

        // Kneeling legs tucked symmetrically underneath
        p[21] = Pose(new Vector3(0.32f, 1.24f + lift, 0.14f), new Vector3(26f, 14f, -16f), new Vector3(0.66f, 0.94f, 0.58f), false, 0.3f, 0.44f);
        p[22] = Pose(new Vector3(0.38f, 0.84f + lift, -0.28f), new Vector3(-76f, 12f, -6f), new Vector3(0.54f, 0.96f, 0.50f), false, 0.35f, 0.48f);
        p[24] = Pose(new Vector3(0.36f, 0.74f + lift, -0.82f), new Vector3(-86f, 8f, 0f), new Vector3(0.38f, 0.58f, 0.38f), false, 0.3f, 0.52f);

        p[25] = Pose(new Vector3(-0.32f, 1.24f + lift, 0.14f), new Vector3(26f, -14f, 16f), new Vector3(0.66f, 0.94f, 0.58f), false, -0.3f, 0.44f);
        p[26] = Pose(new Vector3(-0.38f, 0.84f + lift, -0.28f), new Vector3(-76f, -12f, 6f), new Vector3(0.54f, 0.96f, 0.50f), false, -0.35f, 0.48f);
        p[28] = Pose(new Vector3(-0.36f, 0.74f + lift, -0.82f), new Vector3(-86f, -8f, 0f), new Vector3(0.38f, 0.58f, 0.38f), false, -0.3f, 0.52f);

        // CANNIBALIZED: Both Pauldrons (11,16) + Arm Splinters (14,19) + Shin Spurs (23,27) + Motes (29..33) -> Floating Sacred Halo Ring behind/above head!
        int[] haloIndices = new int[] { 11, 16, 14, 19, 23, 27, 29, 30, 31, 32, 33 };
        Vector3 haloCenter = new Vector3(0.00f, 3.62f + lift, -0.44f);
        float haloRadius = 1.62f;

        for (int i = 0; i < haloIndices.Length; i++)
        {
            float angleDeg = (360f / haloIndices.Length) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = haloCenter + new Vector3(Mathf.Sin(angleRad) * haloRadius, Mathf.Cos(angleRad) * haloRadius, 0.00f);
            Vector3 euler = new Vector3(0f, 0f, -angleDeg);
            Vector3 scale = new Vector3(0.46f, 0.94f, 0.42f);
            float bias = 1.15f;
            if ((i % 2) == 1)
            {
                bias = -1.15f;
            }

            p[haloIndices[i]] = Pose(pos, euler, scale, true, bias, 0.14f + (i * 0.055f));
        }
    }

    private static void PopulateFinalMeasure(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Hunched humanoid breakdown curl trembling low around exposed core
        corePos = new Vector3(0.00f, 1.56f, 0.06f);
        coreScale = new Vector3(0.84f, 1.12f, 0.78f);

        // Bowed head hunched forward/down
        p[0] = Pose(new Vector3(-0.04f, 2.34f, 0.62f), new Vector3(58f, 8f, 8f), new Vector3(0.60f, 0.92f, 0.58f), false, 0.2f, 0.08f);
        p[1] = Pose(new Vector3(0.20f, 2.20f, 0.46f), new Vector3(52f, 18f, -18f), new Vector3(0.56f, 0.68f, 0.52f), false, 0.3f, 0.12f);
        p[2] = Pose(new Vector3(-0.22f, 2.16f, 0.46f), new Vector3(52f, -16f, 20f), new Vector3(0.52f, 0.62f, 0.48f), false, -0.3f, 0.12f);

        // Hunched torso curled over knees
        p[3] = Pose(new Vector3(0.28f, 1.98f, 0.28f), new Vector3(44f, 16f, -20f), new Vector3(0.86f, 0.92f, 0.72f), false, 0.3f, 0.18f);
        p[4] = Pose(new Vector3(0.46f, 2.18f, 0.14f), new Vector3(38f, 22f, -40f), new Vector3(0.60f, 0.70f, 0.52f), false, 0.35f, 0.20f);
        p[5] = Pose(new Vector3(0.20f, 1.48f, 0.14f), new Vector3(32f, 12f, -18f), new Vector3(0.74f, 0.84f, 0.64f), false, 0.25f, 0.22f);
        p[6] = Pose(new Vector3(0.12f, 1.12f, -0.06f), new Vector3(14f, 8f, -10f), new Vector3(0.58f, 0.60f, 0.54f), false, 0.2f, 0.26f);

        p[7] = Pose(new Vector3(-0.28f, 1.96f, 0.28f), new Vector3(44f, -16f, 20f), new Vector3(0.86f, 0.92f, 0.72f), false, -0.3f, 0.18f);
        p[8] = Pose(new Vector3(-0.46f, 2.16f, 0.14f), new Vector3(38f, -22f, 40f), new Vector3(0.60f, 0.70f, 0.52f), false, -0.35f, 0.20f);
        p[9] = Pose(new Vector3(-0.20f, 1.46f, 0.14f), new Vector3(32f, -12f, 18f), new Vector3(0.74f, 0.84f, 0.64f), false, -0.25f, 0.22f);
        p[10] = Pose(new Vector3(0.00f, 2.12f, -0.34f), new Vector3(-48f, 180f, 0f), new Vector3(0.98f, 1.18f, 0.78f), false, 0.0f, 0.24f);

        // Arms wrapping tightly around hunched head/knees
        p[12] = Pose(new Vector3(0.62f, 1.88f, 0.36f), new Vector3(46f, -34f, 28f), new Vector3(0.68f, 0.92f, 0.56f), false, 0.4f, 0.30f);
        p[13] = Pose(new Vector3(0.38f, 1.84f, 0.82f), new Vector3(12f, -64f, 48f), new Vector3(0.72f, 1.14f, 0.54f), false, 0.4f, 0.34f);
        p[15] = Pose(new Vector3(0.14f, 2.18f, 0.92f), new Vector3(-24f, -40f, 34f), new Vector3(0.48f, 0.72f, 0.44f), false, 0.3f, 0.38f);

        p[17] = Pose(new Vector3(-0.62f, 1.88f, 0.36f), new Vector3(46f, 34f, -28f), new Vector3(0.68f, 0.92f, 0.56f), false, -0.4f, 0.30f);
        p[18] = Pose(new Vector3(-0.38f, 1.84f, 0.82f), new Vector3(12f, 64f, -48f), new Vector3(0.72f, 1.14f, 0.54f), false, -0.4f, 0.34f);
        p[20] = Pose(new Vector3(-0.14f, 2.18f, 0.92f), new Vector3(-24f, 40f, -34f), new Vector3(0.48f, 0.72f, 0.44f), false, -0.3f, 0.38f);

        // Legs pulled tight under crouched torso
        p[21] = Pose(new Vector3(0.34f, 0.98f, 0.34f), new Vector3(-52f, 18f, -14f), new Vector3(0.64f, 0.94f, 0.56f), false, 0.3f, 0.42f);
        p[22] = Pose(new Vector3(0.40f, 0.64f, 0.54f), new Vector3(24f, 12f, -8f), new Vector3(0.54f, 0.96f, 0.48f), false, 0.3f, 0.46f);
        p[24] = Pose(new Vector3(0.36f, 0.22f, 0.30f), new Vector3(68f, 8f, 0f), new Vector3(0.38f, 0.56f, 0.36f), false, 0.25f, 0.50f);

        p[25] = Pose(new Vector3(-0.34f, 0.98f, 0.34f), new Vector3(-52f, -18f, 14f), new Vector3(0.64f, 0.94f, 0.56f), false, -0.3f, 0.42f);
        p[26] = Pose(new Vector3(-0.40f, 0.64f, 0.54f), new Vector3(24f, -12f, 8f), new Vector3(0.54f, 0.96f, 0.48f), false, -0.3f, 0.46f);
        p[28] = Pose(new Vector3(-0.36f, 0.22f, 0.30f), new Vector3(68f, -8f, 0f), new Vector3(0.38f, 0.56f, 0.36f), false, -0.25f, 0.50f);

        // CANNIBALIZED: Outer pauldrons (11,16) + splinters (14,19) + shin spurs (23,27) + motes (29..33) -> Ring of tall hovering Mirror Pillars framing Warden!
        int[] ringIndices = new int[] { 11, 16, 14, 19, 23, 27, 29, 30, 31, 32, 33 };
        float ringRadius = 3.85f;

        for (int i = 0; i < ringIndices.Length; i++)
        {
            float angleDeg = (360f / ringIndices.Length) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Sin(angleRad) * ringRadius, 2.05f, Mathf.Cos(angleRad) * ringRadius);
            Vector3 euler = new Vector3(0f, angleDeg + 180f, 0f);
            Vector3 scale = new Vector3(1.12f, 2.45f, 0.34f);
            float bias = 1.25f;
            if ((i % 2) == 1)
            {
                bias = -1.25f;
            }

            p[ringIndices[i]] = Pose(pos, euler, scale, true, bias, 0.10f + (i * 0.055f));
        }
    }

    public static WardenPlatePose Pose(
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
