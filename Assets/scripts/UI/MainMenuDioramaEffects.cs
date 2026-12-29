using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class MainMenuDioramaEffects
{
    private const float MenuVolumePriority = 50f;
    private const int MaxSnapshotWidth = 1280;

    private GameObject _volumeObject;
    private Volume _volume;
    private VolumeProfile _runtimeProfile;
    private DepthOfField _depthOfField;
    private Vignette _vignette;

    private UnityEngine.UI.RawImage _dissolveOverlay;
    private RenderTexture _snapshotTexture;
    private bool _isDissolving;
    private float _dissolveElapsed;
    private float _dissolveDuration = 1.35f;

    public bool IsDissolving
    {
        get { return _isDissolving; }
    }

    public bool HasActiveBlurVolume
    {
        get { return _volume != null && _volume.enabled == true && _depthOfField != null && _depthOfField.active == true; }
    }

    public float DissolveAlpha
    {
        get
        {
            if (_dissolveOverlay == null || _dissolveOverlay.gameObject.activeSelf == false) { return 0f; }
            return _dissolveOverlay.color.a;
        }
    }

    public void Initialize(Transform hostTransform, UnityEngine.UI.RawImage dissolveOverlay, float blurMaxRadius, float vignetteIntensity)
    {
        _dissolveOverlay = dissolveOverlay;
        if (_dissolveOverlay != null)
        {
            _dissolveOverlay.color = new Color(1f, 1f, 1f, 0f);
            _dissolveOverlay.gameObject.SetActive(false);
        }

        CreateBlurVolume(hostTransform, blurMaxRadius, vignetteIntensity);
    }

    public void BeginCrossfadeFromCurrentCamera(Camera sourceCamera, float durationSeconds)
    {
        if (sourceCamera == null || _dissolveOverlay == null)
        {
            return;
        }

        EnsureSnapshotTexture();
        if (_snapshotTexture == null)
        {
            return;
        }

        RenderTexture previousTarget = sourceCamera.targetTexture;
        sourceCamera.targetTexture = _snapshotTexture;
        sourceCamera.Render();
        sourceCamera.targetTexture = previousTarget;

        _dissolveOverlay.texture = _snapshotTexture;
        _dissolveOverlay.color = new Color(1f, 1f, 1f, 1f);
        _dissolveOverlay.gameObject.SetActive(true);

        _dissolveDuration = Mathf.Max(0.15f, durationSeconds);
        _dissolveElapsed = 0f;
        _isDissolving = true;
    }

    public void TickDissolve(float unscaledDeltaTime)
    {
        if (_isDissolving == false)
        {
            return;
        }

        _dissolveElapsed = _dissolveElapsed + unscaledDeltaTime;
        float u = Mathf.Clamp01(_dissolveElapsed / Mathf.Max(0.1f, _dissolveDuration));
        float smooth = u * u * (3f - (2f * u));
        float alpha = 1.0f - smooth;

        if (_dissolveOverlay != null)
        {
            _dissolveOverlay.color = new Color(1f, 1f, 1f, alpha);
        }

        if (u >= 1f)
        {
            CancelDissolve();
        }
    }

    public void CancelDissolve()
    {
        _isDissolving = false;
        _dissolveElapsed = 0f;
        if (_dissolveOverlay != null)
        {
            _dissolveOverlay.color = new Color(1f, 1f, 1f, 0f);
            _dissolveOverlay.gameObject.SetActive(false);
        }
    }

    public void Dispose()
    {
        CancelDissolve();

        if (_dissolveOverlay != null)
        {
            _dissolveOverlay.texture = null;
            _dissolveOverlay = null;
        }

        if (_snapshotTexture != null)
        {
            _snapshotTexture.Release();
            Object.Destroy(_snapshotTexture);
            _snapshotTexture = null;
        }

        if (_runtimeProfile != null)
        {
            Object.Destroy(_runtimeProfile);
            _runtimeProfile = null;
        }

        if (_volumeObject != null)
        {
            Object.Destroy(_volumeObject);
            _volumeObject = null;
        }

        _volume = null;
        _depthOfField = null;
        _vignette = null;
    }

    private void CreateBlurVolume(Transform hostTransform, float blurMaxRadius, float vignetteIntensity)
    {
        if (hostTransform == null)
        {
            return;
        }

        _volumeObject = new GameObject("MainMenuBlurVolume");
        _volumeObject.layer = 0; // Default layer — always matched by Main Camera volumeLayerMask
        _volumeObject.transform.SetParent(hostTransform, false);

        _volume = _volumeObject.AddComponent<Volume>();
        _volume.isGlobal = true;
        _volume.priority = MenuVolumePriority;
        _volume.weight = 1f;

        _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        _runtimeProfile.name = "MainMenuDioramaBlurProfile";

        _depthOfField = _runtimeProfile.Add<DepthOfField>(true);
        if (blurMaxRadius > 0.01f)
        {
            _depthOfField.active = true;
            _depthOfField.mode.overrideState = true;
            _depthOfField.mode.value = DepthOfFieldMode.Gaussian;

            _depthOfField.gaussianStart.overrideState = true;
            _depthOfField.gaussianStart.value = 0.0f;

            _depthOfField.gaussianEnd.overrideState = true;
            _depthOfField.gaussianEnd.value = 3.5f;

            _depthOfField.gaussianMaxRadius.overrideState = true;
            _depthOfField.gaussianMaxRadius.value = Mathf.Clamp(blurMaxRadius, 0.5f, 1.5f);
        }
        else
        {
            _depthOfField.active = false;
        }

        _vignette = _runtimeProfile.Add<Vignette>(true);
        if (vignetteIntensity > 0.001f)
        {
            _vignette.active = true;
            _vignette.color.overrideState = true;
            _vignette.color.value = Color.black;
            _vignette.intensity.overrideState = true;
            _vignette.intensity.value = Mathf.Clamp01(vignetteIntensity);
            _vignette.smoothness.overrideState = true;
            _vignette.smoothness.value = 0.45f;
        }
        else
        {
            _vignette.active = false;
        }

        _volume.sharedProfile = _runtimeProfile;
    }

    private void EnsureSnapshotTexture()
    {
        int screenW = Mathf.Max(320, Screen.width);
        int screenH = Mathf.Max(180, Screen.height);
        int targetW = screenW;
        int targetH = screenH;

        if (targetW > MaxSnapshotWidth)
        {
            float scale = (float)MaxSnapshotWidth / (float)targetW;
            targetW = MaxSnapshotWidth;
            targetH = Mathf.Max(180, Mathf.RoundToInt(screenH * scale));
        }

        if (_snapshotTexture != null && _snapshotTexture.width == targetW && _snapshotTexture.height == targetH)
        {
            return;
        }

        if (_snapshotTexture != null)
        {
            _snapshotTexture.Release();
            Object.Destroy(_snapshotTexture);
        }

        _snapshotTexture = new RenderTexture(targetW, targetH, 24, RenderTextureFormat.Default);
        _snapshotTexture.name = "MainMenuDioramaDissolveRT";
        _snapshotTexture.filterMode = FilterMode.Bilinear;
        _snapshotTexture.wrapMode = TextureWrapMode.Clamp;
        _snapshotTexture.Create();
    }
}
