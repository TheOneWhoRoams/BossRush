using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class BossBuilderController : MonoBehaviour
{
    private const float GridTilePixelSize = 128f;
    private const float PaneBannerHalfOffset = 14f;

    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Defaults")]
    [SerializeField] private string defaultBlueprintName = "My Boss";
    [SerializeField] private int defaultMaxThreatBudget = 100;

    private BossRulePresets _presets;
    private BossBlueprintStorage _storage;
    private BossBlueprintData _workingBlueprint;
    private readonly List<BlueprintNodeView> _nodeViews = new List<BlueprintNodeView>();

    private Font _uiFont;
    private BlueprintTextures _textures;
    private BossBuilderLayout _layout;

    private bool _isPlacingNode;
    private int _nextNodeNumber = 1;
    private Vector2 _lastBaseGridSize;
    private Vector2 _lastEnrageGridSize;

    private void Awake()
    {
        _presets = new BossRulePresets();
        _storage = new BossBlueprintStorage();
        _workingBlueprint = CreateEmptyBlueprint();

        _uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        _textures = new BlueprintTextures();
        _textures.InitializeBuilderTextures();

        ProceduralUiFactory ui = new ProceduralUiFactory(_uiFont, _textures.WhiteSprite);
        ProceduralUiDropdownBuilder dropdownBuilder = new ProceduralUiDropdownBuilder(_uiFont, _textures.WhiteSprite);
        ProceduralUiFactory.EnsureEventSystem();

        _layout = new BossBuilderLayout();
        _layout.Build(transform, ui, dropdownBuilder, _textures, _presets, _workingBlueprint, defaultBlueprintName);
        BindLayoutEvents();

        Canvas.ForceUpdateCanvases();
        LoadPendingBlueprintIfAny();
        ApplySplitModeAndBounds();
        UpdateThreatSummary();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UpdateGridTiling();
    }

    private void Update()
    {
        UpdateGridTiling();

        if (_isPlacingNode == true)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
            {
                SetPlacementMode(false);
                SetStatus("Rule placement cancelled.");
            }
        }
    }

    private void OnDestroy()
    {
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        if (_layout != null)
        {
            if (_layout.BaseSurfaceTarget != null)
            {
                _layout.BaseSurfaceTarget.OnSurfaceClicked -= HandleBaseSurfaceClicked;
            }

            if (_layout.EnrageSurfaceTarget != null)
            {
                _layout.EnrageSurfaceTarget.OnSurfaceClicked -= HandleEnrageSurfaceClicked;
            }
        }

        if (_textures != null)
        {
            _textures.Dispose();
            _textures = null;
        }
    }

    public void HandleBackClicked()
    {
        SetPlacementMode(false);

        if (string.IsNullOrEmpty(mainMenuSceneName) == false)
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    public void HandleAddNodeToggleClicked()
    {
        bool nextState = _isPlacingNode == false;
        SetPlacementMode(nextState);

        if (nextState == true)
        {
            if (_workingBlueprint.enrageHealthRatio > 0.001f)
            {
                SetStatus("Click the blue (Phase 1) or red (Phase 2) workspace to place a rule, or press Escape to cancel.");
            }
            else
            {
                SetStatus("Click anywhere on the workspace to place a new rule, or press Escape to cancel.");
            }
        }
        else
        {
            SetStatus("Rule placement cancelled.");
        }
    }

    public void HandleMirrorToEnrageClicked()
    {
        SetPlacementMode(false);

        if (_workingBlueprint == null || _workingBlueprint.enrageHealthRatio <= 0.001f)
        {
            SetStatus("Choose an Enrage health threshold first to copy Phase 1 rules into Phase 2.");
            return;
        }

        SyncPriorityOrder();

        List<BossRuleData> baseRules = new List<BossRuleData>();
        for (int i = 0; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view != null && view.RuleData != null && view.RuleData.rulePhase == BossRulePhase.Always)
            {
                baseRules.Add(view.RuleData);
            }
        }

        if (baseRules.Count == 0)
        {
            SetStatus("Add at least one Phase 1 (blue) rule before copying to Phase 2.");
            return;
        }

        ClearNodesForPhase(BossRulePhase.EnragedOnly);

        for (int i = 0; i < baseRules.Count; i++)
        {
            BossRuleData clonedRule = CloneRuleForEnrage(baseRules[i]);
            SpawnNodeView(clonedRule);
        }

        SyncPriorityOrder();
        UpdateThreatSummary();
        SetStatus("Copied " + FormatRuleCount(baseRules.Count) + " from Phase 1 to Phase 2 (Enraged).");
    }

    public void HandleSaveClicked()
    {
        SetPlacementMode(false);
        SyncBlueprintNameFromInput();
        SyncPriorityOrder();
        UpdateThreatSummary();

        string savedPath;
        string errorMessage;
        bool saved = _storage.TrySaveToFile(_workingBlueprint, out savedPath, out errorMessage);

        if (saved == true)
        {
            string savedFileName = Path.GetFileName(savedPath);
            BossSession session = BossSession.GetOrCreate();
            session.SetActiveBlueprint(_workingBlueprint, savedFileName);

            SetStatus("Saved and loaded " + savedFileName + " (" + FormatRuleCount(_workingBlueprint.rules.Count) + ") in " + _storage.GetBlueprintsDirectory());
        }
        else
        {
            SetStatus("Save failed: " + errorMessage);
        }
    }

    public void HandleCopyJsonClicked()
    {
        SetPlacementMode(false);
        SyncBlueprintNameFromInput();
        SyncPriorityOrder();
        UpdateThreatSummary();

        string jsonText = _storage.ToJson(_workingBlueprint);
        GUIUtility.systemCopyBuffer = jsonText;
        SetStatus("Copied boss code (" + FormatRuleCount(_workingBlueprint.rules.Count) + ") to the clipboard.");
    }

    private void BindLayoutEvents()
    {
        if (_layout == null)
        {
            return;
        }

        if (_layout.BaseSurfaceTarget != null)
        {
            _layout.BaseSurfaceTarget.OnSurfaceClicked += HandleBaseSurfaceClicked;
        }

        if (_layout.EnrageSurfaceTarget != null)
        {
            _layout.EnrageSurfaceTarget.OnSurfaceClicked += HandleEnrageSurfaceClicked;
        }

        if (_layout.BackButton != null)
        {
            _layout.BackButton.onClick.AddListener(HandleBackClicked);
        }

        if (_layout.NameInputField != null)
        {
            _layout.NameInputField.onValueChanged.AddListener(HandleNameChanged);
        }

        if (_layout.AddNodeButton != null)
        {
            _layout.AddNodeButton.onClick.AddListener(HandleAddNodeToggleClicked);
        }

        if (_layout.EnrageThresholdDropdown != null)
        {
            _layout.EnrageThresholdDropdown.onValueChanged.AddListener(HandleEnrageThresholdChanged);
        }

        if (_layout.EnrageModifierDropdown != null)
        {
            _layout.EnrageModifierDropdown.onValueChanged.AddListener(HandleEnrageModifierChanged);
        }

        if (_layout.MirrorToEnrageButton != null)
        {
            _layout.MirrorToEnrageButton.onClick.AddListener(HandleMirrorToEnrageClicked);
        }

        if (_layout.HealPunishDropdown != null)
        {
            _layout.HealPunishDropdown.onValueChanged.AddListener(HandleHealPunishChanged);
        }

        if (_layout.PaceDropdown != null)
        {
            _layout.PaceDropdown.onValueChanged.AddListener(HandlePaceChanged);
        }

        if (_layout.CopyJsonButton != null)
        {
            _layout.CopyJsonButton.onClick.AddListener(HandleCopyJsonClicked);
        }

        if (_layout.SaveButton != null)
        {
            _layout.SaveButton.onClick.AddListener(HandleSaveClicked);
        }
    }

    private void HandleNameChanged(string newName)
    {
        _workingBlueprint.blueprintName = newName;
    }

    private void HandleEnrageThresholdChanged(int selectedIndex)
    {
        _workingBlueprint.enrageHealthRatio = _presets.GetEnrageThresholdValue(selectedIndex);
        ApplySplitModeAndBounds();
        UpdateThreatSummary();
        ReportEnrageStatus();
    }

    private void HandleEnrageModifierChanged(int selectedIndex)
    {
        _workingBlueprint.enrageModifier = (BossEnrageModifier)selectedIndex;
        UpdateThreatSummary();
        ReportEnrageStatus();
    }

    private void HandleHealPunishChanged(int selectedIndex)
    {
        _workingBlueprint.healPunishMode = (BossHealPunishMode)selectedIndex;
        UpdateThreatSummary();

        int cost = _workingBlueprint.healPunishThreatCost;
        if (_workingBlueprint.healPunishMode == BossHealPunishMode.Off)
        {
            SetStatus("Healing response set to Ignore (+0 Phase 1 threat): the boss ignores player healing.");
        }
        else if (_workingBlueprint.healPunishMode == BossHealPunishMode.PunishInNeutral)
        {
            SetStatus("Healing response set to When Idle (+" + cost.ToString() + " Phase 1 threat): interrupts healing when the boss is idle.");
        }
        else
        {
            SetStatus("Healing response set to Strict (+" + cost.ToString() + " Phase 1 threat): aggressively interrupts player healing.");
        }
    }

    private void HandlePaceChanged(int selectedIndex)
    {
        _workingBlueprint.paceMode = _presets.GetPaceMode(selectedIndex);
        UpdateThreatSummary();

        int delta = _presets.GetPaceBudgetDelta(_workingBlueprint.paceMode);
        if (_workingBlueprint.paceMode == BossPaceMode.Deliberate)
        {
            SetStatus("Pace set to Slow (+" + delta.ToString() + " threat budget): longer pauses between attacks give more room for stronger rules.");
        }
        else if (_workingBlueprint.paceMode == BossPaceMode.Aggressive)
        {
            SetStatus("Pace set to Fast (" + delta.ToString() + " threat budget): shorter pauses between attacks cost threat budget.");
        }
        else
        {
            SetStatus("Pace set to Normal (+0): balanced pauses between attacks.");
        }
    }

    private void ApplySplitModeAndBounds()
    {
        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;

        if (_layout != null)
        {
            _layout.SetSplitMode(enrageEnabled, _workingBlueprint.enrageHealthRatio);
            if (_layout.EnrageModifierDropdown != null)
            {
                _layout.EnrageModifierDropdown.interactable = enrageEnabled;
            }
        }

        Canvas.ForceUpdateCanvases();
        _lastBaseGridSize = Vector2.zero;
        _lastEnrageGridSize = Vector2.zero;
        UpdateGridTiling();

        for (int i = 0; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view != null)
            {
                view.ReclampToWorkspace();
            }
        }
    }

    private void ReportEnrageStatus()
    {
        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;
        int baseCap = _presets.GetBaseThreatBudgetCap(_workingBlueprint.enrageHealthRatio, _workingBlueprint.paceMode);
        int enrageCap = _presets.GetEnrageThreatBudgetCap(_workingBlueprint.enrageHealthRatio, _workingBlueprint.paceMode);

        if (enrageEnabled == false)
        {
            SetStatus("Enrage disabled: single moveset with a threat budget of " + baseCap.ToString() + " (Phase 2 rules are hidden).");
            return;
        }

        int thresholdPct = Mathf.RoundToInt(_workingBlueprint.enrageHealthRatio * 100f);
        int modCost = _workingBlueprint.enrageThreatCost;
        SetStatus(
            "Enrage at " + thresholdPct.ToString() + "% health. Budgets: Phase 1 " + baseCap.ToString()
            + ", Phase 2 " + enrageCap.ToString() + " (Bonus: +" + modCost.ToString() + " Phase 2 threat)."
        );
    }

    private void HandleBaseSurfaceClicked(Vector2 localPoint)
    {
        HandleWorkspaceClicked(localPoint, BossRulePhase.Always);
    }

    private void HandleEnrageSurfaceClicked(Vector2 localPoint)
    {
        if (_workingBlueprint.enrageHealthRatio <= 0.001f)
        {
            return;
        }

        HandleWorkspaceClicked(localPoint, BossRulePhase.EnragedOnly);
    }

    private void HandleWorkspaceClicked(Vector2 localPoint, BossRulePhase targetPhase)
    {
        if (_isPlacingNode == false)
        {
            return;
        }

        string nodeId = "node_" + _nextNodeNumber.ToString();
        _nextNodeNumber = _nextNodeNumber + 1;

        Vector2 adjustedPoint = new Vector2(localPoint.x, localPoint.y + PaneBannerHalfOffset);
        BossRuleData newRule = _presets.CreateDefaultRule(nodeId, adjustedPoint.x, adjustedPoint.y);
        newRule.rulePhase = targetPhase;
        SpawnNodeView(newRule);

        SetPlacementMode(false);
        SyncPriorityOrder();
        UpdateThreatSummary();

        string sideName = "Phase 1";
        if (targetPhase == BossRulePhase.EnragedOnly)
        {
            sideName = "Phase 2 (Enraged)";
        }

        SetStatus("Placed a " + sideName + " rule. Drag rules from top to bottom to set priority.");
    }

    private void HandleNodeRuleChanged(BlueprintNodeView nodeView)
    {
        UpdateThreatSummary();
    }

    private void HandleNodePositionChanged(BlueprintNodeView nodeView)
    {
        SyncPriorityOrder();
    }

    private void HandleNodeDeleteRequested(BlueprintNodeView nodeView)
    {
        if (nodeView == null)
        {
            return;
        }

        DestroyNodeView(nodeView);
        SyncPriorityOrder();
        UpdateThreatSummary();
        SetStatus("Deleted rule (" + FormatRuleCount(_nodeViews.Count) + " remaining).");
    }

    private void DestroyNodeView(BlueprintNodeView nodeView)
    {
        if (nodeView == null)
        {
            return;
        }

        nodeView.OnRuleChanged -= HandleNodeRuleChanged;
        nodeView.OnPositionChanged -= HandleNodePositionChanged;
        nodeView.OnDeleteRequested -= HandleNodeDeleteRequested;

        _nodeViews.Remove(nodeView);
        Destroy(nodeView.gameObject);
    }

    private void ClearNodesForPhase(BossRulePhase phaseToClear)
    {
        for (int i = _nodeViews.Count - 1; i >= 0; i--)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view != null && view.RuleData != null && view.RuleData.rulePhase == phaseToClear)
            {
                DestroyNodeView(view);
            }
        }
    }

    private BossRuleData CloneRuleForEnrage(BossRuleData source)
    {
        string nodeId = "node_" + _nextNodeNumber.ToString();
        _nextNodeNumber = _nextNodeNumber + 1;

        BossRuleData copy = new BossRuleData();
        copy.nodeId = nodeId;
        copy.nextNodeId = "";
        copy.uiPosX = source.uiPosX;
        copy.uiPosY = source.uiPosY;
        copy.conditionType = source.conditionType;
        copy.conditionThreshold = source.conditionThreshold;
        copy.rulePhase = BossRulePhase.EnragedOnly;
        copy.commandType = source.commandType;
        copy.attackModifier = source.attackModifier;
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
        copy.threatCost = _presets.CalculateThreatCost(copy);
        return copy;
    }

    private void SpawnNodeView(BossRuleData ruleData)
    {
        if (_layout == null || ruleData == null)
        {
            return;
        }

        RectTransform targetContainer = _layout.BaseNodesContainerRect;
        if (ruleData.rulePhase == BossRulePhase.EnragedOnly && _layout.EnrageNodesContainerRect != null)
        {
            targetContainer = _layout.EnrageNodesContainerRect;
        }

        if (targetContainer == null)
        {
            return;
        }

        GameObject nodeObject = new GameObject("RuleNode_" + ruleData.nodeId);
        nodeObject.transform.SetParent(targetContainer, false);

        BlueprintNodeView nodeView = nodeObject.AddComponent<BlueprintNodeView>();
        nodeView.Initialize(
            ruleData,
            _presets,
            targetContainer,
            _uiFont,
            _textures.WhiteSprite,
            _workingBlueprint.enrageHealthRatio
        );

        nodeView.OnRuleChanged += HandleNodeRuleChanged;
        nodeView.OnPositionChanged += HandleNodePositionChanged;
        nodeView.OnDeleteRequested += HandleNodeDeleteRequested;

        _nodeViews.Add(nodeView);
    }

    private void SyncPriorityOrder()
    {
        List<BlueprintNodeView> baseViews = new List<BlueprintNodeView>();
        List<BlueprintNodeView> enrageViews = new List<BlueprintNodeView>();

        for (int i = 0; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view == null || view.RuleData == null)
            {
                continue;
            }

            if (view.RuleData.rulePhase == BossRulePhase.EnragedOnly)
            {
                enrageViews.Add(view);
            }
            else
            {
                baseViews.Add(view);
            }
        }

        SortViewsByPriority(baseViews);
        SortViewsByPriority(enrageViews);

        _workingBlueprint.rules.Clear();

        for (int i = 0; i < baseViews.Count; i++)
        {
            baseViews[i].SetPriorityRank(i + 1);
            _workingBlueprint.rules.Add(baseViews[i].RuleData);
        }

        for (int i = 0; i < enrageViews.Count; i++)
        {
            enrageViews[i].SetPriorityRank(i + 1);
            _workingBlueprint.rules.Add(enrageViews[i].RuleData);
        }
    }

    private void SortViewsByPriority(List<BlueprintNodeView> views)
    {
        for (int i = 1; i < views.Count; i++)
        {
            BlueprintNodeView current = views[i];
            int j = i - 1;

            while (j >= 0 && IsHigherPriority(current, views[j]) == true)
            {
                views[j + 1] = views[j];
                j = j - 1;
            }

            views[j + 1] = current;
        }
    }

    private bool IsHigherPriority(BlueprintNodeView candidate, BlueprintNodeView other)
    {
        if (candidate == null || candidate.RuleData == null)
        {
            return false;
        }

        if (other == null || other.RuleData == null)
        {
            return true;
        }

        float yDiff = candidate.RuleData.uiPosY - other.RuleData.uiPosY;
        if (Mathf.Abs(yDiff) > 1f)
        {
            return yDiff > 0f;
        }

        return candidate.RuleData.uiPosX < other.RuleData.uiPosX;
    }

    private void UpdateThreatSummary()
    {
        if (_layout == null || _workingBlueprint == null)
        {
            return;
        }

        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;

        _workingBlueprint.maxThreatBudget = _presets.GetBaseThreatBudgetCap(_workingBlueprint.enrageHealthRatio, _workingBlueprint.paceMode);
        _workingBlueprint.maxEnrageThreatBudget = _presets.GetEnrageThreatBudgetCap(_workingBlueprint.enrageHealthRatio, _workingBlueprint.paceMode);
        _workingBlueprint.enrageThreatCost = _presets.CalculateEnrageThreatCost(_workingBlueprint);
        _workingBlueprint.healPunishThreatCost = _presets.CalculateHealPunishThreatCost(_workingBlueprint);

        int baseThreat = _workingBlueprint.CalculateBaseThreatCost();
        int baseCap = _workingBlueprint.maxThreatBudget;

        if (_layout.BaseThreatText != null)
        {
            string basePrefix = "Threat: ";
            if (enrageEnabled == true)
            {
                basePrefix = "Phase 1: ";
            }

            _layout.BaseThreatText.text = basePrefix + baseThreat.ToString() + " / " + baseCap.ToString();
            _layout.BaseThreatText.color = ResolveMeterColor(baseThreat, baseCap, new Color(0.45f, 0.88f, 0.62f, 1f));
        }

        if (_layout.EnrageThreatText != null && enrageEnabled == true)
        {
            int enrageThreat = _workingBlueprint.CalculateEnrageTotalThreatCost();
            int enrageCap = _workingBlueprint.maxEnrageThreatBudget;
            _layout.EnrageThreatText.text = "Phase 2: " + enrageThreat.ToString() + " / " + enrageCap.ToString();
            _layout.EnrageThreatText.color = ResolveMeterColor(enrageThreat, enrageCap, new Color(0.98f, 0.56f, 0.66f, 1f));
        }
    }

    private Color ResolveMeterColor(int current, int maxBudget, Color healthyColor)
    {
        if (maxBudget > 0 && current > maxBudget)
        {
            return new Color(0.98f, 0.35f, 0.32f, 1f);
        }

        if (maxBudget > 0 && current >= maxBudget * 0.75f)
        {
            return new Color(0.98f, 0.75f, 0.25f, 1f);
        }

        return healthyColor;
    }

    private void SetPlacementMode(bool isActive)
    {
        _isPlacingNode = isActive;

        if (_isPlacingNode == true)
        {
            float halfSize = _textures.CursorSize * 0.5f;
            Vector2 hotspot = new Vector2(halfSize, halfSize);
            Cursor.SetCursor(_textures.PlaceCursorTexture, hotspot, CursorMode.Auto);

            Color activeNormal = new Color(0.16f, 0.62f, 0.82f, 1f);
            ProceduralUiFactory.ApplyButtonColors(
                _layout.AddNodeButton,
                activeNormal,
                new Color(0.22f, 0.72f, 0.92f, 1f),
                activeNormal * 0.8f,
                false
            );

            if (_layout.AddNodeButtonLabel != null)
            {
                _layout.AddNodeButtonLabel.text = "Placing Rule...";
            }
        }
        else
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

            Color idleNormal = new Color(0.18f, 0.36f, 0.58f, 1f);
            ProceduralUiFactory.ApplyButtonColors(
                _layout.AddNodeButton,
                idleNormal,
                new Color(0.24f, 0.46f, 0.72f, 1f),
                idleNormal * 0.8f,
                false
            );

            if (_layout.AddNodeButtonLabel != null)
            {
                _layout.AddNodeButtonLabel.text = "+ Add Rule";
            }
        }
    }

    private void SyncBlueprintNameFromInput()
    {
        if (_layout != null && _layout.NameInputField != null)
        {
            _workingBlueprint.blueprintName = _layout.NameInputField.text;
        }
    }

    private void SetStatus(string message)
    {
        if (_layout != null && _layout.StatusText != null)
        {
            _layout.StatusText.text = message;
        }
    }

    private string FormatRuleCount(int count)
    {
        if (count == 1)
        {
            return "1 rule";
        }

        return count.ToString() + " rules";
    }

    private BossBlueprintData CreateEmptyBlueprint()
    {
        BossBlueprintData data = new BossBlueprintData();
        data.blueprintName = defaultBlueprintName;
        data.enrageHealthRatio = 0.5f;
        data.paceMode = BossPaceMode.Normal;
        data.maxThreatBudget = _presets.GetBaseThreatBudgetCap(data.enrageHealthRatio, data.paceMode);
        data.maxEnrageThreatBudget = _presets.GetEnrageThreatBudgetCap(data.enrageHealthRatio, data.paceMode);
        data.enrageModifier = BossEnrageModifier.None;
        data.enrageThreatCost = 0;
        data.healPunishMode = BossHealPunishMode.Off;
        data.healPunishThreatCost = 0;
        data.rules = new List<BossRuleData>();
        return data;
    }

    private void LoadPendingBlueprintIfAny()
    {
        BossSession session = BossSession.Instance;
        if (session == null)
        {
            SyncToolbarDropdownsFromBlueprint();
            SetStatus("Click '+ Add Rule', then click Phase 1 (blue) or Phase 2 (red) to place a rule, or click 'Copy Phase 1 to 2'.");
            return;
        }

        BossBlueprintData pendingBlueprint = session.ConsumePendingEditBlueprint();
        if (pendingBlueprint == null)
        {
            SyncToolbarDropdownsFromBlueprint();
            SetStatus("Click '+ Add Rule', then click Phase 1 (blue) or Phase 2 (red) to place a rule, or click 'Copy Phase 1 to 2'.");
            return;
        }

        _workingBlueprint = pendingBlueprint;

        if (_layout != null && _layout.NameInputField != null)
        {
            _layout.NameInputField.text = _workingBlueprint.blueprintName;
        }

        SyncToolbarDropdownsFromBlueprint();

        if (_workingBlueprint.rules != null)
        {
            for (int i = 0; i < _workingBlueprint.rules.Count; i++)
            {
                BossRuleData rule = _workingBlueprint.rules[i];
                if (rule == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(rule.nodeId) == true)
                {
                    rule.nodeId = "node_" + _nextNodeNumber.ToString();
                }

                _nextNodeNumber = _nextNodeNumber + 1;
                SpawnNodeView(rule);
            }
        }

        SyncPriorityOrder();
        SetStatus("Editing " + _workingBlueprint.blueprintName + " (" + FormatRuleCount(_nodeViews.Count) + " loaded).");
    }

    private void SyncToolbarDropdownsFromBlueprint()
    {
        if (_layout == null)
        {
            return;
        }

        if (_layout.EnrageThresholdDropdown != null)
        {
            int thresholdIdx = _presets.GetEnrageThresholdIndex(_workingBlueprint.enrageHealthRatio);
            _layout.EnrageThresholdDropdown.SetValueWithoutNotify(thresholdIdx);
            _layout.EnrageThresholdDropdown.RefreshShownValue();
        }

        if (_layout.EnrageModifierDropdown != null)
        {
            int modIdx = (int)_workingBlueprint.enrageModifier;
            _layout.EnrageModifierDropdown.SetValueWithoutNotify(modIdx);
            _layout.EnrageModifierDropdown.RefreshShownValue();
            _layout.EnrageModifierDropdown.interactable = _workingBlueprint.enrageHealthRatio > 0.001f;
        }

        if (_layout.HealPunishDropdown != null)
        {
            int punishIdx = (int)_workingBlueprint.healPunishMode;
            _layout.HealPunishDropdown.SetValueWithoutNotify(punishIdx);
            _layout.HealPunishDropdown.RefreshShownValue();
        }

        if (_layout.PaceDropdown != null)
        {
            int paceIdx = _presets.GetPaceIndex(_workingBlueprint.paceMode);
            _layout.PaceDropdown.SetValueWithoutNotify(paceIdx);
            _layout.PaceDropdown.RefreshShownValue();
        }
    }

    private void UpdateGridTiling()
    {
        if (_layout == null)
        {
            return;
        }

        UpdateSingleGridTiling(_layout.BaseGridRawImage, _layout.BaseWorkspaceRect, ref _lastBaseGridSize);
        UpdateSingleGridTiling(_layout.EnrageGridRawImage, _layout.EnrageWorkspaceRect, ref _lastEnrageGridSize);
    }

    private void UpdateSingleGridTiling(UnityEngine.UI.RawImage gridImage, RectTransform paneRect, ref Vector2 cachedSize)
    {
        if (gridImage == null || paneRect == null || paneRect.gameObject.activeInHierarchy == false)
        {
            return;
        }

        Rect rect = paneRect.rect;
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        if (Mathf.Abs(rect.width - cachedSize.x) < 0.5f && Mathf.Abs(rect.height - cachedSize.y) < 0.5f)
        {
            return;
        }

        cachedSize = new Vector2(rect.width, rect.height);
        float tilesX = rect.width / GridTilePixelSize;
        float tilesY = rect.height / GridTilePixelSize;
        gridImage.uvRect = new Rect(0f, 0f, tilesX, tilesY);
    }
}
