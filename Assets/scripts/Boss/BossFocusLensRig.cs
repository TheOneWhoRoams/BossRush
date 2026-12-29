using UnityEngine;
using UnityEngine.Rendering;

public class BossFocusLensRig
{
    private const int FocusSigilTextureResolution = 512;
    private const float FocusSigilForwardOffset = 1.40f;
    private const float FloatChangeEpsilon = 0.0005f;

    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int SigilRevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int SigilFadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int SigilFlashAmountId = Shader.PropertyToID("_FlashAmount");

    private LineRenderer _telegraphLine;
    private LineRenderer _beamOuterLine;
    private LineRenderer _beamCoreLine;

    private GameObject _sigilObject;
    private Mesh _sigilMesh;
    private MeshRenderer _sigilRenderer;
    private Material _sigilMaterial;
    private Texture2D _ownedSigilTexture;

    private float _lastRevealProgress = -1f;
    private float _lastFadeAlpha = -1f;
    private float _lastFlashAmount = -1f;

    public void Build(
        Transform rigsRoot,
        Material telegraphMaterial,
        Material beamMaterial,
        Texture sharedRuneTexture)
    {
        if (rigsRoot == null)
        {
            return;
        }

        _telegraphLine = CreateBeamLine(rigsRoot, "FocusLens_TelegraphLine", telegraphMaterial, 0.08f);
        _beamOuterLine = CreateBeamLine(rigsRoot, "FocusLens_BeamOuter", beamMaterial, 0.65f);
        _beamCoreLine = CreateBeamLine(rigsRoot, "FocusLens_BeamCore", telegraphMaterial, 0.28f);

        BuildSigilQuad(rigsRoot, telegraphMaterial, sharedRuneTexture);
    }

    public void SetTelegraphVisible(bool isVisible)
    {
        if (_telegraphLine != null)
        {
            _telegraphLine.enabled = isVisible;
        }
    }

    public void UpdateTelegraph(Vector3 startPoint, Vector3 endPoint, float width, Color color)
    {
        if (_telegraphLine == null)
        {
            return;
        }

        _telegraphLine.SetPosition(0, startPoint);
        _telegraphLine.SetPosition(1, endPoint);
        _telegraphLine.startWidth = width;
        _telegraphLine.endWidth = width;
        _telegraphLine.startColor = color;
        _telegraphLine.endColor = color;
    }

    public void SetBeamVisible(bool isVisible)
    {
        if (_beamOuterLine != null)
        {
            _beamOuterLine.enabled = isVisible;
        }

        if (_beamCoreLine != null)
        {
            _beamCoreLine.enabled = isVisible;
        }
    }

    public void UpdateBeam(Vector3 startPoint, Vector3 endPoint, float outerWidth, Color outerColor, Color coreColor)
    {
        if (_beamOuterLine != null)
        {
            _beamOuterLine.SetPosition(0, startPoint);
            _beamOuterLine.SetPosition(1, endPoint);
            _beamOuterLine.startWidth = outerWidth;
            _beamOuterLine.endWidth = outerWidth * 1.15f;
            _beamOuterLine.startColor = outerColor;
            _beamOuterLine.endColor = outerColor;
        }

        if (_beamCoreLine != null)
        {
            float innerWidth = outerWidth * 0.42f;
            _beamCoreLine.SetPosition(0, startPoint);
            _beamCoreLine.SetPosition(1, endPoint);
            _beamCoreLine.startWidth = innerWidth;
            _beamCoreLine.endWidth = innerWidth;
            _beamCoreLine.startColor = coreColor;
            _beamCoreLine.endColor = coreColor;
        }
    }

    public void SetSigilVisible(bool isVisible)
    {
        if (_sigilRenderer != null)
        {
            _sigilRenderer.enabled = isVisible;
        }
    }

