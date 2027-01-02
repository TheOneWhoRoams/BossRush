using UnityEngine;

public static class WardenPoseLibrary
{
    public const int PlateCount = 28;

    public static WardenPlateDefinition[] CreatePlateDefinitions()
    {
        WardenPlateDefinition[] d = new WardenPlateDefinition[PlateCount];

        // 0..2: Gaunt Asymmetric Crown / Head
        d[0] = new WardenPlateDefinition("Crown_Helm", WardenPlateGroup.Crown, WardenMeshId.CrownHelm, false, 0.14f);
        d[1] = new WardenPlateDefinition("Crown_MainSpire", WardenPlateGroup.Crown, WardenMeshId.CrownSpire, false, 0.12f);
        d[2] = new WardenPlateDefinition("Crown_RightCrest", WardenPlateGroup.Crown, WardenMeshId.CrownCrest, true, 0.12f);

        // 3..5: Torso Right Diagonal Half + Asymmetric Right Dorsal Spikes
        d[3] = new WardenPlateDefinition("Torso_RightDiagHalf", WardenPlateGroup.TorsoRightHalf, WardenMeshId.TorsoRightHalf, false, 0.22f);
        d[4] = new WardenPlateDefinition("BackSpike_RightTower", WardenPlateGroup.TorsoRightHalf, WardenMeshId.BackCrystalSpike, true, 0.16f);
        d[5] = new WardenPlateDefinition("BackSpike_RightBarb", WardenPlateGroup.TorsoRightHalf, WardenMeshId.BackCrystalSpike, false, 0.16f);

        // 6..9: Torso Left Diagonal Half + Pinched Pelvis + Asymmetric Left Spikes
        d[6] = new WardenPlateDefinition("Torso_LeftDiagHalf", WardenPlateGroup.TorsoLeftHalf, WardenMeshId.TorsoLeftHalf, false, 0.24f);
        d[7] = new WardenPlateDefinition("Pelvis_PinchedWaist", WardenPlateGroup.TorsoRightHalf, WardenMeshId.PelvisBlock, true, 0.16f);
        d[8] = new WardenPlateDefinition("BackSpike_LeftCrooked", WardenPlateGroup.TorsoLeftHalf, WardenMeshId.BackCrystalSpike, true, 0.18f);
        d[9] = new WardenPlateDefinition("BackSpike_LeftRibFang", WardenPlateGroup.TorsoLeftHalf, WardenMeshId.BackCrystalSpike, false, 0.18f);

        // 10..14: Right Arm (soaring razor wing pauldron + long sweeping blade forearm)
        d[10] = new WardenPlateDefinition("ArmR_PauldronWing", WardenPlateGroup.RightArm, WardenMeshId.PauldronCap, true, 0.20f);
        d[11] = new WardenPlateDefinition("ArmR_UpperArm", WardenPlateGroup.RightArm, WardenMeshId.UpperArmBlock, false, 0.16f);
        d[12] = new WardenPlateDefinition("ArmR_ScytheForearm", WardenPlateGroup.RightArm, WardenMeshId.ForearmBlade, false, 0.18f);
        d[13] = new WardenPlateDefinition("ArmR_HandClaw", WardenPlateGroup.RightArm, WardenMeshId.HandClaw, true, 0.14f);
        d[14] = new WardenPlateDefinition("ArmR_SpearOrnament", WardenPlateGroup.RightArm, WardenMeshId.GlaiveHandBlade, true, 0.12f);

        // 15..19: Left Arm (distinct lower hooked mantle + jagged crooked longer forearm)
        d[15] = new WardenPlateDefinition("ArmL_PauldronHook", WardenPlateGroup.LeftArm, WardenMeshId.LeftPauldronCap, true, 0.22f);
        d[16] = new WardenPlateDefinition("ArmL_UpperArm", WardenPlateGroup.LeftArm, WardenMeshId.UpperArmBlock, false, 0.18f);
        d[17] = new WardenPlateDefinition("ArmL_JaggedForearm", WardenPlateGroup.LeftArm, WardenMeshId.LeftForearmBlade, false, 0.20f);
        d[18] = new WardenPlateDefinition("ArmL_HandClaw", WardenPlateGroup.LeftArm, WardenMeshId.HandClaw, true, 0.16f);
        d[19] = new WardenPlateDefinition("ArmL_InnerFin", WardenPlateGroup.LeftArm, WardenMeshId.AccentSplinter, true, 0.14f);

        // 20..23: Right Needle Leg + High Jagged Z-Barb Spur
        d[20] = new WardenPlateDefinition("LegR_Thigh", WardenPlateGroup.RightLeg, WardenMeshId.ThighBlock, false, 0.15f);
        d[21] = new WardenPlateDefinition("LegR_NeedleShin", WardenPlateGroup.RightLeg, WardenMeshId.ShinGreave, false, 0.15f);
        d[22] = new WardenPlateDefinition("LegR_HighBarbSpur", WardenPlateGroup.RightLeg, WardenMeshId.BackCrystalSpike, true, 0.14f);
        d[23] = new WardenPlateDefinition("LegR_NeedleFoot", WardenPlateGroup.RightLeg, WardenMeshId.FootPoint, true, 0.11f);

        // 24..27: Left Needle Leg + Low Swept Ankle Keel
        d[24] = new WardenPlateDefinition("LegL_Thigh", WardenPlateGroup.LeftLeg, WardenMeshId.ThighBlock, false, 0.15f);
        d[25] = new WardenPlateDefinition("LegL_NeedleShin", WardenPlateGroup.LeftLeg, WardenMeshId.ShinGreave, false, 0.15f);
        d[26] = new WardenPlateDefinition("LegL_LowAnkleKeel", WardenPlateGroup.LeftLeg, WardenMeshId.BackCrystalSpike, true, 0.14f);
        d[27] = new WardenPlateDefinition("LegL_NeedleFoot", WardenPlateGroup.LeftLeg, WardenMeshId.FootPoint, true, 0.11f);

        return d;
    }

