using System.Collections.Generic;
using UnityEngine;

public class BossGraphBlockRefs
{
    public UnityEngine.UI.Outline CardOutline;
    public UnityEngine.UI.Text HeaderTitleText;
    public UnityEngine.UI.Button DeleteButton;
    public UnityEngine.UI.Text StatusText;
    public GameObject ThreatRowObject;
    public UnityEngine.UI.Text ThreatLabelText;
    public RectTransform ThreatFillRect;
    public UnityEngine.UI.Image ThreatFillImage;
    public UnityEngine.UI.Text SentenceText;

    public BossGraphPinView InputPin;
    public BossGraphPinView OutputPin;

    public GameObject RangeFieldObject;
    public UnityEngine.UI.Dropdown ConditionDropdown;
    public UnityEngine.UI.Dropdown RangeDropdown;

    public GameObject TuningRow1Object;
    public GameObject TuningRow2Object;
    public GameObject WindupFieldObject;
    public GameObject DamageFieldObject;
    public GameObject SizeFieldObject;
    public GameObject CooldownFieldObject;
    public UnityEngine.UI.Text SizeFieldLabelText;
    public BossBuilderTooltipTarget SizeTooltipTarget;

    public UnityEngine.UI.Dropdown CommandDropdown;
    public UnityEngine.UI.Dropdown WindupDropdown;
    public UnityEngine.UI.Dropdown DamageDropdown;
    public UnityEngine.UI.Dropdown RadiusDropdown;
    public UnityEngine.UI.Dropdown CooldownDropdown;

    public UnityEngine.UI.Dropdown ModifierDropdown;
    public UnityEngine.UI.Text ModifierHintText;
    public GameObject BurstRowObject;
    public UnityEngine.UI.Dropdown BurstShot2Dropdown;
    public UnityEngine.UI.Dropdown BurstShot3Dropdown;
}

public static class BossGraphBlockBodyBuilder
{
    public const float ConditionWidth = 208f;
    public const float ActionWidth = 280f;
    public const float ModifierWidth = 220f;

    public static float ResolveCardWidth(BossGraphBlockType blockType)
    {
        if (blockType == BossGraphBlockType.Condition)
        {
            return ConditionWidth;
        }
        if (blockType == BossGraphBlockType.Modifier)
        {
            return ModifierWidth;
        }
        return ActionWidth;
    }

    public static void ApplyActionFieldSpec(
        BossGraphBlockRefs refs,
        BossGraphBlockData blockData,
        BossRulePresets presets,
        RectTransform blockRect,
        BossAttackFieldSpec spec)
    {
        if (refs == null) { return; }

        if (refs.WindupFieldObject != null && refs.WindupFieldObject.activeSelf != spec.ShowWindup) { refs.WindupFieldObject.SetActive(spec.ShowWindup); }
        if (refs.SizeFieldObject != null && refs.SizeFieldObject.activeSelf != spec.ShowSize) { refs.SizeFieldObject.SetActive(spec.ShowSize); }
        if (refs.CooldownFieldObject != null && refs.CooldownFieldObject.activeSelf != spec.ShowCooldown) { refs.CooldownFieldObject.SetActive(spec.ShowCooldown); }

        bool showRow2 = spec.ShowSize == true || spec.ShowCooldown == true;
        if (refs.TuningRow2Object != null && refs.TuningRow2Object.activeSelf != showRow2) { refs.TuningRow2Object.SetActive(showRow2); }

        if (spec.ShowSize == true)
        {
            if (refs.SizeFieldLabelText != null && refs.SizeFieldLabelText.text != spec.SizeFieldHeader) { refs.SizeFieldLabelText.text = spec.SizeFieldHeader; }
            if (refs.SizeTooltipTarget != null) { refs.SizeTooltipTarget.UpdateContent(spec.SizeTooltipTitle, spec.SizeTooltipBody); }
            if (refs.RadiusDropdown != null && presets != null && blockData != null)
            {
                int selectedIdx = presets.GetRadiusIndex(blockData.radius);
                refs.RadiusDropdown.ClearOptions();
                refs.RadiusDropdown.AddOptions(BossAttackTuningSpec.BuildSizeOptionList(spec));
                refs.RadiusDropdown.SetValueWithoutNotify(selectedIdx);
                refs.RadiusDropdown.RefreshShownValue();
            }
        }

        if (blockRect != null) { UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(blockRect); }
    }

