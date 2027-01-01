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
    private BossBuilderToolbarRefs _toolbar;
    private BossBuilderTooltipOverlay _tooltipOverlay;

    public RectTransform CanvasRect { get { return _canvasRect; } }
    public BossBuilderTooltipOverlay TooltipOverlay { get { return _tooltipOverlay; } }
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

    public UnityEngine.UI.Button BackButton { get { if (_toolbar == null) { return null; } return _toolbar.BackButton; } }
    public UnityEngine.UI.Image ArchetypeBadgeImage { get { if (_toolbar == null) { return null; } return _toolbar.ArchetypeBadgeImage; } }
    public UnityEngine.UI.Text ArchetypeBadgeText { get { if (_toolbar == null) { return null; } return _toolbar.ArchetypeBadgeText; } }
    public UnityEngine.UI.InputField NameInputField { get { if (_toolbar == null) { return null; } return _toolbar.NameInputField; } }
    public UnityEngine.UI.Button AddNodeButton { get { if (_toolbar == null) { return null; } return _toolbar.AddNodeButton; } }
    public UnityEngine.UI.Text AddNodeButtonLabel { get { if (_toolbar == null) { return null; } return _toolbar.AddNodeButtonLabel; } }
    public UnityEngine.UI.Dropdown EnrageThresholdDropdown { get { if (_toolbar == null) { return null; } return _toolbar.EnrageThresholdDropdown; } }
    public UnityEngine.UI.Dropdown EnrageModifierDropdown { get { if (_toolbar == null) { return null; } return _toolbar.EnrageModifierDropdown; } }
    public UnityEngine.UI.Button MirrorToEnrageButton { get { if (_toolbar == null) { return null; } return _toolbar.MirrorToEnrageButton; } }
    public UnityEngine.UI.Dropdown HealPunishDropdown { get { if (_toolbar == null) { return null; } return _toolbar.HealPunishDropdown; } }
    public UnityEngine.UI.Dropdown PaceDropdown { get { if (_toolbar == null) { return null; } return _toolbar.PaceDropdown; } }
    public UnityEngine.UI.Text BaseThreatText { get { if (_toolbar == null) { return null; } return _toolbar.BaseThreatText; } }
    public UnityEngine.UI.Text EnrageThreatText { get { if (_toolbar == null) { return null; } return _toolbar.EnrageThreatText; } }
    public UnityEngine.UI.Button CopyJsonButton { get { if (_toolbar == null) { return null; } return _toolbar.CopyJsonButton; } }
    public UnityEngine.UI.Button SaveButton { get { if (_toolbar == null) { return null; } return _toolbar.SaveButton; } }
    public UnityEngine.UI.Button SaveAndFightButton { get { if (_toolbar == null) { return null; } return _toolbar.SaveAndFightButton; } }
    public UnityEngine.UI.Text StatusText { get { if (_toolbar == null) { return null; } return _toolbar.StatusText; } }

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

        _tooltipOverlay = new BossBuilderTooltipOverlay();
        _toolbar = BossBuilderToolbarBuilder.Build(
            canvasObject.transform,
            ui,
            dropdownBuilder,
            presets,
            workingBlueprint,
            defaultBlueprintName,
            TopBarHeight,
            StatusBarHeight,
            _tooltipOverlay
        );
        _tooltipOverlay.Build(_canvasRect, ui);

        bool isEnrageEnabled = false;
        float initialRatio = 0.5f;
        if (workingBlueprint != null)
        {
            initialRatio = workingBlueprint.enrageHealthRatio;
            if (initialRatio > 0.001f) { isEnrageEnabled = true; }
        }
        SetSplitMode(isEnrageEnabled, initialRatio);
    }

    public void SetSplitMode(bool isEnrageEnabled, float enrageHealthRatio)
    {
        if (_baseWorkspaceRect != null)
        {
            float targetMaxX = 1f;
            if (isEnrageEnabled == true) { targetMaxX = 0.5f; }

            if (Mathf.Abs(_baseWorkspaceRect.anchorMax.x - targetMaxX) > 0.001f)
            {
                _baseWorkspaceRect.anchorMin = new Vector2(0f, 0f);
                _baseWorkspaceRect.anchorMax = new Vector2(targetMaxX, 1f);
                _baseWorkspaceRect.offsetMin = Vector2.zero;
                _baseWorkspaceRect.offsetMax = Vector2.zero;
            }
        }

        if (_enrageWorkspaceRect != null && _enrageWorkspaceRect.gameObject.activeSelf != isEnrageEnabled) { _enrageWorkspaceRect.gameObject.SetActive(isEnrageEnabled); }
        if (_splitDividerObject != null && _splitDividerObject.activeSelf != isEnrageEnabled) { _splitDividerObject.SetActive(isEnrageEnabled); }

        if (_toolbar != null)
        {
            if (_toolbar.MirrorToEnrageButton != null)
            {
                if (_toolbar.MirrorToEnrageButton.gameObject.activeSelf != isEnrageEnabled) { _toolbar.MirrorToEnrageButton.gameObject.SetActive(isEnrageEnabled); }
                _toolbar.MirrorToEnrageButton.interactable = isEnrageEnabled;
            }
            if (_toolbar.EnrageThreatText != null && _toolbar.EnrageThreatText.gameObject.activeSelf != isEnrageEnabled) { _toolbar.EnrageThreatText.gameObject.SetActive(isEnrageEnabled); }
        }

        if (_baseBannerText != null)
        {
            string baseLabel = "BOSS MOVESET  (NO ENRAGE)";
            if (isEnrageEnabled == true) { baseLabel = "PHASE 1  -  STANDARD MOVESET"; }
            if (_baseBannerText.text != baseLabel) { _baseBannerText.text = baseLabel; }
        }

        if (_enrageBannerText != null)
        {
            int pct = Mathf.RoundToInt(enrageHealthRatio * 100f);
            string enrageLabel = "PHASE 2  -  ENRAGED MOVESET  (AT " + pct.ToString() + "% HEALTH)";
            if (_enrageBannerText.text != enrageLabel) { _enrageBannerText.text = enrageLabel; }
        }
    }

    public void SetEmptyHintVisibility(bool showBaseHint, bool showEnrageHint)
    {
        if (_baseEmptyHintText != null && _baseEmptyHintText.gameObject.activeSelf != showBaseHint) { _baseEmptyHintText.gameObject.SetActive(showBaseHint); }
        if (_enrageEmptyHintText != null && _enrageEmptyHintText.gameObject.activeSelf != showEnrageHint) { _enrageEmptyHintText.gameObject.SetActive(showEnrageHint); }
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

        bannerText = BuildPaneBanner(paneName, paneRect, ui, bannerBgColor, bannerTextColor, initialBannerLabel);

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

        UnityEngine.UI.Scrollbar verticalBar = BuildWorkspaceScrollbar(paneName + "_Scrollbar", scrollRectTransform, ui, paneName.IndexOf("Enrage") >= 0);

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

        wireLayer = BuildWireLayer(paneName, nodesLayerRect, ui);
        emptyHintText = BuildEmptyHint(paneName, viewportRect, ui);
    }

    private UnityEngine.UI.Text BuildPaneBanner(string paneName, RectTransform paneRect, ProceduralUiFactory ui, Color bgColor, Color textColor, string label)
    {
        RectTransform bannerRect = ui.CreatePanel(paneName + "_Banner", paneRect, bgColor, false);
        bannerRect.anchorMin = new Vector2(0f, 1f);
        bannerRect.anchorMax = new Vector2(1f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = Vector2.zero;
        bannerRect.sizeDelta = new Vector2(0f, PaneBannerHeight);

        GameObject textObj = new GameObject("BannerText");
        textObj.transform.SetParent(bannerRect, false);
        ProceduralUiFactory.StretchFull(textObj.AddComponent<RectTransform>());

        UnityEngine.UI.Text bannerText = textObj.AddComponent<UnityEngine.UI.Text>();
        bannerText.font = ui.UiFont;
        bannerText.text = label;
        bannerText.fontSize = 13;
        bannerText.fontStyle = FontStyle.Bold;
        bannerText.color = textColor;
        bannerText.alignment = TextAnchor.MiddleCenter;
        bannerText.raycastTarget = false;
        return bannerText;
    }

    private BossGraphWireLayer BuildWireLayer(string paneName, RectTransform nodesLayerRect, ProceduralUiFactory ui)
    {
        GameObject wiresObj = new GameObject(paneName + "_Wires");
        wiresObj.transform.SetParent(nodesLayerRect, false);
        RectTransform wiresRect = wiresObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(wiresRect);
        wiresRect.pivot = new Vector2(0.5f, 1f);
        wiresObj.AddComponent<CanvasRenderer>();
        BossGraphWireLayer wireLayer = wiresObj.AddComponent<BossGraphWireLayer>();
        if (ui.WhiteSprite != null) { wireLayer.SetWireTexture(ui.WhiteSprite.texture); }
        wireLayer.raycastTarget = false;
        return wireLayer;
    }

    private UnityEngine.UI.Text BuildEmptyHint(string paneName, RectTransform viewportRect, ProceduralUiFactory ui)
    {
        GameObject hintObj = new GameObject(paneName + "_EmptyHint");
        hintObj.transform.SetParent(viewportRect, false);
        RectTransform hintRect = hintObj.AddComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.5f);
        hintRect.anchorMax = new Vector2(0.5f, 0.5f);
        hintRect.pivot = new Vector2(0.5f, 0.5f);
        hintRect.sizeDelta = new Vector2(460f, 64f);
        hintRect.anchoredPosition = Vector2.zero;

        UnityEngine.UI.Text hintText = hintObj.AddComponent<UnityEngine.UI.Text>();
        hintText.font = ui.UiFont;
        hintText.text = "Right-click anywhere here to insert a Condition, Action, or Modifier block.\nConnect Condition to Action to build an active boss rule.";
        hintText.fontSize = 14;
        hintText.fontStyle = FontStyle.Italic;
        hintText.color = new Color(0.75f, 0.84f, 0.96f, 0.42f);
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.raycastTarget = false;
        return hintText;
    }

    private UnityEngine.UI.Scrollbar BuildWorkspaceScrollbar(string objectName, Transform parent, ProceduralUiFactory ui, bool isEnragePane)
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
}
