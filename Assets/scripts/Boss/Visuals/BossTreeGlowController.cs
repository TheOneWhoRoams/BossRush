using UnityEngine;

public class BossTreeGlowController
{
    private const float CoreCritFlashDuration = 0.24f;
    private const string CoreAuraShaderName = "BossRush/BossCoreAura";

    private int _baseColorPropId;
    private int _emissionColorPropId;
    private int _legacyColorPropId;
    private int _auraColorPropId;
    private int _falloffPropId;

    private Material _origCoreMat;
    private Material _coreRuntimeMat;
    private Renderer[] _coreRenderers;

    private Material _origCoreHaloMat;
    private Material _coreHaloRuntimeMat;
    private Renderer[] _coreHaloRenderers;

    private Material _origBarkGlowMat;
    private Material _barkGlowRuntimeMat;
    private Renderer[] _barkGlowRenderers;

    private Material _origVeinMat;
    private Material _veinRuntimeMat;
    private Renderer[] _veinRenderers;

    private GameObject _coreAuraLightObj;
    private Light _coreAuraLight;

    private GameObject _innerAuraObj;
    private Material _innerAuraMat;
    private GameObject _outerAuraObj;
    private Material _outerAuraMat;

    private float _exposureBlend;
    private float _coreCritFlashTimer;

    public void Initialize()
    {
        _baseColorPropId = Shader.PropertyToID("_BaseColor");
        _emissionColorPropId = Shader.PropertyToID("_EmissionColor");
        _legacyColorPropId = Shader.PropertyToID("_Color");
        _auraColorPropId = Shader.PropertyToID("_AuraColor");
        _falloffPropId = Shader.PropertyToID("_Falloff");
    }

    public void InitializeCoreMaterial(Renderer[] coreRenderers)
    {
        if (_coreRuntimeMat != null || coreRenderers == null || coreRenderers.Length == 0)
        {
            return;
        }
        _coreRenderers = coreRenderers;
        _origCoreMat = FindFirstSharedMaterial(_coreRenderers);
        _coreRuntimeMat = CloneAndAssignMaterial(_coreRenderers, _origCoreMat, "_CoreRuntime");
    }

    public void InitializeCoreHaloMaterial(Renderer[] coreHaloRenderers)
    {
        if (_coreHaloRuntimeMat != null || coreHaloRenderers == null || coreHaloRenderers.Length == 0)
        {
            return;
        }
        _coreHaloRenderers = coreHaloRenderers;
        _origCoreHaloMat = FindFirstSharedMaterial(_coreHaloRenderers);
        _coreHaloRuntimeMat = CloneAndAssignMaterial(_coreHaloRenderers, _origCoreHaloMat, "_CoreHaloRuntime");
    }

    public void InitializeBarkGlowMaterial(Renderer[] barkGlowRenderers)
    {
        if (_barkGlowRuntimeMat != null || barkGlowRenderers == null || barkGlowRenderers.Length == 0)
        {
            return;
        }
        _barkGlowRenderers = barkGlowRenderers;
        _origBarkGlowMat = FindFirstSharedMaterial(_barkGlowRenderers);
        _barkGlowRuntimeMat = CloneAndAssignMaterial(_barkGlowRenderers, _origBarkGlowMat, "_BarkGlowRuntime");
    }

    public void InitializeVeinMaterial(Renderer[] veinRenderers)
    {
        if (_veinRuntimeMat != null || veinRenderers == null || veinRenderers.Length == 0)
        {
            return;
        }
        _veinRenderers = veinRenderers;
        _origVeinMat = FindFirstSharedMaterial(_veinRenderers);
        _veinRuntimeMat = CloneAndAssignMaterial(_veinRenderers, _origVeinMat, "_VeinRuntime");
    }

