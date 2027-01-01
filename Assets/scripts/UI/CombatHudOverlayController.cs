using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CombatHudOverlayController
{
    private const float OverlayFadeDuration = 0.28f;

    private readonly MonoBehaviour _coroutineHost;
    private readonly CombatHudLayout _layout;
    private readonly CameraHandler _cameraHandler;
    private readonly BossBrain _bossBrain;
    private readonly CombatAudioController _audioController;
    private readonly float _outcomeDelaySeconds;

    private bool _isPaused;
    private bool _isEncounterEnded;
    private bool _isVictoryOutcome;
    private bool _isTutorialMode;
    private string _resolvedBossDisplayName = "Corrupted Tree";
    private Coroutine _outcomeCoroutine;
    private BossDeathCutscene _boundDeathCutscene;
    private string _pendingVictoryStatsLine = "";

    public bool IsPaused { get { return _isPaused; } }
    public bool IsEncounterEnded { get { return _isEncounterEnded; } }

    public bool IsTutorialMode
    {
        get { return _isTutorialMode; }
        set { _isTutorialMode = value; }
    }

    public CombatHudOverlayController(
        MonoBehaviour coroutineHost,
        CombatHudLayout layout,
        CameraHandler cameraHandler,
        BossBrain bossBrain,
        CombatAudioController audioController,
        float outcomeDelaySeconds)
    {
        _coroutineHost = coroutineHost;
        _layout = layout;
        _cameraHandler = cameraHandler;
        _bossBrain = bossBrain;
        _audioController = audioController;
        _outcomeDelaySeconds = outcomeDelaySeconds;
    }

    public void RefreshBossDisplayName()
    {
        string rawName = "Corrupted Tree";
        if (_bossBrain != null && _bossBrain.ActiveBlueprint != null)
        {
            if (string.IsNullOrWhiteSpace(_bossBrain.ActiveBlueprint.blueprintName) == false)
            {
                rawName = FormatBlueprintTitle(_bossBrain.ActiveBlueprint.blueprintName);
            }
        }

        _resolvedBossDisplayName = rawName;
        if (_layout != null) { _layout.SetBossName(_resolvedBossDisplayName); }
    }

    public void ResetPauseOnDisable()
    {
        UnbindDeathCutscene();
        if (_isPaused == true)
        {
            Time.timeScale = 1f;
            _isPaused = false;
            if (_audioController != null) { _audioController.SetCombatAudioPaused(false); }
        }
    }

    public void SetPauseOpen(bool isOpen, bool isCutsceneHudHidden, string statsLine)
    {
        if (_isEncounterEnded == true) { return; }
        if (isOpen == true && isCutsceneHudHidden == true) { return; }

        _isPaused = isOpen;

        if (_isPaused == true)
        {
            Time.timeScale = 0f;
            SetCursorUnlockedForUi(true);
            if (_audioController != null) { _audioController.SetCombatAudioPaused(true); }
            if (_layout != null)
            {
                string pauseTitle = "PAUSED";
                string pauseSubtitle = _resolvedBossDisplayName;
                if (_isTutorialMode == true)
                {
                    pauseTitle = "TUTORIAL PAUSED";
                    pauseSubtitle = "Combat Practice Gauntlet";
                }

                _layout.ConfigureOverlay(pauseTitle, pauseSubtitle, statsLine, CombatHudTheme.PauseAccent, true);
                _layout.SetOverlayAlpha(1f);
                _layout.SetOverlayVisible(true);
            }
        }
        else
        {
            Time.timeScale = 1f;
            SetCursorUnlockedForUi(false);
            if (_audioController != null) { _audioController.SetCombatAudioPaused(false); }
            if (_layout != null) { _layout.SetOverlayVisible(false); }
        }
    }

    public void ShowOutcomeImmediate(bool isVictory, bool isPreviewOverrideActive, string statsLine)
    {
        StopOutcomeCoroutineIfActive();

        _isPaused = false;
        Time.timeScale = 1f;
        _isEncounterEnded = true;
        _isVictoryOutcome = isVictory;
        SetCursorUnlockedForUi(true);
        PresentOutcomeOverlay(1f, isPreviewOverrideActive, statsLine);
    }

    public void HideOverlayImmediate()
    {
        StopOutcomeCoroutineIfActive();

        _isEncounterEnded = false;
        _isPaused = false;
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(false);
        GameMusicService.ResetEncounterOutcomeFade();
        if (_layout != null) { _layout.SetOverlayVisible(false); }
    }

    public void TriggerVictoryOrWaitForCutscene(bool isPreviewOverrideActive, string statsLine, BossDeathCutscene deathCutscene)
    {
        if (isPreviewOverrideActive == false && deathCutscene != null && deathCutscene.HasCompleted == false)
        {
            _pendingVictoryStatsLine = statsLine;
            if (_boundDeathCutscene != deathCutscene)
            {
                UnbindDeathCutscene();
                _boundDeathCutscene = deathCutscene;
                _boundDeathCutscene.OnCutsceneCompleted += HandleDeathCutsceneCompleted;
            }
            deathCutscene.PlayDeathCutscene();
            return;
        }

        TriggerEncounterOutcome(true, isPreviewOverrideActive, statsLine);
    }

    public void TriggerEncounterOutcome(bool isVictory, bool isPreviewOverrideActive, string statsLine)
    {
        TriggerEncounterOutcomeWithDelay(isVictory, isPreviewOverrideActive, statsLine, _outcomeDelaySeconds);
    }

    public void TriggerEncounterOutcomeWithDelay(bool isVictory, bool isPreviewOverrideActive, string statsLine, float delaySeconds)
    {
        if (_isEncounterEnded == true) { return; }

        _isEncounterEnded = true;
        _isVictoryOutcome = isVictory;
        _isPaused = false;
        Time.timeScale = 1f;

        StopOutcomeCoroutineIfActive();
        if (_coroutineHost != null)
        {
            _outcomeCoroutine = _coroutineHost.StartCoroutine(ShowOutcomeAfterDelayRoutine(isPreviewOverrideActive, statsLine, delaySeconds));
        }
    }

    public void ReloadCurrentEncounter()
    {
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(false);
        GameMusicService.ResetEncounterOutcomeFade();
        BossSession.GetOrCreate().RequestSkipNextEntranceCutscene();
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.name);
    }

    public void NavigateToBuilder(string builderSceneName)
    {
        Time.timeScale = 1f;
        SetCursorUnlockedForUi(true);

        BossSession session = BossSession.GetOrCreate();
        if (_bossBrain != null && _bossBrain.ActiveBlueprint != null)
        {
            string activeFile = session.ActiveFileName;
            if (string.IsNullOrWhiteSpace(activeFile) == true)
            {
                activeFile = _bossBrain.ActiveBlueprint.blueprintName + ".json";
            }
            session.SetActiveBlueprint(_bossBrain.ActiveBlueprint, activeFile);
        }

        session.RequestEditActiveInBuilder();
        if (string.IsNullOrEmpty(builderSceneName) == false)
        {
            SceneManager.LoadScene(builderSceneName);
        }
    }

    public void NavigateToMainMenu(string mainMenuSceneName)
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

    public void SetCursorUnlockedForUi(bool unlock)
    {
        if (_cameraHandler != null)
        {
            _cameraHandler.SetForceCursorUnlocked(unlock);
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

    private void UnbindDeathCutscene()
    {
        if (_boundDeathCutscene != null)
        {
            _boundDeathCutscene.OnCutsceneCompleted -= HandleDeathCutsceneCompleted;
            _boundDeathCutscene = null;
        }
    }

    private void HandleDeathCutsceneCompleted()
    {
        UnbindDeathCutscene();
        TriggerEncounterOutcomeWithDelay(true, false, _pendingVictoryStatsLine, 0.15f);
    }

    private void StopOutcomeCoroutineIfActive()
    {
        if (_outcomeCoroutine != null && _coroutineHost != null)
        {
            _coroutineHost.StopCoroutine(_outcomeCoroutine);
            _outcomeCoroutine = null;
        }
    }

    private IEnumerator ShowOutcomeAfterDelayRoutine(bool isPreviewOverrideActive, string statsLine, float delaySeconds)
    {
        float wait = delaySeconds;
        if (wait < 0f) { wait = 0f; }

        float waitElapsed = 0f;
        while (waitElapsed < wait)
        {
            waitElapsed = waitElapsed + Time.unscaledDeltaTime;
            yield return null;
        }

        SetCursorUnlockedForUi(true);
        PresentOutcomeOverlay(0f, isPreviewOverrideActive, statsLine);

        float fadeElapsed = 0f;
        while (fadeElapsed < OverlayFadeDuration)
        {
            fadeElapsed = fadeElapsed + Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(fadeElapsed / OverlayFadeDuration);
            if (_layout != null) { _layout.SetOverlayAlpha(alpha); }
            yield return null;
        }

        if (_layout != null) { _layout.SetOverlayAlpha(1f); }
        _outcomeCoroutine = null;
    }

    private void PresentOutcomeOverlay(float initialAlpha, bool isPreviewOverrideActive, string statsLine)
    {
        if (_layout == null) { return; }

        if (isPreviewOverrideActive == false)
        {
            GameMusicService.FadeOutForOutcome();
        }

        string title;
        string subtitle;
        Color accent;

        if (_isVictoryOutcome == true)
        {
            title = "VICTORY";
            subtitle = _resolvedBossDisplayName + " Felled";
            accent = CombatHudTheme.VictoryAccent;
            if (_audioController != null && isPreviewOverrideActive == false) { _audioController.PlayCue(CombatAudioCueId.UiVictory); }
        }
        else
        {
            title = "YOU DIED";
            subtitle = "Slain by " + _resolvedBossDisplayName;
            accent = CombatHudTheme.DefeatAccent;
            if (_audioController != null && isPreviewOverrideActive == false) { _audioController.PlayCue(CombatAudioCueId.UiDefeat); }
        }

        _layout.ConfigureOverlay(title, subtitle, statsLine, accent, false);
        _layout.SetOverlayAlpha(initialAlpha);
        _layout.SetOverlayVisible(true);
    }

    private string FormatBlueprintTitle(string rawName)
    {
        if (rawName == "CorruptedTree_Boss01" || rawName == "Tree_Boss01_BaseKit")
        {
            return "Corrupted Tree";
        }
        return rawName.Replace('_', ' ').Trim();
    }
}
