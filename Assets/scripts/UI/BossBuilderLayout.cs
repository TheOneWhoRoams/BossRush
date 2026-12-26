using UnityEngine;

public class BossBuilderLayout
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float TopBarHeight = 64f;
    private const float StatusBarHeight = 32f;

    private RectTransform _workspaceRect;
    private RectTransform _nodesContainerRect;
    private UnityEngine.UI.RawImage _gridRawImage;
    private BlueprintSurfaceTarget _surfaceTarget;

    private UnityEngine.UI.Button _backButton;
    private UnityEngine.UI.InputField _nameInputField;
    private UnityEngine.UI.Button _addNodeButton;
    private UnityEngine.UI.Text _addNodeButtonLabel;
    private UnityEngine.UI.Dropdown _enrageThresholdDropdown;
    private UnityEngine.UI.Dropdown _enrageModifierDropdown;
    private UnityEngine.UI.Dropdown _healPunishDropdown;
    private UnityEngine.UI.Text _totalThreatText;
    private UnityEngine.UI.Button _copyJsonButton;
    private UnityEngine.UI.Button _saveButton;
    private UnityEngine.UI.Text _statusText;

    public RectTransform WorkspaceRect { get { return _workspaceRect; } }
    public RectTransform NodesContainerRect { get { return _nodesContainerRect; } }
    public UnityEngine.UI.RawImage GridRawImage { get { return _gridRawImage; } }
    public BlueprintSurfaceTarget SurfaceTarget { get { return _surfaceTarget; } }
    public UnityEngine.UI.Button BackButton { get { return _backButton; } }
    public UnityEngine.UI.InputField NameInputField { get { return _nameInputField; } }
    public UnityEngine.UI.Button AddNodeButton { get { return _addNodeButton; } }
    public UnityEngine.UI.Text AddNodeButtonLabel { get { return _addNodeButtonLabel; } }
    public UnityEngine.UI.Dropdown EnrageThresholdDropdown { get { return _enrageThresholdDropdown; } }
    public UnityEngine.UI.Dropdown EnrageModifierDropdown { get { return _enrageModifierDropdown; } }
    public UnityEngine.UI.Dropdown HealPunishDropdown { get { return _healPunishDropdown; } }
    public UnityEngine.UI.Text TotalThreatText { get { return _totalThreatText; } }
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
        BuildBlueprintWorkspace(canvasObject.transform, textures);
        BuildTopToolbar(canvasObject.transform, ui, dropdownBuilder, presets, workingBlueprint, defaultBlueprintName);
        BuildStatusBar(canvasObject.transform, ui);
    }

    private void BuildBlueprintWorkspace(Transform canvasTransform, BlueprintTextures textures)
    {
        GameObject workspaceObject = new GameObject("BlueprintWorkspace");
        workspaceObject.transform.SetParent(canvasTransform, false);

        _workspaceRect = workspaceObject.AddComponent<RectTransform>();
        _workspaceRect.anchorMin = Vector2.zero;
        _workspaceRect.anchorMax = Vector2.one;
        _workspaceRect.offsetMin = new Vector2(0f, StatusBarHeight);
        _workspaceRect.offsetMax = new Vector2(0f, -TopBarHeight);

        _gridRawImage = workspaceObject.AddComponent<UnityEngine.UI.RawImage>();
        _gridRawImage.texture = textures.GridTexture;
        _gridRawImage.color = Color.white;
        _gridRawImage.raycastTarget = true;

        _surfaceTarget = workspaceObject.AddComponent<BlueprintSurfaceTarget>();

        GameObject nodesLayerObject = new GameObject("NodesLayer");
        nodesLayerObject.transform.SetParent(workspaceObject.transform, false);

        _nodesContainerRect = nodesLayerObject.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(_nodesContainerRect);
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
        barLayout.padding = new RectOffset(16, 16, 10, 10);
        barLayout.spacing = 12f;
        barLayout.childAlignment = TextAnchor.MiddleLeft;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = true;

        _backButton = CreateToolbarButton(
            ui,
            "BackButton",
            "< Menu",
            topBarRect,
            100f,
            new Color(0.18f, 0.22f, 0.30f, 1f),
            new Color(0.26f, 0.31f, 0.42f, 1f)
        );

        _nameInputField = ui.CreateInputField(
            "BlueprintNameInput",
            topBarRect,
            defaultBlueprintName,
            "Boss name...",
            210f,
            32
        );

        BuildToolTray(topBarRect, ui, dropdownBuilder, presets, workingBlueprint);

        _totalThreatText = ui.CreateWidthLabel(
            "TotalThreatText",
            "Threat: 0 / 100",
            topBarRect,
            160f,
            16,
            FontStyle.Bold,
            new Color(0.45f, 0.88f, 0.62f, 1f),
            TextAnchor.MiddleRight
        );

        _copyJsonButton = CreateToolbarButton(
            ui,
            "CopyJsonButton",
            "Copy JSON",
            topBarRect,
            120f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.34f, 0.48f, 1f)
        );

        _saveButton = CreateToolbarButton(
            ui,
            "SaveButton",
            "Save",
            topBarRect,
            100f,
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
        trayLayout.padding = new RectOffset(12, 12, 0, 0);
        trayLayout.spacing = 10f;
        trayLayout.childAlignment = TextAnchor.MiddleLeft;
        trayLayout.childControlWidth = true;
        trayLayout.childControlHeight = true;
        trayLayout.childForceExpandWidth = false;
        trayLayout.childForceExpandHeight = true;

        _addNodeButton = CreateToolbarButton(
            ui,
            "AddNodeButton",
            "+ Add Node",
            toolTrayObject.transform,
            145f,
            new Color(0.18f, 0.36f, 0.58f, 1f),
            new Color(0.24f, 0.46f, 0.72f, 1f)
        );
        _addNodeButtonLabel = _addNodeButton.GetComponentInChildren<UnityEngine.UI.Text>();

        ui.CreateWidthLabel(
            "EnrageThresholdLabel",
            "Enrage:",
            toolTrayObject.transform,
            66f,
            14,
            FontStyle.Bold,
            new Color(0.92f, 0.52f, 0.80f, 1f),
            TextAnchor.MiddleRight
        );

        ProceduralDropdownStyle enrageStyle = ProceduralDropdownStyle.CreateToolbarEnrageStyle();

        _enrageThresholdDropdown = dropdownBuilder.CreateDropdown(
            "EnrageThresholdDropdown",
            toolTrayObject.transform,
            presets.EnrageThresholdLabels,
            presets.GetEnrageThresholdIndex(workingBlueprint.enrageHealthRatio),
            150f,
            0f,
            enrageStyle
        );

        ui.CreateWidthLabel(
            "EnrageModifierLabel",
            "Enrage Mod:",
            toolTrayObject.transform,
            96f,
            14,
            FontStyle.Bold,
            new Color(0.92f, 0.52f, 0.80f, 1f),
            TextAnchor.MiddleRight
        );

        _enrageModifierDropdown = dropdownBuilder.CreateDropdown(
            "EnrageModifierDropdown",
            toolTrayObject.transform,
            presets.EnrageModifierLabels,
            (int)workingBlueprint.enrageModifier,
            175f,
            0f,
            enrageStyle
        );

        ui.CreateWidthLabel(
            "HealPunishLabel",
            "Heal Punish:",
            toolTrayObject.transform,
            98f,
            14,
            FontStyle.Bold,
            new Color(0.96f, 0.76f, 0.34f, 1f),
            TextAnchor.MiddleRight
        );

        _healPunishDropdown = dropdownBuilder.CreateDropdown(
            "HealPunishDropdown",
            toolTrayObject.transform,
            presets.HealPunishLabels,
            (int)workingBlueprint.healPunishMode,
            148f,
            0f,
            enrageStyle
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
            16,
            new Color(0.95f, 0.97f, 1f, 1f),
            normalColor,
            hoverColor,
            normalColor * 0.8f,
            false
        );
    }
}
