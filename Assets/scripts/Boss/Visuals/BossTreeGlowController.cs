using UnityEngine;

public class BossTreeGlowController
{
    private const float CoreCritFlashDuration = 0.24f;

    private MaterialPropertyBlock _corePropertyBlock;
    private MaterialPropertyBlock _barkGlowPropertyBlock;
    private MaterialPropertyBlock _rootVeinPropertyBlock;
    private int _baseColorPropId;
    private int _emissionColorPropId;
    private int _legacyColorPropId;

    private float _exposureBlend;
    private float _coreCritFlashTimer;

    public void Initialize()
    {
        _corePropertyBlock = new MaterialPropertyBlock();
        _barkGlowPropertyBlock = new MaterialPropertyBlock();
        _rootVeinPropertyBlock = new MaterialPropertyBlock();
        _baseColorPropId = Shader.PropertyToID("_BaseColor");
        _emissionColorPropId = Shader.PropertyToID("_EmissionColor");
        _legacyColorPropId = Shader.PropertyToID("_Color");
    }

    public void TriggerCoreCritFlash()
    {
        _coreCritFlashTimer = CoreCritFlashDuration;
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
        Renderer[] barkGlowRenderers,
        Renderer[] rootVeinRenderers,
        Color coreShieldedColor,
        Color coreExposedColor,
        Color phase2CoreAccentColor,
        float coreShieldedEmission,
        float coreExposedEmission,
        Color phase1BarkGlowColor,
        Color phase2BarkGlowColor,
        Color phase1RootVeinColor,
        Color phase2RootVeinColor)
    {
        float targetExposure = 0f;
        if (isCoreExposed == true)
        {
            targetExposure = 1f;
        }

        _exposureBlend = Mathf.MoveTowards(_exposureBlend, targetExposure, dt * 5f);

        float pulseFreq = Mathf.Lerp(2.0f, 7.5f, _exposureBlend) + (phase2Blend * 5.0f);
        float pulse = 0.5f + (0.5f * Mathf.Sin(elapsedIdleTime * pulseFreq));

        float critFlashFactor = StepCritFlashTimer(dt);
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
            phase2CoreAccentColor,
            coreShieldedEmission,
            coreExposedEmission
        );

        UpdateBarkGlowRenderers(
            barkGlowRenderers,
            phase2Blend,
            pulseArc,
            pulse,
            phase1BarkGlowColor,
            phase2BarkGlowColor
        );

        UpdateRootVeinRenderers(
            rootVeinRenderers,
            phase2Blend,
            pulseArc,
            pulse,
            phase1RootVeinColor,
            phase2RootVeinColor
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

    private void UpdateCoreRenderers(
        Renderer[] coreEnergyRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float critFlashFactor,
        Color coreShieldedColor,
        Color coreExposedColor,
        Color phase2CoreAccentColor,
        float coreShieldedEmission,
        float coreExposedEmission)
    {
        if (coreEnergyRenderers == null || _corePropertyBlock == null)
        {
            return;
        }

        Color baseCoreColor = Color.Lerp(coreShieldedColor, coreExposedColor, _exposureBlend);
        float p2Shift = phase2Blend * (0.45f + (0.40f * pulse));
        Color finalCoreColor = Color.Lerp(baseCoreColor, phase2CoreAccentColor, p2Shift);
        if (critFlashFactor > 0f)
        {
            finalCoreColor = Color.Lerp(finalCoreColor, new Color(1.0f, 0.96f, 0.65f, 1f), critFlashFactor);
        }

        float baseEmission = Mathf.Lerp(coreShieldedEmission, coreExposedEmission, _exposureBlend);
        float p2EmissionBoost = (phase2Blend * 1.6f) + (pulseArc * 2.5f) + (critFlashFactor * 6.0f);
        float finalEmission = (baseEmission + p2EmissionBoost) * Mathf.Lerp(0.85f, 1.30f, pulse);

        ApplyPropertyBlock(coreEnergyRenderers, _corePropertyBlock, finalCoreColor, finalEmission);
    }

    private void UpdateBarkGlowRenderers(
        Renderer[] barkGlowRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        Color phase1BarkGlowColor,
        Color phase2BarkGlowColor)
    {
        if (barkGlowRenderers == null || _barkGlowPropertyBlock == null)
        {
            return;
        }

        Color barkGlowColor = Color.Lerp(phase1BarkGlowColor, phase2BarkGlowColor, phase2Blend);
        float barkEmission = Mathf.Lerp(1.6f, 3.6f, phase2Blend) + (pulseArc * 2.4f);
        barkEmission = barkEmission * Mathf.Lerp(0.82f, 1.25f, pulse);

        ApplyPropertyBlock(barkGlowRenderers, _barkGlowPropertyBlock, barkGlowColor, barkEmission);
    }

    private void UpdateRootVeinRenderers(
        Renderer[] rootVeinRenderers,
        float phase2Blend,
        float pulseArc,
        float pulse,
        Color phase1RootVeinColor,
        Color phase2RootVeinColor)
    {
        if (rootVeinRenderers == null || _rootVeinPropertyBlock == null)
        {
            return;
        }

        Color veinColor = Color.Lerp(phase1RootVeinColor, phase2RootVeinColor, phase2Blend);
        float veinEmission = Mathf.Lerp(1.1f, 3.8f, phase2Blend) + (pulseArc * 2.5f);
        veinEmission = veinEmission * Mathf.Lerp(0.85f, 1.30f, pulse);

        ApplyPropertyBlock(rootVeinRenderers, _rootVeinPropertyBlock, veinColor, veinEmission);
    }

    private void ApplyPropertyBlock(Renderer[] renderers, MaterialPropertyBlock block, Color color, float emissionMultiplier)
    {
        block.Clear();
        block.SetColor(_baseColorPropId, color);
        block.SetColor(_legacyColorPropId, color);
        block.SetColor(_emissionColorPropId, color * emissionMultiplier);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(block);
            }
        }
    }
}
