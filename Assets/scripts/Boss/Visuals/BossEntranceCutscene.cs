using UnityEngine;

public class BossEntranceCutscene : MonoBehaviour
{
    private const float SkipInputDelay = 0.25f;
    private const float RoarFlareDuration = 1.8f;

    [Header("Playback")]
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private float totalDuration = 6.2f;

    [Header("Scene References")]
    [SerializeField] private BossBrain bossBrain;
    [SerializeField] private BossTreeVisualController bossTreeVisuals;
    [SerializeField] private BossArenaAtmosphereController atmosphereController;
    [SerializeField] private CameraHandler cameraHandler;
    [SerializeField] private CombatHudController combatHud;
    [SerializeField] private CombatAudioController audioController;

    private BossCutsceneOverlay _overlay;
    private Camera _cutsceneCamera;
    private Transform _playerTransform;
    private ReadInput _playerInput;
    private PlayerMotor _playerMotor;
    private PlayerCombat _playerCombat;
    private PlayerHealing _playerHealing;

    private bool _isPlaying;
    private bool _hasLockedGameplay;
    private bool _awakeningTriggered;
    private bool _barkRetractTriggered;
    private float _elapsed;
    private float _timelineTime;
    private float _roarShakeTimer;

    private Vector3 _cachedPlayerPos;
    private Vector3 _cachedTrunkPos;
    private Vector3 _cachedTrunkXZ;
    private Vector3 _cachedCorePos;

    public bool IsPlaying
    {
        get { return _isPlaying; }
    }

