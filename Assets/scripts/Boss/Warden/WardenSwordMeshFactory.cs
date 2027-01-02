using UnityEngine;

public static class WardenSwordMeshFactory
{
    public static void PopulateSwordArrayMeshes(Mesh[] meshes)
    {
        if (meshes == null)
        {
            return;
        }

        // Core celestial relic orb (large star-cut octagonal crystal)
        meshes[(int)WardenMeshId.PrismCore] = BuildCelestialRelicOrb("Warden_SwordCoreOrb");

        // Wuxia Jian swords & gold astrolabe components
        meshes[(int)WardenMeshId.SwordJianPrimary] = BuildWuxiaJian("Warden_JianJade", 2.28f, 0.24f, 0.085f, 0.48f);
        meshes[(int)WardenMeshId.SwordJianCrystal] = BuildWuxiaJian("Warden_JianCrystal", 2.52f, 0.19f, 0.075f, 0.40f);
        meshes[(int)WardenMeshId.SwordJianGrand] = BuildWuxiaJian("Warden_JianGrandGold", 3.05f, 0.32f, 0.115f, 0.68f);
        meshes[(int)WardenMeshId.SwordRingArc] = BuildAstrolabeArc("Warden_AstrolabeArc", 1.62f, 152f, 10, 0.15f, 0.11f);
        meshes[(int)WardenMeshId.SwordCoreFinial] = BuildLotusFinial("Warden_LotusFinial");

        // Populate base body slots safely in case any default reference inspects slot 0..15
        meshes[(int)WardenMeshId.CrownHelm] = meshes[(int)WardenMeshId.SwordRingArc];
        meshes[(int)WardenMeshId.CrownSpire] = meshes[(int)WardenMeshId.SwordCoreFinial];
        meshes[(int)WardenMeshId.CrownCrest] = meshes[(int)WardenMeshId.SwordJianGrand];
        meshes[(int)WardenMeshId.TorsoRightHalf] = meshes[(int)WardenMeshId.SwordJianPrimary];
        meshes[(int)WardenMeshId.TorsoLeftHalf] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.PelvisBlock] = meshes[(int)WardenMeshId.SwordCoreFinial];
        meshes[(int)WardenMeshId.BackCrystalSpike] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.PauldronCap] = meshes[(int)WardenMeshId.SwordJianPrimary];
        meshes[(int)WardenMeshId.UpperArmBlock] = meshes[(int)WardenMeshId.SwordJianPrimary];
        meshes[(int)WardenMeshId.ForearmBlade] = meshes[(int)WardenMeshId.SwordJianPrimary];
        meshes[(int)WardenMeshId.HandClaw] = meshes[(int)WardenMeshId.SwordJianGrand];
        meshes[(int)WardenMeshId.ThighBlock] = meshes[(int)WardenMeshId.SwordJianPrimary];
        meshes[(int)WardenMeshId.ShinGreave] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.FootPoint] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.AccentSplinter] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.LeftPauldronCap] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.LeftForearmBlade] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.GlaiveHandBlade] = meshes[(int)WardenMeshId.SwordJianGrand];
        meshes[(int)WardenMeshId.LeftUpperArmCrystal] = meshes[(int)WardenMeshId.SwordJianCrystal];
        meshes[(int)WardenMeshId.LeftCrystalClaw] = meshes[(int)WardenMeshId.SwordJianCrystal];
    }

    public static bool IsGoldTrimSlot(int plateIndex)
    {
        if (plateIndex == 0 || plateIndex == 1)
        {
            return true;
        }

        if (plateIndex >= 24 && plateIndex <= 27)
        {
            return true;
        }

        return false;
    }

    public static bool IsCorruptedCrystalSlot(int plateIndex)
    {
        if (plateIndex == 4 || plateIndex == 5)
        {
            return true;
        }

        if (plateIndex >= 16 && plateIndex <= 23)
        {
            return true;
        }

        return false;
    }

    private static Mesh BuildWuxiaJian(string name, float totalLength, float bladeWidth, float bladeThickness, float guardSpan)
    {
        // Orientation: +Y points toward the RAZOR SWORD TIP, -Y toward the pommel!
        float bladeLen = totalLength * 0.78f;
        float hiltLen = totalLength * 0.22f;
        float guardY = -(totalLength * 0.28f);

        // 1. Crisp 4-sided diamond cross-section Jian blade with leaf taper to a needle tip
        Vector3[] bladeCenters = new Vector3[]
        {
            new Vector3(0f, guardY + 0.04f, 0f),
            new Vector3(0f, guardY + (bladeLen * 0.24f), 0f),
            new Vector3(0f, guardY + (bladeLen * 0.68f), 0f),
            new Vector3(0f, guardY + (bladeLen * 0.88f), 0f),
            new Vector3(0f, guardY + bladeLen, 0f)
        };
        Vector2[] bladeRadii = new Vector2[]
        {
            new Vector2(bladeWidth * 0.54f, bladeThickness * 0.62f),
            new Vector2(bladeWidth * 0.48f, bladeThickness * 0.52f),
            new Vector2(bladeWidth * 0.42f, bladeThickness * 0.44f),
            new Vector2(bladeWidth * 0.26f, bladeThickness * 0.30f),
            new Vector2(0.008f, 0.008f)
        };
        Mesh blade = WardenMeshMath.BuildLoftedCrystal(name + "_Blade", bladeCenters, bladeRadii, 4);

        // 2. Classic Daoist upturned winged crossguard (central collar + left/right swept wings)
        Mesh guardCenter = WardenMeshMath.BuildBeveledSlab(name + "_GuardCore", guardSpan * 0.46f, 0.14f, bladeThickness * 1.95f, 0.03f);
        Mesh guardWingR = WardenMeshMath.BuildTaperedSpike(name + "_GuardR", bladeThickness * 0.78f, bladeThickness * 0.82f, guardSpan * 0.52f, 0.06f);
        Mesh guardWingL = WardenMeshMath.BuildTaperedSpike(name + "_GuardL", bladeThickness * 0.78f, bladeThickness * 0.82f, guardSpan * 0.52f, -0.06f);

        // 3. Cylindrical/octagonal hilt grip + beveled lotus pommel
        Vector3[] gripCenters = new Vector3[]
        {
            new Vector3(0f, guardY - hiltLen, 0f),
            new Vector3(0f, guardY - (hiltLen * 0.5f), 0f),
            new Vector3(0f, guardY - 0.03f, 0f)
        };
        Vector2[] gripRadii = new Vector2[]
        {
            new Vector2(bladeThickness * 0.62f, bladeThickness * 0.54f),
            new Vector2(bladeThickness * 0.54f, bladeThickness * 0.48f),
            new Vector2(bladeThickness * 0.64f, bladeThickness * 0.56f)
        };
        Mesh grip = WardenMeshMath.BuildLoftedCrystal(name + "_Grip", gripCenters, gripRadii, 6);
        Mesh pommel = WardenMeshMath.BuildTaperedSpike(name + "_Pommel", bladeThickness * 1.05f, bladeThickness * 0.92f, 0.22f, 0f);

        Mesh[] parts = new Mesh[] { blade, guardCenter, guardWingR, guardWingL, grip, pommel };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(0f, guardY, 0f), Quaternion.identity, Vector3.one),
            Matrix4x4.TRS(new Vector3(guardSpan * 0.30f, guardY + 0.05f, 0f), Quaternion.Euler(0f, 0f, -68f), Vector3.one),
            Matrix4x4.TRS(new Vector3(-guardSpan * 0.30f, guardY + 0.05f, 0f), Quaternion.Euler(0f, 0f, 68f), Vector3.one),
            Matrix4x4.identity,
            Matrix4x4.TRS(new Vector3(0f, guardY - hiltLen - 0.06f, 0f), Quaternion.Euler(180f, 0f, 0f), Vector3.one)
        };

        Mesh combined = WardenMeshMath.CombineSubMeshes(name, parts, xforms);
        DisposeTempMeshes(parts);
        return combined;
    }

    private static Mesh BuildAstrolabeArc(string name, float radius, float arcDegrees, int segments, float radialWidth, float thickness)
    {
        int totalParts = segments + 2;
        Mesh[] parts = new Mesh[totalParts];
        Matrix4x4[] xforms = new Matrix4x4[totalParts];

        float halfArc = arcDegrees * 0.5f;
        float stepDeg = arcDegrees / segments;
        float segChord = (2f * radius * Mathf.Sin((stepDeg * 0.5f) * Mathf.Deg2Rad)) * 1.12f;

        for (int i = 0; i < segments; i++)
        {
            float midDeg = -halfArc + ((i + 0.5f) * stepDeg);
            float midRad = midDeg * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Sin(midRad) * radius, Mathf.Cos(midRad) * radius, 0f);
            Quaternion rot = Quaternion.Euler(0f, 0f, -midDeg);

            parts[i] = WardenMeshMath.BuildBeveledSlab(name + "_Seg" + i.ToString(), segChord, radialWidth, thickness, 0.025f);
            xforms[i] = Matrix4x4.TRS(pos, rot, Vector3.one);
        }

        // Crisp pointed Daoist cloud-finials at both ends of the arc
        float leftRad = (-halfArc - 4f) * Mathf.Deg2Rad;
        Vector3 leftPos = new Vector3(Mathf.Sin(leftRad) * radius, Mathf.Cos(leftRad) * radius, 0f);
        parts[segments] = WardenMeshMath.BuildTaperedSpike(name + "_EndL", radialWidth * 0.65f, thickness * 0.65f, 0.42f, 0f);
        xforms[segments] = Matrix4x4.TRS(leftPos, Quaternion.Euler(0f, 0f, halfArc + 94f), Vector3.one);

        float rightRad = (halfArc + 4f) * Mathf.Deg2Rad;
        Vector3 rightPos = new Vector3(Mathf.Sin(rightRad) * radius, Mathf.Cos(rightRad) * radius, 0f);
        parts[segments + 1] = WardenMeshMath.BuildTaperedSpike(name + "_EndR", radialWidth * 0.65f, thickness * 0.65f, 0.42f, 0f);
        xforms[segments + 1] = Matrix4x4.TRS(rightPos, Quaternion.Euler(0f, 0f, -halfArc - 94f), Vector3.one);

        Mesh combined = WardenMeshMath.CombineSubMeshes(name, parts, xforms);
        DisposeTempMeshes(parts);
        return combined;
    }

    private static Mesh BuildLotusFinial(string name)
    {
        // Sculpted imperial jade relic crown / spire anchoring top & bottom of the Celestial Orb
        Mesh centerSpire = WardenMeshMath.BuildTaperedSpike(name + "_Main", 0.30f, 0.24f, 1.05f, 0f);
        Mesh wingL = WardenMeshMath.BuildTaperedSpike(name + "_WingL", 0.16f, 0.14f, 0.68f, -0.08f);
        Mesh wingR = WardenMeshMath.BuildTaperedSpike(name + "_WingR", 0.16f, 0.14f, 0.68f, 0.08f);
        Mesh collar = WardenMeshMath.BuildBeveledSlab(name + "_Collar", 0.64f, 0.16f, 0.42f, 0.035f);

        Mesh[] parts = new Mesh[] { centerSpire, wingL, wingR, collar };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.TRS(new Vector3(0f, 0.22f, 0f), Quaternion.identity, Vector3.one),
            Matrix4x4.TRS(new Vector3(-0.34f, 0.02f, 0f), Quaternion.Euler(0f, 0f, 34f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0.34f, 0.02f, 0f), Quaternion.Euler(0f, 0f, -34f), Vector3.one),
            Matrix4x4.TRS(new Vector3(0f, -0.26f, 0f), Quaternion.identity, Vector3.one)
        };

        Mesh combined = WardenMeshMath.CombineSubMeshes(name, parts, xforms);
        DisposeTempMeshes(parts);
        return combined;
    }

    private static Mesh BuildCelestialRelicOrb(string name)
    {
        // Sculpted jewel-cut celestial relic: crisp 8-sided bipyramid crystal encircled by equatorial facet ribs
        Vector3[] centers = new Vector3[]
        {
            new Vector3(0f, -1.04f, 0f),
            new Vector3(0f, -0.52f, 0f),
            new Vector3(0f, -0.14f, 0f),
            new Vector3(0f, 0.14f, 0f),
            new Vector3(0f, 0.52f, 0f),
            new Vector3(0f, 1.04f, 0f)
        };
        Vector2[] radii = new Vector2[]
        {
            new Vector2(0.02f, 0.02f),
            new Vector2(0.50f, 0.50f),
            new Vector2(0.76f, 0.76f),
            new Vector2(0.76f, 0.76f),
            new Vector2(0.50f, 0.50f),
            new Vector2(0.02f, 0.02f)
        };
        Mesh jewel = WardenMeshMath.BuildLoftedCrystal(name + "_Jewel", centers, radii, 8);
        Mesh collar = WardenMeshMath.BuildBeveledSlab(name + "_EquatorialFacet", 1.56f, 0.16f, 1.56f, 0.06f);
        Mesh[] parts = new Mesh[] { jewel, collar };
        Matrix4x4[] xforms = new Matrix4x4[]
        {
            Matrix4x4.identity,
            Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 22.5f, 0f), Vector3.one)
        };
        Mesh combined = WardenMeshMath.CombineSubMeshes(name, parts, xforms);
        DisposeTempMeshes(parts);
        return combined;
    }

    private static void DisposeTempMeshes(Mesh[] meshes)
    {
        for (int i = 0; i < meshes.Length; i++)
        {
            if (meshes[i] != null)
            {
                if (Application.isPlaying == true)
                {
                    Object.Destroy(meshes[i]);
                }
                else
                {
                    Object.DestroyImmediate(meshes[i]);
                }
            }
        }
    }
}
