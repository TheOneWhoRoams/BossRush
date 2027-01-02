using System;
using UnityEngine;

public class BossBrain : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform bossOrigin;
    [SerializeField] private Resources bossResources;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerStateMachine playerStateMachine;
    [SerializeField] private GameObject telegraphVisualRoot;
    [SerializeField] private Material shockwaveMaterial;
    [SerializeField] private BossTreeVisualController treeVisuals;
    [SerializeField] private WardenCombatController wardenCombat;
    [SerializeField] private CombatAudioController audioController;
    [SerializeField] private BossArenaAtmosphereController atmosphereController;

    [Header("Combat Settings")]
    [SerializeField] private LayerMask damageableLayers = ~0;
    [SerializeField] private int overlapBufferSize = 16;
    [SerializeField] private float shockwaveGroundOffsetY = 0.12f;
    [SerializeField] private float phase2HealthRatio = 0.5f;
    [SerializeField] private bool startEncounterOnStart = true;

    [Header("Weighted Selection")]
    [SerializeField] private BossSelectionWeights selectionWeights = new BossSelectionWeights();

    [Header("Default Blueprint")]
    [SerializeField] private BossBlueprintData defaultBlueprint = BossBlueprintData.CreateDefaultVerticalSlice();

    private BossBrainBootstrap _bootstrap;
    private BossBrainCommandRunner _commandRunner;
    private bool _isEncounterActive;
    private bool _isAiAutoEvaluationEnabled = true;
    private bool _isStaggered;
    private bool _isPhase2;
    private bool _isInitialized;

    public bool IsEncounterActive { get { return _isEncounterActive; } }
    public bool IsAiAutoEvaluationEnabled { get { return _isAiAutoEvaluationEnabled; } }
    public bool IsStaggered { get { return _isStaggered; } }
    public bool IsPhase2 { get { return _isPhase2; } }
    public BossSelectionWeights SelectionWeights { get { return selectionWeights; } }
    public string ActiveCommandName { get { if (_commandRunner == null) { return "Idle"; } return _commandRunner.ActiveCommandName; } }
    public bool IsExecutingCommand { get { if (_commandRunner == null) { return false; } return _commandRunner.IsExecutingCommand; } }
    public BossBlueprintData ActiveBlueprint { get { if (_commandRunner == null) { return null; } return _commandRunner.ActiveBlueprint; } }
    public BossHealPunishMode ActiveHealPunishMode { get { if (_commandRunner == null) { return BossHealPunishMode.Off; } return _commandRunner.ActiveHealPunishMode; } }
    public BossPaceMode ActivePaceMode { get { if (_commandRunner == null) { return BossPaceMode.Normal; } return _commandRunner.ActivePaceMode; } }
    public float RemainingNeutralLockout { get { if (_commandRunner == null) { return 0f; } return _commandRunner.GetRemainingNeutralLockout(Time.time); } }
    public BossContext ActiveContext { get { if (_bootstrap == null) { return null; } return _bootstrap.Context; } }

    public event Action OnPhase2Triggered;

    private void Awake()
    {
        InitializeBrain();
        LoadBlueprint(_bootstrap.ResolveInitialBlueprint(defaultBlueprint));
    }

    private void OnEnable()
    {
        if (bossResources != null)
        {
            bossResources.OnDied += HandleBossDied;
            bossResources.OnPoiseBroken += HandleBossPoiseBroken;
            bossResources.OnHealthChanged += HandleBossHealthChanged;
        }

        if (treeVisuals != null)
        {
            treeVisuals.OnStaggerRecovered += HandleStaggerRecovered;
        }

        if (wardenCombat != null) { wardenCombat.OnStaggerRecovered += HandleStaggerRecovered; }

        if (_bootstrap != null && _bootstrap.PlayerHealing != null)
        {
            _bootstrap.PlayerHealing.OnHealStarted += HandlePlayerHealStarted;
        }
    }

    private void OnDisable()
    {
        if (bossResources != null)
        {
            bossResources.OnDied -= HandleBossDied;
            bossResources.OnPoiseBroken -= HandleBossPoiseBroken;
            bossResources.OnHealthChanged -= HandleBossHealthChanged;
        }

        if (treeVisuals != null)
        {
            treeVisuals.OnStaggerRecovered -= HandleStaggerRecovered;
        }

        if (wardenCombat != null) { wardenCombat.OnStaggerRecovered -= HandleStaggerRecovered; }

        if (_bootstrap != null && _bootstrap.PlayerHealing != null)
        {
            _bootstrap.PlayerHealing.OnHealStarted -= HandlePlayerHealStarted;
        }

        StopAndReset();
    }

    private void Start()
    {
        if (BossSession.Instance != null && (BossSession.Instance.IsTutorialMode == true || BossSession.Instance.IsMenuShowcaseMode == true))
        {
            return;
        }

        if (startEncounterOnStart == true)
        {
            StartEncounter();
        }
    }

    private void Update()
    {
        if (_bootstrap == null || _commandRunner == null)
        {
            return;
        }

        _bootstrap.TickPersistentHazards(_isEncounterActive, bossResources, playerStateMachine, Time.deltaTime);

        bool canAct = CanConsiderAction();
        if (_commandRunner.TryExecuteSpecialMoves(_bootstrap.Context, _bootstrap.CombatAttackRigs, canAct) == true)
        {
            if (wardenCombat != null) { wardenCombat.ResetNeutralSteering(); }
            return;
        }

        if (canAct == false || _commandRunner.IsExecutingCommand == true)
        {
            if (wardenCombat != null) { wardenCombat.ResetNeutralSteering(); }
            return;
        }

        bool startedCommand = false;
        if (_commandRunner.IsInNeutralLockout(Time.time) == false && _commandRunner.HasCompiledRules == true)
        {
            _commandRunner.EvaluateRules(_bootstrap.Context, _isPhase2, selectionWeights);
            startedCommand = _commandRunner.IsExecutingCommand;
        }

        if (wardenCombat != null)
        {
            if (startedCommand == true) { wardenCombat.ResetNeutralSteering(); }
            else { wardenCombat.TickNeutralMovement(playerTransform, _isPhase2, Time.deltaTime); }
        }
    }

    private void OnDestroy()
    {
        if (_bootstrap != null)
        {
            _bootstrap.Dispose();
            _bootstrap = null;
        }
    }

    public void StartEncounter()
    {
        InitializeBrain();

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return;
        }

        if (_isEncounterActive == false)
        {
            _isEncounterActive = true;
            _commandRunner.StartEncounterGrace(Time.time);
        }
    }

    public void SetAiAutoEvaluationEnabled(bool isEnabled)
    {
        _isAiAutoEvaluationEnabled = isEnabled;

        if (_isAiAutoEvaluationEnabled == false && _commandRunner != null)
        {
            if (_commandRunner.SpecialTriggers != null)
            {
                _commandRunner.SpecialTriggers.ResetHealPunish();
            }

            if (_bootstrap != null)
            {
                _commandRunner.CancelActiveCommand(_bootstrap.Context, _bootstrap.CombatAttackRigs);
            }
        }
    }

    public void ClearActiveAttackAndHazards()
    {
        if (_commandRunner != null && _bootstrap != null)
        {
            _commandRunner.CancelActiveCommand(_bootstrap.Context, _bootstrap.CombatAttackRigs);
        }

        if (_bootstrap != null)
        {
            _bootstrap.ClearHazards();
        }
    }

    public bool TriggerManualAttack(BossCommandType commandType) { return TriggerManualAttack(commandType, BossAttackModifier.None, false); }
    public bool TriggerManualAttack(BossCommandType commandType, BossAttackModifier overrideModifier) { return TriggerManualAttack(commandType, overrideModifier, true); }

    public void StopAndReset()
    {
        _isEncounterActive = false;
        _isStaggered = false;
        _isPhase2 = false;

        if (_commandRunner != null && _bootstrap != null)
        {
            _commandRunner.ResetForStop(_bootstrap.Context, _bootstrap.CombatAttackRigs);
        }

        if (_bootstrap != null)
        {
            _bootstrap.ResetStateForStop(treeVisuals);
        }
    }

    public void LoadBlueprint(BossBlueprintData blueprint)
    {
        InitializeBrain();
        StopAndReset();
        _commandRunner.LoadBlueprint(blueprint, phase2HealthRatio);
    }

    private void InitializeBrain()
    {
        if (_isInitialized == true)
        {
            return;
        }

        if (selectionWeights == null)
        {
            selectionWeights = new BossSelectionWeights();
        }

        _bootstrap = new BossBrainBootstrap();
        _bootstrap.Initialize(
            transform, gameObject.name,
            ref bossOrigin, ref bossResources, ref playerTransform, ref playerStateMachine,
            telegraphVisualRoot, shockwaveMaterial,
            ref treeVisuals, ref wardenCombat, ref audioController, ref atmosphereController,
            damageableLayers, overlapBufferSize, shockwaveGroundOffsetY
        );

        _commandRunner = new BossBrainCommandRunner();
        _commandRunner.Initialize(this);

        LockOnTarget lockTarget = GetComponent<LockOnTarget>();
        if (lockTarget == null)
        {
            lockTarget = gameObject.AddComponent<LockOnTarget>();
        }
        if (wardenCombat != null) { lockTarget.ConfigureForWarden(bossResources, wardenCombat); }
        else { lockTarget.ConfigureForBossTree(bossResources, treeVisuals); }

        _isInitialized = true;
    }

    private bool TriggerManualAttack(BossCommandType commandType, BossAttackModifier overrideModifier, bool applyOverride)
    {
        InitializeBrain();

        if (_isStaggered == true || (bossResources != null && bossResources.IsDead() == true))
        {
            return false;
        }

        bool started = _commandRunner.TriggerManualAttack(
            _bootstrap.Context, _bootstrap.CombatAttackRigs, commandType, overrideModifier, applyOverride
        );

        if (started == true)
        {
            _isEncounterActive = true;
        }

        return started;
    }

    private bool CanConsiderAction()
    {
        if (_isEncounterActive == false || _isAiAutoEvaluationEnabled == false || _isStaggered == true)
        {
            return false;
        }

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return false;
        }

        if (playerStateMachine != null && playerStateMachine.IsDead == true)
        {
            return false;
        }

        return true;
    }

    private void HandlePlayerHealStarted()
    {
        if (_commandRunner != null && _commandRunner.SpecialTriggers != null && _bootstrap != null)
        {
            _commandRunner.SpecialTriggers.NotifyPlayerHealStarted(
                CanConsiderAction(), _commandRunner.IsExecutingCommand, _bootstrap.Context, Time.time
            );
        }
    }

    private void HandleBossPoiseBroken()
    {
        if (_isStaggered == true || (bossResources != null && bossResources.IsDead() == true))
        {
            return;
        }

        if (_commandRunner != null && _bootstrap != null)
        {
            _commandRunner.CancelActiveCommand(_bootstrap.Context, _bootstrap.CombatAttackRigs);
        }

        _isStaggered = true;

        if (treeVisuals != null)
        {
            treeVisuals.TriggerStagger(playerTransform);
        }
        else if (wardenCombat != null)
        {
            wardenCombat.TriggerStagger();
        }
        else
        {
            _isStaggered = false;
            if (bossResources != null)
            {
                bossResources.RestorePoise();
            }
        }
    }

    private void HandleStaggerRecovered()
    {
        _isStaggered = false;

        if (bossResources != null && bossResources.IsDead() == false)
        {
            bossResources.RestorePoise();
        }

        if (_commandRunner != null)
        {
            _commandRunner.ApplyPostStaggerBreather(Time.time);
        }
    }

    private void HandleBossHealthChanged(float currentHealth, float maxHealth)
    {
        if (_commandRunner == null || _commandRunner.SpecialTriggers == null)
        {
            return;
        }

        if (_commandRunner.SpecialTriggers.ShouldTriggerPhase2(_isPhase2, currentHealth, maxHealth) == false)
        {
            return;
        }

        _isPhase2 = true;
        BossContext context = null;
        if (_bootstrap != null) { context = _bootstrap.Context; }
        _commandRunner.SpecialTriggers.ActivatePhase2(context, treeVisuals, wardenCombat);

        if (OnPhase2Triggered != null) { OnPhase2Triggered.Invoke(); }
    }

    private void HandleBossDied() { StopAndReset(); }
}
