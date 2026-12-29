using UnityEngine;
using UnityEngine.Rendering;

public class BossAttackVisuals
{
    // Sit 4mm above PermanentCarvedSigil (0.064m) with higher renderQueue (2990 > 2985) for zero parallax drift & zero z-fighting
    private const float RuneFloorHeightOffset = 0.068f;
    private const float FloatChangeEpsilon = 0.0005f;

    private static readonly int RevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int FadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int ActiveBlastFractionId = Shader.PropertyToID("_ActiveBlastFraction");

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

    private float _lastActiveBlastFraction = -1f;
    private float _lastRevealProgress = -1f;
    private float _lastFadeAlpha = -1f;
    private float _lastFlashAmount = -1f;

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

    public Texture SharedRuneTexture
    {
        get { return _shockwaveRuneTexture; }
    }

    public static Mesh CreateUnitXZQuadMesh(string meshName)
    {
        return BossFloorSigilSyncHelper.CreateUnitXZQuadMesh(meshName);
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

        _shockwaveRuneMesh = BossFloorSigilSyncHelper.CreateUnitXZQuadMesh("ProceduralFloorRuneQuad");
        meshFilter.sharedMesh = _shockwaveRuneMesh;

        BossFloorSigilSyncResult sync = BossFloorSigilSyncHelper.CreateFloorRuneMaterial(shockwaveMaterial, telegraphRenderers);
        _shockwaveRuneMaterial = sync.Material;
        _shockwaveRuneTexture = sync.RuneTexture;
        _ownsShockwaveRuneTexture = sync.OwnsRuneTexture;
        _hasPermanentArenaSigil = sync.HasPermanentArenaSigil;
        _permanentSigilCenterXZ = sync.PermanentSigilCenterXZ;
        _permanentSlabRadius = sync.PermanentSlabRadius;
        _lastRevealProgress = 0f;
        _lastFadeAlpha = 0f;
        _lastFlashAmount = 0f;
        _lastActiveBlastFraction = 1.0f;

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
        if (_shockwaveRuneRenderer != null)
        {
            _shockwaveRuneRenderer.enabled = isEnabled;
        }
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

        ApplyShockwaveMaterialUniforms(activeBlastFraction, revealProgress, fadeAlpha, flashAmount);
    }

    public void SetOuterRingEnabled(bool isEnabled)
    {
        if (_outerRingVisual != null)
        {
            _outerRingVisual.SetEnabled(isEnabled);
        }
    }

    public void UpdateOuterRingVisual(
        Vector3 origin,
        float groundY,
        float innerRadius,
        float outerRadius,
        float heightScale,
        Color ringColor)
    {
        if (_outerRingVisual != null)
        {
            _outerRingVisual.UpdateVisual(origin, groundY, innerRadius, outerRadius, heightScale, ringColor);
        }
    }

    public void TriggerCoreShockwaveBurst(Vector3 coreWorldPosition, float blastRadius, float arenaFloorY)
    {
        if (_coreShockwaveVfx != null)
        {
            _coreShockwaveVfx.TriggerCoreBurst(coreWorldPosition, blastRadius, arenaFloorY);
        }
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
        _lastActiveBlastFraction = -1f;
        _lastRevealProgress = -1f;
        _lastFadeAlpha = -1f;
        _lastFlashAmount = -1f;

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

    private void ApplyShockwaveMaterialUniforms(
        float activeBlastFraction,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (_shockwaveRuneMaterial == null)
        {
            return;
        }

        float clampedReveal = Mathf.Clamp(revealProgress, 0f, 1.25f);
        float clampedFade = Mathf.Clamp01(fadeAlpha);
        float clampedFlash = Mathf.Clamp01(flashAmount);

        if (Mathf.Abs(activeBlastFraction - _lastActiveBlastFraction) > FloatChangeEpsilon)
        {
            _shockwaveRuneMaterial.SetFloat(ActiveBlastFractionId, activeBlastFraction);
            _lastActiveBlastFraction = activeBlastFraction;
        }

        if (Mathf.Abs(clampedReveal - _lastRevealProgress) > FloatChangeEpsilon)
        {
            _shockwaveRuneMaterial.SetFloat(RevealProgressId, clampedReveal);
            _lastRevealProgress = clampedReveal;
        }

        if (Mathf.Abs(clampedFade - _lastFadeAlpha) > FloatChangeEpsilon)
        {
            _shockwaveRuneMaterial.SetFloat(FadeAlphaId, clampedFade);
            _lastFadeAlpha = clampedFade;
        }

        if (Mathf.Abs(clampedFlash - _lastFlashAmount) > FloatChangeEpsilon)
        {
            _shockwaveRuneMaterial.SetFloat(FlashAmountId, clampedFlash);
            _lastFlashAmount = clampedFlash;
        }
    }
}