    public static void PopulateFormPoses(WardenModelArchetype archetype, WardenFormId formId, WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        if (archetype == WardenModelArchetype.SwordArray)
        {
            WardenSwordArrayPoses.PopulateFormPoses(formId, p, out corePos, out coreScale);
            return;
        }
        if (archetype == WardenModelArchetype.JadeGolem)
        {
            WardenGuardianPoses.PopulateFormPoses(formId, p, out corePos, out coreScale);
            return;
        }
        PopulateFormPoses(formId, p, out corePos, out coreScale);
    }

    public static void PopulateFormPoses(WardenFormId formId, WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        if (formId == WardenFormId.SpearRush) { PopulateSpearRush(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.JavelinThrow) { PopulateJavelinThrow(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.Cavalry) { WardenCavalryAndOrbPoses.PopulateCavalry(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.ShardAssault) { WardenCavalryAndOrbPoses.PopulateShardAssault(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.Ascension) { PopulateAscension(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.FinalMeasure) { PopulateFinalMeasure(p, out corePos, out coreScale); return; }

        PopulateSentinel(p, out corePos, out coreScale);
    }

    public static void PopulateSentinel(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Luminous Inner Prism Core clearly visible glowing through the semi-translucent crystal chest!
        corePos = new Vector3(0.00f, 3.74f, 0.02f);
        coreScale = new Vector3(0.68f, 0.96f, 0.56f);

        // Neckless Jagged Spire-Crown rising seamlessly straight out of the broad upper chest (matching Untitled.png!)
        p[0] = Pose(new Vector3(0.00f, 4.52f, 0.02f), new Vector3(2f, 0f, 0f), Vector3.one, false, 0.1f, 0.05f, WardenMeshId.CrownHelm);
        p[1] = Pose(new Vector3(0.06f, 5.26f, 0.02f), new Vector3(-2f, 0f, -5f), Vector3.one, false, 0.2f, 0.08f, WardenMeshId.CrownSpire);
        p[2] = Pose(new Vector3(-0.22f, 4.78f, 0.00f), new Vector3(0f, 0f, 10f), Vector3.one, false, -0.3f, 0.10f, WardenMeshId.CrownCrest);

        // Flush Razor-Tapered Torso (pinched 0.22 waist exploding to 2.08 broad chest!)
        p[3] = Pose(new Vector3(0.00f, 3.68f, 0.00f), Vector3.zero, Vector3.one, false, 0.3f, 0.14f, WardenMeshId.TorsoRightHalf);
        p[6] = Pose(new Vector3(0.00f, 3.68f, 0.00f), Vector3.zero, Vector3.one, false, -0.3f, 0.14f, WardenMeshId.TorsoLeftHalf);
        p[7] = Pose(new Vector3(0.00f, 2.74f, 0.00f), Vector3.zero, Vector3.one, false, 0.0f, 0.18f, WardenMeshId.PelvisBlock);

        // Deliberately ASYMMETRIC Dorsal Spikes (1 massive soaring right spire vs. lower broken off-angle left shards)
        p[4] = Pose(new Vector3(0.62f, 4.76f, -0.26f), new Vector3(-26f, 18f, -26f), new Vector3(1.05f, 1.24f, 1.05f), false, 0.6f, 0.20f, WardenMeshId.BackCrystalSpike);
        p[5] = Pose(new Vector3(0.76f, 3.92f, -0.34f), new Vector3(-38f, 28f, -68f), new Vector3(0.70f, 0.64f, 0.70f), false, 0.7f, 0.24f, WardenMeshId.BackCrystalSpike);
        p[8] = Pose(new Vector3(-0.58f, 4.42f, -0.30f), new Vector3(-34f, -22f, 48f), new Vector3(0.84f, 0.88f, 0.84f), false, -0.6f, 0.20f, WardenMeshId.BackCrystalSpike);
        p[9] = Pose(new Vector3(-0.48f, 3.36f, -0.22f), new Vector3(-20f, -32f, 74f), new Vector3(0.72f, 0.66f, 0.72f), false, -0.7f, 0.24f, WardenMeshId.BackCrystalSpike);

        // Right Arm: HIGH soaring razor wing pauldron + ultra-long blade forearm reaching past knee!
        p[10] = Pose(new Vector3(1.06f, 4.24f, 0.04f), new Vector3(0f, 8f, -8f), Vector3.one, false, 0.6f, 0.28f, WardenMeshId.PauldronCap);
        p[11] = Pose(new Vector3(1.54f, 3.54f, 0.06f), new Vector3(8f, 6f, 12f), Vector3.one, false, 0.65f, 0.34f, WardenMeshId.UpperArmBlock);
        p[12] = Pose(new Vector3(1.78f, 2.28f, 0.14f), new Vector3(12f, 10f, 10f), Vector3.one, false, 0.75f, 0.40f, WardenMeshId.ForearmBlade);
        p[13] = Pose(new Vector3(1.90f, 1.18f, 0.22f), new Vector3(168f, 0f, -14f), Vector3.one, false, 0.80f, 0.46f, WardenMeshId.HandClaw);
        p[14] = Pose(new Vector3(1.78f, 2.40f, 0.16f), new Vector3(12f, 10f, 10f), Vector3.one, false, 0.90f, 0.50f, WardenMeshId.GlaiveHandBlade);

        // Left Arm: LOWER wider hooked mantle + crooked jagged longer scythe forearm!
        p[15] = Pose(new Vector3(-1.02f, 4.02f, 0.04f), new Vector3(4f, -10f, 14f), Vector3.one, false, -0.6f, 0.28f, WardenMeshId.LeftPauldronCap);
        p[16] = Pose(new Vector3(-1.54f, 3.44f, 0.06f), new Vector3(6f, -10f, -18f), Vector3.one, false, -0.65f, 0.34f, WardenMeshId.UpperArmBlock);
        p[17] = Pose(new Vector3(-1.88f, 2.12f, 0.16f), new Vector3(10f, -12f, -14f), Vector3.one, false, -0.75f, 0.40f, WardenMeshId.LeftForearmBlade);
        p[18] = Pose(new Vector3(-1.96f, 0.96f, 0.24f), new Vector3(166f, 0f, 18f), Vector3.one, false, -0.80f, 0.46f, WardenMeshId.HandClaw);
        p[19] = Pose(new Vector3(-1.56f, 2.02f, 0.24f), new Vector3(8f, -18f, -10f), Vector3.one, false, -0.90f, 0.50f, WardenMeshId.AccentSplinter);

        // Asymmetric Tall Needle Legs (staggered sinister contrapposto + unmatched jagged spurs!)
        p[20] = Pose(new Vector3(0.28f, 2.06f, 0.04f), new Vector3(5f, 8f, 12f), Vector3.one, false, 0.4f, 0.56f, WardenMeshId.ThighBlock);
        p[21] = Pose(new Vector3(0.46f, 0.96f, 0.06f), new Vector3(-4f, 10f, 8f), Vector3.one, false, 0.45f, 0.62f, WardenMeshId.ShinGreave);
        p[22] = Pose(new Vector3(0.68f, 1.26f, 0.08f), new Vector3(-12f, 18f, -46f), new Vector3(0.62f, 0.72f, 0.62f), false, 0.6f, 0.66f, WardenMeshId.BackCrystalSpike);
        p[23] = Pose(new Vector3(0.54f, 0.26f, 0.10f), new Vector3(166f, 0f, -8f), Vector3.one, false, 0.45f, 0.70f, WardenMeshId.FootPoint);

        p[24] = Pose(new Vector3(-0.22f, 2.04f, -0.04f), new Vector3(-4f, -8f, -8f), Vector3.one, false, -0.4f, 0.56f, WardenMeshId.ThighBlock);
        p[25] = Pose(new Vector3(-0.34f, 0.94f, -0.08f), new Vector3(4f, -8f, -5f), Vector3.one, false, -0.45f, 0.62f, WardenMeshId.ShinGreave);
        p[26] = Pose(new Vector3(-0.54f, 0.68f, -0.14f), new Vector3(14f, -20f, 142f), new Vector3(0.54f, 0.58f, 0.54f), false, -0.6f, 0.66f, WardenMeshId.BackCrystalSpike);
        p[27] = Pose(new Vector3(-0.38f, 0.24f, -0.10f), new Vector3(168f, 0f, 6f), Vector3.one, false, -0.45f, 0.70f, WardenMeshId.FootPoint);
    }

    private static void PopulateSpearRush(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        PopulateSentinel(p, out corePos, out coreScale);

        // Tall forward-lunging spear stance — right arm couched forward gripping the razor lance!
        p[10] = Pose(new Vector3(1.04f, 4.16f, 0.14f), new Vector3(14f, 16f, -12f), Vector3.one, false, 0.4f, 0.18f, WardenMeshId.PauldronCap);
        p[11] = Pose(new Vector3(1.42f, 3.44f, 0.22f), new Vector3(18f, 8f, 12f), Vector3.one, false, 0.4f, 0.22f, WardenMeshId.UpperArmBlock);
        p[12] = Pose(new Vector3(1.38f, 2.92f, 1.06f), new Vector3(86f, 0f, 4f), new Vector3(0.95f, 0.90f, 0.95f), false, 0.5f, 0.26f, WardenMeshId.ForearmBlade);
        p[13] = Pose(new Vector3(1.36f, 2.90f, 1.98f), new Vector3(88f, 0f, 0f), Vector3.one, false, 0.5f, 0.30f, WardenMeshId.HandClaw);
        p[14] = Pose(new Vector3(1.38f, 2.94f, 1.12f), new Vector3(86f, 0f, 4f), Vector3.one, false, 0.6f, 0.32f, WardenMeshId.GlaiveHandBlade);

        // Deep staggered lunge legs
        p[20] = Pose(new Vector3(0.32f, 2.02f, 0.32f), new Vector3(-26f, 8f, 10f), Vector3.one, false, 0.3f, 0.22f, WardenMeshId.ThighBlock);
        p[21] = Pose(new Vector3(0.46f, 0.96f, 0.60f), new Vector3(12f, 8f, 6f), Vector3.one, false, 0.3f, 0.26f, WardenMeshId.ShinGreave);
        p[22] = Pose(new Vector3(0.68f, 1.26f, 0.56f), new Vector3(-8f, 16f, -44f), new Vector3(0.62f, 0.72f, 0.62f), false, 0.4f, 0.30f, WardenMeshId.BackCrystalSpike);
        p[23] = Pose(new Vector3(0.52f, 0.24f, 0.56f), new Vector3(166f, 0f, -6f), Vector3.one, false, 0.3f, 0.34f, WardenMeshId.FootPoint);

        p[24] = Pose(new Vector3(-0.30f, 2.00f, -0.34f), new Vector3(30f, -8f, -10f), Vector3.one, false, -0.3f, 0.22f, WardenMeshId.ThighBlock);
        p[25] = Pose(new Vector3(-0.44f, 0.96f, -0.78f), new Vector3(18f, -8f, -6f), Vector3.one, false, -0.3f, 0.26f, WardenMeshId.ShinGreave);
        p[26] = Pose(new Vector3(-0.62f, 0.70f, -0.84f), new Vector3(14f, -18f, 142f), new Vector3(0.54f, 0.58f, 0.54f), false, -0.4f, 0.30f, WardenMeshId.BackCrystalSpike);
        p[27] = Pose(new Vector3(-0.48f, 0.22f, -0.94f), new Vector3(166f, 0f, 6f), Vector3.one, false, -0.3f, 0.34f, WardenMeshId.FootPoint);

        // CANNIBALIZED: Entire Left Arm (15..19) -> Long Razor Cross-Guarded Crystal Spear!
        p[15] = Pose(new Vector3(1.36f, 2.90f, 1.56f), new Vector3(90f, 0f, 0f), new Vector3(1.00f, 1.24f, 1.00f), true, -1.25f, 0.08f, WardenMeshId.WeaponShaft);
        p[16] = Pose(new Vector3(1.36f, 2.90f, 3.88f), new Vector3(90f, 0f, 0f), new Vector3(1.18f, 1.22f, 1.18f), true, -1.40f, 0.18f, WardenMeshId.SpearHeadGuard);
        p[17] = Pose(new Vector3(1.36f, 2.90f, -0.94f), new Vector3(-90f, 0f, 0f), new Vector3(0.95f, 1.08f, 0.95f), true, -1.10f, 0.28f, WardenMeshId.BackCrystalSpike);
        p[18] = Pose(new Vector3(1.36f, 3.24f, 3.04f), new Vector3(72f, 0f, 0f), new Vector3(0.95f, 0.95f, 0.95f), true, 1.15f, 0.36f, WardenMeshId.AccentSplinter);
        p[19] = Pose(new Vector3(1.36f, 2.56f, 3.04f), new Vector3(108f, 0f, 0f), new Vector3(0.95f, 0.95f, 0.95f), true, -1.15f, 0.42f, WardenMeshId.AccentSplinter);
    }

    private static void PopulateJavelinThrow(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        PopulateSentinel(p, out corePos, out coreScale);

        // Tall athletic javelin-thrower stance: right arm soaring overhead beneath hovering crystal javelin!
        p[10] = Pose(new Vector3(1.04f, 4.38f, -0.08f), new Vector3(-16f, 18f, 24f), Vector3.one, false, 0.4f, 0.12f, WardenMeshId.PauldronCap);
        p[11] = Pose(new Vector3(1.42f, 4.98f, -0.16f), new Vector3(-14f, 10f, -154f), Vector3.one, false, 0.45f, 0.18f, WardenMeshId.UpperArmBlock);
        p[12] = Pose(new Vector3(1.46f, 5.98f, -0.12f), new Vector3(10f, 8f, -172f), new Vector3(0.92f, 0.84f, 0.92f), false, 0.5f, 0.24f, WardenMeshId.ForearmBlade);
        p[13] = Pose(new Vector3(1.44f, 6.56f, 0.04f), new Vector3(44f, 0f, -176f), Vector3.one, false, 0.5f, 0.28f, WardenMeshId.HandClaw);
        p[14] = Pose(new Vector3(1.46f, 5.88f, -0.10f), new Vector3(10f, 8f, -172f), Vector3.one, false, 0.6f, 0.32f, WardenMeshId.GlaiveHandBlade);

        // CANNIBALIZED: Entire Left Arm (15..19) -> Razor Winged Crystal Javelin hovering overhead!
        p[15] = Pose(new Vector3(1.42f, 7.06f, 0.36f), new Vector3(92f, 0f, 0f), new Vector3(0.84f, 1.32f, 0.84f), true, -1.35f, 0.08f, WardenMeshId.WeaponShaft);
        p[16] = Pose(new Vector3(1.42f, 6.98f, 2.74f), new Vector3(92f, 0f, 0f), new Vector3(1.18f, 1.22f, 1.18f), true, -1.45f, 0.18f, WardenMeshId.JavelinTipWings);
        p[17] = Pose(new Vector3(1.42f, 7.12f, -2.14f), new Vector3(-88f, 0f, 0f), new Vector3(0.92f, 1.22f, 0.92f), true, -1.20f, 0.26f, WardenMeshId.JavelinTipWings);
        p[18] = Pose(new Vector3(1.74f, 7.04f, 1.48f), new Vector3(92f, 0f, -24f), new Vector3(0.90f, 1.05f, 0.90f), true, 1.25f, 0.34f, WardenMeshId.AccentSplinter);
        p[19] = Pose(new Vector3(1.10f, 7.04f, 1.48f), new Vector3(92f, 0f, 24f), new Vector3(0.90f, 1.05f, 0.90f), true, -1.25f, 0.40f, WardenMeshId.AccentSplinter);
    }

    private static void PopulateAscension(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Serene hovering kneeling prayer construct with sleek pinched waist & sharp praying blades + orbiting halo
        float lift = 0.78f;
        corePos = new Vector3(0.00f, 2.66f + lift, 0.00f);
        coreScale = new Vector3(0.56f, 0.84f, 0.50f);

        p[0] = Pose(new Vector3(0.00f, 3.52f + lift, 0.06f), new Vector3(12f, 0f, 0f), Vector3.one, false, 0.1f, 0.06f, WardenMeshId.CrownHelm);
        p[1] = Pose(new Vector3(0.06f, 4.22f + lift, 0.16f), new Vector3(10f, 0f, -4f), Vector3.one, false, 0.15f, 0.10f, WardenMeshId.CrownSpire);
        p[2] = Pose(new Vector3(-0.22f, 3.76f + lift, 0.06f), new Vector3(10f, 0f, 10f), Vector3.one, false, -0.2f, 0.12f, WardenMeshId.CrownCrest);

        p[3] = Pose(new Vector3(0.00f, 2.66f + lift, 0.00f), Vector3.zero, Vector3.one, false, 0.2f, 0.16f, WardenMeshId.TorsoRightHalf);
        p[6] = Pose(new Vector3(0.00f, 2.66f + lift, 0.00f), Vector3.zero, Vector3.one, false, -0.2f, 0.16f, WardenMeshId.TorsoLeftHalf);
        p[7] = Pose(new Vector3(0.00f, 1.72f + lift, 0.02f), Vector3.zero, Vector3.one, false, 0.0f, 0.20f, WardenMeshId.PelvisBlock);

        // Connected gaunt arms folded gracefully into pressed praying palms before chest!
        p[11] = Pose(new Vector3(0.84f, 2.74f + lift, 0.26f), new Vector3(-28f, -22f, 32f), Vector3.one, false, 0.35f, 0.24f, WardenMeshId.UpperArmBlock);
        p[12] = Pose(new Vector3(0.36f, 2.58f + lift, 0.72f), new Vector3(24f, -48f, -124f), new Vector3(0.78f, 0.64f, 0.78f), false, 0.35f, 0.28f, WardenMeshId.ForearmBlade);
        p[13] = Pose(new Vector3(0.08f, 3.04f + lift, 0.88f), new Vector3(-8f, -12f, 8f), new Vector3(0.92f, 0.96f, 0.82f), false, 0.25f, 0.32f, WardenMeshId.HandClaw);

        p[16] = Pose(new Vector3(-0.84f, 2.74f + lift, 0.26f), new Vector3(-28f, 22f, -32f), Vector3.one, false, -0.35f, 0.24f, WardenMeshId.UpperArmBlock);
        p[17] = Pose(new Vector3(-0.36f, 2.58f + lift, 0.72f), new Vector3(24f, 48f, 124f), new Vector3(0.78f, 0.64f, 0.78f), false, -0.35f, 0.28f, WardenMeshId.LeftForearmBlade);
        p[18] = Pose(new Vector3(-0.08f, 3.04f + lift, 0.88f), new Vector3(-8f, 12f, -8f), new Vector3(0.92f, 0.96f, 0.82f), false, -0.25f, 0.32f, WardenMeshId.HandClaw);

        // Connected slender bent kneeling legs
        p[20] = Pose(new Vector3(0.28f, 1.16f + lift, 0.18f), new Vector3(-22f, 8f, 6f), Vector3.one, false, 0.3f, 0.36f, WardenMeshId.ThighBlock);
        p[21] = Pose(new Vector3(0.32f, 0.70f + lift, -0.38f), new Vector3(84f, 8f, 4f), Vector3.one, false, 0.3f, 0.40f, WardenMeshId.ShinGreave);
        p[23] = Pose(new Vector3(0.32f, 0.62f + lift, -1.16f), new Vector3(88f, 0f, 0f), Vector3.one, false, 0.3f, 0.44f, WardenMeshId.FootPoint);

        p[24] = Pose(new Vector3(-0.28f, 1.16f + lift, 0.18f), new Vector3(-22f, -8f, -6f), Vector3.one, false, -0.3f, 0.36f, WardenMeshId.ThighBlock);
        p[25] = Pose(new Vector3(-0.32f, 0.70f + lift, -0.38f), new Vector3(84f, -8f, -4f), Vector3.one, false, -0.3f, 0.40f, WardenMeshId.ShinGreave);
        p[27] = Pose(new Vector3(-0.32f, 0.62f + lift, -1.16f), new Vector3(88f, 0f, 0f), Vector3.one, false, -0.3f, 0.44f, WardenMeshId.FootPoint);

        // CANNIBALIZED -> Orbiting Razor Geometric Halo behind crown
        int[] haloIds = new int[] { 4, 5, 8, 9, 10, 15, 14, 19, 22, 26 };
        Vector3 haloCenter = new Vector3(0.00f, 4.08f + lift, -0.56f);
        float haloRadius = 1.92f;

        for (int i = 0; i < haloIds.Length; i++)
        {
            float angleDeg = (360f / haloIds.Length) * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = haloCenter + new Vector3(Mathf.Sin(angleRad) * haloRadius, Mathf.Cos(angleRad) * haloRadius, 0.00f);
            float bias = 1.2f;
            if ((i % 2) == 1) { bias = -1.2f; }

            p[haloIds[i]] = Pose(pos, new Vector3(0f, 0f, -angleDeg), new Vector3(1.18f, 1.48f, 1.00f), true, bias, 0.10f + (i * 0.055f), WardenMeshId.HaloChevron);
        }
    }

    private static void PopulateFinalMeasure(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Tall gaunt hunched breakdown curl clutching head inside wide Crystal Mirror ring!
        corePos = new Vector3(0.00f, 1.88f, 0.10f);
        coreScale = new Vector3(0.72f, 0.94f, 0.68f);

        p[0] = Pose(new Vector3(0.00f, 2.58f, 0.68f), new Vector3(52f, 0f, 0f), Vector3.one, false, 0.15f, 0.08f, WardenMeshId.CrownHelm);
        p[1] = Pose(new Vector3(0.06f, 2.94f, 1.28f), new Vector3(58f, 0f, -4f), Vector3.one, false, 0.2f, 0.10f, WardenMeshId.CrownSpire);
        p[2] = Pose(new Vector3(-0.22f, 2.74f, 0.88f), new Vector3(48f, 0f, 10f), Vector3.one, false, -0.25f, 0.12f, WardenMeshId.CrownCrest);

        p[3] = Pose(new Vector3(0.00f, 2.02f, 0.16f), new Vector3(44f, 0f, 0f), Vector3.one, false, 0.25f, 0.16f, WardenMeshId.TorsoRightHalf);
        p[6] = Pose(new Vector3(0.00f, 2.02f, 0.16f), new Vector3(44f, 0f, 0f), Vector3.one, false, -0.25f, 0.16f, WardenMeshId.TorsoLeftHalf);
        p[7] = Pose(new Vector3(0.00f, 1.34f, -0.32f), new Vector3(24f, 0f, 0f), Vector3.one, false, 0.0f, 0.20f, WardenMeshId.PelvisBlock);

        // Long gaunt arms wrapped tightly around hunched head
        p[10] = Pose(new Vector3(0.96f, 2.48f, 0.54f), new Vector3(38f, -18f, -12f), Vector3.one, false, 0.35f, 0.24f, WardenMeshId.PauldronCap);
        p[11] = Pose(new Vector3(0.94f, 2.18f, 0.96f), new Vector3(-42f, -34f, 26f), Vector3.one, false, 0.35f, 0.28f, WardenMeshId.UpperArmBlock);
        p[12] = Pose(new Vector3(0.52f, 2.66f, 1.16f), new Vector3(-16f, -52f, -148f), new Vector3(0.80f, 0.66f, 0.80f), false, 0.35f, 0.32f, WardenMeshId.ForearmBlade);
        p[13] = Pose(new Vector3(0.24f, 3.08f, 1.00f), new Vector3(-34f, -38f, 36f), Vector3.one, false, 0.3f, 0.36f, WardenMeshId.HandClaw);

        p[15] = Pose(new Vector3(-0.96f, 2.42f, 0.54f), new Vector3(38f, 18f, 14f), Vector3.one, false, -0.35f, 0.24f, WardenMeshId.LeftPauldronCap);
        p[16] = Pose(new Vector3(-0.94f, 2.18f, 0.96f), new Vector3(-42f, 34f, -26f), Vector3.one, false, -0.35f, 0.28f, WardenMeshId.UpperArmBlock);
        p[17] = Pose(new Vector3(-0.52f, 2.66f, 1.16f), new Vector3(-16f, 52f, 148f), new Vector3(0.80f, 0.66f, 0.80f), false, -0.35f, 0.32f, WardenMeshId.LeftForearmBlade);
        p[18] = Pose(new Vector3(-0.24f, 3.08f, 1.00f), new Vector3(-34f, 38f, -36f), Vector3.one, false, -0.3f, 0.36f, WardenMeshId.HandClaw);

        // Long tucked crouched knees
        p[20] = Pose(new Vector3(0.32f, 1.04f, 0.28f), new Vector3(-64f, 10f, 6f), Vector3.one, false, 0.25f, 0.40f, WardenMeshId.ThighBlock);
        p[21] = Pose(new Vector3(0.38f, 0.64f, 0.64f), new Vector3(24f, 8f, 4f), Vector3.one, false, 0.25f, 0.44f, WardenMeshId.ShinGreave);
        p[23] = Pose(new Vector3(0.36f, 0.18f, 0.30f), new Vector3(110f, 0f, 0f), Vector3.one, false, 0.2f, 0.48f, WardenMeshId.FootPoint);

        p[24] = Pose(new Vector3(-0.32f, 1.04f, 0.28f), new Vector3(-64f, -10f, -6f), Vector3.one, false, -0.25f, 0.40f, WardenMeshId.ThighBlock);
        p[25] = Pose(new Vector3(-0.38f, 0.64f, 0.64f), new Vector3(24f, -8f, -4f), Vector3.one, false, -0.25f, 0.44f, WardenMeshId.ShinGreave);
        p[27] = Pose(new Vector3(-0.36f, 0.18f, 0.30f), new Vector3(110f, 0f, 0f), Vector3.one, false, -0.2f, 0.48f, WardenMeshId.FootPoint);

        // 8 Wide Staggered Crystal Mirror Monoliths with clear center sightline
        int[] mirrorIds = new int[] { 4, 5, 8, 9, 14, 19, 22, 26 };
        float ringRadius = 5.45f;

        for (int i = 0; i < mirrorIds.Length; i++)
        {
            float angleDeg = ((360f / mirrorIds.Length) * i) + 22.5f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Sin(angleRad) * ringRadius, 2.15f, Mathf.Cos(angleRad) * ringRadius);
            float bias = 1.25f;
            if ((i % 2) == 1) { bias = -1.25f; }

            p[mirrorIds[i]] = Pose(pos, new Vector3(0f, angleDeg, 0f), Vector3.one, true, bias, 0.08f + (i * 0.065f), WardenMeshId.MirrorSlab);
        }
    }

    public static WardenPlatePose Pose(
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
