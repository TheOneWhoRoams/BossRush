using UnityEngine;
using UnityEngine.InputSystem;

public class BossEntranceCutscene : MonoBehaviour
{
    private const float NominalDuration = 6.2f;
    private const float Beat1End = 1.8f;
    private const float Beat2End = 3.6f;
    private const float Beat3End = 5.1f;
    private const float AwakeningTime = 2.0f;
    private const float BarkRetractTime = 3.70f;
    private const float SkipInputDelay = 0.25f;
    private const float RoarFlareDuration = 1.8f;
    private const float RoarShakeAmplitude = 0.18f;
    private const float RoarShakeDecayDuration = 1.15f;
    private const float CombatHandoffPitchDeg = 7.5f;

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

    public bool IsPlaying { get { return _isPlaying; } }
    public float CutsceneElapsed { get { return _elapsed; } }

    private void Awake() { ResolveReferences(); }
    private void LateUpdate() { if (_isPlaying == true) { ApplyCameraForTimeline(_timelineTime); } }
    private void OnDisable() { if (_isPlaying == true || _hasLockedGameplay == true) { CompleteCutscene(false); } }

    private void Start()
    {
        ResolveReferences();
        if (BossSession.Instance != null && BossSession.Instance.IsTutorialMode == true)
        {
            return;
        }
        if (playOnStart == true) { StartCutscene(); }
    }

    private void Update()
    {
        if (_isPlaying == false) { return; }
        if (_elapsed >= SkipInputDelay && CheckSkipInputPressed() == true)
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

        _timelineTime = (_elapsed / safeDuration) * NominalDuration;
        UpdateChoreographyEvents(dt);
        UpdateOverlayState();
    }

    private void OnDestroy()
    {
        if (_isPlaying == true || _hasLockedGameplay == true) { CompleteCutscene(false); }
        if (_overlay != null)
        {
            _overlay.Dispose();
            _overlay = null;
        }
    }

