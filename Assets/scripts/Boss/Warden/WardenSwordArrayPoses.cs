using UnityEngine;

public static class WardenSwordArrayPoses
{
    private static readonly Vector3 CoreCenter = new Vector3(0f, 3.60f, 0f);

    public static void PopulateFormPoses(WardenFormId formId, WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        if (formId == WardenFormId.SpearRush) { PopulateSpearRush(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.JavelinThrow) { PopulateJavelinThrow(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.Cavalry) { PopulateCavalry(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.ShardAssault) { PopulateShardAssault(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.Ascension) { PopulateAscension(p, out corePos, out coreScale); return; }
        if (formId == WardenFormId.FinalMeasure) { PopulateFinalMeasure(p, out corePos, out coreScale); return; }

        PopulateSentinel(p, out corePos, out coreScale);
    }

    public static void PopulateSentinel(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        corePos = CoreCenter;
        coreScale = new Vector3(0.92f, 0.98f, 0.92f);

        PopulateCoreCrownAssembly(p, CoreCenter, 1.0f);

        // 6..15: 10 Imperial Jade Jian in a soaring asymmetric Xianxia fan-wing aura behind the core!
        for (int i = 0; i < 10; i++)
        {
            float t = i / 9.0f;
            float fanDeg = Mathf.Lerp(-122f, 126f, t);
            float rad = fanDeg * Mathf.Deg2Rad;
            float radialDist = 3.25f + (Mathf.Sin(t * Mathf.PI) * 0.42f);
            if ((i % 2) == 1) { radialDist = radialDist + 0.28f; }
            float zDepth = -1.05f - (Mathf.Abs(Mathf.Sin(rad)) * 0.25f);

            Vector3 pos = CoreCenter + new Vector3(Mathf.Sin(rad) * radialDist, Mathf.Cos(rad) * radialDist * 0.88f, zDepth);
            Vector3 euler = new Vector3(12f, fanDeg * 0.14f, -fanDeg);
            float bias = 1.15f;
            if (fanDeg < 0f) { bias = -1.15f; }
            p[6 + i] = Pose(pos, euler, Vector3.one, true, bias, 0.18f + (i * 0.035f), WardenMeshId.SwordJianPrimary);
        }

        // 16..23: 8 Translucent Cyan Crystal Jian in a tighter counter-tilted inner spirit halo!
        for (int i = 0; i < 8; i++)
        {
            float angleDeg = ((360f / 8f) * i) + 22.5f;
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 pos = CoreCenter + new Vector3(Mathf.Sin(rad) * 2.18f, Mathf.Cos(rad) * 2.18f, -0.52f);
            Vector3 euler = new Vector3(-8f, 0f, -angleDeg);
            float bias = 1.05f;
            if ((i % 2) == 1) { bias = -1.05f; }
            p[16 + i] = Pose(pos, euler, new Vector3(0.92f, 0.92f, 0.92f), true, bias, 0.14f + (i * 0.035f), WardenMeshId.SwordJianCrystal);
        }

        // 24..27: 4 Sovereign Gold Greatswords flanking forward menacingly like dueling vanguard blades!
        p[24] = Pose(CoreCenter + new Vector3(2.45f, 0.65f, 0.65f), new Vector3(54f, -22f, -26f), Vector3.one, true, 1.35f, 0.08f, WardenMeshId.SwordJianGrand);
        p[25] = Pose(CoreCenter + new Vector3(-2.55f, 0.45f, 0.55f), new Vector3(50f, 24f, 28f), Vector3.one, true, -1.35f, 0.10f, WardenMeshId.SwordJianGrand);
        p[26] = Pose(CoreCenter + new Vector3(1.88f, -1.35f, 0.40f), new Vector3(72f, -16f, -18f), new Vector3(0.88f, 0.88f, 0.88f), true, 1.25f, 0.12f, WardenMeshId.SwordJianGrand);
        p[27] = Pose(CoreCenter + new Vector3(-1.92f, -1.25f, 0.35f), new Vector3(68f, 18f, 20f), new Vector3(0.88f, 0.88f, 0.88f), true, -1.25f, 0.14f, WardenMeshId.SwordJianGrand);
    }

    private static void PopulateSpearRush(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Colossal Composite Celestial Lance locked dead-forward along +Z!
        Vector3 lanceCore = new Vector3(0f, 2.85f, -0.95f);
        corePos = lanceCore;
        coreScale = new Vector3(0.88f, 0.88f, 1.15f);

        PopulateCoreCrownAssembly(p, lanceCore, 0.90f);

        // 24..27: 4 Sovereign Gold Greatswords fused into the monumental gilded Lance Core & Crossguard
        p[24] = Pose(new Vector3(0f, 2.85f, 1.55f), new Vector3(90f, 0f, 0f), new Vector3(1.28f, 1.55f, 1.28f), true, 1.2f, 0.05f, WardenMeshId.SwordJianGrand);
        p[25] = Pose(new Vector3(0f, 2.85f, 3.85f), new Vector3(90f, 0f, 0f), new Vector3(1.38f, 1.35f, 1.38f), true, -1.2f, 0.08f, WardenMeshId.SpearHeadGuard);
        p[26] = Pose(new Vector3(0.95f, 2.85f, 1.95f), new Vector3(90f, 0f, -18f), new Vector3(0.96f, 1.10f, 0.96f), true, 1.35f, 0.12f, WardenMeshId.SwordJianGrand);
        p[27] = Pose(new Vector3(-0.95f, 2.85f, 1.95f), new Vector3(90f, 0f, 18f), new Vector3(0.96f, 1.10f, 0.96f), true, -1.35f, 0.14f, WardenMeshId.SwordJianGrand);

        // 6..15: 10 Jade Jian spiraling tightly around the Celestial Lance shaft as fluted vanguard blades
        for (int i = 0; i < 10; i++)
        {
            float ang = (360f / 10f) * i;
            float rad = ang * Mathf.Deg2Rad;
            float r = 0.72f + ((i % 2) * 0.24f);
            float zOff = 0.15f + ((i % 2) * 1.35f);
            Vector3 pos = new Vector3(Mathf.Sin(rad) * r, 2.85f + (Mathf.Cos(rad) * r), zOff);
            p[6 + i] = Pose(pos, new Vector3(90f, 0f, -ang), new Vector3(0.92f, 1.18f, 0.92f), true, 1.15f, 0.16f + (i * 0.025f), WardenMeshId.SwordJianPrimary);
        }

        // 16..23: 8 Cyan Crystal Jian forming a razor flared energy collar around the spear tip!
        for (int i = 0; i < 8; i++)
        {
            float ang = ((360f / 8f) * i) + 22.5f;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Sin(rad) * 1.12f, 2.85f + (Mathf.Cos(rad) * 1.12f), 2.55f);
            p[16 + i] = Pose(pos, new Vector3(82f, 0f, -ang), new Vector3(0.88f, 1.05f, 0.88f), true, -1.25f, 0.20f + (i * 0.025f), WardenMeshId.SwordJianCrystal);
        }
    }

    private static void PopulateJavelinThrow(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // High-altitude Heavenly Rail-Javelin framed inside a spinning vertical Daoist aiming sight-ring!
        corePos = new Vector3(0f, 3.65f, -0.35f);
        coreScale = new Vector3(0.94f, 0.94f, 0.94f);

        PopulateCoreCrownAssembly(p, corePos, 0.96f);

        Vector3 javOrigin = new Vector3(0f, 5.55f, 0.65f);
        // 24..27: 4 Sovereign Gold Greatswords fused into one razor-sleek 6.4m Heavenly Javelin!
        p[24] = Pose(javOrigin, new Vector3(95f, 0f, 0f), new Vector3(1.18f, 1.85f, 1.18f), true, 1.35f, 0.05f, WardenMeshId.SwordJianGrand);
        p[25] = Pose(javOrigin + new Vector3(0f, -0.24f, 2.65f), new Vector3(95f, 0f, 0f), new Vector3(1.42f, 1.45f, 1.42f), true, -1.35f, 0.10f, WardenMeshId.JavelinTipWings);
        p[26] = Pose(javOrigin + new Vector3(0.42f, -0.05f, 0.85f), new Vector3(95f, 0f, -22f), new Vector3(0.86f, 1.15f, 0.86f), true, 1.45f, 0.14f, WardenMeshId.SwordJianGrand);
        p[27] = Pose(javOrigin + new Vector3(-0.42f, -0.05f, 0.85f), new Vector3(95f, 0f, 22f), new Vector3(0.86f, 1.15f, 0.86f), true, -1.45f, 0.16f, WardenMeshId.SwordJianGrand);

        // 6..15: 10 Jade Jian forming an outer vertical railgun aiming halo around the javelin axis!
        Vector3 ringCenter = new Vector3(0f, 4.95f, -0.45f);
        for (int i = 0; i < 10; i++)
        {
            float ang = (360f / 10f) * i;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 pos = ringCenter + new Vector3(Mathf.Sin(rad) * 2.55f, Mathf.Cos(rad) * 2.55f, 0f);
            p[6 + i] = Pose(pos, new Vector3(0f, 0f, -ang), new Vector3(0.88f, 0.92f, 0.88f), true, 1.2f, 0.18f + (i * 0.028f), WardenMeshId.SwordJianPrimary);
        }

        // 16..23: 8 Cyan Crystal Jian pointing forward along the aiming barrel like laser guide rails!
        for (int i = 0; i < 8; i++)
        {
            float ang = ((360f / 8f) * i) + 22.5f;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 pos = javOrigin + new Vector3(Mathf.Sin(rad) * 1.15f, Mathf.Cos(rad) * 1.15f, -0.65f);
            p[16 + i] = Pose(pos, new Vector3(95f, 0f, -ang), new Vector3(0.84f, 0.96f, 0.84f), true, -1.2f, 0.22f + (i * 0.028f), WardenMeshId.SwordJianCrystal);
        }
    }

    private static void PopulateCavalry(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Wuxia Yujian Flying Sword-Chariot: razor V-prow spearhead + sweeping Guandao crescent wing-blades!
        Vector3 chariotCore = new Vector3(0f, 2.75f, 0.00f);
        corePos = chariotCore;
        coreScale = new Vector3(0.95f, 0.82f, 1.28f);

        PopulateCoreCrownAssembly(p, chariotCore, 0.95f);

        // 24..27: Razor V-prow nose + twin forward-swept Guandao crescent scythe-wings slicing wide on both flanks!
        p[24] = Pose(new Vector3(0f, 2.75f, 2.85f), new Vector3(90f, 0f, 0f), new Vector3(1.42f, 1.65f, 1.42f), true, 1.25f, 0.06f, WardenMeshId.SwordJianGrand);
        p[25] = Pose(new Vector3(0f, 3.45f, 1.55f), new Vector3(84f, 0f, 0f), new Vector3(1.18f, 1.42f, 1.18f), true, -1.25f, 0.10f, WardenMeshId.SwordJianGrand);
        p[26] = Pose(new Vector3(2.45f, 2.70f, 1.45f), new Vector3(86f, -34f, -78f), new Vector3(1.48f, 1.52f, 1.32f), true, 1.45f, 0.14f, WardenMeshId.GlaiveCurvedBlade);
        p[27] = Pose(new Vector3(-2.45f, 2.70f, 1.45f), new Vector3(86f, 34f, 78f), new Vector3(1.48f, 1.52f, 1.32f), true, -1.45f, 0.16f, WardenMeshId.GlaiveCurvedBlade);

        // 6..15: 10 Imperial Jade Jian fanned into a dramatic swept delta-wing V-echelon (5 left, 5 right)!
        for (int i = 0; i < 5; i++)
        {
            float frac = i / 4.0f;
            float xOff = 1.05f + (frac * 2.75f);
            float zOff = 1.65f - (frac * 3.10f);
            float yOff = 2.35f + (frac * 0.72f);

            p[6 + (i * 2)] = Pose(new Vector3(xOff, yOff, zOff), new Vector3(90f, 14f + (frac * 10f), -8f), new Vector3(1.02f, 1.15f, 1.02f), true, 1.35f, 0.18f + (i * 0.04f), WardenMeshId.SwordJianPrimary);
            p[7 + (i * 2)] = Pose(new Vector3(-xOff, yOff, zOff), new Vector3(90f, -14f - (frac * 10f), 8f), new Vector3(1.02f, 1.15f, 1.02f), true, -1.35f, 0.18f + (i * 0.04f), WardenMeshId.SwordJianPrimary);
        }

        // 16..23: 8 Cyan Crystal Jian forming lower speed-runners & swept dorsal tail feathers!
        for (int i = 0; i < 4; i++)
        {
            float frac = i / 3.0f;
            float xOff = 0.72f + (frac * 1.45f);
            float zOff = -0.35f - (frac * 2.25f);
            float yOff = 1.65f + (frac * 0.35f);

            p[16 + (i * 2)] = Pose(new Vector3(xOff, yOff, zOff), new Vector3(88f, 6f, -12f), new Vector3(0.92f, 1.12f, 0.92f), true, 1.15f, 0.28f + (i * 0.035f), WardenMeshId.SwordJianCrystal);
            p[17 + (i * 2)] = Pose(new Vector3(-xOff, yOff, zOff), new Vector3(88f, -6f, 12f), new Vector3(0.92f, 1.12f, 0.92f), true, -1.15f, 0.28f + (i * 0.035f), WardenMeshId.SwordJianCrystal);
        }
    }

    private static void PopulateShardAssault(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Wan Jian Gui Zong: Lethal 3D radial chrysanthemum sphere of 22 swords bristling outward!
        Vector3 orbCenter = new Vector3(0f, 3.70f, 0f);
        corePos = orbCenter;
        coreScale = new Vector3(1.05f, 1.05f, 1.05f);

        PopulateCoreCrownAssembly(p, orbCenter, 1.05f);

        // 6..27: All 22 swords distributed evenly across a golden-angle Fibonacci sphere pointing OUTWARD!
        int totalSwords = 22;
        float goldenAngle = 2.3999632f;
        for (int i = 0; i < totalSwords; i++)
        {
            float y = 1f - ((i + 0.5f) / totalSwords) * 2f;
            float rPlane = Mathf.Sqrt(Mathf.Max(0f, 1f - (y * y)));
            float theta = goldenAngle * i;
            Vector3 dir = new Vector3(Mathf.Cos(theta) * rPlane, y, Mathf.Sin(theta) * rPlane).normalized;

            int plateIdx = 6 + i;
            WardenMeshId meshId = ResolveSwordMeshForSlot(plateIdx);
            float dist = 2.38f;
            if (plateIdx >= 24) { dist = 2.62f; }

            Quaternion outRot = Quaternion.FromToRotation(Vector3.up, dir);
            float bias = 1.35f;
            if ((i % 2) == 1) { bias = -1.35f; }
            p[plateIdx] = Pose(orbCenter + (dir * dist), outRot.eulerAngles, new Vector3(1.02f, 1.12f, 1.02f), true, bias, 0.06f + (i * 0.024f), meshId);
        }
    }

    private static void PopulateAscension(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // Serene Floating Lotus Sword Mandala + Celestial Halo behind the rising relic core!
        Vector3 lotusCore = new Vector3(0f, 3.95f, 0f);
        corePos = lotusCore;
        coreScale = new Vector3(1.00f, 1.12f, 1.00f);

        // Horizontal flat Gold Astrolabe Rings orbiting serenely around the lotus core
        p[0] = Pose(lotusCore, new Vector3(88f, 0f, 0f), new Vector3(1.22f, 1.22f, 1.22f), false, 0.4f, 0.06f, WardenMeshId.SwordRingArc);
        p[1] = Pose(lotusCore, new Vector3(88f, 180f, 0f), new Vector3(1.22f, 1.22f, 1.22f), false, -0.4f, 0.08f, WardenMeshId.SwordRingArc);
        p[2] = Pose(lotusCore + new Vector3(0f, 1.52f, 0f), Vector3.zero, new Vector3(1.12f, 1.18f, 1.12f), false, 0.2f, 0.10f, WardenMeshId.SwordCoreFinial);
        p[3] = Pose(lotusCore + new Vector3(0f, -1.52f, 0f), new Vector3(180f, 0f, 0f), new Vector3(1.12f, 1.18f, 1.12f), false, -0.2f, 0.12f, WardenMeshId.SwordCoreFinial);
        p[4] = Pose(lotusCore + new Vector3(0f, 0.95f, -0.85f), new Vector3(14f, 0f, -24f), new Vector3(0.95f, 1.05f, 0.95f), true, 0.6f, 0.14f, WardenMeshId.SwordCoreFinial);
        p[5] = Pose(lotusCore + new Vector3(0f, -0.95f, -0.85f), new Vector3(166f, 0f, 24f), new Vector3(0.95f, 1.05f, 0.95f), true, -0.6f, 0.16f, WardenMeshId.SwordCoreFinial);

        // 6..17 (12 blades): Horizontal 12-petal Blooming Lotus Mandala beneath the core!
        for (int i = 0; i < 12; i++)
        {
            float ang = (360f / 12f) * i;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 radialDir = new Vector3(Mathf.Sin(rad), 0.22f, Mathf.Cos(rad)).normalized;
            Vector3 pos = new Vector3(Mathf.Sin(rad) * 2.45f, 2.25f, Mathf.Cos(rad) * 2.45f);
            Quaternion petalRot = Quaternion.FromToRotation(Vector3.up, radialDir);
            int slotIdx = 6 + i;
            WardenMeshId meshId = ResolveSwordMeshForSlot(slotIdx);
            p[slotIdx] = Pose(pos, petalRot.eulerAngles, new Vector3(0.98f, 0.95f, 0.98f), true, 1.1f, 0.14f + (i * 0.03f), meshId);
        }

        // 18..27 (10 blades): Vertical Celestial Deity Halo fanning high behind the lotus core!
        Vector3 haloCenter = new Vector3(0f, 4.35f, -0.95f);
        for (int i = 0; i < 10; i++)
        {
            float ang = (360f / 10f) * i;
            float rad = ang * Mathf.Deg2Rad;
            int slotIdx = 18 + i;
            float r = 2.75f;
            if (slotIdx >= 24) { r = 3.05f; }
            Vector3 pos = haloCenter + new Vector3(Mathf.Sin(rad) * r, Mathf.Cos(rad) * r, 0f);
            WardenMeshId meshId = ResolveSwordMeshForSlot(slotIdx);
            p[slotIdx] = Pose(pos, new Vector3(0f, 0f, -ang), new Vector3(0.94f, 0.96f, 0.94f), true, -1.2f, 0.22f + (i * 0.03f), meshId);
        }
    }

    private static void PopulateFinalMeasure(WardenPlatePose[] p, out Vector3 corePos, out Vector3 coreScale)
    {
        // VIOLENT INWARD SWORD-CAGE CONTAINMENT: All 22 swords flip TIPS INWARD straining to pin down the exploding energy core!
        Vector3 cageCenter = new Vector3(0f, 3.95f, 0f);
        corePos = cageCenter;
        coreScale = new Vector3(1.18f, 1.18f, 1.18f);

        // Tightly clamped astrolabe rings & vertical finials bracing the destabilizing sphere
        p[0] = Pose(cageCenter, new Vector3(28f, 18f, 0f), new Vector3(1.08f, 1.08f, 1.08f), false, 0.5f, 0.04f, WardenMeshId.SwordRingArc);
        p[1] = Pose(cageCenter, new Vector3(-28f, 198f, 0f), new Vector3(1.08f, 1.08f, 1.08f), false, -0.5f, 0.06f, WardenMeshId.SwordRingArc);
        p[2] = Pose(cageCenter + new Vector3(0f, 2.02f, 0f), new Vector3(180f, 0f, 0f), new Vector3(1.15f, 1.25f, 1.15f), false, 0.4f, 0.08f, WardenMeshId.SwordCoreFinial);
        p[3] = Pose(cageCenter + new Vector3(0f, -2.02f, 0f), Vector3.zero, new Vector3(1.15f, 1.25f, 1.15f), false, -0.4f, 0.10f, WardenMeshId.SwordCoreFinial);
        p[4] = Pose(cageCenter + new Vector3(1.92f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(1.05f, 1.15f, 1.05f), false, 0.6f, 0.12f, WardenMeshId.SwordCoreFinial);
        p[5] = Pose(cageCenter + new Vector3(-1.92f, 0f, 0f), new Vector3(0f, 0f, -90f), new Vector3(1.05f, 1.15f, 1.05f), false, -0.6f, 0.14f, WardenMeshId.SwordCoreFinial);

        // 6..23 (18 Jade + Cyan blades): Spherical inward-pointing containment dome (clamped above floor!)
        int cageSwords = 18;
        float goldenAngle = 2.3999632f;
        for (int i = 0; i < cageSwords; i++)
        {
            float y = 0.88f - ((i + 0.5f) / cageSwords) * 1.56f;
            float rPlane = Mathf.Sqrt(Mathf.Max(0.04f, 1f - (y * y)));
            float theta = goldenAngle * i;
            Vector3 outwardDir = new Vector3(Mathf.Cos(theta) * rPlane, y, Mathf.Sin(theta) * rPlane).normalized;

            int plateIdx = 6 + i;
            WardenMeshId meshId = ResolveSwordMeshForSlot(plateIdx);
            Quaternion inwardRot = Quaternion.FromToRotation(Vector3.up, -outwardDir);
            float bias = 1.30f;
            if ((i % 2) == 1) { bias = -1.30f; }
            p[plateIdx] = Pose(cageCenter + (outwardDir * 2.52f), inwardRot.eulerAngles, new Vector3(1.02f, 1.04f, 1.02f), true, bias, 0.06f + (i * 0.022f), meshId);
        }

        // 24..27: 4 Sovereign Gold Greatswords anchoring the 4 cardinal diagonal corners of the Daoist seal!
        for (int g = 0; g < 4; g++)
        {
            float diagDeg = 45f + (g * 90f);
            float diagRad = diagDeg * Mathf.Deg2Rad;
            float elevY = 0.28f;
            if ((g % 2) == 1) { elevY = -0.18f; }
            Vector3 dir = new Vector3(Mathf.Cos(diagRad), elevY, Mathf.Sin(diagRad)).normalized;
            Quaternion inwardRot = Quaternion.FromToRotation(Vector3.up, -dir);
            float bias = 1.40f;
            if ((g % 2) == 1) { bias = -1.40f; }
            p[24 + g] = Pose(cageCenter + (dir * 2.86f), inwardRot.eulerAngles, new Vector3(1.08f, 1.08f, 1.08f), true, bias, 0.08f + (g * 0.04f), WardenMeshId.SwordJianGrand);
        }
    }

    private static void PopulateCoreCrownAssembly(WardenPlatePose[] p, Vector3 center, float scale)
    {
        Vector3 s = Vector3.one * scale;
        p[0] = Pose(center, new Vector3(24f, 18f, 12f), s, false, 0.35f, 0.04f, WardenMeshId.SwordRingArc);
        p[1] = Pose(center, new Vector3(-24f, 198f, -12f), s, false, -0.35f, 0.06f, WardenMeshId.SwordRingArc);
        p[2] = Pose(center + new Vector3(0f, 1.48f * scale, 0f), Vector3.zero, s, false, 0.20f, 0.08f, WardenMeshId.SwordCoreFinial);
        p[3] = Pose(center + new Vector3(0f, -1.48f * scale, 0f), new Vector3(180f, 0f, 0f), s, false, -0.20f, 0.10f, WardenMeshId.SwordCoreFinial);
        p[4] = Pose(center + new Vector3(-0.92f * scale, 0.62f * scale, 0.45f * scale), new Vector3(16f, -22f, 44f), s * 0.85f, false, -0.45f, 0.12f, WardenMeshId.SwordCoreFinial);
        p[5] = Pose(center + new Vector3(0.88f * scale, -0.68f * scale, -0.40f * scale), new Vector3(-14f, 26f, -138f), s * 0.78f, false, 0.45f, 0.14f, WardenMeshId.SwordCoreFinial);
    }

    private static WardenMeshId ResolveSwordMeshForSlot(int plateIndex)
    {
        if (plateIndex >= 24)
        {
            return WardenMeshId.SwordJianGrand;
        }

        if (plateIndex >= 16)
        {
            return WardenMeshId.SwordJianCrystal;
        }

        return WardenMeshId.SwordJianPrimary;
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