    public void UpdateSigil(
        Vector3 coreWorldPosition,
        Vector3 beamForward,
        float sigilRadius,
        float spinDegrees,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (_sigilObject == null)
        {
            return;
        }

        Vector3 safeForward = beamForward;
        if (safeForward.sqrMagnitude < 0.0001f)
        {
            safeForward = Vector3.forward;
        }
        else
        {
            safeForward.Normalize();
        }

        float safeRadius = sigilRadius;
        if (safeRadius < 0.25f)
        {
            safeRadius = 0.25f;
        }

        float quadRadius = safeRadius / BossFloorRuneTextureGenerator.OuterSealNormalizedRadius;
        _sigilObject.transform.position = coreWorldPosition + (safeForward * FocusSigilForwardOffset);
        Quaternion baseFacing = Quaternion.FromToRotation(Vector3.up, safeForward);
        Quaternion spinAroundForward = Quaternion.AngleAxis(spinDegrees, safeForward);
        _sigilObject.transform.rotation = spinAroundForward * baseFacing;
        _sigilObject.transform.localScale = new Vector3(quadRadius, 1f, quadRadius);

        ApplySigilUniforms(revealProgress, fadeAlpha, flashAmount);
    }

    public void Dispose()
    {
        if (_sigilMaterial != null)
        {
            Object.Destroy(_sigilMaterial);
            _sigilMaterial = null;
        }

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

        _telegraphLine = null;
        _beamOuterLine = null;
        _beamCoreLine = null;
        _sigilObject = null;
        _sigilRenderer = null;
        _lastRevealProgress = -1f;
        _lastFadeAlpha = -1f;
        _lastFlashAmount = -1f;
    }

    private void BuildSigilQuad(Transform rigsRoot, Material fallbackMaterial, Texture sharedRuneTexture)
    {
        _sigilObject = new GameObject("FocusLens_CoreSigil");
        _sigilObject.transform.SetParent(rigsRoot, false);

        MeshFilter filter = _sigilObject.AddComponent<MeshFilter>();
        _sigilRenderer = _sigilObject.AddComponent<MeshRenderer>();

        _sigilMesh = BossAttackVisuals.CreateUnitXZQuadMesh("FocusLensSigilQuad");
        filter.sharedMesh = _sigilMesh;

        Texture sigilTexture = sharedRuneTexture;
        if (sigilTexture == null)
        {
            _ownedSigilTexture = BossFloorRuneTextureGenerator.Generate(FocusSigilTextureResolution);
            sigilTexture = _ownedSigilTexture;
        }

        Shader sigilShader = Shader.Find("BossRush/BossFloorRuneShockwave");
        if (sigilShader != null)
        {
            _sigilMaterial = new Material(sigilShader);
            _sigilMaterial.name = "FocusLens_CoreSigilMat";
            _sigilMaterial.SetTexture(MainTexId, sigilTexture);
            _sigilMaterial.SetFloat(SigilRevealProgressId, 0f);
            _sigilMaterial.SetFloat(SigilFadeAlphaId, 0f);
            _sigilMaterial.SetFloat(SigilFlashAmountId, 0f);
            _lastRevealProgress = 0f;
            _lastFadeAlpha = 0f;
            _lastFlashAmount = 0f;
            _sigilRenderer.sharedMaterial = _sigilMaterial;
        }
        else if (fallbackMaterial != null)
        {
            _sigilRenderer.sharedMaterial = fallbackMaterial;
        }

        _sigilRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _sigilRenderer.receiveShadows = false;
        _sigilRenderer.enabled = false;
    }

    private void ApplySigilUniforms(float revealProgress, float fadeAlpha, float flashAmount)
    {
        if (_sigilMaterial == null)
        {
            return;
        }

        float clampedReveal = Mathf.Clamp(revealProgress, 0f, 1.25f);
        float clampedFade = Mathf.Clamp01(fadeAlpha);
        float clampedFlash = Mathf.Clamp01(flashAmount);

        if (Mathf.Abs(clampedReveal - _lastRevealProgress) > FloatChangeEpsilon)
        {
            _sigilMaterial.SetFloat(SigilRevealProgressId, clampedReveal);
            _lastRevealProgress = clampedReveal;
        }

        if (Mathf.Abs(clampedFade - _lastFadeAlpha) > FloatChangeEpsilon)
        {
            _sigilMaterial.SetFloat(SigilFadeAlphaId, clampedFade);
            _lastFadeAlpha = clampedFade;
        }

        if (Mathf.Abs(clampedFlash - _lastFlashAmount) > FloatChangeEpsilon)
        {
            _sigilMaterial.SetFloat(SigilFlashAmountId, clampedFlash);
            _lastFlashAmount = clampedFlash;
        }
    }

    private LineRenderer CreateBeamLine(Transform rigsRoot, string objectName, Material material, float defaultWidth)
    {
        GameObject lineObj = new GameObject(objectName);
        lineObj.transform.SetParent(rigsRoot, false);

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
}
