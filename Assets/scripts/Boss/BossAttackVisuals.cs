using UnityEngine;
using UnityEngine.Rendering;

public class BossAttackVisuals
{
    private const int RuneTextureResolution = 1024;
    // Sit 4mm above PermanentCarvedSigil (0.064m) with higher renderQueue (2990 > 2985) for zero parallax drift & zero z-fighting
    private const float RuneFloorHeightOffset = 0.068f;

    private static readonly int RevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int FadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int SlabMaskTexId = Shader.PropertyToID("_SlabMaskTex");
    private static readonly int SlabCenterXZId = Shader.PropertyToID("_SlabCenterXZ");
    private static readonly int SlabWorldRadiusId = Shader.PropertyToID("_SlabWorldRadius");
    private static readonly int UseSlabMaskId = Shader.PropertyToID("_UseSlabMask");
    private static readonly int ActiveBlastFractionId = Shader.PropertyToID("_ActiveBlastFraction");
    private static readonly int UnlitGroovePreviewId = Shader.PropertyToID("_UnlitGroovePreview");

    private GameObject _shockwaveRuneObject;
    private Mesh _shockwaveRuneMesh;
    private MeshRenderer _shockwaveRuneRenderer;
    private Material _shockwaveRuneMaterial;
    private Texture2D _shockwaveRuneTexture;
    private bool _ownsShockwaveRuneTexture;
    private bool _hasPermanentArenaSigil;
    private Vector3 _permanentSigilCenterXZ;
    private float _permanentSlabRadius;
    private BossOuterRuptureRingVisual _outerRingVisual;
    private BossCoreShockwaveVfx _coreShockwaveVfx;

    public Transform ShockwaveRingTransform
    {
        get
        {
            if (_shockwaveRuneObject != null)
            {
                return _shockwaveRuneObject.transform;
            }

            return null;
        }
    }

    public MeshRenderer ShockwaveRingRenderer
    {
        get { return _shockwaveRuneRenderer; }
    }

    public void InitializeShockwaveVisual(
        Transform parentTransform,
        string ownerName,
        Material shockwaveMaterial,
        Renderer[] telegraphRenderers)
    {
        Dispose();

        _shockwaveRuneObject = new GameObject(ownerName + "_ShockwaveRuneCircle");
        if (parentTransform != null)
        {
            _shockwaveRuneObject.transform.SetParent(parentTransform, true);
        }

        MeshFilter meshFilter = _shockwaveRuneObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = _shockwaveRuneObject.AddComponent<MeshRenderer>();

        _shockwaveRuneMesh = CreateFloorQuadMesh();
        meshFilter.sharedMesh = _shockwaveRuneMesh;

        _shockwaveRuneMaterial = CreateFloorRuneMaterial(shockwaveMaterial, telegraphRenderers);

        if (_shockwaveRuneMaterial != null)
        {
            meshRenderer.sharedMaterial = _shockwaveRuneMaterial;
        }

        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.enabled = false;

        _shockwaveRuneRenderer = meshRenderer;

        _outerRingVisual = new BossOuterRuptureRingVisual();
        _outerRingVisual.Initialize(parentTransform, ownerName);

        _coreShockwaveVfx = new BossCoreShockwaveVfx();
        _coreShockwaveVfx.Initialize(parentTransform, ownerName);
    }

    public void SetShockwaveRuneEnabled(bool isEnabled)
    {
        if (_shockwaveRuneRenderer == null)
        {
            return;
        }

        _shockwaveRuneRenderer.enabled = isEnabled;
    }

