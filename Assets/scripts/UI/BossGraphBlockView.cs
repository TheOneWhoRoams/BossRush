using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BossGraphBlockView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float ConditionWidth = 208f;
    private const float ActionWidth = 280f;
    private const float ModifierWidth = 220f;
    private const float EdgePadding = 12f;
    private const float MaxRuleThreatVisual = 55f;

    private static readonly float[] Shot2DelayOptions = new float[] { 0.58f, 0.85f, 1.18f };
    private static readonly float[] Shot3DelayOptions = new float[] { 0.0f, 0.58f, 0.85f, 1.18f };

    private BossGraphBlockData _blockData;
    private BossRulePresets _presets;
    private RectTransform _blockRect;
    private RectTransform _workspaceRect;
    private ProceduralUiFactory _ui;
    private ProceduralUiDropdownBuilder _dropdownBuilder;
    private ProceduralDropdownStyle _dropdownStyle;

    private UnityEngine.UI.Outline _cardOutline;
    private UnityEngine.UI.Text _headerTitleText;
    private UnityEngine.UI.Text _statusText;
    private UnityEngine.UI.Text _threatLabelText;
    private RectTransform _threatFillRect;
    private UnityEngine.UI.Image _threatFillImage;
    private UnityEngine.UI.Text _sentenceText;

    private BossGraphPinView _inputPin;
    private BossGraphPinView _outputPin;
    private GameObject _rangeFieldObject;

    private UnityEngine.UI.Dropdown _modifierDropdown;
    private UnityEngine.UI.Text _modifierHintText;
    private GameObject _burstRowObject;
    private UnityEngine.UI.Dropdown _burstShot2Dropdown;
    private UnityEngine.UI.Dropdown _burstShot3Dropdown;
    private List<BossAttackModifier> _validModifiers = new List<BossAttackModifier>();

    private Vector2 _dragOffset;
    private bool _isDragging;

    public BossGraphBlockData BlockData { get { return _blockData; } }
    public BossGraphPinView InputPin { get { return _inputPin; } }
    public BossGraphPinView OutputPin { get { return _outputPin; } }

    public event Action<BossGraphBlockView> OnBlockDataChanged;
    public event Action<BossGraphBlockView> OnBlockMoved;
    public event Action<BossGraphBlockView> OnBlockDeleteRequested;
    public event Action<BossGraphBlockView, Vector2, Camera> OnBlockRightClicked;

    public void Initialize(
        BossGraphBlockData blockData,
        BossRulePresets presets,
        RectTransform workspaceRect,
        Font uiFont,
        Sprite whiteSprite)
    {
        _blockData = blockData;
        _presets = presets;
        _workspaceRect = workspaceRect;
        _ui = new ProceduralUiFactory(uiFont, whiteSprite);
        _dropdownBuilder = new ProceduralUiDropdownBuilder(uiFont, whiteSprite);
        _dropdownStyle = ProceduralDropdownStyle.CreateNodeStyle();

        _blockRect = GetComponent<RectTransform>();
        if (_blockRect == null)
        {
            _blockRect = gameObject.AddComponent<RectTransform>();
        }

        BuildCardLayout();
        ApplyClampedPosition(new Vector2(_blockData.uiPosX, _blockData.uiPosY));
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
        if (state == null || _blockData == null)
        {
            return;
        }

        bool isEnrage = _blockData.rulePhase == BossRulePhase.EnragedOnly;
        if (_cardOutline != null)
        {
            if (state.IsActive == false)
            {
                _cardOutline.effectColor = new Color(0.95f, 0.68f, 0.22f, 0.85f);
            }
            else if (_blockData.blockType == BossGraphBlockType.Modifier)
            {
                _cardOutline.effectColor = new Color(0.96f, 0.78f, 0.30f, 0.92f);
            }
            else if (isEnrage == true)
            {
                _cardOutline.effectColor = new Color(0.95f, 0.28f, 0.42f, 0.94f);
            }
            else
            {
                _cardOutline.effectColor = new Color(0.32f, 0.82f, 0.62f, 0.92f);
            }
        }

        if (_statusText != null)
        {
            _statusText.text = state.StatusHint;
            if (state.IsActive == true)
            {
                _statusText.color = new Color(0.56f, 0.92f, 0.72f, 1f);
            }
            else
            {
                _statusText.color = new Color(0.98f, 0.78f, 0.34f, 1f);
            }
        }

        if (_blockData.blockType == BossGraphBlockType.Action)
        {
            UpdateActionCompiledUi(state);
        }
        else if (_blockData.blockType == BossGraphBlockType.Modifier)
        {
            UpdateModifierCompiledUi(state);
        }
        else if (_headerTitleText != null)
        {
            bool isOnEnrage = _blockData.conditionType == BossConditionType.OnEnrage;
            if (_rangeFieldObject != null)
            {
                _rangeFieldObject.SetActive(isOnEnrage == false);
            }

            if (isOnEnrage == true)
            {
                _headerTitleText.text = "ON ENRAGE TRIGGER";
            }
            else if (state.IsActive == true && state.PriorityRank > 0)
            {
                _headerTitleText.text = "IF CONDITION  (Priority " + state.PriorityRank.ToString() + ")";
            }
            else
            {
                _headerTitleText.text = "IF CONDITION";
            }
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

        _dragOffset = _blockRect.anchoredPosition - localPointer;
        _isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_isDragging == false || eventData == null || _workspaceRect == null)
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
        if (OnBlockMoved != null)
        {
            OnBlockMoved.Invoke(this);
        }
    }

    private void ApplyClampedPosition(Vector2 desired)
    {
        Vector2 clamped = desired;
        if (_workspaceRect != null && _blockRect != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_blockRect);
            Rect bounds = _workspaceRect.rect;
            float halfW = ResolveCardWidth() * 0.5f;
            float halfH = _blockRect.rect.height * 0.5f;
            if (halfH <= 1f)
            {
                halfH = 110f;
            }

            float minX = bounds.xMin + halfW + EdgePadding;
            float maxX = bounds.xMax - halfW - EdgePadding;
            float minY = bounds.yMin + halfH + EdgePadding;
            float maxY = bounds.yMax - halfH - EdgePadding;

            if (minX <= maxX)
            {
                clamped.x = Mathf.Clamp(desired.x, minX, maxX);
            }
            if (minY <= maxY)
            {
                clamped.y = Mathf.Clamp(desired.y, minY, maxY);
            }
        }

        if (_blockRect != null)
        {
            _blockRect.anchoredPosition = clamped;
        }
        if (_blockData != null)
        {
            _blockData.uiPosX = clamped.x;
            _blockData.uiPosY = clamped.y;
        }
    }

    private float ResolveCardWidth()
    {
        if (_blockData.blockType == BossGraphBlockType.Condition)
        {
            return ConditionWidth;
        }
        if (_blockData.blockType == BossGraphBlockType.Modifier)
        {
            return ModifierWidth;
        }
        return ActionWidth;
    }

    private void BuildCardLayout()
    {
        _blockRect.anchorMin = new Vector2(0.5f, 1f);
        _blockRect.anchorMax = new Vector2(0.5f, 1f);
        _blockRect.pivot = new Vector2(0.5f, 0.5f);
        _blockRect.sizeDelta = new Vector2(ResolveCardWidth(), 0f);

        bool isEnrage = _blockData.rulePhase == BossRulePhase.EnragedOnly;
        Color cardBg = new Color(0.09f, 0.14f, 0.23f, 0.96f);
        if (_blockData.blockType == BossGraphBlockType.Modifier)
        {
            cardBg = new Color(0.18f, 0.14f, 0.08f, 0.96f);
        }
        else if (isEnrage == true)
        {
            cardBg = new Color(0.22f, 0.09f, 0.13f, 0.96f);
        }

        UnityEngine.UI.Image bg = gameObject.AddComponent<UnityEngine.UI.Image>();
        bg.sprite = _ui.WhiteSprite;
        bg.color = cardBg;
        bg.raycastTarget = true;

        _cardOutline = gameObject.AddComponent<UnityEngine.UI.Outline>();
        _cardOutline.effectColor = new Color(0.32f, 0.62f, 0.92f, 0.80f);
        _cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup rootLayout = gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(7, 7, 6, 6);
        rootLayout.spacing = 4f;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        BuildHeaderRow();

        if (_blockData.blockType == BossGraphBlockType.Condition)
        {
            BuildConditionBody();
        }
        else if (_blockData.blockType == BossGraphBlockType.Action)
        {
            BuildActionBody();
        }
        else
        {
            BuildModifierBody();
        }
    }

    private void BuildHeaderRow()
    {
        bool isEnrage = _blockData.rulePhase == BossRulePhase.EnragedOnly;
        Color headerBg = new Color(0.14f, 0.28f, 0.42f, 1f);
        string title = "IF CONDITION";

        if (_blockData.blockType == BossGraphBlockType.Action)
        {
            title = "THEN ACTION";
            headerBg = new Color(0.14f, 0.22f, 0.40f, 1f);
            if (isEnrage == true)
            {
                headerBg = new Color(0.40f, 0.12f, 0.20f, 1f);
            }
        }
        else if (_blockData.blockType == BossGraphBlockType.Modifier)
        {
            title = "WITH MODIFIER";
            headerBg = new Color(0.42f, 0.28f, 0.08f, 1f);
        }
        else if (isEnrage == true)
        {
            headerBg = new Color(0.36f, 0.14f, 0.24f, 1f);
        }

        GameObject row = _ui.CreateHorizontalRow("HeaderRow", transform, 24f, 6f, headerBg);
        UnityEngine.UI.HorizontalLayoutGroup hl = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hl.padding = new RectOffset(7, 3, 2, 2);

        _headerTitleText = _ui.CreateFlexibleLabel("HeaderTitle", title, row.transform, 11, FontStyle.Bold, new Color(0.96f, 0.97f, 1f, 1f), TextAnchor.MiddleLeft);

        UnityEngine.UI.Button deleteBtn = _ui.CreateButton("DeleteBtn", "X", row.transform, 20f, 20f, 10, Color.white, new Color(0.62f, 0.18f, 0.18f, 1f), new Color(0.82f, 0.24f, 0.24f, 1f), new Color(0.45f, 0.12f, 0.12f, 1f), false);
        deleteBtn.onClick.AddListener(HandleDeleteClicked);
    }

    private void BuildConditionBody()
    {
        GameObject pinRow = _ui.CreateHorizontalRow("PinRow", transform, 24f, 6f, Color.clear);
        _statusText = _ui.CreateFlexibleLabel("StatusText", "Connect THEN to Action.", pinRow.transform, 10, FontStyle.Italic, new Color(0.98f, 0.78f, 0.34f, 1f), TextAnchor.MiddleLeft);
        _outputPin = CreatePin("OutThenPin", pinRow.transform, BossGraphLinkKind.ConditionToAction, true, "THEN", 64f);

        List<string> conditionOptions = _presets.ConditionLabels;
        if (_blockData.rulePhase == BossRulePhase.EnragedOnly)
        {
            conditionOptions = _presets.Phase2ConditionLabels;
        }

        UnityEngine.UI.Dropdown condDd = CreateLabeledDropdown("ConditionField", "WHEN", transform, conditionOptions, (int)_blockData.conditionType, 1f);
        condDd.onValueChanged.AddListener(HandleConditionChanged);

        UnityEngine.UI.Dropdown rangeDd = CreateLabeledDropdown("RangeField", "DISTANCE", transform, _presets.RangeLabels, _presets.GetRangeIndex(_blockData.conditionThreshold), 1f);
        rangeDd.onValueChanged.AddListener(HandleRangeChanged);
        _rangeFieldObject = rangeDd.transform.parent.gameObject;
        _rangeFieldObject.SetActive(_blockData.conditionType != BossConditionType.OnEnrage);
    }

    private void BuildActionBody()
    {
        GameObject pinRow = _ui.CreateHorizontalRow("PinRow", transform, 24f, 6f, Color.clear);
        _inputPin = CreatePin("InIfPin", pinRow.transform, BossGraphLinkKind.ConditionToAction, false, "IF", 54f);
        _ui.CreateFlexibleHorizontalSpacer("PinSpacer", pinRow.transform);
        _outputPin = CreatePin("OutWithPin", pinRow.transform, BossGraphLinkKind.ActionToModifier, true, "WITH", 64f);

        UnityEngine.UI.Dropdown cmdDd = CreateLabeledDropdown("CommandField", "BOSS ATTACK", transform, _presets.CommandLabels, (int)_blockData.commandType, 1f);
        cmdDd.onValueChanged.AddListener(HandleCommandChanged);

        GameObject row1 = _ui.CreateHorizontalRow("TuningRow1", transform, 38f, 5f, Color.clear);
        UnityEngine.UI.Dropdown windupDd = CreateLabeledDropdown("WindupField", "WIND-UP", row1.transform, _presets.WindupLabels, _presets.GetWindupIndex(_blockData.windupDuration), 1f);
        windupDd.onValueChanged.AddListener(HandleWindupChanged);

        UnityEngine.UI.Dropdown damageDd = CreateLabeledDropdown("DamageField", "DAMAGE", row1.transform, _presets.DamageLabels, _presets.GetDamageIndex(_blockData.damage), 1f);
        damageDd.onValueChanged.AddListener(HandleDamageChanged);

        GameObject row2 = _ui.CreateHorizontalRow("TuningRow2", transform, 38f, 5f, Color.clear);
        UnityEngine.UI.Dropdown radiusDd = CreateLabeledDropdown("SizeField", "SIZE", row2.transform, _presets.RadiusLabels, _presets.GetRadiusIndex(_blockData.radius), 1f);
        radiusDd.onValueChanged.AddListener(HandleRadiusChanged);

        UnityEngine.UI.Dropdown cdDd = CreateLabeledDropdown("CooldownField", "COOLDOWN", row2.transform, _presets.CooldownLabels, _presets.GetCooldownIndex(_blockData.cooldownDuration), 1f);
        cdDd.onValueChanged.AddListener(HandleCooldownChanged);

        BuildThreatStrip();

        _sentenceText = _ui.CreateHeightLabel("SentencePreview", "Connect a Condition's THEN pin here to activate this rule.", transform, 10, FontStyle.Italic, new Color(0.98f, 0.78f, 0.34f, 1f), 42f, TextAnchor.UpperLeft);
        _sentenceText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _sentenceText.verticalOverflow = VerticalWrapMode.Truncate;
    }

    private void BuildModifierBody()
    {
        GameObject pinRow = _ui.CreateHorizontalRow("PinRow", transform, 24f, 6f, Color.clear);
        _inputPin = CreatePin("InAttackPin", pinRow.transform, BossGraphLinkKind.ActionToModifier, false, "ATTACK", 72f);
        _statusText = _ui.CreateFlexibleLabel("StatusText", "Link an Action first.", pinRow.transform, 10, FontStyle.Italic, new Color(0.98f, 0.78f, 0.34f, 1f), TextAnchor.MiddleRight);

        List<string> emptyList = new List<string>();
        emptyList.Add("Connect to an Action first");
        _modifierDropdown = CreateLabeledDropdown("ModifierField", "SPECIAL EFFECT", transform, emptyList, 0, 1f);
        _modifierDropdown.onValueChanged.AddListener(HandleModifierChanged);

        _modifierHintText = _ui.CreateHeightLabel("ModifierHint", "Uses the standard attack behavior.", transform, 10, FontStyle.Italic, new Color(0.84f, 0.88f, 0.96f, 1f), 28f, TextAnchor.UpperLeft);
        _modifierHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _modifierHintText.verticalOverflow = VerticalWrapMode.Truncate;

        _burstRowObject = _ui.CreateHorizontalRow("BurstTimingRow", transform, 38f, 5f, Color.clear);
        List<string> shot2Labels = new List<string> { "Quick", "Medium", "Delayed" };
        List<string> shot3Labels = new List<string> { "Two Shots", "Quick", "Medium", "Delayed" };
        _burstShot2Dropdown = CreateLabeledDropdown("Shot2Field", "SHOT 2 DELAY", _burstRowObject.transform, shot2Labels, 0, 1f);
        _burstShot2Dropdown.onValueChanged.AddListener(HandleBurstChanged);
        _burstShot3Dropdown = CreateLabeledDropdown("Shot3Field", "SHOT 3 DELAY", _burstRowObject.transform, shot3Labels, 3, 1f);
        _burstShot3Dropdown.onValueChanged.AddListener(HandleBurstChanged);
        _burstRowObject.SetActive(false);
    }

    private void BuildThreatStrip()
    {
        GameObject row = _ui.CreateHorizontalRow("ThreatRow", transform, 19f, 6f, new Color(0.06f, 0.09f, 0.15f, 1f));
        UnityEngine.UI.HorizontalLayoutGroup hl = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hl.padding = new RectOffset(6, 6, 2, 2);

        _threatLabelText = _ui.CreateWidthLabel("ThreatLabel", "Threat: 0", row.transform, 102f, 10, FontStyle.Bold, new Color(0.92f, 0.94f, 0.98f, 1f), TextAnchor.MiddleLeft);

        RectTransform track = _ui.CreatePanel("ThreatTrack", row.transform, new Color(0.14f, 0.20f, 0.30f, 1f), false);
        UnityEngine.UI.LayoutElement el = track.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        el.flexibleWidth = 1f;
        el.preferredHeight = 8f;

        _threatFillRect = _ui.CreatePanel("ThreatFill", track, new Color(0.28f, 0.78f, 0.45f, 1f), false);
        _threatFillRect.anchorMin = Vector2.zero;
        _threatFillRect.anchorMax = new Vector2(0.5f, 1f);
        _threatFillRect.offsetMin = Vector2.zero;
        _threatFillRect.offsetMax = Vector2.zero;
        _threatFillImage = _threatFillRect.GetComponent<UnityEngine.UI.Image>();
    }

    private BossGraphPinView CreatePin(string objName, Transform parent, BossGraphLinkKind kind, bool isOutput, string label, float width)
    {
        GameObject pinObj = new GameObject(objName);
        pinObj.transform.SetParent(parent, false);
        BossGraphPinView pin = pinObj.AddComponent<BossGraphPinView>();

        Color baseCol = new Color(0.18f, 0.34f, 0.52f, 1f);
        Color connCol = new Color(0.16f, 0.56f, 0.48f, 1f);
        Color hiCol = new Color(0.32f, 0.78f, 0.96f, 1f);
        if (kind == BossGraphLinkKind.ActionToModifier)
        {
            baseCol = new Color(0.46f, 0.32f, 0.12f, 1f);
            connCol = new Color(0.74f, 0.54f, 0.14f, 1f);
            hiCol = new Color(0.98f, 0.80f, 0.26f, 1f);
        }
        else if (_blockData.rulePhase == BossRulePhase.EnragedOnly)
        {
            baseCol = new Color(0.46f, 0.16f, 0.24f, 1f);
            connCol = new Color(0.76f, 0.22f, 0.36f, 1f);
            hiCol = new Color(1.0f, 0.44f, 0.56f, 1f);
        }

        pin.Initialize(_blockData.blockId, kind, isOutput, _blockData.rulePhase, label, baseCol, connCol, hiCol, _ui, width);
        return pin;
    }

    private UnityEngine.UI.Dropdown CreateLabeledDropdown(string objName, string label, Transform parent, List<string> options, int initialIndex, float flexWidth)
    {
        GameObject container = new GameObject(objName);
        container.transform.SetParent(parent, false);
        container.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement el = container.AddComponent<UnityEngine.UI.LayoutElement>();
        el.flexibleWidth = flexWidth;
        el.minWidth = 60f;

        UnityEngine.UI.VerticalLayoutGroup vl = container.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vl.spacing = 2f;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        _ui.CreateHeightLabel("FieldLabel", label, container.transform, 10, FontStyle.Bold, new Color(0.62f, 0.76f, 0.94f, 1f), 12f, TextAnchor.MiddleLeft);
        return _dropdownBuilder.CreateDropdown("Dropdown", container.transform, options, initialIndex, 0f, 24f, _dropdownStyle);
    }

    private void UpdateActionCompiledUi(BossGraphBlockVisualState state)
    {
        if (_headerTitleText != null)
        {
            if (state.IsActive == true && state.IsOnEnrageRule == true)
            {
                _headerTitleText.text = "THEN ACTION  (On Enrage)";
            }
            else if (state.IsActive == true && state.PriorityRank > 0)
            {
                _headerTitleText.text = "THEN ACTION  (Priority " + state.PriorityRank.ToString() + ")";
            }
            else
            {
                _headerTitleText.text = "THEN ACTION  (Not Linked)";
            }
        }

        if (_threatLabelText != null)
        {
            if (state.IsOnEnrageRule == true)
            {
                _threatLabelText.text = "Threat: " + state.ThreatCost.ToString() + " (Once)";
            }
            else
            {
                _threatLabelText.text = "Threat: " + state.ThreatCost.ToString();
            }
        }

        float ratio = Mathf.Clamp01(state.ThreatCost / MaxRuleThreatVisual);
        if (_threatFillRect != null)
        {
            _threatFillRect.anchorMax = new Vector2(ratio, 1f);
        }
        if (_threatFillImage != null)
        {
            if (state.IsActive == false)
            {
                _threatFillImage.color = new Color(0.50f, 0.54f, 0.62f, 1f);
            }
            else if (ratio >= 0.72f)
            {
                _threatFillImage.color = new Color(0.88f, 0.28f, 0.25f, 1f);
            }
            else if (ratio >= 0.45f)
            {
                _threatFillImage.color = new Color(0.92f, 0.68f, 0.22f, 1f);
            }
            else
            {
                _threatFillImage.color = new Color(0.28f, 0.78f, 0.45f, 1f);
            }
        }

        if (_sentenceText != null)
        {
            if (state.IsActive == true && string.IsNullOrEmpty(state.EnglishSentence) == false)
            {
                _sentenceText.text = state.EnglishSentence;
                _sentenceText.color = new Color(0.84f, 0.94f, 1f, 1f);
            }
            else
            {
                _sentenceText.text = state.StatusHint;
                _sentenceText.color = new Color(0.98f, 0.78f, 0.34f, 1f);
            }
        }
    }

    private void UpdateModifierCompiledUi(BossGraphBlockVisualState state)
    {
        if (_modifierDropdown == null || _presets == null || _presets.ModifierCatalog == null)
        {
            return;
        }

        if (state.HasLinkedCommand == false)
        {
            _validModifiers.Clear();
            _modifierDropdown.ClearOptions();
            List<string> waiting = new List<string> { "Link to an Action first" };
            _modifierDropdown.AddOptions(waiting);
            _modifierDropdown.SetValueWithoutNotify(0);
            _modifierDropdown.RefreshShownValue();
            _modifierDropdown.interactable = false;
            if (_modifierHintText != null)
            {
                _modifierHintText.text = "Connect an Action block's WITH pin to pick a special effect.";
                _modifierHintText.color = new Color(0.98f, 0.78f, 0.34f, 1f);
            }
            if (_burstRowObject != null)
            {
                _burstRowObject.SetActive(false);
            }
            return;
        }

        BossAttackModifierCatalog catalog = _presets.ModifierCatalog;
        _validModifiers = catalog.GetModifiersForCommand(state.LinkedCommand);
        List<string> labels = catalog.GetModifierLabelsForCommand(state.LinkedCommand);

        _modifierDropdown.ClearOptions();
        _modifierDropdown.AddOptions(labels);

        int selIdx = 0;
        for (int i = 0; i < _validModifiers.Count; i++)
        {
            if (_validModifiers[i] == _blockData.attackModifier)
            {
                selIdx = i;
                break;
            }
        }

        if (_modifierDropdown.template != null)
        {
            float popupH = Mathf.Clamp((labels.Count * 28f) + 6f, 34f, 220f);
            _modifierDropdown.template.sizeDelta = new Vector2(0f, popupH);
        }

        _modifierDropdown.SetValueWithoutNotify(selIdx);
        _modifierDropdown.RefreshShownValue();
        _modifierDropdown.interactable = labels.Count > 1;

        if (_modifierHintText != null)
        {
            _modifierHintText.text = catalog.GetShortHint(state.LinkedCommand, _blockData.attackModifier);
            _modifierHintText.color = new Color(0.98f, 0.88f, 0.56f, 1f);
        }

        bool showBurst = state.LinkedCommand == BossCommandType.FocusLens
            && _blockData.attackModifier == BossAttackModifier.FocusLens_BurstFire;
        if (_burstRowObject != null)
        {
            _burstRowObject.SetActive(showBurst);
            if (showBurst == true)
            {
                SyncBurstDropdowns();
            }
        }
    }

    private void SyncBurstDropdowns()
    {
        float s2 = 0.58f;
        float s3 = 1.18f;
        if (_blockData.customBurstDelays != null && _blockData.customBurstDelays.Length >= 1)
        {
            s2 = _blockData.customBurstDelays[0];
            if (_blockData.customBurstDelays.Length >= 2)
            {
                s3 = _blockData.customBurstDelays[1];
            }
            else
            {
                s3 = 0f;
            }
        }

        _burstShot2Dropdown.SetValueWithoutNotify(FindNearestIndex(Shot2DelayOptions, s2));
        _burstShot2Dropdown.RefreshShownValue();
        _burstShot3Dropdown.SetValueWithoutNotify(FindNearestIndex(Shot3DelayOptions, s3));
        _burstShot3Dropdown.RefreshShownValue();
    }

    private int FindNearestIndex(float[] arr, float val)
    {
        int best = 0;
        float bestDiff = Mathf.Abs(arr[0] - val);
        for (int i = 1; i < arr.Length; i++)
        {
            float d = Mathf.Abs(arr[i] - val);
            if (d < bestDiff)
            {
                bestDiff = d;
                best = i;
            }
        }
        return best;
    }

    private void HandleConditionChanged(int idx)
    {
        _blockData.conditionType = (BossConditionType)idx;
        NotifyChanged();
    }

    private void HandleRangeChanged(int idx)
    {
        _blockData.conditionThreshold = _presets.GetRangeValue(idx);
        NotifyChanged();
    }

    private void HandleCommandChanged(int idx)
    {
        _blockData.commandType = (BossCommandType)idx;
        NotifyChanged();
    }

    private void HandleWindupChanged(int idx)
    {
        _blockData.windupDuration = _presets.GetWindupValue(idx);
        NotifyChanged();
    }

    private void HandleDamageChanged(int idx)
    {
        _blockData.damage = _presets.GetDamageValue(idx);
        NotifyChanged();
    }

    private void HandleRadiusChanged(int idx)
    {
        _blockData.radius = _presets.GetRadiusValue(idx);
        NotifyChanged();
    }

    private void HandleCooldownChanged(int idx)
    {
        _blockData.cooldownDuration = _presets.GetCooldownValue(idx);
        NotifyChanged();
    }

    private void HandleModifierChanged(int idx)
    {
        if (_validModifiers != null && idx >= 0 && idx < _validModifiers.Count)
        {
            _blockData.attackModifier = _validModifiers[idx];
        }
        else
        {
            _blockData.attackModifier = BossAttackModifier.None;
        }
        NotifyChanged();
    }

    private void HandleBurstChanged(int idx)
    {
        float d2 = Shot2DelayOptions[Mathf.Clamp(_burstShot2Dropdown.value, 0, Shot2DelayOptions.Length - 1)];
        float d3 = Shot3DelayOptions[Mathf.Clamp(_burstShot3Dropdown.value, 0, Shot3DelayOptions.Length - 1)];
        if (d3 <= 0.01f)
        {
            _blockData.customBurstDelays = new float[] { d2 };
        }
        else
        {
            _blockData.customBurstDelays = new float[] { d2, d3 };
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
