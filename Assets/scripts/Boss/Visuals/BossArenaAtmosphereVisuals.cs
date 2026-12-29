using System.Collections.Generic;
using UnityEngine;

public class BossArenaAtmosphereVisuals
{
    private static readonly int PropIntensity = Shader.PropertyToID("_Intensity");

    private readonly BossArenaEnvironmentState _envState = new BossArenaEnvironmentState();
    private bool _hasRuntimeMaterials;

    private MeshRenderer _sunDiscRenderer;
    private MeshRenderer _moonDiscRenderer;
    private MeshRenderer _coronaRingRenderer;
    private MeshRenderer _skylightShaftRenderer;
    private MeshRenderer[] _wallVeinRenderers;

    private Material _origSunMat;
    private Material _origMoonMat;
    private Material _origCoronaMat;
    private Material _origShaftMat;
    private Material _origWallVeinMat;

    private Material _sunMat;
    private Material _moonMat;
    private Material _coronaMat;
    private Material _shaftMat;
    private Material _wallVeinMat;

    private bool _sunHasBaseColor;
    private bool _sunHasColor;
    private bool _hasLastSunColor;
    private Color _lastSunColor;

    private bool _moonHasBaseColor;
    private bool _moonHasColor;
    private bool _hasLastMoonColor;
    private Color _lastMoonColor;

    private bool _coronaHasBaseColor;
    private bool _coronaHasColor;
    private bool _hasLastCoronaColor;
    private Color _lastCoronaColor;

    private bool _shaftHasColor;
    private bool _shaftHasIntensity;
    private bool _hasLastShaftState;
    private Color _lastShaftColor;
    private float _lastShaftIntensity;

    private bool _veinHasEmission;
    private bool _veinHasBaseColor;
    private bool _hasLastVeinEmission;
    private bool _hasLastVeinBase;
    private Color _lastVeinEmission;
    private Color _lastVeinBase;

    public void CaptureInitialEnvironment(Light directionalLight)
    {
        _envState.CaptureInitialEnvironment(directionalLight);
    }

    public void RestoreInitialEnvironment(Light directionalLight)
    {
        _envState.RestoreInitialEnvironment(directionalLight);
    }

    public void ApplyRuntimeSkybox()
    {
        _envState.ApplyRuntimeSkybox();
    }

    public void CreateRuntimeMaterials(
        MeshRenderer sunDiscRenderer,
        MeshRenderer moonDiscRenderer,
        MeshRenderer coronaRingRenderer,
        MeshRenderer skylightShaftRenderer,
        Transform wallRootsRoot)
    {
        if (_hasRuntimeMaterials == true)
        {
            return;
        }

        _sunDiscRenderer = sunDiscRenderer;
        _moonDiscRenderer = moonDiscRenderer;
        _coronaRingRenderer = coronaRingRenderer;
        _skylightShaftRenderer = skylightShaftRenderer;

        _sunMat = CloneRendererMat(_sunDiscRenderer, ref _origSunMat);
        _moonMat = CloneRendererMat(_moonDiscRenderer, ref _origMoonMat);
        _coronaMat = CloneRendererMat(_coronaRingRenderer, ref _origCoronaMat);
        _shaftMat = CloneRendererMat(_skylightShaftRenderer, ref _origShaftMat);

        CacheStandardMaterialFlags(_sunMat, out _sunHasBaseColor, out _sunHasColor);
        CacheStandardMaterialFlags(_moonMat, out _moonHasBaseColor, out _moonHasColor);
        CacheStandardMaterialFlags(_coronaMat, out _coronaHasBaseColor, out _coronaHasColor);

        if (_shaftMat != null)
        {
            _shaftHasColor = _shaftMat.HasProperty(BossVfxMaterialUtility.PropColor);
            _shaftHasIntensity = _shaftMat.HasProperty(PropIntensity);
        }

        InitializeWallVeinMaterial(wallRootsRoot);
        _envState.InitializeSkyboxMaterial();
        ResetDirtyCaches();
        _hasRuntimeMaterials = true;
    }

