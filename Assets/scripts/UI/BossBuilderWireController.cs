using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BossBuilderWireController
{
    private const float DragConnectThresholdPx = 14f;

    private readonly BossBuilderLayout _layout;
    private readonly BossBuilderGraphSession _session;
    private readonly Action _compileAndRefreshCallback;
    private readonly Action<string> _setStatusCallback;

    private BossGraphPinView _activeSourcePin;
    private Vector2 _pinPointerDownScreenPos;
    private Vector2 _lastPreviewScreenPos;
    private bool _hasLastPreviewScreenPos;
    private bool _wiresDirty;
    private int _wireRefreshFramesRemaining;

    public bool HasActiveSourcePin { get { return _activeSourcePin != null; } }

    public BossBuilderWireController(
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

    public void BindPinEvents(BossGraphPinView pin)
    {
        if (pin == null) { return; }
        pin.OnPinPointerDown += HandlePinPointerDown;
        pin.OnPinDrag += HandlePinDrag;
        pin.OnPinPointerUp += HandlePinPointerUp;
        pin.OnPinRightClicked += HandlePinRightClicked;
    }

    public void UnbindPinEvents(BossGraphPinView pin)
    {
        if (pin == null) { return; }
        pin.OnPinPointerDown -= HandlePinPointerDown;
        pin.OnPinDrag -= HandlePinDrag;
        pin.OnPinPointerUp -= HandlePinPointerUp;
        pin.OnPinRightClicked -= HandlePinRightClicked;
    }

    public void CancelActiveWireConnection(string statusMessage)
    {
        _activeSourcePin = null;
        _hasLastPreviewScreenPos = false;
        if (_layout != null)
        {
            if (_layout.BaseWireLayer != null) { _layout.BaseWireLayer.ClearPreviewWire(); }
            if (_layout.EnrageWireLayer != null) { _layout.EnrageWireLayer.ClearPreviewWire(); }
        }
        RefreshPinHighlights();
        if (string.IsNullOrEmpty(statusMessage) == false) { SetStatus(statusMessage); }
    }

    public void UpdatePreviewWire(Vector2 screenPos, Camera eventCamera)
    {
        if (_activeSourcePin == null) { return; }
        if (_hasLastPreviewScreenPos == true && (_lastPreviewScreenPos - screenPos).sqrMagnitude < 0.25f) { return; }

        _lastPreviewScreenPos = screenPos;
        _hasLastPreviewScreenPos = true;

        BossGraphWireLayer wireLayer = _session.GetWireLayerForPhase(_activeSourcePin.RulePhase);
        RectTransform container = _session.GetContainerForPhase(_activeSourcePin.RulePhase);
        if (wireLayer == null || container == null) { return; }

        RectTransform wireRect = wireLayer.rectTransform;
        Vector2 pinPos = _activeSourcePin.GetCenterInRect(wireRect);
        Vector2 cursorLocal;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(wireRect, screenPos, eventCamera, out cursorLocal) == false)
        {
            return;
        }

        Color previewColor = ResolveWireColor(_activeSourcePin.LinkKind, _activeSourcePin.RulePhase);
        if (_activeSourcePin.IsOutput == true) { wireLayer.SetPreviewWire(pinPos, cursorLocal, previewColor); }
        else { wireLayer.SetPreviewWire(cursorLocal, pinPos, previewColor); }
    }

    public void MarkWiresDirty(int extraFrames)
    {
        _wiresDirty = true;
        if (extraFrames > _wireRefreshFramesRemaining) { _wireRefreshFramesRemaining = extraFrames; }
    }

    public void FlushWiresIfDirty()
    {
        if (_wiresDirty == true || _wireRefreshFramesRemaining > 0)
        {
            _wiresDirty = false;
            if (_wireRefreshFramesRemaining > 0) { _wireRefreshFramesRemaining = _wireRefreshFramesRemaining - 1; }
            RebuildAllWires();
        }
    }

    public void RefreshPinHighlights()
    {
        List<BossGraphBlockView> views = _session.BlockViews;
        for (int i = 0; i < views.Count; i++)
        {
            UpdateSinglePinVisual(views[i].InputPin);
            UpdateSinglePinVisual(views[i].OutputPin);
        }
    }

    public int RemoveLinksTouchingBlock(string blockId)
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (blueprint == null || blueprint.graphLinks == null) { return 0; }

        int removed = 0;
        for (int i = blueprint.graphLinks.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData link = blueprint.graphLinks[i];
            if (link.fromBlockId == blockId || link.toBlockId == blockId)
            {
                blueprint.graphLinks.RemoveAt(i);
                removed = removed + 1;
            }
        }
        return removed;
    }

    private void RebuildAllWires()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (_layout == null || blueprint == null) { return; }

        if (_layout.BaseWireLayer != null) { _layout.BaseWireLayer.ClearWires(); }
        if (_layout.EnrageWireLayer != null) { _layout.EnrageWireLayer.ClearWires(); }

        for (int i = 0; i < blueprint.graphLinks.Count; i++)
        {
            BossGraphLinkData link = blueprint.graphLinks[i];
            BossGraphBlockView fromView;
            BossGraphBlockView toView;
            if (_session.TryGetBlockView(link.fromBlockId, out fromView) == false
                || _session.TryGetBlockView(link.toBlockId, out toView) == false)
            {
                continue;
            }
            if (fromView.OutputPin == null || toView.InputPin == null) { continue; }

            BossRulePhase phase = fromView.BlockData.rulePhase;
            RectTransform container = _session.GetContainerForPhase(phase);
            BossGraphWireLayer wireLayer = _session.GetWireLayerForPhase(phase);
            if (container == null || wireLayer == null) { continue; }

            RectTransform wireRect = wireLayer.rectTransform;
            Vector2 start = fromView.OutputPin.GetCenterInRect(wireRect);
            Vector2 end = toView.InputPin.GetCenterInRect(wireRect);
            wireLayer.AddWire(start, end, ResolveWireColor(link.linkKind, phase), 4.2f);
        }

        if (_layout.BaseWireLayer != null) { _layout.BaseWireLayer.CommitChanges(); }
        if (_layout.EnrageWireLayer != null) { _layout.EnrageWireLayer.CommitChanges(); }
    }

    private void HandlePinPointerDown(BossGraphPinView pin, PointerEventData eventData)
    {
        if (pin == null) { return; }

        if (_activeSourcePin != null && _activeSourcePin != pin)
        {
            TryConnectPins(_activeSourcePin, pin);
            CancelActiveWireConnection("");
            return;
        }

        _activeSourcePin = pin;
        _pinPointerDownScreenPos = eventData.position;
        _hasLastPreviewScreenPos = false;
        RefreshPinHighlights();
        UpdatePreviewWire(eventData.position, eventData.pressEventCamera);
        SetStatus("Drag or click a highlighted pin to connect (right-click a pin to disconnect, Escape to cancel).");
    }

    private void HandlePinDrag(BossGraphPinView pin, PointerEventData eventData)
    {
        if (_activeSourcePin != null) { UpdatePreviewWire(eventData.position, eventData.pressEventCamera); }
    }

    private void HandlePinPointerUp(BossGraphPinView pin, PointerEventData eventData)
    {
        if (_activeSourcePin == null) { return; }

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

        if (Vector2.Distance(_pinPointerDownScreenPos, eventData.position) >= DragConnectThresholdPx)
        {
            CancelActiveWireConnection("Drop onto a highlighted pin to connect blocks.");
        }
    }

    private void HandlePinRightClicked(BossGraphPinView pin)
    {
        CancelActiveWireConnection("");
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (pin == null || blueprint == null) { return; }

        int removed = 0;
        for (int i = blueprint.graphLinks.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData link = blueprint.graphLinks[i];
            bool matches = false;
            if (link.linkKind == pin.LinkKind)
            {
                if (pin.IsOutput == true && link.fromBlockId == pin.BlockId) { matches = true; }
                else if (pin.IsOutput == false && link.toBlockId == pin.BlockId) { matches = true; }
            }

            if (matches == true)
            {
                blueprint.graphLinks.RemoveAt(i);
                removed = removed + 1;
            }
        }

        NotifyCompileAndRefresh();
        if (removed > 0)
        {
            UiAudioService.PlayClick();
            SetStatus("Disconnected " + BossBuilderSettingsHandler.FormatCount(removed, "wire", "wires") + " from pin.");
        }
    }

    private bool ArePinsCompatible(BossGraphPinView a, BossGraphPinView b)
    {
        if (a == null || b == null || a == b) { return false; }
        if (a.BlockId == b.BlockId || a.RulePhase != b.RulePhase || a.LinkKind != b.LinkKind) { return false; }
        return a.IsOutput != b.IsOutput;
    }

    private void TryConnectPins(BossGraphPinView pinA, BossGraphPinView pinB)
    {
        if (pinA.RulePhase != pinB.RulePhase)
        {
            UiAudioService.PlayError();
            SetStatus("Connect blocks inside the same phase (Phase 1 or Phase 2).");
            return;
        }

        if (ArePinsCompatible(pinA, pinB) == false)
        {
            UiAudioService.PlayError();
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

        BossBlueprintData blueprint = _session.WorkingBlueprint;
        for (int i = blueprint.graphLinks.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData existing = blueprint.graphLinks[i];
            if (existing.linkKind == outputPin.LinkKind)
            {
                if (existing.fromBlockId == outputPin.BlockId && existing.toBlockId == inputPin.BlockId)
                {
                    SetStatus("Those blocks are already connected.");
                    return;
                }

                if (outputPin.LinkKind == BossGraphLinkKind.ActionToModifier
                    && (existing.fromBlockId == outputPin.BlockId || existing.toBlockId == inputPin.BlockId))
                {
                    blueprint.graphLinks.RemoveAt(i);
                }
            }
        }

        BossGraphLinkData newLink = new BossGraphLinkData();
        newLink.fromBlockId = outputPin.BlockId;
        newLink.toBlockId = inputPin.BlockId;
        newLink.linkKind = outputPin.LinkKind;
        blueprint.graphLinks.Add(newLink);

        NotifyCompileAndRefresh();
        UiAudioService.PlayWireSnap();
        if (outputPin.LinkKind == BossGraphLinkKind.ConditionToAction)
        {
            SetStatus("Connected Condition to Action. Your English boss rule is now active!");
        }
        else
        {
            SetStatus("Connected Modifier to Action.");
        }
    }

    private void UpdateSinglePinVisual(BossGraphPinView pin)
    {
        if (pin == null) { return; }
        bool isSource = _activeSourcePin == pin;
        bool isValidTarget = _activeSourcePin != null && ArePinsCompatible(_activeSourcePin, pin) == true;
        pin.SetVisualState(IsPinConnected(pin), isValidTarget, isSource);
    }

    private bool IsPinConnected(BossGraphPinView pin)
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (blueprint == null) { return false; }

        for (int i = 0; i < blueprint.graphLinks.Count; i++)
        {
            BossGraphLinkData link = blueprint.graphLinks[i];
            if (link.linkKind != pin.LinkKind) { continue; }
            if (pin.IsOutput == true && link.fromBlockId == pin.BlockId) { return true; }
            if (pin.IsOutput == false && link.toBlockId == pin.BlockId) { return true; }
        }
        return false;
    }

    private Color ResolveWireColor(BossGraphLinkKind kind, BossRulePhase phase)
    {
        if (kind == BossGraphLinkKind.ActionToModifier) { return new Color(0.98f, 0.78f, 0.28f, 0.96f); }
        if (phase == BossRulePhase.EnragedOnly) { return new Color(0.98f, 0.36f, 0.48f, 0.96f); }
        return new Color(0.34f, 0.86f, 0.98f, 0.96f);
    }

    private void NotifyCompileAndRefresh() { if (_compileAndRefreshCallback != null) { _compileAndRefreshCallback.Invoke(); } }
    private void SetStatus(string message) { if (_setStatusCallback != null) { _setStatusCallback.Invoke(message); } }
}
