using UnityEngine;

public class BossCoreShockwaveVfx
{
    private const int ParticleBurstCount = 96;
    private const float WaveDuration = 0.38f;
    private const float RingDuration = 0.34f;
    private const float RingStartRadius = 0.75f;
    private const float DomeStartRadius = 0.70f;

    private GameObject _rootObject;
    private ParticleSystem _burstParticles;
    private Material _particleMaterial;
    private Texture2D _particleTexture;

    private GameObject _waveDomeObject;
    private MeshRenderer _waveDomeRenderer;
    private Material _waveDomeMaterial;
    private bool _domeHasBaseColor;
    private bool _domeHasLegacyColor;
    private bool _hasDomeColor;
    private Color _lastDomeColor;

    private GameObject _waveRingObject;
    private Mesh _waveRingMesh;
    private MeshRenderer _waveRingRenderer;
    private Material _waveRingMaterial;
    private bool _ringHasBaseColor;
    private bool _ringHasLegacyColor;
    private bool _hasRingColor;
    private Color _lastRingColor;

    private bool _isWaveActive;
    private float _waveElapsed;
    private float _waveTargetRadius;
    private Vector3 _waveOrigin;
    private float _arenaFloorY;

    public bool IsWaveActive
    {
        get { return _isWaveActive; }
    }

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _rootObject = new GameObject(ownerName + "_CoreShockwaveVfx");
        if (parentTransform != null)
        {
            _rootObject.transform.SetParent(parentTransform, true);
        }

        _burstParticles = BossCoreShockwaveVfxBuilder.BuildParticleSystem(
            _rootObject.transform,
            out _particleMaterial,
            out _particleTexture
        );

        BossCoreShockwaveVfxBuilder.BuildExpandingWaveDome(
            _rootObject.transform,
            out _waveDomeObject,
            out _waveDomeRenderer,
            out _waveDomeMaterial
        );

        BossCoreShockwaveVfxBuilder.BuildExpandingWaveRing(
            _rootObject.transform,
            out _waveRingObject,
            out _waveRingMesh,
            out _waveRingRenderer,
            out _waveRingMaterial
        );