    public void ApplyEclipseMaterialsAndLighting(
        float eclipseProgress,
        float eased,
        bool forceEnv,
        Light directionalLight)
    {
        if (_sunMat != null)
        {
            Color sunCol = new Color(1.00f, 0.92f, 0.72f, 1f) * Mathf.Lerp(2.8f, 0.20f, eased);
            ApplyCachedUnlitColor(_sunMat, _sunHasBaseColor, _sunHasColor, sunCol, ref _hasLastSunColor, ref _lastSunColor);
        }

        if (_moonMat != null)
        {
            Color moonCol = Color.Lerp(new Color(0.24f, 0.28f, 0.36f, 1f), new Color(0.015f, 0.010f, 0.022f, 1f), eased);
            ApplyCachedUnlitColor(_moonMat, _moonHasBaseColor, _moonHasColor, moonCol, ref _hasLastMoonColor, ref _lastMoonColor);
        }

        if (_coronaMat != null)
        {
            Color coronaCol = new Color(0.95f, 0.05f, 0.08f, 1f) * Mathf.Lerp(0.05f, 4.5f, eased);
            ApplyCachedUnlitColor(_coronaMat, _coronaHasBaseColor, _coronaHasColor, coronaCol, ref _hasLastCoronaColor, ref _lastCoronaColor);
        }

        if (_shaftMat != null)
        {
            Color shaftCol = Color.Lerp(new Color(1.00f, 0.94f, 0.78f, 0.14f), new Color(0.56f, 0.05f, 0.08f, 0.085f), eased);
            float shaftIntensity = Mathf.Lerp(1.0f, 0.90f, eased);
            ApplyCachedShaftProperties(shaftCol, shaftIntensity);
        }

        _envState.ApplyLightingIfChanged(eclipseProgress, eased, forceEnv, directionalLight);
    }

    public void UpdateCoronaShimmer(float eased)
    {
        if (_coronaMat == null)
        {
            return;
        }

        float shimmer = 1.0f + (0.09f * Mathf.Sin(Time.time * 3.4f));
        Color coronaCol = new Color(0.95f, 0.05f, 0.08f, 1f) * (Mathf.Lerp(0.05f, 4.5f, eased) * shimmer);
        ApplyCachedUnlitColor(_coronaMat, _coronaHasBaseColor, _coronaHasColor, coronaCol, ref _hasLastCoronaColor, ref _lastCoronaColor);
    }

    public void UpdateWallVeinColors(float eased, float wave, float flare)
    {
        if (_wallVeinMat == null)
        {
            return;
        }

        float baseInt = Mathf.Lerp(Mathf.Lerp(0.22f, 0.38f, wave), Mathf.Lerp(3.40f, 4.90f, wave), eased);
        Color tint = Color.Lerp(new Color(0.48f, 0.03f, 0.05f, 1f), new Color(0.96f, 0.04f, 0.06f, 1f), eased);

        float finalInt = baseInt;
        if (flare > 0.001f)
        {
            tint = Color.Lerp(tint, new Color(1.00f, 0.08f, 0.09f, 1f), flare);
            finalInt = Mathf.Lerp(baseInt, Mathf.Lerp(4.20f, 5.80f, eased), flare);
        }

        float eps = BossVfxMaterialUtility.ChangeEpsilon;
        Color emissionCol = tint * finalInt;
        if (_veinHasEmission == true
            && (_hasLastVeinEmission == false || BossVfxMaterialUtility.ColorsAreClose(_lastVeinEmission, emissionCol, eps) == false))
        {
            _wallVeinMat.SetColor(BossVfxMaterialUtility.PropEmissionColor, emissionCol);
            _lastVeinEmission = emissionCol;
            _hasLastVeinEmission = true;
        }

        float baseShift = Mathf.Clamp01((eased * 0.65f) + (flare * 0.75f));
        Color baseCol = Color.Lerp(new Color(0.24f, 0.03f, 0.04f, 1f), new Color(0.56f, 0.04f, 0.05f, 1f), baseShift);
        if (_veinHasBaseColor == true
            && (_hasLastVeinBase == false || BossVfxMaterialUtility.ColorsAreClose(_lastVeinBase, baseCol, eps) == false))
        {
            _wallVeinMat.SetColor(BossVfxMaterialUtility.PropBaseColor, baseCol);
            _lastVeinBase = baseCol;
            _hasLastVeinBase = true;
        }
    }

    public void RestoreAndDestroyMaterials()
    {
        RestoreRendererMat(_sunDiscRenderer, _origSunMat);
        RestoreRendererMat(_moonDiscRenderer, _origMoonMat);
        RestoreRendererMat(_coronaRingRenderer, _origCoronaMat);
        RestoreRendererMat(_skylightShaftRenderer, _origShaftMat);

        if (_wallVeinRenderers != null && _origWallVeinMat != null)
        {
            for (int i = 0; i < _wallVeinRenderers.Length; i++)
            {
                RestoreRendererMat(_wallVeinRenderers[i], _origWallVeinMat);
            }
        }

        BossVfxMaterialUtility.DestroyMaterial(ref _sunMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _moonMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _coronaMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _shaftMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _wallVeinMat);
        _envState.Dispose();

        _hasRuntimeMaterials = false;
        ResetDirtyCaches();
    }

