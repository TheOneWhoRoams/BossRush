using UnityEngine;
using UnityEngine.Rendering;

public class BossCombatAttackRigs
{
    private const int FocusSigilTextureResolution = 512;
    private const float FocusSigilForwardOffset = 1.40f;

    private static readonly int SigilRevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int SigilFadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int SigilFlashAmountId = Shader.PropertyToID("_FlashAmount");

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

    private GameObject _focusSigilObject;
    private Mesh _focusSigilMesh;
    private MeshRenderer _focusSigilRenderer;
    private Material _focusSigilMaterial;
    private Texture2D _focusSigilTexture;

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
        SetFocusSigilVisible(false);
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

    public void SetRootSweepHighBeamsVisible(bool isVisible)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.SetHighSweepBeamsVisible(isVisible);
        }
    }

    public void UpdateRootSweepHighBeams(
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
        if (_rootSweepRig != null)
        {
            _rootSweepRig.UpdateHighSweepBeams(
                coreWorldPosition,
                trunkCenterXZ,
                beamWorldY,
                yawDegrees,
                innerRadius,
                outerRadius,
                beamOuterWidth,
                prismScaleFactor,
                outerColor,
                coreColor
            );
        }
    }

    public void UpdateRootSweepVisual(
        Vector3 trunkCenterXZ,
        float armY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        Color warningColor,
        float emissionIntensity,
        float writhePhase = 0f,
        float sweepBend = 0f)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.UpdateVisual(trunkCenterXZ, armY, yawDegrees, innerRadius, outerRadius, writhePhase, sweepBend);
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

    public void SetFocusSigilVisible(bool isVisible)
    {
        if (_focusSigilRenderer != null)
        {
            _focusSigilRenderer.enabled = isVisible;
        }
    }

    public void UpdateFocusSigil(
        Vector3 coreWorldPosition,
        Vector3 beamForward,
        float sigilRadius,
        float spinDegrees,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (_focusSigilObject == null)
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
        _focusSigilObject.transform.position = coreWorldPosition + (safeForward * FocusSigilForwardOffset);
        Quaternion baseFacing = Quaternion.FromToRotation(Vector3.up, safeForward);
        Quaternion spinAroundForward = Quaternion.AngleAxis(spinDegrees, safeForward);
        _focusSigilObject.transform.rotation = spinAroundForward * baseFacing;
        _focusSigilObject.transform.localScale = new Vector3(quadRadius, 1f, quadRadius);

        if (_focusSigilMaterial != null)
        {
            _focusSigilMaterial.SetFloat(SigilRevealProgressId, Mathf.Clamp(revealProgress, 0f, 1.25f));
            _focusSigilMaterial.SetFloat(SigilFadeAlphaId, Mathf.Clamp01(fadeAlpha));
            _focusSigilMaterial.SetFloat(SigilFlashAmountId, Mathf.Clamp01(flashAmount));
        }
    }

    public void Dispose()
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.Dispose();
        }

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
        DestroyMaterial(ref _focusSigilMaterial);

        if (_focusSigilMesh != null)
        {
            Object.Destroy(_focusSigilMesh);
            _focusSigilMesh = null;
        }

        if (_focusSigilTexture != null)
        {
            Object.Destroy(_focusSigilTexture);
            _focusSigilTexture = null;
        }

        _rootSweepRig = null;
        _vineLashRig = null;
        _focusTelegraphLine = null;
        _focusBeamOuterLine = null;
        _focusBeamCoreLine = null;
        _focusSigilObject = null;
        _focusSigilRenderer = null;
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

        BuildFocusSigilQuad();
    }

    private void BuildFocusSigilQuad()
    {
        _focusSigilObject = new GameObject("FocusLens_CoreSigil");
        _focusSigilObject.transform.SetParent(_rigsRoot.transform, false);

        MeshFilter filter = _focusSigilObject.AddComponent<MeshFilter>();
        _focusSigilRenderer = _focusSigilObject.AddComponent<MeshRenderer>();

        _focusSigilMesh = CreateUnitXZQuadMesh();
        filter.sharedMesh = _focusSigilMesh;

        _focusSigilTexture = BossFloorRuneTextureGenerator.Generate(FocusSigilTextureResolution);
        Shader sigilShader = Shader.Find("BossRush/BossFloorRuneShockwave");
        if (sigilShader != null)
        {
            _focusSigilMaterial = new Material(sigilShader);
            _focusSigilMaterial.name = "FocusLens_CoreSigilMat";
            _focusSigilMaterial.SetTexture("_MainTex", _focusSigilTexture);
            _focusSigilMaterial.SetFloat(SigilRevealProgressId, 0f);
            _focusSigilMaterial.SetFloat(SigilFadeAlphaId, 0f);
            _focusSigilMaterial.SetFloat(SigilFlashAmountId, 0f);
            _focusSigilRenderer.sharedMaterial = _focusSigilMaterial;
        }
        else if (_laserTelegraphMaterial != null)
        {
            _focusSigilRenderer.sharedMaterial = _laserTelegraphMaterial;
        }

        _focusSigilRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _focusSigilRenderer.receiveShadows = false;
        _focusSigilRenderer.enabled = false;
    }

    private Mesh CreateUnitXZQuadMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "FocusLensSigilQuad";

        Vector3[] vertices = new Vector3[4];
        vertices[0] = new Vector3(-1f, 0f, -1f);
        vertices[1] = new Vector3(-1f, 0f, 1f);
        vertices[2] = new Vector3(1f, 0f, 1f);
        vertices[3] = new Vector3(1f, 0f, -1f);

        Vector3[] normals = new Vector3[4];
        normals[0] = Vector3.up;
        normals[1] = Vector3.up;
        normals[2] = Vector3.up;
        normals[3] = Vector3.up;

        Vector2[] uvs = new Vector2[4];
        uvs[0] = new Vector2(0f, 0f);
        uvs[1] = new Vector2(0f, 1f);
        uvs[2] = new Vector2(1f, 1f);
        uvs[3] = new Vector2(1f, 0f);

        int[] triangles = new int[6];
        triangles[0] = 0;
        triangles[1] = 1;
        triangles[2] = 2;
        triangles[3] = 0;
        triangles[4] = 2;
        triangles[5] = 3;

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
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
