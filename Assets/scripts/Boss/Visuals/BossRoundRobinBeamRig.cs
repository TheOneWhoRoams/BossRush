using UnityEngine;
using UnityEngine.Rendering;

public class BossRoundRobinBeamRig
{
    public const int MaxSlots = 12;
    private const int FallbackSigilTextureResolution = 512;
    private const float BaseSigilRadius = 1.48f;

    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int RevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int FadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private static readonly int UseSlabMaskId = Shader.PropertyToID("_UseSlabMask");

    private GameObject _rootObj;
    private Material _unlitLineMat;
    private Material _sigilMat;
    private Mesh _sigilMesh;
    private Texture2D _ownedSigilTexture;
    private MaterialPropertyBlock _mpb;

    private Transform[] _sigilTransforms;
    private MeshRenderer[] _sigilRenderers;
    private LineRenderer[] _telegraphs;
    private LineRenderer[] _outerBeams;
    private LineRenderer[] _coreBeams;

    private float _sigilSpinDegrees;

    public void Build(Transform parent, Texture sharedRuneTexture)
    {
        Dispose();

        _rootObj = new GameObject("RoundRobinBeamRig");
        if (parent != null)
        {
            _rootObj.transform.SetParent(parent, false);
        }

        _mpb = new MaterialPropertyBlock();
        _sigilMesh = BossAttackVisuals.CreateUnitXZQuadMesh("RoundRobinSigilQuad");
        CreateMaterials(sharedRuneTexture);

        _sigilTransforms = new Transform[MaxSlots];
        _sigilRenderers = new MeshRenderer[MaxSlots];
        _telegraphs = new LineRenderer[MaxSlots];
        _outerBeams = new LineRenderer[MaxSlots];
        _coreBeams = new LineRenderer[MaxSlots];

        for (int i = 0; i < MaxSlots; i++)
        {
            string suffix = "_" + i.ToString();
            CreateSigilSlot(i, suffix);
            _telegraphs[i] = CreateLine("RoundRobinTelegraph" + suffix, 0.16f);
            _outerBeams[i] = CreateLine("RoundRobinOuter" + suffix, 2.95f);
            _coreBeams[i] = CreateLine("RoundRobinCore" + suffix, 1.32f);
        }

        HideAll();
    }

    public void HideAll()
    {
        if (_sigilTransforms == null)
        {
            return;
        }

        for (int i = 0; i < MaxSlots; i++)
        {
            HideSlot(i);
        }

        if (_rootObj != null && _rootObj.activeSelf == true)
        {
            _rootObj.SetActive(false);
        }
    }

    public void HideSlot(int slotIndex)
    {
        if (_sigilTransforms == null || slotIndex < 0 || slotIndex >= MaxSlots)
        {
            return;
        }

        if (_sigilRenderers[slotIndex] != null && _sigilRenderers[slotIndex].enabled == true)
        {
            _sigilRenderers[slotIndex].enabled = false;
        }

        SetLineEnabled(_telegraphs[slotIndex], false);
        SetLineEnabled(_outerBeams[slotIndex], false);
        SetLineEnabled(_coreBeams[slotIndex], false);
    }

    public void AdvanceSigilSpin(float dt)
    {
        _sigilSpinDegrees = _sigilSpinDegrees + (dt * 165f);
        if (_sigilSpinDegrees >= 360f)
        {
            _sigilSpinDegrees = _sigilSpinDegrees - 360f;
        }
    }

    public void SetSlotTelegraph(
        int slotIndex,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float width,
        float sigilReveal,
        float sigilAlpha,
        float sigilFlash,
        Color color)
    {
        if (_sigilTransforms == null || slotIndex < 0 || slotIndex >= MaxSlots)
        {
            return;
        }

        EnsureRootActive();

        Vector3 forward = ComputeHorizontalForward(yawDegrees);
        Vector3 emitterPos = new Vector3(
            trunkCenterXZ.x + (forward.x * innerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forward.z * innerRadius)
        );
        Vector3 tipPos = new Vector3(
            trunkCenterXZ.x + (forward.x * outerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forward.z * outerRadius)
        );

        float sigilScale = Mathf.Lerp(0.75f, 1.05f, Mathf.Clamp01(sigilReveal));
        UpdateSigil(slotIndex, emitterPos, forward, sigilScale, sigilReveal, sigilAlpha, sigilFlash);

        float safeWidth = Mathf.Max(0.05f, width);
        UpdateLine(_telegraphs[slotIndex], emitterPos, tipPos, safeWidth, safeWidth * 1.15f, color);

        SetLineEnabled(_telegraphs[slotIndex], true);
        SetLineEnabled(_outerBeams[slotIndex], false);
        SetLineEnabled(_coreBeams[slotIndex], false);
    }

