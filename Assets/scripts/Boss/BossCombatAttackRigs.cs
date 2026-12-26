using UnityEngine;
using UnityEngine.Rendering;

public class BossCombatAttackRigs
{
    private GameObject _rigsRoot;
    private Material _barkDarkMaterial;
    private Material _barkRidgeMaterial;
    private Material _warningGlowMaterial;
    private Material _laserTelegraphMaterial;
    private Material _laserBeamMaterial;

    private BossRootSweepRig _rootSweepRig;
    private BossVineLashRig _vineLashRig;

    private LineRenderer _focusTelegraphLine;
    private LineRenderer _focusBeamOuterLine;
    private LineRenderer _focusBeamCoreLine;

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _rigsRoot = new GameObject(ownerName + "_CombatAttackRigs");
        if (parentTransform != null)
        {
            _rigsRoot.transform.SetParent(parentTransform, true);
        }

        CreateRuntimeMaterials();

        _rootSweepRig = new BossRootSweepRig();
        _rootSweepRig.Build(_rigsRoot.transform, _barkDarkMaterial, _barkRidgeMaterial, _warningGlowMaterial);

        _vineLashRig = new BossVineLashRig();
        _vineLashRig.Build(_rigsRoot.transform, _barkDarkMaterial, _barkRidgeMaterial, _warningGlowMaterial);