    public static BossGraphBlockRefs BuildCard(
        GameObject cardObject,
        RectTransform blockRect,
        BossGraphBlockData blockData,
        BossRulePresets presets,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        ProceduralDropdownStyle dropdownStyle,
        BossBuilderTooltipOverlay tooltipOverlay)
    {
        BossGraphBlockRefs refs = new BossGraphBlockRefs();

        blockRect.anchorMin = new Vector2(0.5f, 1f);
        blockRect.anchorMax = new Vector2(0.5f, 1f);
        blockRect.pivot = new Vector2(0.5f, 0.5f);
        blockRect.sizeDelta = new Vector2(ResolveCardWidth(blockData.blockType), 0f);

        bool isEnrage = blockData.rulePhase == BossRulePhase.EnragedOnly;
        Color cardBackground = new Color(0.09f, 0.14f, 0.23f, 0.96f);
        if (blockData.blockType == BossGraphBlockType.Modifier)
        {
            cardBackground = new Color(0.18f, 0.14f, 0.08f, 0.96f);
        }
        else if (isEnrage == true)
        {
            cardBackground = new Color(0.22f, 0.09f, 0.13f, 0.96f);
        }

        UnityEngine.UI.Image backgroundImage = cardObject.AddComponent<UnityEngine.UI.Image>();
        backgroundImage.sprite = ui.WhiteSprite;
        backgroundImage.color = cardBackground;
        backgroundImage.raycastTarget = true;

        refs.CardOutline = cardObject.AddComponent<UnityEngine.UI.Outline>();
        refs.CardOutline.effectColor = new Color(0.32f, 0.62f, 0.92f, 0.80f);
        refs.CardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup rootLayout = cardObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(7, 7, 6, 6);
        rootLayout.spacing = 4f;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        BuildHeaderRow(cardObject.transform, blockData, ui, refs);

        if (blockData.blockType == BossGraphBlockType.Condition)
        {
            BuildConditionBody(cardObject.transform, blockData, presets, ui, dropdownBuilder, dropdownStyle, refs);
            BossBuilderTooltipCatalog.AttachConditionTooltips(refs, tooltipOverlay);
        }
        else if (blockData.blockType == BossGraphBlockType.Action)
        {
            BuildActionBody(cardObject.transform, blockData, presets, ui, dropdownBuilder, dropdownStyle, refs);
            BossBuilderTooltipCatalog.AttachActionTooltips(refs, tooltipOverlay);
        }
        else
        {
            BuildModifierBody(cardObject.transform, blockData, ui, dropdownBuilder, dropdownStyle, refs);
            BossBuilderTooltipCatalog.AttachModifierTooltips(refs, tooltipOverlay);
        }

        return refs;
    }

    private static void BuildHeaderRow(Transform parent, BossGraphBlockData blockData, ProceduralUiFactory ui, BossGraphBlockRefs refs)
    {
        bool isEnrage = blockData.rulePhase == BossRulePhase.EnragedOnly;
        Color headerBg = new Color(0.14f, 0.28f, 0.42f, 1f);
        string title = "IF CONDITION";

        if (blockData.blockType == BossGraphBlockType.Action)
        {
            title = "THEN ACTION";
            headerBg = new Color(0.14f, 0.22f, 0.40f, 1f);
            if (isEnrage == true)
            {
                headerBg = new Color(0.40f, 0.12f, 0.20f, 1f);
            }
        }
        else if (blockData.blockType == BossGraphBlockType.Modifier)
        {
            title = "WITH MODIFIER";
            headerBg = new Color(0.42f, 0.28f, 0.08f, 1f);
        }
        else if (isEnrage == true)
        {
            headerBg = new Color(0.36f, 0.14f, 0.24f, 1f);
        }

        GameObject row = ui.CreateHorizontalRow("HeaderRow", parent, 24f, 6f, headerBg);
        UnityEngine.UI.HorizontalLayoutGroup horizontalLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        horizontalLayout.padding = new RectOffset(7, 3, 2, 2);

        refs.HeaderTitleText = ui.CreateFlexibleLabel("HeaderTitle", title, row.transform, 11, FontStyle.Bold, new Color(0.96f, 0.97f, 1f, 1f), TextAnchor.MiddleLeft);
        refs.DeleteButton = ui.CreateButton("DeleteBtn", "X", row.transform, 20f, 20f, 10, Color.white, new Color(0.62f, 0.18f, 0.18f, 1f), new Color(0.82f, 0.24f, 0.24f, 1f), new Color(0.45f, 0.12f, 0.12f, 1f), false);
    }

