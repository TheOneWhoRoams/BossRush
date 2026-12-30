using UnityEngine;
using UnityEngine.Rendering;

public class BossRootSweepBeamRig
{
    private const int FallbackSigilTextureResolution = 512;
    private const float BaseSigilRadius = 1.18f;

    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int RevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int FadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private static readonly int UseSlabMaskId = Shader.PropertyToID("_UseSlabMask");

    private GameObject _rootObj;
    private Material _outerBeamMat;
    private Material _coreBeamMat;
    private Material _sigilMat;
    private Mesh _sigilMesh;
    private Texture2D _ownedSigilTexture;
    private MaterialPropertyBlock _mpb;

    private bool _outerHasBaseColor;
    private bool _outerHasColor;
    private bool _hasLastOuterColor;
    private Color _lastOuterColor;

    private bool _coreHasBaseColor;
    private bool _coreHasColor;
    private bool _hasLastCoreColor;
    private Color _lastCoreColor;

    private Transform _sigilPos;
    private Transform _sigilNeg;
    private MeshRenderer _sigilPosRenderer;
    private MeshRenderer _sigilNegRenderer;
    private LineRenderer _beamOuterPos;
    private LineRenderer _beamOuterNeg;
    private LineRenderer _beamCorePos;
    private LineRenderer _beamCoreNeg;

    private float _sigilSpinDegrees;

    public void Build(Transform parent)
    {
        Build(parent, null);
    }

    public void Build(Transform parent, Texture sharedRuneTexture)
    {
        Dispose();

        _rootObj = new GameObject("RootSweepCoreBeams");
        if (parent != null)
        {
            _rootObj.transform.SetParent(parent, false);
        }

        _mpb = new MaterialPropertyBlock();
        _sigilMesh = BossAttackVisuals.CreateUnitXZQuadMesh("RootSweepSigilQuad");
        CreateMaterials(sharedRuneTexture);

        CreateSigilQuad("HighSweepSigil_Pos", out _sigilPos, out _sigilPosRenderer);
        CreateSigilQuad("HighSweepSigil_Neg", out _sigilNeg, out _sigilNegRenderer);

        _beamOuterPos = CreateLine("HighSweepBeamOuter_Pos", _outerBeamMat, 0.95f);
        _beamOuterNeg = CreateLine("HighSweepBeamOuter_Neg", _outerBeamMat, 0.95f);

        _beamCorePos = CreateLine("HighSweepBeamCore_Pos", _coreBeamMat, 0.42f);
        _beamCoreNeg = CreateLine("HighSweepBeamCore_Neg", _coreBeamMat, 0.42f);

        SetVisible(false);
    }

    public void SetVisible(bool isVisible)
    {
        if (_rootObj != null && _rootObj.activeSelf != isVisible)
        {
            _rootObj.SetActive(isVisible);
        }

        if (_sigilPosRenderer != null && _sigilPosRenderer.enabled != isVisible)
        {
            _sigilPosRenderer.enabled = isVisible;
        }

        if (_sigilNegRenderer != null && _sigilNegRenderer.enabled != isVisible)
        {
            _sigilNegRenderer.enabled = isVisible;
        }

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
        float sigilIntensityFactor,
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

        Vector3 emitterPos = new Vector3(
            trunkCenterXZ.x + (forwardPos.x * innerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardPos.z * innerRadius)
        );
        Vector3 emitterNeg = new Vector3(
            trunkCenterXZ.x + (forwardNeg.x * innerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardNeg.z * innerRadius)
        );

        Vector3 tipPos = new Vector3(
            trunkCenterXZ.x + (forwardPos.x * outerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardPos.z * outerRadius)
        );
        Vector3 tipNeg = new Vector3(
            trunkCenterXZ.x + (forwardNeg.x * outerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forwardNeg.z * outerRadius)
        );

        _sigilSpinDegrees = _sigilSpinDegrees + (Time.deltaTime * 190f);
        if (_sigilSpinDegrees >= 360f)
        {
            _sigilSpinDegrees = _sigilSpinDegrees - 360f;
        }

        float clampedIntensity = Mathf.Clamp(sigilIntensityFactor, 0.05f, 1.35f);
        float revealProgress = Mathf.Clamp(clampedIntensity * 1.15f, 0.15f, 1.22f);
        float fadeAlpha = Mathf.Clamp01(clampedIntensity * 1.35f);
        float flashAmount = 0.20f;
        if (clampedIntensity > 1.0f)
        {
            flashAmount = 0.85f;
        }

        float radiusScale = Mathf.Lerp(0.72f, 1.12f, Mathf.Clamp01(clampedIntensity));
        UpdateSigilTransform(_sigilPos, _sigilPosRenderer, emitterPos, forwardPos, radiusScale, _sigilSpinDegrees, revealProgress, fadeAlpha, flashAmount);
        UpdateSigilTransform(_sigilNeg, _sigilNegRenderer, emitterNeg, forwardNeg, radiusScale, -_sigilSpinDegrees + 45f, revealProgress, fadeAlpha, flashAmount);

        float safeOuterWidth = Mathf.Max(0.02f, beamOuterWidth);
        float coreWidth = safeOuterWidth * 0.44f;
        Vector3 coreLift = new Vector3(0f, 0.04f, 0f);

        UpdateLine(_beamOuterPos, emitterPos, tipPos, safeOuterWidth * 0.92f, safeOuterWidth * 1.12f, outerColor);
        UpdateLine(_beamOuterNeg, emitterNeg, tipNeg, safeOuterWidth * 0.92f, safeOuterWidth * 1.12f, outerColor);

        UpdateLine(_beamCorePos, emitterPos + coreLift, tipPos + coreLift, coreWidth, coreWidth * 1.04f, coreColor);
        UpdateLine(_beamCoreNeg, emitterNeg + coreLift, tipNeg + coreLift, coreWidth, coreWidth * 1.04f, coreColor);

        ApplyCachedUnlitColor(_outerBeamMat, _outerHasBaseColor, _outerHasColor, outerColor, ref _hasLastOuterColor, ref _lastOuterColor);
        ApplyCachedUnlitColor(_coreBeamMat, _coreHasBaseColor, _coreHasColor, coreColor, ref _hasLastCoreColor, ref _lastCoreColor);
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
        BossVfxMaterialUtility.DestroyMaterial(ref _sigilMat);

        if (_sigilMesh != null)
        {
            Object.Destroy(_sigilMesh);
            _sigilMesh = null;
        }

        if (_ownedSigilTexture != null)
        {
            Object.Destroy(_ownedSigilTexture);
            _ownedSigilTexture = null;
        }

        _sigilPos = null;
        _sigilNeg = null;
        _sigilPosRenderer = null;
        _sigilNegRenderer = null;
        _beamOuterPos = null;
        _beamOuterNeg = null;
        _beamCorePos = null;
        _beamCoreNeg = null;
        _mpb = null;
        _hasLastOuterColor = false;
        _hasLastCoreColor = false;
    }

