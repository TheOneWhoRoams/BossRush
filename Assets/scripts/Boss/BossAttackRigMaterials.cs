using UnityEngine;

public class BossAttackRigMaterials
{
    private const float ColorChangeEpsilon = 0.0005f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Material _barkDarkMaterial;
    private Material _barkRidgeMaterial;
    private Material _warningGlowMaterial;
    private Material _laserTelegraphMaterial;
    private Material _laserBeamMaterial;

    private bool _warningHasBaseColor;
    private bool _warningHasColor;
    private bool _warningHasEmissionColor;
    private bool _telegraphHasBaseColor;
    private bool _telegraphHasColor;
    private bool _beamHasBaseColor;
    private bool _beamHasColor;

    private bool _hasLastWarningColor;
    private Color _lastWarningColor;
    private float _lastWarningIntensity;
    private bool _hasLastTelegraphColor;
    private Color _lastTelegraphColor;
    private bool _hasLastBeamColor;
    private Color _lastBeamColor;

    public Material BarkDarkMaterial { get { return _barkDarkMaterial; } }
    public Material BarkRidgeMaterial { get { return _barkRidgeMaterial; } }
    public Material WarningGlowMaterial { get { return _warningGlowMaterial; } }
    public Material LaserTelegraphMaterial { get { return _laserTelegraphMaterial; } }
    public Material LaserBeamMaterial { get { return _laserBeamMaterial; } }

    public void Initialize()
    {
        Dispose();

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        _barkDarkMaterial = new Material(litShader);
        _barkDarkMaterial.name = "BossAttack_BarkDarkMat";
        SetLitBaseColorInitial(_barkDarkMaterial, new Color(0.13f, 0.11f, 0.12f, 1f));
        SetSmoothness(_barkDarkMaterial, 0.12f);

        _barkRidgeMaterial = new Material(litShader);
        _barkRidgeMaterial.name = "BossAttack_BarkRidgeMat";
        SetLitBaseColorInitial(_barkRidgeMaterial, new Color(0.22f, 0.19f, 0.20f, 1f));
        SetSmoothness(_barkRidgeMaterial, 0.16f);

        _warningGlowMaterial = new Material(litShader);
        _warningGlowMaterial.name = "BossAttack_WarningGlowMat";
        _warningGlowMaterial.EnableKeyword("_EMISSION");
        _warningHasBaseColor = _warningGlowMaterial.HasProperty(BaseColorId);
        _warningHasColor = _warningGlowMaterial.HasProperty(ColorId);
        _warningHasEmissionColor = _warningGlowMaterial.HasProperty(EmissionColorId);
        ApplyWarningGlowColor(new Color(0.88f, 0.03f, 0.04f, 1f), 1.8f);

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Sprites/Default");
        }

        _laserTelegraphMaterial = new Material(unlitShader);
        _laserTelegraphMaterial.name = "BossAttack_LaserTelegraphMat";
        _telegraphHasBaseColor = _laserTelegraphMaterial.HasProperty(BaseColorId);
        _telegraphHasColor = _laserTelegraphMaterial.HasProperty(ColorId);
        ApplyTelegraphColor(new Color(0.35f, 0.95f, 1f, 1f));

        _laserBeamMaterial = new Material(unlitShader);
        _laserBeamMaterial.name = "BossAttack_LaserBeamMat";
        _beamHasBaseColor = _laserBeamMaterial.HasProperty(BaseColorId);
        _beamHasColor = _laserBeamMaterial.HasProperty(ColorId);
        ApplyBeamColor(new Color(0.95f, 0.28f, 0.85f, 1f));
    }

    public void ApplyWarningGlowColor(Color color, float intensity)
    {
        if (_warningGlowMaterial == null)
        {
            return;
        }

        if (_hasLastWarningColor == true
            && ColorsNearlyEqual(color, _lastWarningColor) == true
            && Mathf.Abs(intensity - _lastWarningIntensity) <= ColorChangeEpsilon)
        {
            return;
        }

        if (_warningHasBaseColor == true)
        {
            _warningGlowMaterial.SetColor(BaseColorId, color);
        }
        else if (_warningHasColor == true)
        {
            _warningGlowMaterial.SetColor(ColorId, color);
        }

        if (_warningHasEmissionColor == true)
        {
            _warningGlowMaterial.SetColor(EmissionColorId, color * intensity);
        }

        _lastWarningColor = color;
        _lastWarningIntensity = intensity;
        _hasLastWarningColor = true;
    }

    public void ApplyTelegraphColor(Color color)
    {
        if (_laserTelegraphMaterial == null)
        {
            return;
        }

        if (_hasLastTelegraphColor == true && ColorsNearlyEqual(color, _lastTelegraphColor) == true)
        {
            return;
        }

        if (_telegraphHasBaseColor == true)
        {
            _laserTelegraphMaterial.SetColor(BaseColorId, color);
        }

        if (_telegraphHasColor == true)
        {
            _laserTelegraphMaterial.SetColor(ColorId, color);
        }

        _lastTelegraphColor = color;
        _hasLastTelegraphColor = true;
    }

    public void ApplyBeamColor(Color color)
    {
        if (_laserBeamMaterial == null)
        {
            return;
        }

        if (_hasLastBeamColor == true && ColorsNearlyEqual(color, _lastBeamColor) == true)
        {
            return;
        }

        if (_beamHasBaseColor == true)
        {
            _laserBeamMaterial.SetColor(BaseColorId, color);
        }

        if (_beamHasColor == true)
        {
            _laserBeamMaterial.SetColor(ColorId, color);
        }

        _lastBeamColor = color;
        _hasLastBeamColor = true;
    }

    public void Dispose()
    {
        DestroyMaterial(ref _barkDarkMaterial);
        DestroyMaterial(ref _barkRidgeMaterial);
        DestroyMaterial(ref _warningGlowMaterial);
        DestroyMaterial(ref _laserTelegraphMaterial);
        DestroyMaterial(ref _laserBeamMaterial);

        _hasLastWarningColor = false;
        _hasLastTelegraphColor = false;
        _hasLastBeamColor = false;
    }

    private void SetLitBaseColorInitial(Material mat, Color color)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty(BaseColorId) == true)
        {
            mat.SetColor(BaseColorId, color);
        }
        else if (mat.HasProperty(ColorId) == true)
        {
            mat.SetColor(ColorId, color);
        }
    }

    private void SetSmoothness(Material mat, float smoothness)
    {
        if (mat != null && mat.HasProperty(SmoothnessId) == true)
        {
            mat.SetFloat(SmoothnessId, smoothness);
        }
    }

    private bool ColorsNearlyEqual(Color a, Color b)
    {
        if (Mathf.Abs(a.r - b.r) > ColorChangeEpsilon || Mathf.Abs(a.g - b.g) > ColorChangeEpsilon)
        {
            return false;
        }

        if (Mathf.Abs(a.b - b.b) > ColorChangeEpsilon || Mathf.Abs(a.a - b.a) > ColorChangeEpsilon)
        {
            return false;
        }

        return true;
    }

    private void DestroyMaterial(ref Material mat)
    {
        if (mat != null)
        {
            Object.Destroy(mat);
            mat = null;
        }
    }
}
