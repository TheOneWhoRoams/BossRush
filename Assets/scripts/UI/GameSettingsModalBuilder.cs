using System.Collections.Generic;
using UnityEngine;

public class GameSettingsModalRefs
{
    public GameObject RootObject;
    public RectTransform CardRect;
    public UnityEngine.UI.Slider VolumeSlider;
    public UnityEngine.UI.Text VolumeValueText;
    public UnityEngine.UI.Slider SfxVolumeSlider;
    public UnityEngine.UI.Text SfxVolumeValueText;
    public UnityEngine.UI.Slider MusicVolumeSlider;
    public UnityEngine.UI.Text MusicVolumeValueText;
    public UnityEngine.UI.Slider AmbienceVolumeSlider;
    public UnityEngine.UI.Text AmbienceVolumeValueText;
    public UnityEngine.UI.Slider SensitivitySlider;
    public UnityEngine.UI.Text SensitivityValueText;
    public UnityEngine.UI.Dropdown ResolutionDropdown;
    public UnityEngine.UI.Dropdown DisplayModeDropdown;
    public UnityEngine.UI.Button VSyncButton;
    public UnityEngine.UI.Text VSyncButtonLabel;
    public UnityEngine.UI.Button CreateTemplateButton;
    public UnityEngine.UI.Text CreateTemplateButtonLabel;
    public UnityEngine.UI.Button ResetButton;
    public UnityEngine.UI.Button CloseButton;
    public UnityEngine.UI.Text StatusText;
}

