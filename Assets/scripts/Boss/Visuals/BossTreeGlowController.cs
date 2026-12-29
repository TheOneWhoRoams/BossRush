using UnityEngine;

public class BossTreeGlowController
{
    private const float CoreCritFlashDuration = 0.24f;
    private const float TrunkHitFlashDuration = 0.14f;

    private readonly BossTreeGlowMaterialSlot _coreSlot = new BossTreeGlowMaterialSlot();
    private readonly BossTreeGlowMaterialSlot _coreHaloSlot = new BossTreeGlowMaterialSlot();
    private readonly BossTreeGlowMaterialSlot _barkGlowSlot = new BossTreeGlowMaterialSlot();
    private readonly BossTreeGlowMaterialSlot _veinSlot = new BossTreeGlowMaterialSlot();
    private readonly BossTreeCoreBeaconRig _beaconRig = new BossTreeCoreBeaconRig();

    private float _exposureBlend;
    private float _coreCritFlashTimer;
    private float _trunkHitFlashTimer;

    public void Initialize()
    {
        _exposureBlend = 0f;
        _coreCritFlashTimer = 0f;
        _trunkHitFlashTimer = 0f;
    }

    public void InitializeCoreMaterial(Renderer[] coreRenderers)
    {
        _coreSlot.Initialize(coreRenderers, "_CoreRuntime");
    }

    public void InitializeCoreHaloMaterial(Renderer[] coreHaloRenderers)
    {
        _coreHaloSlot.Initialize(coreHaloRenderers, "_CoreHaloRuntime");
    }

    public void InitializeBarkGlowMaterial(Renderer[] barkGlowRenderers)
    {
        _barkGlowSlot.Initialize(barkGlowRenderers, "_BarkGlowRuntime");
    }

    public void InitializeVeinMaterial(Renderer[] veinRenderers)
    {
        _veinSlot.Initialize(veinRenderers, "_VeinRuntime");
    }

    public void InitializeCoreAuraLight(Transform corePivot, float initialDayIntensity, float coreLightRange)
    {
        _beaconRig.InitializeCoreAuraLight(corePivot, initialDayIntensity, coreLightRange);
    }

    public void InitializeCoreAuraSpheres(Transform corePivot)
    {
        _beaconRig.InitializeCoreAuraSpheres(corePivot);
    }

    public void Dispose()
    {
        _coreSlot.Dispose();
        _coreHaloSlot.Dispose();
        _barkGlowSlot.Dispose();
        _veinSlot.Dispose();
        _beaconRig.Dispose();
    }

    public void TriggerCoreCritFlash()
    {
        _coreCritFlashTimer = CoreCritFlashDuration;
    }

    public void TriggerTrunkHitFlash()
    {
        _trunkHitFlashTimer = TrunkHitFlashDuration;
    }

    public void UpdateGlows(
        float dt,
        float elapsedIdleTime,
        bool isCoreExposed,
        float phase2Blend,
        float pulseArc,
        bool isCoreSquashing,
        Transform corePivot,
        Vector3 coreRestScale,
        Renderer[] coreEnergyRenderers,
        Renderer[] coreHaloRenderers,
        Renderer[] barkGlowRenderers,
        Renderer[] rootVeinRenderers,
        Color coreShieldedColor,
        Color coreExposedColor,
        Color phase2CoreAccentColor,
        float coreShieldedEmission,
        float coreExposedEmission,
        float phase2CoreEmissionMultiplier,
        Color phase1BarkGlowColor,
        Color phase2BarkGlowColor,
        Color phase1RootVeinColor,
        Color phase2RootVeinColor,
        float coreLightDayIntensity,
        float coreLightEclipseIntensity,
        float coreLightRange)
    {
        float targetExposure = 0f;
        if (isCoreExposed == true)
        {
            targetExposure = 1f;
        }

        _exposureBlend = Mathf.MoveTowards(_exposureBlend, targetExposure, dt * 5f);

        float pulseFreq = Mathf.Lerp(2.0f, 7.5f, _exposureBlend) + (phase2Blend * 5.0f);
        float pulse = 0.5f + (0.5f * Mathf.Sin(elapsedIdleTime * pulseFreq));
        float beatWave = Mathf.Pow(pulse, 1.35f);
        float safeP2Mult = Mathf.Max(0.1f, phase2CoreEmissionMultiplier);

        float critFlashFactor = StepCritFlashTimer(dt);
        float trunkHitFactor = StepTrunkHitFlashTimer(dt);
        if (critFlashFactor > 0f && corePivot != null && isCoreSquashing == false)
        {
            float popScale = 1f + (critFlashFactor * 0.32f);
            corePivot.localScale = coreRestScale * popScale;
        }

        UpdateCoreRenderers(
            coreEnergyRenderers,
            phase2Blend,
            pulseArc,
            pulse,
            critFlashFactor,
            coreShieldedColor,
            coreExposedColor,
            coreShieldedEmission,
            coreExposedEmission,
            safeP2Mult
        );

        UpdateCoreHaloRenderers(coreHaloRenderers, phase2Blend, pulseArc, pulse, critFlashFactor, safeP2Mult);
        UpdateBarkGlowRenderers(barkGlowRenderers, phase2Blend, pulseArc, pulse, critFlashFactor, trunkHitFactor, phase1BarkGlowColor);
        UpdateRootVeinRenderers(rootVeinRenderers, phase2Blend, pulseArc, pulse, trunkHitFactor);

        _beaconRig.UpdateCoreAuraLight(
            corePivot,
            _exposureBlend,
            phase2Blend,
            pulseArc,
            pulse,
            beatWave,
            critFlashFactor,
            coreLightDayIntensity,
            coreLightEclipseIntensity,
            coreLightRange
        );

        _beaconRig.UpdateCoreAuraSpheres(
            corePivot,
            _exposureBlend,
            phase2Blend,
            pulseArc,
            pulse,
            beatWave,
            critFlashFactor,
            safeP2Mult
        );
    }