        BuildFocusLensRig();
        HideAll();
    }

    public void HideAll()
    {
        SetRootSweepVisible(false);
        SetVineLashVisible(false);
        SetFocusTelegraphVisible(false);
        SetFocusBeamVisible(false);
    }

    public void SetRootSweepVisible(bool isVisible)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.SetVisible(isVisible);
        }
    }

    public void SetRootSweepHighAccent(bool isHighSweep)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.SetHighSweepAccent(isHighSweep);
        }
    }

    public void UpdateRootSweepVisual(
        Vector3 trunkCenterXZ,
        float armY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        Color warningColor,
        float emissionIntensity)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.UpdateVisual(trunkCenterXZ, armY, yawDegrees, innerRadius, outerRadius);
        }

        ApplyEmissiveColor(_warningGlowMaterial, warningColor, emissionIntensity);
    }

    public void SetVineLashVisible(bool isVisible)
    {
        if (_vineLashRig != null)
        {
            _vineLashRig.SetVisible(isVisible);
        }
    }

    public void UpdateVineLashVisual(
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float reach,
        float extensionFactor,
        float whipBend,
        Color warningColor,
        float emissionIntensity)
    {
        if (_vineLashRig != null)
        {
            _vineLashRig.UpdateVisual(trunkCenterXZ, floorY, yawDegrees, reach, extensionFactor, whipBend);
        }

        ApplyEmissiveColor(_warningGlowMaterial, warningColor, emissionIntensity);
    }

    public void SetFocusTelegraphVisible(bool isVisible)
    {
        if (_focusTelegraphLine != null)
        {
            _focusTelegraphLine.enabled = isVisible;
        }
    }

    public void UpdateFocusTelegraph(Vector3 startPoint, Vector3 endPoint, float width, Color color)
    {
        if (_focusTelegraphLine == null)
        {
            return;
        }

        _focusTelegraphLine.SetPosition(0, startPoint);
        _focusTelegraphLine.SetPosition(1, endPoint);
        _focusTelegraphLine.startWidth = width;
        _focusTelegraphLine.endWidth = width;
        _focusTelegraphLine.startColor = color;
        _focusTelegraphLine.endColor = color;

        if (_laserTelegraphMaterial != null)
        {
            SetUnlitColor(_laserTelegraphMaterial, color);
        }
    }

    public void SetFocusBeamVisible(bool isVisible)
    {
        if (_focusBeamOuterLine != null)
        {
            _focusBeamOuterLine.enabled = isVisible;
        }

        if (_focusBeamCoreLine != null)
        {
            _focusBeamCoreLine.enabled = isVisible;
        }
    }

    public void UpdateFocusBeam(Vector3 startPoint, Vector3 endPoint, float outerWidth, Color outerColor, Color coreColor)
    {
        if (_focusBeamOuterLine != null)
        {
            _focusBeamOuterLine.SetPosition(0, startPoint);
            _focusBeamOuterLine.SetPosition(1, endPoint);
            _focusBeamOuterLine.startWidth = outerWidth;
            _focusBeamOuterLine.endWidth = outerWidth * 1.15f;
            _focusBeamOuterLine.startColor = outerColor;
            _focusBeamOuterLine.endColor = outerColor;
        }

        if (_focusBeamCoreLine != null)
        {
            float innerWidth = outerWidth * 0.42f;
            _focusBeamCoreLine.SetPosition(0, startPoint);
            _focusBeamCoreLine.SetPosition(1, endPoint);
            _focusBeamCoreLine.startWidth = innerWidth;
            _focusBeamCoreLine.endWidth = innerWidth;
            _focusBeamCoreLine.startColor = coreColor;
            _focusBeamCoreLine.endColor = coreColor;
        }

        if (_laserBeamMaterial != null)
        {
            SetUnlitColor(_laserBeamMaterial, outerColor);
        }
    }

    public void Dispose()
    {
        if (_rigsRoot != null)
        {
            Object.Destroy(_rigsRoot);
            _rigsRoot = null;
        }

        DestroyMaterial(ref _barkDarkMaterial);
        DestroyMaterial(ref _barkRidgeMaterial);
        DestroyMaterial(ref _warningGlowMaterial);
        DestroyMaterial(ref _laserTelegraphMaterial);
        DestroyMaterial(ref _laserBeamMaterial);

        _rootSweepRig = null;
        _vineLashRig = null;
        _focusTelegraphLine = null;
        _focusBeamOuterLine = null;
        _focusBeamCoreLine = null;
    }

    private void CreateRuntimeMaterials()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        _barkDarkMaterial = new Material(litShader);
        _barkDarkMaterial.name = "BossAttack_BarkDarkMat";
        SetLitBaseColor(_barkDarkMaterial, new Color(0.13f, 0.11f, 0.12f, 1f));
        SetSmoothness(_barkDarkMaterial, 0.12f);

        _barkRidgeMaterial = new Material(litShader);
        _barkRidgeMaterial.name = "BossAttack_BarkRidgeMat";
        SetLitBaseColor(_barkRidgeMaterial, new Color(0.22f, 0.19f, 0.20f, 1f));
        SetSmoothness(_barkRidgeMaterial, 0.16f);

        _warningGlowMaterial = new Material(litShader);
        _warningGlowMaterial.name = "BossAttack_WarningGlowMat";
        _warningGlowMaterial.EnableKeyword("_EMISSION");
        ApplyEmissiveColor(_warningGlowMaterial, new Color(0.88f, 0.03f, 0.04f, 1f), 1.8f);

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Sprites/Default");
        }

        _laserTelegraphMaterial = new Material(unlitShader);
        _laserTelegraphMaterial.name = "BossAttack_LaserTelegraphMat";
        SetUnlitColor(_laserTelegraphMaterial, new Color(0.35f, 0.95f, 1f, 1f));

        _laserBeamMaterial = new Material(unlitShader);
        _laserBeamMaterial.name = "BossAttack_LaserBeamMat";
        SetUnlitColor(_laserBeamMaterial, new Color(0.95f, 0.28f, 0.85f, 1f));
    }

    private void BuildFocusLensRig()
    {
        _focusTelegraphLine = CreateBeamLine("FocusLens_TelegraphLine", _laserTelegraphMaterial, 0.08f);
        _focusBeamOuterLine = CreateBeamLine("FocusLens_BeamOuter", _laserBeamMaterial, 0.65f);
        _focusBeamCoreLine = CreateBeamLine("FocusLens_BeamCore", _laserTelegraphMaterial, 0.28f);
    }

    private LineRenderer CreateBeamLine(string objectName, Material material, float defaultWidth)
    {
        GameObject lineObj = new GameObject(objectName);
        lineObj.transform.SetParent(_rigsRoot.transform, false);

        LineRenderer line = lineObj.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = defaultWidth;
        line.endWidth = defaultWidth;
        line.numCapVertices = 4;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = material;
        line.enabled = false;
        return line;
    }

    private void SetLitBaseColor(Material mat, Color color)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", color);
        }
        else if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", color);
        }
    }

    private void SetSmoothness(Material mat, float smoothness)
    {
        if (mat != null && mat.HasProperty("_Smoothness") == true)
        {
            mat.SetFloat("_Smoothness", smoothness);
        }
    }

    private void SetUnlitColor(Material mat, Color color)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", color);
        }

        if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", color);
        }
    }

    private void ApplyEmissiveColor(Material mat, Color color, float intensity)
    {
        if (mat == null)
        {
            return;
        }

        SetLitBaseColor(mat, color);
        if (mat.HasProperty("_EmissionColor") == true)
        {
            mat.SetColor("_EmissionColor", color * intensity);
        }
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
