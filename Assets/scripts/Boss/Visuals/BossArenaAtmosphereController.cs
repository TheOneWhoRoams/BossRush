using UnityEngine;

public class BossArenaAtmosphereController : MonoBehaviour
{
    private const float TwoPi = 6.28318530718f;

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
    private float _veinPulsePhase;
    private float _bloomFlareTimer;
    private float _bloomFlareDuration = 0.95f;

    private readonly BossArenaAtmosphereVisuals _visuals = new BossArenaAtmosphereVisuals();
    private readonly ArenaAmbiencePlayer _ambiencePlayer = new ArenaAmbiencePlayer();
    private BossArenaSigilBreather _sigilBreather;

    public float EclipseProgress
    {
        get { return _eclipseProgress; }
    }

    public ArenaAmbiencePlayer AmbiencePlayer
    {
        get { return _ambiencePlayer; }
    }

    private void Awake()
    {
        ResolveFallbackReferences();
        _visuals.CaptureInitialEnvironment(directionalLight);
        _visuals.CreateRuntimeMaterials(
            sunDiscRenderer,
            moonDiscRenderer,
            coronaRingRenderer,
            skylightShaftRenderer,
            wallRootsRoot
        );

        if (_sigilBreather == null)
        {
            _sigilBreather = new BossArenaSigilBreather();
        }
        _sigilBreather.Initialize(permanentSigilRenderer);
        _ambiencePlayer.Initialize(transform);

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

        _visuals.ApplyRuntimeSkybox();
        if (_sigilBreather != null)
        {
            _sigilBreather.ApplyRuntimeMaterial();
        }
        if (BossSession.IsMenuShowcaseActive == false)
        {
            _ambiencePlayer.SetActive(true);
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
        _ambiencePlayer.SetActive(false);

        _visuals.RestoreInitialEnvironment(directionalLight);
    }

    private void OnDestroy()
    {
        _ambiencePlayer.Dispose();
        _visuals.RestoreInitialEnvironment(directionalLight);
        _visuals.RestoreAndDestroyMaterials();

        if (_sigilBreather != null)
        {
            _sigilBreather.Dispose();
            _sigilBreather = null;
        }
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
            _visuals.UpdateCoronaShimmer(SmoothStep01(_eclipseProgress));
        }

        TickArenaSurfacePulses(dt);
        _ambiencePlayer.Tick(_eclipseProgress);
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
        GameMusicService.SetBossPhase2Active(true);
    }

    public void TriggerDaylightTransition()
    {
        _targetEclipseProgress = 0f;
        _isTransitioningEclipse = true;
        GameMusicService.SetBossPhase2Active(false);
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

        GameMusicService.SetBossPhase2Active(isEclipse);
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
            bool shouldShowCorona = _eclipseProgress > 0.02f;
            if (coronaRingRenderer.enabled != shouldShowCorona)
            {
                coronaRingRenderer.enabled = shouldShowCorona;
            }
        }

        _visuals.ApplyEclipseMaterialsAndLighting(_eclipseProgress, eased, forceEnv, directionalLight);
    }

    private void TickArenaSurfacePulses(float dt)
    {
        float flare = EvaluateBloomFlare(dt);
        float eased = SmoothStep01(_eclipseProgress);

        _veinPulsePhase = _veinPulsePhase + (dt * Mathf.Lerp(1.65f, 3.10f, eased));
        if (_veinPulsePhase > TwoPi)
        {
            _veinPulsePhase = _veinPulsePhase - TwoPi;
        }
        float wave = 0.5f + (0.5f * Mathf.Sin(_veinPulsePhase));
        _visuals.UpdateWallVeinColors(eased, wave, flare);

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

    private float SmoothStep01(float value)
    {
        float t = Mathf.Clamp01(value);
        return t * t * (3f - (2f * t));
    }
}
