using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialGauntletController : MonoBehaviour
{
    private const int TotalSteps = 9;

    private static readonly Color CyanAccent = new Color(0.32f, 0.84f, 0.98f, 1f);
    private static readonly Color GoldAccent = new Color(0.98f, 0.78f, 0.28f, 1f);
    private static readonly Color CrimsonAccent = new Color(0.95f, 0.30f, 0.34f, 1f);
    private static readonly Color EmeraldAccent = new Color(0.32f, 0.88f, 0.56f, 1f);

    private Transform _playerTransform;
    private CharacterController _playerController;
    private PlayerStateMachine _playerStateMachine;
    private PlayerMotor _playerMotor;
    private PlayerCombat _playerCombat;
    private PlayerHealing _playerHealing;
    private PlayerLockOn _playerLockOn;
    private Resources _playerResources;
    private CameraHandler _cameraHandler;
    private CombatAudioController _audioController;

    private TutorialGauntletUi _ui;
    private TutorialGauntletHazards _hazards;
    private TutorialGauntletCombatSteps _combatSteps;
    private bool _playerStartedHeal;

    public void BeginGauntlet(GameObject bossRootToHide)
    {
        ResolveReferences();

        if (bossRootToHide != null)
        {
            bossRootToHide.SetActive(false);
        }

        _ui = new TutorialGauntletUi();
        _ui.Build(transform);

        _hazards = new TutorialGauntletHazards(
            _playerTransform,
            _playerController,
            _playerMotor,
            _playerResources,
            _cameraHandler,
            _audioController,
            bossRootToHide
        );

        _combatSteps = new TutorialGauntletCombatSteps(
            this,
            _ui,
            _hazards,
            _playerTransform,
            _playerStateMachine,
            _playerCombat,
            _playerLockOn,
            KeepPlayerHealthyForPractice,
            TotalSteps,
            CyanAccent,
            GoldAccent,
            CrimsonAccent,
            EmeraldAccent
        );

        if (_playerHealing != null)
        {
            _playerHealing.OnHealStarted += HandleHealStarted;
        }

        StartCoroutine(RunGauntletRoutine());
    }

    private void OnDestroy()
    {
        if (_playerHealing != null)
        {
            _playerHealing.OnHealStarted -= HandleHealStarted;
        }

        if (_hazards != null)
        {
            _hazards.ClearAll();
            _hazards = null;
        }

        if (_combatSteps != null)
        {
            _combatSteps.ClearCrystal();
            _combatSteps = null;
        }

        if (_ui != null)
        {
            _ui.Dispose();
            _ui = null;
        }
    }

    private IEnumerator RunGauntletRoutine()
    {
        yield return null;

        if (_playerTransform == null || _playerResources == null || _hazards == null || _combatSteps == null)
        {
            yield break;
        }

        _playerResources.ResetResources();
        if (_playerHealing != null)
        {
            _playerHealing.ResetFlasks();
        }

        Vector3 forwardDir = _hazards.GetFlatDirectionToCenter(_playerTransform.position);
        _hazards.OrientPlayerAndCameraToward(_hazards.ArenaCenter);

        yield return StartCoroutine(RunWalkTriggerStep(forwardDir));
        yield return StartCoroutine(RunJumpTriggerStep(forwardDir));
        yield return StartCoroutine(RunForcedHitStep());
        yield return StartCoroutine(RunHealStep());
        yield return StartCoroutine(_combatSteps.RunJumpOverWaveStep());
        yield return StartCoroutine(_combatSteps.RunRollThroughHighWaveStep());
        yield return StartCoroutine(_combatSteps.RunLockOnStep());
        yield return StartCoroutine(_combatSteps.RunCombatCrystalStep());
        yield return StartCoroutine(_combatSteps.RunSprintToFinishStep());

        _ui.SetStep(
            TotalSteps,
            TotalSteps,
            "Tutorial Complete!",
            "You are ready to face the Corrupted Tree. Returning to the Main Menu...",
            EmeraldAccent
        );
        _hazards.PlayCue(CombatAudioCueId.UiVictory);

        yield return StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.8f));

        if (BossSession.Instance != null)
        {
            BossSession.Instance.SetTutorialMode(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    private IEnumerator RunWalkTriggerStep(Vector3 forwardDir)
    {
        Vector3 markerPos = _hazards.ClampToArena(_playerTransform.position + (forwardDir * 6.5f));
        markerPos.y = _hazards.FloorY;
        _hazards.SpawnBeaconMarker(markerPos, 1.55f, 0.25f, CyanAccent, false);

        _ui.SetStep(
            1,
            TotalSteps,
            "Basic Movement",
            "Use W, A, S, D to move and your Mouse to look around. Walk into the glowing blue ring ahead.",
            CyanAccent
        );

        while (true)
        {
            if (_hazards.GetHorizontalDistance(_playerTransform.position, markerPos) <= 1.75f)
            {
                break;
            }
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        _hazards.ClearMarker();
        _ui.SetFeedback("Good! Now let us try jumping.", EmeraldAccent);
        yield return StartCoroutine(TutorialGauntletHazards.WaitSeconds(0.65f));
    }

    private IEnumerator RunJumpTriggerStep(Vector3 forwardDir)
    {
        Vector3 markerPos = _hazards.ClampToArena(_playerTransform.position + (forwardDir * 6.0f));
        markerPos.y = _hazards.FloorY + 2.20f;
        _hazards.SpawnBeaconMarker(markerPos, 1.25f, 1.25f, GoldAccent, true);

        _ui.SetStep(
            2,
            TotalSteps,
            "Jumping",
            "Press Space to jump and reach the floating golden ring in the air.",
            GoldAccent
        );

        while (true)
        {
            float xzDist = _hazards.GetHorizontalDistance(_playerTransform.position, markerPos);
            float feetY = _hazards.GetPlayerFeetY();
            float playerTopY = feetY + 1.85f;
            if (xzDist <= 1.65f && playerTopY >= (markerPos.y - 0.55f) && feetY >= (_hazards.FloorY + 0.35f))
            {
                break;
            }
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        _hazards.ClearMarker();
        _ui.SetFeedback("Nice jump!", EmeraldAccent);
        yield return StartCoroutine(TutorialGauntletHazards.WaitSeconds(0.65f));
    }

    private IEnumerator RunForcedHitStep()
    {
        SetPlayerControlEnabled(false);

        _ui.SetStep(
            3,
            TotalSteps,
            "Incoming Danger!",
            "Movement locked — watch the slow red attack wave approaching. Red attacks deal heavy damage if they touch you.",
            CrimsonAccent
        );

        yield return StartCoroutine(_hazards.RunForcedWaveHitRoutine(CrimsonAccent));

        _ui.SetFeedback("Ouch! Look at your Health bar in the top-left corner.", CrimsonAccent);
        yield return StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.1f));
        SetPlayerControlEnabled(true);
    }

    private IEnumerator RunHealStep()
    {
        _playerStartedHeal = false;
        float startHealth = _playerResources.CurrentHealth;

        _ui.SetStep(
            4,
            TotalSteps,
            "Healing Flask",
            "You are hurt! Press Tab to drink a Healing Flask. Be careful — drinking takes time and slows your movement!",
            EmeraldAccent
        );

        while (true)
        {
            if (_playerStartedHeal == true && _playerStateMachine.IsHealing == false)
            {
                break;
            }
            if (_playerResources.CurrentHealth > startHealth + 1f && _playerStateMachine.IsHealing == false)
            {
                break;
            }
            yield return null;
        }

        _hazards.PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        _ui.SetFeedback("Healed! Always wait for a safe opening before using a flask.", EmeraldAccent);
        yield return StartCoroutine(TutorialGauntletHazards.WaitSeconds(1.0f));
    }

    private void HandleHealStarted()
    {
        _playerStartedHeal = true;
    }

    private void KeepPlayerHealthyForPractice()
    {
        if (_playerResources != null && _playerResources.CurrentHealth < _playerResources.MaxHealth * 0.75f)
        {
            _playerResources.Heal(_playerResources.MaxHealth);
        }
        if (_playerHealing != null && _playerHealing.CurrentFlasks < 2)
        {
            _playerHealing.ResetFlasks();
        }
    }

    private void SetPlayerControlEnabled(bool enabled)
    {
        if (_playerMotor != null)
        {
            _playerMotor.enabled = enabled;
        }
        if (_playerCombat != null)
        {
            _playerCombat.enabled = enabled;
        }
        if (_playerHealing != null)
        {
            _playerHealing.enabled = enabled;
        }
        if (_playerLockOn != null)
        {
            if (enabled == false)
            {
                _playerLockOn.ClearLockOn(false);
            }
            _playerLockOn.enabled = enabled;
        }
        if (enabled == false && _playerStateMachine != null)
        {
            _playerStateMachine.SetState(PlayerState.Idle);
        }
    }

    private void ResolveReferences()
    {
        _playerStateMachine = FindAnyObjectByType<PlayerStateMachine>();
        if (_playerStateMachine != null)
        {
            _playerTransform = _playerStateMachine.transform;
            _playerController = _playerStateMachine.GetComponent<CharacterController>();
            _playerMotor = _playerStateMachine.GetComponent<PlayerMotor>();
            _playerCombat = _playerStateMachine.GetComponent<PlayerCombat>();
            _playerHealing = _playerStateMachine.GetComponent<PlayerHealing>();
            _playerLockOn = _playerStateMachine.GetComponent<PlayerLockOn>();
            _playerResources = _playerStateMachine.GetComponent<Resources>();
        }

        _cameraHandler = FindAnyObjectByType<CameraHandler>();
        _audioController = FindAnyObjectByType<CombatAudioController>();
    }
}
