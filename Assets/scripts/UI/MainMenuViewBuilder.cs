using UnityEngine;

public class MainMenuViewRefs
{
    public Transform CanvasTransform;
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
}

public static class MainMenuViewBuilder
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float CardWidth = 408f;
    private const float ButtonHeight = 48f;
    private const int TitleFontSize = 44;
    private const int SubtitleFontSize = 17;
    private const int ButtonFontSize = 20;
    private const int StatusFontSize = 14;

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

        RectTransform backdropRect = ui.CreatePanel("Backdrop", refs.CanvasTransform, new Color(0.02f, 0.03f, 0.05f, 0.16f), false);
        ProceduralUiFactory.StretchFull(backdropRect);

        RectTransform cardRect = CreateMenuCard(backdropRect, ui);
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
            new Color(0.14f, 0.34f, 0.44f, 1f),
            new Color(0.20f, 0.46f, 0.58f, 1f),
            new Color(0.10f, 0.25f, 0.33f, 1f)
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
            new Color(0.75f, 0.80f, 0.88f, 1f),
            36f,
            TextAnchor.MiddleCenter
        );
        refs.StatusText.horizontalOverflow = HorizontalWrapMode.Wrap;

        return refs;
    }

    private static RectTransform CreateMenuCard(Transform parent, ProceduralUiFactory ui)
    {
        RectTransform cardRect = ui.CreatePanel("MenuCard", parent, new Color(0.05f, 0.07f, 0.11f, 0.48f), false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(CardWidth, 0f);

        UnityEngine.UI.Outline cardOutline = cardRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
        cardOutline.effectColor = new Color(0.36f, 0.44f, 0.58f, 0.42f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup layout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 26, 22);
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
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
            new Color(0.97f, 0.98f, 1f, 1f),
            52f,
            TextAnchor.MiddleCenter
        );
        CombatHudBarBuilder.AddTextShadow(titleText.gameObject);

        UnityEngine.UI.Text subtitleText = ui.CreateHeightLabel(
            "SubtitleText",
            "Boss Encounter Builder",
            parent,
            SubtitleFontSize,
            FontStyle.Normal,
            new Color(0.76f, 0.82f, 0.90f, 1f),
            24f,
            TextAnchor.MiddleCenter
        );
        CombatHudBarBuilder.AddTextShadow(subtitleText.gameObject);
    }

    private static void BuildLoadedRulesetIndicator(Transform parent, ProceduralUiFactory ui, MainMenuViewRefs refs)
    {
        GameObject indicatorObject = new GameObject("LoadedRulesetIndicator");
        indicatorObject.transform.SetParent(parent, false);
        indicatorObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = indicatorObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = 36f;
        element.minHeight = 36f;

        refs.LoadedRulesetBackground = indicatorObject.AddComponent<UnityEngine.UI.Image>();
        refs.LoadedRulesetBackground.sprite = ui.WhiteSprite;
        refs.LoadedRulesetBackground.color = new Color(0.14f, 0.17f, 0.23f, 0.90f);
        refs.LoadedRulesetBackground.raycastTarget = false;

        GameObject textObject = new GameObject("LoadedRulesetText");
        textObject.transform.SetParent(indicatorObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 0f);
        textRect.offsetMax = new Vector2(-12f, 0f);

        refs.LoadedRulesetText = textObject.AddComponent<UnityEngine.UI.Text>();
        refs.LoadedRulesetText.font = ui.UiFont;
        refs.LoadedRulesetText.text = "Loaded: Default (Corrupted Tree)";
        refs.LoadedRulesetText.fontSize = 15;
        refs.LoadedRulesetText.fontStyle = FontStyle.Bold;
        refs.LoadedRulesetText.alignment = TextAnchor.MiddleCenter;
        refs.LoadedRulesetText.color = new Color(0.68f, 0.74f, 0.84f, 1f);
        refs.LoadedRulesetText.raycastTarget = false;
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
