using System;
using UnityEngine;

public class BossDeathCutscene : MonoBehaviour
{
    private const float UpperDropDuration = 0.18f;
    private const float UpperTipDuration = 0.56f;
    private const float UpperReboundDuration = 0.22f;

    private static readonly float[] CrackBeatTimes = new float[] { 0.30f, 0.85f, 1.42f, 1.92f };

    private BossBrain _bossBrain;
    private BossTreeVisualController _treeVisuals;
    private BossArenaAtmosphereController _atmosphereController;
    private CameraHandler _cameraHandler;
    private CombatHudController _combatHud;
    private CombatAudioController _audioController;
    private Camera _cutsceneCamera;
    private Transform _playerTransform;
    private ReadInput _playerInput;
    private PlayerMotor _playerMotor;
    private PlayerCombat _playerCombat;
    private PlayerHealing _playerHealing;

    private BossCutsceneOverlay _overlay;
    private BossDeathCoreFractureVfx _fractureVfx;
    private BossDeathGlassAudio _glassAudio;

    private bool _isPlaying;
    private bool _hasCompleted;
    private bool _wasAlreadyStaggered;
    private bool _hasShatteredCore;
    private bool _hasLandedTrunkImpact;
    private int _appliedCrackStage;
    private float _elapsed;
    private float _shakeTimer;
    private float _shakeAmplitude;
    private float _shakeDuration = 0.25f;

    private Vector3 _coreAnchorPos;
    private Vector3 _trunkAnchorPos;
    private Vector3 _cameraApproachDir;
    private Vector3 _fallDirXZ;
    private Vector3 _upperStartPos;
    private Quaternion _upperStartRot;
    private Vector3 _upperRestPos;
    private Quaternion _upperRestRot;
    private float _floorY;

    public bool IsPlaying { get { return _isPlaying; } }
    public bool HasCompleted { get { return _hasCompleted; } }

    public event Action OnCutsceneCompleted;

    public void PlayDeathCutscene()
    {
        if (_isPlaying == true || _hasCompleted == true) { return; }

        ResolveReferences();
        if (_bossBrain != null) { _bossBrain.ClearActiveAttackAndHazards(); _bossBrain.SetAiAutoEvaluationEnabled(false); }
        GameMusicService.FadeOutForOutcome();
        if (_overlay == null) { _overlay = new BossCutsceneOverlay(); _overlay.Build(transform); }

        _glassAudio = new BossDeathGlassAudio();
        _glassAudio.Initialize(transform);

        BossDeathCameraTimeline.ComputeSceneAnchors(
            transform, _treeVisuals, _playerTransform,
            out _floorY, out _trunkAnchorPos, out _coreAnchorPos,
            out _upperStartPos, out _upperStartRot, out _upperRestPos, out _upperRestRot,
            out _cameraApproachDir, out _fallDirXZ
        );

        if (_treeVisuals != null)
        {
            _wasAlreadyStaggered = _treeVisuals.IsStaggered;
            _treeVisuals.SetCoreExposed(true);
            _treeVisuals.SetCoreChargeShake(0.22f);
            _treeVisuals.SetUpperTrunkExternallyControlled(true);
            _treeVisuals.SetCoreAndBarkExternallyControlled(false);
        }

        bool isPhase2 = _treeVisuals != null && _treeVisuals.IsPhase2 == true;
        float coreRadius = 0.68f;
        if (_treeVisuals != null) { coreRadius = _treeVisuals.CoreVisualRadius; }

        _fractureVfx = new BossDeathCoreFractureVfx();
        _fractureVfx.Initialize(_coreAnchorPos, coreRadius, _floorY, isPhase2);

        _isPlaying = true;
        _hasCompleted = false;
        _hasShatteredCore = false;
        _hasLandedTrunkImpact = false;
        _appliedCrackStage = 0;
        _elapsed = 0f;
        _shakeTimer = 0f;

        SetGameplayLocked(true);
        _overlay.SetVisible(true);
        _overlay.SetTitleCardAlpha(0f);
        _overlay.SetLetterboxProgress(0f);
        _overlay.SetSkipPromptAlpha(0f);

        UpdateCameraPose();
    }

