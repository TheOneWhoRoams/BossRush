using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class BossArenaAtmosphereController : MonoBehaviour
{
    private const float TwoPi = 6.28318530718f;
    private const float EnvUpdateStep = 0.015f;

    private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int PropColor = Shader.PropertyToID("_Color");
    private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int PropIntensity = Shader.PropertyToID("_Intensity");
    private static readonly int PropSkyTint = Shader.PropertyToID("_SkyTint");
    private static readonly int PropExposure = Shader.PropertyToID("_Exposure");
    private static readonly int PropGroundColor = Shader.PropertyToID("_GroundColor");

    [Header("Scene References")]
    [SerializeField] private BossBrain bossBrain;
    [SerializeField] private BossTreeVisualController treeVisuals;
    [SerializeField] private Light directionalLight;
    [SerializeField] private Transform sunDiscTransform;
    [SerializeField] private Transform moonDiscTransform;
    [SerializeField] private Transform coronaRingTransform;
    [SerializeField] private MeshRenderer sunDiscRenderer;
    [SerializeField] private MeshRenderer moonDiscRenderer;
    [SerializeField] private MeshRenderer coronaRingRenderer;
    [SerializeField] private MeshRenderer skylightShaftRenderer;
    [SerializeField] private Transform wallRootsRoot;
    [SerializeField] private MeshRenderer permanentSigilRenderer;

    [Header("Eclipse Choreography")]
    [SerializeField] private float eclipseTransitionDuration = 2.4f;
    [SerializeField] private Vector3 moonParkedLocalPosition = new Vector3(9.5f, -0.35f, -2.5f);
    [SerializeField] private Vector3 moonEclipseLocalPosition = new Vector3(0f, -0.35f, 0f);
    [SerializeField] private float coronaDaylightScale = 0.72f;
    [SerializeField] private float coronaEclipseScale = 1.16f;

    [Header("Floor Sigil Breathing")]
    [SerializeField] private float sigilDayBreathHz = 0.28f;
    [SerializeField] private float sigilEclipseBreathHz = 0.42f;
    [SerializeField] private float sigilDayMinEmission = 0.42f;
    [SerializeField] private float sigilDayMaxEmission = 0.82f;
    [SerializeField] private float sigilEclipseMinEmission = 0.68f;
    [SerializeField] private float sigilEclipseMaxEmission = 1.38f;
    [SerializeField] private float sigilDayRipple = 0.35f;
    [SerializeField] private float sigilEclipseRipple = 0.58f;
    [SerializeField] private float sigilBloomPulseBoost = 0.35f;

    private float _eclipseProgress;
    private float _targetEclipseProgress;
    private bool _isTransitioningEclipse;
    private float _lastEnvEclipse = -1f;
    private float _veinPulsePhase;
    private float _bloomFlareTimer;
    private float _bloomFlareDuration = 0.95f;

    private bool _hasInitialEnv;
    private bool _hasRuntimeMaterials;
    private bool _hasProceduralSkybox;

    private AmbientMode _initAmbientMode;
    private Color _initAmbientSky;
    private Color _initAmbientEquator;
    private Color _initAmbientGround;
    private float _initAmbientIntensity;
    private bool _initFogEnabled;
    private FogMode _initFogMode;
    private Color _initFogColor;
    private float _initFogDensity;
    private Material _initSkyboxMat;
    private Color _initSkyTint = new Color(0.5f, 0.5f, 0.5f, 1f);
    private float _initSkyExposure = 1.3f;
    private Color _initSkyGround = new Color(0.369f, 0.349f, 0.341f, 1f);
    private Color _initLightColor = new Color(1.00f, 0.97f, 0.90f, 1f);
    private float _initLightIntensity = 2.65f;

    private Material _origSunMat;
    private Material _origMoonMat;
    private Material _origCoronaMat;
    private Material _origShaftMat;
    private Material _origWallVeinMat;

    private Material _sunMat;
    private Material _moonMat;
    private Material _coronaMat;
    private Material _shaftMat;
    private Material _wallVeinMat;
    private Material _skyboxMat;
    private MeshRenderer[] _wallVeinRenderers;
    private BossArenaSigilBreather _sigilBreather;

    public float EclipseProgress
    {
        get { return _eclipseProgress; }
    }

    private void Awake()
    {
        ResolveFallbackReferences();
        CaptureInitialEnvironment();
        CreateRuntimeMaterials();
        ApplyEclipseState(true);
        TickArenaSurfacePulses(0f);
    }

    private void OnEnable()
    {
        ResolveFallbackReferences();
        if (bossBrain != null)
        {
            bossBrain.OnPhase2Triggered += HandlePhase2Triggered;
        }
        if (treeVisuals != null)
        {
            treeVisuals.OnPhase2StateChanged += HandlePhase2StateChanged;
        }
        if (_skyboxMat != null)
        {
            RenderSettings.skybox = _skyboxMat;
        }
        if (_sigilBreather != null)
        {
            _sigilBreather.ApplyRuntimeMaterial();
        }
        ApplyEclipseState(true);
    }

    private void OnDisable()
    {
        if (bossBrain != null)
        {
            bossBrain.OnPhase2Triggered -= HandlePhase2Triggered;
        }
        if (treeVisuals != null)
        {
            treeVisuals.OnPhase2StateChanged -= HandlePhase2StateChanged;
        }
        if (_sigilBreather != null)
        {
            _sigilBreather.RestoreOriginalMaterial();
        }
        RestoreInitialEnvironment();
    }

    private void OnDestroy()
    {
        RestoreInitialEnvironment();
        RestoreAndDestroyMaterials();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (_isTransitioningEclipse == true)
        {
            float safeDur = Mathf.Max(0.05f, eclipseTransitionDuration);
            _eclipseProgress = Mathf.MoveTowards(_eclipseProgress, _targetEclipseProgress, dt / safeDur);
            bool done = Mathf.Approximately(_eclipseProgress, _targetEclipseProgress) == true;
            if (done == true)
            {
                _eclipseProgress = _targetEclipseProgress;
                _isTransitioningEclipse = false;
            }
            ApplyEclipseState(done);
        }
        else if (_eclipseProgress > 0.02f)
        {
            UpdateCoronaShimmer();
        }
        TickArenaSurfacePulses(dt);
    }

    public void TriggerBloomWallFlare(float duration)
    {
        _bloomFlareDuration = Mathf.Max(0.15f, duration);
        _bloomFlareTimer = _bloomFlareDuration;
        TickArenaSurfacePulses(0f);
    }

    public void TriggerEclipseTransition()
    {
        _targetEclipseProgress = 1f;
        _isTransitioningEclipse = true;
    }

    public void TriggerDaylightTransition()
    {
        _targetEclipseProgress = 0f;
        _isTransitioningEclipse = true;
    }

    public void SetEclipseInstant(bool isEclipse)
    {
        _isTransitioningEclipse = false;
        if (isEclipse == true)
        {
            _eclipseProgress = 1f;
            _targetEclipseProgress = 1f;
        }
        else
        {
            _eclipseProgress = 0f;
            _targetEclipseProgress = 0f;
        }
        ApplyEclipseState(true);
        TickArenaSurfacePulses(0f);
    }

    private void HandlePhase2Triggered()
    {
        TriggerEclipseTransition();
    }

    private void HandlePhase2StateChanged(bool isPhase2)
    {
        if (isPhase2 == true)
        {
            TriggerEclipseTransition();
        }
        else
        {
            TriggerDaylightTransition();
        }
    }

    private void ResolveFallbackReferences()
    {
        if (bossBrain == null)
        {
            bossBrain = FindAnyObjectByType<BossBrain>();
        }
        if (treeVisuals == null)
        {
            treeVisuals = FindAnyObjectByType<BossTreeVisualController>();
        }
        if (directionalLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    directionalLight = lights[i];
                    break;
                }
            }
        }
        if (wallRootsRoot == null)
        {
            wallRootsRoot = transform.Find("CorruptedWallRoots");
        }
        if (permanentSigilRenderer == null)
        {
            Transform sigilTransform = transform.Find("PermanentCarvedSigil");
            if (sigilTransform != null)
            {
                permanentSigilRenderer = sigilTransform.GetComponent<MeshRenderer>();
            }
        }
    }

    private void CaptureInitialEnvironment()
    {
        if (_hasInitialEnv == true)
        {
            return;
        }
        _initAmbientMode = RenderSettings.ambientMode;
        _initAmbientSky = RenderSettings.ambientSkyColor;
        _initAmbientEquator = RenderSettings.ambientEquatorColor;
        _initAmbientGround = RenderSettings.ambientGroundColor;
        _initAmbientIntensity = RenderSettings.ambientIntensity;
        _initFogEnabled = RenderSettings.fog;
        _initFogMode = RenderSettings.fogMode;
        _initFogColor = RenderSettings.fogColor;
        _initFogDensity = RenderSettings.fogDensity;
        _initSkyboxMat = RenderSettings.skybox;
        if (directionalLight != null)
        {
            _initLightColor = directionalLight.color;
            _initLightIntensity = directionalLight.intensity;
        }
        _hasInitialEnv = true;
    }

    private void RestoreInitialEnvironment()
    {
        if (_hasInitialEnv == false)
        {
            return;
        }
        RenderSettings.ambientMode = _initAmbientMode;
        RenderSettings.ambientSkyColor = _initAmbientSky;
        RenderSettings.ambientEquatorColor = _initAmbientEquator;
        RenderSettings.ambientGroundColor = _initAmbientGround;
        RenderSettings.ambientIntensity = _initAmbientIntensity;
        RenderSettings.fog = _initFogEnabled;
        RenderSettings.fogMode = _initFogMode;
        RenderSettings.fogColor = _initFogColor;
        RenderSettings.fogDensity = _initFogDensity;
        RenderSettings.skybox = _initSkyboxMat;
        if (directionalLight != null)
        {
            directionalLight.color = _initLightColor;
            directionalLight.intensity = _initLightIntensity;
        }
        _lastEnvEclipse = -1f;
    }

    private void CreateRuntimeMaterials()
    {
        if (_hasRuntimeMaterials == true)
        {
            return;
        }
        _sunMat = CloneRendererMat(sunDiscRenderer, ref _origSunMat);
        _moonMat = CloneRendererMat(moonDiscRenderer, ref _origMoonMat);
        _coronaMat = CloneRendererMat(coronaRingRenderer, ref _origCoronaMat);
        _shaftMat = CloneRendererMat(skylightShaftRenderer, ref _origShaftMat);
        InitializeWallVeinMaterial();
        InitializeSkyboxMaterial();
        if (_sigilBreather == null)
        {
            _sigilBreather = new BossArenaSigilBreather();
        }
        _sigilBreather.Initialize(permanentSigilRenderer);
        _hasRuntimeMaterials = true;
    }

    private Material CloneRendererMat(MeshRenderer target, ref Material originalSlot)
    {
        if (target == null || target.sharedMaterial == null)
        {
            return null;
        }
        originalSlot = target.sharedMaterial;
        Material clone = new Material(originalSlot);
        clone.name = originalSlot.name + "_Runtime";
        target.sharedMaterial = clone;
        return clone;
    }

    private void InitializeWallVeinMaterial()
    {
        if (wallRootsRoot == null)
        {
            _wallVeinRenderers = new MeshRenderer[0];
            return;
        }
        MeshRenderer[] all = wallRootsRoot.GetComponentsInChildren<MeshRenderer>(true);
        List<MeshRenderer> veins = new List<MeshRenderer>(all.Length);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.name.StartsWith("CorruptedVein_") == true)
            {
                veins.Add(all[i]);
                if (_origWallVeinMat == null && all[i].sharedMaterial != null)
                {
                    _origWallVeinMat = all[i].sharedMaterial;
                }
            }
        }
        _wallVeinRenderers = veins.ToArray();
        if (_origWallVeinMat != null)
        {
            _wallVeinMat = new Material(_origWallVeinMat);
            _wallVeinMat.name = _origWallVeinMat.name + "_Runtime";
            _wallVeinMat.EnableKeyword("_EMISSION");
            for (int i = 0; i < _wallVeinRenderers.Length; i++)
            {
                if (_wallVeinRenderers[i] != null)
                {
                    _wallVeinRenderers[i].sharedMaterial = _wallVeinMat;
                }
            }
        }
    }

    private void InitializeSkyboxMaterial()
    {
        if (_initSkyboxMat == null)
        {
            return;
        }
        if (_initSkyboxMat.HasProperty(PropSkyTint) == false || _initSkyboxMat.HasProperty(PropExposure) == false)
        {
            return;
        }
        _skyboxMat = new Material(_initSkyboxMat);
        _skyboxMat.name = _initSkyboxMat.name + "_RuntimeEclipse";
        _initSkyTint = _skyboxMat.GetColor(PropSkyTint);
        _initSkyExposure = _skyboxMat.GetFloat(PropExposure);
        if (_skyboxMat.HasProperty(PropGroundColor) == true)
        {
            _initSkyGround = _skyboxMat.GetColor(PropGroundColor);
        }
        _hasProceduralSkybox = true;
        RenderSettings.skybox = _skyboxMat;
    }

    private void RestoreAndDestroyMaterials()
    {
        RestoreRendererMat(sunDiscRenderer, _origSunMat);
        RestoreRendererMat(moonDiscRenderer, _origMoonMat);
        RestoreRendererMat(coronaRingRenderer, _origCoronaMat);
        RestoreRendererMat(skylightShaftRenderer, _origShaftMat);
        if (_wallVeinRenderers != null && _origWallVeinMat != null)
        {
            for (int i = 0; i < _wallVeinRenderers.Length; i++)
            {
                RestoreRendererMat(_wallVeinRenderers[i], _origWallVeinMat);
            }
        }
        DestroyMat(ref _sunMat);
        DestroyMat(ref _moonMat);
        DestroyMat(ref _coronaMat);
        DestroyMat(ref _shaftMat);
        DestroyMat(ref _wallVeinMat);
        DestroyMat(ref _skyboxMat);
        if (_sigilBreather != null)
        {
            _sigilBreather.Dispose();
            _sigilBreather = null;
        }
    }

    private void RestoreRendererMat(MeshRenderer target, Material originalMat)
    {
        if (target != null && originalMat != null)
        {
            target.sharedMaterial = originalMat;
        }
    }

    private void DestroyMat(ref Material mat)
    {
        if (mat != null)
        {
            Destroy(mat);
            mat = null;
        }
    }

    private void ApplyEclipseState(bool forceEnv)
    {
        float eased = SmoothStep01(_eclipseProgress);
        if (moonDiscTransform != null)
        {
            moonDiscTransform.localPosition = Vector3.Lerp(moonParkedLocalPosition, moonEclipseLocalPosition, eased);
        }
        if (coronaRingTransform != null)
        {
            float ringScale = Mathf.Lerp(coronaDaylightScale, coronaEclipseScale, eased);
            coronaRingTransform.localScale = new Vector3(ringScale, 1f, ringScale);
        }
        if (coronaRingRenderer != null)
        {
            coronaRingRenderer.enabled = _eclipseProgress > 0.02f;
        }
        if (_sunMat != null)
        {
            SetUnlitColor(_sunMat, new Color(1.00f, 0.92f, 0.72f, 1f) * Mathf.Lerp(2.8f, 0.20f, eased));
        }
        if (_moonMat != null)
        {
            SetUnlitColor(_moonMat, Color.Lerp(new Color(0.24f, 0.28f, 0.36f, 1f), new Color(0.015f, 0.010f, 0.022f, 1f), eased));
        }
        if (_coronaMat != null)
        {
            SetUnlitColor(_coronaMat, new Color(0.95f, 0.14f, 0.50f, 1f) * Mathf.Lerp(0.05f, 4.5f, eased));
        }
        if (_shaftMat != null)
        {
            Color shaftCol = Color.Lerp(new Color(1.00f, 0.94f, 0.78f, 0.14f), new Color(0.62f, 0.10f, 0.34f, 0.085f), eased);
            if (_shaftMat.HasProperty(PropColor) == true)
            {
                _shaftMat.SetColor(PropColor, shaftCol);
            }
            if (_shaftMat.HasProperty(PropIntensity) == true)
            {
                _shaftMat.SetFloat(PropIntensity, Mathf.Lerp(1.0f, 0.90f, eased));
            }
        }
        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(new Color(1.00f, 0.97f, 0.90f, 1f), new Color(0.70f, 0.46f, 0.84f, 1f), eased);
            directionalLight.intensity = Mathf.Lerp(2.65f, 0.55f, eased);
        }
        if (forceEnv == true || Mathf.Abs(_eclipseProgress - _lastEnvEclipse) >= EnvUpdateStep)
        {
            ApplyEnvironmentLighting(eased);
            _lastEnvEclipse = _eclipseProgress;
        }
    }

    private void ApplyEnvironmentLighting(float eased)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.46f, 0.54f, 0.66f, 1f), new Color(0.055f, 0.030f, 0.075f, 1f), eased);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.28f, 0.32f, 0.40f, 1f), new Color(0.032f, 0.018f, 0.042f, 1f), eased);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.15f, 0.16f, 0.20f, 1f), new Color(0.014f, 0.010f, 0.020f, 1f), eased);
        RenderSettings.ambientIntensity = 1.0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(new Color(0.14f, 0.17f, 0.24f, 1f), new Color(0.025f, 0.014f, 0.038f, 1f), eased);
        RenderSettings.fogDensity = Mathf.Lerp(0.0068f, 0.0072f, eased);

        if (_hasProceduralSkybox == true && _skyboxMat != null)
        {
            _skyboxMat.SetColor(PropSkyTint, Color.Lerp(_initSkyTint, new Color(0.06f, 0.025f, 0.09f, 1f), eased));
            _skyboxMat.SetFloat(PropExposure, Mathf.Lerp(_initSkyExposure, 0.25f, eased));
            if (_skyboxMat.HasProperty(PropGroundColor) == true)
            {
                _skyboxMat.SetColor(PropGroundColor, Color.Lerp(_initSkyGround, new Color(0.02f, 0.01f, 0.035f, 1f), eased));
            }
        }
    }

    private void UpdateCoronaShimmer()
    {
        if (_coronaMat == null)
        {
            return;
        }
        float eased = SmoothStep01(_eclipseProgress);
        float shimmer = 1.0f + (0.09f * Mathf.Sin(Time.time * 3.4f));
        SetUnlitColor(_coronaMat, new Color(0.95f, 0.14f, 0.50f, 1f) * (Mathf.Lerp(0.05f, 4.5f, eased) * shimmer));
    }

    private void TickArenaSurfacePulses(float dt)
    {
        float flare = EvaluateBloomFlare(dt);
        UpdateWallRootPulse(dt, flare);
        if (_sigilBreather != null)
        {
            _sigilBreather.Tick(
                dt,
                _eclipseProgress,
                flare,
                sigilDayBreathHz,
                sigilEclipseBreathHz,
                sigilDayMinEmission,
                sigilDayMaxEmission,
                sigilEclipseMinEmission,
                sigilEclipseMaxEmission,
                sigilDayRipple,
                sigilEclipseRipple,
                sigilBloomPulseBoost
            );
        }
    }

    private void UpdateWallRootPulse(float dt, float flare)
    {
        if (_wallVeinMat == null)
        {
            return;
        }
        float eased = SmoothStep01(_eclipseProgress);
        _veinPulsePhase = _veinPulsePhase + (dt * Mathf.Lerp(1.65f, 3.10f, eased));
        if (_veinPulsePhase > TwoPi)
        {
            _veinPulsePhase = _veinPulsePhase - TwoPi;
        }
        float wave = 0.5f + (0.5f * Mathf.Sin(_veinPulsePhase));
        float baseInt = Mathf.Lerp(Mathf.Lerp(0.22f, 0.38f, wave), Mathf.Lerp(3.40f, 4.90f, wave), eased);
        Color tint = Color.Lerp(new Color(0.58f, 0.08f, 0.28f, 1f), new Color(1.00f, 0.10f, 0.40f, 1f), eased);

        float finalInt = baseInt;
        if (flare > 0.001f)
        {
            tint = Color.Lerp(tint, new Color(1.00f, 0.14f, 0.46f, 1f), flare);
            finalInt = Mathf.Lerp(baseInt, Mathf.Lerp(4.20f, 5.80f, eased), flare);
        }

        if (_wallVeinMat.HasProperty(PropEmissionColor) == true)
        {
            _wallVeinMat.SetColor(PropEmissionColor, tint * finalInt);
        }
        if (_wallVeinMat.HasProperty(PropBaseColor) == true)
        {
            float baseShift = Mathf.Clamp01((eased * 0.65f) + (flare * 0.75f));
            _wallVeinMat.SetColor(PropBaseColor, Color.Lerp(new Color(0.34f, 0.07f, 0.18f, 1f), new Color(0.72f, 0.12f, 0.32f, 1f), baseShift));
        }
    }

    private float EvaluateBloomFlare(float dt)
    {
        if (_bloomFlareTimer <= 0f)
        {
            return 0f;
        }
        if (dt > 0f)
        {
            _bloomFlareTimer = Mathf.Max(0f, _bloomFlareTimer - dt);
        }
        float remaining = Mathf.Clamp01(_bloomFlareTimer / Mathf.Max(0.05f, _bloomFlareDuration));
        float elapsed = 1.0f - remaining;
        if (elapsed < 0.18f)
        {
            return Mathf.Lerp(0.92f, 1.0f, elapsed / 0.18f);
        }
        float decayU = (elapsed - 0.18f) / 0.82f;
        return Mathf.Clamp01(Mathf.Exp(-3.4f * decayU) * (1.0f - (decayU * 0.035f)));
    }

    private void SetUnlitColor(Material mat, Color color)
    {
        if (mat.HasProperty(PropBaseColor) == true)
        {
            mat.SetColor(PropBaseColor, color);
        }
        if (mat.HasProperty(PropColor) == true)
        {
            mat.SetColor(PropColor, color);
        }
    }

    private float SmoothStep01(float value)
    {
        float t = Mathf.Clamp01(value);
        return t * t * (3f - (2f * t));
    }
}