    public float CutsceneElapsed
    {
        get { return _elapsed; }
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void Start()
    {
        ResolveReferences();
        if (BossSession.Instance != null)
        {
            if (BossSession.Instance.IsTutorialMode == true || BossSession.Instance.IsMenuShowcaseMode == true)
            {
                return;
            }
            if (BossSession.Instance.ConsumeSkipNextEntranceCutscene() == true)
            {
                SnapCameraToCombatStart();
                return;
            }
        }
        if (playOnStart == true)
        {
            StartCutscene();
        }
    }

    private void Update()
    {
        if (_isPlaying == false)
        {
            return;
        }

        if (_elapsed >= SkipInputDelay && BossEntranceCameraTimeline.IsSkipInputPressed() == true)
        {
            SkipCutscene();
            return;
        }

        float dt = Time.deltaTime;
        _elapsed = _elapsed + dt;
        float safeDuration = Mathf.Max(0.5f, totalDuration);
        if (_elapsed >= safeDuration)
        {
            CompleteCutscene(true);
            return;
        }

        _timelineTime = (_elapsed / safeDuration) * BossEntranceCameraTimeline.NominalDuration;
        UpdateChoreographyEvents(dt);
        UpdateOverlayState();
    }

    private void LateUpdate()
    {
        if (_isPlaying == true)
        {
            ApplyCameraForTimeline(_timelineTime);
        }
    }

    private void OnDisable()
    {
        if (_isPlaying == true || _hasLockedGameplay == true)
        {
            CompleteCutscene(false);
        }
    }

    private void OnDestroy()
    {
        if (_isPlaying == true || _hasLockedGameplay == true)
        {
            CompleteCutscene(false);
        }
        if (_overlay != null)
        {
            _overlay.Dispose();
            _overlay = null;
        }
    }

    public void StartCutscene()
    {
        ResolveReferences();
        if (_overlay == null)
        {
            _overlay = new BossCutsceneOverlay();
        }
        if (_overlay.IsInitialized == false)
        {
            _overlay.Build(transform);
        }
        if (_cutsceneCamera == null)
        {
            return;
        }

        BossEntranceCameraTimeline.ResolveAnchors(
            transform,
            _playerTransform,
            bossTreeVisuals,
            out _cachedPlayerPos,
            out _cachedTrunkPos,
            out _cachedTrunkXZ,
            out _cachedCorePos
        );

        _isPlaying = true;
        _elapsed = 0f;
        _timelineTime = 0f;
        _roarShakeTimer = 0f;
        _awakeningTriggered = false;
        _barkRetractTriggered = false;

        SetGameplayLocked(true);
        _overlay.SetVisible(true);
        _overlay.SetLetterboxProgress(0f);
        _overlay.SetTitleCardAlpha(0f);
        _overlay.SetSkipPromptAlpha(0f);

        if (bossTreeVisuals != null)
        {
            bossTreeVisuals.SetCoreChargeShake(0f);
            bossTreeVisuals.SetCoreExposed(false);
        }
        if (audioController != null)
        {
            audioController.StartBossLoop(CombatAudioCueId.BossRuneChargeLoop, _cachedCorePos);
        }

        ApplyCameraForTimeline(0f);
    }

    public void SkipCutscene()
    {
        if (_isPlaying == false && _hasLockedGameplay == false)
        {
            return;
        }

        CompleteCutscene(true);
    }

    private void SnapCameraToCombatStart()
    {
        if (_cutsceneCamera == null)
        {
            return;
        }

        BossEntranceCameraTimeline.ResolveAnchors(
            transform,
            _playerTransform,
            bossTreeVisuals,
            out _cachedPlayerPos,
            out _cachedTrunkPos,
            out _cachedTrunkXZ,
            out _cachedCorePos
        );

        Vector3 handoffPos;
        Vector3 handoffFocus;
        BossEntranceCameraTimeline.ComputeCombatHandoffPose(
            _cachedPlayerPos,
            _cachedTrunkPos,
            _playerTransform,
            cameraHandler,
            out handoffPos,
            out handoffFocus
        );
        _cutsceneCamera.transform.position = handoffPos;
        _cutsceneCamera.transform.LookAt(handoffFocus);
        if (cameraHandler != null)
        {
            cameraHandler.SnapAnglesToTransform(_cutsceneCamera.transform);
        }
    }

    private void CompleteCutscene(bool snapCameraToCombat)
    {
        _isPlaying = false;
        _roarShakeTimer = 0f;

        if (bossTreeVisuals != null)
        {
            bossTreeVisuals.SetCoreChargeShake(0f);
            bossTreeVisuals.SetCoreExposed(false);
        }
        if (audioController != null)
        {
            audioController.StopBossLoop();
        }
        if (_overlay != null)
        {
            _overlay.SetTitleCardAlpha(0f);
            _overlay.SetSkipPromptAlpha(0f);
            _overlay.SetLetterboxProgress(0f);
            _overlay.SetVisible(false);
        }

        if (snapCameraToCombat == true)
        {
            SnapCameraToCombatStart();
        }

        SetGameplayLocked(false);
    }

    private void SetGameplayLocked(bool locked)
    {
        _hasLockedGameplay = locked;
        bool gameplayEnabled = locked == false;

        if (cameraHandler != null) { cameraHandler.SetCutsceneOverride(locked); }
        if (combatHud != null) { combatHud.SetCutsceneHudHidden(locked); }
        if (_playerInput != null) { _playerInput.enabled = gameplayEnabled; }
        if (_playerMotor != null) { _playerMotor.enabled = gameplayEnabled; }
        if (_playerCombat != null) { _playerCombat.enabled = gameplayEnabled; }
        if (_playerHealing != null) { _playerHealing.enabled = gameplayEnabled; }
        if (bossBrain != null) { bossBrain.SetAiAutoEvaluationEnabled(gameplayEnabled); }
    }

    private void UpdateChoreographyEvents(float dt)
    {
        if (_roarShakeTimer > 0f)
        {
            _roarShakeTimer = Mathf.Max(0f, _roarShakeTimer - dt);
        }

        if (_awakeningTriggered == false && _timelineTime >= BossEntranceCameraTimeline.AwakeningTime)
        {
            _awakeningTriggered = true;
            _roarShakeTimer = BossEntranceCameraTimeline.RoarShakeDecayDuration;
            if (bossTreeVisuals != null)
            {
                bossTreeVisuals.SetCoreExposed(true);
            }
            if (atmosphereController != null)
            {
                atmosphereController.TriggerBloomWallFlare(RoarFlareDuration);
            }
            if (audioController != null)
            {
                audioController.StopBossLoop();
                audioController.PlayCueAt(CombatAudioCueId.BossPhase2Roar, _cachedCorePos);
            }
        }

        if (_barkRetractTriggered == false && _timelineTime >= BossEntranceCameraTimeline.BarkRetractTime)
        {
            _barkRetractTriggered = true;
            if (bossTreeVisuals != null)
            {
                bossTreeVisuals.SetCoreChargeShake(0f);
                bossTreeVisuals.SetCoreExposed(false);
            }
            if (audioController != null)
            {
                audioController.PlayCueAt(CombatAudioCueId.BossBarkRetract, _cachedCorePos);
            }
        }

        if (bossTreeVisuals != null && _barkRetractTriggered == false)
        {
            bossTreeVisuals.SetCoreChargeShake(BossEntranceCameraTimeline.ComputeCoreChargeShake(_timelineTime));
        }
    }

    private void UpdateOverlayState()
    {
        if (_overlay == null)
        {
            return;
        }

        _overlay.SetLetterboxProgress(BossEntranceCameraTimeline.EvaluateLetterboxProgress(_timelineTime));
        _overlay.SetTitleCardAlpha(BossEntranceCameraTimeline.EvaluateTitleCardAlpha(_timelineTime));
        _overlay.SetSkipPromptAlpha(BossEntranceCameraTimeline.EvaluateSkipPromptAlpha(_elapsed, _timelineTime));
    }

    private void ApplyCameraForTimeline(float t)
    {
        if (_cutsceneCamera == null)
        {
            return;
        }

        Vector3 camPos;
        Vector3 lookTarget;
        BossEntranceCameraTimeline.EvaluateCameraPose(
            t,
            _elapsed,
            _roarShakeTimer,
            _cachedPlayerPos,
            _cachedTrunkPos,
            _cachedTrunkXZ,
            _cachedCorePos,
            _playerTransform,
            cameraHandler,
            out camPos,
            out lookTarget
        );

        _cutsceneCamera.transform.position = camPos;
        _cutsceneCamera.transform.LookAt(lookTarget);
    }

    private void ResolveReferences()
    {
        if (bossBrain == null) { bossBrain = FindAnyObjectByType<BossBrain>(); }
        if (bossTreeVisuals == null) { bossTreeVisuals = FindAnyObjectByType<BossTreeVisualController>(); }
        if (atmosphereController == null) { atmosphereController = GetComponent<BossArenaAtmosphereController>(); }
        if (atmosphereController == null) { atmosphereController = FindAnyObjectByType<BossArenaAtmosphereController>(); }
        if (cameraHandler == null) { cameraHandler = FindAnyObjectByType<CameraHandler>(); }
        if (combatHud == null) { combatHud = FindAnyObjectByType<CombatHudController>(); }
        if (audioController == null) { audioController = FindAnyObjectByType<CombatAudioController>(); }

        if (_cutsceneCamera == null && cameraHandler != null)
        {
            _cutsceneCamera = cameraHandler.GetComponent<Camera>();
        }
        if (_cutsceneCamera == null)
        {
            _cutsceneCamera = Camera.main;
        }

        if (_playerTransform == null && cameraHandler != null && cameraHandler.Target != null)
        {
            _playerTransform = cameraHandler.Target;
        }
        if (_playerTransform == null)
        {
            PlayerStateMachine playerState = FindAnyObjectByType<PlayerStateMachine>();
            if (playerState != null)
            {
                _playerTransform = playerState.transform;
            }
        }
        if (_playerTransform != null)
        {
            if (_playerInput == null) { _playerInput = _playerTransform.GetComponent<ReadInput>(); }
            if (_playerMotor == null) { _playerMotor = _playerTransform.GetComponent<PlayerMotor>(); }
            if (_playerCombat == null) { _playerCombat = _playerTransform.GetComponent<PlayerCombat>(); }
            if (_playerHealing == null) { _playerHealing = _playerTransform.GetComponent<PlayerHealing>(); }
        }
    }
}
