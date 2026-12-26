using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlueprintNodeView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float NodeWidth = 560f;
    private const float HeaderHeight = 32f;
    private const float DropdownRowHeight = 52f;
    private const float ThreatRowHeight = 26f;
    private const float MaxRuleThreatVisual = 55f;
    private const float EdgePadding = 12f;

    private BossRuleData _ruleData;
    private BossRulePresets _presets;
    private RectTransform _nodeRect;
    private RectTransform _workspaceRect;
    private Font _uiFont;
    private Sprite _whiteSprite;

    private UnityEngine.UI.Text _priorityBadgeText;
    private UnityEngine.UI.Text _threatLabelText;
    private UnityEngine.UI.Image _threatFillImage;
    private RectTransform _threatFillRect;
    private UnityEngine.UI.Outline _cardOutline;

    private UnityEngine.UI.Dropdown _conditionDropdown;
    private UnityEngine.UI.Dropdown _rangeDropdown;
    private UnityEngine.UI.Dropdown _phaseDropdown;
    private UnityEngine.UI.Dropdown _commandDropdown;
    private UnityEngine.UI.Dropdown _windupDropdown;
    private UnityEngine.UI.Dropdown _damageDropdown;
    private UnityEngine.UI.Dropdown _radiusDropdown;
    private UnityEngine.UI.Dropdown _cooldownDropdown;

    private float _enrageHealthRatio = 0.5f;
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
        _uiFont = uiFont;
        _whiteSprite = whiteSprite;
        _enrageHealthRatio = enrageHealthRatio;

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

    public void SetEnrageHealthRatio(float enrageHealthRatio)
    {
        _enrageHealthRatio = enrageHealthRatio;
        RefreshPhaseAccent();
        RefreshThreatDisplay();
    }

    public void SetPriorityRank(int rankNumber)
    {
        if (_priorityBadgeText != null)
        {
            _priorityBadgeText.text = "#" + rankNumber.ToString();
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

        UnityEngine.UI.Image cardBackground = gameObject.AddComponent<UnityEngine.UI.Image>();
        cardBackground.sprite = _whiteSprite;
        cardBackground.color = new Color(0.09f, 0.14f, 0.23f, 0.96f);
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
        BuildThreatRow(transform);
    }

    private void BuildHeaderRow(Transform parent)
    {
        GameObject headerObject = CreateHorizontalRow("HeaderRow", parent, HeaderHeight, 8f, new Color(0.13f, 0.22f, 0.36f, 1f));
        UnityEngine.UI.HorizontalLayoutGroup headerLayout = headerObject.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        headerLayout.padding = new RectOffset(8, 6, 4, 4);

        _priorityBadgeText = CreateRowLabel(
            "PriorityBadge",
            "#1",
            headerObject.transform,
            15,
            FontStyle.Bold,
            new Color(0.45f, 0.82f, 1f, 1f),
            34f,
            TextAnchor.MiddleLeft
        );

        GameObject titleObject = new GameObject("HeaderTitle");
        titleObject.transform.SetParent(headerObject.transform, false);
        titleObject.AddComponent<RectTransform>();
        UnityEngine.UI.LayoutElement titleElement = titleObject.AddComponent<UnityEngine.UI.LayoutElement>();
        titleElement.flexibleWidth = 1f;

        UnityEngine.UI.Text titleText = titleObject.AddComponent<UnityEngine.UI.Text>();
        titleText.font = _uiFont;
        titleText.text = "BOSS RULE  (Drag to move)";
        titleText.fontSize = 13;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleLeft;
        titleText.color = new Color(0.84f, 0.90f, 0.98f, 1f);
        titleText.raycastTarget = false;

        UnityEngine.UI.Button deleteButton = CreateSmallButton(
            "DeleteButton",
            "X",
            headerObject.transform,
            26f,
            24f,
            new Color(0.65f, 0.18f, 0.18f, 1f),
            new Color(0.82f, 0.24f, 0.24f, 1f)
        );
        deleteButton.onClick.AddListener(HandleDeleteClicked);
    }

    private void BuildConditionAndAttackRow(Transform parent)
    {
        GameObject rowObject = CreateHorizontalRow("SentenceRow", parent, DropdownRowHeight, 6f, Color.clear);

        _conditionDropdown = CreateLabeledDropdown(
            "ConditionField",
            "IF",
            rowObject.transform,
            _presets.ConditionLabels,
            (int)_ruleData.conditionType,
            1.2f
        );
        _conditionDropdown.onValueChanged.AddListener(HandleConditionChanged);

        _rangeDropdown = CreateLabeledDropdown(
            "RangeField",
            "RANGE",
            rowObject.transform,
            _presets.RangeLabels,
            _presets.GetRangeIndex(_ruleData.conditionThreshold),
            0.75f
        );
        _rangeDropdown.onValueChanged.AddListener(HandleRangeChanged);

        _phaseDropdown = CreateLabeledDropdown(
            "PhaseField",
            "PHASE",
            rowObject.transform,
            _presets.PhaseLabels,
            (int)_ruleData.rulePhase,
            1.05f
        );
        _phaseDropdown.onValueChanged.AddListener(HandlePhaseChanged);

        _commandDropdown = CreateLabeledDropdown(
            "CommandField",
            "THEN ATTACK",
            rowObject.transform,
            _presets.CommandLabels,
            (int)_ruleData.commandType,
            1.05f
        );
        _commandDropdown.onValueChanged.AddListener(HandleCommandChanged);
    }

    private void BuildTuningDropdownRow(Transform parent)
    {
        GameObject rowObject = CreateHorizontalRow("TuningRow", parent, DropdownRowHeight, 6f, Color.clear);

        _windupDropdown = CreateLabeledDropdown(
            "WindupField",
            "WINDUP",
            rowObject.transform,
            _presets.WindupLabels,
            _presets.GetWindupIndex(_ruleData.windupDuration),
            1f
        );
        _windupDropdown.onValueChanged.AddListener(HandleWindupChanged);

        _damageDropdown = CreateLabeledDropdown(
            "DamageField",
            "DAMAGE",
            rowObject.transform,
            _presets.DamageLabels,
            _presets.GetDamageIndex(_ruleData.damage),
            1f
        );
        _damageDropdown.onValueChanged.AddListener(HandleDamageChanged);

        _radiusDropdown = CreateLabeledDropdown(
            "RadiusField",
            "SIZE",
            rowObject.transform,
            _presets.RadiusLabels,
            _presets.GetRadiusIndex(_ruleData.radius),
            1f
        );
        _radiusDropdown.onValueChanged.AddListener(HandleRadiusChanged);

        _cooldownDropdown = CreateLabeledDropdown(
            "CooldownField",
            "COOLDOWN",
            rowObject.transform,
            _presets.CooldownLabels,
            _presets.GetCooldownIndex(_ruleData.cooldownDuration),
            1f
        );
        _cooldownDropdown.onValueChanged.AddListener(HandleCooldownChanged);
    }

    private void BuildThreatRow(Transform parent)
    {
        GameObject rowObject = CreateHorizontalRow("ThreatRow", parent, ThreatRowHeight, 10f, new Color(0.06f, 0.10f, 0.17f, 1f));
        UnityEngine.UI.HorizontalLayoutGroup rowLayout = rowObject.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(8, 8, 4, 4);

        _threatLabelText = CreateRowLabel(
            "ThreatLabel",
            "Threat: 0",
            rowObject.transform,
            13,
            FontStyle.Bold,
            new Color(0.92f, 0.94f, 0.98f, 1f),
            128f,
            TextAnchor.MiddleLeft
        );

        GameObject barTrack = new GameObject("ThreatBarTrack");
        barTrack.transform.SetParent(rowObject.transform, false);
        barTrack.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement trackElement = barTrack.AddComponent<UnityEngine.UI.LayoutElement>();
        trackElement.flexibleWidth = 1f;
        trackElement.preferredHeight = 12f;
        trackElement.minHeight = 12f;

        UnityEngine.UI.Image trackImage = barTrack.AddComponent<UnityEngine.UI.Image>();
        trackImage.sprite = _whiteSprite;
        trackImage.color = new Color(0.14f, 0.20f, 0.30f, 1f);
        trackImage.raycastTarget = false;

        GameObject barFill = new GameObject("ThreatBarFill");
        barFill.transform.SetParent(barTrack.transform, false);
        _threatFillRect = barFill.AddComponent<RectTransform>();
        _threatFillRect.anchorMin = new Vector2(0f, 0f);
        _threatFillRect.anchorMax = new Vector2(0.5f, 1f);
        _threatFillRect.offsetMin = Vector2.zero;
        _threatFillRect.offsetMax = Vector2.zero;

        _threatFillImage = barFill.AddComponent<UnityEngine.UI.Image>();
        _threatFillImage.sprite = _whiteSprite;
        _threatFillImage.color = new Color(0.28f, 0.78f, 0.45f, 1f);
        _threatFillImage.raycastTarget = false;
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

    private void HandlePhaseChanged(int selectedIndex)
    {
        _ruleData.rulePhase = (BossRulePhase)selectedIndex;
        RefreshPhaseAccent();
        NotifyRuleUpdated();
    }

    private void HandleCommandChanged(int selectedIndex)
    {
        _ruleData.commandType = (BossCommandType)selectedIndex;
        NotifyRuleUpdated();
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
            if (_enrageHealthRatio <= 0.001f)
            {
                _cardOutline.effectColor = new Color(0.55f, 0.55f, 0.62f, 0.70f);
            }
            else
            {
                _cardOutline.effectColor = new Color(0.92f, 0.28f, 0.65f, 0.92f);
            }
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

        int threatCost = _presets.CalculateThreatCost(_ruleData, _enrageHealthRatio);
        _ruleData.threatCost = threatCost;

        if (_threatLabelText != null)
        {
            if (_ruleData.rulePhase == BossRulePhase.EnragedOnly && _enrageHealthRatio <= 0.001f)
            {
                _threatLabelText.text = "Threat: 0 (Off)";
            }
            else
            {
                _threatLabelText.text = "Threat: " + threatCost.ToString();
            }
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

    private GameObject CreateHorizontalRow(string objectName, Transform parent, float height, float spacing, Color backgroundColor)
    {
        GameObject rowObject = new GameObject(objectName);
        rowObject.transform.SetParent(parent, false);
        rowObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = rowObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;

        if (backgroundColor.a > 0f)
        {
            UnityEngine.UI.Image bgImage = rowObject.AddComponent<UnityEngine.UI.Image>();
            bgImage.sprite = _whiteSprite;
            bgImage.color = backgroundColor;
            bgImage.raycastTarget = false;
        }

        UnityEngine.UI.HorizontalLayoutGroup layout = rowObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;

        return rowObject;
    }

    private UnityEngine.UI.Text CreateRowLabel(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        FontStyle fontStyle,
        Color color,
        float width,
        TextAnchor alignment)
    {
        GameObject labelObject = new GameObject(objectName);
        labelObject.transform.SetParent(parent, false);
        labelObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = labelObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Text textComponent = labelObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = content;
        textComponent.fontSize = fontSize;
        textComponent.fontStyle = fontStyle;
        textComponent.color = color;
        textComponent.alignment = alignment;
        textComponent.raycastTarget = false;

        return textComponent;
    }

    private UnityEngine.UI.Button CreateSmallButton(
        string objectName,
        string label,
        Transform parent,
        float width,
        float height,
        Color normalColor,
        Color hoverColor)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);
        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;
        element.preferredHeight = height;
        element.minHeight = height;

        UnityEngine.UI.Image image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = _whiteSprite;
        image.color = Color.white;
        image.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;

        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = hoverColor;
        colors.pressedColor = normalColor * 0.8f;
        colors.selectedColor = hoverColor;
        button.colors = colors;

        GameObject textObject = new GameObject("Label");
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        StretchFull(textRect);

        UnityEngine.UI.Text textComponent = textObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = label;
        textComponent.fontSize = 13;
        textComponent.fontStyle = FontStyle.Bold;
        textComponent.color = Color.white;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.raycastTarget = false;

        return button;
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

        GameObject captionLabelObject = new GameObject("FieldLabel");
        captionLabelObject.transform.SetParent(container.transform, false);
        captionLabelObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement labelElement = captionLabelObject.AddComponent<UnityEngine.UI.LayoutElement>();
        labelElement.preferredHeight = 16f;
        labelElement.minHeight = 16f;

        UnityEngine.UI.Text labelText = captionLabelObject.AddComponent<UnityEngine.UI.Text>();
        labelText.font = _uiFont;
        labelText.text = fieldLabel;
        labelText.fontSize = 11;
        labelText.fontStyle = FontStyle.Bold;
        labelText.color = new Color(0.58f, 0.72f, 0.90f, 1f);
        labelText.alignment = TextAnchor.MiddleLeft;
        labelText.raycastTarget = false;

        UnityEngine.UI.Dropdown dropdown = CreateDropdownControl(container.transform, options, initialIndex);
        return dropdown;
    }

    private UnityEngine.UI.Dropdown CreateDropdownControl(Transform parent, List<string> options, int initialIndex)
    {
        GameObject dropdownObject = new GameObject("Dropdown");
        dropdownObject.transform.SetParent(parent, false);
        dropdownObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement dropdownElement = dropdownObject.AddComponent<UnityEngine.UI.LayoutElement>();
        dropdownElement.preferredHeight = 30f;
        dropdownElement.minHeight = 30f;

        UnityEngine.UI.Image backgroundImage = dropdownObject.AddComponent<UnityEngine.UI.Image>();
        backgroundImage.sprite = _whiteSprite;
        backgroundImage.color = Color.white;
        backgroundImage.raycastTarget = true;

        UnityEngine.UI.Dropdown dropdown = dropdownObject.AddComponent<UnityEngine.UI.Dropdown>();
        dropdown.targetGraphic = backgroundImage;

        UnityEngine.UI.ColorBlock colors = dropdown.colors;
        colors.normalColor = new Color(0.15f, 0.22f, 0.34f, 1f);
        colors.highlightedColor = new Color(0.21f, 0.31f, 0.47f, 1f);
        colors.pressedColor = new Color(0.12f, 0.18f, 0.28f, 1f);
        colors.selectedColor = new Color(0.19f, 0.28f, 0.43f, 1f);
        dropdown.colors = colors;

        // Selected value label
        GameObject captionObject = new GameObject("Label");
        captionObject.transform.SetParent(dropdownObject.transform, false);
        RectTransform captionRect = captionObject.AddComponent<RectTransform>();
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = new Vector2(8f, 2f);
        captionRect.offsetMax = new Vector2(-22f, -2f);

        UnityEngine.UI.Text captionText = captionObject.AddComponent<UnityEngine.UI.Text>();
        captionText.font = _uiFont;
        captionText.fontSize = 13;
        captionText.color = new Color(0.95f, 0.97f, 1f, 1f);
        captionText.alignment = TextAnchor.MiddleLeft;
        captionText.raycastTarget = false;

        // Dropdown arrow indicator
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
        arrowText.color = new Color(0.66f, 0.78f, 0.95f, 1f);
        arrowText.alignment = TextAnchor.MiddleCenter;
        arrowText.raycastTarget = false;

        // Popup Template
        GameObject templateObject = new GameObject("Template");
        templateObject.transform.SetParent(dropdownObject.transform, false);
        RectTransform templateRect = templateObject.AddComponent<RectTransform>();
        templateRect.anchorMin = new Vector2(0f, 0f);
        templateRect.anchorMax = new Vector2(1f, 0f);
        templateRect.pivot = new Vector2(0.5f, 1f);
        templateRect.anchoredPosition = new Vector2(0f, -2f);
        templateRect.sizeDelta = new Vector2(0f, 110f);

        UnityEngine.UI.Image templateImage = templateObject.AddComponent<UnityEngine.UI.Image>();
        templateImage.sprite = _whiteSprite;
        templateImage.color = new Color(0.10f, 0.16f, 0.26f, 0.98f);
        templateImage.raycastTarget = true;

        UnityEngine.UI.ScrollRect scrollRect = templateObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;

        // Viewport
        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(templateObject.transform, false);
        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        StretchFull(viewportRect);
        viewportObject.AddComponent<UnityEngine.UI.RectMask2D>();

        // Content
        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);
        RectTransform contentRect = contentObject.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 28f);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;

        // Item Template
        GameObject itemObject = new GameObject("Item");
        itemObject.transform.SetParent(contentObject.transform, false);
        RectTransform itemRect = itemObject.AddComponent<RectTransform>();
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(1f, 0.5f);
        itemRect.pivot = new Vector2(0.5f, 0.5f);
        itemRect.sizeDelta = new Vector2(0f, 28f);

        UnityEngine.UI.Toggle itemToggle = itemObject.AddComponent<UnityEngine.UI.Toggle>();

        GameObject itemBackgroundObject = new GameObject("Item Background");
        itemBackgroundObject.transform.SetParent(itemObject.transform, false);
        RectTransform itemBgRect = itemBackgroundObject.AddComponent<RectTransform>();
        StretchFull(itemBgRect);
        UnityEngine.UI.Image itemBgImage = itemBackgroundObject.AddComponent<UnityEngine.UI.Image>();
        itemBgImage.sprite = _whiteSprite;
        itemBgImage.color = new Color(0.14f, 0.21f, 0.33f, 1f);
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
        checkmarkImage.color = new Color(0.35f, 0.78f, 1f, 1f);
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

    private void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
