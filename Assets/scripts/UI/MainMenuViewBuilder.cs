using UnityEngine;

public class MainMenuViewRefs
{
    public Transform CanvasTransform;
    public GameObject MenuCardObject;
    public UnityEngine.UI.RawImage DioramaDissolveOverlay;
    public UnityEngine.UI.Image DioramaFadeVeil;
    public UnityEngine.UI.Button PlayButton;
    public UnityEngine.UI.Button CreateButton;
    public UnityEngine.UI.Button LoadButton;
    public UnityEngine.UI.Button OpenFolderButton;
    public UnityEngine.UI.Button TutorialButton;
    public UnityEngine.UI.Button SettingsButton;
    public UnityEngine.UI.Button CreditsButton;
    public UnityEngine.UI.Button ExitButton;
    public UnityEngine.UI.Text LoadedRulesetText;
    public UnityEngine.UI.Image LoadedRulesetBackground;
    public UnityEngine.UI.Text StatusText;

    public void SetMenuCardVisible(bool visible)
    {
        if (MenuCardObject != null && MenuCardObject.activeSelf != visible)
        {
            MenuCardObject.SetActive(visible);
        }
    }
}

public static class MainMenuViewBuilder
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float CardWidth = 428f;
    private const float ButtonHeight = 48f;
    private const int TitleFontSize = 48;
    private const int SubtitleFontSize = 18;
    private const int ButtonFontSize = 20;
    private const int StatusFontSize = 15;

    public static MainMenuViewRefs Build(Transform parent, ProceduralUiFactory ui)
    {
        MainMenuViewRefs refs = new MainMenuViewRefs();

        GameObject canvasObject = ui.CreateOverlayCanvas("MainMenuCanvas", parent, ReferenceWidth, ReferenceHeight);
        refs.CanvasTransform = canvasObject.transform;

        GameObject dissolveObj = new GameObject("DioramaDissolveOverlay");
        dissolveObj.transform.SetParent(refs.CanvasTransform, false);
        RectTransform dissolveRect = dissolveObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(dissolveRect);
        refs.DioramaDissolveOverlay = dissolveObj.AddComponent<UnityEngine.UI.RawImage>();
        refs.DioramaDissolveOverlay.color = new Color(1f, 1f, 1f, 0f);
        refs.DioramaDissolveOverlay.raycastTarget = false;
        dissolveObj.SetActive(false);

        RectTransform fadeVeilRect = ui.CreatePanel("DioramaFadeVeil", refs.CanvasTransform, new Color(0.02f, 0.03f, 0.05f, 0f), false);
        ProceduralUiFactory.StretchFull(fadeVeilRect);
        refs.DioramaFadeVeil = fadeVeilRect.GetComponent<UnityEngine.UI.Image>();

        RectTransform backdropRect = ui.CreatePanel("Backdrop", refs.CanvasTransform, new Color(0.02f, 0.015f, 0.02f, 0.14f), false);
        ProceduralUiFactory.StretchFull(backdropRect);

        RectTransform cardRect = CreateMenuCard(backdropRect, ui);
        refs.MenuCardObject = cardRect.gameObject;
        CreateTitleBlock(cardRect, ui);
        ui.CreateVerticalSpacer(cardRect, 12f);

        refs.PlayButton = CreateMenuButton(
            ui,
            "PlayButton",
            "Play",
            cardRect,
            new Color(0.76f, 0.22f, 0.20f, 1f),
            new Color(0.88f, 0.28f, 0.26f, 1f),
            new Color(0.58f, 0.15f, 0.14f, 1f)
        );

        BuildLoadedRulesetIndicator(cardRect, ui, refs);
        ui.CreateVerticalSpacer(cardRect, 14f);

        refs.CreateButton = CreateMenuButton(
            ui,
            "CreateButton",
            "Create",
            cardRect,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );

        refs.LoadButton = CreateMenuButton(
            ui,
            "LoadButton",
            "Load",
            cardRect,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );

        refs.OpenFolderButton = CreateMenuButton(
            ui,
            "OpenFolderButton",
            "Open Ruleset Folder",
            cardRect,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );

        refs.TutorialButton = CreateMenuButton(
            ui,
            "TutorialButton",
            "Tutorial",
            cardRect,
            new Color(0.24f, 0.20f, 0.17f, 1f),
            new Color(0.32f, 0.26f, 0.22f, 1f),
            new Color(0.16f, 0.13f, 0.11f, 1f)
        );

        GameObject utilityRow = ui.CreateHorizontalRow("UtilityButtonsRow", cardRect, ButtonHeight, 12f, Color.clear);
        UnityEngine.UI.HorizontalLayoutGroup utilityLayout = utilityRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        if (utilityLayout != null)
        {
            utilityLayout.childForceExpandWidth = true;
        }

        refs.SettingsButton = CreateMenuButton(
            ui,
            "SettingsButton",
            "Settings",
            utilityRow.transform,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );

        refs.CreditsButton = CreateMenuButton(
            ui,
            "CreditsButton",
            "Credits",
            utilityRow.transform,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );

        refs.ExitButton = CreateMenuButton(
            ui,
            "ExitButton",
            "Exit",
            cardRect,
            new Color(0.14f, 0.16f, 0.21f, 1f),
            new Color(0.22f, 0.25f, 0.32f, 1f),
            new Color(0.10f, 0.12f, 0.16f, 1f)
        );

        ui.CreateVerticalSpacer(cardRect, 6f);
        refs.StatusText = ui.CreateHeightLabel(
            "StatusText",
            "",
            cardRect,
            StatusFontSize,
            FontStyle.Normal,
            UiSkinService.WarmBoneText,
            36f,
            TextAnchor.MiddleCenter
        );
        refs.StatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiSkinService.EnsureTextShadow(refs.StatusText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.5f, -1.5f));

        return refs;
    }

    private static RectTransform CreateMenuCard(Transform parent, ProceduralUiFactory ui)
    {
        GameObject cardObject = new GameObject("MenuCard");
        cardObject.transform.SetParent(parent, false);
        RectTransform cardRect = cardObject.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(CardWidth, 0f);

        UnityEngine.UI.VerticalLayoutGroup layout = cardObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 12, 12);
        layout.spacing = 11f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        return cardRect;
    }

    private static void CreateTitleBlock(Transform parent, ProceduralUiFactory ui)
    {
        UnityEngine.UI.Text titleText = ui.CreateHeightLabel(
            "TitleText",
            "BOSSRUSH",
            parent,
            TitleFontSize,
            FontStyle.Bold,
            UiSkinService.WarmBoneText,
            68f,
            TextAnchor.MiddleCenter
        );
        UiSkinService.ApplyTitleStyle(titleText, true);

        RectTransform ruleRect = ui.CreatePanel("TitleCrimsonRule", parent, UiSkinService.CrimsonAccent, false);
        UnityEngine.UI.LayoutElement ruleElement = ruleRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        ruleElement.preferredHeight = 3f;
        ruleElement.minHeight = 3f;

        UnityEngine.UI.Text subtitleText = ui.CreateHeightLabel(
            "SubtitleText",
            "Boss Encounter Builder",
            parent,
            SubtitleFontSize,
            FontStyle.Bold,
            UiSkinService.MutedAshText,
            24f,
            TextAnchor.MiddleCenter
        );
        UiSkinService.EnsureTextOutline(subtitleText.gameObject, new Color(0.03f, 0.015f, 0.015f, 0.92f), 1.2f);
        UiSkinService.EnsureTextShadow(subtitleText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.5f, -1.5f));
    }

    private static void BuildLoadedRulesetIndicator(Transform parent, ProceduralUiFactory ui, MainMenuViewRefs refs)
    {
        GameObject indicatorObject = new GameObject("LoadedRulesetIndicator");
        indicatorObject.transform.SetParent(parent, false);
        indicatorObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = indicatorObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = 32f;
        element.minHeight = 32f;

        refs.LoadedRulesetBackground = indicatorObject.AddComponent<UnityEngine.UI.Image>();
        refs.LoadedRulesetBackground.sprite = ui.WhiteSprite;
        refs.LoadedRulesetBackground.color = new Color(0.04f, 0.025f, 0.025f, 0.44f);
        refs.LoadedRulesetBackground.raycastTarget = false;

        GameObject textObject = new GameObject("LoadedRulesetText");
        textObject.transform.SetParent(indicatorObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 0f);
        textRect.offsetMax = new Vector2(-12f, 0f);

        refs.LoadedRulesetText = textObject.AddComponent<UnityEngine.UI.Text>();
        refs.LoadedRulesetText.text = "Loaded: Default (Corrupted Tree)";
        refs.LoadedRulesetText.fontSize = 16;
        UiSkinService.ApplyBodyFontForStyle(refs.LoadedRulesetText, FontStyle.Normal);
        refs.LoadedRulesetText.alignment = TextAnchor.MiddleCenter;
        refs.LoadedRulesetText.color = UiSkinService.MutedAshText;
        refs.LoadedRulesetText.raycastTarget = false;
        UiSkinService.EnsureTextShadow(textObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.5f, -1.5f));
    }

    private static UnityEngine.UI.Button CreateMenuButton(
        ProceduralUiFactory ui,
        string objectName,
        string labelText,
        Transform parent,
        Color normalColor,
        Color highlightedColor,
        Color pressedColor)
    {
        return ui.CreateButton(
            objectName,
            labelText,
            parent,
            0f,
            ButtonHeight,
            ButtonFontSize,
            new Color(0.95f, 0.96f, 0.98f, 1f),
            normalColor,
            highlightedColor,
            pressedColor,
            true
        );
    }
}
