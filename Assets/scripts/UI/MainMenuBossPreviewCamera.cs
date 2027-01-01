using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class MainMenuBossPreviewCamera
{
    private const int PreviewWidth = 512;
    private const int PreviewHeight = 160;
    private const float HoverSwayAmplitudeX = 0.42f;
    private const float HoverSwayAmplitudeY = 0.14f;
    private const float HoverSwaySpeed = 1.15f;

    private readonly Dictionary<BossArchetypeId, Texture2D> _capturedStills = new Dictionary<BossArchetypeId, Texture2D>();

    private MainMenuDioramaController _diorama;
    private MainMenuBossBannerSprites _sprites;
    private GameObject _cameraObject;
    private Camera _previewCamera;
    private RenderTexture _liveTexture;

    private bool _hasHoveredBoss;
    private BossArchetypeId _hoveredArchetype = BossArchetypeId.CorruptedTree;
    private float _hoverElapsed;
    private bool _isLiveActive;

    public event Action<BossArchetypeId> OnStillPortraitCaptured;

    public Texture LiveTexture
    {
        get { return _liveTexture; }
    }

    public bool IsLivePreviewActiveFor(BossArchetypeId archetype)
    {
        if (_isLiveActive == true && _hasHoveredBoss == true && _hoveredArchetype == archetype)
        {
            return true;
        }

        return false;
    }

    public void Initialize(Transform ownerTransform, MainMenuDioramaController diorama, MainMenuBossBannerSprites sprites)
    {
        _diorama = diorama;
        _sprites = sprites;

        _liveTexture = new RenderTexture(PreviewWidth, PreviewHeight, 16, RenderTextureFormat.ARGB32);
        _liveTexture.name = "BossBannerLivePreviewRT";
        _liveTexture.filterMode = FilterMode.Bilinear;
        _liveTexture.wrapMode = TextureWrapMode.Clamp;
        _liveTexture.Create();

        _cameraObject = new GameObject("BossBannerPreviewCamera");
        if (ownerTransform != null)
        {
            _cameraObject.transform.SetParent(ownerTransform, false);
        }

        _previewCamera = _cameraObject.AddComponent<Camera>();
        _previewCamera.clearFlags = CameraClearFlags.Skybox;
        _previewCamera.nearClipPlane = 0.25f;
        _previewCamera.farClipPlane = 220f;
        _previewCamera.depth = -10f;
        _previewCamera.targetTexture = _liveTexture;
        _previewCamera.enabled = false;

        UniversalAdditionalCameraData urpData = _cameraObject.GetComponent<UniversalAdditionalCameraData>();
        if (urpData == null)
        {
            urpData = _cameraObject.AddComponent<UniversalAdditionalCameraData>();
        }
        urpData.renderShadows = true;
        urpData.renderPostProcessing = false;
    }

    public void SetHoveredBoss(BossArchetypeId archetype, bool hovered)
    {
        if (hovered == true)
        {
            if (_hasHoveredBoss == false || _hoveredArchetype != archetype)
            {
                _hoverElapsed = 0f;
            }
            _hasHoveredBoss = true;
            _hoveredArchetype = archetype;
            UpdateLiveCameraState();
            return;
        }

        if (_hasHoveredBoss == true && _hoveredArchetype == archetype)
        {
            _hasHoveredBoss = false;
            _hoverElapsed = 0f;
            UpdateLiveCameraState();
        }
    }

    public void ClearHover()
    {
        _hasHoveredBoss = false;
        _hoverElapsed = 0f;
        UpdateLiveCameraState();
    }

    public Texture GetStillPortrait(BossArchetypeId archetype)
    {
        Texture2D captured;
        if (_capturedStills.TryGetValue(archetype, out captured) == true && captured != null)
        {
            return captured;
        }

        if (_sprites != null)
        {
            return _sprites.GetFallbackPortrait(archetype);
        }

        return null;
    }

    public void Tick(float unscaledDeltaTime)
    {
        if (_diorama == null || _previewCamera == null || _liveTexture == null)
        {
            return;
        }

        if (_diorama.IsDioramaLoaded == true)
        {
            TryCaptureStillForLoadedScene();
        }

        UpdateLiveCameraState();

        if (_isLiveActive == true)
        {
            _hoverElapsed = _hoverElapsed + unscaledDeltaTime;
            BossArchetypeDefinition def = BossArchetypeCatalog.Get(_hoveredArchetype);
            ApplyCameraPose(def, _hoverElapsed);
        }
    }

    public void Dispose()
    {
        if (_previewCamera != null)
        {
            _previewCamera.enabled = false;
            _previewCamera.targetTexture = null;
        }

        if (_cameraObject != null)
        {
            UnityEngine.Object.Destroy(_cameraObject);
            _cameraObject = null;
            _previewCamera = null;
        }

        if (_liveTexture != null)
        {
            _liveTexture.Release();
            UnityEngine.Object.Destroy(_liveTexture);
            _liveTexture = null;
        }

        foreach (KeyValuePair<BossArchetypeId, Texture2D> pair in _capturedStills)
        {
            if (pair.Value != null)
            {
                UnityEngine.Object.Destroy(pair.Value);
            }
        }
        _capturedStills.Clear();
    }

    private void TryCaptureStillForLoadedScene()
    {
        string loadedScene = _diorama.CurrentSceneName;
        if (string.IsNullOrEmpty(loadedScene) == true)
        {
            return;
        }

        List<BossArchetypeDefinition> all = BossArchetypeCatalog.GetAll();
        for (int i = 0; i < all.Count; i++)
        {
            BossArchetypeDefinition def = all[i];
            if (def == null || def.IsPlayable == false)
            {
                continue;
            }

            if (def.CombatSceneName != loadedScene)
            {
                continue;
            }

            if (_capturedStills.ContainsKey(def.Id) == true && _capturedStills[def.Id] != null)
            {
                continue;
            }

            CaptureSingleStillFrame(def);
        }
    }

    private void CaptureSingleStillFrame(BossArchetypeDefinition def)
    {
        ApplyCameraPose(def, 0f);

        bool wasEnabled = _previewCamera.enabled;
        _previewCamera.enabled = false;
        _previewCamera.Render();

        RenderTexture previousActive = RenderTexture.active;
        RenderTexture.active = _liveTexture;

        Texture2D still = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false);
        still.name = "BossStillPortrait_" + def.Id.ToString();
        still.wrapMode = TextureWrapMode.Clamp;
        still.filterMode = FilterMode.Bilinear;
        still.ReadPixels(new Rect(0f, 0f, PreviewWidth, PreviewHeight), 0, 0);
        still.Apply();

        RenderTexture.active = previousActive;
        _previewCamera.enabled = wasEnabled;

        _capturedStills[def.Id] = still;
        if (OnStillPortraitCaptured != null)
        {
            OnStillPortraitCaptured.Invoke(def.Id);
        }
    }

    private void UpdateLiveCameraState()
    {
        bool shouldBeLive = false;
        if (_hasHoveredBoss == true && _diorama != null && _diorama.IsDioramaLoaded == true)
        {
            BossArchetypeDefinition def = BossArchetypeCatalog.Get(_hoveredArchetype);
            if (def != null && def.IsPlayable == true && def.CombatSceneName == _diorama.CurrentSceneName)
            {
                shouldBeLive = true;
            }
        }

        _isLiveActive = shouldBeLive;
        if (_previewCamera != null && _previewCamera.enabled != shouldBeLive)
        {
            if (shouldBeLive == true)
            {
                BossArchetypeDefinition def = BossArchetypeCatalog.Get(_hoveredArchetype);
                ApplyCameraPose(def, _hoverElapsed);
            }
            _previewCamera.enabled = shouldBeLive;
        }
    }

    private void ApplyCameraPose(BossArchetypeDefinition def, float elapsedSeconds)
    {
        if (def == null || _previewCamera == null || _diorama == null)
        {
            return;
        }

        Vector3 origin = _diorama.ArenaOrigin;
        float swayX = Mathf.Sin(elapsedSeconds * HoverSwaySpeed) * HoverSwayAmplitudeX;
        float swayY = Mathf.Sin(elapsedSeconds * HoverSwaySpeed * 0.7f) * HoverSwayAmplitudeY;

        Vector3 camPos = origin + def.PortraitCameraOffset + new Vector3(swayX, swayY, 0f);
        Vector3 lookTarget = origin + def.PortraitLookOffset;

        _previewCamera.fieldOfView = def.PortraitFieldOfView;
        _previewCamera.transform.position = camPos;
        _previewCamera.transform.LookAt(lookTarget);
    }
}