    public void InitializeCoreAuraLight(Transform corePivot, float initialDayIntensity, float coreLightRange)
    {
        if (_coreAuraLight != null || corePivot == null)
        {
            return;
        }

        Transform existing = corePivot.Find("CoreAuraLight");
        if (existing != null)
        {
            _coreAuraLightObj = existing.gameObject;
            _coreAuraLight = _coreAuraLightObj.GetComponent<Light>();
            if (_coreAuraLight == null)
            {
                _coreAuraLight = _coreAuraLightObj.AddComponent<Light>();
            }
        }
        else
        {
            _coreAuraLightObj = new GameObject("CoreAuraLight");
            _coreAuraLightObj.transform.SetParent(corePivot, false);
            _coreAuraLightObj.transform.localPosition = Vector3.zero;
            _coreAuraLightObj.transform.localRotation = Quaternion.identity;
            _coreAuraLightObj.transform.localScale = Vector3.one;
            _coreAuraLight = _coreAuraLightObj.AddComponent<Light>();
        }

        _coreAuraLight.type = LightType.Point;
        _coreAuraLight.shadows = LightShadows.None;
        _coreAuraLight.renderMode = LightRenderMode.Auto;
        _coreAuraLight.color = new Color(0.24f, 0.86f, 1.0f, 1f);
        _coreAuraLight.intensity = Mathf.Max(0f, initialDayIntensity);
        _coreAuraLight.range = Mathf.Max(1.0f, coreLightRange) * 0.42f;
    }

    public void InitializeCoreAuraSpheres(Transform corePivot)
    {
        if (corePivot == null)
        {
            return;
        }
        if (_innerAuraObj != null && _outerAuraObj != null)
        {
            return;
        }

        Shader auraShader = Shader.Find(CoreAuraShaderName);
        if (auraShader == null)
        {
            auraShader = Shader.Find("Universal Render Pipeline/Unlit");
        }
        if (auraShader == null)
        {
            return;
        }

        if (_innerAuraObj == null)
        {
            _innerAuraMat = new Material(auraShader);
            _innerAuraMat.name = "BossCoreInnerPlasmaAura_Runtime";
            ApplyAuraSphereMaterial(_innerAuraMat, new Color(0.18f, 0.82f, 1.0f, 1f) * 0.32f, 1.8f);
            _innerAuraObj = CreateAuraSphere(corePivot, "CoreInnerPlasmaAura", 1.35f, _innerAuraMat);
        }

        if (_outerAuraObj == null)
        {
            _outerAuraMat = new Material(auraShader);
            _outerAuraMat.name = "BossCoreOuterRadianceAura_Runtime";
            ApplyAuraSphereMaterial(_outerAuraMat, new Color(0.16f, 0.78f, 1.0f, 1f) * 0.16f, 3.2f);
            _outerAuraObj = CreateAuraSphere(corePivot, "CoreOuterRadianceAura", 2.10f, _outerAuraMat);
        }
    }

    public void Dispose()
    {
        RestoreAndDestroyGroup(_coreRenderers, _origCoreMat, _coreRuntimeMat);
        _coreRenderers = null;
        _origCoreMat = null;
        _coreRuntimeMat = null;

        RestoreAndDestroyGroup(_coreHaloRenderers, _origCoreHaloMat, _coreHaloRuntimeMat);
        _coreHaloRenderers = null;
        _origCoreHaloMat = null;
        _coreHaloRuntimeMat = null;

        RestoreAndDestroyGroup(_barkGlowRenderers, _origBarkGlowMat, _barkGlowRuntimeMat);
        _barkGlowRenderers = null;
        _origBarkGlowMat = null;
        _barkGlowRuntimeMat = null;

        RestoreAndDestroyGroup(_veinRenderers, _origVeinMat, _veinRuntimeMat);
        _veinRenderers = null;
        _origVeinMat = null;
        _veinRuntimeMat = null;

        DestroyRuntimeObject(_coreAuraLightObj);
        _coreAuraLightObj = null;
        _coreAuraLight = null;

        DestroyRuntimeObject(_innerAuraObj);
        _innerAuraObj = null;
        DestroyRuntimeObject(_innerAuraMat);
        _innerAuraMat = null;

        DestroyRuntimeObject(_outerAuraObj);
        _outerAuraObj = null;
        DestroyRuntimeObject(_outerAuraMat);
        _outerAuraMat = null;
    }

    public void TriggerCoreCritFlash()
    {
        _coreCritFlashTimer = CoreCritFlashDuration;
    }

