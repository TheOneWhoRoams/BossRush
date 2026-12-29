using UnityEngine;
using UnityEngine.Rendering;

public class BossRootSweepBeamRig
{
    private const float PrismBaseScale = 0.36f;

    private GameObject _rootObj;
    private Material _outerBeamMat;
    private Material _coreBeamMat;
    private Material _prismMat;

    private bool _outerHasBaseColor;
    private bool _outerHasColor;
    private bool _hasLastOuterColor;
    private Color _lastOuterColor;

    private bool _coreHasBaseColor;
    private bool _coreHasColor;
    private bool _hasLastCoreColor;
    private Color _lastCoreColor;

    private bool _prismHasBaseColor;
    private bool _prismHasColor;
    private bool _prismHasEmission;
    private bool _hasLastPrismColor;
    private Color _lastPrismBaseColor;
    private Color _lastPrismEmission;

    private Transform _prismPos;
    private Transform _prismNeg;
    private LineRenderer _feederPos;
    private LineRenderer _feederNeg;
    private LineRenderer _beamOuterPos;
    private LineRenderer _beamOuterNeg;
    private LineRenderer _beamCorePos;
    private LineRenderer _beamCoreNeg;

    private float _prismSpinDegrees;

    public void Build(Transform parent)
    {
        _rootObj = new GameObject("RootSweepCoreBeams");
        _rootObj.transform.SetParent(parent, false);

        CreateMaterials();

        _prismPos = BossVfxMaterialUtility.CreateVfxPrimitive("HighSweepPrism_Pos", PrimitiveType.Cube, _rootObj.transform, _prismMat);
        _prismNeg = BossVfxMaterialUtility.CreateVfxPrimitive("HighSweepPrism_Neg", PrimitiveType.Cube, _rootObj.transform, _prismMat);

        _feederPos = CreateLine("HighSweepFeeder_Pos", _outerBeamMat, 0.14f);
        _feederNeg = CreateLine("HighSweepFeeder_Neg", _outerBeamMat, 0.14f);

        _beamOuterPos = CreateLine("HighSweepBeamOuter_Pos", _outerBeamMat, 0.48f);
        _beamOuterNeg = CreateLine("HighSweepBeamOuter_Neg", _outerBeamMat, 0.48f);

        _beamCorePos = CreateLine("HighSweepBeamCore_Pos", _coreBeamMat, 0.20f);
        _beamCoreNeg = CreateLine("HighSweepBeamCore_Neg", _coreBeamMat, 0.20f);

        SetVisible(false);
    }

    public void SetVisible(bool isVisible)
    {
        if (_rootObj != null && _rootObj.activeSelf != isVisible)
        {
            _rootObj.SetActive(isVisible);
        }

        SetLineEnabled(_feederPos, isVisible);
        SetLineEnabled(_feederNeg, isVisible);
        SetLineEnabled(_beamOuterPos, isVisible);
        SetLineEnabled(_beamOuterNeg, isVisible);
        SetLineEnabled(_beamCorePos, isVisible);
        SetLineEnabled(_beamCoreNeg, isVisible);
    }

