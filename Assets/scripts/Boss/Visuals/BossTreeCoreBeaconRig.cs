using UnityEngine;
using UnityEngine.Rendering;

public class BossTreeCoreBeaconRig
{
    private const string CoreAuraShaderName = "BossRush/BossCoreAura";

    private static readonly int PropAuraColor = Shader.PropertyToID("_AuraColor");
    private static readonly int PropFalloff = Shader.PropertyToID("_Falloff");

    private GameObject _coreAuraLightObj;
    private Light _coreAuraLight;
    private bool _hasLightState;
    private Color _lastLightColor;
    private float _lastLightIntensity;
    private float _lastLightRange;

    private GameObject _innerAuraObj;
    private Material _innerAuraMat;
    private bool _innerHasAuraColor;
    private bool _innerHasBaseColor;
    private bool _innerHasFalloff;
    private bool _hasInnerState;
    private Color _lastInnerColor;
    private float _lastInnerFalloff;
    private float _lastInnerScale;

    private GameObject _outerAuraObj;
    private Material _outerAuraMat;
    private bool _outerHasAuraColor;
    private bool _outerHasBaseColor;
    private bool _outerHasFalloff;
    private bool _hasOuterState;
    private Color _lastOuterColor;
    private float _lastOuterFalloff;
    private float _lastOuterScale;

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
        _hasLightState = false;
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
            _innerHasAuraColor = _innerAuraMat.HasProperty(PropAuraColor);
            _innerHasBaseColor = _innerAuraMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
            _innerHasFalloff = _innerAuraMat.HasProperty(PropFalloff);
            _hasInnerState = false;