    private float StepCritFlashTimer(float dt)
    {
        if (_coreCritFlashTimer <= 0f)
        {
            return 0f;
        }

        _coreCritFlashTimer = _coreCritFlashTimer - dt;
        if (_coreCritFlashTimer < 0f)
        {
            _coreCritFlashTimer = 0f;
        }

        return Mathf.Clamp01(_coreCritFlashTimer / CoreCritFlashDuration);
    }

    private float StepTrunkHitFlashTimer(float dt)
    {
        if (_trunkHitFlashTimer <= 0f)
        {
            return 0f;
        }

        _trunkHitFlashTimer = _trunkHitFlashTimer - dt;
        if (_trunkHitFlashTimer < 0f)
        {
            _trunkHitFlashTimer = 0f;
        }

        return Mathf.Clamp01(_trunkHitFlashTimer / TrunkHitFlashDuration);
    }

    private void UpdateCoreRenderers(
        Renderer[] coreEnergyRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float critFlashFactor,
        Color coreShieldedColor,
        Color coreExposedColor,
        float coreShieldedEmission,
        float coreExposedEmission,
        float safeP2Mult)
    {
        if (_coreSlot.IsInitialized == false)
        {
            InitializeCoreMaterial(coreEnergyRenderers);
        }
        if (_coreSlot.IsInitialized == false)
        {
            return;
        }

        Color p1ExposedCol = Color.Lerp(coreExposedColor, new Color(0.72f, 0.98f, 1.0f, 1f), 0.30f);
        Color p1Color = Color.Lerp(coreShieldedColor, p1ExposedCol, _exposureBlend);

        // Keep green and blue low in Phase 2 so ACES tonemapping renders rich corrupted crimson/scarlet
        Color p2DeepCrimson = new Color(0.96f, 0.04f, 0.07f, 1f);
        Color p2HotScarlet = new Color(1.00f, 0.12f, 0.09f, 1f);
        Color p2ShieldedCol = Color.Lerp(p2DeepCrimson, p2HotScarlet, pulse * 0.55f);
        Color p2ExposedCol = Color.Lerp(p2HotScarlet, new Color(1.00f, 0.22f, 0.12f, 1f), 0.45f + (0.35f * pulse));
        Color p2Color = Color.Lerp(p2ShieldedCol, p2ExposedCol, _exposureBlend);

        Color finalCoreColor = Color.Lerp(p1Color, p2Color, phase2Blend);
        if (critFlashFactor > 0f)
        {
            finalCoreColor = Color.Lerp(finalCoreColor, new Color(1.00f, 0.78f, 0.58f, 1f), critFlashFactor * 0.75f);
        }

        float p1ShieldedEmit = (coreShieldedEmission * 1.55f) * Mathf.Lerp(0.86f, 1.15f, pulse);
        float p1ExposedEmit = (coreExposedEmission * 1.31f) * Mathf.Lerp(0.87f, 1.13f, pulse);
        float p1Emission = Mathf.Lerp(p1ShieldedEmit, p1ExposedEmit, _exposureBlend);

        float p2ShieldedEmit = Mathf.Lerp(5.80f, 8.20f, pulse) * safeP2Mult;
        float p2ExposedEmit = Mathf.Lerp(8.80f, 11.40f, pulse) * safeP2Mult;
        float p2Emission = Mathf.Lerp(p2ShieldedEmit, p2ExposedEmit, _exposureBlend);

        float finalEmission = Mathf.Lerp(p1Emission, p2Emission, phase2Blend)
            + (pulseArc * 2.4f)
            + (critFlashFactor * Mathf.Lerp(5.2f, 4.0f, _exposureBlend));

        _coreSlot.ApplyColors(finalCoreColor, finalCoreColor * finalEmission);
    }

