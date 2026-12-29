using UnityEngine;

public class BossBuilderLayout
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float TopBarHeight = 64f;
    private const float StatusBarHeight = 32f;
    private const float PaneBannerHeight = 28f;

    private RectTransform _canvasRect;

    private RectTransform _baseWorkspaceRect;
    private RectTransform _baseNodesContainerRect;
    private BossGraphWireLayer _baseWireLayer;
    private UnityEngine.UI.Text _baseEmptyHintText;
    private UnityEngine.UI.RawImage _baseGridRawImage;
    private BlueprintSurfaceTarget _baseSurfaceTarget;
    private UnityEngine.UI.Text _baseBannerText;

    private RectTransform _enrageWorkspaceRect;
    private RectTransform _enrageNodesContainerRect;
    private BossGraphWireLayer _enrageWireLayer;
    private UnityEngine.UI.Text _enrageEmptyHintText;
    private UnityEngine.UI.RawImage _enrageGridRawImage;
    private BlueprintSurfaceTarget _enrageSurfaceTarget;
    private UnityEngine.UI.Text _enrageBannerText;
    private GameObject _splitDividerObject;

    private UnityEngine.UI.Button _backButton;
    private UnityEngine.UI.InputField _nameInputField;
    private UnityEngine.UI.Button _addNodeButton;
    private UnityEngine.UI.Text _addNodeButtonLabel;
    private UnityEngine.UI.Dropdown _enrageThresholdDropdown;
    private UnityEngine.UI.Dropdown _enrageModifierDropdown;
    private UnityEngine.UI.Button _mirrorToEnrageButton;
    private UnityEngine.UI.Dropdown _healPunishDropdown;
    private UnityEngine.UI.Dropdown _paceDropdown;
    private UnityEngine.UI.Text _baseThreatText;
    private UnityEngine.UI.Text _enrageThreatText;
    private UnityEngine.UI.Button _copyJsonButton;
    private UnityEngine.UI.Button _saveButton;
    private UnityEngine.UI.Text _statusText;

    public RectTransform CanvasRect { get { return _canvasRect; } }
    public RectTransform BaseWorkspaceRect { get { return _baseWorkspaceRect; } }
    public RectTransform BaseNodesContainerRect { get { return _baseNodesContainerRect; } }
    public BossGraphWireLayer BaseWireLayer { get { return _baseWireLayer; } }
    public UnityEngine.UI.RawImage BaseGridRawImage { get { return _baseGridRawImage; } }
    public BlueprintSurfaceTarget BaseSurfaceTarget { get { return _baseSurfaceTarget; } }

    public RectTransform EnrageWorkspaceRect { get { return _enrageWorkspaceRect; } }
    public RectTransform EnrageNodesContainerRect { get { return _enrageNodesContainerRect; } }
    public BossGraphWireLayer EnrageWireLayer { get { return _enrageWireLayer; } }
    public UnityEngine.UI.RawImage EnrageGridRawImage { get { return _enrageGridRawImage; } }
    public BlueprintSurfaceTarget EnrageSurfaceTarget { get { return _enrageSurfaceTarget; } }

    public UnityEngine.UI.Button BackButton { get { return _backButton; } }
    public UnityEngine.UI.InputField NameInputField { get { return _nameInputField; } }
    public UnityEngine.UI.Button AddNodeButton { get { return _addNodeButton; } }
    public UnityEngine.UI.Text AddNodeButtonLabel { get { return _addNodeButtonLabel; } }
    public UnityEngine.UI.Dropdown EnrageThresholdDropdown { get { return _enrageThresholdDropdown; } }
    public UnityEngine.UI.Dropdown EnrageModifierDropdown { get { return _enrageModifierDropdown; } }
    public UnityEngine.UI.Button MirrorToEnrageButton { get { return _mirrorToEnrageButton; } }
    public UnityEngine.UI.Dropdown HealPunishDropdown { get { return _healPunishDropdown; } }
    public UnityEngine.UI.Dropdown PaceDropdown { get { return _paceDropdown; } }
    public UnityEngine.UI.Text BaseThreatText { get { return _baseThreatText; } }
    public UnityEngine.UI.Text EnrageThreatText { get { return _enrageThreatText; } }
    public UnityEngine.UI.Button CopyJsonButton { get { return _copyJsonButton; } }
    public UnityEngine.UI.Button SaveButton { get { return _saveButton; } }
    public UnityEngine.UI.Text StatusText { get { return _statusText; } }

    public void Build(
        Transform parent,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        BlueprintTextures textures,
        BossRulePresets presets,
        BossBlueprintData workingBlueprint,
        string defaultBlueprintName)
    {
        GameObject canvasObject = ui.CreateOverlayCanvas("BossBuilderCanvas", parent, ReferenceWidth, ReferenceHeight);
        _canvasRect = canvasObject.GetComponent<RectTransform>();
        BuildSplitWorkspaces(canvasObject.transform, ui, textures);
        BuildTopToolbar(canvasObject.transform, ui, dropdownBuilder, presets, workingBlueprint, defaultBlueprintName);
        BuildStatusBar(canvasObject.transform, ui);

        bool isEnrageEnabled = false;
        float initialRatio = 0.5f;
        if (workingBlueprint != null)
        {
            initialRatio = workingBlueprint.enrageHealthRatio;
            if (initialRatio > 0.001f)
            {
                isEnrageEnabled = true;
            }
        }
        SetSplitMode(isEnrageEnabled, initialRatio);
    }

    public void SetSplitMode(bool isEnrageEnabled, float enrageHealthRatio)
    {
        if (_baseWorkspaceRect != null)
        {
            if (isEnrageEnabled == true)
            {
                _baseWorkspaceRect.anchorMin = new Vector2(0f, 0f);
                _baseWorkspaceRect.anchorMax = new Vector2(0.5f, 1f);
            }
            else
            {
                _baseWorkspaceRect.anchorMin = new Vector2(0f, 0f);
                _baseWorkspaceRect.anchorMax = new Vector2(1f, 1f);
            }
            _baseWorkspaceRect.offsetMin = Vector2.zero;
            _baseWorkspaceRect.offsetMax = Vector2.zero;
        }

        if (_enrageWorkspaceRect != null)
        {
            _enrageWorkspaceRect.gameObject.SetActive(isEnrageEnabled);
        }

        if (_splitDividerObject != null)
        {
            _splitDividerObject.SetActive(isEnrageEnabled);
        }

        if (_mirrorToEnrageButton != null)
        {
            _mirrorToEnrageButton.gameObject.SetActive(isEnrageEnabled);
            _mirrorToEnrageButton.interactable = isEnrageEnabled;
        }

        if (_enrageThreatText != null)
        {
            _enrageThreatText.gameObject.SetActive(isEnrageEnabled);
        }

        if (_baseBannerText != null)
        {
            if (isEnrageEnabled == true)
            {
                _baseBannerText.text = "PHASE 1  -  STANDARD MOVESET";
            }
            else
            {
                _baseBannerText.text = "BOSS MOVESET  (NO ENRAGE)";
            }
        }

        if (_enrageBannerText != null)
        {
            int pct = Mathf.RoundToInt(enrageHealthRatio * 100f);
            _enrageBannerText.text = "PHASE 2  -  ENRAGED MOVESET  (AT " + pct.ToString() + "% HEALTH)";
        }
    }

    public void SetEmptyHintVisibility(bool showBaseHint, bool showEnrageHint)
    {
        if (_baseEmptyHintText != null)
        {
            _baseEmptyHintText.gameObject.SetActive(showBaseHint);
        }

        if (_enrageEmptyHintText != null)
        {
            _enrageEmptyHintText.gameObject.SetActive(showEnrageHint);
        }
    }

    private void BuildSplitWorkspaces(Transform canvasTransform, ProceduralUiFactory ui, BlueprintTextures textures)
    {
        GameObject containerObj = new GameObject("WorkspacesContainer");
        containerObj.transform.SetParent(canvasTransform, false);

        RectTransform containerRect = containerObj.AddComponent<RectTransform>();
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = new Vector2(0f, StatusBarHeight);
        containerRect.offsetMax = new Vector2(0f, -TopBarHeight);

        // Left Half: Blue Phase 1 (Base) Workspace
        BuildWorkspacePane(
            "BaseWorkspace",
            containerRect,
            ui,
            textures.GridTexture,
            new Vector2(0f, 0f),
            new Vector2(0.5f, 1f),
            new Color(0.08f, 0.16f, 0.28f, 0.92f),
            new Color(0.62f, 0.84f, 1.0f, 1f),
            "PHASE 1  -  STANDARD MOVESET",
            out _baseWorkspaceRect,
            out _baseGridRawImage,
            out _baseSurfaceTarget,
            out _baseNodesContainerRect,
            out _baseWireLayer,
            out _baseEmptyHintText,
            out _baseBannerText
        );

        // Right Half: Crimson-Maroon Phase 2 (Enraged) Workspace
        BuildWorkspacePane(
            "EnrageWorkspace",
            containerRect,
            ui,
            textures.EnrageGridTexture,
            new Vector2(0.5f, 0f),
            new Vector2(1f, 1f),
            new Color(0.28f, 0.08f, 0.12f, 0.94f),
            new Color(1.0f, 0.58f, 0.64f, 1f),
            "PHASE 2  -  ENRAGED MOVESET",
            out _enrageWorkspaceRect,
            out _enrageGridRawImage,
            out _enrageSurfaceTarget,
            out _enrageNodesContainerRect,
            out _enrageWireLayer,
            out _enrageEmptyHintText,
            out _enrageBannerText
        );

        // Sleek 4px center divider between Phase 1 and Phase 2
        RectTransform dividerRect = ui.CreatePanel("SplitDivider", containerRect, new Color(0.86f, 0.24f, 0.38f, 0.88f), false);
        dividerRect.anchorMin = new Vector2(0.5f, 0f);
        dividerRect.anchorMax = new Vector2(0.5f, 1f);
        dividerRect.pivot = new Vector2(0.5f, 0.5f);
        dividerRect.anchoredPosition = Vector2.zero;
        dividerRect.sizeDelta = new Vector2(4f, 0f);
        _splitDividerObject = dividerRect.gameObject;
    }

    private void BuildWorkspacePane(
        string paneName,
        Transform parent,
        ProceduralUiFactory ui,
        Texture2D gridTexture,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color bannerBgColor,
        Color bannerTextColor,
        string initialBannerLabel,
        out RectTransform paneRect,
        out UnityEngine.UI.RawImage gridImage,
        out BlueprintSurfaceTarget surfaceTarget,
        out RectTransform nodesLayerRect,
        out BossGraphWireLayer wireLayer,
        out UnityEngine.UI.Text emptyHintText,
        out UnityEngine.UI.Text bannerText)
    {
        GameObject paneObj = new GameObject(paneName);
        paneObj.transform.SetParent(parent, false);

        paneRect = paneObj.AddComponent<RectTransform>();
        paneRect.anchorMin = anchorMin;
        paneRect.anchorMax = anchorMax;
        paneRect.offsetMin = Vector2.zero;
        paneRect.offsetMax = Vector2.zero;

        gridImage = paneObj.AddComponent<UnityEngine.UI.RawImage>();
        gridImage.texture = gridTexture;
        gridImage.color = Color.white;
        gridImage.raycastTarget = false;

        // Subtle header ribbon at top of pane
        RectTransform bannerRect = ui.CreatePanel(paneName + "_Banner", paneRect, bannerBgColor, false);
        bannerRect.anchorMin = new Vector2(0f, 1f);
        bannerRect.anchorMax = new Vector2(1f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = Vector2.zero;
        bannerRect.sizeDelta = new Vector2(0f, PaneBannerHeight);

        GameObject bannerTextObj = new GameObject("BannerText");
        bannerTextObj.transform.SetParent(bannerRect, false);
        RectTransform bannerTextRect = bannerTextObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(bannerTextRect);

        bannerText = bannerTextObj.AddComponent<UnityEngine.UI.Text>();
        bannerText.font = ui.UiFont;
        bannerText.text = initialBannerLabel;
        bannerText.fontSize = 13;
        bannerText.fontStyle = FontStyle.Bold;
        bannerText.color = bannerTextColor;
        bannerText.alignment = TextAnchor.MiddleCenter;
        bannerText.raycastTarget = false;

        // Scrollable viewport strictly below banner
        GameObject scrollObj = new GameObject(paneName + "_ScrollView");
        scrollObj.transform.SetParent(paneRect, false);
        RectTransform scrollRectTransform = scrollObj.AddComponent<RectTransform>();
        scrollRectTransform.anchorMin = Vector2.zero;
        scrollRectTransform.anchorMax = Vector2.one;
        scrollRectTransform.offsetMin = Vector2.zero;
        scrollRectTransform.offsetMax = new Vector2(0f, -PaneBannerHeight);

        UnityEngine.UI.ScrollRect scrollRect = scrollObj.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 42f;
        scrollRect.inertia = true;

        GameObject viewportObj = new GameObject(paneName + "_Viewport");
        viewportObj.transform.SetParent(scrollRectTransform, false);
        RectTransform viewportRect = viewportObj.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = new Vector2(-12f, 0f);
        viewportObj.AddComponent<UnityEngine.UI.RectMask2D>();

        // Visible vertical scrollbar docked on right edge of workspace
        bool isEnragePane = paneName.IndexOf("Enrage") >= 0;
        UnityEngine.UI.Scrollbar verticalBar = BuildWorkspaceScrollbar(
            paneName + "_Scrollbar",
            scrollRectTransform,
            ui,
            isEnragePane
        );

        // Scrollable content canvas (top-center pivot so rows grow cleanly downward)
        GameObject nodesObj = new GameObject(paneName + "_Nodes");
        nodesObj.transform.SetParent(viewportRect, false);

        nodesLayerRect = nodesObj.AddComponent<RectTransform>();
        nodesLayerRect.anchorMin = new Vector2(0f, 1f);
        nodesLayerRect.anchorMax = new Vector2(1f, 1f);
        nodesLayerRect.pivot = new Vector2(0.5f, 1f);
        nodesLayerRect.anchoredPosition = Vector2.zero;
        nodesLayerRect.sizeDelta = new Vector2(0f, 1600f);

        UnityEngine.UI.Image surfaceCatcher = nodesObj.AddComponent<UnityEngine.UI.Image>();
        surfaceCatcher.sprite = ui.WhiteSprite;
        surfaceCatcher.color = new Color(0f, 0f, 0f, 0.001f);
        surfaceCatcher.raycastTarget = true;
        surfaceTarget = nodesObj.AddComponent<BlueprintSurfaceTarget>();

        scrollRect.viewport = viewportRect;
        scrollRect.content = nodesLayerRect;
        scrollRect.verticalScrollbar = verticalBar;
        scrollRect.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.verticalScrollbarSpacing = 0f;

        // Wire layer behind all blocks inside scrollable content
        GameObject wiresObj = new GameObject(paneName + "_Wires");
        wiresObj.transform.SetParent(nodesLayerRect, false);
        RectTransform wiresRect = wiresObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(wiresRect);
        wiresRect.pivot = new Vector2(0.5f, 1f);
        wiresObj.AddComponent<CanvasRenderer>();
        wireLayer = wiresObj.AddComponent<BossGraphWireLayer>();
        if (ui.WhiteSprite != null)
        {
            wireLayer.SetWireTexture(ui.WhiteSprite.texture);
        }
        wireLayer.raycastTarget = false;

        // Subtle watermark prompt centered in viewport when pane is empty
        GameObject hintObj = new GameObject(paneName + "_EmptyHint");
        hintObj.transform.SetParent(viewportRect, false);
        RectTransform hintRect = hintObj.AddComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.5f);
        hintRect.anchorMax = new Vector2(0.5f, 0.5f);
        hintRect.pivot = new Vector2(0.5f, 0.5f);
        hintRect.sizeDelta = new Vector2(460f, 64f);
        hintRect.anchoredPosition = Vector2.zero;

        emptyHintText = hintObj.AddComponent<UnityEngine.UI.Text>();
        emptyHintText.font = ui.UiFont;
        emptyHintText.text = "Right-click anywhere here to insert a Condition, Action, or Modifier block.\nConnect Condition to Action to build an active boss rule.";
        emptyHintText.fontSize = 14;
        emptyHintText.fontStyle = FontStyle.Italic;
        emptyHintText.color = new Color(0.75f, 0.84f, 0.96f, 0.42f);
        emptyHintText.alignment = TextAnchor.MiddleCenter;
        emptyHintText.raycastTarget = false;
    }

    private UnityEngine.UI.Scrollbar BuildWorkspaceScrollbar(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        bool isEnragePane)
    {
        Color trackColor = new Color(0.05f, 0.09f, 0.16f, 0.92f);
        Color handleNormal = new Color(0.28f, 0.56f, 0.86f, 0.85f);
        Color handleHover = new Color(0.40f, 0.72f, 1.0f, 0.98f);
        if (isEnragePane == true)
        {
            trackColor = new Color(0.16f, 0.05f, 0.08f, 0.92f);
            handleNormal = new Color(0.84f, 0.26f, 0.40f, 0.85f);
            handleHover = new Color(1.0f, 0.40f, 0.54f, 0.98f);
        }

        RectTransform trackRect = ui.CreatePanel(objectName, parent, trackColor, true);
        trackRect.anchorMin = new Vector2(1f, 0f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.anchoredPosition = Vector2.zero;
        trackRect.sizeDelta = new Vector2(12f, 0f);

        GameObject slidingAreaObj = new GameObject("SlidingArea");
        slidingAreaObj.transform.SetParent(trackRect, false);
        RectTransform slidingRect = slidingAreaObj.AddComponent<RectTransform>();
        slidingRect.anchorMin = Vector2.zero;
        slidingRect.anchorMax = Vector2.one;
        slidingRect.offsetMin = new Vector2(2f, 4f);
        slidingRect.offsetMax = new Vector2(-2f, -4f);

        RectTransform handleRect = ui.CreatePanel("Handle", slidingRect, Color.white, true);
        ProceduralUiFactory.StretchFull(handleRect);

        UnityEngine.UI.Scrollbar scrollbar = trackRect.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
        scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleRect.GetComponent<UnityEngine.UI.Image>();

        UnityEngine.UI.ColorBlock colors = scrollbar.colors;
        colors.normalColor = handleNormal;
        colors.highlightedColor = handleHover;
        colors.pressedColor = handleHover;
        colors.selectedColor = handleHover;
        colors.fadeDuration = 0.08f;
        scrollbar.colors = colors;

        return scrollbar;
    }

    private void BuildTopToolbar(
        Transform canvasTransform,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        BossRulePresets presets,
        BossBlueprintData workingBlueprint,
        string defaultBlueprintName)
    {
        RectTransform topBarRect = ui.CreatePanel("TopToolbar", canvasTransform, new Color(0.08f, 0.11f, 0.18f, 0.98f), true);
        topBarRect.anchorMin = new Vector2(0f, 1f);
        topBarRect.anchorMax = new Vector2(1f, 1f);
        topBarRect.pivot = new Vector2(0.5f, 1f);
        topBarRect.anchoredPosition = Vector2.zero;
        topBarRect.sizeDelta = new Vector2(0f, TopBarHeight);

        UnityEngine.UI.HorizontalLayoutGroup barLayout = topBarRect.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        barLayout.padding = new RectOffset(14, 14, 10, 10);
        barLayout.spacing = 10f;
        barLayout.childAlignment = TextAnchor.MiddleLeft;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = true;

        _backButton = CreateToolbarButton(
            ui,
            "BackButton",
            "Main Menu",
            topBarRect,
            104f,
            new Color(0.18f, 0.22f, 0.30f, 1f),
            new Color(0.26f, 0.31f, 0.42f, 1f)
        );

        _nameInputField = ui.CreateInputField(
            "BlueprintNameInput",
            topBarRect,
            defaultBlueprintName,
            "Boss name...",
            140f,
            32
        );

        BuildToolTray(topBarRect, ui, dropdownBuilder, presets, workingBlueprint);
        BuildDualThreatMeters(topBarRect, ui);

        _copyJsonButton = CreateToolbarButton(
            ui,
            "CopyJsonButton",
            "Copy Boss Code",
            topBarRect,
            134f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.34f, 0.48f, 1f)
        );

        _saveButton = CreateToolbarButton(
            ui,
            "SaveButton",
            "Save",
            topBarRect,
            84f,
            new Color(0.18f, 0.52f, 0.34f, 1f),
            new Color(0.24f, 0.65f, 0.43f, 1f)
        );
    }

    private void BuildToolTray(
        Transform topBarTransform,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        BossRulePresets presets,
        BossBlueprintData workingBlueprint)
    {
        GameObject toolTrayObject = new GameObject("ToolTray");
        toolTrayObject.transform.SetParent(topBarTransform, false);
        toolTrayObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement trayElement = toolTrayObject.AddComponent<UnityEngine.UI.LayoutElement>();
        trayElement.flexibleWidth = 1f;

        UnityEngine.UI.HorizontalLayoutGroup trayLayout = toolTrayObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        trayLayout.padding = new RectOffset(6, 6, 0, 0);
        trayLayout.spacing = 5f;
        trayLayout.childAlignment = TextAnchor.MiddleLeft;
        trayLayout.childControlWidth = true;
        trayLayout.childControlHeight = true;
        trayLayout.childForceExpandWidth = false;
        trayLayout.childForceExpandHeight = true;

        _addNodeButton = CreateToolbarButton(
            ui,
            "AddNodeButton",
            "+ Insert Block",
            toolTrayObject.transform,
            124f,
            new Color(0.18f, 0.36f, 0.58f, 1f),
            new Color(0.24f, 0.46f, 0.72f, 1f)
        );
        _addNodeButtonLabel = _addNodeButton.GetComponentInChildren<UnityEngine.UI.Text>();

        ui.CreateWidthLabel(
            "EnrageThresholdLabel",
            "Enrage:",
            toolTrayObject.transform,
            56f,
            13,
            FontStyle.Bold,
            new Color(0.95f, 0.46f, 0.56f, 1f),
            TextAnchor.MiddleRight
        );

        ProceduralDropdownStyle enrageStyle = ProceduralDropdownStyle.CreateToolbarEnrageStyle();

        _enrageThresholdDropdown = dropdownBuilder.CreateDropdown(
            "EnrageThresholdDropdown",
            toolTrayObject.transform,
            presets.EnrageThresholdLabels,
            presets.GetEnrageThresholdIndex(workingBlueprint.enrageHealthRatio),
            138f,
            0f,
            enrageStyle
        );

        ui.CreateWidthLabel(
            "EnrageModifierLabel",
            "Bonus:",
            toolTrayObject.transform,
            52f,
            13,
            FontStyle.Bold,
            new Color(0.95f, 0.46f, 0.56f, 1f),
            TextAnchor.MiddleRight
        );

        _enrageModifierDropdown = dropdownBuilder.CreateDropdown(
            "EnrageModifierDropdown",
            toolTrayObject.transform,
            presets.EnrageModifierLabels,
            (int)workingBlueprint.enrageModifier,
            176f,
            0f,
            enrageStyle
        );

        _mirrorToEnrageButton = ui.CreateButton(
            "MirrorToEnrageButton",
            "Copy Phase 1 to 2",
            toolTrayObject.transform,
            146f,
            0f,
            13,
            new Color(0.98f, 0.94f, 0.96f, 1f),
            new Color(0.56f, 0.16f, 0.28f, 1f),
            new Color(0.72f, 0.22f, 0.36f, 1f),
            new Color(0.42f, 0.12f, 0.20f, 1f),
            false
        );

        ui.CreateWidthLabel(
            "HealPunishLabel",
            "Healing:",
            toolTrayObject.transform,
            60f,
            13,
            FontStyle.Bold,
            new Color(0.96f, 0.76f, 0.34f, 1f),
            TextAnchor.MiddleRight
        );

        _healPunishDropdown = dropdownBuilder.CreateDropdown(
            "HealPunishDropdown",
            toolTrayObject.transform,
            presets.HealPunishLabels,
            (int)workingBlueprint.healPunishMode,
            136f,
            0f,
            enrageStyle
        );

        ui.CreateWidthLabel(
            "PaceLabel",
            "Pace:",
            toolTrayObject.transform,
            42f,
            13,
            FontStyle.Bold,
            new Color(0.48f, 0.88f, 0.96f, 1f),
            TextAnchor.MiddleRight
        );

        BossPaceMode initialPace = BossPaceMode.Normal;
        if (workingBlueprint != null)
        {
            initialPace = workingBlueprint.paceMode;
        }

        _paceDropdown = dropdownBuilder.CreateDropdown(
            "PaceDropdown",
            toolTrayObject.transform,
            presets.PaceLabels,
            presets.GetPaceIndex(initialPace),
            154f,
            0f,
            enrageStyle
        );
    }

    private void BuildDualThreatMeters(Transform topBarTransform, ProceduralUiFactory ui)
    {
        GameObject boxObj = new GameObject("ThreatMetersBox");
        boxObj.transform.SetParent(topBarTransform, false);
        boxObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement boxEl = boxObj.AddComponent<UnityEngine.UI.LayoutElement>();
        boxEl.preferredWidth = 178f;
        boxEl.minWidth = 178f;

        UnityEngine.UI.VerticalLayoutGroup vLayout = boxObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vLayout.spacing = 2f;
        vLayout.childAlignment = TextAnchor.MiddleRight;
        vLayout.childControlWidth = true;
        vLayout.childControlHeight = true;
        vLayout.childForceExpandWidth = true;
        vLayout.childForceExpandHeight = true;

        _baseThreatText = ui.CreateHeightLabel(
            "BaseThreatText",
            "Phase 1: 0 / 100",
            boxObj.transform,
            14,
            FontStyle.Bold,
            new Color(0.45f, 0.88f, 0.62f, 1f),
            20f,
            TextAnchor.MiddleRight
        );

        _enrageThreatText = ui.CreateHeightLabel(
            "EnrageThreatText",
            "Phase 2: 0 / 150",
            boxObj.transform,
            14,
            FontStyle.Bold,
            new Color(0.98f, 0.56f, 0.66f, 1f),
            20f,
            TextAnchor.MiddleRight
        );
    }

    private void BuildStatusBar(Transform canvasTransform, ProceduralUiFactory ui)
    {
        RectTransform statusRect = ui.CreatePanel("StatusBar", canvasTransform, new Color(0.06f, 0.09f, 0.14f, 0.98f), false);
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.anchoredPosition = Vector2.zero;
        statusRect.sizeDelta = new Vector2(0f, StatusBarHeight);

        GameObject textObject = new GameObject("StatusText");
        textObject.transform.SetParent(statusRect, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 0f);
        textRect.offsetMax = new Vector2(-16f, 0f);

        _statusText = textObject.AddComponent<UnityEngine.UI.Text>();
        _statusText.font = ui.UiFont;
        _statusText.fontSize = 14;
        _statusText.color = new Color(0.76f, 0.84f, 0.95f, 1f);
        _statusText.alignment = TextAnchor.MiddleLeft;
        _statusText.raycastTarget = false;
    }

    private UnityEngine.UI.Button CreateToolbarButton(
        ProceduralUiFactory ui,
        string objectName,
        string label,
        Transform parent,
        float width,
        Color normalColor,
        Color hoverColor)
    {
        return ui.CreateButton(
            objectName,
            label,
            parent,
            width,
            0f,
            15,
            new Color(0.95f, 0.97f, 1f, 1f),
            normalColor,
            hoverColor,
            normalColor * 0.8f,
            false
        );
    }
}
