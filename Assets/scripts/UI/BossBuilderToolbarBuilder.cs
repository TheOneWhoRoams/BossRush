using UnityEngine;

public class BossBuilderToolbarRefs
{
    public UnityEngine.UI.Button BackButton;
    public UnityEngine.UI.InputField NameInputField;
    public UnityEngine.UI.Button AddNodeButton;
    public UnityEngine.UI.Text AddNodeButtonLabel;
    public UnityEngine.UI.Dropdown EnrageThresholdDropdown;
    public UnityEngine.UI.Dropdown EnrageModifierDropdown;
    public UnityEngine.UI.Button MirrorToEnrageButton;
    public UnityEngine.UI.Dropdown HealPunishDropdown;
    public UnityEngine.UI.Dropdown PaceDropdown;
    public UnityEngine.UI.Text BaseThreatText;
    public UnityEngine.UI.Text EnrageThreatText;
    public UnityEngine.UI.Button CopyJsonButton;
    public UnityEngine.UI.Button SaveButton;
    public UnityEngine.UI.Button SaveAndFightButton;
    public UnityEngine.UI.Text StatusText;
}

public static class BossBuilderToolbarBuilder
{
    public static BossBuilderToolbarRefs Build(
        Transform canvasTransform,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        BossRulePresets presets,
        BossBlueprintData workingBlueprint,
        string defaultBlueprintName,
        float topBarHeight,
        float statusBarHeight,
        BossBuilderTooltipOverlay tooltipOverlay)
    {
        BossBuilderToolbarRefs refs = new BossBuilderToolbarRefs();
        BuildTopToolbar(canvasTransform, ui, dropdownBuilder, presets, workingBlueprint, defaultBlueprintName, topBarHeight, tooltipOverlay, refs);
        BuildStatusBar(canvasTransform, ui, statusBarHeight, refs);
        return refs;
    }

    private static void BuildTopToolbar(
        Transform canvasTransform,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        BossRulePresets presets,
        BossBlueprintData workingBlueprint,
        string defaultBlueprintName,
        float topBarHeight,
        BossBuilderTooltipOverlay tooltipOverlay,
        BossBuilderToolbarRefs refs)
    {
        RectTransform topBarRect = ui.CreatePanel("TopToolbar", canvasTransform, new Color(0.08f, 0.11f, 0.18f, 0.98f), true);
        topBarRect.anchorMin = new Vector2(0f, 1f);
        topBarRect.anchorMax = new Vector2(1f, 1f);
        topBarRect.pivot = new Vector2(0.5f, 1f);
        topBarRect.anchoredPosition = Vector2.zero;
        topBarRect.sizeDelta = new Vector2(0f, topBarHeight);

        UnityEngine.UI.HorizontalLayoutGroup barLayout = topBarRect.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        barLayout.padding = new RectOffset(12, 12, 10, 10);
        barLayout.spacing = 8f;
        barLayout.childAlignment = TextAnchor.MiddleLeft;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = true;

        refs.BackButton = CreateToolbarButton(
            ui,
            "BackButton",
            "Main Menu",
            topBarRect,
            96f,
            new Color(0.18f, 0.22f, 0.30f, 1f),
            new Color(0.26f, 0.31f, 0.42f, 1f)
        );

        refs.NameInputField = ui.CreateInputField(
            "BlueprintNameInput",
            topBarRect,
            defaultBlueprintName,
            "Boss name...",
            128f,
            32
        );

        GameObject enrageThresholdLabelObj;
        GameObject enrageModifierLabelObj;
        GameObject healPunishLabelObj;
        GameObject paceLabelObj;
        BuildToolTray(
            topBarRect,
            ui,
            dropdownBuilder,
            presets,
            workingBlueprint,
            refs,
            out enrageThresholdLabelObj,
            out enrageModifierLabelObj,
            out healPunishLabelObj,
            out paceLabelObj
        );
        BuildDualThreatMeters(topBarRect, ui, refs);

        refs.CopyJsonButton = CreateToolbarButton(
            ui,
            "CopyJsonButton",
            "Copy Code",
            topBarRect,
            104f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.34f, 0.48f, 1f)
        );

