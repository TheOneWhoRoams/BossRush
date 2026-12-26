using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class BossBuilderController : MonoBehaviour
{
    private const float GridTilePixelSize = 128f;

    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Defaults")]
    [SerializeField] private string defaultBlueprintName = "myBoss";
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
                SetStatus("Node placement cancelled.");
            }
        }
    }

    private void OnDestroy()
    {
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        if (_layout != null && _layout.SurfaceTarget != null)
        {
            _layout.SurfaceTarget.OnSurfaceClicked -= HandleBlueprintSurfaceClicked;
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
            SetStatus("Click anywhere on the blueprint to place a new rule node (press Esc to cancel).");
        }
        else
        {
            SetStatus("Node placement cancelled.");
        }
    }

    public void HandleSaveClicked()
    {
        SetPlacementMode(false);
        SyncBlueprintNameFromInput();
        SyncPriorityOrder();

        string savedPath;
        string errorMessage;
        bool saved = _storage.TrySaveToFile(_workingBlueprint, out savedPath, out errorMessage);

        if (saved == true)
        {
            string savedFileName = Path.GetFileName(savedPath);
            BossSession session = BossSession.GetOrCreate();
            session.SetActiveBlueprint(_workingBlueprint, savedFileName);

            SetStatus("Saved & loaded " + savedFileName + " (" + _workingBlueprint.rules.Count.ToString() + " rule(s)) in " + _storage.GetBlueprintsDirectory());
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

        string jsonText = _storage.ToJson(_workingBlueprint);
        GUIUtility.systemCopyBuffer = jsonText;
        SetStatus("Copied blueprint JSON (" + _workingBlueprint.rules.Count.ToString() + " rule(s)) to clipboard.");
    }

    private void BindLayoutEvents()
    {
        if (_layout == null)
        {
            return;
        }

        if (_layout.SurfaceTarget != null)
        {
            _layout.SurfaceTarget.OnSurfaceClicked += HandleBlueprintSurfaceClicked;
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

        if (_layout.HealPunishDropdown != null)
        {
            _layout.HealPunishDropdown.onValueChanged.AddListener(HandleHealPunishChanged);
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
        RefreshEnrageControlsAndNodes();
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
            SetStatus("Heal Punish OFF (+0 threat): boss ignores player flask heals.");
        }
        else if (_workingBlueprint.healPunishMode == BossHealPunishMode.PunishInNeutral)
        {
            SetStatus("Heal Punish NEUTRAL (+" + cost.ToString() + " threat): punishes careless heals in neutral.");
        }
        else
        {
            SetStatus("Heal Punish STRICT (+" + cost.ToString() + " threat): punishes neutral heals and interrupts late recovery.");
        }
    }

    private void RefreshEnrageControlsAndNodes()
    {
        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;

        if (_layout != null && _layout.EnrageModifierDropdown != null)
        {
            _layout.EnrageModifierDropdown.interactable = enrageEnabled;
        }

        for (int i = 0; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view != null)
            {
                view.SetEnrageHealthRatio(_workingBlueprint.enrageHealthRatio);
            }
        }
    }

    private void ReportEnrageStatus()
    {
        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;
        int enrageOnlyNodes = CountEnragedOnlyRules();

        if (enrageEnabled == false)
        {
            if (enrageOnlyNodes > 0)
            {
                SetStatus("Enrage is OFF: " + enrageOnlyNodes.ToString() + " 'Enraged Only' rule(s) will never trigger.");
            }
            else
            {
                SetStatus("Enrage disabled (0% HP).");
            }

            return;
        }

        int thresholdPct = Mathf.RoundToInt(_workingBlueprint.enrageHealthRatio * 100f);
        float mult = _presets.GetEnrageThresholdMultiplier(_workingBlueprint.enrageHealthRatio);
        int enrageCost = _workingBlueprint.enrageThreatCost;

        SetStatus(
            "Enrage at " + thresholdPct.ToString() + "% HP ("
            + _workingBlueprint.enrageModifier.ToString()
            + ", +" + enrageCost.ToString() + " threat; enrage weight "
            + mult.ToString("F1") + "x)."
        );
    }

    private int CountEnragedOnlyRules()
    {
        int count = 0;
        for (int i = 0; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view != null && view.RuleData != null && view.RuleData.rulePhase == BossRulePhase.EnragedOnly)
            {
                count = count + 1;
            }
        }

        return count;
    }

    private void HandleBlueprintSurfaceClicked(Vector2 localPoint)
    {
        if (_isPlacingNode == false)
        {
            return;
        }

        string nodeId = "node_" + _nextNodeNumber.ToString();
        _nextNodeNumber = _nextNodeNumber + 1;

        BossRuleData newRule = _presets.CreateDefaultRule(nodeId, localPoint.x, localPoint.y);
        SpawnNodeView(newRule);

        SetPlacementMode(false);
        SyncPriorityOrder();
        UpdateThreatSummary();
        SetStatus("Placed rule node (" + _nodeViews.Count.ToString() + " total). Drag nodes to arrange priority top-to-bottom.");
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

        nodeView.OnRuleChanged -= HandleNodeRuleChanged;
        nodeView.OnPositionChanged -= HandleNodePositionChanged;
        nodeView.OnDeleteRequested -= HandleNodeDeleteRequested;

        _nodeViews.Remove(nodeView);
        Destroy(nodeView.gameObject);

        SyncPriorityOrder();
        UpdateThreatSummary();
        SetStatus("Deleted node (" + _nodeViews.Count.ToString() + " remaining).");
    }

    private void SpawnNodeView(BossRuleData ruleData)
    {
        if (_layout == null || _layout.NodesContainerRect == null || ruleData == null)
        {
            return;
        }

        GameObject nodeObject = new GameObject("RuleNode_" + ruleData.nodeId);
        nodeObject.transform.SetParent(_layout.NodesContainerRect, false);

        BlueprintNodeView nodeView = nodeObject.AddComponent<BlueprintNodeView>();
        nodeView.Initialize(
            ruleData,
            _presets,
            _layout.WorkspaceRect,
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
        for (int i = 1; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView current = _nodeViews[i];
            int j = i - 1;

            while (j >= 0 && IsHigherPriority(current, _nodeViews[j]) == true)
            {
                _nodeViews[j + 1] = _nodeViews[j];
                j = j - 1;
            }

            _nodeViews[j + 1] = current;
        }

        _workingBlueprint.rules.Clear();

        for (int i = 0; i < _nodeViews.Count; i++)
        {
            BlueprintNodeView view = _nodeViews[i];
            if (view == null || view.RuleData == null)
            {
                continue;
            }

            view.SetPriorityRank(i + 1);
            _workingBlueprint.rules.Add(view.RuleData);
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
        if (_layout == null || _layout.TotalThreatText == null || _workingBlueprint == null)
        {
            return;
        }

        _workingBlueprint.enrageThreatCost = _presets.CalculateEnrageThreatCost(_workingBlueprint);
        _workingBlueprint.healPunishThreatCost = _presets.CalculateHealPunishThreatCost(_workingBlueprint);
        int totalThreat = _workingBlueprint.CalculateTotalThreatCost();
        int maxBudget = _workingBlueprint.maxThreatBudget;

        _layout.TotalThreatText.text = "Threat: " + totalThreat.ToString() + " / " + maxBudget.ToString();

        if (totalThreat > maxBudget)
        {
            _layout.TotalThreatText.color = new Color(0.98f, 0.35f, 0.32f, 1f);
        }
        else if (totalThreat >= maxBudget * 0.75f)
        {
            _layout.TotalThreatText.color = new Color(0.98f, 0.75f, 0.25f, 1f);
        }
        else
        {
            _layout.TotalThreatText.color = new Color(0.45f, 0.88f, 0.62f, 1f);
        }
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
                _layout.AddNodeButtonLabel.text = "Placing Node...";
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
                _layout.AddNodeButtonLabel.text = "+ Add Node";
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

    private BossBlueprintData CreateEmptyBlueprint()
    {
        BossBlueprintData data = new BossBlueprintData();
        data.blueprintName = defaultBlueprintName;
        data.maxThreatBudget = defaultMaxThreatBudget;
        data.enrageHealthRatio = 0.5f;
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
            SyncEnrageDropdownsFromBlueprint();
            SetStatus("Click '+ Add Node' in the top bar, then click anywhere on the blueprint to place a rule.");
            return;
        }

        BossBlueprintData pendingBlueprint = session.ConsumePendingEditBlueprint();
        if (pendingBlueprint == null)
        {
            SyncEnrageDropdownsFromBlueprint();
            SetStatus("Click '+ Add Node' in the top bar, then click anywhere on the blueprint to place a rule.");
            return;
        }

        _workingBlueprint = pendingBlueprint;

        if (_workingBlueprint.maxThreatBudget <= 0)
        {
            _workingBlueprint.maxThreatBudget = defaultMaxThreatBudget;
        }

        if (_layout != null && _layout.NameInputField != null)
        {
            _layout.NameInputField.text = _workingBlueprint.blueprintName;
        }

        SyncEnrageDropdownsFromBlueprint();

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
        RefreshEnrageControlsAndNodes();
        SetStatus("Editing " + _workingBlueprint.blueprintName + " (" + _nodeViews.Count.ToString() + " rule(s) restored).");
    }

    private void SyncEnrageDropdownsFromBlueprint()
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
    }

    private void UpdateGridTiling()
    {
        if (_layout == null || _layout.GridRawImage == null || _layout.WorkspaceRect == null)
        {
            return;
        }

        Rect rect = _layout.WorkspaceRect.rect;
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        float tilesX = rect.width / GridTilePixelSize;
        float tilesY = rect.height / GridTilePixelSize;
        _layout.GridRawImage.uvRect = new Rect(0f, 0f, tilesX, tilesY);
    }
}