    public void SetSlotActiveBeam(
        int slotIndex,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float outerWidth,
        float sigilAlpha,
        float sigilFlash,
        Color outerColor,
        Color coreColor)
    {
        if (_sigilTransforms == null || slotIndex < 0 || slotIndex >= MaxSlots)
        {
            return;
        }

        EnsureRootActive();

        Vector3 forward = ComputeHorizontalForward(yawDegrees);
        Vector3 emitterPos = new Vector3(
            trunkCenterXZ.x + (forward.x * innerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forward.z * innerRadius)
        );
        Vector3 tipPos = new Vector3(
            trunkCenterXZ.x + (forward.x * outerRadius),
            beamWorldY,
            trunkCenterXZ.z + (forward.z * outerRadius)
        );

        float recoilScale = 1.08f + (sigilFlash * 0.14f);
        UpdateSigil(slotIndex, emitterPos, forward, recoilScale, 1.20f, sigilAlpha, sigilFlash);

        float safeOuter = Mathf.Max(0.08f, outerWidth);
        float coreWidth = safeOuter * 0.46f;
        Vector3 coreLift = new Vector3(0f, 0.06f, 0f);

        UpdateLine(_outerBeams[slotIndex], emitterPos, tipPos, safeOuter * 0.90f, safeOuter * 1.18f, outerColor);
        UpdateLine(_coreBeams[slotIndex], emitterPos + coreLift, tipPos + coreLift, coreWidth * 0.95f, coreWidth * 1.08f, coreColor);

        SetLineEnabled(_telegraphs[slotIndex], false);
        SetLineEnabled(_outerBeams[slotIndex], true);
        SetLineEnabled(_coreBeams[slotIndex], true);
    }

    public void Dispose()
    {
        if (_rootObj != null)
        {
            Object.Destroy(_rootObj);
            _rootObj = null;
        }

        BossVfxMaterialUtility.DestroyMaterial(ref _unlitLineMat);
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

        _sigilTransforms = null;
        _sigilRenderers = null;
        _telegraphs = null;
        _outerBeams = null;
        _coreBeams = null;
        _mpb = null;
    }

    private void CreateMaterials(Texture sharedRuneTexture)
    {
        Shader unlitShader = BossVfxMaterialUtility.FindUnlitShader(false);
        _unlitLineMat = new Material(unlitShader);
        _unlitLineMat.name = "RoundRobin_BeamLineMat";
        BossVfxMaterialUtility.SetPrimaryColor(_unlitLineMat, Color.white);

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
            _sigilMat.name = "RoundRobin_ArcaneSigilMat";
            _sigilMat.SetTexture(MainTexId, sigilTexture);
            _sigilMat.SetFloat(RevealProgressId, 1.0f);
            _sigilMat.SetFloat(FadeAlphaId, 1.0f);
            _sigilMat.SetFloat(FlashAmountId, 0.0f);
            _sigilMat.SetFloat(EmissionBoostId, 2.75f);
            _sigilMat.SetFloat(UseSlabMaskId, 0.0f);
        }
        else
        {
            _sigilMat = new Material(unlitShader);
            _sigilMat.name = "RoundRobin_ArcaneSigilFallbackMat";
        }
    }

    private void CreateSigilSlot(int index, string suffix)
    {
        GameObject sigilObj = new GameObject("RoundRobinSigil" + suffix);
        sigilObj.transform.SetParent(_rootObj.transform, false);

        MeshFilter filter = sigilObj.AddComponent<MeshFilter>();
        MeshRenderer renderer = sigilObj.AddComponent<MeshRenderer>();
        filter.sharedMesh = _sigilMesh;
        renderer.sharedMaterial = _sigilMat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.enabled = false;

        _sigilTransforms[index] = sigilObj.transform;
        _sigilRenderers[index] = renderer;
    }

    private LineRenderer CreateLine(string objectName, float defaultWidth)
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
        lr.sharedMaterial = _unlitLineMat;
        lr.enabled = false;
        return lr;
    }

    private void EnsureRootActive()
    {
        if (_rootObj != null && _rootObj.activeSelf == false)
        {
            _rootObj.SetActive(true);
        }
    }

    private Vector3 ComputeHorizontalForward(float yawDegrees)
    {
        float rad = yawDegrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
    }

    private void UpdateSigil(
        int slotIndex,
        Vector3 worldPos,
        Vector3 forward,
        float radiusScale,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        Transform sigil = _sigilTransforms[slotIndex];
        MeshRenderer rend = _sigilRenderers[slotIndex];
        if (sigil == null || rend == null)
        {
            return;
        }

        if (rend.enabled == false)
        {
            rend.enabled = true;
        }

        float worldRadius = (BaseSigilRadius * Mathf.Clamp(radiusScale, 0.35f, 1.45f)) / BossFloorRuneTextureGenerator.OuterSealNormalizedRadius;
        float directionSign = 1f;
        if ((slotIndex % 2) == 1)
        {
            directionSign = -1f;
        }

        float spinAngle = (_sigilSpinDegrees * directionSign) + (slotIndex * 37f);
        Quaternion baseFacing = Quaternion.FromToRotation(Vector3.up, forward);
        Quaternion spinRot = Quaternion.AngleAxis(spinAngle, forward);

        sigil.position = worldPos;
        sigil.rotation = spinRot * baseFacing;
        sigil.localScale = new Vector3(worldRadius, 1f, worldRadius);

        if (_mpb != null)
        {
            _mpb.Clear();
            _mpb.SetFloat(RevealProgressId, Mathf.Clamp(revealProgress, 0f, 1.25f));
            _mpb.SetFloat(FadeAlphaId, Mathf.Clamp01(fadeAlpha));
            _mpb.SetFloat(FlashAmountId, Mathf.Clamp01(flashAmount));
            rend.SetPropertyBlock(_mpb);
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

        if (_mpb != null)
        {
            _mpb.Clear();
            _mpb.SetColor(BossVfxMaterialUtility.PropBaseColor, color);
            _mpb.SetColor(BossVfxMaterialUtility.PropColor, color);
            line.SetPropertyBlock(_mpb);
        }
    }

    private void SetLineEnabled(LineRenderer line, bool isEnabled)
    {
        if (line != null && line.enabled != isEnabled)
        {
            line.enabled = isEnabled;
        }
    }
}