        refs.SaveButton = CreateToolbarButton(
            ui,
            "SaveButton",
            "Save",
            topBarRect,
            72f,
            new Color(0.18f, 0.52f, 0.34f, 1f),
            new Color(0.24f, 0.65f, 0.43f, 1f)
        );

        refs.SaveAndFightButton = CreateToolbarButton(
            ui,
            "SaveAndFightButton",
            "Save & Fight",
            topBarRect,
            118f,
            new Color(0.76f, 0.22f, 0.20f, 1f),
            new Color(0.88f, 0.28f, 0.26f, 1f)
        );

        BossBuilderTooltipCatalog.AttachToolbarTooltips(
            refs,
            tooltipOverlay,
            enrageThresholdLabelObj,
            enrageModifierLabelObj,
            healPunishLabelObj,
            paceLabelObj
        );
    }

    private static void BuildToolTray(
        Transform topBarTransform,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        BossRulePresets presets,
        BossBlueprintData workingBlueprint,
        BossBuilderToolbarRefs refs,
        out GameObject enrageThresholdLabelObj,
        out GameObject enrageModifierLabelObj,
        out GameObject healPunishLabelObj,
        out GameObject paceLabelObj)
    {
        GameObject toolTrayObject = new GameObject("ToolTray");
        toolTrayObject.transform.SetParent(topBarTransform, false);
        toolTrayObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement trayElement = toolTrayObject.AddComponent<UnityEngine.UI.LayoutElement>();
        trayElement.flexibleWidth = 1f;

        UnityEngine.UI.HorizontalLayoutGroup trayLayout = toolTrayObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        trayLayout.padding = new RectOffset(4, 4, 0, 0);
        trayLayout.spacing = 5f;
        trayLayout.childAlignment = TextAnchor.MiddleLeft;
        trayLayout.childControlWidth = true;
        trayLayout.childControlHeight = true;
        trayLayout.childForceExpandWidth = false;
        trayLayout.childForceExpandHeight = true;

        refs.AddNodeButton = CreateToolbarButton(
            ui,
            "AddNodeButton",
            "+ Insert Block",
            toolTrayObject.transform,
            118f,
            new Color(0.18f, 0.36f, 0.58f, 1f),
            new Color(0.24f, 0.46f, 0.72f, 1f)
        );
        refs.AddNodeButtonLabel = refs.AddNodeButton.GetComponentInChildren<UnityEngine.UI.Text>();

        UnityEngine.UI.Text enrageThresholdText = ui.CreateWidthLabel(
            "EnrageThresholdLabel",
            "Enrage:",
            toolTrayObject.transform,
            52f,
            13,
            FontStyle.Bold,
            new Color(0.95f, 0.46f, 0.56f, 1f),
            TextAnchor.MiddleRight
        );
        enrageThresholdLabelObj = enrageThresholdText.gameObject;

        ProceduralDropdownStyle enrageStyle = ProceduralDropdownStyle.CreateToolbarEnrageStyle();

        refs.EnrageThresholdDropdown = dropdownBuilder.CreateDropdown(
            "EnrageThresholdDropdown",
            toolTrayObject.transform,
            presets.EnrageThresholdLabels,
            presets.GetEnrageThresholdIndex(workingBlueprint.enrageHealthRatio),
            130f,
            0f,
            enrageStyle
        );

        UnityEngine.UI.Text enrageModifierText = ui.CreateWidthLabel(
            "EnrageModifierLabel",
            "Bonus:",
            toolTrayObject.transform,
            48f,
            13,
            FontStyle.Bold,
            new Color(0.95f, 0.46f, 0.56f, 1f),
            TextAnchor.MiddleRight
        );
        enrageModifierLabelObj = enrageModifierText.gameObject;

        refs.EnrageModifierDropdown = dropdownBuilder.CreateDropdown(
            "EnrageModifierDropdown",
            toolTrayObject.transform,
            presets.EnrageModifierLabels,
            (int)workingBlueprint.enrageModifier,
            166f,
            0f,
            enrageStyle
        );

        refs.MirrorToEnrageButton = ui.CreateButton(
            "MirrorToEnrageButton",
            "Copy Phase 1 to 2",
            toolTrayObject.transform,
            136f,
            0f,
            13,
            new Color(0.98f, 0.94f, 0.96f, 1f),
            new Color(0.56f, 0.16f, 0.28f, 1f),
            new Color(0.72f, 0.22f, 0.36f, 1f),
            new Color(0.42f, 0.12f, 0.20f, 1f),
            false
        );

        UnityEngine.UI.Text healPunishText = ui.CreateWidthLabel(
            "HealPunishLabel",
            "Healing:",
            toolTrayObject.transform,
            56f,
            13,
            FontStyle.Bold,
            new Color(0.96f, 0.76f, 0.34f, 1f),
            TextAnchor.MiddleRight
        );
        healPunishLabelObj = healPunishText.gameObject;

        refs.HealPunishDropdown = dropdownBuilder.CreateDropdown(
            "HealPunishDropdown",
            toolTrayObject.transform,
            presets.HealPunishLabels,
            (int)workingBlueprint.healPunishMode,
            128f,
            0f,
            enrageStyle
        );

        UnityEngine.UI.Text paceText = ui.CreateWidthLabel(
            "PaceLabel",
            "Pace:",
            toolTrayObject.transform,
            38f,
            13,
            FontStyle.Bold,
            new Color(0.48f, 0.88f, 0.96f, 1f),
            TextAnchor.MiddleRight
        );
        paceLabelObj = paceText.gameObject;

        BossPaceMode initialPace = BossPaceMode.Normal;
        if (workingBlueprint != null)
        {
            initialPace = workingBlueprint.paceMode;
        }

        refs.PaceDropdown = dropdownBuilder.CreateDropdown(
            "PaceDropdown",
            toolTrayObject.transform,
            presets.PaceLabels,
            presets.GetPaceIndex(initialPace),
            142f,
            0f,
            enrageStyle
        );
    }

    private static void BuildDualThreatMeters(Transform topBarTransform, ProceduralUiFactory ui, BossBuilderToolbarRefs refs)
    {
        GameObject boxObj = new GameObject("ThreatMetersBox");
        boxObj.transform.SetParent(topBarTransform, false);
        boxObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement boxElement = boxObj.AddComponent<UnityEngine.UI.LayoutElement>();
        boxElement.preferredWidth = 164f;
        boxElement.minWidth = 164f;

        UnityEngine.UI.VerticalLayoutGroup verticalLayout = boxObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        verticalLayout.spacing = 2f;
        verticalLayout.childAlignment = TextAnchor.MiddleRight;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = true;

        refs.BaseThreatText = ui.CreateHeightLabel(
            "BaseThreatText",
            "Phase 1: 0 / 100",
            boxObj.transform,
            14,
            FontStyle.Bold,
            new Color(0.45f, 0.88f, 0.62f, 1f),
            20f,
            TextAnchor.MiddleRight
        );

        refs.EnrageThreatText = ui.CreateHeightLabel(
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

    private static void BuildStatusBar(Transform canvasTransform, ProceduralUiFactory ui, float statusBarHeight, BossBuilderToolbarRefs refs)
    {
        RectTransform statusRect = ui.CreatePanel("StatusBar", canvasTransform, new Color(0.06f, 0.09f, 0.14f, 0.98f), false);
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.anchoredPosition = Vector2.zero;
        statusRect.sizeDelta = new Vector2(0f, statusBarHeight);

        GameObject textObject = new GameObject("StatusText");
        textObject.transform.SetParent(statusRect, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 0f);
        textRect.offsetMax = new Vector2(-16f, 0f);

        refs.StatusText = textObject.AddComponent<UnityEngine.UI.Text>();
        refs.StatusText.font = ui.UiFont;
        refs.StatusText.fontSize = 14;
        refs.StatusText.color = new Color(0.76f, 0.84f, 0.95f, 1f);
        refs.StatusText.alignment = TextAnchor.MiddleLeft;
        refs.StatusText.raycastTarget = false;
    }

    private static UnityEngine.UI.Button CreateToolbarButton(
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
