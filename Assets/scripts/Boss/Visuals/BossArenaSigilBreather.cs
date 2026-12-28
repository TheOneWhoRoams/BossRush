using UnityEngine;

public class BossArenaSigilBreather
{
    private const float TwoPi = 6.28318530718f;
    private const float MaxIdleEclipseEmission = 1.40f;

    private static readonly int PropInnerColor = Shader.PropertyToID("_InnerColor");
    private static readonly int PropMidColor = Shader.PropertyToID("_MidColor");
    private static readonly int PropOuterColor = Shader.PropertyToID("_OuterColor");
    private static readonly int PropEmissionBoost = Shader.PropertyToID("_EmissionBoost");
    private static readonly int PropAmbientBreathPhase = Shader.PropertyToID("_AmbientBreathPhase");
    private static readonly int PropAmbientBreathRipple = Shader.PropertyToID("_AmbientBreathRipple");

    private MeshRenderer _sigilRenderer;
    private Material _origSigilMat;
    private Material _sigilRuntimeMat;
    private float _breathPhase;

    public bool IsInitialized
    {
        get { return _sigilRuntimeMat != null; }
    }

    public float BreathPhase
    {
        get { return _breathPhase; }
    }

    public void Initialize(MeshRenderer sigilRenderer)
    {
        if (_sigilRuntimeMat != null || sigilRenderer == null || sigilRenderer.sharedMaterial == null)
        {
            return;
        }

        _sigilRenderer = sigilRenderer;
        _origSigilMat = sigilRenderer.sharedMaterial;
        _sigilRuntimeMat = new Material(_origSigilMat);
        _sigilRuntimeMat.name = _origSigilMat.name + "_RuntimeBreath";
        _sigilRenderer.sharedMaterial = _sigilRuntimeMat;
    }

    public void ApplyRuntimeMaterial()
    {
        if (_sigilRenderer != null && _sigilRuntimeMat != null)
        {
            _sigilRenderer.sharedMaterial = _sigilRuntimeMat;
        }
    }

    public void RestoreOriginalMaterial()
    {
        if (_sigilRenderer != null && _origSigilMat != null)
        {
            _sigilRenderer.sharedMaterial = _origSigilMat;
        }
    }

    public void Dispose()
    {
        RestoreOriginalMaterial();

        if (_sigilRuntimeMat != null)
        {
            Object.Destroy(_sigilRuntimeMat);
            _sigilRuntimeMat = null;
        }

        _origSigilMat = null;
        _sigilRenderer = null;
    }

    public void Tick(
        float dt,
        float eclipseProgress,
        float bloomFlareStrength,
        float dayFreqHz,
        float eclipseFreqHz,
        float dayMinEmission,
        float dayMaxEmission,
        float eclipseMinEmission,
        float eclipseMaxEmission,
        float dayRipple,
        float eclipseRipple,
        float bloomPulseBoost)
    {
        if (_sigilRuntimeMat == null)
        {
            return;
        }

        float eased = SmoothStep01(eclipseProgress);
        float freqHz = Mathf.Lerp(dayFreqHz, eclipseFreqHz, eased);
        if (dt > 0f)
        {
            _breathPhase = _breathPhase + (dt * freqHz * TwoPi);
            if (_breathPhase >= TwoPi)
            {
                _breathPhase = _breathPhase - TwoPi;
            }
        }

        float breathWave = 0.5f + (0.5f * Mathf.Sin(_breathPhase));

        float dayBoost = Mathf.Lerp(dayMinEmission, dayMaxEmission, breathWave);
        float clampedEclipseMax = eclipseMaxEmission;
        if (clampedEclipseMax > MaxIdleEclipseEmission)
        {
            clampedEclipseMax = MaxIdleEclipseEmission;
        }
        float clampedEclipseMin = eclipseMinEmission;
        if (clampedEclipseMin > clampedEclipseMax)
        {
            clampedEclipseMin = clampedEclipseMax;
        }
        float eclipseBoost = Mathf.Lerp(clampedEclipseMin, clampedEclipseMax, breathWave);
        float finalEmission = Mathf.Lerp(dayBoost, eclipseBoost, eased);

        float safeFlare = Mathf.Clamp01(bloomFlareStrength);
        if (safeFlare > 0.001f)
        {
            finalEmission = finalEmission + (safeFlare * bloomPulseBoost);
        }

        float finalRipple = Mathf.Lerp(dayRipple, eclipseRipple, eased);
        if (safeFlare > 0.001f)
        {
            finalRipple = Mathf.Clamp01(finalRipple + (safeFlare * 0.12f));
        }

        Color dayInner = new Color(0.11f, 0.24f, 0.30f, 1f);
        Color dayMid = new Color(0.16f, 0.13f, 0.25f, 1f);
        Color dayOuter = new Color(0.22f, 0.11f, 0.15f, 1f);

        Color eclipseInner = new Color(0.26f, 0.09f, 0.24f, 1f);
        Color eclipseMid = new Color(0.36f, 0.07f, 0.26f, 1f);
        Color eclipseOuter = new Color(0.44f, 0.06f, 0.16f, 1f);

        Color innerCol = Color.Lerp(dayInner, eclipseInner, eased);
        Color midCol = Color.Lerp(dayMid, eclipseMid, eased);
        Color outerCol = Color.Lerp(dayOuter, eclipseOuter, eased);

        if (safeFlare > 0.001f)
        {
            Color flareAccent = new Color(0.56f, 0.09f, 0.28f, 1f);
            float flareShift = safeFlare * 0.42f;
            innerCol = Color.Lerp(innerCol, flareAccent, flareShift);
            midCol = Color.Lerp(midCol, flareAccent, flareShift);
            outerCol = Color.Lerp(outerCol, flareAccent, flareShift);
        }

        if (_sigilRuntimeMat.HasProperty(PropInnerColor) == true)
        {
            _sigilRuntimeMat.SetColor(PropInnerColor, innerCol);
        }
        if (_sigilRuntimeMat.HasProperty(PropMidColor) == true)
        {
            _sigilRuntimeMat.SetColor(PropMidColor, midCol);
        }
        if (_sigilRuntimeMat.HasProperty(PropOuterColor) == true)
        {
            _sigilRuntimeMat.SetColor(PropOuterColor, outerCol);
        }
        if (_sigilRuntimeMat.HasProperty(PropEmissionBoost) == true)
        {
            _sigilRuntimeMat.SetFloat(PropEmissionBoost, finalEmission);
        }
        if (_sigilRuntimeMat.HasProperty(PropAmbientBreathPhase) == true)
        {
            _sigilRuntimeMat.SetFloat(PropAmbientBreathPhase, _breathPhase);
        }
        if (_sigilRuntimeMat.HasProperty(PropAmbientBreathRipple) == true)
        {
            _sigilRuntimeMat.SetFloat(PropAmbientBreathRipple, finalRipple);
        }
    }

    private float SmoothStep01(float value)
    {
        float t = Mathf.Clamp01(value);
        return t * t * (3f - (2f * t));
    }
}
