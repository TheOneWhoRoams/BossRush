using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class BossBuilderController : MonoBehaviour
{
    private const float GridTilePixelSize = 128f;
    private const float DragConnectThresholdPx = 14f;
    private const float MinWorkspaceContentHeight = 1600f;

    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Defaults")]
    [SerializeField] private string defaultBlueprintName = "My Boss";
    [SerializeField] private int defaultMaxThreatBudget = 100;

    private BossRulePresets _presets;
    private BossBlueprintStorage _storage;
    private BossBlueprintData _workingBlueprint;
    private readonly List<BossGraphBlockView> _blockViews = new List<BossGraphBlockView>();
    private readonly Dictionary<string, BossGraphBlockView> _blockViewById = new Dictionary<string, BossGraphBlockView>();

    private Font _uiFont;
    private BlueprintTextures _textures;
    private BossBuilderLayout _layout;
    private BossGraphContextMenu _contextMenu;

    private int _nextBlockNumber = 1;
    private BossRulePhase _lastActivePhase = BossRulePhase.Always;
    private Vector2 _lastBaseGridSize;
    private Vector2 _lastEnrageGridSize;

    private BossGraphPinView _activeSourcePin;
    private Vector2 _pinPointerDownScreenPos;
    private bool _wiresDirty;
    private int _wireRefreshFramesRemaining;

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

        _contextMenu = new BossGraphContextMenu(ui);
        _contextMenu.Build(_layout.CanvasRect);

        BindEvents();
        Canvas.ForceUpdateCanvases();
        LoadPendingBlueprintIfAny();
        ApplySplitModeAndBounds();
        CompileAndRefreshGraph();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UpdateGridTiling();
        MarkWiresDirty(2);
    }

    private void Update()
    {
        UpdateGridTiling();

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
        {
            if (_contextMenu != null && _contextMenu.IsOpen == true)
            {
                _contextMenu.Close();
            }
            if (_activeSourcePin != null)
            {
                CancelActiveWireConnection("Wire connection cancelled.");
            }
        }

        if (_activeSourcePin != null)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                UpdatePreviewWire(mouse.position.ReadValue(), null);
            }
        }
    }

    private void LateUpdate()
    {
        if (_wiresDirty == true || _wireRefreshFramesRemaining > 0)
        {
            _wiresDirty = false;
            if (_wireRefreshFramesRemaining > 0)
            {
                _wireRefreshFramesRemaining = _wireRefreshFramesRemaining - 1;
            }
            RebuildAllWires();
        }
    }

    private void OnDestroy()
    {
        if (_layout != null)
        {
            if (_layout.BaseSurfaceTarget != null)
            {
                _layout.BaseSurfaceTarget.OnSurfaceClicked -= HandleBaseSurfaceLeftClicked;
                _layout.BaseSurfaceTarget.OnSurfaceRightClicked -= HandleBaseSurfaceRightClicked;
            }
            if (_layout.EnrageSurfaceTarget != null)
            {
                _layout.EnrageSurfaceTarget.OnSurfaceClicked -= HandleEnrageSurfaceLeftClicked;
                _layout.EnrageSurfaceTarget.OnSurfaceRightClicked -= HandleEnrageSurfaceRightClicked;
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
        CancelActiveWireConnection("");
        if (string.IsNullOrEmpty(mainMenuSceneName) == false)
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    public void HandleInsertButtonClicked()
    {
        CancelActiveWireConnection("");
        if (_contextMenu == null || _layout == null || _layout.AddNodeButton == null)
        {
            return;
        }

        BossRulePhase targetPhase = _lastActivePhase;
        if (_workingBlueprint.enrageHealthRatio <= 0.001f)
        {
            targetPhase = BossRulePhase.Always;
        }

        RectTransform btnRect = _layout.AddNodeButton.GetComponent<RectTransform>();
        Vector3 worldBottomLeft = btnRect.TransformPoint(new Vector3(btnRect.rect.xMin, btnRect.rect.yMin - 4f, 0f));
        Vector2 screenPos = new Vector2(worldBottomLeft.x, worldBottomLeft.y);
        Vector2 spawnOffset = new Vector2(0f, -150f - ((_blockViews.Count % 4) * 70f));
        _contextMenu.OpenForWorkspace(targetPhase, spawnOffset, screenPos, null);
    }

    public void HandleMirrorToEnrageClicked()
    {
        CancelActiveWireConnection("");
        if (_workingBlueprint == null || _workingBlueprint.enrageHealthRatio <= 0.001f)
        {
            SetStatus("Choose an Enrage health threshold first to copy Phase 1 blocks into Phase 2.");
            return;
        }

        int phase1Count = CountBlocksInPhase(BossRulePhase.Always);
        if (phase1Count == 0)
        {
            SetStatus("Insert at least one Phase 1 (blue) block before copying to Phase 2.");
            return;
        }

        _nextBlockNumber = BossGraphCompiler.ClonePhase1ToPhase2(_workingBlueprint, _nextBlockNumber);
        RebuildAllBlockViewsFromBlueprint();
        CompileAndRefreshGraph();
        SetStatus("Copied " + FormatCount(phase1Count, "block", "blocks") + " and their links from Phase 1 to Phase 2.");
    }

    public void HandleSaveClicked()
    {
        CancelActiveWireConnection("");
        SyncBlueprintNameFromInput();
        BossGraphCompileResult compileResult = CompileAndRefreshGraph();

        string savedPath;
        string errorMessage;
        bool saved = _storage.TrySaveToFile(_workingBlueprint, out savedPath, out errorMessage);
        if (saved == true)
        {
            string savedFileName = Path.GetFileName(savedPath);
            BossSession session = BossSession.GetOrCreate();
            session.SetActiveBlueprint(_workingBlueprint, savedFileName);

            string extra = "";
            if (compileResult.IncompleteBlockCount > 0)
            {
                extra = " (" + FormatCount(compileResult.IncompleteBlockCount, "unlinked block", "unlinked blocks") + " ignored in combat)";
            }
            SetStatus("Saved and loaded " + savedFileName + " with " + FormatCount(_workingBlueprint.rules.Count, "active rule", "active rules") + extra + ".");
        }
        else
        {
            SetStatus("Save failed: " + errorMessage);
        }
    }

    public void HandleCopyJsonClicked()
    {
        CancelActiveWireConnection("");
        SyncBlueprintNameFromInput();
        CompileAndRefreshGraph();

        GUIUtility.systemCopyBuffer = _storage.ToJson(_workingBlueprint);
        SetStatus("Copied boss code (" + FormatCount(_workingBlueprint.rules.Count, "active rule", "active rules") + ") to the clipboard.");
    }

    private void BindEvents()
    {
        _layout.BaseSurfaceTarget.OnSurfaceClicked += HandleBaseSurfaceLeftClicked;
        _layout.BaseSurfaceTarget.OnSurfaceRightClicked += HandleBaseSurfaceRightClicked;
        _layout.EnrageSurfaceTarget.OnSurfaceClicked += HandleEnrageSurfaceLeftClicked;
        _layout.EnrageSurfaceTarget.OnSurfaceRightClicked += HandleEnrageSurfaceRightClicked;

        _layout.BackButton.onClick.AddListener(HandleBackClicked);
        _layout.NameInputField.onValueChanged.AddListener(HandleNameChanged);
        _layout.AddNodeButton.onClick.AddListener(HandleInsertButtonClicked);
        _layout.EnrageThresholdDropdown.onValueChanged.AddListener(HandleEnrageThresholdChanged);
        _layout.EnrageModifierDropdown.onValueChanged.AddListener(HandleEnrageModifierChanged);
        _layout.MirrorToEnrageButton.onClick.AddListener(HandleMirrorToEnrageClicked);
        _layout.HealPunishDropdown.onValueChanged.AddListener(HandleHealPunishChanged);
        _layout.PaceDropdown.onValueChanged.AddListener(HandlePaceChanged);
        _layout.CopyJsonButton.onClick.AddListener(HandleCopyJsonClicked);
        _layout.SaveButton.onClick.AddListener(HandleSaveClicked);

        _contextMenu.OnInsertBlockRequested += HandleInsertBlockRequested;
        _contextMenu.OnInsertEnrageTriggerRequested += HandleInsertEnrageTriggerRequested;
        _contextMenu.OnTidyLayoutRequested += HandleTidyLayoutRequested;
        _contextMenu.OnDuplicateBlockRequested += HandleDuplicateBlockRequested;
        _contextMenu.OnDisconnectBlockRequested += HandleDisconnectBlockRequested;
        _contextMenu.OnDeleteBlockRequested += HandleDeleteBlockById;
    }

    private void HandleBaseSurfaceLeftClicked(Vector2 localPoint)
    {
        _lastActivePhase = BossRulePhase.Always;
        if (_activeSourcePin != null)
        {
            CancelActiveWireConnection("Wire connection cancelled.");
        }
    }

    private void HandleEnrageSurfaceLeftClicked(Vector2 localPoint)
    {
        _lastActivePhase = BossRulePhase.EnragedOnly;
        if (_activeSourcePin != null)
        {
            CancelActiveWireConnection("Wire connection cancelled.");
        }
    }

    private void HandleBaseSurfaceRightClicked(Vector2 localPoint, Vector2 screenPos, Camera eventCamera)
    {
        _lastActivePhase = BossRulePhase.Always;
        CancelActiveWireConnection("");
        _contextMenu.OpenForWorkspace(BossRulePhase.Always, localPoint, screenPos, eventCamera);
    }

    private void HandleEnrageSurfaceRightClicked(Vector2 localPoint, Vector2 screenPos, Camera eventCamera)
    {
        if (_workingBlueprint.enrageHealthRatio <= 0.001f)
        {
            return;
        }
        _lastActivePhase = BossRulePhase.EnragedOnly;
        CancelActiveWireConnection("");
        _contextMenu.OpenForWorkspace(BossRulePhase.EnragedOnly, localPoint, screenPos, eventCamera);
    }

    private void HandleInsertBlockRequested(BossRulePhase phase, BossGraphBlockType blockType, Vector2 localPos)
    {
        _lastActivePhase = phase;
        string blockId = "block_" + _nextBlockNumber.ToString();
        _nextBlockNumber = _nextBlockNumber + 1;

        BossGraphBlockData block = BossGraphCompiler.CreateDefaultBlock(blockId, blockType, phase, localPos.x, localPos.y, _presets);
        _workingBlueprint.graphBlocks.Add(block);
        SpawnBlockView(block);
        CompileAndRefreshGraph();
        SetStatus("Inserted a " + blockType.ToString() + " block. Drag or click pins to connect blocks into a complete English rule.");
    }

    private void HandleInsertEnrageTriggerRequested(Vector2 localPos)
    {
        _lastActivePhase = BossRulePhase.EnragedOnly;
        string blockId = "block_" + _nextBlockNumber.ToString();
        _nextBlockNumber = _nextBlockNumber + 1;

        BossGraphBlockData block = BossGraphCompiler.CreateDefaultBlock(
            blockId,
            BossGraphBlockType.Condition,
            BossRulePhase.EnragedOnly,
            localPos.x,
            localPos.y,
            _presets
        );
        block.conditionType = BossConditionType.OnEnrage;
        _workingBlueprint.graphBlocks.Add(block);
        SpawnBlockView(block);
        CompileAndRefreshGraph();
        SetStatus("Inserted an On Enrage trigger. Connect THEN to an Action block to pick the boss's Phase 2 opening attack.");
    }

    private void HandleTidyLayoutRequested(BossRulePhase phase)
    {
        RectTransform container = GetContainerForPhase(phase);
        Rect bounds = new Rect(-450f, -450f, 900f, 900f);
        if (container != null)
        {
            bounds = container.rect;
        }
        BossGraphCompiler.ComputeTidyPositions(_workingBlueprint, phase, bounds);
        for (int i = 0; i < _blockViews.Count; i++)
        {
            if (_blockViews[i].BlockData.rulePhase == phase)
            {
                _blockViews[i].ReclampToWorkspace();
            }
        }
        CompileAndRefreshGraph();
        SetStatus("Tidied the workspace layout.");
    }

    private void HandleDuplicateBlockRequested(string blockId)
    {
        BossGraphBlockView sourceView;
        if (_blockViewById.TryGetValue(blockId, out sourceView) == false || sourceView == null)
        {
            return;
        }

        string newId = "block_" + _nextBlockNumber.ToString();
        _nextBlockNumber = _nextBlockNumber + 1;
        BossGraphBlockData copy = BossGraphCompiler.CloneBlock(sourceView.BlockData, newId, sourceView.BlockData.rulePhase, 28f, -34f);
        _workingBlueprint.graphBlocks.Add(copy);
        SpawnBlockView(copy);
        CompileAndRefreshGraph();
        SetStatus("Duplicated block.");
    }

    private void HandleDisconnectBlockRequested(string blockId)
    {
        int removed = RemoveLinksTouchingBlock(blockId);
        CompileAndRefreshGraph();
        SetStatus("Disconnected " + FormatCount(removed, "wire", "wires") + ".");
    }

    private void HandleDeleteBlockById(string blockId)
    {
        BossGraphBlockView view;
        if (_blockViewById.TryGetValue(blockId, out view) == true && view != null)
        {
            HandleBlockDeleteRequested(view);
        }
    }

    private void HandleBlockDeleteRequested(BossGraphBlockView view)
    {
        if (view == null || view.BlockData == null)
        {
            return;
        }

        CancelActiveWireConnection("");
        string id = view.BlockData.blockId;
        RemoveLinksTouchingBlock(id);
        _workingBlueprint.graphBlocks.Remove(view.BlockData);
        DestroyBlockView(view);
        CompileAndRefreshGraph();
        SetStatus("Deleted block.");
    }

    private void HandleBlockRightClicked(BossGraphBlockView view, Vector2 screenPos, Camera eventCamera)
    {
        if (view == null || view.BlockData == null)
        {
            return;
        }
        CancelActiveWireConnection("");
        _contextMenu.OpenForBlock(view.BlockData.blockId, view.BlockData.rulePhase, screenPos, eventCamera);
    }

    private void HandleBlockDataChanged(BossGraphBlockView view)
    {
        CompileAndRefreshGraph();
    }

    private void HandleBlockMoved(BossGraphBlockView view)
    {
        CompileAndRefreshGraph();
    }

    private void HandlePinPointerDown(BossGraphPinView pin, PointerEventData eventData)
    {
        if (pin == null)
        {
            return;
        }

        if (_activeSourcePin != null && _activeSourcePin != pin)
        {
            TryConnectPins(_activeSourcePin, pin);
            CancelActiveWireConnection("");
            return;
        }

        _activeSourcePin = pin;
        _pinPointerDownScreenPos = eventData.position;
        RefreshPinHighlights();
        UpdatePreviewWire(eventData.position, eventData.pressEventCamera);
        SetStatus("Drag or click a highlighted pin to connect (right-click a pin to disconnect, Escape to cancel).");
    }

    private void HandlePinDrag(BossGraphPinView pin, PointerEventData eventData)
    {
        if (_activeSourcePin == null)
        {
            return;
        }
        UpdatePreviewWire(eventData.position, eventData.pressEventCamera);
    }

    private void HandlePinPointerUp(BossGraphPinView pin, PointerEventData eventData)
    {
        if (_activeSourcePin == null)
        {
            return;
        }

        BossGraphPinView releasePin = null;
        if (eventData != null && eventData.pointerCurrentRaycast.gameObject != null)
        {
            releasePin = eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<BossGraphPinView>();
        }

        if (releasePin != null && releasePin != _activeSourcePin)
        {
            TryConnectPins(_activeSourcePin, releasePin);
            CancelActiveWireConnection("");
            return;
        }

        float dragDist = Vector2.Distance(_pinPointerDownScreenPos, eventData.position);
        if (dragDist >= DragConnectThresholdPx)
        {
            CancelActiveWireConnection("Drop onto a highlighted pin to connect blocks.");
        }
    }

    private void HandlePinRightClicked(BossGraphPinView pin)
    {
        CancelActiveWireConnection("");
        if (pin == null)
        {
            return;
        }

        int removed = 0;
        for (int i = _workingBlueprint.graphLinks.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData link = _workingBlueprint.graphLinks[i];
            bool matches = false;
            if (link.linkKind == pin.LinkKind)
            {
                if (pin.IsOutput == true && link.fromBlockId == pin.BlockId)
                {
                    matches = true;
                }
                else if (pin.IsOutput == false && link.toBlockId == pin.BlockId)
                {
                    matches = true;
                }
            }

            if (matches == true)
            {
                _workingBlueprint.graphLinks.RemoveAt(i);
                removed = removed + 1;
            }
        }

        CompileAndRefreshGraph();
        if (removed > 0)
        {
            SetStatus("Disconnected " + FormatCount(removed, "wire", "wires") + " from pin.");
        }
    }

    private bool ArePinsCompatible(BossGraphPinView a, BossGraphPinView b)
    {
        if (a == null || b == null || a == b)
        {
            return false;
        }
        if (a.BlockId == b.BlockId)
        {
            return false;
        }
        if (a.RulePhase != b.RulePhase)
        {
            return false;
        }
        if (a.LinkKind != b.LinkKind)
        {
            return false;
        }
        return a.IsOutput != b.IsOutput;
    }

    private void TryConnectPins(BossGraphPinView pinA, BossGraphPinView pinB)
    {
        if (pinA.RulePhase != pinB.RulePhase)
        {
            SetStatus("Connect blocks inside the same phase (Phase 1 or Phase 2).");
            return;
        }

        if (ArePinsCompatible(pinA, pinB) == false)
        {
            SetStatus("Incompatible pins: connect THEN to IF, or WITH to ATTACK.");
            return;
        }

        BossGraphPinView outputPin = pinB;
        BossGraphPinView inputPin = pinA;
        if (pinA.IsOutput == true)
        {
            outputPin = pinA;
            inputPin = pinB;
        }

        for (int i = _workingBlueprint.graphLinks.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData existing = _workingBlueprint.graphLinks[i];
            if (existing.linkKind == outputPin.LinkKind)
            {
                if (existing.fromBlockId == outputPin.BlockId && existing.toBlockId == inputPin.BlockId)
                {
                    SetStatus("Those blocks are already connected.");
                    return;
                }

                if (outputPin.LinkKind == BossGraphLinkKind.ActionToModifier)
                {
                    if (existing.fromBlockId == outputPin.BlockId || existing.toBlockId == inputPin.BlockId)
                    {
                        _workingBlueprint.graphLinks.RemoveAt(i);
                    }
                }
            }
        }

        BossGraphLinkData newLink = new BossGraphLinkData();
        newLink.fromBlockId = outputPin.BlockId;
        newLink.toBlockId = inputPin.BlockId;
        newLink.linkKind = outputPin.LinkKind;
        _workingBlueprint.graphLinks.Add(newLink);

        CompileAndRefreshGraph();
        if (outputPin.LinkKind == BossGraphLinkKind.ConditionToAction)
        {
            SetStatus("Connected Condition to Action. Your English boss rule is now active!");
        }
        else
        {
            SetStatus("Connected Modifier to Action.");
        }
    }

    private void CancelActiveWireConnection(string statusMessage)
    {
        _activeSourcePin = null;
        if (_layout != null)
        {
            if (_layout.BaseWireLayer != null)
            {
                _layout.BaseWireLayer.ClearPreviewWire();
            }
            if (_layout.EnrageWireLayer != null)
            {
                _layout.EnrageWireLayer.ClearPreviewWire();
            }
        }
        RefreshPinHighlights();
        if (string.IsNullOrEmpty(statusMessage) == false)
        {
            SetStatus(statusMessage);
        }
    }

    private void UpdatePreviewWire(Vector2 screenPos, Camera eventCamera)
    {
        if (_activeSourcePin == null)
        {
            return;
        }

        BossGraphWireLayer wireLayer = GetWireLayerForPhase(_activeSourcePin.RulePhase);
        RectTransform container = GetContainerForPhase(_activeSourcePin.RulePhase);
        if (wireLayer == null || container == null)
        {
            return;
        }

        RectTransform wireRect = wireLayer.rectTransform;
        Vector2 pinPos = _activeSourcePin.GetCenterInRect(wireRect);
        Vector2 cursorLocal;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(wireRect, screenPos, eventCamera, out cursorLocal) == false)
        {
            return;
        }

        Color previewColor = ResolveWireColor(_activeSourcePin.LinkKind, _activeSourcePin.RulePhase);
        if (_activeSourcePin.IsOutput == true)
        {
            wireLayer.SetPreviewWire(pinPos, cursorLocal, previewColor);
        }
        else
        {
            wireLayer.SetPreviewWire(cursorLocal, pinPos, previewColor);
        }
    }

    private BossGraphCompileResult CompileAndRefreshGraph()
    {
        BossGraphCompileResult result = BossGraphCompiler.Compile(_workingBlueprint, _presets);

        for (int i = 0; i < _blockViews.Count; i++)
        {
            BossGraphBlockView view = _blockViews[i];
            BossGraphBlockVisualState state;
            if (result.BlockStates.TryGetValue(view.BlockData.blockId, out state) == true)
            {
                view.ApplyCompiledState(state);
            }
        }

        UpdateThreatSummary();
        EnsureWorkspaceContentHeights();
        RefreshPinHighlights();
        if (_layout != null)
        {
            _layout.SetEmptyHintVisibility(
                CountBlocksInPhase(BossRulePhase.Always) == 0,
                CountBlocksInPhase(BossRulePhase.EnragedOnly) == 0
            );
        }

        MarkWiresDirty(2);
        return result;
    }

    private void EnsureWorkspaceContentHeights()
    {
        EnsureSinglePaneContentHeight(BossRulePhase.Always);
        EnsureSinglePaneContentHeight(BossRulePhase.EnragedOnly);
    }

    private void EnsureSinglePaneContentHeight(BossRulePhase phase)
    {
        RectTransform container = GetContainerForPhase(phase);
        if (container == null)
        {
            return;
        }

        float lowestY = -MinWorkspaceContentHeight + 220f;
        for (int i = 0; i < _workingBlueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData b = _workingBlueprint.graphBlocks[i];
            if (b != null && b.rulePhase == phase)
            {
                if (b.uiPosY < lowestY)
                {
                    lowestY = b.uiPosY;
                }
            }
        }

        float neededHeight = Mathf.Max(MinWorkspaceContentHeight, (-lowestY) + 240f);
        if (Mathf.Abs(container.sizeDelta.y - neededHeight) > 4f)
        {
            container.sizeDelta = new Vector2(0f, neededHeight);
        }
    }

    private void RebuildAllWires()
    {
        if (_layout == null || _workingBlueprint == null)
        {
            return;
        }

        if (_layout.BaseWireLayer != null)
        {
            _layout.BaseWireLayer.ClearWires();
        }
        if (_layout.EnrageWireLayer != null)
        {
            _layout.EnrageWireLayer.ClearWires();
        }

        for (int i = 0; i < _workingBlueprint.graphLinks.Count; i++)
        {
            BossGraphLinkData link = _workingBlueprint.graphLinks[i];
            BossGraphBlockView fromView;
            BossGraphBlockView toView;
            if (_blockViewById.TryGetValue(link.fromBlockId, out fromView) == false
                || _blockViewById.TryGetValue(link.toBlockId, out toView) == false)
            {
                continue;
            }

            if (fromView.OutputPin == null || toView.InputPin == null)
            {
                continue;
            }

            BossRulePhase phase = fromView.BlockData.rulePhase;
            RectTransform container = GetContainerForPhase(phase);
            BossGraphWireLayer wireLayer = GetWireLayerForPhase(phase);
            if (container == null || wireLayer == null)
            {
                continue;
            }

            RectTransform wireRect = wireLayer.rectTransform;
            Vector2 start = fromView.OutputPin.GetCenterInRect(wireRect);
            Vector2 end = toView.InputPin.GetCenterInRect(wireRect);
            wireLayer.AddWire(start, end, ResolveWireColor(link.linkKind, phase), 4.2f);
        }

        if (_layout.BaseWireLayer != null)
        {
            _layout.BaseWireLayer.CommitChanges();
        }
        if (_layout.EnrageWireLayer != null)
        {
            _layout.EnrageWireLayer.CommitChanges();
        }
    }

    private void RefreshPinHighlights()
    {
        for (int i = 0; i < _blockViews.Count; i++)
        {
            BossGraphBlockView view = _blockViews[i];
            UpdateSinglePinVisual(view.InputPin);
            UpdateSinglePinVisual(view.OutputPin);
        }
    }

    private void UpdateSinglePinVisual(BossGraphPinView pin)
    {
        if (pin == null)
        {
            return;
        }

        bool isSource = _activeSourcePin == pin;
        bool isValidTarget = _activeSourcePin != null && ArePinsCompatible(_activeSourcePin, pin) == true;
        bool isConnected = IsPinConnected(pin);
        pin.SetVisualState(isConnected, isValidTarget, isSource);
    }

    private bool IsPinConnected(BossGraphPinView pin)
    {
        for (int i = 0; i < _workingBlueprint.graphLinks.Count; i++)
        {
            BossGraphLinkData link = _workingBlueprint.graphLinks[i];
            if (link.linkKind != pin.LinkKind)
            {
                continue;
            }
            if (pin.IsOutput == true && link.fromBlockId == pin.BlockId)
            {
                return true;
            }
            if (pin.IsOutput == false && link.toBlockId == pin.BlockId)
            {
                return true;
            }
        }
        return false;
    }

    private void SpawnBlockView(BossGraphBlockData block)
    {
        RectTransform container = GetContainerForPhase(block.rulePhase);
        if (container == null)
        {
            return;
        }

        GameObject obj = new GameObject("Block_" + block.blockId);
        obj.transform.SetParent(container, false);

        BossGraphBlockView view = obj.AddComponent<BossGraphBlockView>();
        view.Initialize(block, _presets, container, _uiFont, _textures.WhiteSprite);

        view.OnBlockDataChanged += HandleBlockDataChanged;
        view.OnBlockMoved += HandleBlockMoved;
        view.OnBlockDeleteRequested += HandleBlockDeleteRequested;
        view.OnBlockRightClicked += HandleBlockRightClicked;

        BindPinEvents(view.InputPin);
        BindPinEvents(view.OutputPin);

        _blockViews.Add(view);
        _blockViewById[block.blockId] = view;
    }

    private void BindPinEvents(BossGraphPinView pin)
    {
        if (pin == null)
        {
            return;
        }
        pin.OnPinPointerDown += HandlePinPointerDown;
        pin.OnPinDrag += HandlePinDrag;
        pin.OnPinPointerUp += HandlePinPointerUp;
        pin.OnPinRightClicked += HandlePinRightClicked;
    }

    private void UnbindPinEvents(BossGraphPinView pin)
    {
        if (pin == null)
        {
            return;
        }
        pin.OnPinPointerDown -= HandlePinPointerDown;
        pin.OnPinDrag -= HandlePinDrag;
        pin.OnPinPointerUp -= HandlePinPointerUp;
        pin.OnPinRightClicked -= HandlePinRightClicked;
    }

    private void DestroyBlockView(BossGraphBlockView view)
    {
        if (view == null)
        {
            return;
        }

        view.OnBlockDataChanged -= HandleBlockDataChanged;
        view.OnBlockMoved -= HandleBlockMoved;
        view.OnBlockDeleteRequested -= HandleBlockDeleteRequested;
        view.OnBlockRightClicked -= HandleBlockRightClicked;
        UnbindPinEvents(view.InputPin);
        UnbindPinEvents(view.OutputPin);

        _blockViews.Remove(view);
        if (view.BlockData != null)
        {
            _blockViewById.Remove(view.BlockData.blockId);
        }
        Destroy(view.gameObject);
    }

    private void RebuildAllBlockViewsFromBlueprint()
    {
        for (int i = _blockViews.Count - 1; i >= 0; i--)
        {
            DestroyBlockView(_blockViews[i]);
        }

        for (int i = 0; i < _workingBlueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = _workingBlueprint.graphBlocks[i];
            if (block != null)
            {
                SpawnBlockView(block);
            }
        }
    }

    private int RemoveLinksTouchingBlock(string blockId)
    {
        int removed = 0;
        for (int i = _workingBlueprint.graphLinks.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData link = _workingBlueprint.graphLinks[i];
            if (link.fromBlockId == blockId || link.toBlockId == blockId)
            {
                _workingBlueprint.graphLinks.RemoveAt(i);
                removed = removed + 1;
            }
        }
        return removed;
    }

    private void HandleNameChanged(string newName) { _workingBlueprint.blueprintName = newName; }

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

        for (int i = 0; i < _blockViews.Count; i++)
        {
            _blockViews[i].ReclampToWorkspace();
        }
        MarkWiresDirty(2);
    }

    private void ReportEnrageStatus()
    {
        bool enrageEnabled = _workingBlueprint.enrageHealthRatio > 0.001f;
        int baseCap = _presets.GetBaseThreatBudgetCap(_workingBlueprint.enrageHealthRatio, _workingBlueprint.paceMode);
        int enrageCap = _presets.GetEnrageThreatBudgetCap(_workingBlueprint.enrageHealthRatio, _workingBlueprint.paceMode);

        if (enrageEnabled == false)
        {
            SetStatus("Enrage disabled: single moveset with a threat budget of " + baseCap.ToString() + " (Phase 2 blocks are hidden).");
            return;
        }

        int thresholdPct = Mathf.RoundToInt(_workingBlueprint.enrageHealthRatio * 100f);
        SetStatus(
            "Enrage at " + thresholdPct.ToString() + "% health. Budgets: Phase 1 " + baseCap.ToString()
            + ", Phase 2 " + enrageCap.ToString() + " (Bonus: +" + _workingBlueprint.enrageThreatCost.ToString() + " Phase 2 threat)."
        );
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
            string prefix = "Threat: ";
            if (enrageEnabled == true)
            {
                prefix = "Phase 1: ";
            }
            _layout.BaseThreatText.text = prefix + baseThreat.ToString() + " / " + baseCap.ToString();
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

    private void LoadPendingBlueprintIfAny()
    {
        BossSession session = BossSession.Instance;
        BossBlueprintData pending = null;
        if (session != null)
        {
            pending = session.ConsumePendingEditBlueprint();
        }

        if (pending == null)
        {
            SyncToolbarDropdownsFromBlueprint();
            SetStatus("Right-click anywhere on the workspace (or click '+ Insert Block') to insert Condition, Action, and Modifier blocks.");
            return;
        }

        _workingBlueprint = pending;
        if (_layout.NameInputField != null)
        {
            _layout.NameInputField.text = _workingBlueprint.blueprintName;
        }

        SyncToolbarDropdownsFromBlueprint();
        _nextBlockNumber = BossGraphCompiler.EnsureGraphPopulated(_workingBlueprint, _presets);
        RebuildAllBlockViewsFromBlueprint();
        SetStatus("Editing " + _workingBlueprint.blueprintName + " (" + FormatCount(_workingBlueprint.graphBlocks.Count, "block", "blocks") + " loaded).");
    }

    private void SyncToolbarDropdownsFromBlueprint()
    {
        _layout.EnrageThresholdDropdown.SetValueWithoutNotify(_presets.GetEnrageThresholdIndex(_workingBlueprint.enrageHealthRatio));
        _layout.EnrageThresholdDropdown.RefreshShownValue();

        _layout.EnrageModifierDropdown.SetValueWithoutNotify((int)_workingBlueprint.enrageModifier);
        _layout.EnrageModifierDropdown.RefreshShownValue();
        _layout.EnrageModifierDropdown.interactable = _workingBlueprint.enrageHealthRatio > 0.001f;

        _layout.HealPunishDropdown.SetValueWithoutNotify((int)_workingBlueprint.healPunishMode);
        _layout.HealPunishDropdown.RefreshShownValue();

        _layout.PaceDropdown.SetValueWithoutNotify(_presets.GetPaceIndex(_workingBlueprint.paceMode));
        _layout.PaceDropdown.RefreshShownValue();
    }

    private BossBlueprintData CreateEmptyBlueprint()
    {
        BossBlueprintData data = new BossBlueprintData();
        data.blueprintName = defaultBlueprintName;
        data.enrageHealthRatio = 0.5f;
        data.paceMode = BossPaceMode.Normal;
        data.maxThreatBudget = _presets.GetBaseThreatBudgetCap(data.enrageHealthRatio, data.paceMode);
        data.maxEnrageThreatBudget = _presets.GetEnrageThreatBudgetCap(data.enrageHealthRatio, data.paceMode);
        return data;
    }

    private void SyncBlueprintNameFromInput()
    {
        if (_layout != null && _layout.NameInputField != null)
        {
            _workingBlueprint.blueprintName = _layout.NameInputField.text;
        }
    }

    private RectTransform GetContainerForPhase(BossRulePhase phase)
    {
        if (phase == BossRulePhase.EnragedOnly && _layout.EnrageNodesContainerRect != null)
        {
            return _layout.EnrageNodesContainerRect;
        }
        return _layout.BaseNodesContainerRect;
    }

    private BossGraphWireLayer GetWireLayerForPhase(BossRulePhase phase)
    {
        if (phase == BossRulePhase.EnragedOnly && _layout.EnrageWireLayer != null)
        {
            return _layout.EnrageWireLayer;
        }
        return _layout.BaseWireLayer;
    }

    private Color ResolveWireColor(BossGraphLinkKind kind, BossRulePhase phase)
    {
        if (kind == BossGraphLinkKind.ActionToModifier)
        {
            return new Color(0.98f, 0.78f, 0.28f, 0.96f);
        }
        if (phase == BossRulePhase.EnragedOnly)
        {
            return new Color(0.98f, 0.36f, 0.48f, 0.96f);
        }
        return new Color(0.34f, 0.86f, 0.98f, 0.96f);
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

    private int CountBlocksInPhase(BossRulePhase phase)
    {
        int count = 0;
        for (int i = 0; i < _workingBlueprint.graphBlocks.Count; i++)
        {
            if (_workingBlueprint.graphBlocks[i] != null && _workingBlueprint.graphBlocks[i].rulePhase == phase)
            {
                count = count + 1;
            }
        }
        return count;
    }

    private void MarkWiresDirty(int extraFrames)
    {
        _wiresDirty = true;
        if (extraFrames > _wireRefreshFramesRemaining)
        {
            _wireRefreshFramesRemaining = extraFrames;
        }
    }

    private void SetStatus(string message)
    {
        if (_layout != null && _layout.StatusText != null)
        {
            _layout.StatusText.text = message;
        }
    }

    private string FormatCount(int count, string singular, string plural)
    {
        if (count == 1)
        {
            return "1 " + singular;
        }
        return count.ToString() + " " + plural;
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
        gridImage.uvRect = new Rect(0f, 0f, rect.width / GridTilePixelSize, rect.height / GridTilePixelSize);
    }
}
