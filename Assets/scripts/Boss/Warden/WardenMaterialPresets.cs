using UnityEngine;

public enum WardenMaterialPresetId
{
    LegacyCyan = 0,
    ImperialJade = 1,
    SmokedWhiteJade = 2,
    StylizedMatCapJade = 3,
    KintsugiObsidian = 4
}

public static class WardenMaterialPresets
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
    private static readonly int MottleColorId = Shader.PropertyToID("_MottleColor");
    private static readonly int SubsurfaceColorId = Shader.PropertyToID("_SubsurfaceColor");
    private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    private static readonly int CoreBleedColorId = Shader.PropertyToID("_CoreBleedColor");
    private static readonly int KintsugiColorId = Shader.PropertyToID("_KintsugiColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int CrystalAlphaId = Shader.PropertyToID("_CrystalAlpha");
    private static readonly int EdgeAlphaBoostId = Shader.PropertyToID("_EdgeAlphaBoost");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int ReflectionStrengthId = Shader.PropertyToID("_ReflectionStrength");
    private static readonly int FresnelPowerId = Shader.PropertyToID("_FresnelPower");
    private static readonly int FresnelStrengthId = Shader.PropertyToID("_FresnelStrength");
    private static readonly int SubsurfaceStrengthId = Shader.PropertyToID("_SubsurfaceStrength");
    private static readonly int MottleStrengthId = Shader.PropertyToID("_MottleStrength");
    private static readonly int MottleScaleId = Shader.PropertyToID("_MottleScale");
    private static readonly int FacetBlendId = Shader.PropertyToID("_FacetBlend");
    private static readonly int MicroBumpStrengthId = Shader.PropertyToID("_MicroBumpStrength");
    private static readonly int VerticalGroundStrengthId = Shader.PropertyToID("_VerticalGroundStrength");
    private static readonly int KintsugiWidthId = Shader.PropertyToID("_KintsugiWidth");
    private static readonly int KintsugiStrengthId = Shader.PropertyToID("_KintsugiStrength");
    private static readonly int MatCapStrengthId = Shader.PropertyToID("_MatCapStrength");
    private static readonly int CoreBleedStrengthId = Shader.PropertyToID("_CoreBleedStrength");
    private static readonly int CoreFalloffId = Shader.PropertyToID("_CoreFalloff");
    private static readonly int BreathSpeedId = Shader.PropertyToID("_BreathSpeed");
    private static readonly int BreathDepthId = Shader.PropertyToID("_BreathDepth");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public static int PresetCount { get { return 5; } }

    public static string GetDisplayName(WardenMaterialPresetId preset)
    {
        if (preset == WardenMaterialPresetId.ImperialJade) { return "1: Imperial Jade"; }
        if (preset == WardenMaterialPresetId.SmokedWhiteJade) { return "2: White Jade"; }
        if (preset == WardenMaterialPresetId.StylizedMatCapJade) { return "3: MatCap Jade"; }
        if (preset == WardenMaterialPresetId.KintsugiObsidian) { return "4: Kintsugi Stone"; }
        return "0: Legacy Cyan";
    }

    public static bool IsTrimPlateIndex(int index)
    {
        if (index == 2 || index == 14 || index == 19)
        {
            return true;
        }
        return false;
    }

    public static bool IsCorruptedCrystalPlateIndex(int index)
    {
        // Strictly: Left Arm (15..18) + tiny adjacent chest/shoulder corner (6, 8) + tiny separate patch on opposite right shin (22)!
        if (index == 6 || index == 8 || index == 15 || index == 16 || index == 17 || index == 18 || index == 22)
        {
            return true;
        }
        return false;
    }

    public static bool IsGuardianAccentPlateIndex(int index)
    {
        if (index == 4 || index == 5 || index == 7 || index == 9 || index == 11 || index == 23 || index == 26 || index == 27)
        {
            return true;
        }
        return false;
    }

    public static void ApplyCorruptedCyanCrystal(Material mat, bool isEnraged)
    {
        if (mat == null) { return; }

        Color baseCol = new Color(0.10f, 0.72f, 0.90f, 1f);
        Color deepCol = new Color(0.03f, 0.20f, 0.38f, 1f);
        Color mottleCol = new Color(0.46f, 0.94f, 1.00f, 1f);
        Color sssCol = new Color(0.42f, 0.98f, 1.00f, 1f);
        Color rimCol = new Color(0.88f, 1.00f, 1.00f, 1f);
        Color coreGlow = new Color(0.24f, 0.96f, 0.88f, 1f);
        float breathSpeed = 1.95f;
        float bleed = 0.85f;
        if (isEnraged == true)
        {
            baseCol = new Color(0.22f, 0.84f, 1.00f, 1f);
            coreGlow = new Color(0.76f, 0.36f, 1.00f, 1f);
            breathSpeed = 3.10f;
            bleed = 1.45f;
        }

        // Glossy translucent cyan palace crystal with zero wireframe lines & smooth MatCap + sky reflection!
        SetColors(mat, baseCol, deepCol, mottleCol, sssCol, rimCol, coreGlow, rimCol, new Color(0.03f, 0.14f, 0.20f, 1f));
        SetSurface(mat, 0.74f, 0.24f, 0.92f, 0.00f, 1.35f, 2.4f, 0.82f, 0.88f, 0.45f, 1.05f, 0.82f, 0.01f, 0.18f);
        SetDetails(mat, 0.90f, 0.00f, 0.44f, bleed, 0.70f, breathSpeed, 0.72f);
    }

    public static Color GetCoreLightColor(WardenMaterialPresetId preset, bool isEnraged)
    {
        if (preset == WardenMaterialPresetId.LegacyCyan)
        {
            if (isEnraged == true) { return new Color(0.84f, 0.42f, 1.00f, 1f); }
            return new Color(0.36f, 0.68f, 1.00f, 1f);
        }
        if (preset == WardenMaterialPresetId.SmokedWhiteJade)
        {
            if (isEnraged == true) { return new Color(1.00f, 0.66f, 0.16f, 1f); }
            return new Color(0.98f, 0.80f, 0.34f, 1f);
        }
        if (preset == WardenMaterialPresetId.StylizedMatCapJade)
        {
            if (isEnraged == true) { return new Color(0.36f, 1.00f, 0.64f, 1f); }
            return new Color(0.34f, 0.96f, 0.68f, 1f);
        }
        if (isEnraged == true) { return new Color(1.00f, 0.24f, 0.08f, 1f); }
        return new Color(1.00f, 0.42f, 0.14f, 1f);
    }

    public static void ApplyJadePreset(
        WardenMaterialPresetId preset,
        bool isEnraged,
        Material primaryMat,
        Material accentMat,
        Material trimMat,
        Material coreMat,
        Material trailMat)
    {
        if (preset == WardenMaterialPresetId.ImperialJade)
        {
            ApplyImperialJade(isEnraged, primaryMat, accentMat, trimMat, coreMat, trailMat);
            return;
        }
        if (preset == WardenMaterialPresetId.SmokedWhiteJade)
        {
            ApplySmokedWhiteJade(isEnraged, primaryMat, accentMat, trimMat, coreMat, trailMat);
            return;
        }
        if (preset == WardenMaterialPresetId.StylizedMatCapJade)
        {
            ApplyStylizedMatCapJade(isEnraged, primaryMat, accentMat, trimMat, coreMat, trailMat);
            return;
        }
        ApplyKintsugiObsidian(isEnraged, primaryMat, accentMat, trimMat, coreMat, trailMat);
    }

    private static void ApplyImperialJade(bool isEnraged, Material primary, Material accent, Material trim, Material core, Material trail)
    {
        Color coreGlow = new Color(1.00f, 0.26f, 0.09f, 1f);
        float breathSpeed = 1.65f;
        float coreBleed = 0.95f;
        if (isEnraged == true)
        {
            coreGlow = new Color(1.00f, 0.16f, 0.06f, 1f);
            breathSpeed = 2.85f;
            coreBleed = 1.60f;
        }

        // Primary: Polished translucent emerald-celadon imperial jade (glossy reflections + warm backlit edges)
        SetColors(primary, new Color(0.11f, 0.46f, 0.32f, 1f), new Color(0.02f, 0.12f, 0.09f, 1f),
            new Color(0.38f, 0.76f, 0.56f, 1f), new Color(0.34f, 0.92f, 0.54f, 1f),
            new Color(0.84f, 0.98f, 0.90f, 1f), coreGlow, new Color(0.92f, 0.75f, 0.38f, 1f), new Color(0.01f, 0.05f, 0.04f, 1f));
        SetSurface(primary, 0.80f, 0.18f, 0.82f, 0.00f, 1.05f, 3.1f, 0.65f, 0.92f, 0.52f, 0.90f, 0.72f, 0.04f, 0.38f);
        SetDetails(primary, 1.05f, 0.14f, 0.00f, coreBleed, 0.74f, breathSpeed, 0.65f);

        // Accent: Matte dark weathered terracotta-charcoal armor (rough low-shine contrast against glossy jade)
        SetColors(accent, new Color(0.24f, 0.17f, 0.15f, 1f), new Color(0.08f, 0.06f, 0.06f, 1f),
            new Color(0.34f, 0.24f, 0.20f, 1f), new Color(0.50f, 0.22f, 0.12f, 1f),
            new Color(0.68f, 0.58f, 0.50f, 1f), coreGlow, new Color(0.86f, 0.68f, 0.34f, 1f), new Color(0.01f, 0.01f, 0.01f, 1f));
        SetSurface(accent, 1.00f, 0.00f, 0.24f, 0.00f, 0.22f, 3.8f, 0.18f, 0.08f, 0.38f, 1.35f, 0.62f, 0.16f, 0.42f);
        SetDetails(accent, 1.00f, 0.06f, 0.00f, coreBleed * 0.75f, 0.82f, breathSpeed, 0.55f);

        ApplyImperialGoldTrim(trim, coreGlow, breathSpeed, isEnraged);
        ApplyCoreAndTrail(core, trail, coreGlow, new Color(0.52f, 0.94f, 0.72f, 0.82f), isEnraged);
    }

    private static void ApplySmokedWhiteJade(bool isEnraged, Material primary, Material accent, Material trim, Material core, Material trail)
    {
        Color coreGlow = new Color(1.00f, 0.72f, 0.20f, 1f);
        float breathSpeed = 1.50f;
        float coreBleed = 0.88f;
        if (isEnraged == true)
        {
            coreGlow = new Color(1.00f, 0.48f, 0.10f, 1f);
            breathSpeed = 2.65f;
            coreBleed = 1.50f;
        }

        // Primary: Mutton-fat pale celadon / white palace jade with crisp mirror sky reflection
        SetColors(primary, new Color(0.66f, 0.78f, 0.72f, 1f), new Color(0.18f, 0.26f, 0.25f, 1f),
            new Color(0.86f, 0.92f, 0.86f, 1f), new Color(0.92f, 0.96f, 0.82f, 1f),
            new Color(0.96f, 1.00f, 0.98f, 1f), coreGlow, new Color(0.96f, 0.80f, 0.42f, 1f), new Color(0.02f, 0.04f, 0.04f, 1f));
        SetSurface(primary, 0.82f, 0.18f, 0.88f, 0.00f, 1.35f, 2.8f, 0.75f, 0.80f, 0.44f, 0.85f, 0.76f, 0.03f, 0.34f);
        SetDetails(primary, 1.05f, 0.18f, 0.00f, coreBleed, 0.72f, breathSpeed, 0.60f);

        // Accent: Deep ink-obsidian slate (sharp ink-painting value contrast against white jade)
        SetColors(accent, new Color(0.10f, 0.13f, 0.16f, 1f), new Color(0.03f, 0.04f, 0.06f, 1f),
            new Color(0.18f, 0.22f, 0.26f, 1f), new Color(0.32f, 0.42f, 0.48f, 1f),
            new Color(0.72f, 0.82f, 0.88f, 1f), coreGlow, new Color(0.92f, 0.76f, 0.38f, 1f), new Color(0.00f, 0.00f, 0.01f, 1f));
        SetSurface(accent, 1.00f, 0.00f, 0.38f, 0.05f, 0.42f, 3.6f, 0.28f, 0.05f, 0.32f, 1.25f, 0.68f, 0.10f, 0.36f);
        SetDetails(accent, 1.00f, 0.10f, 0.00f, coreBleed * 0.70f, 0.80f, breathSpeed, 0.50f);

        ApplyImperialGoldTrim(trim, coreGlow, breathSpeed, isEnraged);
        ApplyCoreAndTrail(core, trail, coreGlow, new Color(0.94f, 0.88f, 0.64f, 0.82f), isEnraged);
    }

    private static void ApplyStylizedMatCapJade(bool isEnraged, Material primary, Material accent, Material trim, Material core, Material trail)
    {
        Color coreGlow = new Color(0.24f, 0.96f, 0.66f, 1f);
        Color eyeCoreGlow = coreGlow;
        float breathSpeed = 1.75f;
        float coreBleed = 0.82f;
        float coreFalloff = 0.84f;
        if (isEnraged == true)
        {
            // Keep jade chest crisp luminous emerald-gold (never muddy tan!) while eyes & halo burn fiery!
            coreGlow = new Color(0.36f, 1.00f, 0.62f, 1f);
            eyeCoreGlow = new Color(1.00f, 0.78f, 0.24f, 1f);
            breathSpeed = 2.95f;
            coreBleed = 1.08f;
            coreFalloff = 1.12f;
        }

        // Primary: Dense carved imperial porcelain-jade using studio MatCap dome (zero polygon wireframe lines!)
        SetColors(primary, new Color(0.10f, 0.50f, 0.35f, 1f), new Color(0.02f, 0.14f, 0.12f, 1f),
            new Color(0.36f, 0.80f, 0.60f, 1f), new Color(0.42f, 0.98f, 0.68f, 1f),
            new Color(0.86f, 1.00f, 0.92f, 1f), coreGlow, new Color(0.96f, 0.80f, 0.42f, 1f), new Color(0.02f, 0.06f, 0.05f, 1f));
        SetSurface(primary, 0.98f, 0.02f, 0.86f, 0.00f, 0.72f, 2.5f, 0.68f, 0.76f, 0.46f, 0.72f, 0.52f, 0.03f, 0.34f);
        SetDetails(primary, 1.00f, 0.00f, 0.64f, coreBleed, coreFalloff, breathSpeed, 0.62f);

        // Accent: Heavy dark weathered bronze-slate temple armor contrasting cleanly against bright carved jade
        SetColors(accent, new Color(0.14f, 0.16f, 0.18f, 1f), new Color(0.04f, 0.05f, 0.06f, 1f),
            new Color(0.22f, 0.25f, 0.26f, 1f), new Color(0.26f, 0.48f, 0.42f, 1f),
            new Color(0.70f, 0.84f, 0.78f, 1f), coreGlow, new Color(0.90f, 0.74f, 0.36f, 1f), new Color(0.00f, 0.01f, 0.01f, 1f));
        SetSurface(accent, 1.00f, 0.00f, 0.36f, 0.12f, 0.38f, 3.2f, 0.26f, 0.08f, 0.30f, 1.15f, 0.48f, 0.08f, 0.38f);
        SetDetails(accent, 0.95f, 0.00f, 0.46f, coreBleed * 0.55f, coreFalloff + 0.08f, breathSpeed, 0.48f);

        ApplyImperialGoldTrim(trim, eyeCoreGlow, breathSpeed, isEnraged);
        ApplyCoreAndTrail(core, trail, eyeCoreGlow, new Color(0.46f, 0.96f, 0.76f, 0.84f), isEnraged);
    }

    private static void ApplyKintsugiObsidian(bool isEnraged, Material primary, Material accent, Material trim, Material core, Material trail)
    {
        Color coreGlow = new Color(1.00f, 0.36f, 0.10f, 1f);
        float breathSpeed = 1.70f;
        float coreBleed = 1.35f;
        float seamBoost = 0.85f;
        if (isEnraged == true)
        {
            coreGlow = new Color(1.00f, 0.18f, 0.05f, 1f);
            breathSpeed = 2.95f;
            coreBleed = 2.05f;
            seamBoost = 1.35f;
        }

        // Primary: Heavy matte dark terracotta/obsidian armor plates with glowing kintsugi gold-cinnabar seams
        SetColors(primary, new Color(0.16f, 0.14f, 0.14f, 1f), new Color(0.05f, 0.04f, 0.05f, 1f),
            new Color(0.24f, 0.20f, 0.18f, 1f), new Color(0.60f, 0.28f, 0.12f, 1f),
            new Color(0.86f, 0.72f, 0.46f, 1f), coreGlow, new Color(0.98f, 0.78f, 0.34f, 1f), new Color(0.01f, 0.01f, 0.01f, 1f));
        SetSurface(primary, 1.00f, 0.00f, 0.28f, 0.04f, 0.30f, 3.4f, 0.25f, 0.12f, 0.40f, 1.25f, 0.68f, 0.18f, 0.44f);
        SetDetails(primary, 1.35f, seamBoost, 0.00f, coreBleed, 0.68f, breathSpeed, 0.75f);

        // Accent: Glossy polished imperial jade armor crests contrasting sharply against matte dark stone
        SetColors(accent, new Color(0.10f, 0.50f, 0.34f, 1f), new Color(0.02f, 0.14f, 0.10f, 1f),
            new Color(0.36f, 0.80f, 0.58f, 1f), new Color(0.36f, 0.94f, 0.56f, 1f),
            new Color(0.86f, 1.00f, 0.92f, 1f), coreGlow, new Color(0.96f, 0.78f, 0.38f, 1f), new Color(0.02f, 0.06f, 0.04f, 1f));
        SetSurface(accent, 0.92f, 0.08f, 0.86f, 0.00f, 1.15f, 2.9f, 0.72f, 0.90f, 0.50f, 0.95f, 0.74f, 0.03f, 0.30f);
        SetDetails(accent, 1.15f, seamBoost * 0.55f, 0.00f, coreBleed * 0.85f, 0.76f, breathSpeed, 0.65f);

        ApplyImperialGoldTrim(trim, coreGlow, breathSpeed, isEnraged);
        ApplyCoreAndTrail(core, trail, coreGlow, new Color(0.98f, 0.64f, 0.24f, 0.86f), isEnraged);
    }

    private static void ApplyImperialGoldTrim(Material trim, Color coreGlow, float breathSpeed, bool isEnraged)
    {
        if (trim == null) { return; }

        SetColors(trim, new Color(0.86f, 0.70f, 0.34f, 1f), new Color(0.34f, 0.24f, 0.10f, 1f),
            new Color(0.96f, 0.84f, 0.50f, 1f), new Color(0.98f, 0.80f, 0.42f, 1f),
            new Color(1.00f, 0.94f, 0.74f, 1f), coreGlow, new Color(1.00f, 0.88f, 0.54f, 1f), new Color(0.04f, 0.03f, 0.01f, 1f));
        SetSurface(trim, 1.00f, 0.00f, 0.78f, 0.86f, 1.20f, 2.6f, 0.45f, 0.15f, 0.26f, 1.10f, 0.55f, 0.04f, 0.20f);
        float bleed = 0.55f;
        if (isEnraged == true) { bleed = 1.05f; }
        SetDetails(trim, 0.90f, 0.12f, 0.00f, bleed, 0.85f, breathSpeed, 0.45f);
    }

    private static void ApplyCoreAndTrail(Material core, Material trail, Color coreGlow, Color trailColor, bool isEnraged)
    {
        if (core != null)
        {
            float emBoost = 0.72f;
            if (isEnraged == true) { emBoost = 1.25f; }
            Color deepJewel = new Color(coreGlow.r * 0.42f, coreGlow.g * 0.62f, coreGlow.b * 0.58f, 1f);
            if (core.HasProperty(BaseColorId) == true) { core.SetColor(BaseColorId, deepJewel); }
            if (core.HasProperty(ColorId) == true) { core.SetColor(ColorId, deepJewel); }
            if (core.HasProperty(SmoothnessId) == true) { core.SetFloat(SmoothnessId, 0.92f); }
            if (core.HasProperty(MetallicId) == true) { core.SetFloat(MetallicId, 0.25f); }
            if (core.HasProperty(EmissionColorId) == true) { core.SetColor(EmissionColorId, coreGlow * emBoost); }
        }
        if (trail != null)
        {
            if (trail.HasProperty(BaseColorId) == true) { trail.SetColor(BaseColorId, trailColor); }
            if (trail.HasProperty(ColorId) == true) { trail.SetColor(ColorId, trailColor); }
        }
    }

    private static void SetColors(Material mat, Color baseCol, Color deepCol, Color mottleCol, Color sssCol, Color rimCol, Color coreBleedCol, Color kintsugiCol, Color emissionCol)
    {
        if (mat == null) { return; }
        mat.SetColor(BaseColorId, baseCol);
        mat.SetColor(DeepColorId, deepCol);
        mat.SetColor(MottleColorId, mottleCol);
        mat.SetColor(SubsurfaceColorId, sssCol);
        mat.SetColor(RimColorId, rimCol);
        mat.SetColor(CoreBleedColorId, coreBleedCol);
        mat.SetColor(KintsugiColorId, kintsugiCol);
        mat.SetColor(EmissionColorId, emissionCol);
    }

    private static void SetSurface(Material mat, float alpha, float edgeAlphaBoost, float smoothness, float metallic, float reflectionStrength, float fresnelPower, float fresnelStrength, float sssStrength, float mottleStrength, float mottleScale, float facetBlend, float microBump, float groundStrength)
    {
        if (mat == null) { return; }
        mat.SetFloat(CrystalAlphaId, alpha);
        mat.SetFloat(EdgeAlphaBoostId, edgeAlphaBoost);
        mat.SetFloat(SmoothnessId, smoothness);
        mat.SetFloat(MetallicId, metallic);
        mat.SetFloat(ReflectionStrengthId, reflectionStrength);
        mat.SetFloat(FresnelPowerId, fresnelPower);
        mat.SetFloat(FresnelStrengthId, fresnelStrength);
        mat.SetFloat(SubsurfaceStrengthId, sssStrength);
        mat.SetFloat(MottleStrengthId, mottleStrength);
        mat.SetFloat(MottleScaleId, mottleScale);
        mat.SetFloat(FacetBlendId, facetBlend);
        mat.SetFloat(MicroBumpStrengthId, microBump);
        mat.SetFloat(VerticalGroundStrengthId, groundStrength);
    }

    private static void SetDetails(Material mat, float kintsugiWidth, float kintsugiStrength, float matCapStrength, float coreBleedStrength, float coreFalloff, float breathSpeed, float breathDepth)
    {
        if (mat == null) { return; }
        mat.SetFloat(KintsugiWidthId, kintsugiWidth);
        mat.SetFloat(KintsugiStrengthId, kintsugiStrength);
        mat.SetFloat(MatCapStrengthId, matCapStrength);
        mat.SetFloat(CoreBleedStrengthId, coreBleedStrength);
        mat.SetFloat(CoreFalloffId, coreFalloff);
        mat.SetFloat(BreathSpeedId, breathSpeed);
        mat.SetFloat(BreathDepthId, breathDepth);
    }
}