    private static void BuildConditionBody(
        Transform parent,
        BossGraphBlockData blockData,
        BossRulePresets presets,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        ProceduralDropdownStyle dropdownStyle,
        BossGraphBlockRefs refs)
    {
        GameObject pinRow = ui.CreateHorizontalRow("PinRow", parent, 24f, 6f, Color.clear);
        refs.StatusText = ui.CreateFlexibleLabel("StatusText", "Connect THEN to an Action.", pinRow.transform, 10, FontStyle.Italic, new Color(0.98f, 0.78f, 0.34f, 1f), TextAnchor.MiddleLeft);
        refs.OutputPin = CreatePin("OutThenPin", pinRow.transform, blockData, BossGraphLinkKind.ConditionToAction, true, "THEN", 64f, ui);

        List<string> conditionOptions = presets.ConditionLabels;
        if (blockData.rulePhase == BossRulePhase.EnragedOnly)
        {
            conditionOptions = presets.Phase2ConditionLabels;
        }

        int conditionIndex = BossGraphLayoutHelper.GetConditionDropdownIndex(blockData.rulePhase, blockData.conditionType);
        refs.ConditionDropdown = CreateLabeledDropdown("ConditionField", "WHEN", parent, conditionOptions, conditionIndex, 1f, ui, dropdownBuilder, dropdownStyle);
        refs.RangeDropdown = CreateLabeledDropdown("RangeField", "DISTANCE", parent, presets.RangeLabels, presets.GetRangeIndex(blockData.conditionThreshold), 1f, ui, dropdownBuilder, dropdownStyle);
        refs.RangeFieldObject = refs.RangeDropdown.transform.parent.gameObject;
        refs.RangeFieldObject.SetActive(BossGraphLayoutHelper.IsOneShotTrigger(blockData.conditionType) == false);
    }

