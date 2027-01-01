using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class MainMenuDioramaController : MonoBehaviour
{
    [Header("Boss Showcase Loop (Add Future Boss Scenes Here)")]
    [SerializeField] private string[] showcaseSceneNames = new string[] { "SampleScene" };
    [SerializeField] private float shotDurationSeconds = 8.5f;
    [SerializeField] private float dissolveDurationSeconds = 1.35f;
    [SerializeField] private float sceneSwapFadeSeconds = 0.75f;
    [SerializeField] private int shotsPerBossBeforeCycle = 5;

    [Header("Background Soft Blur & Framing")]
    [SerializeField] [Range(0f, 1.5f)] private float blurMaxRadius = 0.82f;
    [SerializeField] [Range(0f, 0.6f)] private float vignetteIntensity = 0.24f;

    private Camera _menuCamera;
    private UnityEngine.UI.Image _fadeVeilImage;
    private MainMenuDioramaShot[] _shots;
    private readonly MainMenuDioramaEffects _effects = new MainMenuDioramaEffects();

    private Scene _loadedScene;
    private bool _hasLoadedScene;
    private bool _isLoadingOrSwapping;
    private string _currentSceneName = "";
    private int _currentSceneIndex;
    private int _currentShotIndex;
    private int _shotsCompletedOnCurrentBoss;
    private float _shotElapsed;

    private Vector3 _arenaOrigin = Vector3.zero;
    private BossTreeVisualController _bossVisuals;
    private BossArenaAtmosphereController _atmosphere;
    private Coroutine _transitionCoroutine;

    public bool IsDioramaLoaded { get { return _hasLoadedScene; } }
    public int CurrentShotIndex { get { return _currentShotIndex; } }
    public string CurrentSceneName { get { return _currentSceneName; } }
    public Vector3 ArenaOrigin { get { return _arenaOrigin; } }
    public MainMenuDioramaEffects Effects { get { return _effects; } }

    public void Initialize(UnityEngine.UI.Image fadeVeilImage, UnityEngine.UI.RawImage dissolveOverlay)
    {
        _fadeVeilImage = fadeVeilImage;
        _shots = MainMenuDioramaAngles.CreateDefaultShots();
        _menuCamera = Camera.main;
        ConfigureMenuCameraFor3D();
        _effects.Initialize(transform, dissolveOverlay, blurMaxRadius, vignetteIntensity);
        SetFadeVeilAlpha(1f);
    }

    private void Start()
    {
        if (_shots == null || _shots.Length == 0)
        {
            _shots = MainMenuDioramaAngles.CreateDefaultShots();
        }
        if (_menuCamera == null)
        {
            _menuCamera = Camera.main;
            ConfigureMenuCameraFor3D();
        }

        if (showcaseSceneNames != null && showcaseSceneNames.Length > 0)
        {
            _transitionCoroutine = StartCoroutine(LoadShowcaseSceneRoutine(0, false));
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _effects.TickDissolve(dt);

        if (_hasLoadedScene == false || _shots == null || _shots.Length == 0)
        {
            return;
        }

        float safeDuration = Mathf.Max(2.5f, shotDurationSeconds);
        _shotElapsed = _shotElapsed + dt;

        // Keep gliding smoothly even during scene fade-in/out; only pause shot advancing while swapping scenes
        if (_isLoadingOrSwapping == false && _shotElapsed >= safeDuration)
        {
            AdvanceToNextShot();
            return;
        }

        ApplyCameraPose(_shots[_currentShotIndex], Mathf.Clamp01(_shotElapsed / safeDuration));
    }

    private void OnDestroy()
    {
        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = null;
        }

        _effects.Dispose();

        if (BossSession.Instance != null)
        {
            BossSession.Instance.SetMenuShowcaseMode(false);
        }
    }

    public void JumpToShotForPreview(int shotIndex, float normalizedTime, bool instantAtmosphere)
    {
        if (_hasLoadedScene == false || _shots == null || _shots.Length == 0)
        {
            return;
        }

        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = null;
        }
        _isLoadingOrSwapping = false;
        _effects.CancelDissolve();

        int clampedIdx = ((shotIndex % _shots.Length) + _shots.Length) % _shots.Length;
        _currentShotIndex = clampedIdx;
        float safeDuration = Mathf.Max(2.5f, shotDurationSeconds);
        _shotElapsed = Mathf.Clamp01(normalizedTime) * safeDuration;

        ApplyShotBossState(_shots[clampedIdx], instantAtmosphere);
        ApplyCameraPose(_shots[clampedIdx], Mathf.Clamp01(normalizedTime));
        SetFadeVeilAlpha(0f);
    }

    public void TriggerCrossfadeToNextShotNow()
    {
        if (_hasLoadedScene == false || _isLoadingOrSwapping == true)
        {
            return;
        }

        AdvanceToNextShot();
    }

    private void AdvanceToNextShot()
    {
        _shotsCompletedOnCurrentBoss = _shotsCompletedOnCurrentBoss + 1;
        bool shouldCycleBoss = showcaseSceneNames != null
            && showcaseSceneNames.Length > 1
            && _shotsCompletedOnCurrentBoss >= Mathf.Max(1, shotsPerBossBeforeCycle);

        if (shouldCycleBoss == true)
        {
            int nextSceneIdx = (_currentSceneIndex + 1) % showcaseSceneNames.Length;
            _transitionCoroutine = StartCoroutine(SwapToNextBossSceneRoutine(nextSceneIdx));
            return;
        }

        // Capture a 1-frame snapshot of the outgoing view, then immediately glide on the incoming shot while dissolving
        _effects.BeginCrossfadeFromCurrentCamera(_menuCamera, dissolveDurationSeconds);

        _currentShotIndex = (_currentShotIndex + 1) % _shots.Length;
        _shotElapsed = 0f;
        ApplyShotBossState(_shots[_currentShotIndex], false);
        ApplyCameraPose(_shots[_currentShotIndex], 0f);
    }

    private IEnumerator SwapToNextBossSceneRoutine(int nextSceneIndex)
    {
        _isLoadingOrSwapping = true;
        _effects.CancelDissolve();
        yield return StartCoroutine(FadeVeilRoutine(0f, 1f, sceneSwapFadeSeconds));
        yield return StartCoroutine(LoadShowcaseSceneRoutine(nextSceneIndex, true));
    }

    private IEnumerator LoadShowcaseSceneRoutine(int sceneIndex, bool alreadyFadedOut)
    {
        _isLoadingOrSwapping = true;
        if (alreadyFadedOut == false)
        {
            SetFadeVeilAlpha(1f);
        }

        if (_hasLoadedScene == true && _loadedScene.IsValid() == true && _loadedScene.isLoaded == true)
        {
            if (gameObject.scene.IsValid() == true && gameObject.scene.isLoaded == true)
            {
                SceneManager.SetActiveScene(gameObject.scene);
            }
            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(_loadedScene);
            if (unloadOp != null)
            {
                while (unloadOp.isDone == false) { yield return null; }
            }
            _hasLoadedScene = false;
        }

        string targetSceneName = showcaseSceneNames[sceneIndex];
        if (string.IsNullOrEmpty(targetSceneName) == true)
        {
            _isLoadingOrSwapping = false;
            SetFadeVeilAlpha(0f);
            yield break;
        }

        BossSession.GetOrCreate().SetMenuShowcaseMode(true);
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Additive);
        if (loadOp == null)
        {
            _isLoadingOrSwapping = false;
            SetFadeVeilAlpha(0f);
            yield break;
        }

        while (loadOp.isDone == false) { yield return null; }

        _loadedScene = SceneManager.GetSceneByName(targetSceneName);
        if (_loadedScene.IsValid() == false || _loadedScene.isLoaded == false)
        {
            _isLoadingOrSwapping = false;
            SetFadeVeilAlpha(0f);
            yield break;
        }

        _hasLoadedScene = true;
        _currentSceneIndex = sceneIndex;
        _currentSceneName = targetSceneName;
        _currentShotIndex = 0;
        _shotsCompletedOnCurrentBoss = 0;
        _shotElapsed = 0f;

        SceneManager.SetActiveScene(_loadedScene);
        SanitizeLoadedShowcaseScene(_loadedScene);
        ConfigureMenuCameraFor3D();
        ApplyShotBossState(_shots[0], true);
        ApplyCameraPose(_shots[0], 0f);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        yield return StartCoroutine(FadeVeilRoutine(1f, 0f, sceneSwapFadeSeconds));
        _isLoadingOrSwapping = false;
    }

    private void SanitizeLoadedShowcaseScene(Scene scene)
    {
        _bossVisuals = null;
        _atmosphere = null;
        _arenaOrigin = Vector3.zero;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null) { continue; }

            if (root.GetComponentInChildren<PlayerStateMachine>(true) != null)
            {
                root.SetActive(false);
                continue;
            }

            DisableComponentsInChildren<Camera>(root);
            DisableComponentsInChildren<AudioListener>(root);
            DisableComponentsInChildren<CombatAudioController>(root);
            DisableComponentsInChildren<CombatHudController>(root);
            DisableComponentsInChildren<DebugMenu>(root);
            DisableComponentsInChildren<EventSystem>(root);

            if (_bossVisuals == null)
            {
                _bossVisuals = root.GetComponentInChildren<BossTreeVisualController>(true);
            }
            if (_atmosphere == null)
            {
                _atmosphere = root.GetComponentInChildren<BossArenaAtmosphereController>(true);
            }
        }

        if (_bossVisuals != null)
        {
            _bossVisuals.SetPreviewControlsVisible(false);
            if (_bossVisuals.TrunkAnchor != null)
            {
                Vector3 pos = _bossVisuals.TrunkAnchor.position;
                _arenaOrigin = new Vector3(pos.x, _bossVisuals.FloorY, pos.z);
            }
        }
    }

    private void ApplyShotBossState(MainMenuDioramaShot shot, bool instantAtmosphere)
    {
        if (_bossVisuals != null)
        {
            _bossVisuals.SetPhase2(shot.TriggerEclipsePhase);
            _bossVisuals.SetCoreExposed(shot.ExposeCoreDuringShot);
        }

        if (_atmosphere != null)
        {
            if (instantAtmosphere == true)
            {
                _atmosphere.SetEclipseInstant(shot.TriggerEclipsePhase);
            }
            else if (shot.TriggerEclipsePhase == true)
            {
                _atmosphere.TriggerEclipseTransition();
            }
            else
            {
                _atmosphere.TriggerDaylightTransition();
            }
        }
    }

    private void ApplyCameraPose(MainMenuDioramaShot shot, float normalizedTime)
    {
        if (_menuCamera == null)
        {
            return;
        }

        Vector3 camPos;
        Vector3 lookTarget;
        MainMenuDioramaAngles.EvaluatePose(shot, _arenaOrigin, normalizedTime, out camPos, out lookTarget);

        _menuCamera.fieldOfView = shot.FieldOfView;
        _menuCamera.transform.position = camPos;
        _menuCamera.transform.LookAt(lookTarget);
    }

    private void ConfigureMenuCameraFor3D()
    {
        if (_menuCamera == null)
        {
            return;
        }

        _menuCamera.clearFlags = CameraClearFlags.Skybox;
        _menuCamera.nearClipPlane = 0.25f;
        _menuCamera.farClipPlane = 300f;

        UniversalAdditionalCameraData urpData = _menuCamera.GetComponent<UniversalAdditionalCameraData>();
        if (urpData != null)
        {
            urpData.renderShadows = true;
            urpData.renderPostProcessing = true;
        }
    }

    private IEnumerator FadeVeilRoutine(float fromAlpha, float toAlpha, float duration)
    {
        float safeDur = Mathf.Max(0.05f, duration);
        float elapsed = 0f;
        SetFadeVeilAlpha(fromAlpha);

        while (elapsed < safeDur)
        {
            elapsed = elapsed + Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / safeDur);
            float smooth = u * u * (3f - (2f * u));
            SetFadeVeilAlpha(Mathf.Lerp(fromAlpha, toAlpha, smooth));
            yield return null;
        }

        SetFadeVeilAlpha(toAlpha);
    }

    private void SetFadeVeilAlpha(float alpha)
    {
        if (_fadeVeilImage != null)
        {
            Color c = _fadeVeilImage.color;
            c.a = Mathf.Clamp01(alpha);
            _fadeVeilImage.color = c;
        }
    }

    private void DisableComponentsInChildren<T>(GameObject root) where T : Behaviour
    {
        T[] comps = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < comps.Length; i++)
        {
            if (comps[i] != null)
            {
                comps[i].enabled = false;
            }
        }
    }
}