    public void SkipCutscene()
    {
        if (_isPlaying == false) { return; }
        EnsureDefeatedFinalVisualState();
        CompleteCutscene();
    }

    private void Update()
    {
        if (_isPlaying == false) { return; }

        if (_elapsed >= BossDeathCameraTimeline.SkipInputDelay && BossEntranceCameraTimeline.IsSkipInputPressed() == true)
        {
            SkipCutscene();
            return;
        }

        float dt = Time.deltaTime;
        _elapsed = _elapsed + dt;

        if (_shakeTimer > 0f) { _shakeTimer = Mathf.Max(0f, _shakeTimer - dt); }

        UpdateChoreography();

        if (_fractureVfx != null) { _fractureVfx.Tick(dt); }

        UpdateOverlay();
        UpdateCameraPose();

        if (_elapsed >= BossDeathCameraTimeline.TotalDuration)
        {
            EnsureDefeatedFinalVisualState();
            CompleteCutscene();
        }
    }

    private void OnDestroy()
    {
        if (_overlay != null) { _overlay.Dispose(); _overlay = null; }
        if (_fractureVfx != null) { _fractureVfx.Dispose(); _fractureVfx = null; }
        if (_glassAudio != null) { _glassAudio.Dispose(); _glassAudio = null; }
    }

    private void UpdateChoreography()
    {
        if (_hasShatteredCore == false)
        {
            UpdateCoreCrackingBeats();
        }

        if (_hasShatteredCore == false && _elapsed >= BossDeathCameraTimeline.ShatterTime)
        {
            TriggerCoreShatterBeat();
        }

        if (_elapsed >= BossDeathCameraTimeline.CollapseStartTime)
        {
            UpdateUpperTreeCollapse();
        }
    }

    private void UpdateCoreCrackingBeats()
    {
        // Keep bark slabs wide open and trunk held steady even if BossBrain.StopAndReset ran after PlayDeathCutscene
        if (_treeVisuals != null)
        {
            _treeVisuals.SetCoreExposed(true);
            _treeVisuals.SetUpperTrunkExternallyControlled(true);
        }

        while (_appliedCrackStage < CrackBeatTimes.Length && _elapsed >= CrackBeatTimes[_appliedCrackStage])
        {
            int nextStage = _appliedCrackStage + 1;
            _appliedCrackStage = nextStage;

            if (_fractureVfx != null) { _fractureVfx.SetCrackStage(nextStage); }
            if (_glassAudio != null) { _glassAudio.PlayCrack(nextStage - 1); }

            TriggerCameraShake(0.06f + (nextStage * 0.024f), 0.22f);
            if (_atmosphereController != null) { _atmosphereController.TriggerBloomWallFlare(0.35f); }
        }

        float tension = Mathf.Clamp01(_elapsed / BossDeathCameraTimeline.ShatterTime);
        if (_treeVisuals != null)
        {
            _treeVisuals.SetCoreChargeShake(Mathf.Lerp(0.18f, 1.30f, tension * tension));
            if (_treeVisuals.CorePivot != null)
            {
                _coreAnchorPos = _treeVisuals.CorePivot.position;
                if (_fractureVfx != null)
                {
                    _fractureVfx.UpdateCoreAnchor(_coreAnchorPos, _treeVisuals.CorePivot.rotation, tension);
                }
            }
        }
    }