    private static void BuildActionBody(
        Transform parent,
        BossGraphBlockData blockData,
        BossRulePresets presets,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        ProceduralDropdownStyle dropdownStyle,
        BossGraphBlockRefs refs)
    {
        GameObject pinRow = ui.CreateHorizontalRow("PinRow", parent, 24f, 6f, Color.clear);
        refs.InputPin = CreatePin("InIfPin", pinRow.transform, blockData, BossGraphLinkKind.ConditionToAction, false, "IF", 54f, ui);
        ui.CreateFlexibleHorizontalSpacer("PinSpacer", pinRow.transform);
        refs.OutputPin = CreatePin("OutWithPin", pinRow.transform, blockData, BossGraphLinkKind.ActionToModifier, true, "WITH", 64f, ui);

        int commandIdx = presets.GetCommandDropdownIndex(blockData.commandType);
        refs.CommandDropdown = CreateLabeledDropdown("CommandField", "BOSS ATTACK", parent, presets.CommandLabels, commandIdx, 1f, ui, dropdownBuilder, dropdownStyle);

        GameObject row1 = ui.CreateHorizontalRow("TuningRow1", parent, 38f, 5f, Color.clear);
        refs.TuningRow1Object = row1;
        refs.WindupDropdown = CreateLabeledDropdown("WindupField", "WIND-UP", row1.transform, presets.WindupLabels, presets.GetWindupIndex(blockData.windupDuration), 1f, ui, dropdownBuilder, dropdownStyle);
        refs.WindupFieldObject = refs.WindupDropdown.transform.parent.gameObject;
        refs.DamageDropdown = CreateLabeledDropdown("DamageField", "DAMAGE", row1.transform, presets.DamageLabels, presets.GetDamageIndex(blockData.damage), 1f, ui, dropdownBuilder, dropdownStyle);
        refs.DamageFieldObject = refs.DamageDropdown.transform.parent.gameObject;

        GameObject row2 = ui.CreateHorizontalRow("TuningRow2", parent, 38f, 5f, Color.clear);
        refs.TuningRow2Object = row2;
        refs.RadiusDropdown = CreateLabeledDropdown("SizeField", "BLAST SIZE", row2.transform, presets.RadiusLabels, presets.GetRadiusIndex(blockData.radius), 1f, ui, dropdownBuilder, dropdownStyle);
        refs.SizeFieldObject = refs.RadiusDropdown.transform.parent.gameObject;
        Transform sizeLabelTf = refs.SizeFieldObject.transform.Find("FieldLabel");
        if (sizeLabelTf != null) { refs.SizeFieldLabelText = sizeLabelTf.GetComponent<UnityEngine.UI.Text>(); }
        refs.CooldownDropdown = CreateLabeledDropdown("CooldownField", "COOLDOWN", row2.transform, presets.CooldownLabels, presets.GetCooldownIndex(blockData.cooldownDuration), 1f, ui, dropdownBuilder, dropdownStyle);
        refs.CooldownFieldObject = refs.CooldownDropdown.transform.parent.gameObject;

        BuildThreatStrip(parent, ui, refs);

        refs.SentenceText = ui.CreateHeightLabel("SentencePreview", "Connect a Condition's THEN pin here to activate this rule.", parent, 10, FontStyle.Italic, new Color(0.98f, 0.78f, 0.34f, 1f), 42f, TextAnchor.UpperLeft);
        refs.SentenceText.horizontalOverflow = HorizontalWrapMode.Wrap;
        refs.SentenceText.verticalOverflow = VerticalWrapMode.Truncate;
    }

    private static void BuildModifierBody(
        Transform parent,
        BossGraphBlockData blockData,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        ProceduralDropdownStyle dropdownStyle,
        BossGraphBlockRefs refs)
    {
        GameObject pinRow = ui.CreateHorizontalRow("PinRow", parent, 24f, 6f, Color.clear);
        refs.InputPin = CreatePin("InAttackPin", pinRow.transform, blockData, BossGraphLinkKind.ActionToModifier, false, "ATTACK", 72f, ui);
        refs.StatusText = ui.CreateFlexibleLabel("StatusText", "Link an Action first.", pinRow.transform, 10, FontStyle.Italic, new Color(0.98f, 0.78f, 0.34f, 1f), TextAnchor.MiddleRight);

        List<string> emptyList = new List<string>();
        emptyList.Add("Connect to an Action first");
        refs.ModifierDropdown = CreateLabeledDropdown("ModifierField", "SPECIAL EFFECT", parent, emptyList, 0, 1f, ui, dropdownBuilder, dropdownStyle);

        refs.ModifierHintText = ui.CreateHeightLabel("ModifierHint", "Uses the standard attack behavior.", parent, 10, FontStyle.Italic, new Color(0.84f, 0.88f, 0.96f, 1f), 28f, TextAnchor.UpperLeft);
        refs.ModifierHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
        refs.ModifierHintText.verticalOverflow = VerticalWrapMode.Truncate;

        refs.BurstRowObject = ui.CreateHorizontalRow("BurstTimingRow", parent, 38f, 5f, Color.clear);
        List<string> shot2Labels = new List<string> { "Quick", "Medium", "Delayed" };
        List<string> shot3Labels = new List<string> { "Two Shots", "Quick", "Medium", "Delayed" };
        refs.BurstShot2Dropdown = CreateLabeledDropdown("Shot2Field", "SHOT 2 DELAY", refs.BurstRowObject.transform, shot2Labels, 0, 1f, ui, dropdownBuilder, dropdownStyle);
        refs.BurstShot3Dropdown = CreateLabeledDropdown("Shot3Field", "SHOT 3 DELAY", refs.BurstRowObject.transform, shot3Labels, 3, 1f, ui, dropdownBuilder, dropdownStyle);
        refs.BurstRowObject.SetActive(false);
    }