    private void CreateMaterials(Texture sharedRuneTexture)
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
        ApplyCachedUnlitColor(_coreBeamMat, _coreHasBaseColor, _coreHasColor, new Color(0.88f, 0.98f, 1.0f, 1f), ref _hasLastCoreColor, ref _lastCoreColor);

        Texture sigilTexture = sharedRuneTexture;
        if (sigilTexture == null)
        {
            _ownedSigilTexture = BossFloorRuneTextureGenerator.Generate(FallbackSigilTextureResolution);
            sigilTexture = _ownedSigilTexture;
        }

        Shader sigilShader = Shader.Find("BossRush/BossFloorRuneShockwave");
        if (sigilShader != null)
        {
            _sigilMat = new Material(sigilShader);
            _sigilMat.name = "RootSweepHigh_ArcaneSigilMat";
            _sigilMat.SetTexture(MainTexId, sigilTexture);
            _sigilMat.SetFloat(RevealProgressId, 1.0f);
            _sigilMat.SetFloat(FadeAlphaId, 1.0f);
            _sigilMat.SetFloat(FlashAmountId, 0.0f);
            _sigilMat.SetFloat(EmissionBoostId, 2.70f);
            _sigilMat.SetFloat(UseSlabMaskId, 0.0f);
        }
        else
        {
            _sigilMat = new Material(unlitShader);
            _sigilMat.name = "RootSweepHigh_ArcaneSigilFallbackMat";
        }
    }

    private void CreateSigilQuad(string objectName, out Transform quadTransform, out MeshRenderer quadRenderer)
    {
        GameObject sigilObj = new GameObject(objectName);
        sigilObj.transform.SetParent(_rootObj.transform, false);

        MeshFilter filter = sigilObj.AddComponent<MeshFilter>();
        MeshRenderer renderer = sigilObj.AddComponent<MeshRenderer>();
        filter.sharedMesh = _sigilMesh;
        renderer.sharedMaterial = _sigilMat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.enabled = false;

        quadTransform = sigilObj.transform;
        quadRenderer = renderer;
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
        lr.numCapVertices = 6;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.sharedMaterial = mat;
        lr.enabled = false;
        return lr;
    }

    private void UpdateSigilTransform(
        Transform sigil,
        MeshRenderer renderer,
        Vector3 worldPos,
        Vector3 forward,
        float radiusScale,
        float spinAngle,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (sigil == null || renderer == null)
        {
            return;
        }

        if (renderer.enabled == false)
        {
            renderer.enabled = true;
        }

        float worldRadius = (BaseSigilRadius * radiusScale) / BossFloorRuneTextureGenerator.OuterSealNormalizedRadius;
        Quaternion baseFacing = Quaternion.FromToRotation(Vector3.up, forward);
        Quaternion spinRot = Quaternion.AngleAxis(spinAngle, forward);

        sigil.position = worldPos;
        sigil.rotation = spinRot * baseFacing;
        sigil.localScale = new Vector3(worldRadius, 1f, worldRadius);

        if (_mpb != null)
        {
            _mpb.Clear();
            _mpb.SetFloat(RevealProgressId, revealProgress);
            _mpb.SetFloat(FadeAlphaId, fadeAlpha);
            _mpb.SetFloat(FlashAmountId, flashAmount);
            renderer.SetPropertyBlock(_mpb);
        }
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
}