    private void UpdateCoreHaloRenderers(
        Renderer[] coreHaloRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float critFlashFactor,
        float safeP2Mult)
    {
        if (_coreHaloSlot.IsInitialized == false)
        {
            InitializeCoreHaloMaterial(coreHaloRenderers);
        }
        if (_coreHaloSlot.IsInitialized == false)
        {
            return;
        }

        Color p1HaloTint = new Color(0.66f, 0.05f, 0.08f, 1f);
        Color p2HaloTint = Color.Lerp(new Color(0.98f, 0.04f, 0.06f, 1f), new Color(1.00f, 0.14f, 0.10f, 1f), (_exposureBlend * 0.45f) + (pulse * 0.25f));
        Color finalTint = Color.Lerp(p1HaloTint, p2HaloTint, phase2Blend);

        float p1Emission = Mathf.Lerp(0.60f, 1.00f, pulse) + (_exposureBlend * 0.45f);
        float p2Emission = (Mathf.Lerp(5.50f, 8.00f, pulse) * safeP2Mult) + (_exposureBlend * 1.80f);
        float finalEmission = Mathf.Lerp(p1Emission, p2Emission, phase2Blend) + (pulseArc * 2.2f) + (critFlashFactor * 3.5f);

        Color finalBase = Color.Lerp(new Color(0.32f, 0.03f, 0.04f, 1f), new Color(0.86f, 0.05f, 0.07f, 1f), phase2Blend);
        _coreHaloSlot.ApplyColors(finalBase, finalTint * finalEmission);
    }

    private void UpdateBarkGlowRenderers(
        Renderer[] barkGlowRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float critFlashFactor,
        float trunkHitFactor,
        Color phase1BarkGlowColor)
    {
        if (_barkGlowSlot.IsInitialized == false)
        {
            InitializeBarkGlowMaterial(barkGlowRenderers);
        }
        if (_barkGlowSlot.IsInitialized == false)
        {
            return;
        }

        Color p2Ember = new Color(0.96f, 0.06f, 0.08f, 1f);
        Color barkGlowColor = Color.Lerp(phase1BarkGlowColor, p2Ember, phase2Blend);
        if (trunkHitFactor > 0f)
        {
            barkGlowColor = Color.Lerp(barkGlowColor, new Color(1.0f, 0.90f, 0.68f, 1f), trunkHitFactor * 0.72f);
        }

        float p1Emission = Mathf.Lerp(1.60f, 2.20f, pulse) + (_exposureBlend * 0.65f);
        float p2Emission = Mathf.Lerp(4.20f, 5.60f, pulse) + (pulseArc * 2.2f) + (critFlashFactor * 1.8f);
        float finalEmission = Mathf.Lerp(p1Emission, p2Emission, phase2Blend) + (trunkHitFactor * 2.4f);

        _barkGlowSlot.ApplyColors(barkGlowColor, barkGlowColor * finalEmission);
    }

    private void UpdateRootVeinRenderers(
        Renderer[] rootVeinRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float trunkHitFactor)
    {
        if (_veinSlot.IsInitialized == false)
        {
            InitializeVeinMaterial(rootVeinRenderers);
        }
        if (_veinSlot.IsInitialized == false)
        {
            return;
        }

        Color dayTint = new Color(0.48f, 0.03f, 0.05f, 1f);
        Color eclipseTint = new Color(0.96f, 0.04f, 0.06f, 1f);
        Color finalTint = Color.Lerp(dayTint, eclipseTint, phase2Blend);
        if (trunkHitFactor > 0f)
        {
            finalTint = Color.Lerp(finalTint, new Color(1.0f, 0.82f, 0.56f, 1f), trunkHitFactor * 0.55f);
        }

        float dayEmission = Mathf.Lerp(0.20f, 0.34f, pulse);
        float eclipseEmission = Mathf.Lerp(2.50f, 3.70f, pulse) + (pulseArc * 1.8f);
        float finalEmission = Mathf.Lerp(dayEmission, eclipseEmission, phase2Blend) + (trunkHitFactor * 1.8f);

        Color dayBase = new Color(0.24f, 0.03f, 0.04f, 1f);
        Color eclipseBase = new Color(0.56f, 0.04f, 0.05f, 1f);
        Color finalBase = Color.Lerp(dayBase, eclipseBase, phase2Blend);

        _veinSlot.ApplyColors(finalBase, finalTint * finalEmission);
    }
}