        CacheMaterialPropertyFlags();
    }

    public void TriggerCoreBurst(Vector3 coreWorldPosition, float blastRadius, float arenaFloorY)
    {
        if (_rootObject == null)
        {
            return;
        }

        float safeRadius = blastRadius;
        if (safeRadius < 2.0f)
        {
            safeRadius = 2.0f;
        }

        _waveOrigin = coreWorldPosition;
        _waveTargetRadius = safeRadius;
        _arenaFloorY = arenaFloorY;
        _waveElapsed = 0f;
        _isWaveActive = true;
        _hasDomeColor = false;
        _hasRingColor = false;

        if (_burstParticles != null)
        {
            _burstParticles.transform.position = coreWorldPosition;
            ParticleSystem.MainModule main = _burstParticles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(safeRadius * 1.95f, safeRadius * 2.65f);
            _burstParticles.Emit(ParticleBurstCount);
        }

        if (_waveDomeRenderer != null)
        {
            _waveDomeObject.transform.position = coreWorldPosition;
            _waveDomeObject.transform.localScale = new Vector3(DomeStartRadius * 2f, DomeStartRadius * 2f, DomeStartRadius * 2f);
            _waveDomeRenderer.enabled = true;
        }

        if (_waveRingRenderer != null)
        {
            _waveRingObject.transform.position = coreWorldPosition;
            _waveRingObject.transform.localScale = new Vector3(RingStartRadius, 1f, RingStartRadius);
            _waveRingRenderer.enabled = true;
        }
    }

    public void Tick(float dt)
    {
        if (_isWaveActive == false)
        {
            return;
        }

        _waveElapsed = _waveElapsed + dt;
        float domeProgress = Mathf.Clamp01(_waveElapsed / WaveDuration);
        float ringProgress = Mathf.Clamp01(_waveElapsed / RingDuration);

        UpdateWaveDome(domeProgress);
        UpdateWaveRing(ringProgress);

        if (_waveElapsed >= WaveDuration)
        {
            _isWaveActive = false;
            if (_waveDomeRenderer != null)
            {
                _waveDomeRenderer.enabled = false;
            }
            if (_waveRingRenderer != null)
            {
                _waveRingRenderer.enabled = false;
            }
        }
    }

    public void ResetImmediate()
    {
        _isWaveActive = false;
        _waveElapsed = 0f;

        if (_waveDomeRenderer != null)
        {
            _waveDomeRenderer.enabled = false;
        }

        if (_waveRingRenderer != null)
        {
            _waveRingRenderer.enabled = false;
        }

        if (_burstParticles != null)
        {
            _burstParticles.Clear(true);
        }
    }

    public void Dispose()
    {
        if (_rootObject != null)
        {
            Object.Destroy(_rootObject);
            _rootObject = null;
        }

        if (_waveRingMesh != null)
        {
            Object.Destroy(_waveRingMesh);
            _waveRingMesh = null;
        }

        BossVfxMaterialUtility.DestroyMaterial(ref _particleMaterial);
        BossVfxMaterialUtility.DestroyMaterial(ref _waveDomeMaterial);
        BossVfxMaterialUtility.DestroyMaterial(ref _waveRingMaterial);

        if (_particleTexture != null)
        {
            Object.Destroy(_particleTexture);
            _particleTexture = null;
        }

        _burstParticles = null;
        _waveDomeObject = null;
        _waveDomeRenderer = null;
        _waveRingObject = null;
        _waveRingRenderer = null;
        _isWaveActive = false;
        _hasDomeColor = false;
        _hasRingColor = false;
    }

    private void CacheMaterialPropertyFlags()
    {
        _hasDomeColor = false;
        _hasRingColor = false;

        if (_waveDomeMaterial != null)
        {
            _domeHasBaseColor = _waveDomeMaterial.HasProperty(BossVfxMaterialUtility.PropBaseColor);
            _domeHasLegacyColor = _waveDomeMaterial.HasProperty(BossVfxMaterialUtility.PropColor);
        }

        if (_waveRingMaterial != null)
        {
            _ringHasBaseColor = _waveRingMaterial.HasProperty(BossVfxMaterialUtility.PropBaseColor);
            _ringHasLegacyColor = _waveRingMaterial.HasProperty(BossVfxMaterialUtility.PropColor);
        }
    }

    private void UpdateWaveDome(float progress)
    {
        if (_waveDomeObject == null || _waveDomeRenderer == null)
        {
            return;
        }

        float inv = 1f - progress;
        float eased = 1f - (inv * inv * inv);
        float radius = Mathf.Lerp(DomeStartRadius, _waveTargetRadius, eased);
        float verticalScale = radius * Mathf.Lerp(1.0f, 0.42f, eased);

        _waveDomeObject.transform.position = _waveOrigin;
        _waveDomeObject.transform.localScale = new Vector3(radius * 2f, verticalScale * 2f, radius * 2f);

        Color domeColor = EvaluateArcaneBlastColor(progress);
        float alpha = Mathf.Lerp(0.36f, 0.0f, progress * progress);
        float boost = Mathf.Lerp(1.85f, 1.15f, progress);
        Color hdrColor = new Color(domeColor.r * boost, domeColor.g * boost, domeColor.b * boost, alpha);

        ApplyCachedTransparentColor(
            _waveDomeMaterial,
            _domeHasBaseColor,
            _domeHasLegacyColor,
            hdrColor,
            ref _hasDomeColor,
            ref _lastDomeColor
        );
    }

    private void UpdateWaveRing(float progress)
    {
        if (_waveRingObject == null || _waveRingRenderer == null)
        {
            return;
        }

        if (progress >= 1f)
        {
            _waveRingRenderer.enabled = false;
            return;
        }

        float inv = 1f - progress;
        float eased = 1f - (inv * inv * inv);
        float radius = Mathf.Lerp(RingStartRadius, _waveTargetRadius, eased);
        float ringY = Mathf.Lerp(_waveOrigin.y, _arenaFloorY + 1.15f, eased);
        float thicknessY = Mathf.Lerp(1.35f, 0.28f, progress);

        _waveRingObject.transform.position = new Vector3(_waveOrigin.x, ringY, _waveOrigin.z);
        _waveRingObject.transform.localScale = new Vector3(radius, thicknessY, radius);

        Color ringColor = EvaluateArcaneBlastColor(progress);
        float alpha = Mathf.Lerp(0.84f, 0.0f, progress * progress);
        float boost = Mathf.Lerp(2.3f, 1.35f, progress);
        Color hdrColor = new Color(ringColor.r * boost, ringColor.g * boost, ringColor.b * boost, alpha);

        ApplyCachedTransparentColor(
            _waveRingMaterial,
            _ringHasBaseColor,
            _ringHasLegacyColor,
            hdrColor,
            ref _hasRingColor,
            ref _lastRingColor
        );
    }

    private Color EvaluateArcaneBlastColor(float progress)
    {
        Color cyanCore = new Color(0.18f, 0.78f, 1.0f, 1f);
        Color violetMid = new Color(0.56f, 0.16f, 0.92f, 1f);
        Color crimsonEdge = new Color(0.92f, 0.04f, 0.06f, 1f);

        if (progress < 0.45f)
        {
            return Color.Lerp(cyanCore, violetMid, progress / 0.45f);
        }

        return Color.Lerp(violetMid, crimsonEdge, (progress - 0.45f) / 0.55f);
    }

    private void ApplyCachedTransparentColor(
        Material mat,
        bool hasBaseColor,
        bool hasLegacyColor,
        Color color,
        ref bool hasWritten,
        ref Color lastColor)
    {
        if (mat == null)
        {
            return;
        }

        if (hasWritten == true && BossVfxMaterialUtility.ColorsAreClose(lastColor, color, BossVfxMaterialUtility.ChangeEpsilon) == true)
        {
            return;
        }

        hasWritten = true;
        lastColor = color;

        if (hasBaseColor == true)
        {
            mat.SetColor(BossVfxMaterialUtility.PropBaseColor, color);
        }
        else if (hasLegacyColor == true)
        {
            mat.SetColor(BossVfxMaterialUtility.PropColor, color);
        }
    }
}
