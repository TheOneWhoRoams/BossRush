using System;
using System.Collections.Generic;
using UnityEngine;

public class BossBuilderCrossPaneDragHelper
{
    private readonly BossBuilderLayout _layout;
    private readonly BossBuilderGraphSession _session;
    private readonly Action _compileAndRefreshCallback;
    private readonly Action<string> _setStatusCallback;

    private RectTransform _dragOverlayRect;
    private GameObject _baseDropHighlight;
    private GameObject _enrageDropHighlight;

    private BossGraphBlockView _activeView;
    private BossRulePhase _originalPhase;
    private Vector2 _originalWorkspacePos;
    private Vector2 _overlayDragOffset;
    private bool _isSplitDragging;
    private bool _hasHoverTarget;
    private BossRulePhase _hoveredTargetPhase;

    public bool IsDraggingAcrossPanes
    {
        get { return _isSplitDragging; }
    }

    public BossBuilderCrossPaneDragHelper(
        BossBuilderLayout layout,
        BossBuilderGraphSession session,
        Action compileAndRefreshCallback,
        Action<string> setStatusCallback)
    {
        _layout = layout;
        _session = session;
        _compileAndRefreshCallback = compileAndRefreshCallback;
        _setStatusCallback = setStatusCallback;
    }

    public void BuildOverlays(ProceduralUiFactory ui)
    {
        if (_layout == null || _layout.CanvasRect == null || ui == null)
        {
            return;
        }

        GameObject overlayObj = new GameObject("CrossPaneDragOverlay");
        overlayObj.transform.SetParent(_layout.CanvasRect, false);
        _dragOverlayRect = overlayObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(_dragOverlayRect);

        if (_layout.BaseWorkspaceRect != null)
        {
            _baseDropHighlight = BuildDropHighlight(
                "Phase1DropHighlight",
                _layout.BaseWorkspaceRect,
                ui,
                new Color(0.24f, 0.62f, 0.96f, 0.14f),
                new Color(0.42f, 0.80f, 1.0f, 0.92f)
            );
        }

        if (_layout.EnrageWorkspaceRect != null)
        {
            _enrageDropHighlight = BuildDropHighlight(
                "Phase2DropHighlight",
                _layout.EnrageWorkspaceRect,
                ui,
                new Color(0.92f, 0.22f, 0.36f, 0.14f),
                new Color(1.0f, 0.42f, 0.54f, 0.92f)
            );
        }
    }

