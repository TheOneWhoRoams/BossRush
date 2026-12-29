using System;
using System.Collections.Generic;
using UnityEngine;

public class BossBuilderGraphSession
{
    private const float MinWorkspaceContentHeight = 1600f;

    private readonly BossRulePresets _presets;
    private readonly BossBuilderLayout _layout;
    private readonly Font _uiFont;
    private readonly Sprite _whiteSprite;

    private readonly List<BossGraphBlockView> _blockViews = new List<BossGraphBlockView>();
    private readonly Dictionary<string, BossGraphBlockView> _blockViewById = new Dictionary<string, BossGraphBlockView>();

    private BossBlueprintData _workingBlueprint;
    private BossBuilderWireController _wireController;
    private BossBuilderCrossPaneDragHelper _crossPaneDragHelper;
    private Action<BossGraphBlockView> _onBlockDataChanged;
    private Action<BossGraphBlockView> _onBlockMoved;
    private Action<BossGraphBlockView> _onBlockDeleteRequested;
    private Action<BossGraphBlockView, Vector2, Camera> _onBlockRightClicked;

    private int _nextBlockNumber = 1;
    private BossRulePhase _lastActivePhase = BossRulePhase.Always;

    public BossBlueprintData WorkingBlueprint
    {
        get { return _workingBlueprint; }
        set { _workingBlueprint = value; }
    }

    public List<BossGraphBlockView> BlockViews
    {
        get { return _blockViews; }
    }

    public int NextBlockNumber
    {
        get { return _nextBlockNumber; }
        set { _nextBlockNumber = value; }
    }

    public BossRulePhase LastActivePhase
    {
        get { return _lastActivePhase; }
        set { _lastActivePhase = value; }
    }

    public BossBuilderGraphSession(
        BossRulePresets presets,
        BossBuilderLayout layout,
        BossBlueprintData initialBlueprint,
        Font uiFont,
        Sprite whiteSprite)
    {
        _presets = presets;
        _layout = layout;
        _workingBlueprint = initialBlueprint;
        _uiFont = uiFont;
        _whiteSprite = whiteSprite;
    }

    public void BindHandlers(
        BossBuilderWireController wireController,
        Action<BossGraphBlockView> onBlockDataChanged,
        Action<BossGraphBlockView> onBlockMoved,
        Action<BossGraphBlockView> onBlockDeleteRequested,
        Action<BossGraphBlockView, Vector2, Camera> onBlockRightClicked)
    {
        _wireController = wireController;
        _onBlockDataChanged = onBlockDataChanged;
        _onBlockMoved = onBlockMoved;
        _onBlockDeleteRequested = onBlockDeleteRequested;
        _onBlockRightClicked = onBlockRightClicked;
    }

    public void BindCrossPaneDragHelper(BossBuilderCrossPaneDragHelper dragHelper)
    {
        _crossPaneDragHelper = dragHelper;
    }

    public BossGraphBlockView RespawnBlockView(BossGraphBlockData block)
    {
        if (block == null)
        {
            return null;
        }

        BossGraphBlockView existingView;
        if (_blockViewById.TryGetValue(block.blockId, out existingView) == true && existingView != null)
        {
            DestroyBlockView(existingView);
        }

        SpawnBlockView(block);
        BossGraphBlockView respawned;
        _blockViewById.TryGetValue(block.blockId, out respawned);
        return respawned;
    }

    public bool TryGetBlockView(string blockId, out BossGraphBlockView view)
    {
        return _blockViewById.TryGetValue(blockId, out view);
    }

    public RectTransform GetContainerForPhase(BossRulePhase phase)
    {
        if (phase == BossRulePhase.EnragedOnly && _layout.EnrageNodesContainerRect != null)
        {
            return _layout.EnrageNodesContainerRect;
        }
        return _layout.BaseNodesContainerRect;
    }

    public BossGraphWireLayer GetWireLayerForPhase(BossRulePhase phase)
    {
        if (phase == BossRulePhase.EnragedOnly && _layout.EnrageWireLayer != null)
        {
            return _layout.EnrageWireLayer;
        }
        return _layout.BaseWireLayer;
    }

    public int CountBlocksInPhase(BossRulePhase phase)
    {
        int count = 0;
        if (_workingBlueprint == null) { return 0; }

        for (int i = 0; i < _workingBlueprint.graphBlocks.Count; i++)
        {
            if (_workingBlueprint.graphBlocks[i] != null && _workingBlueprint.graphBlocks[i].rulePhase == phase)
            {
                count = count + 1;
            }
        }
        return count;
    }

    public BossGraphBlockData InsertBlock(BossRulePhase phase, BossGraphBlockType blockType, Vector2 localPos)
    {
        _lastActivePhase = phase;
        string blockId = AllocateBlockId();
        BossGraphBlockData block = BossGraphCompiler.CreateDefaultBlock(blockId, blockType, phase, localPos.x, localPos.y, _presets);
        _workingBlueprint.graphBlocks.Add(block);
        SpawnBlockView(block);
        return block;
    }

    public BossGraphBlockData InsertFightStartTrigger(Vector2 localPos)
    {
        _lastActivePhase = BossRulePhase.Always;
        string blockId = AllocateBlockId();
        BossGraphBlockData block = BossGraphCompiler.CreateDefaultBlock(
            blockId,
            BossGraphBlockType.Condition,
            BossRulePhase.Always,
            localPos.x,
            localPos.y,
            _presets
        );
        block.conditionType = BossConditionType.OnFightStart;
        _workingBlueprint.graphBlocks.Add(block);
        SpawnBlockView(block);
        return block;
    }