    private void TriggerCoreShatterBeat()
    {
        _hasShatteredCore = true;
        DisableCoreVisuals();

        if (_fractureVfx != null) { _fractureVfx.TriggerShatterExplosion(_coreAnchorPos); }

        if (_treeVisuals != null)
        {
            _treeVisuals.SetCoreChargeShake(0f);
            _treeVisuals.TriggerBarkBlastOutward(13.5f);
        }

        if (_glassAudio != null) { _glassAudio.PlayShatter(); }
        if (_audioController != null)
        {
            _audioController.StopBossLoop();
            _audioController.PlayCue(CombatAudioCueId.BossDeath);
            _audioController.PlayCueAt(CombatAudioCueId.BossCoreShockwaveBoom, _coreAnchorPos);
        }

        if (_atmosphereController != null) { _atmosphereController.TriggerBloomWallFlare(1.2f); }
        TriggerCameraShake(0.28f, 0.55f);
    }

    private void UpdateUpperTreeCollapse()
    {
        if (_treeVisuals == null || _treeVisuals.UpperTrunkPivot == null || _wasAlreadyStaggered == true)
        {
            return;
        }

        if (_elapsed < BossDeathCameraTimeline.CollapseShudderEnd)
        {
            float shudderSpan = Mathf.Max(0.01f, BossDeathCameraTimeline.CollapseShudderEnd - BossDeathCameraTimeline.CollapseStartTime);
            float shudderU = (_elapsed - BossDeathCameraTimeline.CollapseStartTime) / shudderSpan;
            float jitter = Mathf.Sin(_elapsed * 65f) * 0.10f * (1f - (shudderU * 0.3f));
            _treeVisuals.UpperTrunkPivot.position = _upperStartPos + new Vector3(jitter, -shudderU * 0.25f, jitter * 0.6f);
            return;
        }

        float fallElapsed = _elapsed - BossDeathCameraTimeline.CollapseShudderEnd;
        Vector3 impactPos;
        bool impacted = BossTreeStaggerMotion.EvaluateUpperTrunkCollapse(
            fallElapsed, _treeVisuals.UpperTrunkPivot, _fallDirXZ,
            _upperStartPos, _upperStartRot, _upperRestPos, _upperRestRot,
            _floorY, _treeVisuals.UpperFallOutwardOffset, _treeVisuals.UpperFallGroundedY,
            UpperDropDuration, UpperTipDuration, UpperReboundDuration, out impactPos
        );

        if (impacted == true && _hasLandedTrunkImpact == false)
        {
            _hasLandedTrunkImpact = true;
            TriggerCameraShake(0.24f, 0.45f);
            if (_audioController != null)
            {
                _audioController.PlayCueAt(CombatAudioCueId.BossStaggerCollapse, impactPos);
                _audioController.PlayCueAt(CombatAudioCueId.BossTrunkSlamImpact, impactPos);
            }
        }
    }

    private void EnsureDefeatedFinalVisualState()
    {
        DisableCoreVisuals();
        if (_treeVisuals == null) { return; }

        _treeVisuals.SetCoreChargeShake(0f);
        _treeVisuals.SetCorePunishWindow(false);
        _treeVisuals.SetUpperTrunkExternallyControlled(true);

        if (_wasAlreadyStaggered == false && _treeVisuals.UpperTrunkPivot != null)
        {
            Vector3 ignoredImpact;
            BossTreeStaggerMotion.EvaluateUpperTrunkCollapse(
                10.0f, _treeVisuals.UpperTrunkPivot, _fallDirXZ,
                _upperStartPos, _upperStartRot, _upperRestPos, _upperRestRot,
                _floorY, _treeVisuals.UpperFallOutwardOffset, _treeVisuals.UpperFallGroundedY,
                UpperDropDuration, UpperTipDuration, UpperReboundDuration, out ignoredImpact
            );
        }
    }

    private void DisableCoreVisuals()
    {
        if (_treeVisuals == null || _treeVisuals.CorePivot == null) { return; }
        Transform core = _treeVisuals.CorePivot;

        Renderer[] renderers = core.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++) { if (renderers[i] != null) { renderers[i].enabled = false; } }