    public void StartCutscene()
    {
        ResolveReferences();
        if (_overlay == null) { _overlay = new BossCutsceneOverlay(); }
        if (_overlay.IsInitialized == false) { _overlay.Build(transform); }
        if (_cutsceneCamera == null) { return; }

        CacheAnchors();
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
        if (_isPlaying == false && _hasLockedGameplay == false) { return; }
        CompleteCutscene(true);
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
        if (audioController != null) { audioController.StopBossLoop(); }
        if (_overlay != null)
        {
            _overlay.SetTitleCardAlpha(0f);
            _overlay.SetSkipPromptAlpha(0f);
            _overlay.SetLetterboxProgress(0f);
            _overlay.SetVisible(false);
        }

        if (snapCameraToCombat == true && _cutsceneCamera != null)
        {
            Vector3 handoffPos;
            Vector3 handoffFocus;
            ComputeCombatHandoffPose(out handoffPos, out handoffFocus);
            _cutsceneCamera.transform.position = handoffPos;
            _cutsceneCamera.transform.LookAt(handoffFocus);
            if (cameraHandler != null) { cameraHandler.SnapAnglesToTransform(_cutsceneCamera.transform); }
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
        if (_roarShakeTimer > 0f) { _roarShakeTimer = Mathf.Max(0f, _roarShakeTimer - dt); }

        if (_awakeningTriggered == false && _timelineTime >= AwakeningTime)
        {
            _awakeningTriggered = true;
            _roarShakeTimer = RoarShakeDecayDuration;
            if (bossTreeVisuals != null) { bossTreeVisuals.SetCoreExposed(true); }
            if (atmosphereController != null) { atmosphereController.TriggerBloomWallFlare(RoarFlareDuration); }
            if (audioController != null)
            {
                audioController.StopBossLoop();
                audioController.PlayCueAt(CombatAudioCueId.BossPhase2Roar, _cachedCorePos);
            }
        }

        if (_barkRetractTriggered == false && _timelineTime >= BarkRetractTime)
        {
            _barkRetractTriggered = true;
            if (bossTreeVisuals != null)
            {
                bossTreeVisuals.SetCoreChargeShake(0f);
                bossTreeVisuals.SetCoreExposed(false);
            }
            if (audioController != null) { audioController.PlayCueAt(CombatAudioCueId.BossBarkRetract, _cachedCorePos); }
        }

        if (bossTreeVisuals != null && _barkRetractTriggered == false)
        {
            bossTreeVisuals.SetCoreChargeShake(ComputeCoreChargeShake(_timelineTime));
        }
    }

    private void UpdateOverlayState()
    {
        if (_overlay == null) { return; }

        float letterbox = 1f;
        if (_timelineTime < 0.55f) { letterbox = SmoothCubic(_timelineTime / 0.55f); }
        else if (_timelineTime > 5.30f) { letterbox = 1f - SmoothCubic((_timelineTime - 5.30f) / (NominalDuration - 5.30f)); }
        _overlay.SetLetterboxProgress(letterbox);

        float titleAlpha = 0f;
        if (_timelineTime >= 3.65f && _timelineTime <= 5.45f)
        {
            if (_timelineTime < 4.10f) { titleAlpha = SmoothCubic((_timelineTime - 3.65f) / 0.45f); }
            else if (_timelineTime > 5.00f) { titleAlpha = 1f - SmoothCubic((_timelineTime - 5.00f) / 0.45f); }
            else { titleAlpha = 1f; }
        }
        _overlay.SetTitleCardAlpha(titleAlpha);

        float skipAlpha = 0f;
        if (_elapsed > 0.35f && _timelineTime < 5.00f) { skipAlpha = Mathf.Clamp01((_elapsed - 0.35f) / 0.30f); }
        else if (_timelineTime >= 5.00f && _timelineTime < 5.30f) { skipAlpha = 1f - Mathf.Clamp01((_timelineTime - 5.00f) / 0.30f); }
        _overlay.SetSkipPromptAlpha(skipAlpha);
    }

    private void ApplyCameraForTimeline(float t)
    {
        if (_cutsceneCamera == null) { return; }

        Vector3 b1End = _cachedTrunkXZ + new Vector3(-7.5f, 3.6f, 13.5f);
        Vector3 b2End = _cachedTrunkXZ + new Vector3(4.8f, 3.2f, 8.8f);
        Vector3 b3End = _cachedTrunkXZ + new Vector3(7.2f, 4.4f, 11.2f);
        Vector3 look1End = _cachedTrunkPos + new Vector3(0f, 4.2f, 0f);
        Vector3 look2End = _cachedCorePos + new Vector3(0f, 0.8f, 0f);
        Vector3 look3End = _cachedCorePos + new Vector3(0f, 0.35f, 0f);

        Vector3 camPos;
        Vector3 lookTarget;
        if (t < Beat1End)
        {
            float u = SmoothCubic(t / Beat1End);
            camPos = Vector3.Lerp(_cachedPlayerPos + new Vector3(-2.4f, 1.35f, 3.2f), b1End, u);
            lookTarget = Vector3.Lerp(_cachedTrunkPos + new Vector3(0f, 3.5f, 0f), look1End, u);
        }
        else if (t < Beat2End)
        {
            float u = SmoothCubic((t - Beat1End) / (Beat2End - Beat1End));
            float inv = 1f - u;
            Vector3 b2Mid = _cachedTrunkXZ + new Vector3(-6.0f, 1.9f, 9.5f);
            camPos = (b1End * (inv * inv)) + (b2Mid * (2f * inv * u)) + (b2End * (u * u));
            lookTarget = Vector3.Lerp(look1End, look2End, u);
        }
        else if (t < Beat3End)
        {
            float u = SmoothCubic((t - Beat2End) / (Beat3End - Beat2End));
            camPos = Vector3.Lerp(b2End, b3End, u);
            lookTarget = Vector3.Lerp(look2End, look3End, u);
        }
        else
        {
            float u = SmoothCubic((t - Beat3End) / (NominalDuration - Beat3End));
            Vector3 handoffPos;
            Vector3 handoffFocus;
            ComputeCombatHandoffPose(out handoffPos, out handoffFocus);
            camPos = Vector3.Lerp(b3End, handoffPos, u);
            lookTarget = Vector3.Lerp(look3End, handoffFocus, u);
        }

        if (_roarShakeTimer > 0f)
        {
            float norm = Mathf.Clamp01(_roarShakeTimer / RoarShakeDecayDuration);
            float amp = RoarShakeAmplitude * norm * norm;
            float phase = _elapsed * 47.0f;
            camPos = camPos + new Vector3(Mathf.Sin(phase) * amp, Mathf.Cos(phase * 1.29f) * amp * 0.72f, Mathf.Sin(phase * 0.83f) * amp * 0.45f);
        }

        _cutsceneCamera.transform.position = camPos;
        _cutsceneCamera.transform.LookAt(lookTarget);
    }

    private void ComputeCombatHandoffPose(out Vector3 camPos, out Vector3 focusPoint)
    {
        Vector3 playerPos = _cachedPlayerPos;
        if (_playerTransform != null) { playerPos = _playerTransform.position; }

        Vector3 offset = new Vector3(0f, 1.5f, 0f);
        float dist = 5.0f;
        if (cameraHandler != null)
        {
            offset = cameraHandler.DefaultOffset;
            dist = cameraHandler.DefaultDistance;
        }

        Vector3 flatToTree = new Vector3(_cachedTrunkPos.x - playerPos.x, 0f, _cachedTrunkPos.z - playerPos.z);
        if (flatToTree.sqrMagnitude < 0.0001f)
        {
            if (_playerTransform != null) { flatToTree = new Vector3(_playerTransform.forward.x, 0f, _playerTransform.forward.z); }
            else { flatToTree = Vector3.back; }
        }
        flatToTree.Normalize();

        float yawDeg = Mathf.Atan2(flatToTree.x, flatToTree.z) * Mathf.Rad2Deg;
        focusPoint = playerPos + (Quaternion.Euler(0f, yawDeg, 0f) * offset);
        Vector3 lookDir = Quaternion.Euler(CombatHandoffPitchDeg, yawDeg, 0f) * Vector3.forward;
        camPos = focusPoint - (lookDir * dist);
    }

    private float ComputeCoreChargeShake(float t)
    {
        if (t < Beat1End) { return 0f; }
        if (t < AwakeningTime) { return Mathf.Lerp(0f, 0.35f, (t - Beat1End) / (AwakeningTime - Beat1End)); }
        if (t < 3.25f) { return Mathf.Lerp(0.35f, 1.0f, (t - AwakeningTime) / (3.25f - AwakeningTime)); }
        return Mathf.Lerp(1.0f, 0f, Mathf.Clamp01((t - 3.25f) / (BarkRetractTime - 3.25f)));
    }

    private bool CheckSkipInputPressed()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            bool pressed = kb.spaceKey.wasPressedThisFrame == true || kb.enterKey.wasPressedThisFrame == true
                || kb.numpadEnterKey.wasPressedThisFrame == true || kb.escapeKey.wasPressedThisFrame == true;
            if (pressed == true) { return true; }
        }
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame == true) { return true; }
        return false;
    }

    private void CacheAnchors()
    {
        _cachedPlayerPos = new Vector3(0.11f, 1.33f, 0.29f);
        if (_playerTransform != null) { _cachedPlayerPos = _playerTransform.position; }

        float floorY = 0f;
        _cachedTrunkPos = transform.position;
        if (bossTreeVisuals != null)
        {
            floorY = bossTreeVisuals.FloorY;
            if (bossTreeVisuals.TrunkAnchor != null) { _cachedTrunkPos = bossTreeVisuals.TrunkAnchor.position; }
        }

        _cachedTrunkXZ = new Vector3(_cachedTrunkPos.x, floorY, _cachedTrunkPos.z);
        _cachedCorePos = _cachedTrunkPos + new Vector3(0f, 5.5f, 0f);
        if (bossTreeVisuals != null)
        {
            if (bossTreeVisuals.CorePivot != null) { _cachedCorePos = bossTreeVisuals.CorePivot.position; }
            else { _cachedCorePos = bossTreeVisuals.CoreRestWorldPos; }
        }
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

        if (_cutsceneCamera == null && cameraHandler != null) { _cutsceneCamera = cameraHandler.GetComponent<Camera>(); }
        if (_cutsceneCamera == null) { _cutsceneCamera = Camera.main; }

        if (_playerTransform == null && cameraHandler != null && cameraHandler.Target != null) { _playerTransform = cameraHandler.Target; }
        if (_playerTransform == null)
        {
            PlayerStateMachine playerState = FindAnyObjectByType<PlayerStateMachine>();
            if (playerState != null) { _playerTransform = playerState.transform; }
        }
        if (_playerTransform != null)
        {
            if (_playerInput == null) { _playerInput = _playerTransform.GetComponent<ReadInput>(); }
            if (_playerMotor == null) { _playerMotor = _playerTransform.GetComponent<PlayerMotor>(); }
            if (_playerCombat == null) { _playerCombat = _playerTransform.GetComponent<PlayerCombat>(); }
            if (_playerHealing == null) { _playerHealing = _playerTransform.GetComponent<PlayerHealing>(); }
        }
    }

    private float SmoothCubic(float t)
    {
        float clamped = Mathf.Clamp01(t);
        return clamped * clamped * (3f - (2f * clamped));
    }
}
