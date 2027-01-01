using System;
using System.Collections;
using UnityEngine;

public class TutorialGauntletCombatSteps
{
    private readonly MonoBehaviour _coroutineHost;
    private readonly TutorialGauntletUi _ui;
    private readonly TutorialGauntletHazards _hazards;
    private readonly Transform _playerTransform;
    private readonly PlayerStateMachine _playerStateMachine;
    private readonly PlayerCombat _playerCombat;
    private readonly PlayerLockOn _playerLockOn;
    private readonly Action _keepPlayerHealthyAction;
    private readonly int _totalSteps;

    private readonly Color _cyanAccent;
    private readonly Color _goldAccent;
    private readonly Color _crimsonAccent;
    private readonly Color _emeraldAccent;

    private TutorialTargetCrystal _activeCrystal;
    private Vector3 _crystalFrontDir;
    private Vector3 _crystalMeleePos;
    private bool _crystalLightHit;
    private bool _crystalChargedHeavyHit;
    private bool _crystalRangedHit;

    public TutorialGauntletCombatSteps(
        MonoBehaviour coroutineHost,
        TutorialGauntletUi ui,
        TutorialGauntletHazards hazards,
        Transform playerTransform,
        PlayerStateMachine playerStateMachine,
        PlayerCombat playerCombat,
        PlayerLockOn playerLockOn,
        Action keepPlayerHealthyAction,
        int totalSteps,
        Color cyanAccent,
        Color goldAccent,
        Color crimsonAccent,
        Color emeraldAccent)
    {
        _coroutineHost = coroutineHost;
        _ui = ui;
        _hazards = hazards;
        _playerTransform = playerTransform;
        _playerStateMachine = playerStateMachine;
        _playerCombat = playerCombat;
        _playerLockOn = playerLockOn;
        _keepPlayerHealthyAction = keepPlayerHealthyAction;
        _totalSteps = totalSteps;
        _cyanAccent = cyanAccent;
        _goldAccent = goldAccent;
        _crimsonAccent = crimsonAccent;
        _emeraldAccent = emeraldAccent;
    }