        Light[] lights = core.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++) { if (lights[i] != null) { lights[i].enabled = false; } }

        Collider[] colliders = core.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++) { if (colliders[i] != null) { colliders[i].enabled = false; } }
    }

    private void UpdateOverlay()
    {
        if (_overlay == null) { return; }
        _overlay.SetLetterboxProgress(BossDeathCameraTimeline.EvaluateLetterboxProgress(_elapsed));
        _overlay.SetTitleCardAlpha(0f);
        _overlay.SetSkipPromptAlpha(BossDeathCameraTimeline.EvaluateSkipPromptAlpha(_elapsed));
    }

    private void UpdateCameraPose()
    {
        if (_cutsceneCamera == null) { return; }

        Vector3 camPos;
        Vector3 lookTarget;
        BossDeathCameraTimeline.EvaluateCameraPose(
            _elapsed, _shakeTimer, _shakeDuration, _shakeAmplitude,
            _coreAnchorPos, _trunkAnchorPos, _cameraApproachDir, _fallDirXZ,
            out camPos, out lookTarget
        );

        _cutsceneCamera.transform.position = camPos;
        _cutsceneCamera.transform.LookAt(lookTarget);
    }

    private void CompleteCutscene()
    {
        _isPlaying = false;
        _hasCompleted = true;

        if (_overlay != null)
        {
            _overlay.SetSkipPromptAlpha(0f);
            _overlay.SetLetterboxProgress(0f);
            _overlay.SetVisible(false);
        }

        if (OnCutsceneCompleted != null) { OnCutsceneCompleted.Invoke(); }
    }

    private void SetGameplayLocked(bool locked)
    {
        bool enabledState = locked == false;
        if (_cameraHandler != null) { _cameraHandler.SetCutsceneOverride(locked); }
        if (_combatHud != null) { _combatHud.SetCutsceneHudHidden(locked); }
        if (_playerInput != null) { _playerInput.enabled = enabledState; }
        if (_playerMotor != null) { _playerMotor.enabled = enabledState; }
        if (_playerCombat != null) { _playerCombat.enabled = enabledState; }
        if (_playerHealing != null) { _playerHealing.enabled = enabledState; }
    }

    private void TriggerCameraShake(float amplitude, float duration)
    {
        _shakeAmplitude = amplitude;
        _shakeDuration = duration;
        _shakeTimer = duration;
    }

    private void ResolveReferences()
    {
        if (_bossBrain == null) { _bossBrain = GetComponent<BossBrain>(); }
        if (_bossBrain == null) { _bossBrain = FindAnyObjectByType<BossBrain>(); }
        if (_treeVisuals == null) { _treeVisuals = GetComponent<BossTreeVisualController>(); }
        if (_treeVisuals == null) { _treeVisuals = FindAnyObjectByType<BossTreeVisualController>(); }
        if (_atmosphereController == null) { _atmosphereController = FindAnyObjectByType<BossArenaAtmosphereController>(); }
        if (_cameraHandler == null) { _cameraHandler = FindAnyObjectByType<CameraHandler>(); }
        if (_combatHud == null) { _combatHud = FindAnyObjectByType<CombatHudController>(); }
        if (_audioController == null) { _audioController = FindAnyObjectByType<CombatAudioController>(); }

        if (_cutsceneCamera == null && _cameraHandler != null) { _cutsceneCamera = _cameraHandler.GetComponent<Camera>(); }
        if (_cutsceneCamera == null) { _cutsceneCamera = Camera.main; }

        if (_playerTransform == null && _cameraHandler != null && _cameraHandler.Target != null) { _playerTransform = _cameraHandler.Target; }
        if (_playerTransform == null)
        {
            PlayerStateMachine psm = FindAnyObjectByType<PlayerStateMachine>();
            if (psm != null) { _playerTransform = psm.transform; }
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