public static class GameSettingsModalBuilder
{
    public static GameSettingsModalRefs Build(
        Transform canvasTransform,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder)
    {
        GameSettingsModalRefs refs = new GameSettingsModalRefs();

        RectTransform backdrop = ui.CreatePanel("SettingsModalBackdrop", canvasTransform, UiSkinService.ModalBackdrop, true);
        ProceduralUiFactory.StretchFull(backdrop);
        refs.RootObject = backdrop.gameObject;

        refs.CardRect = ui.CreatePanel("SettingsCard", backdrop, new Color(0.08f, 0.06f, 0.055f, 0.80f), true);
        refs.CardRect.anchorMin = new Vector2(0.5f, 0.5f);
        refs.CardRect.anchorMax = new Vector2(0.5f, 0.5f);
        refs.CardRect.pivot = new Vector2(0.5f, 0.5f);
        refs.CardRect.anchoredPosition = Vector2.zero;
        refs.CardRect.sizeDelta = new Vector2(640f, 0f);

        bool appliedPanel = UiSkinService.ApplySmokedBarkPanel(refs.CardRect.GetComponent<UnityEngine.UI.Image>(), 1.0f);
        if (appliedPanel == false)
        {
            UnityEngine.UI.Outline outline = refs.CardRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.45f, 0.25f, 0.20f, 0.72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        UnityEngine.UI.VerticalLayoutGroup cardLayout = refs.CardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(30, 30, 26, 26);
        cardLayout.spacing = 12f;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = refs.CardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        BuildAccentRule(refs.CardRect, ui, UiSkinService.CrimsonAccent, 3f);
        BuildHeaderRow(refs.CardRect, ui);
        ui.CreateVerticalSpacer(refs.CardRect, 2f);

        BuildSliderRow(
            refs.CardRect,
            ui,
            "MasterVolumeRow",
            "Master Volume",
            0f,
            1f,
            out refs.VolumeSlider,
            out refs.VolumeValueText
        );

        BuildSliderRow(
            refs.CardRect,
            ui,
            "SfxVolumeRow",
            "SFX Volume",
            0f,
            1f,
            out refs.SfxVolumeSlider,
            out refs.SfxVolumeValueText
        );

        BuildSliderRow(
            refs.CardRect,
            ui,
            "MusicVolumeRow",
            "Music Volume",
            0f,
            1f,
            out refs.MusicVolumeSlider,
            out refs.MusicVolumeValueText
        );

        BuildSliderRow(
            refs.CardRect,
            ui,
            "AmbienceVolumeRow",
            "Ambience Volume",
            0f,
            1f,
            out refs.AmbienceVolumeSlider,
            out refs.AmbienceVolumeValueText
        );

        BuildSliderRow(
            refs.CardRect,
            ui,
            "MouseSensitivityRow",
            "Mouse Sensitivity",
            GameSettingsService.MinMouseSensitivity,
            GameSettingsService.MaxMouseSensitivity,
            out refs.SensitivitySlider,
            out refs.SensitivityValueText
        );

        ProceduralDropdownStyle dropdownStyle = CreateSettingsDropdownStyle();
        refs.ResolutionDropdown = BuildDropdownRow(refs.CardRect, ui, dropdownBuilder, "ResolutionRow", "Resolution", new List<string> { "1920 x 1080" }, dropdownStyle);
        refs.DisplayModeDropdown = BuildDropdownRow(refs.CardRect, ui, dropdownBuilder, "DisplayModeRow", "Display Mode", GameSettingsService.BuildDisplayModeLabels(), dropdownStyle);
        BuildVSyncRow(refs.CardRect, ui, refs);
        BuildCreateTemplateRow(refs.CardRect, ui, refs);

        refs.StatusText = ui.CreateHeightLabel(
            "SettingsStatusText",
            "Changes save and apply immediately.",
            refs.CardRect,
            14,
            FontStyle.Normal,
            UiSkinService.MutedAshText,
            24f,
            TextAnchor.MiddleLeft
        );

        BuildFooterRow(refs.CardRect, ui, refs);
        refs.RootObject.SetActive(false);
        return refs;
    }

    private static void BuildHeaderRow(Transform parent, ProceduralUiFactory ui)
    {
        GameObject row = ui.CreateHorizontalRow("HeaderRow", parent, 40f, 8f, Color.clear);
        UnityEngine.UI.Text title = ui.CreateFlexibleLabel("TitleLabel", "SETTINGS", row.transform, 24, FontStyle.Bold, UiSkinService.WarmBoneText, TextAnchor.MiddleLeft);
        UiSkinService.ApplyTitleStyle(title, false);
    }

    private static void BuildSliderRow(
        Transform parent,
        ProceduralUiFactory ui,
        string rowName,
        string labelText,
        float minValue,
        float maxValue,
        out UnityEngine.UI.Slider slider,
        out UnityEngine.UI.Text valueLabel)
    {
        GameObject row = ui.CreateHorizontalRow(rowName, parent, 44f, 12f, new Color(0.11f, 0.08f, 0.075f, 0.62f));
        UnityEngine.UI.HorizontalLayoutGroup hLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(14, 14, 6, 6);

        ui.CreateWidthLabel("Label", labelText, row.transform, 182f, 16, FontStyle.Bold, UiSkinService.WarmBoneText, TextAnchor.MiddleLeft);

        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(row.transform, false);
        RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
        UnityEngine.UI.LayoutElement sliderElement = sliderObj.AddComponent<UnityEngine.UI.LayoutElement>();
        sliderElement.flexibleWidth = 1f;
        sliderElement.preferredHeight = 26f;

        RectTransform bgRect = ui.CreatePanel("Background", sliderRect, new Color(0.05f, 0.035f, 0.035f, 0.94f), true);
        bgRect.anchorMin = new Vector2(0f, 0.5f);
        bgRect.anchorMax = new Vector2(1f, 0.5f);
        bgRect.pivot = new Vector2(0.5f, 0.5f);
        bgRect.sizeDelta = new Vector2(0f, 10f);

        GameObject fillAreaObj = new GameObject("FillArea");
        fillAreaObj.transform.SetParent(sliderRect, false);
        RectTransform fillAreaRect = fillAreaObj.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
        fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
        fillAreaRect.offsetMin = new Vector2(6f, -5f);
        fillAreaRect.offsetMax = new Vector2(-6f, 5f);

        RectTransform fillRect = ui.CreatePanel("Fill", fillAreaRect, UiSkinService.CrimsonAccent, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        GameObject handleAreaObj = new GameObject("HandleSlideArea");
        handleAreaObj.transform.SetParent(sliderRect, false);
        RectTransform handleAreaRect = handleAreaObj.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = new Vector2(0f, 0.5f);
        handleAreaRect.anchorMax = new Vector2(1f, 0.5f);
        handleAreaRect.pivot = new Vector2(0.5f, 0.5f);
        handleAreaRect.offsetMin = new Vector2(8f, -11f);
        handleAreaRect.offsetMax = new Vector2(-8f, 11f);

        RectTransform handleRect = ui.CreatePanel("Handle", handleAreaRect, UiSkinService.WarmBoneText, true);
        handleRect.sizeDelta = new Vector2(16f, 0f);

        slider = sliderObj.AddComponent<UnityEngine.UI.Slider>();
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleRect.GetComponent<UnityEngine.UI.Image>();
        slider.minValue = minValue;
        slider.maxValue = maxValue;
        slider.wholeNumbers = false;

        valueLabel = ui.CreateWidthLabel("ValueLabel", "", row.transform, 64f, 15, FontStyle.Bold, UiSkinService.EmberHighlight, TextAnchor.MiddleRight);
    }

    private static UnityEngine.UI.Dropdown BuildDropdownRow(
        Transform parent,
        ProceduralUiFactory ui,
        ProceduralUiDropdownBuilder dropdownBuilder,
        string rowName,
        string labelText,
        List<string> options,
        ProceduralDropdownStyle style)
    {
        GameObject row = ui.CreateHorizontalRow(rowName, parent, 44f, 12f, new Color(0.11f, 0.08f, 0.075f, 0.62f));
        UnityEngine.UI.HorizontalLayoutGroup hLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(14, 14, 6, 6);

        ui.CreateWidthLabel("Label", labelText, row.transform, 182f, 16, FontStyle.Bold, UiSkinService.WarmBoneText, TextAnchor.MiddleLeft);

        UnityEngine.UI.Dropdown dropdown = dropdownBuilder.CreateDropdown("Dropdown", row.transform, options, 0, 0f, 32f, style);
        UnityEngine.UI.LayoutElement element = dropdown.GetComponent<UnityEngine.UI.LayoutElement>();
        if (element != null)
        {
            element.flexibleWidth = 1f;
        }
        return dropdown;
    }

    private static void BuildVSyncRow(Transform parent, ProceduralUiFactory ui, GameSettingsModalRefs refs)
    {
        GameObject row = ui.CreateHorizontalRow("VSyncRow", parent, 44f, 12f, new Color(0.11f, 0.08f, 0.075f, 0.62f));
        UnityEngine.UI.HorizontalLayoutGroup hLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(14, 14, 6, 6);

        ui.CreateWidthLabel("Label", "VSync", row.transform, 182f, 16, FontStyle.Bold, UiSkinService.WarmBoneText, TextAnchor.MiddleLeft);
        ui.CreateFlexibleHorizontalSpacer("Spacer", row.transform);

        refs.VSyncButton = ui.CreateButton(
            "VSyncToggleButton",
            "On",
            row.transform,
            120f,
            32f,
            15,
            Color.white,
            new Color(0.16f, 0.44f, 0.34f, 1f),
            new Color(0.22f, 0.56f, 0.44f, 1f),
            new Color(0.12f, 0.33f, 0.25f, 1f),
            false
        );

        Transform labelTf = refs.VSyncButton.transform.Find("Label");
        if (labelTf != null)
        {
            refs.VSyncButtonLabel = labelTf.GetComponent<UnityEngine.UI.Text>();
        }
    }

    private static void BuildCreateTemplateRow(Transform parent, ProceduralUiFactory ui, GameSettingsModalRefs refs)
    {
        GameObject row = ui.CreateHorizontalRow("CreateTemplateRow", parent, 44f, 12f, new Color(0.11f, 0.08f, 0.075f, 0.62f));
        UnityEngine.UI.HorizontalLayoutGroup hLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(14, 14, 6, 6);

        ui.CreateWidthLabel("Label", "New Boss Template", row.transform, 182f, 16, FontStyle.Bold, UiSkinService.WarmBoneText, TextAnchor.MiddleLeft);
        ui.CreateFlexibleHorizontalSpacer("Spacer", row.transform);

        refs.CreateTemplateButton = ui.CreateButton(
            "CreateTemplateToggleButton",
            "Default Moveset",
            row.transform,
            190f,
            32f,
            15,
            Color.white,
            new Color(0.16f, 0.44f, 0.34f, 1f),
            new Color(0.22f, 0.56f, 0.44f, 1f),
            new Color(0.12f, 0.33f, 0.25f, 1f),
            false
        );

        Transform labelTf = refs.CreateTemplateButton.transform.Find("Label");
        if (labelTf != null)
        {
            refs.CreateTemplateButtonLabel = labelTf.GetComponent<UnityEngine.UI.Text>();
        }
    }

    private static void BuildFooterRow(Transform parent, ProceduralUiFactory ui, GameSettingsModalRefs refs)
    {
        GameObject row = ui.CreateHorizontalRow("FooterRow", parent, 44f, 12f, Color.clear);
        refs.ResetButton = ui.CreateButton(
            "ResetDefaultsButton",
            "Reset Defaults",
            row.transform,
            170f,
            42f,
            15,
            new Color(0.92f, 0.94f, 0.98f, 1f),
            new Color(0.20f, 0.24f, 0.32f, 1f),
            new Color(0.28f, 0.33f, 0.43f, 1f),
            new Color(0.15f, 0.18f, 0.24f, 1f),
            false
        );
        ui.CreateFlexibleHorizontalSpacer("FooterSpacer", row.transform);
        refs.CloseButton = ui.CreateButton(
            "CloseSettingsButton",
            "Close",
            row.transform,
            150f,
            42f,
            16,
            new Color(0.96f, 0.97f, 1f, 1f),
            new Color(0.72f, 0.22f, 0.24f, 1f),
            new Color(0.86f, 0.28f, 0.30f, 1f),
            new Color(0.54f, 0.15f, 0.17f, 1f),
            false
        );
    }

    private static void BuildAccentRule(Transform parent, ProceduralUiFactory ui, Color color, float height)
    {
        RectTransform rule = ui.CreatePanel("TopAccentRule", parent, color, false);
        UnityEngine.UI.LayoutElement element = rule.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
    }

    private static ProceduralDropdownStyle CreateSettingsDropdownStyle()
    {
        ProceduralDropdownStyle style = new ProceduralDropdownStyle();
        style.NormalColor = new Color(0.17f, 0.12f, 0.10f, 0.96f);
        style.HighlightedColor = new Color(0.26f, 0.17f, 0.14f, 1f);
        style.PressedColor = new Color(0.12f, 0.08f, 0.07f, 1f);
        style.SelectedColor = new Color(0.22f, 0.15f, 0.12f, 1f);
        style.CaptionColor = UiSkinService.WarmBoneText;
        style.ArrowColor = UiSkinService.EmberHighlight;
        style.TemplateColor = new Color(0.08f, 0.06f, 0.055f, 0.96f);
        style.ItemBackgroundColor = new Color(0.15f, 0.10f, 0.09f, 1f);
        style.CheckmarkColor = UiSkinService.CrimsonAccent;
        style.CaptionFontSize = 15;
        style.CaptionFontStyle = FontStyle.Bold;
        style.ItemHeight = 30f;
        style.TemplateHeight = 160f;
        return style;
    }
}
