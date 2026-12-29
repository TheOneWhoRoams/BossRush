using UnityEngine;

public class BossTreeGlowMaterialSlot
{
    private Renderer[] _renderers;
    private Material _originalMat;
    private Material _runtimeMat;

    private bool _hasBaseColor;
    private bool _hasLegacyColor;
    private bool _hasEmissionColor;
    private bool _hasWritten;
    private Color _lastBaseColor;
    private Color _lastEmissionColor;

    public bool IsInitialized
    {
        get { return _runtimeMat != null; }
    }

    public void Initialize(Renderer[] renderers, string suffix)
    {
        if (_runtimeMat != null || renderers == null || renderers.Length == 0)
        {
            return;
        }

        _renderers = renderers;
        _originalMat = FindFirstSharedMaterial(_renderers);
        if (_originalMat == null)
        {
            return;
        }

        _runtimeMat = new Material(_originalMat);
        _runtimeMat.name = _originalMat.name + suffix;
        _runtimeMat.EnableKeyword("_EMISSION");

        _hasBaseColor = _runtimeMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        _hasLegacyColor = _runtimeMat.HasProperty(BossVfxMaterialUtility.PropColor);
        _hasEmissionColor = _runtimeMat.HasProperty(BossVfxMaterialUtility.PropEmissionColor);
        _hasWritten = false;

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(null);
                r.sharedMaterial = _runtimeMat;
            }
        }
    }

    public void ApplyColors(Color baseColor, Color emissionColor)
    {
        if (_runtimeMat == null)
        {
            return;
        }

        float eps = BossVfxMaterialUtility.ChangeEpsilon;
        bool baseChanged = _hasWritten == false
            || BossVfxMaterialUtility.ColorsAreClose(_lastBaseColor, baseColor, eps) == false;
        bool emitChanged = _hasWritten == false
            || BossVfxMaterialUtility.ColorsAreClose(_lastEmissionColor, emissionColor, eps) == false;

        if (emitChanged == true && _hasEmissionColor == true)
        {
            _runtimeMat.SetColor(BossVfxMaterialUtility.PropEmissionColor, emissionColor);
            _lastEmissionColor = emissionColor;
        }

        if (baseChanged == true)
        {
            if (_hasBaseColor == true)
            {
                _runtimeMat.SetColor(BossVfxMaterialUtility.PropBaseColor, baseColor);
            }
            if (_hasLegacyColor == true)
            {
                _runtimeMat.SetColor(BossVfxMaterialUtility.PropColor, baseColor);
            }
            _lastBaseColor = baseColor;
        }

        _hasWritten = true;
    }

    public void Dispose()
    {
        if (_renderers != null && _originalMat != null)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r != null)
                {
                    r.SetPropertyBlock(null);
                    r.sharedMaterial = _originalMat;
                }
            }
        }

        BossVfxMaterialUtility.DestroyMaterial(ref _runtimeMat);
        _renderers = null;
        _originalMat = null;
        _hasWritten = false;
    }

    private Material FindFirstSharedMaterial(Renderer[] renderers)
    {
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
}
