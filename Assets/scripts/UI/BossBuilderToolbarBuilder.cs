using UnityEngine;

public class BossBuilderToolbarRefs
{
    public UnityEngine.UI.Button BackButton;
    public UnityEngine.UI.Image ArchetypeBadgeImage;
    public UnityEngine.UI.Text ArchetypeBadgeText;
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
        RectTransform topBarRect = ui.CreatePanel("TopToolbar", canvasTransform, new Color(0.085f, 0.062f, 0.058f, 0.97f), true);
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

        refs.BackButton = CreateToolbarButton(ui, "BackButton", "Main Menu", topBarRect, 106f, new Color(0.20f, 0.16f, 0.14f, 1f), new Color(0.28f, 0.22f, 0.19f, 1f));
        BuildArchetypeBadge(topBarRect, ui, workingBlueprint, refs);
        refs.NameInputField = ui.CreateInputField("BlueprintNameInput", topBarRect, defaultBlueprintName, "Boss name...", 122f, 32);

        GameObject enrageThresholdLabelObj;
        GameObject enrageModifierLabelObj;
        GameObject healPunishLabelObj;
        GameObject paceLabelObj;
        BuildToolTray(topBarRect, ui, dropdownBuilder, presets, workingBlueprint, refs, out enrageThresholdLabelObj, out enrageModifierLabelObj, out healPunishLabelObj, out paceLabelObj);
        BuildDualThreatMeters(topBarRect, ui, refs);

        refs.CopyJsonButton = CreateToolbarButton(ui, "CopyJsonButton", "Copy Code", topBarRect, 104f, new Color(0.20f, 0.16f, 0.14f, 1f), new Color(0.28f, 0.22f, 0.19f, 1f));
        refs.SaveButton = CreateToolbarButton(ui, "SaveButton", "Save", topBarRect, 74f, new Color(0.18f, 0.52f, 0.34f, 1f), new Color(0.24f, 0.65f, 0.43f, 1f));
        refs.SaveAndFightButton = CreateToolbarButton(ui, "SaveAndFightButton", "Save & Fight", topBarRect, 122f, new Color(0.76f, 0.22f, 0.20f, 1f), new Color(0.88f, 0.28f, 0.26f, 1f));

        BossBuilderTooltipCatalog.AttachToolbarTooltips(refs, tooltipOverlay, enrageThresholdLabelObj, enrageModifierLabelObj, healPunishLabelObj, paceLabelObj);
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
            128f,
            new Color(0.22f, 0.17f, 0.15f, 1f),
            new Color(0.32f, 0.24f, 0.20f, 1f)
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
            146f,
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
            162f,
            0f,
            14,
            UiSkinService.WarmBoneText,
            new Color(0.60f, 0.16f, 0.20f, 1f),
            new Color(0.76f, 0.22f, 0.26f, 1f),
            new Color(0.44f, 0.12f, 0.15f, 1f),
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
        RectTransform statusRect = ui.CreatePanel("StatusBar", canvasTransform, new Color(0.065f, 0.048f, 0.046f, 0.97f), false);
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

    private static void BuildArchetypeBadge(Transform parent, ProceduralUiFactory ui, BossBlueprintData blueprint, BossBuilderToolbarRefs refs)
    {
        BossArchetypeId arch = BossArchetypeId.CorruptedTree;
        if (blueprint != null) { arch = blueprint.bossArchetype; }
        BossArchetypeDefinition def = BossArchetypeCatalog.Get(arch);
        Color badgeBg = new Color(def.AccentColor.r * 0.36f, def.AccentColor.g * 0.36f, def.AccentColor.b * 0.36f, 0.95f);

        RectTransform badgeRect = ui.CreatePanel("BossArchetypeBadge", parent, badgeBg, false);
        UnityEngine.UI.LayoutElement elem = badgeRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        elem.preferredWidth = 74f;
        elem.minWidth = 74f;
        refs.ArchetypeBadgeImage = badgeRect.GetComponent<UnityEngine.UI.Image>();

        UnityEngine.UI.Outline outline = badgeRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(def.AccentColor.r, def.AccentColor.g, def.AccentColor.b, 0.78f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        GameObject txtObj = new GameObject("BadgeLabel");
        txtObj.transform.SetParent(badgeRect, false);
        ProceduralUiFactory.StretchFull(txtObj.AddComponent<RectTransform>());
        refs.ArchetypeBadgeText = txtObj.AddComponent<UnityEngine.UI.Text>();
        refs.ArchetypeBadgeText.font = ui.UiFont;
        refs.ArchetypeBadgeText.text = def.ShortTag;
        refs.ArchetypeBadgeText.fontSize = 12;
        refs.ArchetypeBadgeText.fontStyle = FontStyle.Bold;
        refs.ArchetypeBadgeText.color = UiSkinService.WarmBoneText;
        refs.ArchetypeBadgeText.alignment = TextAnchor.MiddleCenter;
        refs.ArchetypeBadgeText.raycastTarget = false;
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