            ApplyCachedAuraMaterial(
                _innerAuraMat,
                _innerHasAuraColor,
                _innerHasBaseColor,
                _innerHasFalloff,
                new Color(0.18f, 0.82f, 1.0f, 1f) * 0.32f,
                1.8f,
                ref _hasInnerState,
                ref _lastInnerColor,
                ref _lastInnerFalloff
            );
            _innerAuraObj = CreateAuraSphere(corePivot, "CoreInnerPlasmaAura", 1.35f, _innerAuraMat);
            _lastInnerScale = 1.35f;
        }

        if (_outerAuraObj == null)
        {
            _outerAuraMat = new Material(auraShader);
            _outerAuraMat.name = "BossCoreOuterRadianceAura_Runtime";
            _outerHasAuraColor = _outerAuraMat.HasProperty(PropAuraColor);
            _outerHasBaseColor = _outerAuraMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
            _outerHasFalloff = _outerAuraMat.HasProperty(PropFalloff);
            _hasOuterState = false;

            ApplyCachedAuraMaterial(
                _outerAuraMat,
                _outerHasAuraColor,
                _outerHasBaseColor,
                _outerHasFalloff,
                new Color(0.16f, 0.78f, 1.0f, 1f) * 0.16f,
                3.2f,
                ref _hasOuterState,
                ref _lastOuterColor,
                ref _lastOuterFalloff
            );
            _outerAuraObj = CreateAuraSphere(corePivot, "CoreOuterRadianceAura", 2.10f, _outerAuraMat);
            _lastOuterScale = 2.10f;
        }
    }

    public void UpdateCoreAuraLight(
        Transform corePivot,
        float exposureBlend,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float beatWave,
        float critFlashFactor,
        float coreLightDayIntensity,
        float coreLightEclipseIntensity,
        float coreLightRange)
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
        float dayIntensity = Mathf.Lerp(dayShielded, dayExposed, exposureBlend);

        float eclipseShielded = safeEclipseInt * Mathf.Lerp(0.84f, 1.18f, beatWave);
        float eclipseExposed = (safeEclipseInt * 1.35f) * Mathf.Lerp(0.94f, 1.08f, beatWave);
        float eclipseIntensity = Mathf.Lerp(eclipseShielded, eclipseExposed, exposureBlend);

        float finalIntensity = Mathf.Lerp(dayIntensity, eclipseIntensity, phase2Blend)
            + (pulseArc * 3.8f)
            + (critFlashFactor * Mathf.Lerp(5.5f, 3.5f, exposureBlend));

        float dayRange = safeRange * Mathf.Lerp(0.42f, 0.52f, exposureBlend);
        float finalRange = Mathf.Lerp(dayRange, safeRange, phase2Blend) + (critFlashFactor * 2.0f);

        Color dayColor = Color.Lerp(new Color(0.24f, 0.86f, 1.0f, 1f), new Color(0.62f, 0.96f, 1.0f, 1f), exposureBlend);
        Color eclipseColor = Color.Lerp(new Color(1.00f, 0.06f, 0.09f, 1f), new Color(1.00f, 0.16f, 0.12f, 1f), exposureBlend * 0.55f);
        Color finalColor = Color.Lerp(dayColor, eclipseColor, phase2Blend);
        if (critFlashFactor > 0f)
        {
            finalColor = Color.Lerp(finalColor, new Color(1.00f, 0.72f, 0.55f, 1f), critFlashFactor * 0.50f);
        }

        float eps = BossVfxMaterialUtility.ChangeEpsilon;
        if (_hasLightState == false || BossVfxMaterialUtility.ColorsAreClose(_lastLightColor, finalColor, eps) == false)
        {
            _coreAuraLight.color = finalColor;
            _lastLightColor = finalColor;
        }
        if (_hasLightState == false || BossVfxMaterialUtility.FloatsAreClose(_lastLightIntensity, finalIntensity, eps) == false)
        {
            _coreAuraLight.intensity = finalIntensity;
            _lastLightIntensity = finalIntensity;
        }
        if (_hasLightState == false || BossVfxMaterialUtility.FloatsAreClose(_lastLightRange, finalRange, eps) == false)
        {
            _coreAuraLight.range = finalRange;
            _lastLightRange = finalRange;
        }
        _hasLightState = true;
    }

    public void UpdateCoreAuraSpheres(
        Transform corePivot,
        float exposureBlend,
        float phase2Blend,
        float pulseArc,
        float pulse,
        float beatWave,
        float critFlashFactor,
        float safeP2Mult)
    {
        if (_innerAuraObj == null || _outerAuraObj == null)
        {
            InitializeCoreAuraSpheres(corePivot);
        }

        float eps = BossVfxMaterialUtility.ChangeEpsilon;

        if (_innerAuraObj != null && _innerAuraMat != null)
        {
            float p1InnerScale = Mathf.Lerp(1.35f, 1.65f, exposureBlend);
            float p2InnerScale = Mathf.Lerp(1.85f, 2.30f, exposureBlend) + (beatWave * 0.14f);
            float innerScale = Mathf.Lerp(p1InnerScale, p2InnerScale, phase2Blend) + (pulseArc * 0.35f) + (critFlashFactor * 0.45f);
            if (BossVfxMaterialUtility.FloatsAreClose(_lastInnerScale, innerScale, eps) == false)
            {
                _innerAuraObj.transform.localScale = new Vector3(innerScale, innerScale, innerScale);
                _lastInnerScale = innerScale;
            }

            Color p1InnerCol = new Color(0.18f, 0.82f, 1.0f, 1f) * (Mathf.Lerp(0.32f, 0.72f, exposureBlend) * Mathf.Lerp(0.90f, 1.12f, pulse));
            Color p2InnerTint = Color.Lerp(new Color(0.98f, 0.05f, 0.08f, 1f), new Color(1.00f, 0.16f, 0.10f, 1f), (exposureBlend * 0.45f) + (critFlashFactor * 0.45f));
            float p2InnerInt = Mathf.Lerp(Mathf.Lerp(1.45f, 2.35f, beatWave), Mathf.Lerp(2.45f, 3.40f, beatWave), exposureBlend) * safeP2Mult;
            p2InnerInt = p2InnerInt + (pulseArc * 1.10f) + (critFlashFactor * 2.20f);
            Color finalInnerCol = Color.Lerp(p1InnerCol, p2InnerTint * p2InnerInt, phase2Blend);

            ApplyCachedAuraMaterial(
                _innerAuraMat,
                _innerHasAuraColor,
                _innerHasBaseColor,
                _innerHasFalloff,
                finalInnerCol,
                1.8f,
                ref _hasInnerState,
                ref _lastInnerColor,
                ref _lastInnerFalloff
            );
        }

        if (_outerAuraObj != null && _outerAuraMat != null)
        {
            float p1OuterScale = Mathf.Lerp(2.10f, 2.55f, exposureBlend);
            float p2OuterScale = Mathf.Lerp(3.80f, 4.80f, exposureBlend) + (beatWave * 0.26f);
            float outerScale = Mathf.Lerp(p1OuterScale, p2OuterScale, phase2Blend) + (pulseArc * 0.55f) + (critFlashFactor * 0.75f);
            if (BossVfxMaterialUtility.FloatsAreClose(_lastOuterScale, outerScale, eps) == false)
            {
                _outerAuraObj.transform.localScale = new Vector3(outerScale, outerScale, outerScale);
                _lastOuterScale = outerScale;
            }

            Color p1OuterCol = new Color(0.16f, 0.78f, 1.0f, 1f) * Mathf.Lerp(0.16f, 0.32f, exposureBlend);
            Color p2OuterTint = new Color(0.88f, 0.03f, 0.06f, 1f);
            float p2OuterInt = Mathf.Lerp(Mathf.Lerp(0.95f, 1.45f, beatWave), Mathf.Lerp(1.35f, 1.95f, beatWave), exposureBlend) * safeP2Mult;
            p2OuterInt = p2OuterInt + (pulseArc * 0.65f) + (critFlashFactor * 1.15f);
            Color finalOuterCol = Color.Lerp(p1OuterCol, p2OuterTint * p2OuterInt, phase2Blend);

            ApplyCachedAuraMaterial(
                _outerAuraMat,
                _outerHasAuraColor,
                _outerHasBaseColor,
                _outerHasFalloff,
                finalOuterCol,
                3.2f,
                ref _hasOuterState,
                ref _lastOuterColor,
                ref _lastOuterFalloff
            );
        }
    }

    public void Dispose()
    {
        DestroyRuntimeObject(_coreAuraLightObj);
        _coreAuraLightObj = null;
        _coreAuraLight = null;
        _hasLightState = false;

        DestroyRuntimeObject(_innerAuraObj);
        _innerAuraObj = null;
        BossVfxMaterialUtility.DestroyMaterial(ref _innerAuraMat);
        _hasInnerState = false;

        DestroyRuntimeObject(_outerAuraObj);
        _outerAuraObj = null;
        BossVfxMaterialUtility.DestroyMaterial(ref _outerAuraMat);
        _hasOuterState = false;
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
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = mat;
        }

        return obj;
    }

    private void ApplyCachedAuraMaterial(
        Material mat,
        bool hasAuraColor,
        bool hasBaseColor,
        bool hasFalloff,
        Color hdrColor,
        float falloff,
        ref bool hasState,
        ref Color lastColor,
        ref float lastFalloff)
    {
        if (mat == null)
        {
            return;
        }

        float eps = BossVfxMaterialUtility.ChangeEpsilon;
        if (hasState == false || BossVfxMaterialUtility.ColorsAreClose(lastColor, hdrColor, eps) == false)
        {
            if (hasAuraColor == true)
            {
                mat.SetColor(PropAuraColor, hdrColor);
            }
            else if (hasBaseColor == true)
            {
                mat.SetColor(BossVfxMaterialUtility.PropBaseColor, hdrColor);
            }
            lastColor = hdrColor;
        }

        if (hasFalloff == true && (hasState == false || BossVfxMaterialUtility.FloatsAreClose(lastFalloff, falloff, eps) == false))
        {
            mat.SetFloat(PropFalloff, falloff);
            lastFalloff = falloff;
        }

        hasState = true;
    }

    private void DestroyRuntimeObject(Object obj)
    {
        if (obj != null)
        {
            Object.Destroy(obj);
        }
    }
}