    public void UpdateGlows(
        float dt, float elapsedIdleTime, bool isCoreExposed, float phase2Blend, float pulseArc, bool isCoreSquashing,
        Transform corePivot, Vector3 coreRestScale,
        Renderer[] coreEnergyRenderers, Renderer[] coreHaloRenderers, Renderer[] barkGlowRenderers, Renderer[] rootVeinRenderers,
        Color coreShieldedColor, Color coreExposedColor, Color phase2CoreAccentColor,
        float coreShieldedEmission, float coreExposedEmission, float phase2CoreEmissionMultiplier,
        Color phase1BarkGlowColor, Color phase2BarkGlowColor, Color phase1RootVeinColor, Color phase2RootVeinColor,
        float coreLightDayIntensity, float coreLightEclipseIntensity, float coreLightRange)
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
        if (critFlashFactor > 0f && corePivot != null && isCoreSquashing == false)
        {
            float popScale = 1f + (critFlashFactor * 0.32f);
            corePivot.localScale = coreRestScale * popScale;
        }

        UpdateCoreRenderers(coreEnergyRenderers, phase2Blend, pulseArc, pulse, critFlashFactor, coreShieldedColor, coreExposedColor, phase2CoreAccentColor, coreShieldedEmission, coreExposedEmission, safeP2Mult);
        UpdateCoreHaloRenderers(coreHaloRenderers, phase2Blend, pulseArc, pulse, critFlashFactor, safeP2Mult);
        UpdateBarkGlowRenderers(barkGlowRenderers, phase2Blend, pulseArc, pulse, critFlashFactor, phase1BarkGlowColor, phase2BarkGlowColor);
        UpdateRootVeinRenderers(rootVeinRenderers, phase2Blend, pulseArc, pulse, phase1RootVeinColor, phase2RootVeinColor);
        UpdateCoreAuraLight(corePivot, phase2Blend, pulseArc, pulse, beatWave, critFlashFactor, coreLightDayIntensity, coreLightEclipseIntensity, coreLightRange);
        UpdateCoreAuraSpheres(corePivot, phase2Blend, pulseArc, pulse, beatWave, critFlashFactor, safeP2Mult);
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
        Renderer[] coreEnergyRenderers, float phase2Blend, float pulseArc, float pulse, float critFlashFactor,
        Color coreShieldedColor, Color coreExposedColor, Color phase2CoreAccentColor,
        float coreShieldedEmission, float coreExposedEmission, float safeP2Mult)
    {
        if (_coreRuntimeMat == null)
        {
            InitializeCoreMaterial(coreEnergyRenderers);
        }
        if (_coreRuntimeMat == null)
        {
            return;
        }

        Color p1ExposedCol = Color.Lerp(coreExposedColor, new Color(0.72f, 0.98f, 1.0f, 1f), 0.30f);
        Color p1Color = Color.Lerp(coreShieldedColor, p1ExposedCol, _exposureBlend);

        // Keep green channel low in Phase 2 so ACES tonemapping preserves rich hot magenta-rose instead of flat chalk-white
        Color p2DeepMagenta = Color.Lerp(phase2CoreAccentColor, new Color(1.0f, 0.10f, 0.44f, 1f), 0.55f);
        Color p2HotRose = new Color(1.0f, 0.22f, 0.56f, 1f);
        Color p2ShieldedCol = Color.Lerp(p2DeepMagenta, p2HotRose, pulse * 0.55f);
        Color p2ExposedCol = Color.Lerp(p2HotRose, new Color(1.0f, 0.34f, 0.66f, 1f), 0.45f + (0.35f * pulse));
        Color p2Color = Color.Lerp(p2ShieldedCol, p2ExposedCol, _exposureBlend);

        Color finalCoreColor = Color.Lerp(p1Color, p2Color, phase2Blend);
        if (critFlashFactor > 0f)
        {
            finalCoreColor = Color.Lerp(finalCoreColor, new Color(1.0f, 0.72f, 0.84f, 1f), critFlashFactor * 0.75f);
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

        ApplyMaterialColors(_coreRuntimeMat, finalCoreColor, finalCoreColor * finalEmission);
    }

    private void UpdateCoreHaloRenderers(
        Renderer[] coreHaloRenderers, float phase2Blend, float pulseArc, float pulse, float critFlashFactor, float safeP2Mult)
    {
        if (_coreHaloRuntimeMat == null)
        {
            InitializeCoreHaloMaterial(coreHaloRenderers);
        }
        if (_coreHaloRuntimeMat == null)
        {
            return;
        }

        Color p1HaloTint = new Color(0.76f, 0.12f, 0.42f, 1f);
        Color p2HaloTint = Color.Lerp(new Color(1.0f, 0.08f, 0.38f, 1f), new Color(1.0f, 0.22f, 0.54f, 1f), (_exposureBlend * 0.45f) + (pulse * 0.25f));
        Color finalTint = Color.Lerp(p1HaloTint, p2HaloTint, phase2Blend);

        float p1Emission = Mathf.Lerp(0.60f, 1.00f, pulse) + (_exposureBlend * 0.45f);
        float p2Emission = (Mathf.Lerp(5.50f, 8.00f, pulse) * safeP2Mult) + (_exposureBlend * 1.80f);
        float finalEmission = Mathf.Lerp(p1Emission, p2Emission, phase2Blend) + (pulseArc * 2.2f) + (critFlashFactor * 3.5f);

        Color finalBase = Color.Lerp(new Color(0.42f, 0.08f, 0.22f, 1f), new Color(0.95f, 0.12f, 0.42f, 1f), phase2Blend);
        ApplyMaterialColors(_coreHaloRuntimeMat, finalBase, finalTint * finalEmission);
    }

    private void UpdateBarkGlowRenderers(
        Renderer[] barkGlowRenderers, float phase2Blend, float pulseArc, float pulse, float critFlashFactor,
        Color phase1BarkGlowColor, Color phase2BarkGlowColor)
    {
        if (_barkGlowRuntimeMat == null)
        {
            InitializeBarkGlowMaterial(barkGlowRenderers);
        }
        if (_barkGlowRuntimeMat == null)
        {
            return;
        }

        Color p2Ember = Color.Lerp(phase2BarkGlowColor, new Color(1.0f, 0.12f, 0.38f, 1f), 0.45f);
        Color barkGlowColor = Color.Lerp(phase1BarkGlowColor, p2Ember, phase2Blend);

        float p1Emission = Mathf.Lerp(1.60f, 2.20f, pulse) + (_exposureBlend * 0.65f);
        float p2Emission = Mathf.Lerp(4.20f, 5.60f, pulse) + (pulseArc * 2.2f) + (critFlashFactor * 1.8f);
        float finalEmission = Mathf.Lerp(p1Emission, p2Emission, phase2Blend);

        ApplyMaterialColors(_barkGlowRuntimeMat, barkGlowColor, barkGlowColor * finalEmission);
    }

    private void UpdateRootVeinRenderers(
        Renderer[] rootVeinRenderers, float phase2Blend, float pulseArc, float pulse,
        Color phase1RootVeinColor, Color phase2RootVeinColor)
    {
        if (_veinRuntimeMat == null)
        {
            InitializeVeinMaterial(rootVeinRenderers);
        }
        if (_veinRuntimeMat == null)
        {
            return;
        }

        Color dayTint = new Color(0.58f, 0.08f, 0.28f, 1f);
        Color eclipseTint = new Color(1.00f, 0.10f, 0.40f, 1f);
        Color finalTint = Color.Lerp(dayTint, eclipseTint, phase2Blend);

        float dayEmission = Mathf.Lerp(0.20f, 0.34f, pulse);
        float eclipseEmission = Mathf.Lerp(2.50f, 3.70f, pulse) + (pulseArc * 1.8f);
        float finalEmission = Mathf.Lerp(dayEmission, eclipseEmission, phase2Blend);

        Color dayBase = new Color(0.34f, 0.07f, 0.18f, 1f);
        Color eclipseBase = new Color(0.72f, 0.12f, 0.32f, 1f);
        Color finalBase = Color.Lerp(dayBase, eclipseBase, phase2Blend);

        ApplyMaterialColors(_veinRuntimeMat, finalBase, finalTint * finalEmission);
    }

    private void UpdateCoreAuraLight(
        Transform corePivot, float phase2Blend, float pulseArc, float pulse, float beatWave, float critFlashFactor,
        float coreLightDayIntensity, float coreLightEclipseIntensity, float coreLightRange)
    {
        if (_coreAuraLight == null)
        {
            InitializeCoreAuraLight(corePivot, coreLightDayIntensity, coreLightRange);
        }
        if (_coreAuraLight == null)
        {
            return;
        }

        float safeDayInt = Mathf.Max(0f, coreLightDayIntensity);
        float safeEclipseInt = Mathf.Max(0f, coreLightEclipseIntensity);
        float safeRange = Mathf.Max(1.0f, coreLightRange);

        float dayShielded = safeDayInt * Mathf.Lerp(0.92f, 1.08f, pulse);
        float dayExposed = (safeDayInt * 2.0f) * Mathf.Lerp(0.94f, 1.08f, pulse);
        float dayIntensity = Mathf.Lerp(dayShielded, dayExposed, _exposureBlend);

        float eclipseShielded = safeEclipseInt * Mathf.Lerp(0.84f, 1.18f, beatWave);
        float eclipseExposed = (safeEclipseInt * 1.35f) * Mathf.Lerp(0.94f, 1.08f, beatWave);
        float eclipseIntensity = Mathf.Lerp(eclipseShielded, eclipseExposed, _exposureBlend);

        float finalIntensity = Mathf.Lerp(dayIntensity, eclipseIntensity, phase2Blend)
            + (pulseArc * 3.8f)
            + (critFlashFactor * Mathf.Lerp(5.5f, 3.5f, _exposureBlend));

        float dayRange = safeRange * Mathf.Lerp(0.42f, 0.52f, _exposureBlend);
        float finalRange = Mathf.Lerp(dayRange, safeRange, phase2Blend) + (critFlashFactor * 2.0f);

        Color dayColor = Color.Lerp(new Color(0.24f, 0.86f, 1.0f, 1f), new Color(0.62f, 0.96f, 1.0f, 1f), _exposureBlend);
        Color eclipseColor = Color.Lerp(new Color(1.0f, 0.12f, 0.46f, 1f), new Color(1.0f, 0.28f, 0.62f, 1f), _exposureBlend * 0.55f);
        Color finalColor = Color.Lerp(dayColor, eclipseColor, phase2Blend);
        if (critFlashFactor > 0f)
        {
            finalColor = Color.Lerp(finalColor, new Color(1.0f, 0.78f, 0.86f, 1f), critFlashFactor * 0.50f);
        }

        _coreAuraLight.color = finalColor;
        _coreAuraLight.intensity = finalIntensity;
        _coreAuraLight.range = finalRange;
    }

    private void UpdateCoreAuraSpheres(
        Transform corePivot, float phase2Blend, float pulseArc, float pulse, float beatWave, float critFlashFactor, float safeP2Mult)
    {
        if (_innerAuraObj == null || _outerAuraObj == null)
        {
            InitializeCoreAuraSpheres(corePivot);
        }

        if (_innerAuraObj != null && _innerAuraMat != null)
        {
            float p1InnerScale = Mathf.Lerp(1.35f, 1.65f, _exposureBlend);
            float p2InnerScale = Mathf.Lerp(1.85f, 2.30f, _exposureBlend) + (beatWave * 0.14f);
            float innerScale = Mathf.Lerp(p1InnerScale, p2InnerScale, phase2Blend) + (pulseArc * 0.35f) + (critFlashFactor * 0.45f);
            _innerAuraObj.transform.localScale = new Vector3(innerScale, innerScale, innerScale);

            Color p1InnerCol = new Color(0.18f, 0.82f, 1.0f, 1f) * (Mathf.Lerp(0.32f, 0.72f, _exposureBlend) * Mathf.Lerp(0.90f, 1.12f, pulse));
            Color p2InnerTint = Color.Lerp(new Color(1.0f, 0.14f, 0.48f, 1f), new Color(1.0f, 0.24f, 0.56f, 1f), (_exposureBlend * 0.45f) + (critFlashFactor * 0.45f));
            float p2InnerInt = Mathf.Lerp(Mathf.Lerp(1.45f, 2.35f, beatWave), Mathf.Lerp(2.45f, 3.40f, beatWave), _exposureBlend) * safeP2Mult;
            p2InnerInt = p2InnerInt + (pulseArc * 1.10f) + (critFlashFactor * 2.20f);
            Color finalInnerCol = Color.Lerp(p1InnerCol, p2InnerTint * p2InnerInt, phase2Blend);

            ApplyAuraSphereMaterial(_innerAuraMat, finalInnerCol, 1.8f);
        }

        if (_outerAuraObj != null && _outerAuraMat != null)
        {
            float p1OuterScale = Mathf.Lerp(2.10f, 2.55f, _exposureBlend);
            float p2OuterScale = Mathf.Lerp(3.80f, 4.80f, _exposureBlend) + (beatWave * 0.26f);
            float outerScale = Mathf.Lerp(p1OuterScale, p2OuterScale, phase2Blend) + (pulseArc * 0.55f) + (critFlashFactor * 0.75f);
            _outerAuraObj.transform.localScale = new Vector3(outerScale, outerScale, outerScale);

            Color p1OuterCol = new Color(0.16f, 0.78f, 1.0f, 1f) * Mathf.Lerp(0.16f, 0.32f, _exposureBlend);
            Color p2OuterTint = new Color(0.95f, 0.08f, 0.38f, 1f);
            float p2OuterInt = Mathf.Lerp(Mathf.Lerp(0.95f, 1.45f, beatWave), Mathf.Lerp(1.35f, 1.95f, beatWave), _exposureBlend) * safeP2Mult;
            p2OuterInt = p2OuterInt + (pulseArc * 0.65f) + (critFlashFactor * 1.15f);
            Color finalOuterCol = Color.Lerp(p1OuterCol, p2OuterTint * p2OuterInt, phase2Blend);

            ApplyAuraSphereMaterial(_outerAuraMat, finalOuterCol, 3.2f);
        }
    }

    private GameObject CreateAuraSphere(Transform parent, string objectName, float initialScale, Material mat)
    {
        Transform existing = parent.Find(objectName);
        GameObject obj;
        if (existing != null)
        {
            obj = existing.gameObject;
        }
        else
        {
            obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = objectName;
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent(parent, false);
        }

        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = new Vector3(initialScale, initialScale, initialScale);

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
            Object.Destroy(col);
        }

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = mat;
        }

        return obj;
    }

    private void ApplyAuraSphereMaterial(Material mat, Color hdrColor, float falloff)
    {
        if (mat == null)
        {
            return;
        }
        if (mat.HasProperty(_auraColorPropId) == true)
        {
            mat.SetColor(_auraColorPropId, hdrColor);
        }
        else if (mat.HasProperty(_baseColorPropId) == true)
        {
            mat.SetColor(_baseColorPropId, hdrColor);
        }
        if (mat.HasProperty(_falloffPropId) == true)
        {
            mat.SetFloat(_falloffPropId, falloff);
        }
    }

    private Material FindFirstSharedMaterial(Renderer[] renderers)
    {
        if (renderers == null)
        {
            return null;
        }
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null && r.sharedMaterial != null)
            {
                return r.sharedMaterial;
            }
        }
        return null;
    }

    private Material CloneAndAssignMaterial(Renderer[] renderers, Material originalMat, string suffix)
    {
        if (renderers == null || originalMat == null)
        {
            return null;
        }
        Material runtimeMat = new Material(originalMat);
        runtimeMat.name = originalMat.name + suffix;
        runtimeMat.EnableKeyword("_EMISSION");

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(null);
                r.sharedMaterial = runtimeMat;
            }
        }
        return runtimeMat;
    }

    private void ApplyMaterialColors(Material mat, Color baseColor, Color emissionColor)
    {
        if (mat == null)
        {
            return;
        }
        if (mat.HasProperty(_emissionColorPropId) == true)
        {
            mat.SetColor(_emissionColorPropId, emissionColor);
        }
        if (mat.HasProperty(_baseColorPropId) == true)
        {
            mat.SetColor(_baseColorPropId, baseColor);
        }
        if (mat.HasProperty(_legacyColorPropId) == true)
        {
            mat.SetColor(_legacyColorPropId, baseColor);
        }
    }

    private void RestoreAndDestroyGroup(Renderer[] renderers, Material originalMat, Material runtimeMat)
    {
        if (renderers != null && originalMat != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null)
                {
                    r.SetPropertyBlock(null);
                    r.sharedMaterial = originalMat;
                }
            }
        }
        DestroyRuntimeObject(runtimeMat);
    }

    private void DestroyRuntimeObject(Object obj)
    {
        if (obj != null)
        {
            Object.Destroy(obj);
        }
    }
}
