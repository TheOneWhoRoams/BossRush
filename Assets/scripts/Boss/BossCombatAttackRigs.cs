using UnityEngine;
using UnityEngine.Rendering;

public class BossCombatAttackRigs
{
    private const float RootSweepArmHeight = 0.42f;
    private const float RootSweepArmWidth = 0.56f;
    private const float RootSweepRidgeHeight = 0.14f;
    private const float RootSweepRidgeWidth = 0.20f;
    private const float VineHeightOffset = 0.95f;

    private GameObject _rigsRoot;
    private Material _barkMaterial;
    private Material _warningGlowMaterial;
    private Material _laserTelegraphMaterial;
    private Material _laserBeamMaterial;

    private Transform _rootSweepPivot;
    private Transform _rootArmPositive;
    private Transform _rootArmNegative;
    private Transform _rootRidgePositive;
    private Transform _rootRidgeNegative;

    private Transform _vineLashPivot;
    private Transform _vineShaft;
    private Transform _vineTip;
    private Transform _vineGlowStripe;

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
        BuildRootSweepRig();
        BuildVineLashRig();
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
        if (_rootSweepPivot != null && _rootSweepPivot.gameObject.activeSelf != isVisible)
        {
            _rootSweepPivot.gameObject.SetActive(isVisible);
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
        if (_rootSweepPivot == null)
        {
            return;
        }

        float safeLength = outerRadius - innerRadius;
        if (safeLength < 0.5f)
        {
            safeLength = 0.5f;
        }

        float midOffset = innerRadius + (safeLength * 0.5f);

        _rootSweepPivot.position = new Vector3(trunkCenterXZ.x, armY, trunkCenterXZ.z);
        _rootSweepPivot.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

        if (_rootArmPositive != null)
        {
            _rootArmPositive.localPosition = new Vector3(0f, 0f, midOffset);
            _rootArmPositive.localScale = new Vector3(RootSweepArmWidth, RootSweepArmHeight, safeLength);
        }

        if (_rootArmNegative != null)
        {
            _rootArmNegative.localPosition = new Vector3(0f, 0f, -midOffset);
            _rootArmNegative.localScale = new Vector3(RootSweepArmWidth, RootSweepArmHeight, safeLength);
        }

        float ridgeY = (RootSweepArmHeight * 0.5f) + (RootSweepRidgeHeight * 0.35f);
        if (_rootRidgePositive != null)
        {
            _rootRidgePositive.localPosition = new Vector3(0f, ridgeY, midOffset);
            _rootRidgePositive.localScale = new Vector3(RootSweepRidgeWidth, RootSweepRidgeHeight, safeLength * 0.98f);
        }

        if (_rootRidgeNegative != null)
        {
            _rootRidgeNegative.localPosition = new Vector3(0f, ridgeY, -midOffset);
            _rootRidgeNegative.localScale = new Vector3(RootSweepRidgeWidth, RootSweepRidgeHeight, safeLength * 0.98f);
        }

        ApplyEmissiveColor(_warningGlowMaterial, warningColor, emissionIntensity);
    }

    public void SetVineLashVisible(bool isVisible)
    {
        if (_vineLashPivot != null && _vineLashPivot.gameObject.activeSelf != isVisible)
        {
            _vineLashPivot.gameObject.SetActive(isVisible);
        }
    }