    public void UpdateBeams(
        Vector3 coreWorldPosition,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float beamOuterWidth,
        float prismScaleFactor,
        Color outerColor,
        Color coreColor)
    {
        if (_rootObj == null)
        {
            return;
        }

        if (_rootObj.activeSelf == false)
        {
            SetVisible(true);
        }

        Quaternion sweepRot = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 forwardPos = sweepRot * Vector3.forward;
        Vector3 forwardNeg = -forwardPos;

        Vector3 prismPosWorld = new Vector3(
            trunkCenterXZ.x + (forwardPos.x * innerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardPos.z * innerRadius)
        );
        Vector3 prismNegWorld = new Vector3(
            trunkCenterXZ.x + (forwardNeg.x * innerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardNeg.z * innerRadius)
        );

        Vector3 tipPosWorld = new Vector3(
            trunkCenterXZ.x + (forwardPos.x * outerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardPos.z * outerRadius)
        );
        Vector3 tipNegWorld = new Vector3(
            trunkCenterXZ.x + (forwardNeg.x * outerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardNeg.z * outerRadius)
        );

        _prismSpinDegrees = (_prismSpinDegrees + (Time.deltaTime * 260f)) % 360f;
        float prismSize = PrismBaseScale * Mathf.Clamp(prismScaleFactor, 0.1f, 1.35f);
        UpdatePrismTransform(_prismPos, prismPosWorld, forwardPos, prismSize);
        UpdatePrismTransform(_prismNeg, prismNegWorld, forwardNeg, prismSize);

        float safeOuterWidth = Mathf.Max(0.01f, beamOuterWidth);
        float coreWidth = safeOuterWidth * 0.42f;
        float feederWidth = Mathf.Max(0.03f, safeOuterWidth * 0.36f);

        UpdateLine(_feederPos, coreWorldPosition, prismPosWorld, feederWidth * 1.15f, feederWidth * 0.85f, outerColor);
        UpdateLine(_feederNeg, coreWorldPosition, prismNegWorld, feederWidth * 1.15f, feederWidth * 0.85f, outerColor);

        UpdateLine(_beamOuterPos, prismPosWorld, tipPosWorld, safeOuterWidth, safeOuterWidth * 1.08f, outerColor);
        UpdateLine(_beamOuterNeg, prismNegWorld, tipNegWorld, safeOuterWidth, safeOuterWidth * 1.08f, outerColor);

        UpdateLine(_beamCorePos, prismPosWorld, tipPosWorld, coreWidth, coreWidth, coreColor);
        UpdateLine(_beamCoreNeg, prismNegWorld, tipNegWorld, coreWidth, coreWidth, coreColor);

        ApplyCachedUnlitColor(_outerBeamMat, _outerHasBaseColor, _outerHasColor, outerColor, ref _hasLastOuterColor, ref _lastOuterColor);
        ApplyCachedUnlitColor(_coreBeamMat, _coreHasBaseColor, _coreHasColor, coreColor, ref _hasLastCoreColor, ref _lastCoreColor);
        SetPrismEmission(outerColor, coreColor, prismScaleFactor);
    }

    public void Dispose()
    {
        if (_rootObj != null)
        {
            Object.Destroy(_rootObj);
            _rootObj = null;
        }

        BossVfxMaterialUtility.DestroyMaterial(ref _outerBeamMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _coreBeamMat);
        BossVfxMaterialUtility.DestroyMaterial(ref _prismMat);

        _prismPos = null;
        _prismNeg = null;
        _feederPos = null;
        _feederNeg = null;
        _beamOuterPos = null;
        _beamOuterNeg = null;
        _beamCorePos = null;
        _beamCoreNeg = null;
        _hasLastOuterColor = false;
        _hasLastCoreColor = false;
        _hasLastPrismColor = false;
    }

    private void CreateMaterials()
    {
        Shader unlitShader = BossVfxMaterialUtility.FindUnlitShader(false);

        _outerBeamMat = new Material(unlitShader);
        _outerBeamMat.name = "RootSweepHigh_BeamOuterMat";
        _outerHasBaseColor = _outerBeamMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        _outerHasColor = _outerBeamMat.HasProperty(BossVfxMaterialUtility.PropColor);
        _hasLastOuterColor = false;
        ApplyCachedUnlitColor(_outerBeamMat, _outerHasBaseColor, _outerHasColor, new Color(0.18f, 0.78f, 1.0f, 1f), ref _hasLastOuterColor, ref _lastOuterColor);

        _coreBeamMat = new Material(unlitShader);
        _coreBeamMat.name = "RootSweepHigh_BeamCoreMat";
        _coreHasBaseColor = _coreBeamMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        _coreHasColor = _coreBeamMat.HasProperty(BossVfxMaterialUtility.PropColor);
        _hasLastCoreColor = false;
        ApplyCachedUnlitColor(_coreBeamMat, _coreHasBaseColor, _coreHasColor, new Color(0.85f, 0.97f, 1.0f, 1f), ref _hasLastCoreColor, ref _lastCoreColor);

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = unlitShader;
        }