    private void InitializeWallVeinMaterial(Transform wallRootsRoot)
    {
        if (wallRootsRoot == null)
        {
            _wallVeinRenderers = new MeshRenderer[0];
            return;
        }

        MeshRenderer[] all = wallRootsRoot.GetComponentsInChildren<MeshRenderer>(true);
        List<MeshRenderer> veins = new List<MeshRenderer>(all.Length);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.name.StartsWith("CorruptedVein_") == true)
            {
                veins.Add(all[i]);
                if (_origWallVeinMat == null && all[i].sharedMaterial != null)
                {
                    _origWallVeinMat = all[i].sharedMaterial;
                }
            }
        }

        _wallVeinRenderers = veins.ToArray();
        if (_origWallVeinMat != null)
        {
            _wallVeinMat = new Material(_origWallVeinMat);
            _wallVeinMat.name = _origWallVeinMat.name + "_Runtime";
            _wallVeinMat.EnableKeyword("_EMISSION");
            _veinHasEmission = _wallVeinMat.HasProperty(BossVfxMaterialUtility.PropEmissionColor);
            _veinHasBaseColor = _wallVeinMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);

            for (int i = 0; i < _wallVeinRenderers.Length; i++)
            {
                if (_wallVeinRenderers[i] != null)
                {
                    _wallVeinRenderers[i].sharedMaterial = _wallVeinMat;
                }
            }
        }
    }

    private void ApplyCachedShaftProperties(Color shaftCol, float shaftIntensity)
    {
        float eps = BossVfxMaterialUtility.ChangeEpsilon;
        if (_shaftHasColor == true
            && (_hasLastShaftState == false || BossVfxMaterialUtility.ColorsAreClose(_lastShaftColor, shaftCol, eps) == false))
        {
            _shaftMat.SetColor(BossVfxMaterialUtility.PropColor, shaftCol);
            _lastShaftColor = shaftCol;
        }
        if (_shaftHasIntensity == true
            && (_hasLastShaftState == false || BossVfxMaterialUtility.FloatsAreClose(_lastShaftIntensity, shaftIntensity, eps) == false))
        {
            _shaftMat.SetFloat(PropIntensity, shaftIntensity);
            _lastShaftIntensity = shaftIntensity;
        }
        _hasLastShaftState = true;
    }

    private void ApplyCachedUnlitColor(
        Material mat,
        bool hasBaseColor,
        bool hasColor,
        Color color,
        ref bool hasLast,
        ref Color lastColor)
    {
        if (hasLast == true && BossVfxMaterialUtility.ColorsAreClose(lastColor, color, BossVfxMaterialUtility.ChangeEpsilon) == true)
        {
            return;
        }

        hasLast = true;
        lastColor = color;

        if (hasBaseColor == true)
        {
            mat.SetColor(BossVfxMaterialUtility.PropBaseColor, color);
        }
        if (hasColor == true)
        {
            mat.SetColor(BossVfxMaterialUtility.PropColor, color);
        }
    }

    private Material CloneRendererMat(MeshRenderer target, ref Material originalSlot)
    {
        if (target == null || target.sharedMaterial == null)
        {
            return null;
        }

        originalSlot = target.sharedMaterial;
        Material clone = new Material(originalSlot);
        clone.name = originalSlot.name + "_Runtime";
        target.sharedMaterial = clone;
        return clone;
    }

    private void CacheStandardMaterialFlags(Material mat, out bool hasBaseColor, out bool hasColor)
    {
        if (mat == null)
        {
            hasBaseColor = false;
            hasColor = false;
            return;
        }

        hasBaseColor = mat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        hasColor = mat.HasProperty(BossVfxMaterialUtility.PropColor);
    }

    private void RestoreRendererMat(MeshRenderer target, Material originalMat)
    {
        if (target != null && originalMat != null)
        {
            target.sharedMaterial = originalMat;
        }
    }

    private void ResetDirtyCaches()
    {
        _hasLastSunColor = false;
        _hasLastMoonColor = false;
        _hasLastCoronaColor = false;
        _hasLastShaftState = false;
        _hasLastVeinEmission = false;
        _hasLastVeinBase = false;
    }
}