    public void UpdateShockwaveRuneVisual(
        Vector3 origin,
        float floorY,
        float targetRadius,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (_shockwaveRuneObject == null)
        {
            return;
        }

        float safeRadius = targetRadius;
        if (safeRadius < 0.5f)
        {
            safeRadius = 0.5f;
        }

        float quadWorldRadius;
        float activeBlastFraction;
        Vector3 quadPos;

        if (_hasPermanentArenaSigil == true && _permanentSlabRadius > 0.5f && safeRadius <= (_permanentSlabRadius + 0.05f))
        {
            // Lock 1:1 to the permanent carved sigil so every glowing rune sits pixel-for-pixel inside its carved stone groove
            quadWorldRadius = _permanentSlabRadius / BossFloorRuneTextureGenerator.OuterSealNormalizedRadius;
            activeBlastFraction = Mathf.Clamp(safeRadius / _permanentSlabRadius, 0.05f, 1.0f);
            quadPos = new Vector3(_permanentSigilCenterXZ.x, floorY + RuneFloorHeightOffset, _permanentSigilCenterXZ.z);
        }
        else
        {
            // Fallback for arenas without a permanent carved sigil or custom blasts wider than the ritual slab
            quadWorldRadius = safeRadius / BossFloorRuneTextureGenerator.OuterSealNormalizedRadius;
            activeBlastFraction = 1.0f;
            quadPos = new Vector3(origin.x, floorY + RuneFloorHeightOffset, origin.z);
        }

        _shockwaveRuneObject.transform.position = quadPos;
        _shockwaveRuneObject.transform.rotation = Quaternion.identity;
        _shockwaveRuneObject.transform.localScale = new Vector3(quadWorldRadius, 1f, quadWorldRadius);

        if (_shockwaveRuneMaterial != null)
        {
            _shockwaveRuneMaterial.SetFloat(ActiveBlastFractionId, activeBlastFraction);
            _shockwaveRuneMaterial.SetFloat(RevealProgressId, Mathf.Clamp(revealProgress, 0f, 1.25f));
            _shockwaveRuneMaterial.SetFloat(FadeAlphaId, Mathf.Clamp01(fadeAlpha));
            _shockwaveRuneMaterial.SetFloat(FlashAmountId, Mathf.Clamp01(flashAmount));
        }
    }

    public void SetOuterRingEnabled(bool isEnabled)
    {
        if (_outerRingVisual == null)
        {
            return;
        }

        _outerRingVisual.SetEnabled(isEnabled);
    }

    public void UpdateOuterRingVisual(
        Vector3 origin,
        float groundY,
        float innerRadius,
        float outerRadius,
        float heightScale,
        Color ringColor)
    {
        if (_outerRingVisual == null)
        {
            return;
        }

        _outerRingVisual.UpdateVisual(
            origin,
            groundY,
            innerRadius,
            outerRadius,
            heightScale,
            ringColor
        );
    }

    public void TriggerCoreShockwaveBurst(Vector3 coreWorldPosition, float blastRadius, float arenaFloorY)
    {
        if (_coreShockwaveVfx == null)
        {
            return;
        }

        _coreShockwaveVfx.TriggerCoreBurst(coreWorldPosition, blastRadius, arenaFloorY);
    }

    public void TickVfx(float dt)
    {
        if (_coreShockwaveVfx != null)
        {
            _coreShockwaveVfx.Tick(dt);
        }
    }

    public void ResetVfxImmediate()
    {
        if (_coreShockwaveVfx != null)
        {
            _coreShockwaveVfx.ResetImmediate();
        }
    }

    public void Dispose()
    {
        if (_shockwaveRuneMesh != null)
        {
            Object.Destroy(_shockwaveRuneMesh);
            _shockwaveRuneMesh = null;
        }

        if (_shockwaveRuneMaterial != null)
        {
            Object.Destroy(_shockwaveRuneMaterial);
            _shockwaveRuneMaterial = null;
        }

        if (_shockwaveRuneTexture != null)
        {
            if (_ownsShockwaveRuneTexture == true)
            {
                Object.Destroy(_shockwaveRuneTexture);
            }
            _shockwaveRuneTexture = null;
            _ownsShockwaveRuneTexture = false;
        }

        _hasPermanentArenaSigil = false;
        _permanentSlabRadius = 0f;

        if (_shockwaveRuneObject != null)
        {
            Object.Destroy(_shockwaveRuneObject);
            _shockwaveRuneObject = null;
        }

        if (_outerRingVisual != null)
        {
            _outerRingVisual.Dispose();
            _outerRingVisual = null;
        }

        if (_coreShockwaveVfx != null)
        {
            _coreShockwaveVfx.Dispose();
            _coreShockwaveVfx = null;
        }

        _shockwaveRuneRenderer = null;
    }

