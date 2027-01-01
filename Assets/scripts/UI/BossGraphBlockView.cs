using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BossGraphBlockView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float EdgePadding = 12f;

    private BossGraphBlockData _blockData;
    private BossRulePresets _presets;
    private RectTransform _blockRect;
    private RectTransform _workspaceRect;
    private BossGraphBlockRefs _refs;
    private BossGraphBlockStatePresenter _presenter;
    private BossBuilderTooltipOverlay _tooltipOverlay;

    private Vector2 _dragOffset;
    private bool _isDragging;
    private bool _isExternalDragMode;

    public BossGraphBlockData BlockData { get { return _blockData; } }
    public BossGraphPinView InputPin { get { if (_refs == null) { return null; } return _refs.InputPin; } }
    public BossGraphPinView OutputPin { get { if (_refs == null) { return null; } return _refs.OutputPin; } }

    public event Action<BossGraphBlockView> OnBlockDataChanged;
    public event Action<BossGraphBlockView> OnBlockMoved;
    public event Action<BossGraphBlockView, Vector2, Camera> OnBlockDragStarted;
    public event Action<BossGraphBlockView, Vector2, Camera> OnBlockDragged;
    public event Action<BossGraphBlockView, Vector2, Camera> OnBlockDragEnded;
    public event Action<BossGraphBlockView> OnBlockDeleteRequested;
    public event Action<BossGraphBlockView, Vector2, Camera> OnBlockRightClicked;

    public void Initialize(
        BossGraphBlockData blockData,
        BossRulePresets presets,
        RectTransform workspaceRect,
        Font uiFont,
        Sprite whiteSprite,
        BossBuilderTooltipOverlay tooltipOverlay)
    {
        _blockData = blockData;
        _presets = presets;
        _workspaceRect = workspaceRect;
        _tooltipOverlay = tooltipOverlay;

        ProceduralUiFactory ui = new ProceduralUiFactory(uiFont, whiteSprite);
        ProceduralUiDropdownBuilder dropdownBuilder = new ProceduralUiDropdownBuilder(uiFont, whiteSprite);
        ProceduralDropdownStyle dropdownStyle = ProceduralDropdownStyle.CreateNodeStyle();

        _blockRect = GetComponent<RectTransform>();
        if (_blockRect == null)
        {
            _blockRect = gameObject.AddComponent<RectTransform>();
        }

        _refs = BossGraphBlockBodyBuilder.BuildCard(gameObject, _blockRect, _blockData, _presets, ui, dropdownBuilder, dropdownStyle, _tooltipOverlay);
        _presenter = new BossGraphBlockStatePresenter(_blockData, _presets, _refs, _blockRect);
        BindUiListeners();
        ApplyClampedPosition(new Vector2(_blockData.uiPosX, _blockData.uiPosY));
    }

    public void SetExternalDragMode(bool externalMode)
    {
        _isExternalDragMode = externalMode;
    }

    public void ReclampToWorkspace()
    {
        if (_blockData == null)
        {
            return;
        }
        ApplyClampedPosition(new Vector2(_blockData.uiPosX, _blockData.uiPosY));
    }

    public void ApplyCompiledState(BossGraphBlockVisualState state)
    {
        if (_presenter != null)
        {
            _presenter.ApplyCompiledState(state);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        transform.SetAsLastSibling();
        if (eventData != null && eventData.button == PointerEventData.InputButton.Right)
        {
            if (OnBlockRightClicked != null)
            {
                OnBlockRightClicked.Invoke(this, eventData.position, eventData.pressEventCamera);
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        if (_workspaceRect == null || _blockRect == null)
        {
            return;
        }

        transform.SetAsLastSibling();
        Vector2 localPointer;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_workspaceRect, eventData.position, eventData.pressEventCamera, out localPointer) == false)
        {
            return;
        }

        if (_tooltipOverlay != null) { _tooltipOverlay.Hide(); }
        _dragOffset = _blockRect.anchoredPosition - localPointer;
        _isDragging = true;

        if (OnBlockDragStarted != null)
        {
            OnBlockDragStarted.Invoke(this, eventData.position, eventData.pressEventCamera);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_isDragging == false || eventData == null)
        {
            return;
        }

        if (_isExternalDragMode == true)
        {
            if (OnBlockDragged != null)
            {
                OnBlockDragged.Invoke(this, eventData.position, eventData.pressEventCamera);
            }
            if (OnBlockMoved != null)
            {
                OnBlockMoved.Invoke(this);
            }
            return;
        }

        if (_workspaceRect == null)
        {
            return;
        }

        Vector2 localPointer;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_workspaceRect, eventData.position, eventData.pressEventCamera, out localPointer) == false)
        {
            return;
        }

        ApplyClampedPosition(localPointer + _dragOffset);
        if (OnBlockMoved != null)
        {
            OnBlockMoved.Invoke(this);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_isDragging == false)
        {
            return;
        }
        _isDragging = false;

        if (_isExternalDragMode == true && OnBlockDragEnded != null && eventData != null)
        {
            OnBlockDragEnded.Invoke(this, eventData.position, eventData.pressEventCamera);
            return;
        }

        if (OnBlockMoved != null)
        {
            OnBlockMoved.Invoke(this);
        }
    }

    private void BindUiListeners()
    {
        if (_refs == null) { return; }

        if (_refs.DeleteButton != null) { _refs.DeleteButton.onClick.AddListener(HandleDeleteClicked); }
        if (_refs.ConditionDropdown != null) { _refs.ConditionDropdown.onValueChanged.AddListener(HandleConditionChanged); }
        if (_refs.RangeDropdown != null) { _refs.RangeDropdown.onValueChanged.AddListener(HandleRangeChanged); }
        if (_refs.CommandDropdown != null) { _refs.CommandDropdown.onValueChanged.AddListener(HandleCommandChanged); }
        if (_refs.WindupDropdown != null) { _refs.WindupDropdown.onValueChanged.AddListener(HandleWindupChanged); }
        if (_refs.DamageDropdown != null) { _refs.DamageDropdown.onValueChanged.AddListener(HandleDamageChanged); }
        if (_refs.RadiusDropdown != null) { _refs.RadiusDropdown.onValueChanged.AddListener(HandleRadiusChanged); }
        if (_refs.CooldownDropdown != null) { _refs.CooldownDropdown.onValueChanged.AddListener(HandleCooldownChanged); }
        if (_refs.ModifierDropdown != null) { _refs.ModifierDropdown.onValueChanged.AddListener(HandleModifierChanged); }
        if (_refs.BurstShot2Dropdown != null) { _refs.BurstShot2Dropdown.onValueChanged.AddListener(HandleBurstChanged); }
        if (_refs.BurstShot3Dropdown != null) { _refs.BurstShot3Dropdown.onValueChanged.AddListener(HandleBurstChanged); }
    }

    private void ApplyClampedPosition(Vector2 desired)
    {
        Vector2 clamped = desired;
        if (_workspaceRect != null && _blockRect != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_blockRect);
            Rect bounds = _workspaceRect.rect;
            float halfW = BossGraphBlockBodyBuilder.ResolveCardWidth(_blockData.blockType) * 0.5f;
            float halfH = _blockRect.rect.height * 0.5f;
            if (halfH <= 1f)
            {
                halfH = 110f;
            }

            float minX = bounds.xMin + halfW + EdgePadding;
            float maxX = bounds.xMax - halfW - EdgePadding;
            float minY = bounds.yMin + halfH + EdgePadding;
            float maxY = bounds.yMax - halfH - EdgePadding;

            if (minX <= maxX) { clamped.x = Mathf.Clamp(desired.x, minX, maxX); }
            if (minY <= maxY) { clamped.y = Mathf.Clamp(desired.y, minY, maxY); }
        }

        if (_blockRect != null && _blockRect.anchoredPosition != clamped)
        {
            _blockRect.anchoredPosition = clamped;
        }
        if (_blockData != null)
        {
            _blockData.uiPosX = clamped.x;
            _blockData.uiPosY = clamped.y;
        }
    }

    private void HandleConditionChanged(int idx)
    {
        _blockData.conditionType = BossGraphLayoutHelper.GetConditionTypeFromDropdownIndex(_blockData.rulePhase, idx);
        NotifyChanged();
    }
    private void HandleRangeChanged(int idx) { _blockData.conditionThreshold = _presets.GetRangeValue(idx); NotifyChanged(); }
    private void HandleCommandChanged(int idx) { _blockData.commandType = _presets.GetCommandByDropdownIndex(idx); NotifyChanged(); }
    private void HandleWindupChanged(int idx) { _blockData.windupDuration = _presets.GetWindupValue(idx); NotifyChanged(); }
    private void HandleDamageChanged(int idx) { _blockData.damage = _presets.GetDamageValue(idx); NotifyChanged(); }
    private void HandleRadiusChanged(int idx) { _blockData.radius = _presets.GetRadiusValue(idx); NotifyChanged(); }
    private void HandleCooldownChanged(int idx) { _blockData.cooldownDuration = _presets.GetCooldownValue(idx); NotifyChanged(); }

    private void HandleModifierChanged(int idx)
    {
        List<BossAttackModifier> valid = null;
        if (_presenter != null)
        {
            valid = _presenter.ValidModifiers;
        }
        if (valid != null && idx >= 0 && idx < valid.Count)
        {
            _blockData.attackModifier = valid[idx];
        }
        else
        {
            _blockData.attackModifier = BossAttackModifier.None;
        }
        NotifyChanged();
    }

    private void HandleBurstChanged(int idx)
    {
        if (_presenter != null)
        {
            _blockData.customBurstDelays = _presenter.ResolveBurstDelaysFromDropdowns();
        }
        NotifyChanged();
    }

    private void HandleDeleteClicked()
    {
        if (OnBlockDeleteRequested != null)
        {
            OnBlockDeleteRequested.Invoke(this);
        }
    }

    private void NotifyChanged()
    {
        if (OnBlockDataChanged != null)
        {
            OnBlockDataChanged.Invoke(this);
        }
    }
}
