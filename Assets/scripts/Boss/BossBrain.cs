using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossBrain : MonoBehaviour
{
    private const int MinOverlapBufferSize = 64;
    private const float FastCooldownMultiplier = 0.75f;
    private const float FastWindupMultiplier = 0.80f;

    [Header("References")]
    [SerializeField] private Transform bossOrigin;
    [SerializeField] private Resources bossResources;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerStateMachine playerStateMachine;
    [SerializeField] private GameObject telegraphVisualRoot;
    [SerializeField] private Material shockwaveMaterial;
    [SerializeField] private BossTreeVisualController treeVisuals;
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

    private BossRuleCompiler _compiler;
    private BossContext _context;
    private List<ConditionalCommand> _compiledRules;
    private BossBlueprintData _activeBlueprint;
    private BossRuleSelector _ruleSelector;
    private bool _hasLastExecutedCommand;
    private BossCommandType _lastExecutedCommandType = BossCommandType.RadialShockwave;

    private Coroutine _activeCommandCoroutine;
    private IBossCommand _activeCommand;
    private ConditionalCommand _activeConditionalRule;
    private BossCommandType _activeCommandType = BossCommandType.RadialShockwave;
    private BossAttackModifier _activeAttackModifier = BossAttackModifier.None;
    private bool _applyPostAttackLockoutOnFinish;
    private string _activeCommandName = "Idle";
    private bool _isEncounterActive;
    private bool _isAiAutoEvaluationEnabled = true;
    private bool _isExecutingCommand;
    private bool _isStaggered;
    private bool _isPhase2;
    private bool _hasEnragedRuleset;
    private bool _isInitialized;
    private float _activeEnrageHealthRatio = 0.5f;
    private BossEnrageModifier _activeEnrageModifier = BossEnrageModifier.None;
    private BossRuleData _onEnrageRule;
    private bool _hasPendingOnEnrageMove;
    private bool _hasConsumedOnEnrageMove;

    private BossAttackVisuals _attackVisuals;
    private BossCombatAttackRigs _combatAttackRigs;
    private BossBloomFlowerPool _bloomFlowerPool;
    private BossVolatilePool _volatilePool;
    private BossBloomVariantHazards _bloomVariantHazards;
    private BossHealPunishMonitor _healPunishMonitor;
    private BossPacingController _pacingController;
    private PlayerHealing _playerHealing;

    public bool IsEncounterActive
    {
        get { return _isEncounterActive; }
    }

    public bool IsAiAutoEvaluationEnabled
    {
        get { return _isAiAutoEvaluationEnabled; }
    }

    public string ActiveCommandName
    {
        get { return _activeCommandName; }
    }

    public bool IsExecutingCommand
    {
        get { return _isExecutingCommand; }
    }

    public bool IsStaggered
    {
        get { return _isStaggered; }
    }

    public bool IsPhase2
    {
        get { return _isPhase2; }
    }

    public BossBlueprintData ActiveBlueprint
    {
        get { return _activeBlueprint; }
    }

    public event Action OnPhase2Triggered;

    public BossSelectionWeights SelectionWeights
    {
        get { return selectionWeights; }
    }

    public BossHealPunishMode ActiveHealPunishMode
    {
        get
        {
            if (_healPunishMonitor == null)
            {
                return BossHealPunishMode.Off;
            }

            return _healPunishMonitor.Mode;
        }
    }

    public BossPaceMode ActivePaceMode
    {
        get
        {
            if (_pacingController == null)
            {
                return BossPaceMode.Normal;
            }

            return _pacingController.PaceMode;
        }
    }

    public float RemainingNeutralLockout
    {
        get
        {
            if (_pacingController == null)
            {
                return 0f;
            }

            return _pacingController.GetRemainingLockout(Time.time);
        }
    }

    private void Awake()
    {
        InitializeBrain();
        LoadInitialBlueprint();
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

        if (_playerHealing != null)
        {
            _playerHealing.OnHealStarted += HandlePlayerHealStarted;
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

        if (_playerHealing != null)
        {
            _playerHealing.OnHealStarted -= HandlePlayerHealStarted;
        }

        StopAndReset();
    }

    private void Start()
    {
        if (BossSession.Instance != null && BossSession.Instance.IsTutorialMode == true)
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
        TickPersistentHazards();

        if (TryExecutePendingOnEnrageMove() == true)
        {
            return;
        }

        if (TryExecutePendingHealPunish() == true)
        {
            return;
        }

        if (_healPunishMonitor != null && _healPunishMonitor.HasPendingPunish == true)
        {
            return;
        }

        if (CanEvaluateRules() == false)
        {
            return;
        }

        EvaluateRules();
    }

    private void OnDestroy()
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.Dispose();
            _attackVisuals = null;
        }

        if (_combatAttackRigs != null)
        {
            _combatAttackRigs.Dispose();
            _combatAttackRigs = null;
        }

        if (_bloomFlowerPool != null)
        {
            _bloomFlowerPool.Dispose();
            _bloomFlowerPool = null;
        }

        if (_volatilePool != null)
        {
            _volatilePool.Dispose();
            _volatilePool = null;
        }

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.Dispose();
            _bloomVariantHazards = null;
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
            if (_pacingController != null)
            {
                _pacingController.StartEncounterGrace(Time.time);
            }
        }
    }

    public void SetAiAutoEvaluationEnabled(bool isEnabled)
    {
        _isAiAutoEvaluationEnabled = isEnabled;

        if (_isAiAutoEvaluationEnabled == false)
        {
            if (_healPunishMonitor != null)
            {
                _healPunishMonitor.Reset();
            }
            CancelActiveCommand();
        }
    }

    public void ClearActiveAttackAndHazards()
    {
        CancelActiveCommand();

        if (_bloomFlowerPool != null)
        {
            _bloomFlowerPool.StowAllFlowers();
        }

        if (_volatilePool != null)
        {
            _volatilePool.ClearAll();
        }

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.ClearAll();
        }
    }

    public bool TriggerManualAttack(BossCommandType commandType)
    {
        return TriggerManualAttack(commandType, BossAttackModifier.None, false);
    }

    public bool TriggerManualAttack(BossCommandType commandType, BossAttackModifier overrideModifier)
    {
        return TriggerManualAttack(commandType, overrideModifier, true);
    }

    private bool TriggerManualAttack(BossCommandType commandType, BossAttackModifier overrideModifier, bool applyOverride)
    {
        InitializeBrain();

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return false;
        }

        if (_isStaggered == true)
        {
            return false;
        }

        if (_compiler == null || _context == null)
        {
            return false;
        }

        BossRuleData sourceRule = FindBlueprintRuleOrCreateDefault(commandType);
        BossRuleData ruleData = sourceRule;

        if (applyOverride == true)
        {
            ruleData = CloneRuleWithModifier(sourceRule, overrideModifier);
        }

        IBossCommand command = _compiler.CompileCommand(ruleData);
        if (command == null)
        {
            return false;
        }

        CancelActiveCommand();
        _isEncounterActive = true;
        _activeConditionalRule = null;
        _activeCommandType = ruleData.commandType;
        _activeAttackModifier = ruleData.attackModifier;
        _applyPostAttackLockoutOnFinish = true;
        _hasLastExecutedCommand = true;
        _lastExecutedCommandType = ruleData.commandType;
        _activeCommand = command;
        _activeCommandName = FormatManualCommandName(commandType, ruleData.attackModifier);
        _isExecutingCommand = true;
        _activeCommandCoroutine = StartCoroutine(ExecuteCommandRoutine(_activeCommand));
        return true;
    }

    private BossRuleData CloneRuleWithModifier(BossRuleData source, BossAttackModifier modifier)
    {
        BossRuleData copy = new BossRuleData();
        copy.commandType = source.commandType;
        copy.attackModifier = modifier;
        if (source.customBurstDelays != null && source.customBurstDelays.Length > 0)
        {
            copy.customBurstDelays = new float[source.customBurstDelays.Length];
            for (int i = 0; i < source.customBurstDelays.Length; i++)
            {
                copy.customBurstDelays[i] = source.customBurstDelays[i];
            }
        }
        copy.windupDuration = source.windupDuration;
        copy.recoveryDuration = source.recoveryDuration;
        copy.cooldownDuration = source.cooldownDuration;
        copy.damage = source.damage;
        copy.radius = source.radius;
        copy.poiseDamage = source.poiseDamage;
        copy.knockbackForce = source.knockbackForce;
        copy.knockbackUpwardForce = source.knockbackUpwardForce;
        return copy;
    }

    private string FormatManualCommandName(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (modifier == BossAttackModifier.None)
        {
            return commandType.ToString();
        }

        return commandType.ToString() + " [" + modifier.ToString() + "]";
    }

    public void StopAndReset()
    {
        _isEncounterActive = false;
        _isStaggered = false;
        _isPhase2 = false;
        _hasLastExecutedCommand = false;
        _hasPendingOnEnrageMove = false;
        _hasConsumedOnEnrageMove = false;

        CancelActiveCommand();

        if (_healPunishMonitor != null)
        {
            _healPunishMonitor.Reset();
        }

        if (_pacingController != null)
        {
            _pacingController.Reset();
        }

        if (_context != null)
        {
            _context.SetPhase2(false);
            _context.SetEnrageMultipliers(1f, 1f);
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetPhase2(false);
            treeVisuals.SetCoreExposed(false);
            treeVisuals.ResetUpperTrunkToRest();
        }

        if (_bloomFlowerPool != null)
        {
            _bloomFlowerPool.StowAllFlowers();
        }

        if (_volatilePool != null)
        {
            _volatilePool.ClearAll();
        }

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.ClearAll();
        }

        if (_attackVisuals != null)
        {
            _attackVisuals.ResetVfxImmediate();
        }

        ResetAllCooldowns();
    }

    private void CancelActiveCommand()
    {
        if (_activeCommandCoroutine != null)
        {
            StopCoroutine(_activeCommandCoroutine);
            _activeCommandCoroutine = null;
        }

        if (_activeCommand != null && _context != null)
        {
            _activeCommand.Cleanup(_context);
        }

        MarkActiveRuleCooldown(Time.time);
        _activeConditionalRule = null;
        _applyPostAttackLockoutOnFinish = false;
        _activeCommand = null;
        _activeCommandName = "Idle";
        _isExecutingCommand = false;

        if (_context != null)
        {
            _context.StopBossAudioLoop();
            _context.SetInterruptibleRecovery(false);
            _context.SetTelegraphVisualEnabled(false);
            _context.SetShockwaveVisualEnabled(false);
            _context.SetOuterRingVisualEnabled(false);
        }

        if (_combatAttackRigs != null)
        {
            _combatAttackRigs.HideAll();
        }
    }

    public void LoadBlueprint(BossBlueprintData blueprint)
    {
        InitializeBrain();
        StopAndReset();

        _activeBlueprint = blueprint;

        if (_activeBlueprint != null)
        {
            _activeEnrageHealthRatio = Mathf.Clamp01(_activeBlueprint.enrageHealthRatio);
            _activeEnrageModifier = _activeBlueprint.enrageModifier;
            if (_healPunishMonitor != null)
            {
                _healPunishMonitor.SetMode(_activeBlueprint.healPunishMode);
            }
            if (_pacingController != null)
            {
                _pacingController.SetPaceMode(_activeBlueprint.paceMode);
            }
        }
        else
        {
            _activeEnrageHealthRatio = Mathf.Clamp01(phase2HealthRatio);
            _activeEnrageModifier = BossEnrageModifier.None;
            if (_healPunishMonitor != null)
            {
                _healPunishMonitor.SetMode(BossHealPunishMode.Off);
            }
            if (_pacingController != null)
            {
                _pacingController.SetPaceMode(BossPaceMode.Normal);
            }
        }

        _compiledRules = _compiler.Compile(blueprint);
        _onEnrageRule = _compiler.FindOnEnrageRule(blueprint);
        _hasEnragedRuleset = HasAnyEnragedRules(_compiledRules);
    }

    private void InitializeBrain()
    {
        if (_isInitialized == true)
        {
            return;
        }

        ResolveFallbackReferences();

        _compiler = new BossRuleCompiler();
        _compiledRules = new List<ConditionalCommand>();
        _ruleSelector = new BossRuleSelector();
        _healPunishMonitor = new BossHealPunishMonitor();
        _pacingController = new BossPacingController();

        if (selectionWeights == null)
        {
            selectionWeights = new BossSelectionWeights();
        }

        Renderer[] telegraphRenderers = CollectTelegraphRenderers();

        _attackVisuals = new BossAttackVisuals();
        _attackVisuals.InitializeShockwaveVisual(
            transform,
            gameObject.name,
            shockwaveMaterial,
            telegraphRenderers
        );

        _combatAttackRigs = new BossCombatAttackRigs();
        _combatAttackRigs.Initialize(transform, gameObject.name);

        Transform[] bloomSpawnPoints = CollectBloomSpawnPoints();

        Vector3 trunkCenterXZ = new Vector3(bossOrigin.position.x, 0f, bossOrigin.position.z);
        float arenaFloorY = transform.position.y;
        if (treeVisuals != null)
        {
            if (treeVisuals.TrunkAnchor != null)
            {
                trunkCenterXZ = new Vector3(treeVisuals.TrunkAnchor.position.x, 0f, treeVisuals.TrunkAnchor.position.z);
            }
            arenaFloorY = treeVisuals.FloorY;
        }

        _bloomFlowerPool = new BossBloomFlowerPool();
        _bloomFlowerPool.Initialize(transform, gameObject.name, bloomSpawnPoints, trunkCenterXZ, arenaFloorY);

        _volatilePool = new BossVolatilePool();
        _volatilePool.Initialize(transform, gameObject.name);

        _bloomVariantHazards = new BossBloomVariantHazards();
        _bloomVariantHazards.Initialize(transform, gameObject.name);

        int safeBufferSize = overlapBufferSize;
        if (safeBufferSize < MinOverlapBufferSize)
        {
            safeBufferSize = MinOverlapBufferSize;
        }

        Collider[] overlapBuffer = new Collider[safeBufferSize];
        List<IDamageable> hitTargetsBuffer = new List<IDamageable>(safeBufferSize);

        float groundY = transform.position.y + shockwaveGroundOffsetY;

        _context = new BossContext(
            bossOrigin,
            transform,
            bossResources,
            playerTransform,
            playerStateMachine,
            overlapBuffer,
            hitTargetsBuffer,
            damageableLayers,
            telegraphRenderers,
            _attackVisuals.ShockwaveRingTransform,
            _attackVisuals.ShockwaveRingRenderer,
            _attackVisuals,
            groundY,
            treeVisuals,
            _combatAttackRigs,
            _bloomFlowerPool,
            _volatilePool,
            _bloomVariantHazards,
            bloomSpawnPoints,
            audioController,
            atmosphereController
        );

        _context.SetTelegraphVisualEnabled(false);
        _context.SetShockwaveVisualEnabled(false);
        _context.SetOuterRingVisualEnabled(false);

        _isInitialized = true;
    }

    private void LoadInitialBlueprint()
    {
        BossSession activeSession = BossSession.Instance;
        if (activeSession != null && activeSession.HasCustomBlueprint == true)
        {
            LoadBlueprint(activeSession.ActiveBlueprint);
            return;
        }

        bool hasValidDefault = false;
        if (defaultBlueprint != null && defaultBlueprint.rules != null)
        {
            if (defaultBlueprint.rules.Count > 0)
            {
                hasValidDefault = true;
            }
        }

        if (hasValidDefault == true)
        {
            LoadBlueprint(defaultBlueprint);
        }
        else
        {
            BossBlueprintData fallbackBlueprint = BossBlueprintData.CreateDefaultVerticalSlice();
            LoadBlueprint(fallbackBlueprint);
        }
    }

    private void ResolveFallbackReferences()
    {
        if (bossOrigin == null)
        {
            bossOrigin = transform;
        }

        if (bossResources == null)
        {
            bossResources = GetComponentInChildren<Resources>();
        }

        if (treeVisuals == null)
        {
            treeVisuals = GetComponent<BossTreeVisualController>();
        }

        if (playerTransform == null && playerStateMachine != null)
        {
            playerTransform = playerStateMachine.transform;
        }

        if (playerStateMachine == null && playerTransform != null)
        {
            playerStateMachine = playerTransform.GetComponent<PlayerStateMachine>();
        }

        if (_playerHealing == null && playerTransform != null)
        {
            _playerHealing = playerTransform.GetComponent<PlayerHealing>();
        }

        if (audioController == null)
        {
            audioController = FindAnyObjectByType<CombatAudioController>();
        }

        if (atmosphereController == null)
        {
            atmosphereController = FindAnyObjectByType<BossArenaAtmosphereController>();
        }
    }

    private Renderer[] CollectTelegraphRenderers()
    {
        if (telegraphVisualRoot == null)
        {
            return new Renderer[0];
        }

        return telegraphVisualRoot.GetComponentsInChildren<Renderer>(true);
    }

    private Transform[] CollectBloomSpawnPoints()
    {
        Transform spawnRoot = transform.Find("attacks/Bloom/SpawnPoints");
        if (spawnRoot == null)
        {
            return new Transform[0];
        }

        int childCount = spawnRoot.childCount;
        Transform[] points = new Transform[childCount];
        for (int i = 0; i < childCount; i++)
        {
            points[i] = spawnRoot.GetChild(i);
        }

        return points;
    }

    private void TickPersistentHazards()
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.TickVfx(Time.deltaTime);
        }

        if (_isEncounterActive == false || _volatilePool == null || _context == null)
        {
            return;
        }

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return;
        }

        if (playerStateMachine != null && playerStateMachine.IsDead == true)
        {
            return;
        }

        _volatilePool.Tick(Time.deltaTime, _context);

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.Tick(Time.deltaTime, _context);
        }
    }

    private bool CanEvaluateRules()
    {
        if (_isEncounterActive == false)
        {
            return false;
        }

        if (_isAiAutoEvaluationEnabled == false)
        {
            return false;
        }

        if (_isExecutingCommand == true)
        {
            return false;
        }

        if (_isStaggered == true)
        {
            return false;
        }

        if (_pacingController != null && _pacingController.IsInNeutralLockout(Time.time) == true)
        {
            return false;
        }

        if (_compiledRules == null || _compiledRules.Count == 0)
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

    private void EvaluateRules()
    {
        if (_ruleSelector == null)
        {
            return;
        }

        float currentTime = Time.time;
        bool useEnragedRulesOnly = _isPhase2 == true && _hasEnragedRuleset == true;

        ConditionalCommand chosenRule = _ruleSelector.SelectRule(
            _compiledRules,
            _context,
            currentTime,
            useEnragedRulesOnly,
            selectionWeights,
            _hasLastExecutedCommand,
            _lastExecutedCommandType
        );

        if (chosenRule != null)
        {
            StartRuleExecution(chosenRule, currentTime);
        }
    }

    private bool HasAnyEnragedRules(List<ConditionalCommand> rules)
    {
        if (rules == null)
        {
            return false;
        }

        for (int i = 0; i < rules.Count; i++)
        {
            ConditionalCommand rule = rules[i];
            if (rule != null && rule.RequiredPhase == BossRulePhase.EnragedOnly)
            {
                return true;
            }
        }

        return false;
    }

    private void StartRuleExecution(ConditionalCommand rule, float triggerTime)
    {
        _activeConditionalRule = rule;
        _activeCommandType = rule.CommandType;
        _activeAttackModifier = rule.AttackModifier;
        _applyPostAttackLockoutOnFinish = true;
        _hasLastExecutedCommand = true;
        _lastExecutedCommandType = rule.CommandType;
        _activeCommand = rule.Command;
        _activeCommandName = ResolveCommandDisplayName(_activeCommand);
        _isExecutingCommand = true;
        _activeCommandCoroutine = StartCoroutine(ExecuteCommandRoutine(_activeCommand));
    }

    private IEnumerator ExecuteCommandRoutine(IBossCommand command)
    {
        if (command != null)
        {
            IEnumerator commandRoutine = command.Execute(_context);
            if (commandRoutine != null)
            {
                while (commandRoutine.MoveNext() == true)
                {
                    yield return commandRoutine.Current;
                }
            }
        }

        FinalizeFinishedCommand();
    }

    private void FinalizeFinishedCommand()
    {
        float finishTime = Time.time;
        float cooldownMultiplier = GetActiveCooldownMultiplier();

        MarkActiveRuleCooldown(finishTime);

        if (_applyPostAttackLockoutOnFinish == true && _pacingController != null)
        {
            _pacingController.ApplyPostAttackLockout(
                _activeCommandType,
                _activeAttackModifier,
                finishTime,
                cooldownMultiplier
            );
        }

        _activeConditionalRule = null;
        _applyPostAttackLockoutOnFinish = false;
        _activeCommand = null;
        _activeCommandName = "Idle";
        _activeCommandCoroutine = null;
        _isExecutingCommand = false;

        if (_context != null)
        {
            _context.SetInterruptibleRecovery(false);
        }
    }

    private void MarkActiveRuleCooldown(float referenceTime)
    {
        if (_activeConditionalRule == null)
        {
            return;
        }

        float cooldownMultiplier = GetActiveCooldownMultiplier();
        _activeConditionalRule.MarkTriggered(referenceTime, cooldownMultiplier);
    }

    private float GetActiveCooldownMultiplier()
    {
        if (_context != null)
        {
            return _context.ActiveCooldownMultiplier;
        }

        return 1f;
    }

    private void HandlePlayerHealStarted()
    {
        if (_healPunishMonitor == null || _context == null)
        {
            return;
        }

        _healPunishMonitor.NotifyPlayerHealStarted(
            CanConsiderHealPunish(),
            _isExecutingCommand,
            _context.IsInInterruptibleRecovery,
            Time.time
        );
    }

    private bool CanConsiderHealPunish()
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

    private bool TryExecutePendingOnEnrageMove()
    {
        if (_hasPendingOnEnrageMove == false || _onEnrageRule == null || _compiler == null || _context == null)
        {
            return false;
        }

        if (CanConsiderHealPunish() == false || _isExecutingCommand == true)
        {
            return false;
        }

        _hasPendingOnEnrageMove = false;
        _hasConsumedOnEnrageMove = true;

        IBossCommand enrageCommand = _compiler.CompileCommand(_onEnrageRule);
        if (enrageCommand == null)
        {
            return false;
        }

        _context.SetInterruptibleRecovery(false);
        _activeConditionalRule = null;
        _activeCommandType = _onEnrageRule.commandType;
        _activeAttackModifier = _onEnrageRule.attackModifier;
        _applyPostAttackLockoutOnFinish = true;
        _hasLastExecutedCommand = true;
        _lastExecutedCommandType = _onEnrageRule.commandType;
        _activeCommand = enrageCommand;
        _activeCommandName = ResolveCommandDisplayName(enrageCommand) + " (On Enrage)";
        _isExecutingCommand = true;
        _activeCommandCoroutine = StartCoroutine(ExecuteCommandRoutine(_activeCommand));
        return true;
    }

    private bool TryExecutePendingHealPunish()
    {
        if (_healPunishMonitor == null || _compiler == null || _context == null)
        {
            return false;
        }

        bool shouldCancelRecovery;
        BossRuleData punishRule;
        bool ready = _healPunishMonitor.TryConsumePendingPunish(
            _context,
            _activeBlueprint,
            Time.time,
            CanConsiderHealPunish(),
            _isExecutingCommand,
            _context.IsInInterruptibleRecovery,
            out shouldCancelRecovery,
            out punishRule
        );

        if (ready == false || punishRule == null)
        {
            return false;
        }

        IBossCommand punishCommand = _compiler.CompileCommand(punishRule);
        if (punishCommand == null)
        {
            return false;
        }

        if (shouldCancelRecovery == true)
        {
            CancelActiveCommand();
        }

        _context.SetInterruptibleRecovery(false);
        _activeConditionalRule = null;
        _activeCommandType = punishRule.commandType;
        _activeAttackModifier = punishRule.attackModifier;
        _applyPostAttackLockoutOnFinish = true;
        _hasLastExecutedCommand = true;
        _lastExecutedCommandType = punishRule.commandType;
        _activeCommand = punishCommand;
        _activeCommandName = punishRule.commandType.ToString() + " (Heal Punish)";
        _isExecutingCommand = true;
        _activeCommandCoroutine = StartCoroutine(ExecuteCommandRoutine(_activeCommand));
        return true;
    }

    private BossRuleData FindBlueprintRuleOrCreateDefault(BossCommandType commandType)
    {
        if (_activeBlueprint != null && _activeBlueprint.rules != null)
        {
            for (int i = 0; i < _activeBlueprint.rules.Count; i++)
            {
                BossRuleData candidate = _activeBlueprint.rules[i];
                if (candidate != null && candidate.commandType == commandType)
                {
                    return candidate;
                }
            }
        }

        BossRuleData fallback = new BossRuleData();
        fallback.commandType = commandType;
        fallback.windupDuration = 1.2f;
        fallback.recoveryDuration = 1.25f;
        fallback.cooldownDuration = 4.0f;
        fallback.damage = 25f;
        fallback.radius = 10f;
        fallback.poiseDamage = 90f;
        fallback.knockbackForce = 18f;
        fallback.knockbackUpwardForce = 6f;
        return fallback;
    }

    private string ResolveCommandDisplayName(IBossCommand command)
    {
        if (command == null)
        {
            return "Idle";
        }

        string typeName = command.GetType().Name;
        if (typeName.EndsWith("Command") == true)
        {
            return typeName.Substring(0, typeName.Length - 7);
        }

        return typeName;
    }

    private void ResetAllCooldowns()
    {
        if (_compiledRules == null)
        {
            return;
        }

        for (int i = 0; i < _compiledRules.Count; i++)
        {
            ConditionalCommand rule = _compiledRules[i];
            if (rule != null)
            {
                rule.ResetCooldown();
            }
        }
    }

    private void HandleBossPoiseBroken()
    {
        if (bossResources != null && bossResources.IsDead() == true)
        {
            return;
        }

        if (_isStaggered == true)
        {
            return;
        }

        CancelActiveCommand();
        _isStaggered = true;

        if (treeVisuals != null)
        {
            treeVisuals.TriggerStagger(playerTransform);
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

        if (_pacingController != null)
        {
            _pacingController.ApplyPostStaggerBreather(Time.time);
        }
    }

    private void HandleBossHealthChanged(float currentHealth, float maxHealth)
    {
        if (_isPhase2 == true)
        {
            return;
        }

        if (_activeEnrageHealthRatio <= 0.001f)
        {
            return;
        }

        if (maxHealth <= 0f || currentHealth <= 0f)
        {
            return;
        }

        float healthRatio = currentHealth / maxHealth;
        if (healthRatio <= _activeEnrageHealthRatio)
        {
            _isPhase2 = true;

            if (_onEnrageRule != null && _hasConsumedOnEnrageMove == false)
            {
                _hasPendingOnEnrageMove = true;
            }

            if (_context != null)
            {
                _context.SetPhase2(true);
                ApplyActiveEnrageMultipliers();
            }

            if (treeVisuals != null)
            {
                treeVisuals.SetPhase2(true);
            }

            if (OnPhase2Triggered != null)
            {
                OnPhase2Triggered.Invoke();
            }
        }
    }

    private void ApplyActiveEnrageMultipliers()
    {
        if (_context == null)
        {
            return;
        }

        float cooldownMult = 1f;
        float windupMult = 1f;

        if (_activeEnrageModifier == BossEnrageModifier.FasterCooldowns)
        {
            cooldownMult = FastCooldownMultiplier;
        }
        else if (_activeEnrageModifier == BossEnrageModifier.FasterWindups)
        {
            windupMult = FastWindupMultiplier;
        }
        else if (_activeEnrageModifier == BossEnrageModifier.Relentless)
        {
            cooldownMult = FastCooldownMultiplier;
            windupMult = FastWindupMultiplier;
        }

        _context.SetEnrageMultipliers(cooldownMult, windupMult);
    }

    private void HandleBossDied()
    {
        StopAndReset();
    }
}
