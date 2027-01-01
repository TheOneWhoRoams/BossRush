using UnityEngine;
using UnityEngine.InputSystem;

public class CombatHudController : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private Resources playerResources;
    [SerializeField] private PlayerHealing playerHealing;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerStateMachine playerStateMachine;
    [SerializeField] private CameraHandler cameraHandler;
    [SerializeField] private DebugMenu legacyDebugMenu;

    [Header("Boss References")]
    [SerializeField] private BossBrain bossBrain;
    [SerializeField] private Resources bossResources;
    [SerializeField] private BossTreeVisualController bossTreeVisuals;

    [Header("Audio")]
    [SerializeField] private CombatAudioController audioController;

    [Header("HUD Options")]
    [SerializeField] private bool showBossPoiseBar = true;
    [SerializeField] private bool startInDebugUiMode = false;
    [SerializeField] private float outcomeDelaySeconds = 0.85f;
    [SerializeField] private float damageTrailHoldSeconds = 0.35f;
    [SerializeField] private float damageTrailDrainSpeed = 0.55f;

    [Header("Scene Navigation")]
    [SerializeField] private string builderSceneName = "BossBuilder";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private BlueprintTextures _textures;
    private CombatHudLayout _layout;
    private CombatHudResourceSync _resourceSync;
    private CombatHudOverlayController _overlayController;
    private GameSettingsModalView _settingsModal;
    private PlayerLockOn _playerLockOn;
    private Camera _worldCamera;

    private bool _isDebugUiMode;
    private bool _isCutsceneHudHidden;
    private float _encounterElapsedSeconds;

    public bool IsDebugUiMode { get { return _isDebugUiMode; } }
    public bool IsPaused { get { if (_overlayController == null) { return false; } return _overlayController.IsPaused; } }
    public bool IsCutsceneHudHidden { get { return _isCutsceneHudHidden; } }
    public bool IsEncounterEnded { get { if (_overlayController == null) { return false; } return _overlayController.IsEncounterEnded; } }
    public CombatHudLayout Layout { get { return _layout; } }
    public GameSettingsModalView SettingsModal { get { return _settingsModal; } }

    private void Awake()
    {
        if (BossSession.IsMenuShowcaseActive == true)
        {
            enabled = false;
            return;
        }

        ResolveFallbackReferences();

        Font uiFont = UiSkinService.GetBodyFont();
        _textures = new BlueprintTextures();
        _textures.InitializeWhiteSpriteOnly();

        ProceduralUiFactory ui = new ProceduralUiFactory(uiFont, _textures.WhiteSprite);
        ProceduralUiFactory.EnsureEventSystem();

        int maxFlasks = 5;
        if (playerHealing != null) { maxFlasks = playerHealing.MaxFlasks; }

        _layout = new CombatHudLayout();
        _layout.Build(transform, ui, maxFlasks, showBossPoiseBar);

        _resourceSync = new CombatHudResourceSync(
            _layout,
            playerResources,
            playerHealing,
            playerCombat,
            playerStateMachine,
            bossBrain,
            bossResources,
            showBossPoiseBar,
            damageTrailHoldSeconds,
            damageTrailDrainSpeed
        );

        _overlayController = new CombatHudOverlayController(
            this,
            _layout,
            cameraHandler,
            bossBrain,
            audioController,
            outcomeDelaySeconds
        );

        _settingsModal = new GameSettingsModalView(ui, cameraHandler);
        _settingsModal.Build(_layout.CanvasTransform);

        BindOverlayButtons();
    }

    private void OnEnable()
    {
        if (_resourceSync != null)
        {
            _resourceSync.Subscribe(HandlePlayerDied, HandleBossDied);
        }
    }

    private void OnDisable()
    {
        if (_resourceSync != null) { _resourceSync.Unsubscribe(); }
        _isCutsceneHudHidden = false;
        if (_overlayController != null) { _overlayController.ResetPauseOnDisable(); }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (_overlayController != null) { _overlayController.RefreshBossDisplayName(); }
        if (_resourceSync != null) { _resourceSync.SyncAllInitialValues(); }
        SetDebugUiMode(startInDebugUiMode);

        if (BossSession.Instance != null && BossSession.Instance.IsTutorialMode == true)
        {
            BeginTutorialMode();
        }
    }

    private void Update()
    {
        HandleHotkeys();

        bool paused = IsPaused;
        bool ended = IsEncounterEnded;

        if (ended == false && paused == false && _isCutsceneHudHidden == false)
        {
            _encounterElapsedSeconds = _encounterElapsedSeconds + Time.deltaTime;
        }

        if (_resourceSync != null)
        {
            _resourceSync.UpdateFrame(Time.unscaledDeltaTime, paused, ended, _isCutsceneHudHidden);
        }

        UpdateLockOnIndicator(Time.unscaledDeltaTime, paused, ended);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        if (_settingsModal != null)
        {
            _settingsModal.Dispose();
            _settingsModal = null;
        }

        if (_textures != null)
        {
            _textures.Dispose();
            _textures = null;
        }
    }

    public void SetCutsceneHudHidden(bool hidden)
    {
        _isCutsceneHudHidden = hidden;

        if (_layout != null)
        {
            if (_isCutsceneHudHidden == true) { _layout.SetGameplayHudVisible(false); }
            else { _layout.SetGameplayHudVisible(_isDebugUiMode == false); }
        }
    }

    public void SetDebugUiMode(bool debugActive)
    {
        if (_resourceSync != null) { _resourceSync.IsPreviewOverrideActive = false; }
        _isDebugUiMode = debugActive;

        if (_layout != null)
        {
            _layout.SetGameplayHudVisible(_isDebugUiMode == false && _isCutsceneHudHidden == false);
        }
        if (legacyDebugMenu != null) { legacyDebugMenu.SetVisible(_isDebugUiMode); }
        if (bossTreeVisuals != null) { bossTreeVisuals.SetPreviewControlsVisible(_isDebugUiMode); }
    }

    public void SetPauseOpen(bool isOpen)
    {
        if (isOpen == false && _settingsModal != null && _settingsModal.IsOpen == true)
        {
            _settingsModal.Close();
        }
        if (_overlayController != null)
        {
            _overlayController.SetPauseOpen(isOpen, _isCutsceneHudHidden, BuildCurrentStatsLine());
        }
    }

    public void ShowOutcomeImmediate(bool isVictory)
    {
        if (_overlayController != null)
        {
            bool preview = _resourceSync != null && _resourceSync.IsPreviewOverrideActive == true;
            _overlayController.ShowOutcomeImmediate(isVictory, preview, BuildCurrentStatsLine());
        }
    }

    public void HideOverlayImmediate()
    {
        if (_resourceSync != null) { _resourceSync.IsPreviewOverrideActive = false; }
        if (_overlayController != null) { _overlayController.HideOverlayImmediate(); }
    }

    public void ForceVisualPreviewState(
        float playerHpRatio, float playerTrailRatio, float playerStaminaRatio, int currentFlasks, int maxFlasks,
        float bossHpRatio, float bossTrailRatio, float bossPoiseRatio, bool isPhase2, bool isAiming, float aimChargeProgress)
    {
        if (_resourceSync != null)
        {
            _resourceSync.ForceVisualPreviewState(
                playerHpRatio, playerTrailRatio, playerStaminaRatio, currentFlasks, maxFlasks,
                bossHpRatio, bossTrailRatio, bossPoiseRatio, isPhase2, isAiming, aimChargeProgress
            );
        }
    }

    public void HandleResumeClicked() { UiAudioService.PlayClick(); SetPauseOpen(false); }
    public void HandleRetryClicked() { UiAudioService.PlayConfirm(); if (_overlayController != null) { _overlayController.ReloadCurrentEncounter(); } }
    public void HandleEditBossClicked() { UiAudioService.PlayClick(); if (_overlayController != null) { _overlayController.NavigateToBuilder(builderSceneName); } }
    public void HandleSettingsClicked() { UiAudioService.PlayClick(); if (_settingsModal != null) { _settingsModal.Open(); } }
    public void HandleMainMenuClicked() { UiAudioService.PlayClick(); if (_overlayController != null) { _overlayController.NavigateToMainMenu(mainMenuSceneName); } }

    private void BeginTutorialMode()
    {
        if (_overlayController != null) { _overlayController.IsTutorialMode = true; }

        if (_layout != null)
        {
            _layout.SetBossClusterVisible(false);
            if (_layout.EditBossButton != null) { _layout.EditBossButton.gameObject.SetActive(false); }
        }

        GameObject bossRoot = null;
        if (bossBrain != null) { bossRoot = bossBrain.gameObject; }

        GameObject gauntletObj = new GameObject("TutorialGauntlet");
        gauntletObj.transform.SetParent(transform, false);
        TutorialGauntletController gauntlet = gauntletObj.AddComponent<TutorialGauntletController>();
        gauntlet.BeginGauntlet(bossRoot);
    }

    private void HandleHotkeys()
    {
        if (_isCutsceneHudHidden == true) { return; }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) { return; }

        if (Application.isEditor == true || Debug.isDebugBuild == true)
        {
            if (keyboard.f1Key.wasPressedThisFrame == true) { SetDebugUiMode(_isDebugUiMode == false); }

            if (keyboard.f2Key.wasPressedThisFrame == true && bossTreeVisuals != null)
            {
                bossTreeVisuals.SetPreviewControlsVisible(bossTreeVisuals.IsPreviewControlsVisible == false);
            }
        }

        if (keyboard.escapeKey.wasPressedThisFrame == true && IsEncounterEnded == false)
        {
            if (_settingsModal != null && _settingsModal.IsOpen == true)
            {
                _settingsModal.Close();
                return;
            }
            SetPauseOpen(IsPaused == false);
        }
    }

    private void BindOverlayButtons()
    {
        if (_layout == null) { return; }
        if (_layout.ResumeButton != null) { _layout.ResumeButton.onClick.AddListener(HandleResumeClicked); }
        if (_layout.RetryButton != null) { _layout.RetryButton.onClick.AddListener(HandleRetryClicked); }
        if (_layout.EditBossButton != null) { _layout.EditBossButton.onClick.AddListener(HandleEditBossClicked); }
        if (_layout.SettingsButton != null) { _layout.SettingsButton.onClick.AddListener(HandleSettingsClicked); }
        if (_layout.MainMenuButton != null) { _layout.MainMenuButton.onClick.AddListener(HandleMainMenuClicked); }
    }

    private void HandlePlayerDied()
    {
        if (_overlayController != null)
        {
            bool preview = _resourceSync != null && _resourceSync.IsPreviewOverrideActive == true;
            _overlayController.TriggerEncounterOutcome(false, preview, BuildCurrentStatsLine());
        }
    }

    private void HandleBossDied()
    {
        if (_overlayController == null) { return; }

        bool preview = _resourceSync != null && _resourceSync.IsPreviewOverrideActive == true;
        BossDeathCutscene deathCutscene = null;
        if (bossTreeVisuals != null) { deathCutscene = bossTreeVisuals.GetComponent<BossDeathCutscene>(); }
        if (deathCutscene == null) { deathCutscene = FindAnyObjectByType<BossDeathCutscene>(); }

        _overlayController.TriggerVictoryOrWaitForCutscene(preview, BuildCurrentStatsLine(), deathCutscene);
    }

    private void UpdateLockOnIndicator(float unscaledDt, bool isPaused, bool isEncounterEnded)
    {
        if (_layout == null)
        {
            return;
        }

        if (_playerLockOn == null && playerStateMachine != null)
        {
            _playerLockOn = playerStateMachine.GetComponent<PlayerLockOn>();
        }

        if (_worldCamera == null)
        {
            if (cameraHandler != null)
            {
                _worldCamera = cameraHandler.GetComponent<Camera>();
            }

            if (_worldCamera == null)
            {
                _worldCamera = Camera.main;
            }
        }

        bool isAiming = playerStateMachine != null && playerStateMachine.IsShooting == true;
        bool suppressed = isPaused == true
            || isEncounterEnded == true
            || _isCutsceneHudHidden == true
            || _isDebugUiMode == true
            || isAiming == true;

        _layout.UpdateLockOnIndicator(unscaledDt, _worldCamera, _playerLockOn, suppressed);
    }

    private string BuildCurrentStatsLine()
    {
        if (_resourceSync != null) { return _resourceSync.BuildFightStatsLine(_encounterElapsedSeconds); }
        return "Time: 00:00   |   Flasks Used: 0 / 5";
    }

    private void ResolveFallbackReferences()
    {
        if (playerStateMachine == null) { playerStateMachine = FindAnyObjectByType<PlayerStateMachine>(); }

        if (playerStateMachine != null)
        {
            if (playerResources == null) { playerResources = playerStateMachine.GetComponent<Resources>(); }
            if (playerHealing == null) { playerHealing = playerStateMachine.GetComponent<PlayerHealing>(); }
            if (playerCombat == null) { playerCombat = playerStateMachine.GetComponent<PlayerCombat>(); }
            if (legacyDebugMenu == null) { legacyDebugMenu = playerStateMachine.GetComponent<DebugMenu>(); }
            if (_playerLockOn == null) { _playerLockOn = playerStateMachine.GetComponent<PlayerLockOn>(); }
        }

        if (cameraHandler == null) { cameraHandler = FindAnyObjectByType<CameraHandler>(); }
        if (cameraHandler != null && _worldCamera == null) { _worldCamera = cameraHandler.GetComponent<Camera>(); }
        if (_worldCamera == null) { _worldCamera = Camera.main; }
        if (bossBrain == null) { bossBrain = FindAnyObjectByType<BossBrain>(); }

        if (bossBrain != null)
        {
            if (bossResources == null) { bossResources = bossBrain.GetComponentInChildren<Resources>(); }
            if (bossTreeVisuals == null) { bossTreeVisuals = bossBrain.GetComponent<BossTreeVisualController>(); }
        }

        if (audioController == null) { audioController = FindAnyObjectByType<CombatAudioController>(); }
    }
}