    private static void BuildThreatStrip(Transform parent, ProceduralUiFactory ui, BossGraphBlockRefs refs)
    {
        GameObject row = ui.CreateHorizontalRow("ThreatRow", parent, 19f, 6f, new Color(0.06f, 0.09f, 0.15f, 1f));
        refs.ThreatRowObject = row;
        UnityEngine.UI.HorizontalLayoutGroup horizontalLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        horizontalLayout.padding = new RectOffset(6, 6, 2, 2);

        refs.ThreatLabelText = ui.CreateWidthLabel("ThreatLabel", "Threat: 0", row.transform, 102f, 10, FontStyle.Bold, new Color(0.92f, 0.94f, 0.98f, 1f), TextAnchor.MiddleLeft);

        RectTransform track = ui.CreatePanel("ThreatTrack", row.transform, new Color(0.14f, 0.20f, 0.30f, 1f), false);
        UnityEngine.UI.LayoutElement element = track.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.flexibleWidth = 1f;
        element.preferredHeight = 8f;

        refs.ThreatFillRect = ui.CreatePanel("ThreatFill", track, new Color(0.28f, 0.78f, 0.45f, 1f), false);
        refs.ThreatFillRect.anchorMin = Vector2.zero;
        refs.ThreatFillRect.anchorMax = new Vector2(0.5f, 1f);
        refs.ThreatFillRect.offsetMin = Vector2.zero;
        refs.ThreatFillRect.offsetMax = Vector2.zero;
        refs.ThreatFillImage = refs.ThreatFillRect.GetComponent<UnityEngine.UI.Image>();
    }

    private static BossGraphPinView CreatePin(
        string objectName,
        Transform parent,
        BossGraphBlockData blockData,
        BossGraphLinkKind kind,
        bool isOutput,
        string label,
        float width,
        ProceduralUiFactory ui)
    {
        GameObject pinObj = new GameObject(objectName);
        pinObj.transform.SetParent(parent, false);
        BossGraphPinView pin = pinObj.AddComponent<BossGraphPinView>();

        Color baseColor = new Color(0.18f, 0.34f, 0.52f, 1f);
        Color connectedColor = new Color(0.16f, 0.56f, 0.48f, 1f);
        Color highlightColor = new Color(0.32f, 0.78f, 0.96f, 1f);
        if (kind == BossGraphLinkKind.ActionToModifier)
        {
            baseColor = new Color(0.46f, 0.32f, 0.12f, 1f);
            connectedColor = new Color(0.74f, 0.54f, 0.14f, 1f);
            highlightColor = new Color(0.98f, 0.80f, 0.26f, 1f);
        }
        else if (blockData.rulePhase == BossRulePhase.EnragedOnly)
        {
            baseColor = new Color(0.46f, 0.16f, 0.24f, 1f);
            connectedColor = new Color(0.76f, 0.22f, 0.36f, 1f);
            highlightColor = new Color(1.0f, 0.44f, 0.56f, 1f);
        }

        pin.Initialize(blockData.blockId, kind, isOutput, blockData.rulePhase, label, baseColor, connectedColor, highlightColor, ui, width);
        return pin;
    }

    private static UnityEngine.UI.Dropdown CreateLabeledDropdown(
        string objectName,
        string label,
        Transform parent,
        List<string> options,
        int initialIndex,
        float flexWidth,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        ProceduralDropdownStyle dropdownStyle)
    {
        GameObject container = new GameObject(objectName);
        container.transform.SetParent(parent, false);
        container.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = container.AddComponent<UnityEngine.UI.LayoutElement>();
        element.flexibleWidth = flexWidth;
        element.minWidth = 60f;

        UnityEngine.UI.VerticalLayoutGroup verticalLayout = container.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        verticalLayout.spacing = 2f;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;

        ui.CreateHeightLabel("FieldLabel", label, container.transform, 10, FontStyle.Bold, new Color(0.62f, 0.76f, 0.94f, 1f), 12f, TextAnchor.MiddleLeft);
        return dropdownBuilder.CreateDropdown("Dropdown", container.transform, options, initialIndex, 0f, 24f, dropdownStyle);
    }
}