        _prismMat = new Material(litShader);
        _prismMat.name = "RootSweepHigh_PrismMat";
        _prismMat.EnableKeyword("_EMISSION");
        _prismHasBaseColor = _prismMat.HasProperty(BossVfxMaterialUtility.PropBaseColor);
        _prismHasColor = _prismMat.HasProperty(BossVfxMaterialUtility.PropColor);
        _prismHasEmission = _prismMat.HasProperty(BossVfxMaterialUtility.PropEmissionColor);
        _hasLastPrismColor = false;
        BossVfxMaterialUtility.SetPrimaryColor(_prismMat, new Color(0.32f, 0.85f, 1.0f, 1f));
    }

    private LineRenderer CreateLine(string objectName, Material mat, float defaultWidth)
    {
        GameObject lineObj = new GameObject(objectName);
        lineObj.transform.SetParent(_rootObj.transform, false);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.startWidth = defaultWidth;
        lr.endWidth = defaultWidth;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.sharedMaterial = mat;
        lr.enabled = false;
        return lr;
    }

    private void UpdatePrismTransform(Transform prism, Vector3 worldPos, Vector3 forward, float size)
    {
        if (prism == null)
        {
            return;
        }

        prism.position = worldPos;
        Quaternion baseRot = Quaternion.LookRotation(forward, Vector3.up);
        prism.rotation = baseRot * Quaternion.Euler(45f, 0f, _prismSpinDegrees);
        prism.localScale = new Vector3(size, size, size * 1.45f);
    }

    private void UpdateLine(
        LineRenderer line,
        Vector3 startPoint,
        Vector3 endPoint,
        float startWidth,
        float endWidth,
        Color color)
    {
        if (line == null)
        {
            return;
        }

        line.SetPosition(0, startPoint);
        line.SetPosition(1, endPoint);
        line.startWidth = startWidth;
        line.endWidth = endWidth;
        line.startColor = color;
        line.endColor = color;
    }

    private void SetLineEnabled(LineRenderer line, bool isEnabled)
    {
        if (line != null && line.enabled != isEnabled)
        {
            line.enabled = isEnabled;
        }
    }

    private void ApplyCachedUnlitColor(
        Material mat,
        bool hasBaseColor,
        bool hasColor,
        Color color,
        ref bool hasLast,
        ref Color lastColor)
    {
        if (mat == null)
        {
            return;
        }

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

    private void SetPrismEmission(Color outerColor, Color coreColor, float intensityScale)
    {
        if (_prismMat == null)
        {
            return;
        }

        Color blended = Color.Lerp(outerColor, coreColor, 0.35f);
        Color emission = blended * (1.8f + (intensityScale * 1.4f));
        float eps = BossVfxMaterialUtility.ChangeEpsilon;

        if (_hasLastPrismColor == false || BossVfxMaterialUtility.ColorsAreClose(_lastPrismBaseColor, blended, eps) == false)
        {
            if (_prismHasBaseColor == true)
            {
                _prismMat.SetColor(BossVfxMaterialUtility.PropBaseColor, blended);
            }
            if (_prismHasColor == true)
            {
                _prismMat.SetColor(BossVfxMaterialUtility.PropColor, blended);
            }
            _lastPrismBaseColor = blended;
        }

        if (_prismHasEmission == true
            && (_hasLastPrismColor == false || BossVfxMaterialUtility.ColorsAreClose(_lastPrismEmission, emission, eps) == false))
        {
            _prismMat.SetColor(BossVfxMaterialUtility.PropEmissionColor, emission);
            _lastPrismEmission = emission;
        }

        _hasLastPrismColor = true;
    }
}
