using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CombatHudController : MonoBehaviour
{
    private const float OverlayFadeDuration = 0.28f;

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

    private bool _isDebugUiMode;
    private bool _isTutorialMode;
    private bool _isPaused;
    private bool _isCutsceneHudHidden;
    private bool _isEncounterEnded;
    private bool _isVictoryOutcome;
    private bool _lastBossPhase2;
    private bool _lastAimingVisible;
    private bool _isPreviewOverrideActive;
    private float _encounterElapsedSeconds;

    private float _playerHpTargetRatio = 1f;
    private float _playerHpTrailRatio = 1f;
    private float _playerTrailHoldTimer;
    private int _lastDisplayedPlayerHp = -1;
    private int _lastDisplayedPlayerMaxHp = -1;

    private float _bossHpTargetRatio = 1f;
    private float _bossHpTrailRatio = 1f;
    private float _bossTrailHoldTimer;

    private string _resolvedBossDisplayName = "Corrupted Tree";
    private Coroutine _outcomeCoroutine;

    public bool IsDebugUiMode
    {
        get { return _isDebugUiMode; }
    }

    public bool IsPaused
    {
        get { return _isPaused; }
    }

    public bool IsCutsceneHudHidden
    {
        get { return _isCutsceneHudHidden; }
    }

    public bool IsEncounterEnded
    {
        get { return _isEncounterEnded; }
    }

    public CombatHudLayout Layout
    {
        get { return _layout; }
    }

    private void Awake()
    {
        ResolveFallbackReferences();

        Font uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _textures = new BlueprintTextures();
        _textures.InitializeWhiteSpriteOnly();

        ProceduralUiFactory ui = new ProceduralUiFactory(uiFont, _textures.WhiteSprite);
        ProceduralUiFactory.EnsureEventSystem();

        int maxFlasks = 5;
        if (playerHealing != null)
        {
            maxFlasks = playerHealing.MaxFlasks;
        }

        _layout = new CombatHudLayout();
        _layout.Build(transform, ui, maxFlasks, showBossPoiseBar);
        BindOverlayButtons();
    }

    private void OnEnable()
    {
        SubscribeCombatEvents();
    }

    private void OnDisable()
    {
        UnsubscribeCombatEvents();
        _isCutsceneHudHidden = false;

        if (_isPaused == true)
        {
            Time.timeScale = 1f;
            _isPaused = false;
            if (audioController != null)
            {
                audioController.SetCombatAudioPaused(false);
            }
        }
    }

    private void Start()
    {
        RefreshBossDisplayName();
        SyncAllInitialValues();
        SetDebugUiMode(startInDebugUiMode);

        if (BossSession.Instance != null && BossSession.Instance.IsTutorialMode == true)
        {
            BeginTutorialMode();
        }
    }

    private void BeginTutorialMode()
    {
        _isTutorialMode = true;

        if (_layout != null)
        {
            _layout.SetBossClusterVisible(false);
            if (_layout.EditBossButton != null)
            {
                _layout.EditBossButton.gameObject.SetActive(false);
            }
        }

        GameObject bossRoot = null;
        if (bossBrain != null)
        {
            bossRoot = bossBrain.gameObject;
        }

        GameObject gauntletObj = new GameObject("TutorialGauntlet");
        gauntletObj.transform.SetParent(transform, false);
        TutorialGauntletController gauntlet = gauntletObj.AddComponent<TutorialGauntletController>();
        gauntlet.BeginGauntlet(bossRoot);
    }

    private void Update()
    {
        float unscaledDt = Time.unscaledDeltaTime;

        HandleHotkeys();

        if (_isEncounterEnded == false && _isPaused == false && _isCutsceneHudHidden == false)
        {
            _encounterElapsedSeconds = _encounterElapsedSeconds + Time.deltaTime;
        }

        if (_isPreviewOverrideActive == false)
        {
            UpdateDamageTrails(unscaledDt);
            UpdateBossPhaseDisplay();
            UpdateRangedReticleDisplay();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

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
            if (_isCutsceneHudHidden == true)
            {
                _layout.SetGameplayHudVisible(false);
            }
            else
            {
                _layout.SetGameplayHudVisible(_isDebugUiMode == false);
            }
        }
    }

    public void SetDebugUiMode(bool debugActive)
    {
        _isPreviewOverrideActive = false;
        _isDebugUiMode = debugActive;

        if (_layout != null)
        {
            bool shouldShowHud = _isDebugUiMode == false && _isCutsceneHudHidden == false;
            _layout.SetGameplayHudVisible(shouldShowHud);
        }

        if (legacyDebugMenu != null)
        {
            legacyDebugMenu.SetVisible(_isDebugUiMode);
        }

        if (bossTreeVisuals != null)
        {
            bossTreeVisuals.SetPreviewControlsVisible(_isDebugUiMode);
        }
    }

    public void SetPauseOpen(bool isOpen)
    {
        if (_isEncounterEnded == true)
        {
            return;
        }

        if (isOpen == true && _isCutsceneHudHidden == true)
        {
            return;
        }

        _isPaused = isOpen;

        if (_isPaused == true)
        {
            Time.timeScale = 0f;
            SetCursorUnlockedForUi(true);
            if (audioController != null)
            {
                audioController.SetCombatAudioPaused(true);
            }
            if (_layout != null)
            {
                string pauseTitle = "PAUSED";
                string pauseSubtitle = _resolvedBossDisplayName;
                if (_isTutorialMode == true)
                {
                    pauseTitle = "TUTORIAL PAUSED";
                    pauseSubtitle = "Combat Practice Gauntlet";
                }

                _layout.ConfigureOverlay(
                    pauseTitle,
                    pauseSubtitle,
                    BuildFightStatsLine(),
                    CombatHudTheme.PauseAccent,
                    true
                );
                _layout.SetOverlayAlpha(1f);
                _layout.SetOverlayVisible(true);
            }
        }
        else
        {
            Time.timeScale = 1f;
            SetCursorUnlockedForUi(false);
            if (audioController != null)
            {
                audioController.SetCombatAudioPaused(false);
            }
            if (_layout != null)
            {
                _layout.SetOverlayVisible(false);
            }
        }
    }

    public void ShowOutcomeImmediate(bool isVictory)
    {
        if (_outcomeCoroutine != null)
        {
            StopCoroutine(_outcomeCoroutine);
            _outcomeCoroutine = null;
        }

        _isPaused = false;
        Time.timeScale = 1f;
        _isEncounterEnded = true;
        _isVictoryOutcome = isVictory;
        SetCursorUnlockedForUi(true);
        PresentOutcomeOverlay(1f);
    }

    public void HideOverlayImmediate()
    {
        if (_outcomeCoroutine != null)
        {
            StopCoroutine(_outcomeCoroutine);
            _outcomeCoroutine = null;
        }

        _isPreviewOverrideActive = false;
        _isEncounterEnded = false;
        _isPaused = false;
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(false);

        if (_layout != null)
        {
            _layout.SetOverlayVisible(false);
        }
    }

    public void ForceVisualPreviewState(
        float playerHpRatio,
        float playerTrailRatio,
        float playerStaminaRatio,
        int currentFlasks,
        int maxFlasks,
        float bossHpRatio,
        float bossTrailRatio,
        float bossPoiseRatio,
        bool isPhase2,
        bool isAiming,
        float aimChargeProgress)
    {
        if (_layout == null)
        {
            return;
        }

        _isPreviewOverrideActive = true;
        _playerHpTargetRatio = Mathf.Clamp01(playerHpRatio);
        _playerHpTrailRatio = Mathf.Clamp01(playerTrailRatio);
        _playerTrailHoldTimer = 99f;

        int maxHp = 100;
        if (playerResources != null && playerResources.MaxHealth > 0f)
        {
            maxHp = Mathf.RoundToInt(playerResources.MaxHealth);
        }
        int curHp = Mathf.RoundToInt(maxHp * _playerHpTargetRatio);

        _layout.SetPlayerHealth(_playerHpTargetRatio, _playerHpTrailRatio, curHp, maxHp);
        _layout.SetPlayerStamina(playerStaminaRatio, playerStaminaRatio <= 0.18f);
        _layout.SetFlasks(currentFlasks, maxFlasks);

        _bossHpTargetRatio = Mathf.Clamp01(bossHpRatio);
        _bossHpTrailRatio = Mathf.Clamp01(bossTrailRatio);
        _bossTrailHoldTimer = 99f;
        _layout.SetBossHealth(_bossHpTargetRatio, _bossHpTrailRatio);
        _layout.SetBossPoise(bossPoiseRatio);
        _layout.SetBossPhase2(isPhase2);
        _lastBossPhase2 = isPhase2;

        _layout.SetReticleVisible(isAiming);
        _lastAimingVisible = isAiming;
        if (isAiming == true)
        {
            _layout.SetRangedCharge(aimChargeProgress, aimChargeProgress >= 0.99f);
        }
    }

    public void HandleResumeClicked()
    {
        SetPauseOpen(false);
    }

    public void HandleRetryClicked()
    {
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(false);
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.name);
    }

    public void HandleEditBossClicked()
    {
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(true);

        BossSession session = BossSession.GetOrCreate();
        if (bossBrain != null && bossBrain.ActiveBlueprint != null)
        {
            string activeFile = session.ActiveFileName;
            if (string.IsNullOrWhiteSpace(activeFile) == true)
            {
                activeFile = bossBrain.ActiveBlueprint.blueprintName + ".json";
            }
            session.SetActiveBlueprint(bossBrain.ActiveBlueprint, activeFile);
        }

        session.RequestEditActiveInBuilder();

        if (string.IsNullOrEmpty(builderSceneName) == false)
        {
            SceneManager.LoadScene(builderSceneName);
        }
    }

    public void HandleMainMenuClicked()
    {
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(true);

        if (BossSession.Instance != null)
        {
            BossSession.Instance.SetTutorialMode(false);
        }

        if (string.IsNullOrEmpty(mainMenuSceneName) == false)
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void HandleHotkeys()
    {
        if (_isCutsceneHudHidden == true)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f1Key.wasPressedThisFrame == true)
        {
            SetDebugUiMode(_isDebugUiMode == false);
        }

        if (keyboard.f2Key.wasPressedThisFrame == true && bossTreeVisuals != null)
        {
            bool nextVisible = bossTreeVisuals.IsPreviewControlsVisible == false;
            bossTreeVisuals.SetPreviewControlsVisible(nextVisible);
        }

        if (keyboard.escapeKey.wasPressedThisFrame == true && _isEncounterEnded == false)
        {
            SetPauseOpen(_isPaused == false);
        }
    }

    private void BindOverlayButtons()
    {
        if (_layout == null)
        {
            return;
        }

        if (_layout.ResumeButton != null)
        {
            _layout.ResumeButton.onClick.AddListener(HandleResumeClicked);
        }

        if (_layout.RetryButton != null)
        {
            _layout.RetryButton.onClick.AddListener(HandleRetryClicked);
        }

        if (_layout.EditBossButton != null)
        {
            _layout.EditBossButton.onClick.AddListener(HandleEditBossClicked);
        }

        if (_layout.MainMenuButton != null)
        {
            _layout.MainMenuButton.onClick.AddListener(HandleMainMenuClicked);
        }
    }

    private void SubscribeCombatEvents()
    {
        if (playerResources != null)
        {
            playerResources.OnHealthChanged += HandlePlayerHealthChanged;
            playerResources.OnStaminaChanged += HandlePlayerStaminaChanged;
            playerResources.OnDied += HandlePlayerDied;
        }

        if (playerHealing != null)
        {
            playerHealing.OnFlasksChanged += HandlePlayerFlasksChanged;
        }

        if (bossResources != null)
        {
            bossResources.OnHealthChanged += HandleBossHealthChanged;
            bossResources.OnPoiseChanged += HandleBossPoiseChanged;
            bossResources.OnDied += HandleBossDied;
        }
    }

    private void UnsubscribeCombatEvents()
    {
        if (playerResources != null)
        {
            playerResources.OnHealthChanged -= HandlePlayerHealthChanged;
            playerResources.OnStaminaChanged -= HandlePlayerStaminaChanged;
            playerResources.OnDied -= HandlePlayerDied;
        }

        if (playerHealing != null)
        {
            playerHealing.OnFlasksChanged -= HandlePlayerFlasksChanged;
        }

        if (bossResources != null)
        {
            bossResources.OnHealthChanged -= HandleBossHealthChanged;
            bossResources.OnPoiseChanged -= HandleBossPoiseChanged;
            bossResources.OnDied -= HandleBossDied;
        }
    }

    private void SyncAllInitialValues()
    {
        if (_layout == null)
        {
            return;
        }

        if (playerResources != null)
        {
            float hpRatio = SafeRatio(playerResources.CurrentHealth, playerResources.MaxHealth);
            _playerHpTargetRatio = hpRatio;
            _playerHpTrailRatio = hpRatio;
            int curHp = Mathf.CeilToInt(playerResources.CurrentHealth);
            int maxHp = Mathf.RoundToInt(playerResources.MaxHealth);
            _lastDisplayedPlayerHp = curHp;
            _lastDisplayedPlayerMaxHp = maxHp;
            _layout.SetPlayerHealth(hpRatio, hpRatio, curHp, maxHp);

            float stamRatio = SafeRatio(playerResources.CurrentStamina, playerResources.MaxStamina);
            _layout.SetPlayerStamina(stamRatio, playerResources.CurrentStamina <= 0f);
        }

        if (playerHealing != null)
        {
            _layout.SetFlasks(playerHealing.CurrentFlasks, playerHealing.MaxFlasks);
        }

        if (bossResources != null)
        {
            float bossRatio = SafeRatio(bossResources.CurrentHealth, bossResources.MaxHealth);
            _bossHpTargetRatio = bossRatio;
            _bossHpTrailRatio = bossRatio;
            _layout.SetBossHealth(bossRatio, bossRatio);

            float poiseRatio = SafeRatio(bossResources.CurrentPoise, bossResources.MaxPoise);
            _layout.SetBossPoise(poiseRatio);
        }

        _layout.SetBossPoiseVisible(showBossPoiseBar);
        _lastBossPhase2 = bossBrain != null && bossBrain.IsPhase2 == true;
        _layout.SetBossPhase2(_lastBossPhase2);
    }

    private void HandlePlayerHealthChanged(float current, float max)
    {
        float ratio = SafeRatio(current, max);
        if (ratio < _playerHpTargetRatio)
        {
            _playerTrailHoldTimer = damageTrailHoldSeconds;
        }
        else if (ratio > _playerHpTrailRatio)
        {
            _playerHpTrailRatio = ratio;
        }

        _playerHpTargetRatio = ratio;

        if (_layout != null)
        {
            int curInt = Mathf.CeilToInt(current);
            int maxInt = Mathf.RoundToInt(max);
            if (curInt != _lastDisplayedPlayerHp || maxInt != _lastDisplayedPlayerMaxHp)
            {
                _lastDisplayedPlayerHp = curInt;
                _lastDisplayedPlayerMaxHp = maxInt;
                _layout.SetPlayerHealth(_playerHpTargetRatio, _playerHpTrailRatio, curInt, maxInt);
            }
            else
            {
                _layout.SetPlayerHealthRatiosOnly(_playerHpTargetRatio, _playerHpTrailRatio);
            }
        }
    }

    private void HandlePlayerStaminaChanged(float current, float max)
    {
        if (_layout == null)
        {
            return;
        }

        float ratio = SafeRatio(current, max);
        bool lowStamina = current <= 0f || ratio <= 0.15f;
        _layout.SetPlayerStamina(ratio, lowStamina);
    }

    private void HandlePlayerFlasksChanged(int current, int max)
    {
        if (_layout != null)
        {
            _layout.SetFlasks(current, max);
        }
    }

    private void HandleBossHealthChanged(float current, float max)
    {
        float ratio = SafeRatio(current, max);
        if (ratio < _bossHpTargetRatio)
        {
            _bossTrailHoldTimer = damageTrailHoldSeconds;
        }
        else if (ratio > _bossHpTrailRatio)
        {
            _bossHpTrailRatio = ratio;
        }

        _bossHpTargetRatio = ratio;

        if (_layout != null)
        {
            _layout.SetBossHealth(_bossHpTargetRatio, _bossHpTrailRatio);
        }
    }

    private void HandleBossPoiseChanged(float current, float max)
    {
        if (_layout != null)
        {
            _layout.SetBossPoise(SafeRatio(current, max));
        }
    }

    private void HandlePlayerDied()
    {
        TriggerEncounterOutcome(false);
    }

    private void HandleBossDied()
    {
        TriggerEncounterOutcome(true);
    }

    private void TriggerEncounterOutcome(bool isVictory)
    {
        if (_isEncounterEnded == true)
        {
            return;
        }

        _isEncounterEnded = true;
        _isVictoryOutcome = isVictory;
        _isPaused = false;
        Time.timeScale = 1f;

        if (_outcomeCoroutine != null)
        {
            StopCoroutine(_outcomeCoroutine);
        }

        _outcomeCoroutine = StartCoroutine(ShowOutcomeAfterDelayRoutine());
    }

    private IEnumerator ShowOutcomeAfterDelayRoutine()
    {
        float wait = outcomeDelaySeconds;
        if (wait < 0f)
        {
            wait = 0f;
        }

        if (wait > 0f)
        {
            yield return new WaitForSecondsRealtime(wait);
        }

        SetCursorUnlockedForUi(true);
        PresentOutcomeOverlay(0f);

        float fadeElapsed = 0f;
        while (fadeElapsed < OverlayFadeDuration)
        {
            fadeElapsed = fadeElapsed + Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(fadeElapsed / OverlayFadeDuration);
            if (_layout != null)
            {
                _layout.SetOverlayAlpha(alpha);
            }
            yield return null;
        }

        if (_layout != null)
        {
            _layout.SetOverlayAlpha(1f);
        }

        _outcomeCoroutine = null;
    }

    private void PresentOutcomeOverlay(float initialAlpha)
    {
        if (_layout == null)
        {
            return;
        }

        string title;
        string subtitle;
        Color accent;

        if (_isVictoryOutcome == true)
        {
            title = "VICTORY";
            subtitle = _resolvedBossDisplayName + " Felled";
            accent = CombatHudTheme.VictoryAccent;
            if (audioController != null && _isPreviewOverrideActive == false)
            {
                audioController.PlayCue(CombatAudioCueId.UiVictory);
            }
        }
        else
        {
            title = "YOU DIED";
            subtitle = "Slain by " + _resolvedBossDisplayName;
            accent = CombatHudTheme.DefeatAccent;
            if (audioController != null && _isPreviewOverrideActive == false)
            {
                audioController.PlayCue(CombatAudioCueId.UiDefeat);
            }
        }

        _layout.ConfigureOverlay(title, subtitle, BuildFightStatsLine(), accent, false);
        _layout.SetOverlayAlpha(initialAlpha);
        _layout.SetOverlayVisible(true);
    }

    private void UpdateDamageTrails(float dt)
    {
        if (_layout == null || dt <= 0f)
        {
            return;
        }

        if (_playerHpTrailRatio > _playerHpTargetRatio)
        {
            if (_playerTrailHoldTimer > 0f)
            {
                _playerTrailHoldTimer = _playerTrailHoldTimer - dt;
            }
            else
            {
                _playerHpTrailRatio = Mathf.MoveTowards(_playerHpTrailRatio, _playerHpTargetRatio, damageTrailDrainSpeed * dt);
                _layout.SetPlayerHealthRatiosOnly(_playerHpTargetRatio, _playerHpTrailRatio);
            }
        }

        if (_bossHpTrailRatio > _bossHpTargetRatio)
        {
            if (_bossTrailHoldTimer > 0f)
            {
                _bossTrailHoldTimer = _bossTrailHoldTimer - dt;
            }
            else
            {
                _bossHpTrailRatio = Mathf.MoveTowards(_bossHpTrailRatio, _bossHpTargetRatio, damageTrailDrainSpeed * dt);
                _layout.SetBossHealth(_bossHpTargetRatio, _bossHpTrailRatio);
            }
        }
    }

    private void UpdateBossPhaseDisplay()
    {
        if (bossBrain == null || _layout == null)
        {
            return;
        }

        bool isPhase2Now = bossBrain.IsPhase2;
        if (isPhase2Now != _lastBossPhase2)
        {
            _lastBossPhase2 = isPhase2Now;
            _layout.SetBossPhase2(isPhase2Now);
        }
    }

    private void UpdateRangedReticleDisplay()
    {
        if (_layout == null || playerStateMachine == null)
        {
            return;
        }

        bool isAiming = playerStateMachine.IsShooting == true && _isPaused == false && _isEncounterEnded == false && _isCutsceneHudHidden == false;
        if (isAiming != _lastAimingVisible)
        {
            _lastAimingVisible = isAiming;
            _layout.SetReticleVisible(isAiming);
        }

        if (isAiming == true && playerCombat != null)
        {
            _layout.SetRangedCharge(playerCombat.RangedChargeProgress, playerCombat.IsRangedCharged);
        }
    }

    private void RefreshBossDisplayName()
    {
        string rawName = "Corrupted Tree";
        if (bossBrain != null && bossBrain.ActiveBlueprint != null)
        {
            if (string.IsNullOrWhiteSpace(bossBrain.ActiveBlueprint.blueprintName) == false)
            {
                rawName = FormatBlueprintTitle(bossBrain.ActiveBlueprint.blueprintName);
            }
        }

        _resolvedBossDisplayName = rawName;
        if (_layout != null)
        {
            _layout.SetBossName(_resolvedBossDisplayName);
        }
    }

    private string FormatBlueprintTitle(string rawName)
    {
        if (rawName == "CorruptedTree_Boss01" || rawName == "Tree_Boss01_BaseKit")
        {
            return "Corrupted Tree";
        }

        return rawName.Replace('_', ' ').Trim();
    }

    private string BuildFightStatsLine()
    {
        int totalSeconds = Mathf.FloorToInt(_encounterElapsedSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        string minStr = minutes.ToString("00");
        string secStr = seconds.ToString("00");

        int maxFlasks = 5;
        int usedFlasks = 0;
        if (playerHealing != null)
        {
            maxFlasks = playerHealing.MaxFlasks;
            usedFlasks = maxFlasks - playerHealing.CurrentFlasks;
            if (usedFlasks < 0)
            {
                usedFlasks = 0;
            }
        }

        return "Time: " + minStr + ":" + secStr + "   |   Flasks Used: " + usedFlasks.ToString() + " / " + maxFlasks.ToString();
    }

    private void SetCursorUnlockedForUi(bool unlock)
    {
        if (cameraHandler != null)
        {
            cameraHandler.SetForceCursorUnlocked(unlock);
            return;
        }

        if (unlock == true)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void ResolveFallbackReferences()
    {
        if (playerStateMachine == null)
        {
            playerStateMachine = FindAnyObjectByType<PlayerStateMachine>();
        }

        if (playerStateMachine != null)
        {
            if (playerResources == null)
            {
                playerResources = playerStateMachine.GetComponent<Resources>();
            }
            if (playerHealing == null)
            {
                playerHealing = playerStateMachine.GetComponent<PlayerHealing>();
            }
            if (playerCombat == null)
            {
                playerCombat = playerStateMachine.GetComponent<PlayerCombat>();
            }
            if (legacyDebugMenu == null)
            {
                legacyDebugMenu = playerStateMachine.GetComponent<DebugMenu>();
            }
        }

        if (cameraHandler == null)
        {
            cameraHandler = FindAnyObjectByType<CameraHandler>();
        }

        if (bossBrain == null)
        {
            bossBrain = FindAnyObjectByType<BossBrain>();
        }

        if (bossBrain != null)
        {
            if (bossResources == null)
            {
                bossResources = bossBrain.GetComponentInChildren<Resources>();
            }
            if (bossTreeVisuals == null)
            {
                bossTreeVisuals = bossBrain.GetComponent<BossTreeVisualController>();
            }
        }

        if (audioController == null)
        {
            audioController = FindAnyObjectByType<CombatAudioController>();
        }
    }

    private float SafeRatio(float current, float max)
    {
        if (max <= 0.0001f)
        {
            return 0f;
        }

        return Mathf.Clamp01(current / max);
    }
}