    private Material CreateFloorRuneMaterial(Material fallbackMaterial, Renderer[] telegraphRenderers)
    {
        Shader runeShader = Shader.Find("BossRush/BossFloorRuneShockwave");
        if (runeShader != null)
        {
            Material mat = new Material(runeShader);
            mat.name = "BossFloorRuneShockwaveMat";
            mat.renderQueue = 2990;
            mat.SetFloat(RevealProgressId, 0f);
            mat.SetFloat(FadeAlphaId, 0f);
            mat.SetFloat(FlashAmountId, 0f);
            mat.SetFloat(ActiveBlastFractionId, 1.0f);

            bool syncedWithArena = TrySyncWithPermanentArenaSigil(mat);
            if (syncedWithArena == false)
            {
                _shockwaveRuneTexture = BossFloorRuneTextureGenerator.Generate(RuneTextureResolution);
                _ownsShockwaveRuneTexture = true;
                mat.SetTexture("_MainTex", _shockwaveRuneTexture);
            }

            return mat;
        }

        if (fallbackMaterial != null)
        {
            return new Material(fallbackMaterial);
        }

        if (telegraphRenderers != null)
        {
            for (int i = 0; i < telegraphRenderers.Length; i++)
            {
                Renderer current = telegraphRenderers[i];
                if (current != null && current.sharedMaterial != null)
                {
                    return new Material(current.sharedMaterial);
                }
            }
        }

        return null;
    }

    private bool TrySyncWithPermanentArenaSigil(Material targetMat)
    {
        _hasPermanentArenaSigil = false;
        _permanentSlabRadius = 0f;
        _permanentSigilCenterXZ = Vector3.zero;

        if (targetMat == null)
        {
            return false;
        }

        GameObject permanentSigilObj = GameObject.Find("World/CavernArena/PermanentCarvedSigil");
        if (permanentSigilObj == null)
        {
            targetMat.SetFloat(UseSlabMaskId, 0f);
            return false;
        }

        MeshRenderer permanentRenderer = permanentSigilObj.GetComponent<MeshRenderer>();
        if (permanentRenderer == null || permanentRenderer.sharedMaterial == null)
        {
            targetMat.SetFloat(UseSlabMaskId, 0f);
            return false;
        }

        Material sourceMat = permanentRenderer.sharedMaterial;
        Texture sharedRuneTex = sourceMat.GetTexture("_MainTex");
        if (sharedRuneTex != null)
        {
            _shockwaveRuneTexture = sharedRuneTex as Texture2D;
            _ownsShockwaveRuneTexture = false;
            targetMat.SetTexture("_MainTex", sharedRuneTex);
        }

        if (sourceMat.HasProperty(SlabMaskTexId) == true)
        {
            Texture maskTex = sourceMat.GetTexture(SlabMaskTexId);
            if (maskTex != null)
            {
                Vector4 slabCenter = sourceMat.GetVector(SlabCenterXZId);
                float slabRadius = sourceMat.GetFloat(SlabWorldRadiusId);

                targetMat.SetTexture(SlabMaskTexId, maskTex);
                targetMat.SetVector(SlabCenterXZId, slabCenter);
                targetMat.SetFloat(SlabWorldRadiusId, slabRadius);
                targetMat.SetFloat(UseSlabMaskId, 1.0f);
                // Permanent carved decal already shows dormant stone grooves; avoid double-darkening ahead of the wave
                targetMat.SetFloat(UnlitGroovePreviewId, 0.0f);

                _hasPermanentArenaSigil = true;
                _permanentSigilCenterXZ = new Vector3(slabCenter.x, 0f, slabCenter.y);
                _permanentSlabRadius = slabRadius;
            }
            else
            {
                targetMat.SetFloat(UseSlabMaskId, 0f);
            }
        }
        else
        {
            targetMat.SetFloat(UseSlabMaskId, 0f);
        }

        return sharedRuneTex != null;
    }

    private Mesh CreateFloorQuadMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "ProceduralFloorRuneQuad";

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
}