    public void UpdateVineLashVisual(
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float reach,
        float extensionFactor,
        Color warningColor,
        float emissionIntensity)
    {
        if (_vineLashPivot == null)
        {
            return;
        }

        float clampedExt = Mathf.Clamp01(extensionFactor);
        float activeLength = Mathf.Max(0.25f, reach * clampedExt);
        float startOffset = 1.15f;
        float midZ = startOffset + (activeLength * 0.5f);

        _vineLashPivot.position = new Vector3(trunkCenterXZ.x, floorY + VineHeightOffset, trunkCenterXZ.z);
        _vineLashPivot.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

        if (_vineShaft != null)
        {
            _vineShaft.localPosition = new Vector3(0f, 0f, midZ);
            _vineShaft.localScale = new Vector3(0.38f, 0.34f, activeLength);
        }

        if (_vineTip != null)
        {
            _vineTip.localPosition = new Vector3(0f, 0f, startOffset + activeLength + 0.35f);
            _vineTip.localScale = new Vector3(0.22f, 0.22f, 0.85f);
        }

        if (_vineGlowStripe != null)
        {
            _vineGlowStripe.localPosition = new Vector3(0f, 0.20f, midZ);
            _vineGlowStripe.localScale = new Vector3(0.16f, 0.12f, activeLength * 0.96f);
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

        DestroyMaterial(ref _barkMaterial);
        DestroyMaterial(ref _warningGlowMaterial);
        DestroyMaterial(ref _laserTelegraphMaterial);
        DestroyMaterial(ref _laserBeamMaterial);

        _rootSweepPivot = null;
        _rootArmPositive = null;
        _rootArmNegative = null;
        _rootRidgePositive = null;
        _rootRidgeNegative = null;
        _vineLashPivot = null;
        _vineShaft = null;
        _vineTip = null;
        _vineGlowStripe = null;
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

        _barkMaterial = new Material(litShader);
        _barkMaterial.name = "BossAttack_BarkRuntimeMat";
        SetLitBaseColor(_barkMaterial, new Color(0.16f, 0.13f, 0.14f, 1f));

        _warningGlowMaterial = new Material(litShader);
        _warningGlowMaterial.name = "BossAttack_WarningGlowMat";
        _warningGlowMaterial.EnableKeyword("_EMISSION");
        ApplyEmissiveColor(_warningGlowMaterial, new Color(1.0f, 0.22f, 0.35f, 1f), 2.5f);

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

    private void BuildRootSweepRig()
    {
        GameObject pivotObj = new GameObject("RootSweepPivot");
        pivotObj.transform.SetParent(_rigsRoot.transform, false);
        _rootSweepPivot = pivotObj.transform;

        _rootArmPositive = CreateVisualCube("RootArm_Pos", _rootSweepPivot, _barkMaterial);
        _rootArmNegative = CreateVisualCube("RootArm_Neg", _rootSweepPivot, _barkMaterial);
        _rootRidgePositive = CreateVisualCube("RootRidge_Pos", _rootSweepPivot, _warningGlowMaterial);
        _rootRidgeNegative = CreateVisualCube("RootRidge_Neg", _rootSweepPivot, _warningGlowMaterial);
    }

    private void BuildVineLashRig()
    {
        GameObject pivotObj = new GameObject("VineLashPivot");
        pivotObj.transform.SetParent(_rigsRoot.transform, false);
        _vineLashPivot = pivotObj.transform;

        _vineShaft = CreateVisualCube("VineShaft", _vineLashPivot, _barkMaterial);
        _vineTip = CreateVisualCube("VineTip", _vineLashPivot, _warningGlowMaterial);
        _vineGlowStripe = CreateVisualCube("VineGlowStripe", _vineLashPivot, _warningGlowMaterial);
    }

    private void BuildFocusLensRig()
    {
        _focusTelegraphLine = CreateBeamLine("FocusLens_TelegraphLine", _laserTelegraphMaterial, 0.08f);
        _focusBeamOuterLine = CreateBeamLine("FocusLens_BeamOuter", _laserBeamMaterial, 0.65f);
        _focusBeamCoreLine = CreateBeamLine("FocusLens_BeamCore", _laserTelegraphMaterial, 0.28f);
    }

    private Transform CreateVisualCube(string objectName, Transform parent, Material material)
    {
        GameObject cubeObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeObj.name = objectName;
        cubeObj.transform.SetParent(parent, false);

        Collider col = cubeObj.GetComponent<Collider>();
        if (col != null)
        {
            Object.Destroy(col);
        }

        Renderer renderer = cubeObj.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        return cubeObj.transform;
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