    public void HandleDragStarted(BossGraphBlockView view, Vector2 screenPos, Camera eventCamera)
    {
        if (view == null || view.BlockData == null || _session == null || _layout == null)
        {
            return;
        }

        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (blueprint == null || blueprint.enrageHealthRatio <= 0.001f || _dragOverlayRect == null)
        {
            _isSplitDragging = false;
            return;
        }

        RectTransform blockRect = view.GetComponent<RectTransform>();
        if (blockRect == null)
        {
            return;
        }

        _activeView = view;
        _originalPhase = view.BlockData.rulePhase;
        _originalWorkspacePos = new Vector2(view.BlockData.uiPosX, view.BlockData.uiPosY);
        _hasHoverTarget = false;

        _dragOverlayRect.SetAsLastSibling();
        view.transform.SetParent(_dragOverlayRect, true);
        view.transform.SetAsLastSibling();
        view.SetExternalDragMode(true);

        Vector2 pointerInOverlay;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragOverlayRect, screenPos, eventCamera, out pointerInOverlay) == true)
        {
            Vector2 blockLocalInOverlay = WorldCenterToLocal(_dragOverlayRect, blockRect);
            _overlayDragOffset = blockLocalInOverlay - pointerInOverlay;
        }
        else
        {
            _overlayDragOffset = Vector2.zero;
        }

        _isSplitDragging = true;
    }

    public void HandleDragged(BossGraphBlockView view, Vector2 screenPos, Camera eventCamera)
    {
        if (_isSplitDragging == false || view != _activeView || _dragOverlayRect == null)
        {
            return;
        }

        RectTransform blockRect = view.GetComponent<RectTransform>();
        if (blockRect == null)
        {
            return;
        }

        Vector2 pointerInOverlay;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragOverlayRect, screenPos, eventCamera, out pointerInOverlay) == true)
        {
            Vector2 desired = pointerInOverlay + _overlayDragOffset;
            Rect bounds = _dragOverlayRect.rect;
            desired.x = Mathf.Clamp(desired.x, bounds.xMin + 40f, bounds.xMax - 40f);
            desired.y = Mathf.Clamp(desired.y, bounds.yMin + 40f, bounds.yMax - 40f);
            blockRect.localPosition = new Vector3(desired.x, desired.y, 0f);
        }

        BossRulePhase hoveredPhase;
        bool insideAnyPane = TryResolveHoveredPhase(screenPos, eventCamera, out hoveredPhase);
        bool isOppositePane = insideAnyPane == true && hoveredPhase != _originalPhase;

        SetDropHighlights(
            isOppositePane == true && hoveredPhase == BossRulePhase.Always,
            isOppositePane == true && hoveredPhase == BossRulePhase.EnragedOnly
        );

        if (isOppositePane == true && (_hasHoverTarget == false || _hoveredTargetPhase != hoveredPhase))
        {
            _hasHoverTarget = true;
            _hoveredTargetPhase = hoveredPhase;
            List<BossGraphBlockData> chain = BossGraphChainTransferHelper.CollectConnectedChain(_session.WorkingBlueprint, view.BlockData.blockId);
            string phaseName = BossGraphChainTransferHelper.FormatPhaseName(hoveredPhase);
            if (chain.Count > 1)
            {
                SetStatus("Release to move " + chain.Count.ToString() + " connected blocks to " + phaseName + ".");
            }
            else
            {
                SetStatus("Release to move block to " + phaseName + ".");
            }
        }
        else if (isOppositePane == false && _hasHoverTarget == true)
        {
            _hasHoverTarget = false;
        }
    }

    public void HandleDragEnded(BossGraphBlockView view, Vector2 screenPos, Camera eventCamera)
    {
        if (_isSplitDragging == false || view != _activeView)
        {
            return;
        }

        _isSplitDragging = false;
        _hasHoverTarget = false;
        SetDropHighlights(false, false);
        view.SetExternalDragMode(false);

        BossRulePhase dropPhase;
        bool insideAnyPane = TryResolveHoveredPhase(screenPos, eventCamera, out dropPhase);

        if (insideAnyPane == true && dropPhase != _originalPhase)
        {
            MoveChainToPhase(view, dropPhase);
        }
        else
        {
            ReturnViewToOriginalPhase(view);
        }

        _activeView = null;
    }

    public int MoveBlockOrChainToPhase(string blockId, BossRulePhase targetPhase, Vector2 dropLocalPos)
    {
        BossGraphBlockView view;
        if (_session == null || _session.TryGetBlockView(blockId, out view) == false || view == null || view.BlockData == null)
        {
            return 0;
        }

        if (view.BlockData.rulePhase == targetPhase)
        {
            return 0;
        }

        _originalPhase = view.BlockData.rulePhase;
        _originalWorkspacePos = new Vector2(view.BlockData.uiPosX, view.BlockData.uiPosY);
        return ApplyChainPhaseTransfer(view.BlockData, targetPhase, dropLocalPos);
    }

    private void ReturnViewToOriginalPhase(BossGraphBlockView view)
    {
        RectTransform origContainer = _session.GetContainerForPhase(_originalPhase);
        RectTransform blockRect = view.GetComponent<RectTransform>();
        if (origContainer == null || blockRect == null)
        {
            return;
        }

        Vector2 localInOrig = WorldCenterToLocal(origContainer, blockRect);
        view.transform.SetParent(origContainer, false);
        blockRect.anchorMin = new Vector2(0.5f, 1f);
        blockRect.anchorMax = new Vector2(0.5f, 1f);
        blockRect.pivot = new Vector2(0.5f, 0.5f);
        view.BlockData.uiPosX = localInOrig.x;
        view.BlockData.uiPosY = localInOrig.y;
        view.ReclampToWorkspace();
        NotifyCompileAndRefresh();
    }

    private void MoveChainToPhase(BossGraphBlockView draggedView, BossRulePhase targetPhase)
    {
        RectTransform targetContainer = _session.GetContainerForPhase(targetPhase);
        RectTransform blockRect = draggedView.GetComponent<RectTransform>();
        if (targetContainer == null || blockRect == null)
        {
            ReturnViewToOriginalPhase(draggedView);
            return;
        }

        Vector2 dropLocalPos = WorldCenterToLocal(targetContainer, blockRect);
        ApplyChainPhaseTransfer(draggedView.BlockData, targetPhase, dropLocalPos);
    }

    private int ApplyChainPhaseTransfer(BossGraphBlockData anchorBlock, BossRulePhase targetPhase, Vector2 dropLocalPos)
    {
        List<BossGraphBlockData> chain = BossGraphChainTransferHelper.CollectConnectedChain(_session.WorkingBlueprint, anchorBlock.blockId);
        if (chain.Count == 0)
        {
            return 0;
        }

        BossGraphChainTransferHelper.ApplyPhaseAndOffset(chain, anchorBlock.blockId, targetPhase, _originalWorkspacePos, dropLocalPos);

        for (int i = 0; i < chain.Count; i++)
        {
            BossGraphBlockView respawned = _session.RespawnBlockView(chain[i]);
            if (respawned != null)
            {
                respawned.ReclampToWorkspace();
            }
        }

        _session.LastActivePhase = targetPhase;
        NotifyCompileAndRefresh();

        string phaseName = BossGraphChainTransferHelper.FormatPhaseName(targetPhase);
        if (chain.Count > 1)
        {
            SetStatus("Moved " + chain.Count.ToString() + " connected blocks to " + phaseName + ".");
        }
        else
        {
            SetStatus("Moved block to " + phaseName + ".");
        }

        return chain.Count;
    }

    private bool TryResolveHoveredPhase(Vector2 screenPos, Camera eventCamera, out BossRulePhase phase)
    {
        if (_layout != null && _layout.EnrageWorkspaceRect != null && _layout.EnrageWorkspaceRect.gameObject.activeInHierarchy == true)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(_layout.EnrageWorkspaceRect, screenPos, eventCamera) == true)
            {
                phase = BossRulePhase.EnragedOnly;
                return true;
            }
        }

        if (_layout != null && _layout.BaseWorkspaceRect != null && _layout.BaseWorkspaceRect.gameObject.activeInHierarchy == true)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(_layout.BaseWorkspaceRect, screenPos, eventCamera) == true)
            {
                phase = BossRulePhase.Always;
                return true;
            }
        }

        phase = BossRulePhase.Always;
        return false;
    }

    private Vector2 WorldCenterToLocal(RectTransform targetRect, RectTransform sourceRect)
    {
        Vector3 worldCenter = sourceRect.TransformPoint(sourceRect.rect.center);
        Vector3 localPoint = targetRect.InverseTransformPoint(worldCenter);
        return new Vector2(localPoint.x, localPoint.y);
    }

    private GameObject BuildDropHighlight(string objectName, Transform parent, ProceduralUiFactory ui, Color fillColor, Color outlineColor)
    {
        RectTransform rect = ui.CreatePanel(objectName, parent, fillColor, false);
        ProceduralUiFactory.StretchFull(rect);
        rect.offsetMin = new Vector2(4f, 4f);
        rect.offsetMax = new Vector2(-4f, -32f);

        UnityEngine.UI.Outline outline = rect.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        rect.gameObject.SetActive(false);
        return rect.gameObject;
    }

    private void SetDropHighlights(bool showBase, bool showEnrage)
    {
        if (_baseDropHighlight != null && _baseDropHighlight.activeSelf != showBase)
        {
            _baseDropHighlight.SetActive(showBase);
        }
        if (_enrageDropHighlight != null && _enrageDropHighlight.activeSelf != showEnrage)
        {
            _enrageDropHighlight.SetActive(showEnrage);
        }
    }

    private void NotifyCompileAndRefresh()
    {
        if (_compileAndRefreshCallback != null)
        {
            _compileAndRefreshCallback.Invoke();
        }
    }

    private void SetStatus(string message)
    {
        if (_setStatusCallback != null && string.IsNullOrEmpty(message) == false)
        {
            _setStatusCallback.Invoke(message);
        }
    }
}
