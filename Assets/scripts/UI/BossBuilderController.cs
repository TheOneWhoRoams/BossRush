using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class BossBuilderController : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string combatSceneName = "SampleScene";

    [Header("Defaults")]
    [SerializeField] private string defaultBlueprintName = "My Boss";
#pragma warning disable CS0414
    [SerializeField] private int defaultMaxThreatBudget = 100;
#pragma warning restore CS0414

    private BossRulePresets _presets;
    private BossBlueprintStorage _storage;
    private Font _uiFont;
    private BlueprintTextures _textures;
    private BossBuilderLayout _layout;
    private BossGraphContextMenu _contextMenu;

    private BossBuilderGraphSession _session;
    private BossBuilderWireController _wireController;
    private BossBuilderSettingsHandler _settingsHandler;
    private BossBuilderCrossPaneDragHelper _crossPaneDragHelper;
    private BossBuilderUnsavedModal _unsavedModal;
    private string _lastStatusMessage = "";

    public BossBuilderCrossPaneDragHelper CrossPaneDragHelper { get { return _crossPaneDragHelper; } }
    public BossBuilderGraphSession GraphSession { get { return _session; } }
    public BossBuilderUnsavedModal UnsavedModal { get { return _unsavedModal; } }
    public BossBuilderLayout Layout { get { return _layout; } }
    public bool HasUnsavedChanges { get { if (_settingsHandler == null) { return false; } return _settingsHandler.HasUnsavedChanges(); } }

    private void Awake()
    {
        _presets = new BossRulePresets();
        if (BossSession.Instance != null) { _presets.SetActiveArchetype(BossSession.Instance.SelectedArchetype); }
        _storage = new BossBlueprintStorage();
        BossBlueprintData initialBlueprint = BossBuilderSettingsHandler.CreateEmptyBlueprint(_presets, defaultBlueprintName);
        _uiFont = UiSkinService.GetBodyFont();

        _textures = new BlueprintTextures();
        _textures.InitializeBuilderTextures();

        ProceduralUiFactory ui = new ProceduralUiFactory(_uiFont, _textures.WhiteSprite);
        ProceduralUiDropdownBuilder dropdownBuilder = new ProceduralUiDropdownBuilder(_uiFont, _textures.WhiteSprite);
        ProceduralUiFactory.EnsureEventSystem();

        _layout = new BossBuilderLayout();
        _layout.Build(transform, ui, dropdownBuilder, _textures, _presets, initialBlueprint, defaultBlueprintName);

        _contextMenu = new BossGraphContextMenu(ui);
        _contextMenu.Build(_layout.CanvasRect);

        _session = new BossBuilderGraphSession(_presets, _layout, initialBlueprint, _uiFont, _textures.WhiteSprite);
        _wireController = new BossBuilderWireController(_layout, _session, CompileAndRefreshGraphVoid, SetStatus);
        _crossPaneDragHelper = new BossBuilderCrossPaneDragHelper(_layout, _session, CompileAndRefreshGraphVoid, SetStatus);
        _crossPaneDragHelper.BuildOverlays(ui);
        _session.BindCrossPaneDragHelper(_crossPaneDragHelper);
        _settingsHandler = new BossBuilderSettingsHandler(_presets, _storage, _layout, _session, ApplySplitModeAndBounds, SetStatus);
        _session.BindHandlers(_wireController, HandleBlockDataChanged, HandleBlockMoved, HandleBlockDeleteRequested, HandleBlockRightClicked);

        _unsavedModal = new BossBuilderUnsavedModal();
        _unsavedModal.Build(_layout.CanvasRect, ui, HandleUnsavedSaveAndLeave, HandleUnsavedDiscard);

        BindEvents();
        Canvas.ForceUpdateCanvases();
        _settingsHandler.LoadPendingBlueprintIfAny();
        ApplySplitModeAndBounds();
        CompileAndRefreshGraph();
        _settingsHandler.CaptureCleanSnapshot();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _settingsHandler.UpdateGridTiling();
        _wireController.MarkWiresDirty(2);
    }

    private void Update()
    {
        if (_settingsHandler != null) { _settingsHandler.UpdateGridTiling(); }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
        {
            if (_unsavedModal != null && _unsavedModal.IsOpen == true) { _unsavedModal.Close(); return; }
            if (_contextMenu != null && _contextMenu.IsOpen == true) { _contextMenu.Close(); }
            if (_wireController != null && _wireController.HasActiveSourcePin == true)
            {
                _wireController.CancelActiveWireConnection("Wire connection cancelled.");
            }
        }

        if (_wireController != null && _wireController.HasActiveSourcePin == true)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null) { _wireController.UpdatePreviewWire(mouse.position.ReadValue(), null); }
        }

        if (_layout != null && _layout.TooltipOverlay != null)
        {
            bool suppressTooltip = (_unsavedModal != null && _unsavedModal.IsOpen == true)
                || (_contextMenu != null && _contextMenu.IsOpen == true)
                || (_wireController != null && _wireController.HasActiveSourcePin == true)
                || (_crossPaneDragHelper != null && _crossPaneDragHelper.IsDraggingAcrossPanes == true);
            _layout.TooltipOverlay.Tick(Time.unscaledDeltaTime, suppressTooltip);
        }
    }

    private void LateUpdate()
    {
        if (_wireController != null) { _wireController.FlushWiresIfDirty(); }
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

        if (_unsavedModal != null) { _unsavedModal.Dispose(); _unsavedModal = null; }
        if (_textures != null)
        {
            _textures.Dispose();
            _textures = null;
        }
    }

    public void HandleBackClicked()
    {
        UiAudioService.PlayClick();
        _wireController.CancelActiveWireConnection("");
        if (_settingsHandler != null && _settingsHandler.HasUnsavedChanges() == true && _unsavedModal != null)
        {
            _unsavedModal.Open("Your boss blueprint has unsaved edits. Save before returning to the Main Menu?");
            return;
        }
        LoadMainMenuScene();
    }

    public void HandleInsertButtonClicked()
    {
        UiAudioService.PlayClick();
        if (_layout != null && _layout.TooltipOverlay != null) { _layout.TooltipOverlay.Hide(); }
        _wireController.CancelActiveWireConnection("");
        if (_contextMenu == null || _layout == null || _layout.AddNodeButton == null) { return; }

        BossRulePhase targetPhase = _session.LastActivePhase;
        if (_session.WorkingBlueprint.enrageHealthRatio <= 0.001f) { targetPhase = BossRulePhase.Always; }

        RectTransform buttonRect = _layout.AddNodeButton.GetComponent<RectTransform>();
        Vector3 worldBottomLeft = buttonRect.TransformPoint(new Vector3(buttonRect.rect.xMin, buttonRect.rect.yMin - 4f, 0f));
        Vector2 screenPos = new Vector2(worldBottomLeft.x, worldBottomLeft.y);
        Vector2 spawnOffset = new Vector2(0f, -150f - ((_session.BlockViews.Count % 4) * 70f));
        _contextMenu.OpenForWorkspace(targetPhase, spawnOffset, screenPos, null);
    }

    public void HandleMirrorToEnrageClicked()
    {
        _wireController.CancelActiveWireConnection("");
        if (_settingsHandler.TryMirrorPhase1ToPhase2() == true) { CompileAndRefreshGraph(); }
    }

    public void HandleSaveClicked()
    {
        _wireController.CancelActiveWireConnection("");
        _settingsHandler.SyncBlueprintNameFromInput();
        _settingsHandler.SaveBlueprint(CompileAndRefreshGraph());
    }

    public void HandleSaveAndFightClicked()
    {
        _wireController.CancelActiveWireConnection("");
        _settingsHandler.SyncBlueprintNameFromInput();
        _settingsHandler.SaveAndEnterCombat(CompileAndRefreshGraph(), combatSceneName);
    }

    private void HandleUnsavedSaveAndLeave()
    {
        _settingsHandler.SyncBlueprintNameFromInput();
        if (_settingsHandler.SaveBlueprint(CompileAndRefreshGraph()) == true) { LoadMainMenuScene(); }
    }

    private void HandleUnsavedDiscard() { LoadMainMenuScene(); }
    private void LoadMainMenuScene() { if (string.IsNullOrEmpty(mainMenuSceneName) == false) { SceneManager.LoadScene(mainMenuSceneName); } }

    public void HandleCopyJsonClicked()
    {
        _wireController.CancelActiveWireConnection("");
        _settingsHandler.SyncBlueprintNameFromInput();
        CompileAndRefreshGraph();
        _settingsHandler.CopyBlueprintCode();
    }

    private void BindEvents()
    {
        _layout.BaseSurfaceTarget.OnSurfaceClicked += HandleBaseSurfaceLeftClicked;
        _layout.BaseSurfaceTarget.OnSurfaceRightClicked += HandleBaseSurfaceRightClicked;
        _layout.EnrageSurfaceTarget.OnSurfaceClicked += HandleEnrageSurfaceLeftClicked;
        _layout.EnrageSurfaceTarget.OnSurfaceRightClicked += HandleEnrageSurfaceRightClicked;

        _layout.BackButton.onClick.AddListener(HandleBackClicked);
        _layout.NameInputField.onValueChanged.AddListener(_settingsHandler.HandleNameChanged);
        _layout.AddNodeButton.onClick.AddListener(HandleInsertButtonClicked);
        _layout.EnrageThresholdDropdown.onValueChanged.AddListener(_settingsHandler.HandleEnrageThresholdChanged);
        _layout.EnrageModifierDropdown.onValueChanged.AddListener(_settingsHandler.HandleEnrageModifierChanged);
        _layout.MirrorToEnrageButton.onClick.AddListener(HandleMirrorToEnrageClicked);
        _layout.HealPunishDropdown.onValueChanged.AddListener(_settingsHandler.HandleHealPunishChanged);
        _layout.PaceDropdown.onValueChanged.AddListener(_settingsHandler.HandlePaceChanged);
        _layout.CopyJsonButton.onClick.AddListener(HandleCopyJsonClicked);
        _layout.SaveButton.onClick.AddListener(HandleSaveClicked);
        if (_layout.SaveAndFightButton != null) { _layout.SaveAndFightButton.onClick.AddListener(HandleSaveAndFightClicked); }

        _contextMenu.OnInsertBlockRequested += HandleInsertBlockRequested;
        _contextMenu.OnInsertFightStartTriggerRequested += HandleInsertFightStartTriggerRequested;
        _contextMenu.OnInsertEnrageTriggerRequested += HandleInsertEnrageTriggerRequested;
        _contextMenu.OnTidyLayoutRequested += HandleTidyLayoutRequested;
        _contextMenu.OnDuplicateBlockRequested += HandleDuplicateBlockRequested;
        _contextMenu.OnDisconnectBlockRequested += HandleDisconnectBlockRequested;
        _contextMenu.OnDeleteBlockRequested += HandleDeleteBlockById;
    }

    private void HandleBaseSurfaceLeftClicked(Vector2 localPoint)
    {
        _session.LastActivePhase = BossRulePhase.Always;
        if (_wireController.HasActiveSourcePin == true) { _wireController.CancelActiveWireConnection("Wire connection cancelled."); }
    }

    private void HandleEnrageSurfaceLeftClicked(Vector2 localPoint)
    {
        _session.LastActivePhase = BossRulePhase.EnragedOnly;
        if (_wireController.HasActiveSourcePin == true) { _wireController.CancelActiveWireConnection("Wire connection cancelled."); }
    }

    private void HandleBaseSurfaceRightClicked(Vector2 localPoint, Vector2 screenPos, Camera eventCamera)
    {
        if (_layout != null && _layout.TooltipOverlay != null) { _layout.TooltipOverlay.Hide(); }
        _session.LastActivePhase = BossRulePhase.Always;
        _wireController.CancelActiveWireConnection("");
        _contextMenu.OpenForWorkspace(BossRulePhase.Always, localPoint, screenPos, eventCamera);
    }

    private void HandleEnrageSurfaceRightClicked(Vector2 localPoint, Vector2 screenPos, Camera eventCamera)
    {
        if (_session.WorkingBlueprint.enrageHealthRatio <= 0.001f) { return; }
        if (_layout != null && _layout.TooltipOverlay != null) { _layout.TooltipOverlay.Hide(); }
        _session.LastActivePhase = BossRulePhase.EnragedOnly;
        _wireController.CancelActiveWireConnection("");
        _contextMenu.OpenForWorkspace(BossRulePhase.EnragedOnly, localPoint, screenPos, eventCamera);
    }

    private void HandleInsertBlockRequested(BossRulePhase phase, BossGraphBlockType blockType, Vector2 localPos)
    {
        _session.InsertBlock(phase, blockType, localPos);
        CompileAndRefreshGraph();
        UiAudioService.PlayClick();
        string article = "a ";
        if (blockType == BossGraphBlockType.Action) { article = "an "; }
        SetStatus("Inserted " + article + blockType.ToString() + " block. Drag or click pins to connect blocks into a complete English rule.");
    }

    private void HandleInsertFightStartTriggerRequested(Vector2 localPos)
    {
        _session.InsertFightStartTrigger(localPos);
        CompileAndRefreshGraph();
        UiAudioService.PlayClick();
        SetStatus("Inserted an On Fight Start trigger. Connect THEN to an Action block to pick the boss's opening attack.");
    }

    private void HandleInsertEnrageTriggerRequested(Vector2 localPos)
    {
        _session.InsertEnrageTrigger(localPos);
        CompileAndRefreshGraph();
        UiAudioService.PlayClick();
        SetStatus("Inserted an On Enrage trigger. Connect THEN to an Action block to pick the boss's Phase 2 opening attack.");
    }

    private void HandleTidyLayoutRequested(BossRulePhase phase)
    {
        _session.TidyPhaseLayout(phase);
        CompileAndRefreshGraph();
        UiAudioService.PlayClick();
        SetStatus("Tidied the workspace layout.");
    }

    private void HandleDuplicateBlockRequested(string blockId)
    {
        if (_session.DuplicateBlock(blockId) == true)
        {
            CompileAndRefreshGraph();
            UiAudioService.PlayClick();
            SetStatus("Duplicated block.");
        }
    }

    private void HandleDisconnectBlockRequested(string blockId)
    {
        int removed = _wireController.RemoveLinksTouchingBlock(blockId);
        CompileAndRefreshGraph();
        SetStatus("Disconnected " + BossBuilderSettingsHandler.FormatCount(removed, "wire", "wires") + ".");
    }

    private void HandleDeleteBlockById(string blockId)
    {
        BossGraphBlockView view;
        if (_session.TryGetBlockView(blockId, out view) == true && view != null) { HandleBlockDeleteRequested(view); }
    }

    private void HandleBlockDeleteRequested(BossGraphBlockView view)
    {
        if (view == null || view.BlockData == null) { return; }

        _wireController.CancelActiveWireConnection("");
        _wireController.RemoveLinksTouchingBlock(view.BlockData.blockId);
        _session.WorkingBlueprint.graphBlocks.Remove(view.BlockData);
        _session.DestroyBlockView(view);
        CompileAndRefreshGraph();
        UiAudioService.PlayClick();
        SetStatus("Deleted block.");
    }

    private void HandleBlockRightClicked(BossGraphBlockView view, Vector2 screenPos, Camera eventCamera)
    {
        if (view == null || view.BlockData == null) { return; }
        _wireController.CancelActiveWireConnection("");
        _contextMenu.OpenForBlock(view.BlockData.blockId, view.BlockData.rulePhase, screenPos, eventCamera);
    }

    private void HandleBlockDataChanged(BossGraphBlockView view) { CompileAndRefreshGraph(); }
    private void HandleBlockMoved(BossGraphBlockView view) { CompileAndRefreshGraph(); }
    private void CompileAndRefreshGraphVoid() { CompileAndRefreshGraph(); }

    private BossGraphCompileResult CompileAndRefreshGraph()
    {
        BossGraphCompileResult result = BossGraphCompiler.Compile(_session.WorkingBlueprint, _presets);
        _session.ApplyCompiledStates(result);
        _settingsHandler.UpdateThreatSummary();
        _session.EnsureWorkspaceContentHeights();
        _wireController.RefreshPinHighlights();

        if (_layout != null)
        {
            _layout.SetEmptyHintVisibility(
                _session.CountBlocksInPhase(BossRulePhase.Always) == 0,
                _session.CountBlocksInPhase(BossRulePhase.EnragedOnly) == 0
            );
        }

        _wireController.MarkWiresDirty(2);
        return result;
    }

    private void ApplySplitModeAndBounds()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        bool enrageEnabled = blueprint.enrageHealthRatio > 0.001f;
        if (_layout != null)
        {
            _layout.SetSplitMode(enrageEnabled, blueprint.enrageHealthRatio);
            if (_layout.EnrageModifierDropdown != null) { _layout.EnrageModifierDropdown.interactable = enrageEnabled; }
        }

        Canvas.ForceUpdateCanvases();
        _settingsHandler.InvalidateGridTilingCache();
        _settingsHandler.UpdateGridTiling();
        _session.ReclampAllBlocks();
        _wireController.MarkWiresDirty(2);
    }

    private void SetStatus(string message)
    {
        if (_layout != null && _layout.StatusText != null && _lastStatusMessage != message)
        {
            _lastStatusMessage = message;
            _layout.StatusText.text = message;
        }
    }
}