    public IEnumerator RunJumpOverWaveStep()
    {
        _ui.SetStep(
            5,
            _totalSteps,
            "Jump Over Low Attacks",
            "The low red wave is coming again! Press Space right before it reaches you to jump over it without taking damage.",
            _goldAccent
        );

        bool succeeded = false;
        while (succeeded == false)
        {
            KeepPlayerHealthy();
            yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(0.85f));
            yield return _coroutineHost.StartCoroutine(_hazards.SweepWaveAndEvaluateRoutine(TutorialGauntletHazards.LowWaveHeight, 6.2f, _crimsonAccent));

            if (_hazards.LastWaveFailed == false)
            {
                succeeded = true;
                _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
                _ui.SetFeedback("Well done! You cleared the low attack cleanly.", _emeraldAccent);
                yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.15f));
            }
            else
            {
                _ui.SetFeedback("You got hit! Press Space slightly earlier to leap over the red wave — trying again!", _crimsonAccent);
                yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.25f));
            }
        }
    }

    public IEnumerator RunRollThroughHighWaveStep()
    {
        _ui.SetStep(
            6,
            _totalSteps,
            "Dodge Roll Through Tall Attacks",
            "The next red wall is too tall to jump over! Tap Shift right before impact to roll straight through it without taking damage.",
            _crimsonAccent
        );

        bool succeeded = false;
        while (succeeded == false)
        {
            KeepPlayerHealthy();
            yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(0.95f));
            yield return _coroutineHost.StartCoroutine(_hazards.SweepWaveAndEvaluateRoutine(TutorialGauntletHazards.HighWaveHeight, 6.8f, _crimsonAccent));

            if (_hazards.LastWaveFailed == false)
            {
                succeeded = true;
                _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
                _ui.SetFeedback("Clean dodge! Rolling makes you briefly invincible during the leap.", _emeraldAccent);
                yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.25f));
            }
            else
            {
                _ui.SetFeedback("Too tall to jump! Tap Shift (do not hold) just before the red wall touches you — trying again!", _crimsonAccent);
                yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.35f));
            }
        }
    }

    public IEnumerator RunLockOnStep()
    {
        KeepPlayerHealthy();
        EnsurePracticeCrystalSpawned();

        _ui.SetStep(
            7,
            _totalSteps,
            "Target Lock-On",
            "A practice crystal has appeared! Press Q or the Middle Mouse Button to lock your camera onto it.",
            _cyanAccent
        );

        if (_playerLockOn == null)
        {
            yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.5f));
            yield break;
        }

        while (_playerLockOn.IsLockedOn == false)
        {
            KeepPlayerHealthy();
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        _ui.SetStep(
            7,
            _totalSteps,
            "Target Lock-On — Strafe and Dodge",
            "Locked on! Move with A, D, or S to strafe around the crystal, or tap Shift to backflip. Press Q or Middle Mouse anytime to unlock.",
            _goldAccent
        );

        float lockedMoveTime = 0f;
        bool didLockedDodge = false;
        while (lockedMoveTime < 0.65f && didLockedDodge == false)
        {
            KeepPlayerHealthy();

            if (_playerLockOn.IsLockedOn == true)
            {
                _ui.ClearFeedback();
                if (_playerStateMachine != null)
                {
                    if (_playerStateMachine.CurrentState == PlayerState.Rolling)
                    {
                        didLockedDodge = true;
                    }
                    else if (_playerStateMachine.CurrentState == PlayerState.Moving)
                    {
                        lockedMoveTime = lockedMoveTime + Time.deltaTime;
                    }
                }
            }
            else
            {
                _ui.SetFeedback("Press Q or the Middle Mouse Button to lock back onto the crystal.", _cyanAccent);
            }

            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        _ui.SetFeedback("Great! Lock-on keeps your character facing and dodging around your target.", _emeraldAccent);
        yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.05f));
    }

    public IEnumerator RunCombatCrystalStep()
    {
        KeepPlayerHealthy();
        EnsurePracticeCrystalSpawned();
        _crystalLightHit = false;
        _crystalChargedHeavyHit = false;
        _crystalRangedHit = false;

        _ui.SetStep(
            8,
            _totalSteps,
            "Combat — Light, Charged Heavy, and Ranged",
            "Step up to the glowing crystal and strike it with a Light Attack (Left Click).",
            _cyanAccent
        );

        while (_crystalLightHit == false)
        {
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.PlayerMeleeHit);
        _ui.SetStep(
            8,
            _totalSteps,
            "Combat — Charged Heavy Slam",
            "Now hold Right Click until your axe glows gold, then release to land a Charged Heavy slam on the crystal!",
            _goldAccent
        );
        _activeCrystal.SetTargetPosition(_crystalMeleePos, _goldAccent);

        while (_crystalChargedHeavyHit == false)
        {
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.BossCoreCrit);
        _ui.SetFeedback("Massive hit! Charged Heavy attacks break boss poise.", _goldAccent);
        yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(0.95f));

        Vector3 rangedPos = _hazards.ClampToArena(_playerTransform.position + (_crystalFrontDir * 12.5f));
        if (_hazards.GetHorizontalDistance(_playerTransform.position, rangedPos) < 8.5f)
        {
            rangedPos = _hazards.ClampToArena(_hazards.ArenaCenter + (Vector3.back * 6f));
        }
        rangedPos.y = _hazards.FloorY + 3.2f;
        _activeCrystal.SetTargetPosition(rangedPos, new Color(0.56f, 0.88f, 1.0f, 1f));

        _ui.SetStep(
            8,
            _totalSteps,
            "Combat — Throwing Axe",
            "The crystal floated out of reach! Hold R to ready a throwing axe, aim slightly high for distance drop, and release to shatter it.",
            _cyanAccent
        );

        while (_crystalRangedHit == false)
        {
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.BossCoreShockwaveBoom);
        _activeCrystal.TriggerShatter();
        _ui.SetFeedback("Crystal shattered! One last step.", _emeraldAccent);
        yield return _coroutineHost.StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.1f));
        ClearCrystal();
    }

    public IEnumerator RunSprintToFinishStep()
    {
        KeepPlayerHealthy();

        Vector3 exitDir = _hazards.GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 exitPos = _hazards.ClampToArena(_playerTransform.position + (exitDir * 15.0f));
        if (_hazards.GetHorizontalDistance(_playerTransform.position, exitPos) < 10f)
        {
            exitPos = _hazards.ClampToArena(_hazards.ArenaCenter - (exitDir * 12.0f));
        }
        exitPos.y = _hazards.FloorY;

        _hazards.SpawnBeaconMarker(exitPos, 2.0f, 4.5f, _goldAccent, false);

        _ui.SetStep(
            9,
            _totalSteps,
            "Sprint to the Finish!",
            "Hold Shift while moving to Sprint! Race into the golden exit pillar to complete the tutorial and return to the Main Menu.",
            _goldAccent
        );

        float sprintedTime = 0f;
        while (true)
        {
            if (_playerStateMachine != null && _playerStateMachine.CurrentState == PlayerState.Sprinting)
            {
                sprintedTime = sprintedTime + Time.deltaTime;
            }

            if (_hazards.GetHorizontalDistance(_playerTransform.position, exitPos) <= 2.15f)
            {
                if (sprintedTime >= 0.30f)
                {
                    break;
                }
                _ui.SetFeedback("Hold Shift while moving so you Sprint into the golden pillar!", _goldAccent);
            }

            yield return null;
        }

        _hazards.ClearMarker();
    }

    public void ClearCrystal()
    {
        if (_activeCrystal != null)
        {
            _activeCrystal.OnCrystalHit -= HandleCrystalHit;
            UnityEngine.Object.Destroy(_activeCrystal.gameObject);
            _activeCrystal = null;
        }
    }

    private void EnsurePracticeCrystalSpawned()
    {
        if (_activeCrystal != null)
        {
            return;
        }

        _crystalFrontDir = _hazards.GetFlatDirectionFromPlayerToOpenSpace();
        _crystalMeleePos = _hazards.ClampToArena(_playerTransform.position + (_crystalFrontDir * 5.2f));
        _crystalMeleePos.y = _hazards.FloorY + 1.35f;

        GameObject crystalObj = new GameObject("TutorialPracticeCrystal");
        _activeCrystal = crystalObj.AddComponent<TutorialTargetCrystal>();
        _activeCrystal.Initialize(_playerCombat, _playerTransform, _crystalMeleePos, _cyanAccent);
        _activeCrystal.OnCrystalHit += HandleCrystalHit;
    }

    private void KeepPlayerHealthy()
    {
        if (_keepPlayerHealthyAction != null)
        {
            _keepPlayerHealthyAction.Invoke();
        }
    }

    private void HandleCrystalHit(bool isLight, bool isChargedHeavy, bool isRanged)
    {
        if (isLight == true)
        {
            _crystalLightHit = true;
        }
        if (isChargedHeavy == true)
        {
            _crystalChargedHeavyHit = true;
        }
        if (isRanged == true)
        {
            _crystalRangedHit = true;
        }
    }
}
