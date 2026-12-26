using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public class BossBuilderController : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float TopBarHeight = 64f;
    private const float StatusBarHeight = 32f;
    private const int GridTextureSize = 128;
    private const int GridMinorStep = 32;
    private const int CursorTextureSize = 32;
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
    private Texture2D _whiteTexture;
    private Sprite _whiteSprite;
    private Texture2D _gridTexture;
    private Texture2D _placeCursorTexture;

    private RectTransform _workspaceRect;
    private RectTransform _nodesContainerRect;
    private UnityEngine.UI.RawImage _gridRawImage;
    private BlueprintSurfaceTarget _surfaceTarget;

    private UnityEngine.UI.InputField _nameInputField;
    private UnityEngine.UI.Button _addNodeButton;
    private UnityEngine.UI.Text _addNodeButtonLabel;
    private UnityEngine.UI.Dropdown _enrageThresholdDropdown;
    private UnityEngine.UI.Dropdown _enrageModifierDropdown;
    private UnityEngine.UI.Text _totalThreatText;
    private UnityEngine.UI.Text _statusText;

    private bool _isPlacingNode;
    private int _nextNodeNumber = 1;

    private void Awake()
    {
        _presets = new BossRulePresets();
        _storage = new BossBlueprintStorage();
        _workingBlueprint = CreateEmptyBlueprint();

        _uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateProceduralAssets();
        EnsureEventSystem();
        BuildBuilderCanvas();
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

        if (_surfaceTarget != null)
        {
            _surfaceTarget.OnSurfaceClicked -= HandleBlueprintSurfaceClicked;
        }

        if (_whiteSprite != null)
        {
            Destroy(_whiteSprite);
            _whiteSprite = null;
        }

        if (_whiteTexture != null)
        {
            Destroy(_whiteTexture);
            _whiteTexture = null;
        }

        if (_gridTexture != null)
        {
            Destroy(_gridTexture);
            _gridTexture = null;
        }

        if (_placeCursorTexture != null)
        {
            Destroy(_placeCursorTexture);
            _placeCursorTexture = null;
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

    private void RefreshEnrageControlsAndNodes()
    {
        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;

        if (_enrageModifierDropdown != null)
        {
            _enrageModifierDropdown.interactable = enrageEnabled;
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
        if (_nodesContainerRect == null || ruleData == null)
        {
            return;
        }

        GameObject nodeObject = new GameObject("RuleNode_" + ruleData.nodeId);
        nodeObject.transform.SetParent(_nodesContainerRect, false);

        BlueprintNodeView nodeView = nodeObject.AddComponent<BlueprintNodeView>();
        nodeView.Initialize(ruleData, _presets, _workspaceRect, _uiFont, _whiteSprite, _workingBlueprint.enrageHealthRatio);

        nodeView.OnRuleChanged += HandleNodeRuleChanged;
        nodeView.OnPositionChanged += HandleNodePositionChanged;
        nodeView.OnDeleteRequested += HandleNodeDeleteRequested;

        _nodeViews.Add(nodeView);
    }

    private void SyncPriorityOrder()
    {
        // Insertion sort: highest Y (top of blueprint) gets highest priority (#1); tie-break left-to-right (lowest X)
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
        if (_totalThreatText == null || _workingBlueprint == null)
        {
            return;
        }

        _workingBlueprint.enrageThreatCost = _presets.CalculateEnrageThreatCost(_workingBlueprint);
        int totalThreat = _workingBlueprint.CalculateTotalThreatCost();
        int maxBudget = _workingBlueprint.maxThreatBudget;

        _totalThreatText.text = "Threat: " + totalThreat.ToString() + " / " + maxBudget.ToString();

        if (totalThreat > maxBudget)
        {
            _totalThreatText.color = new Color(0.98f, 0.35f, 0.32f, 1f);
        }
        else if (totalThreat >= maxBudget * 0.75f)
        {
            _totalThreatText.color = new Color(0.98f, 0.75f, 0.25f, 1f);
        }
        else
        {
            _totalThreatText.color = new Color(0.45f, 0.88f, 0.62f, 1f);
        }
    }

    private void SetPlacementMode(bool isActive)
    {
        _isPlacingNode = isActive;

        if (_isPlacingNode == true)
        {
            Vector2 hotspot = new Vector2(CursorTextureSize * 0.5f, CursorTextureSize * 0.5f);
            Cursor.SetCursor(_placeCursorTexture, hotspot, CursorMode.Auto);
            ApplyButtonColors(
                _addNodeButton,
                new Color(0.16f, 0.62f, 0.82f, 1f),
                new Color(0.22f, 0.72f, 0.92f, 1f)
            );

            if (_addNodeButtonLabel != null)
            {
                _addNodeButtonLabel.text = "Placing Node...";
            }
        }
        else
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            ApplyButtonColors(
                _addNodeButton,
                new Color(0.18f, 0.36f, 0.58f, 1f),
                new Color(0.24f, 0.46f, 0.72f, 1f)
            );

            if (_addNodeButtonLabel != null)
            {
                _addNodeButtonLabel.text = "+ Add Node";
            }
        }
    }

    private void SyncBlueprintNameFromInput()
    {
        if (_nameInputField != null)
        {
            _workingBlueprint.blueprintName = _nameInputField.text;
        }
    }

    private void SetStatus(string message)
    {
        if (_statusText != null)
        {
            _statusText.text = message;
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

        if (_nameInputField != null)
        {
            _nameInputField.text = _workingBlueprint.blueprintName;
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
        if (_enrageThresholdDropdown != null)
        {
            int thresholdIdx = _presets.GetEnrageThresholdIndex(_workingBlueprint.enrageHealthRatio);
            _enrageThresholdDropdown.SetValueWithoutNotify(thresholdIdx);
            _enrageThresholdDropdown.RefreshShownValue();
        }

        if (_enrageModifierDropdown != null)
        {
            int modIdx = (int)_workingBlueprint.enrageModifier;
            _enrageModifierDropdown.SetValueWithoutNotify(modIdx);
            _enrageModifierDropdown.RefreshShownValue();
            _enrageModifierDropdown.interactable = _workingBlueprint.enrageHealthRatio > 0.001f;
        }
    }

    private void EnsureEventSystem()
    {
        EventSystem existingSystem = FindAnyObjectByType<EventSystem>();
        if (existingSystem != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private void CreateProceduralAssets()
    {
        _whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Color[] whitePixels = new Color[] { Color.white, Color.white, Color.white, Color.white };
        _whiteTexture.SetPixels(whitePixels);
        _whiteTexture.Apply();

        _whiteSprite = Sprite.Create(
            _whiteTexture,
            new Rect(0f, 0f, 2f, 2f),
            new Vector2(0.5f, 0.5f)
        );

        _gridTexture = BuildBlueprintGridTexture();
        _placeCursorTexture = BuildCrosshairCursorTexture();
    }

    private Texture2D BuildBlueprintGridTexture()
    {
        Texture2D texture = new Texture2D(GridTextureSize, GridTextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Point;

        Color baseColor = new Color(0.06f, 0.12f, 0.22f, 1f);
        Color minorLineColor = new Color(0.09f, 0.17f, 0.31f, 1f);
        Color majorLineColor = new Color(0.14f, 0.27f, 0.46f, 1f);

        Color[] pixels = new Color[GridTextureSize * GridTextureSize];

        for (int y = 0; y < GridTextureSize; y++)
        {
            for (int x = 0; x < GridTextureSize; x++)
            {
                bool isMajor = (x == 0 || y == 0);
                bool isMinor = ((x % GridMinorStep) == 0 || (y % GridMinorStep) == 0);

                Color pixelColor;
                if (isMajor == true)
                {
                    pixelColor = majorLineColor;
                }
                else if (isMinor == true)
                {
                    pixelColor = minorLineColor;
                }
                else
                {
                    pixelColor = baseColor;
                }

                pixels[(y * GridTextureSize) + x] = pixelColor;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    private Texture2D BuildCrosshairCursorTexture()
    {
        Texture2D texture = new Texture2D(CursorTextureSize, CursorTextureSize, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        Color transparent = new Color(0f, 0f, 0f, 0f);
        Color outlineColor = new Color(0.04f, 0.08f, 0.14f, 1f);
        Color crossColor = new Color(0.45f, 0.90f, 1f, 1f);

        Color[] pixels = new Color[CursorTextureSize * CursorTextureSize];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = transparent;
        }

        int center = CursorTextureSize / 2;

        // Draw outlined crosshair
        for (int offset = -10; offset <= 10; offset++)
        {
            if (Mathf.Abs(offset) < 3)
            {
                continue;
            }

            SetCursorPixel(pixels, center + offset, center - 1, outlineColor);
            SetCursorPixel(pixels, center + offset, center + 1, outlineColor);
            SetCursorPixel(pixels, center - 1, center + offset, outlineColor);
            SetCursorPixel(pixels, center + 1, center + offset, outlineColor);
        }

        for (int offset = -10; offset <= 10; offset++)
        {
            if (Mathf.Abs(offset) < 3)
            {
                continue;
            }

            SetCursorPixel(pixels, center + offset, center, crossColor);
            SetCursorPixel(pixels, center, center + offset, crossColor);
        }

        SetCursorPixel(pixels, center, center, crossColor);

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    private void SetCursorPixel(Color[] pixels, int x, int y, Color color)
    {
        if (x < 0 || x >= CursorTextureSize)
        {
            return;
        }

        if (y < 0 || y >= CursorTextureSize)
        {
            return;
        }

        pixels[(y * CursorTextureSize) + x] = color;
    }

    private void BuildBuilderCanvas()
    {
        GameObject canvasObject = new GameObject("BossBuilderCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        UnityEngine.UI.CanvasScaler scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        BuildBlueprintWorkspace(canvasObject.transform);
        BuildTopToolbar(canvasObject.transform);
        BuildStatusBar(canvasObject.transform);
    }

    private void BuildBlueprintWorkspace(Transform canvasTransform)
    {
        GameObject workspaceObject = new GameObject("BlueprintWorkspace");
        workspaceObject.transform.SetParent(canvasTransform, false);

        _workspaceRect = workspaceObject.AddComponent<RectTransform>();
        _workspaceRect.anchorMin = Vector2.zero;
        _workspaceRect.anchorMax = Vector2.one;
        _workspaceRect.offsetMin = new Vector2(0f, StatusBarHeight);
        _workspaceRect.offsetMax = new Vector2(0f, -TopBarHeight);

        _gridRawImage = workspaceObject.AddComponent<UnityEngine.UI.RawImage>();
        _gridRawImage.texture = _gridTexture;
        _gridRawImage.color = Color.white;
        _gridRawImage.raycastTarget = true;

        _surfaceTarget = workspaceObject.AddComponent<BlueprintSurfaceTarget>();
        _surfaceTarget.OnSurfaceClicked += HandleBlueprintSurfaceClicked;

        GameObject nodesLayerObject = new GameObject("NodesLayer");
        nodesLayerObject.transform.SetParent(workspaceObject.transform, false);

        _nodesContainerRect = nodesLayerObject.AddComponent<RectTransform>();
        _nodesContainerRect.anchorMin = Vector2.zero;
        _nodesContainerRect.anchorMax = Vector2.one;
        _nodesContainerRect.offsetMin = Vector2.zero;
        _nodesContainerRect.offsetMax = Vector2.zero;
    }

    private void BuildTopToolbar(Transform canvasTransform)
    {
        GameObject topBarObject = new GameObject("TopToolbar");
        topBarObject.transform.SetParent(canvasTransform, false);

        RectTransform topBarRect = topBarObject.AddComponent<RectTransform>();
        topBarRect.anchorMin = new Vector2(0f, 1f);
        topBarRect.anchorMax = new Vector2(1f, 1f);
        topBarRect.pivot = new Vector2(0.5f, 1f);
        topBarRect.anchoredPosition = Vector2.zero;
        topBarRect.sizeDelta = new Vector2(0f, TopBarHeight);

        UnityEngine.UI.Image barImage = topBarObject.AddComponent<UnityEngine.UI.Image>();
        barImage.sprite = _whiteSprite;
        barImage.color = new Color(0.08f, 0.11f, 0.18f, 0.98f);
        barImage.raycastTarget = true;

        UnityEngine.UI.HorizontalLayoutGroup barLayout = topBarObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        barLayout.padding = new RectOffset(16, 16, 10, 10);
        barLayout.spacing = 12f;
        barLayout.childAlignment = TextAnchor.MiddleLeft;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = true;

        // Left: Back & Blueprint Name
        UnityEngine.UI.Button backButton = CreateToolbarButton(
            "BackButton",
            "< Menu",
            topBarObject.transform,
            100f,
            new Color(0.18f, 0.22f, 0.30f, 1f),
            new Color(0.26f, 0.31f, 0.42f, 1f)
        );
        backButton.onClick.AddListener(HandleBackClicked);

        _nameInputField = CreateNameInputField(topBarObject.transform, defaultBlueprintName, 210f);
        _nameInputField.onValueChanged.AddListener(HandleNameChanged);

        // Center expandable tool tray (room for future tools)
        GameObject toolTrayObject = new GameObject("ToolTray");
        toolTrayObject.transform.SetParent(topBarObject.transform, false);
        toolTrayObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement trayElement = toolTrayObject.AddComponent<UnityEngine.UI.LayoutElement>();
        trayElement.flexibleWidth = 1f;

        UnityEngine.UI.HorizontalLayoutGroup trayLayout = toolTrayObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        trayLayout.padding = new RectOffset(12, 12, 0, 0);
        trayLayout.spacing = 10f;
        trayLayout.childAlignment = TextAnchor.MiddleLeft;
        trayLayout.childControlWidth = true;
        trayLayout.childControlHeight = true;
        trayLayout.childForceExpandWidth = false;
        trayLayout.childForceExpandHeight = true;

        _addNodeButton = CreateToolbarButton(
            "AddNodeButton",
            "+ Add Node",
            toolTrayObject.transform,
            145f,
            new Color(0.18f, 0.36f, 0.58f, 1f),
            new Color(0.24f, 0.46f, 0.72f, 1f)
        );
        _addNodeButton.onClick.AddListener(HandleAddNodeToggleClicked);
        _addNodeButtonLabel = _addNodeButton.GetComponentInChildren<UnityEngine.UI.Text>();

        CreateToolbarLabel(
            "EnrageThresholdLabel",
            "Enrage:",
            toolTrayObject.transform,
            66f,
            14,
            FontStyle.Bold,
            new Color(0.92f, 0.52f, 0.80f, 1f),
            TextAnchor.MiddleRight
        );

        _enrageThresholdDropdown = CreateToolbarDropdown(
            "EnrageThresholdDropdown",
            toolTrayObject.transform,
            _presets.EnrageThresholdLabels,
            _presets.GetEnrageThresholdIndex(_workingBlueprint.enrageHealthRatio),
            150f
        );
        _enrageThresholdDropdown.onValueChanged.AddListener(HandleEnrageThresholdChanged);

        CreateToolbarLabel(
            "EnrageModifierLabel",
            "Enrage Mod:",
            toolTrayObject.transform,
            96f,
            14,
            FontStyle.Bold,
            new Color(0.92f, 0.52f, 0.80f, 1f),
            TextAnchor.MiddleRight
        );

        _enrageModifierDropdown = CreateToolbarDropdown(
            "EnrageModifierDropdown",
            toolTrayObject.transform,
            _presets.EnrageModifierLabels,
            (int)_workingBlueprint.enrageModifier,
            175f
        );
        _enrageModifierDropdown.onValueChanged.AddListener(HandleEnrageModifierChanged);

        // Right: Threat summary & Save / Copy JSON
        _totalThreatText = CreateToolbarLabel(
            "TotalThreatText",
            "Threat: 0 / 100",
            topBarObject.transform,
            160f,
            16,
            FontStyle.Bold,
            new Color(0.45f, 0.88f, 0.62f, 1f),
            TextAnchor.MiddleRight
        );

        UnityEngine.UI.Button copyJsonButton = CreateToolbarButton(
            "CopyJsonButton",
            "Copy JSON",
            topBarObject.transform,
            120f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.34f, 0.48f, 1f)
        );
        copyJsonButton.onClick.AddListener(HandleCopyJsonClicked);

        UnityEngine.UI.Button saveButton = CreateToolbarButton(
            "SaveButton",
            "Save",
            topBarObject.transform,
            100f,
            new Color(0.18f, 0.52f, 0.34f, 1f),
            new Color(0.24f, 0.65f, 0.43f, 1f)
        );
        saveButton.onClick.AddListener(HandleSaveClicked);
    }

    private void BuildStatusBar(Transform canvasTransform)
    {
        GameObject statusBarObject = new GameObject("StatusBar");
        statusBarObject.transform.SetParent(canvasTransform, false);

        RectTransform statusRect = statusBarObject.AddComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.anchoredPosition = Vector2.zero;
        statusRect.sizeDelta = new Vector2(0f, StatusBarHeight);

        UnityEngine.UI.Image barImage = statusBarObject.AddComponent<UnityEngine.UI.Image>();
        barImage.sprite = _whiteSprite;
        barImage.color = new Color(0.06f, 0.09f, 0.14f, 0.98f);
        barImage.raycastTarget = false;

        GameObject textObject = new GameObject("StatusText");
        textObject.transform.SetParent(statusBarObject.transform, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 0f);
        textRect.offsetMax = new Vector2(-16f, 0f);

        _statusText = textObject.AddComponent<UnityEngine.UI.Text>();
        _statusText.font = _uiFont;
        _statusText.fontSize = 14;
        _statusText.color = new Color(0.76f, 0.84f, 0.95f, 1f);
        _statusText.alignment = TextAnchor.MiddleLeft;
        _statusText.raycastTarget = false;
    }

    private UnityEngine.UI.Button CreateToolbarButton(
        string objectName,
        string label,
        Transform parent,
        float width,
        Color normalColor,
        Color hoverColor)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);
        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Image image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = _whiteSprite;
        image.color = Color.white;
        image.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        ApplyButtonColors(button, normalColor, hoverColor);

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        UnityEngine.UI.Text labelText = labelObject.AddComponent<UnityEngine.UI.Text>();
        labelText.font = _uiFont;
        labelText.text = label;
        labelText.fontSize = 16;
        labelText.fontStyle = FontStyle.Bold;
        labelText.color = new Color(0.95f, 0.97f, 1f, 1f);
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.raycastTarget = false;

        return button;
    }

    private UnityEngine.UI.InputField CreateNameInputField(Transform parent, string initialText, float width)
    {
        GameObject inputObject = new GameObject("BlueprintNameInput");
        inputObject.transform.SetParent(parent, false);
        inputObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = inputObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Image bgImage = inputObject.AddComponent<UnityEngine.UI.Image>();
        bgImage.sprite = _whiteSprite;
        bgImage.color = new Color(0.12f, 0.17f, 0.27f, 1f);
        bgImage.raycastTarget = true;

        UnityEngine.UI.InputField inputField = inputObject.AddComponent<UnityEngine.UI.InputField>();
        inputField.targetGraphic = bgImage;

        GameObject placeholderObject = new GameObject("Placeholder");
        placeholderObject.transform.SetParent(inputObject.transform, false);
        RectTransform placeholderRect = placeholderObject.AddComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(10f, 4f);
        placeholderRect.offsetMax = new Vector2(-10f, -4f);

        UnityEngine.UI.Text placeholderText = placeholderObject.AddComponent<UnityEngine.UI.Text>();
        placeholderText.font = _uiFont;
        placeholderText.text = "Boss name...";
        placeholderText.fontSize = 15;
        placeholderText.fontStyle = FontStyle.Italic;
        placeholderText.color = new Color(0.55f, 0.65f, 0.78f, 0.75f);
        placeholderText.alignment = TextAnchor.MiddleLeft;
        placeholderText.raycastTarget = false;

        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(inputObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 4f);
        textRect.offsetMax = new Vector2(-10f, -4f);

        UnityEngine.UI.Text textComponent = textObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.fontSize = 15;
        textComponent.color = new Color(0.95f, 0.97f, 1f, 1f);
        textComponent.alignment = TextAnchor.MiddleLeft;
        textComponent.supportRichText = false;
        textComponent.raycastTarget = false;

        inputField.textComponent = textComponent;
        inputField.placeholder = placeholderText;
        inputField.text = initialText;
        inputField.characterLimit = 32;

        return inputField;
    }

    private UnityEngine.UI.Dropdown CreateToolbarDropdown(
        string objectName,
        Transform parent,
        List<string> options,
        int initialIndex,
        float width)
    {
        GameObject dropdownObject = new GameObject(objectName);
        dropdownObject.transform.SetParent(parent, false);
        dropdownObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = dropdownObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Image backgroundImage = dropdownObject.AddComponent<UnityEngine.UI.Image>();
        backgroundImage.sprite = _whiteSprite;
        backgroundImage.color = Color.white;
        backgroundImage.raycastTarget = true;

        UnityEngine.UI.Dropdown dropdown = dropdownObject.AddComponent<UnityEngine.UI.Dropdown>();
        dropdown.targetGraphic = backgroundImage;

        UnityEngine.UI.ColorBlock colors = dropdown.colors;
        colors.normalColor = new Color(0.20f, 0.14f, 0.28f, 1f);
        colors.highlightedColor = new Color(0.29f, 0.20f, 0.40f, 1f);
        colors.pressedColor = new Color(0.15f, 0.10f, 0.22f, 1f);
        colors.selectedColor = new Color(0.26f, 0.18f, 0.36f, 1f);
        colors.disabledColor = new Color(0.14f, 0.16f, 0.22f, 0.65f);
        dropdown.colors = colors;

        GameObject captionObject = new GameObject("Label");
        captionObject.transform.SetParent(dropdownObject.transform, false);
        RectTransform captionRect = captionObject.AddComponent<RectTransform>();
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = new Vector2(10f, 2f);
        captionRect.offsetMax = new Vector2(-24f, -2f);

        UnityEngine.UI.Text captionText = captionObject.AddComponent<UnityEngine.UI.Text>();
        captionText.font = _uiFont;
        captionText.fontSize = 14;
        captionText.fontStyle = FontStyle.Bold;
        captionText.color = new Color(0.96f, 0.94f, 1f, 1f);
        captionText.alignment = TextAnchor.MiddleLeft;
        captionText.raycastTarget = false;

        GameObject arrowObject = new GameObject("Arrow");
        arrowObject.transform.SetParent(dropdownObject.transform, false);
        RectTransform arrowRect = arrowObject.AddComponent<RectTransform>();
        arrowRect.anchorMin = new Vector2(1f, 0f);
        arrowRect.anchorMax = new Vector2(1f, 1f);
        arrowRect.pivot = new Vector2(1f, 0.5f);
        arrowRect.sizeDelta = new Vector2(20f, 0f);
        arrowRect.anchoredPosition = new Vector2(-4f, 0f);

        UnityEngine.UI.Text arrowText = arrowObject.AddComponent<UnityEngine.UI.Text>();
        arrowText.font = _uiFont;
        arrowText.text = "v";
        arrowText.fontSize = 12;
        arrowText.color = new Color(0.92f, 0.62f, 0.88f, 1f);
        arrowText.alignment = TextAnchor.MiddleCenter;
        arrowText.raycastTarget = false;

        GameObject templateObject = new GameObject("Template");
        templateObject.transform.SetParent(dropdownObject.transform, false);
        RectTransform templateRect = templateObject.AddComponent<RectTransform>();
        templateRect.anchorMin = new Vector2(0f, 0f);
        templateRect.anchorMax = new Vector2(1f, 0f);
        templateRect.pivot = new Vector2(0.5f, 1f);
        templateRect.anchoredPosition = new Vector2(0f, -2f);
        templateRect.sizeDelta = new Vector2(0f, 130f);

        UnityEngine.UI.Image templateImage = templateObject.AddComponent<UnityEngine.UI.Image>();
        templateImage.sprite = _whiteSprite;
        templateImage.color = new Color(0.11f, 0.12f, 0.21f, 0.98f);
        templateImage.raycastTarget = true;

        UnityEngine.UI.ScrollRect scrollRect = templateObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;

        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(templateObject.transform, false);
        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        viewportObject.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);
        RectTransform contentRect = contentObject.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 30f);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;

        GameObject itemObject = new GameObject("Item");
        itemObject.transform.SetParent(contentObject.transform, false);
        RectTransform itemRect = itemObject.AddComponent<RectTransform>();
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(1f, 0.5f);
        itemRect.pivot = new Vector2(0.5f, 0.5f);
        itemRect.sizeDelta = new Vector2(0f, 30f);

        UnityEngine.UI.Toggle itemToggle = itemObject.AddComponent<UnityEngine.UI.Toggle>();

        GameObject itemBackgroundObject = new GameObject("Item Background");
        itemBackgroundObject.transform.SetParent(itemObject.transform, false);
        RectTransform itemBgRect = itemBackgroundObject.AddComponent<RectTransform>();
        itemBgRect.anchorMin = Vector2.zero;
        itemBgRect.anchorMax = Vector2.one;
        itemBgRect.offsetMin = Vector2.zero;
        itemBgRect.offsetMax = Vector2.zero;
        UnityEngine.UI.Image itemBgImage = itemBackgroundObject.AddComponent<UnityEngine.UI.Image>();
        itemBgImage.sprite = _whiteSprite;
        itemBgImage.color = new Color(0.18f, 0.14f, 0.26f, 1f);
        itemBgImage.raycastTarget = true;

        GameObject itemCheckmarkObject = new GameObject("Item Checkmark");
        itemCheckmarkObject.transform.SetParent(itemObject.transform, false);
        RectTransform checkmarkRect = itemCheckmarkObject.AddComponent<RectTransform>();
        checkmarkRect.anchorMin = new Vector2(0f, 0f);
        checkmarkRect.anchorMax = new Vector2(0f, 1f);
        checkmarkRect.pivot = new Vector2(0f, 0.5f);
        checkmarkRect.sizeDelta = new Vector2(4f, 0f);
        checkmarkRect.anchoredPosition = Vector2.zero;
        UnityEngine.UI.Image checkmarkImage = itemCheckmarkObject.AddComponent<UnityEngine.UI.Image>();
        checkmarkImage.sprite = _whiteSprite;
        checkmarkImage.color = new Color(0.92f, 0.35f, 0.72f, 1f);
        checkmarkImage.raycastTarget = false;

        GameObject itemLabelObject = new GameObject("Item Label");
        itemLabelObject.transform.SetParent(itemObject.transform, false);
        RectTransform itemLabelRect = itemLabelObject.AddComponent<RectTransform>();
        itemLabelRect.anchorMin = Vector2.zero;
        itemLabelRect.anchorMax = Vector2.one;
        itemLabelRect.offsetMin = new Vector2(10f, 2f);
        itemLabelRect.offsetMax = new Vector2(-6f, -2f);

        UnityEngine.UI.Text itemLabelText = itemLabelObject.AddComponent<UnityEngine.UI.Text>();
        itemLabelText.font = _uiFont;
        itemLabelText.fontSize = 13;
        itemLabelText.color = new Color(0.95f, 0.97f, 1f, 1f);
        itemLabelText.alignment = TextAnchor.MiddleLeft;
        itemLabelText.raycastTarget = false;

        itemToggle.targetGraphic = itemBgImage;
        itemToggle.graphic = checkmarkImage;
        itemToggle.isOn = true;

        dropdown.template = templateRect;
        dropdown.captionText = captionText;
        dropdown.itemText = itemLabelText;

        templateObject.SetActive(false);

        dropdown.ClearOptions();
        if (options != null && options.Count > 0)
        {
            dropdown.AddOptions(options);
        }

        int clampedIndex = initialIndex;
        if (clampedIndex < 0)
        {
            clampedIndex = 0;
        }
        if (options != null && options.Count > 0 && clampedIndex >= options.Count)
        {
            clampedIndex = options.Count - 1;
        }

        dropdown.value = clampedIndex;
        dropdown.RefreshShownValue();

        return dropdown;
    }

    private UnityEngine.UI.Text CreateToolbarLabel(
        string objectName,
        string content,
        Transform parent,
        float width,
        int fontSize,
        FontStyle fontStyle,
        Color color,
        TextAnchor alignment)
    {
        GameObject labelObject = new GameObject(objectName);
        labelObject.transform.SetParent(parent, false);
        labelObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = labelObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Text labelText = labelObject.AddComponent<UnityEngine.UI.Text>();
        labelText.font = _uiFont;
        labelText.text = content;
        labelText.fontSize = fontSize;
        labelText.fontStyle = fontStyle;
        labelText.color = color;
        labelText.alignment = alignment;
        labelText.raycastTarget = false;

        return labelText;
    }

    private void ApplyButtonColors(UnityEngine.UI.Button button, Color normalColor, Color hoverColor)
    {
        if (button == null)
        {
            return;
        }

        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = hoverColor;
        colors.pressedColor = normalColor * 0.8f;
        colors.selectedColor = hoverColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private void UpdateGridTiling()
    {
        if (_gridRawImage == null || _workspaceRect == null)
        {
            return;
        }

        Rect rect = _workspaceRect.rect;
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        float tilesX = rect.width / GridTilePixelSize;
        float tilesY = rect.height / GridTilePixelSize;
        _gridRawImage.uvRect = new Rect(0f, 0f, tilesX, tilesY);
    }
}
