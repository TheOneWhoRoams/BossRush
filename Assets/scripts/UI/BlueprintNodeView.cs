using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlueprintNodeView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float NodeWidth = 560f;
    private const float HeaderHeight = 32f;
    private const float DropdownRowHeight = 52f;
    private const float ModifierRowHeight = 50f;
    private const float ThreatRowHeight = 26f;
    private const float ModifierItemHeight = 28f;
    private const float MaxRuleThreatVisual = 55f;
    private const float EdgePadding = 12f;

    private BossRuleData _ruleData;
    private BossRulePresets _presets;
    private RectTransform _nodeRect;
    private RectTransform _workspaceRect;
    private ProceduralUiFactory _ui;
    private ProceduralUiDropdownBuilder _dropdownBuilder;
    private ProceduralDropdownStyle _dropdownStyle;

    private UnityEngine.UI.Text _priorityBadgeText;
    private UnityEngine.UI.Text _threatLabelText;
    private UnityEngine.UI.Image _threatFillImage;
    private RectTransform _threatFillRect;
    private UnityEngine.UI.Outline _cardOutline;

    private UnityEngine.UI.Dropdown _conditionDropdown;
    private UnityEngine.UI.Dropdown _rangeDropdown;
    private UnityEngine.UI.Dropdown _commandDropdown;
    private UnityEngine.UI.Dropdown _windupDropdown;
    private UnityEngine.UI.Dropdown _damageDropdown;
    private UnityEngine.UI.Dropdown _radiusDropdown;
    private UnityEngine.UI.Dropdown _cooldownDropdown;
    private UnityEngine.UI.Dropdown _modifierDropdown;
    private UnityEngine.UI.Text _modifierHintText;
    private GameObject _burstCadenceRowObject;
    private UnityEngine.UI.Dropdown _burstShot2Dropdown;
    private UnityEngine.UI.Dropdown _burstShot3Dropdown;
    private List<BossAttackModifier> _currentValidModifiers = new List<BossAttackModifier>();

    private static readonly float[] Shot2DelayOptions = new float[] { 0.58f, 0.85f, 1.18f };
    private static readonly float[] Shot3DelayOptions = new float[] { 0.0f, 0.58f, 0.85f, 1.18f };

    private Vector2 _dragPointerOffset;
    private bool _isDragging;

    public BossRuleData RuleData
    {
        get { return _ruleData; }
    }

    public RectTransform NodeRect
    {
        get { return _nodeRect; }
    }

    public event Action<BlueprintNodeView> OnRuleChanged;
    public event Action<BlueprintNodeView> OnPositionChanged;
    public event Action<BlueprintNodeView> OnDeleteRequested;

    public void Initialize(
        BossRuleData ruleData,
        BossRulePresets presets,
        RectTransform workspaceRect,
        Font uiFont,
        Sprite whiteSprite,
        float enrageHealthRatio)
    {
        _ruleData = ruleData;
        _presets = presets;
        _workspaceRect = workspaceRect;

        _ui = new ProceduralUiFactory(uiFont, whiteSprite);
        _dropdownBuilder = new ProceduralUiDropdownBuilder(uiFont, whiteSprite);
        _dropdownStyle = ProceduralDropdownStyle.CreateNodeStyle();

        _nodeRect = GetComponent<RectTransform>();
        if (_nodeRect == null)
        {
            _nodeRect = gameObject.AddComponent<RectTransform>();
        }

        BuildNodeLayout();
        ApplyClampedPosition(new Vector2(_ruleData.uiPosX, _ruleData.uiPosY));
        RefreshPhaseAccent();
        RefreshThreatDisplay();
    }

    public void ReclampToWorkspace()
    {
        if (_ruleData == null)
        {
            return;
        }

        ApplyClampedPosition(new Vector2(_ruleData.uiPosX, _ruleData.uiPosY));
    }

    public void SetPriorityRank(int rankNumber)
    {
        if (_priorityBadgeText != null)
        {
            _priorityBadgeText.text = "Priority " + rankNumber.ToString();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        transform.SetAsLastSibling();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (_workspaceRect == null || _nodeRect == null)
        {
            return;
        }

        transform.SetAsLastSibling();

        Vector2 localPointer;
        bool converted = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _workspaceRect,
            eventData.position,
            eventData.pressEventCamera,
            out localPointer
        );

        if (converted == false)
        {
            return;
        }

        _dragPointerOffset = _nodeRect.anchoredPosition - localPointer;
        _isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_isDragging == false || eventData == null)
        {
            return;
        }

        if (_workspaceRect == null || _nodeRect == null)
        {
            return;
        }

        Vector2 localPointer;
        bool converted = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _workspaceRect,
            eventData.position,
            eventData.pressEventCamera,
            out localPointer
        );

        if (converted == false)
        {
            return;
        }

        Vector2 targetPosition = localPointer + _dragPointerOffset;
        ApplyClampedPosition(targetPosition);

        if (OnPositionChanged != null)
        {
            OnPositionChanged.Invoke(this);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_isDragging == false)
        {
            return;
        }

        _isDragging = false;

        if (OnPositionChanged != null)
        {
            OnPositionChanged.Invoke(this);
        }
    }

    private void ApplyClampedPosition(Vector2 desiredPosition)
    {
        Vector2 clampedPosition = desiredPosition;

        if (_workspaceRect != null && _nodeRect != null)
        {
            Rect workspaceBounds = _workspaceRect.rect;
            float halfWidth = NodeWidth * 0.5f;
            float halfHeight = _nodeRect.rect.height * 0.5f;

            if (halfHeight <= 0f)
            {
                halfHeight = 95f;
            }

            float minX = workspaceBounds.xMin + halfWidth + EdgePadding;
            float maxX = workspaceBounds.xMax - halfWidth - EdgePadding;
            float minY = workspaceBounds.yMin + halfHeight + EdgePadding;
            float maxY = workspaceBounds.yMax - halfHeight - EdgePadding;

            if (minX <= maxX)
            {
                clampedPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
            }

            if (minY <= maxY)
            {
                clampedPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
            }
        }

        if (_nodeRect != null)
        {
            _nodeRect.anchoredPosition = clampedPosition;
        }

        if (_ruleData != null)
        {
            _ruleData.uiPosX = clampedPosition.x;
            _ruleData.uiPosY = clampedPosition.y;
        }
    }

    private void BuildNodeLayout()
    {
        _nodeRect.anchorMin = new Vector2(0.5f, 0.5f);
        _nodeRect.anchorMax = new Vector2(0.5f, 0.5f);
        _nodeRect.pivot = new Vector2(0.5f, 0.5f);
        _nodeRect.sizeDelta = new Vector2(NodeWidth, 0f);

        Color cardBgColor = new Color(0.09f, 0.14f, 0.23f, 0.96f);
        if (_ruleData != null && _ruleData.rulePhase == BossRulePhase.EnragedOnly)
        {
            cardBgColor = new Color(0.22f, 0.09f, 0.13f, 0.96f);
        }

        UnityEngine.UI.Image cardBackground = gameObject.AddComponent<UnityEngine.UI.Image>();
        cardBackground.sprite = _ui.WhiteSprite;
        cardBackground.color = cardBgColor;
        cardBackground.raycastTarget = true;

        _cardOutline = gameObject.AddComponent<UnityEngine.UI.Outline>();
        _cardOutline.effectColor = new Color(0.28f, 0.55f, 0.88f, 0.75f);
        _cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup rootLayout = gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(10, 10, 8, 10);
        rootLayout.spacing = 8f;
        rootLayout.childAlignment = TextAnchor.UpperLeft;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        BuildHeaderRow(transform);
        BuildConditionAndAttackRow(transform);
        BuildTuningDropdownRow(transform);
        BuildModifierRow(transform);
        BuildBurstCadenceRow(transform);
        BuildThreatRow(transform);
    }

    private void BuildHeaderRow(Transform parent)
    {
        bool isEnrageCard = _ruleData != null && _ruleData.rulePhase == BossRulePhase.EnragedOnly;
        Color headerColor = new Color(0.13f, 0.22f, 0.36f, 1f);
        Color badgeColor = new Color(0.45f, 0.82f, 1f, 1f);
        string headerTitle = "PHASE 1 RULE  (Drag to move)";

        if (isEnrageCard == true)
        {
            headerColor = new Color(0.36f, 0.12f, 0.18f, 1f);
            badgeColor = new Color(1.0f, 0.48f, 0.58f, 1f);
            headerTitle = "PHASE 2 ENRAGED RULE  (Drag to move)";
        }

        GameObject headerObject = _ui.CreateHorizontalRow("HeaderRow", parent, HeaderHeight, 8f, headerColor);
        UnityEngine.UI.HorizontalLayoutGroup headerLayout = headerObject.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        headerLayout.padding = new RectOffset(8, 6, 4, 4);

        _priorityBadgeText = _ui.CreateWidthLabel(
            "PriorityBadge",
            "Priority 1",
            headerObject.transform,
            78f,
            14,
            FontStyle.Bold,
            badgeColor,
            TextAnchor.MiddleLeft
        );

        _ui.CreateFlexibleLabel(
            "HeaderTitle",
            headerTitle,
            headerObject.transform,
            13,
            FontStyle.Bold,
            new Color(0.90f, 0.92f, 0.98f, 1f),
            TextAnchor.MiddleLeft
        );

        Color deleteNormal = new Color(0.65f, 0.18f, 0.18f, 1f);
        UnityEngine.UI.Button deleteButton = _ui.CreateButton(
            "DeleteButton",
            "X",
            headerObject.transform,
            26f,
            24f,
            13,
            Color.white,
            deleteNormal,
            new Color(0.82f, 0.24f, 0.24f, 1f),
            deleteNormal * 0.8f,
            false
        );
        deleteButton.onClick.AddListener(HandleDeleteClicked);
    }

    private void BuildConditionAndAttackRow(Transform parent)
    {
        GameObject rowObject = _ui.CreateHorizontalRow("SentenceRow", parent, DropdownRowHeight, 6f, Color.clear);

        _conditionDropdown = CreateLabeledDropdown("ConditionField", "IF", rowObject.transform, _presets.ConditionLabels, (int)_ruleData.conditionType, 1.3f);
        _conditionDropdown.onValueChanged.AddListener(HandleConditionChanged);

        _rangeDropdown = CreateLabeledDropdown("RangeField", "RANGE", rowObject.transform, _presets.RangeLabels, _presets.GetRangeIndex(_ruleData.conditionThreshold), 0.8f);
        _rangeDropdown.onValueChanged.AddListener(HandleRangeChanged);

        _commandDropdown = CreateLabeledDropdown("CommandField", "THEN ATTACK", rowObject.transform, _presets.CommandLabels, (int)_ruleData.commandType, 1.25f);
        _commandDropdown.onValueChanged.AddListener(HandleCommandChanged);
    }

    private void BuildTuningDropdownRow(Transform parent)
    {
        GameObject rowObject = _ui.CreateHorizontalRow("TuningRow", parent, DropdownRowHeight, 6f, Color.clear);

        _windupDropdown = CreateLabeledDropdown("WindupField", "WIND-UP", rowObject.transform, _presets.WindupLabels, _presets.GetWindupIndex(_ruleData.windupDuration), 1f);
        _windupDropdown.onValueChanged.AddListener(HandleWindupChanged);

        _damageDropdown = CreateLabeledDropdown("DamageField", "DAMAGE", rowObject.transform, _presets.DamageLabels, _presets.GetDamageIndex(_ruleData.damage), 1f);
        _damageDropdown.onValueChanged.AddListener(HandleDamageChanged);

        _radiusDropdown = CreateLabeledDropdown("RadiusField", "SIZE", rowObject.transform, _presets.RadiusLabels, _presets.GetRadiusIndex(_ruleData.radius), 1f);
        _radiusDropdown.onValueChanged.AddListener(HandleRadiusChanged);

        _cooldownDropdown = CreateLabeledDropdown("CooldownField", "COOLDOWN", rowObject.transform, _presets.CooldownLabels, _presets.GetCooldownIndex(_ruleData.cooldownDuration), 1f);
        _cooldownDropdown.onValueChanged.AddListener(HandleCooldownChanged);
    }

    private void BuildModifierRow(Transform parent)
    {
        GameObject rowObject = _ui.CreateHorizontalRow("ModifierRow", parent, ModifierRowHeight, 8f, Color.clear);

        List<string> initialLabels = new List<string>();
        initialLabels.Add("None (Standard)");

        _modifierDropdown = CreateLabeledDropdown("ModifierField", "MODIFIER", rowObject.transform, initialLabels, 0, 1.05f);
        _modifierDropdown.onValueChanged.AddListener(HandleModifierChanged);

        GameObject hintContainer = new GameObject("ModifierHintContainer");
        hintContainer.transform.SetParent(rowObject.transform, false);
        hintContainer.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement hintElem = hintContainer.AddComponent<UnityEngine.UI.LayoutElement>();
        hintElem.flexibleWidth = 1.25f;
        hintElem.minWidth = 160f;

        UnityEngine.UI.VerticalLayoutGroup hintLayout = hintContainer.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        hintLayout.spacing = 3f;
        hintLayout.childControlWidth = true;
        hintLayout.childControlHeight = true;
        hintLayout.childForceExpandWidth = true;
        hintLayout.childForceExpandHeight = false;

        _ui.CreateHeightLabel(
            "ModifierHintHeader",
            "EFFECT",
            hintContainer.transform,
            11,
            FontStyle.Bold,
            new Color(0.58f, 0.72f, 0.90f, 1f),
            16f,
            TextAnchor.MiddleLeft
        );

        _modifierHintText = _ui.CreateHeightLabel(
            "ModifierHintText",
            "Uses the standard attack behavior.",
            hintContainer.transform,
            12,
            FontStyle.Italic,
            new Color(0.76f, 0.84f, 0.95f, 1f),
            30f,
            TextAnchor.MiddleLeft
        );

        RefreshModifierDropdownForCurrentAttack();
    }

    private void BuildBurstCadenceRow(Transform parent)
    {
        _burstCadenceRowObject = _ui.CreateHorizontalRow("BurstCadenceRow", parent, ModifierRowHeight, 8f, Color.clear);

        List<string> shot2Labels = new List<string>();
        shot2Labels.Add("Quick (0.58 seconds)");
        shot2Labels.Add("Medium (0.85 seconds)");
        shot2Labels.Add("Delayed (1.18 seconds)");

        List<string> shot3Labels = new List<string>();
        shot3Labels.Add("None (Two Shots Only)");
        shot3Labels.Add("Quick (0.58 seconds)");
        shot3Labels.Add("Medium (0.85 seconds)");
        shot3Labels.Add("Delayed (1.18 seconds)");

        _burstShot2Dropdown = CreateLabeledDropdown("BurstShot2Field", "SHOT 2 DELAY", _burstCadenceRowObject.transform, shot2Labels, 0, 1f);
        _burstShot2Dropdown.onValueChanged.AddListener(HandleBurstCadenceChanged);

        _burstShot3Dropdown = CreateLabeledDropdown("BurstShot3Field", "SHOT 3 DELAY", _burstCadenceRowObject.transform, shot3Labels, 3, 1f);
        _burstShot3Dropdown.onValueChanged.AddListener(HandleBurstCadenceChanged);

        RefreshBurstCadenceVisibility();
    }

    private void BuildThreatRow(Transform parent)
    {
        GameObject rowObject = _ui.CreateHorizontalRow("ThreatRow", parent, ThreatRowHeight, 10f, new Color(0.06f, 0.10f, 0.17f, 1f));
        UnityEngine.UI.HorizontalLayoutGroup rowLayout = rowObject.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(8, 8, 4, 4);

        _threatLabelText = _ui.CreateWidthLabel(
            "ThreatLabel",
            "Threat: 0",
            rowObject.transform,
            128f,
            13,
            FontStyle.Bold,
            new Color(0.92f, 0.94f, 0.98f, 1f),
            TextAnchor.MiddleLeft
        );

        RectTransform trackRect = _ui.CreatePanel("ThreatBarTrack", rowObject.transform, new Color(0.14f, 0.20f, 0.30f, 1f), false);
        UnityEngine.UI.LayoutElement trackElement = trackRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        trackElement.flexibleWidth = 1f;
        trackElement.preferredHeight = 12f;
        trackElement.minHeight = 12f;

        _threatFillRect = _ui.CreatePanel("ThreatBarFill", trackRect, new Color(0.28f, 0.78f, 0.45f, 1f), false);
        _threatFillRect.anchorMin = new Vector2(0f, 0f);
        _threatFillRect.anchorMax = new Vector2(0.5f, 1f);
        _threatFillRect.offsetMin = Vector2.zero;
        _threatFillRect.offsetMax = Vector2.zero;
        _threatFillImage = _threatFillRect.GetComponent<UnityEngine.UI.Image>();
    }

    private UnityEngine.UI.Dropdown CreateLabeledDropdown(
        string objectName,
        string fieldLabel,
        Transform parent,
        List<string> options,
        int initialIndex,
        float flexibleWidth)
    {
        GameObject container = new GameObject(objectName);
        container.transform.SetParent(parent, false);
        container.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement containerElement = container.AddComponent<UnityEngine.UI.LayoutElement>();
        containerElement.flexibleWidth = flexibleWidth;
        containerElement.minWidth = 72f;

        UnityEngine.UI.VerticalLayoutGroup containerLayout = container.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        containerLayout.spacing = 3f;
        containerLayout.childControlWidth = true;
        containerLayout.childControlHeight = true;
        containerLayout.childForceExpandWidth = true;
        containerLayout.childForceExpandHeight = false;

        _ui.CreateHeightLabel(
            "FieldLabel",
            fieldLabel,
            container.transform,
            11,
            FontStyle.Bold,
            new Color(0.58f, 0.72f, 0.90f, 1f),
            16f,
            TextAnchor.MiddleLeft
        );

        return _dropdownBuilder.CreateDropdown("Dropdown", container.transform, options, initialIndex, 0f, 30f, _dropdownStyle);
    }

    private void HandleConditionChanged(int selectedIndex)
    {
        _ruleData.conditionType = (BossConditionType)selectedIndex;
        NotifyRuleUpdated();
    }

    private void HandleRangeChanged(int selectedIndex)
    {
        _ruleData.conditionThreshold = _presets.GetRangeValue(selectedIndex);
        NotifyRuleUpdated();
    }

    private void HandleCommandChanged(int selectedIndex)
    {
        _ruleData.commandType = (BossCommandType)selectedIndex;
        RefreshModifierDropdownForCurrentAttack();
        NotifyRuleUpdated();
    }

    private void HandleModifierChanged(int selectedIndex)
    {
        if (_currentValidModifiers != null && selectedIndex >= 0 && selectedIndex < _currentValidModifiers.Count)
        {
            _ruleData.attackModifier = _currentValidModifiers[selectedIndex];
        }
        else
        {
            _ruleData.attackModifier = BossAttackModifier.None;
        }

        RefreshModifierHintText();
        RefreshBurstCadenceVisibility();
        NotifyRuleUpdated();
    }

    private void HandleBurstCadenceChanged(int selectedIndex)
    {
        if (_ruleData == null || _burstShot2Dropdown == null || _burstShot3Dropdown == null)
        {
            return;
        }

        int s2Idx = Mathf.Clamp(_burstShot2Dropdown.value, 0, Shot2DelayOptions.Length - 1);
        int s3Idx = Mathf.Clamp(_burstShot3Dropdown.value, 0, Shot3DelayOptions.Length - 1);

        float s2Delay = Shot2DelayOptions[s2Idx];
        float s3Delay = Shot3DelayOptions[s3Idx];

        if (s3Delay <= 0.01f)
        {
            _ruleData.customBurstDelays = new float[] { s2Delay };
        }
        else
        {
            _ruleData.customBurstDelays = new float[] { s2Delay, s3Delay };
        }

        NotifyRuleUpdated();
    }

    private void RefreshBurstCadenceVisibility()
    {
        if (_burstCadenceRowObject == null || _ruleData == null)
        {
            return;
        }

        bool showCadence = _ruleData.commandType == BossCommandType.FocusLens
            && _ruleData.attackModifier == BossAttackModifier.FocusLens_BurstFire;

        _burstCadenceRowObject.SetActive(showCadence);

        if (showCadence == false || _burstShot2Dropdown == null || _burstShot3Dropdown == null)
        {
            return;
        }

        float s2Val = 0.58f;
        float s3Val = 1.18f;
        if (_ruleData.customBurstDelays != null && _ruleData.customBurstDelays.Length >= 1)
        {
            s2Val = _ruleData.customBurstDelays[0];
            if (_ruleData.customBurstDelays.Length >= 2)
            {
                s3Val = _ruleData.customBurstDelays[1];
            }
            else
            {
                s3Val = 0f;
            }
        }

        int s2Idx = FindNearestFloatIndex(Shot2DelayOptions, s2Val);
        int s3Idx = FindNearestFloatIndex(Shot3DelayOptions, s3Val);

        _burstShot2Dropdown.SetValueWithoutNotify(s2Idx);
        _burstShot2Dropdown.RefreshShownValue();

        _burstShot3Dropdown.SetValueWithoutNotify(s3Idx);
        _burstShot3Dropdown.RefreshShownValue();
    }

    private int FindNearestFloatIndex(float[] values, float target)
    {
        int bestIdx = 0;
        float bestDiff = Mathf.Abs(values[0] - target);
        for (int i = 1; i < values.Length; i++)
        {
            float diff = Mathf.Abs(values[i] - target);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    private void RefreshModifierDropdownForCurrentAttack()
    {
        if (_ruleData == null || _presets == null || _presets.ModifierCatalog == null || _modifierDropdown == null)
        {
            return;
        }

        BossAttackModifierCatalog catalog = _presets.ModifierCatalog;
        _ruleData.attackModifier = catalog.SanitizeModifierForCommand(_ruleData.commandType, _ruleData.attackModifier);

        _currentValidModifiers = catalog.GetModifiersForCommand(_ruleData.commandType);
        List<string> labels = catalog.GetModifierLabelsForCommand(_ruleData.commandType);

        _modifierDropdown.ClearOptions();
        _modifierDropdown.AddOptions(labels);

        int selectedIdx = 0;
        for (int i = 0; i < _currentValidModifiers.Count; i++)
        {
            if (_currentValidModifiers[i] == _ruleData.attackModifier)
            {
                selectedIdx = i;
                break;
            }
        }

        if (_modifierDropdown.template != null)
        {
            float popupHeight = (labels.Count * ModifierItemHeight) + 6f;
            if (popupHeight < 34f)
            {
                popupHeight = 34f;
            }
            if (popupHeight > 240f)
            {
                popupHeight = 240f;
            }
            _modifierDropdown.template.sizeDelta = new Vector2(0f, popupHeight);
        }

        _modifierDropdown.SetValueWithoutNotify(selectedIdx);
        _modifierDropdown.RefreshShownValue();
        _modifierDropdown.interactable = labels.Count > 1;

        RefreshModifierHintText();
        RefreshBurstCadenceVisibility();
    }

    private void RefreshModifierHintText()
    {
        if (_modifierHintText == null || _ruleData == null || _presets == null || _presets.ModifierCatalog == null)
        {
            return;
        }

        string hint = _presets.ModifierCatalog.GetShortHint(_ruleData.commandType, _ruleData.attackModifier);
        _modifierHintText.text = hint;

        if (_ruleData.attackModifier == BossAttackModifier.None)
        {
            _modifierHintText.color = new Color(0.66f, 0.75f, 0.86f, 1f);
        }
        else
        {
            _modifierHintText.color = new Color(0.98f, 0.84f, 0.44f, 1f);
        }
    }

    private void HandleWindupChanged(int selectedIndex)
    {
        _ruleData.windupDuration = _presets.GetWindupValue(selectedIndex);
        NotifyRuleUpdated();
    }

    private void HandleDamageChanged(int selectedIndex)
    {
        _ruleData.damage = _presets.GetDamageValue(selectedIndex);
        NotifyRuleUpdated();
    }

    private void HandleRadiusChanged(int selectedIndex)
    {
        _ruleData.radius = _presets.GetRadiusValue(selectedIndex);
        NotifyRuleUpdated();
    }

    private void HandleCooldownChanged(int selectedIndex)
    {
        _ruleData.cooldownDuration = _presets.GetCooldownValue(selectedIndex);
        NotifyRuleUpdated();
    }

    private void HandleDeleteClicked()
    {
        if (OnDeleteRequested != null)
        {
            OnDeleteRequested.Invoke(this);
        }
    }

    private void NotifyRuleUpdated()
    {
        RefreshThreatDisplay();

        if (OnRuleChanged != null)
        {
            OnRuleChanged.Invoke(this);
        }
    }

    private void RefreshPhaseAccent()
    {
        if (_cardOutline == null || _ruleData == null)
        {
            return;
        }

        if (_ruleData.rulePhase == BossRulePhase.EnragedOnly)
        {
            _cardOutline.effectColor = new Color(0.92f, 0.24f, 0.38f, 0.90f);
        }
        else
        {
            _cardOutline.effectColor = new Color(0.28f, 0.55f, 0.88f, 0.75f);
        }
    }

    private void RefreshThreatDisplay()
    {
        if (_ruleData == null || _presets == null)
        {
            return;
        }

        int threatCost = _presets.CalculateThreatCost(_ruleData);
        _ruleData.threatCost = threatCost;

        if (_threatLabelText != null)
        {
            _threatLabelText.text = "Threat: " + threatCost.ToString();
        }

        float ratio = Mathf.Clamp01(threatCost / MaxRuleThreatVisual);

        if (_threatFillRect != null)
        {
            _threatFillRect.anchorMax = new Vector2(ratio, 1f);
        }

        if (_threatFillImage != null)
        {
            if (ratio >= 0.72f)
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
    }
}