    public BossGraphBlockData InsertEnrageTrigger(Vector2 localPos)
    {
        _lastActivePhase = BossRulePhase.EnragedOnly;
        string blockId = AllocateBlockId();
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
        return block;
    }

    public bool DuplicateBlock(string blockId)
    {
        BossGraphBlockView sourceView;
        if (_blockViewById.TryGetValue(blockId, out sourceView) == false || sourceView == null)
        {
            return false;
        }

        string newId = AllocateBlockId();
        BossGraphBlockData copy = BossGraphCompiler.CloneBlock(sourceView.BlockData, newId, sourceView.BlockData.rulePhase, 28f, -34f);
        _workingBlueprint.graphBlocks.Add(copy);
        SpawnBlockView(copy);
        return true;
    }

    public void TidyPhaseLayout(BossRulePhase phase)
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
    }

    public void MirrorPhase1ToPhase2()
    {
        _nextBlockNumber = BossGraphCompiler.ClonePhase1ToPhase2(_workingBlueprint, _nextBlockNumber);
        RebuildAllBlockViewsFromBlueprint();
    }

    public void ReclampAllBlocks()
    {
        for (int i = 0; i < _blockViews.Count; i++)
        {
            _blockViews[i].ReclampToWorkspace();
        }
    }

    public void ApplyCompiledStates(BossGraphCompileResult result)
    {
        for (int i = 0; i < _blockViews.Count; i++)
        {
            BossGraphBlockView view = _blockViews[i];
            BossGraphBlockVisualState state;
            if (result.BlockStates.TryGetValue(view.BlockData.blockId, out state) == true)
            {
                view.ApplyCompiledState(state);
            }
        }
    }

    public void EnsureWorkspaceContentHeights()
    {
        EnsureSinglePaneContentHeight(BossRulePhase.Always);
        EnsureSinglePaneContentHeight(BossRulePhase.EnragedOnly);
    }

    public void RebuildAllBlockViewsFromBlueprint()
    {
        for (int i = _blockViews.Count - 1; i >= 0; i--)
        {
            DestroyBlockView(_blockViews[i]);
        }

        if (_workingBlueprint == null) { return; }

        for (int i = 0; i < _workingBlueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = _workingBlueprint.graphBlocks[i];
            if (block != null)
            {
                SpawnBlockView(block);
            }
        }
    }

    public void DestroyBlockView(BossGraphBlockView view)
    {
        if (view == null)
        {
            return;
        }

        if (_onBlockDataChanged != null) { view.OnBlockDataChanged -= _onBlockDataChanged; }
        if (_onBlockMoved != null) { view.OnBlockMoved -= _onBlockMoved; }
        if (_onBlockDeleteRequested != null) { view.OnBlockDeleteRequested -= _onBlockDeleteRequested; }
        if (_onBlockRightClicked != null) { view.OnBlockRightClicked -= _onBlockRightClicked; }

        if (_crossPaneDragHelper != null)
        {
            view.OnBlockDragStarted -= _crossPaneDragHelper.HandleDragStarted;
            view.OnBlockDragged -= _crossPaneDragHelper.HandleDragged;
            view.OnBlockDragEnded -= _crossPaneDragHelper.HandleDragEnded;
        }

        if (_wireController != null)
        {
            _wireController.UnbindPinEvents(view.InputPin);
            _wireController.UnbindPinEvents(view.OutputPin);
        }

        _blockViews.Remove(view);
        if (view.BlockData != null)
        {
            _blockViewById.Remove(view.BlockData.blockId);
        }
        UnityEngine.Object.Destroy(view.gameObject);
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
        view.Initialize(block, _presets, container, _uiFont, _whiteSprite, _layout.TooltipOverlay);

        if (_onBlockDataChanged != null) { view.OnBlockDataChanged += _onBlockDataChanged; }
        if (_onBlockMoved != null) { view.OnBlockMoved += _onBlockMoved; }
        if (_onBlockDeleteRequested != null) { view.OnBlockDeleteRequested += _onBlockDeleteRequested; }
        if (_onBlockRightClicked != null) { view.OnBlockRightClicked += _onBlockRightClicked; }

        if (_crossPaneDragHelper != null)
        {
            view.OnBlockDragStarted += _crossPaneDragHelper.HandleDragStarted;
            view.OnBlockDragged += _crossPaneDragHelper.HandleDragged;
            view.OnBlockDragEnded += _crossPaneDragHelper.HandleDragEnded;
        }

        if (_wireController != null)
        {
            _wireController.BindPinEvents(view.InputPin);
            _wireController.BindPinEvents(view.OutputPin);
        }

        _blockViews.Add(view);
        _blockViewById[block.blockId] = view;
    }

    private void EnsureSinglePaneContentHeight(BossRulePhase phase)
    {
        RectTransform container = GetContainerForPhase(phase);
        if (container == null || _workingBlueprint == null)
        {
            return;
        }

        float lowestY = -MinWorkspaceContentHeight + 220f;
        for (int i = 0; i < _workingBlueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = _workingBlueprint.graphBlocks[i];
            if (block != null && block.rulePhase == phase && block.uiPosY < lowestY)
            {
                lowestY = block.uiPosY;
            }
        }

        float neededHeight = Mathf.Max(MinWorkspaceContentHeight, (-lowestY) + 240f);
        if (Mathf.Abs(container.sizeDelta.y - neededHeight) > 4f)
        {
            container.sizeDelta = new Vector2(0f, neededHeight);
        }
    }

    private string AllocateBlockId()
    {
        string blockId = "block_" + _nextBlockNumber.ToString();
        _nextBlockNumber = _nextBlockNumber + 1;
        return blockId;
    }
}
