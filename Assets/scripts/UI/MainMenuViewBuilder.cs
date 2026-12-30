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
    private const float CardWidth = 740f;

    private const int TitleFontSize = 104;
    private const float TitleHeight = 116f;
    private const float TitleSlashWidth = 680f;
    private const float TitleSlashHeight = 32f;

    private const float PlayButtonWidth = 468f;
    private const float PlayButtonHeight = 64f;
    private const int PlayFontSize = 26;

    private const float LoadedRibbonWidth = 420f;
    private const float LoadedRibbonHeight = 36f;

    private const float CreateButtonWidth = 384f;
    private const float CreateButtonHeight = 54f;
    private const float LoadButtonWidth = 352f;
    private const float LoadButtonHeight = 52f;
    private const float FolderButtonWidth = 428f;
    private const float FolderButtonHeight = 52f;
    private const float TutorialButtonWidth = 368f;
    private const float TutorialButtonHeight = 52f;

    private const float SettingsButtonWidth = 204f;
    private const float CreditsButtonWidth = 188f;
    private const float UtilityButtonHeight = 50f;
    private const float UtilityPairGap = 2f;

    private const float ExitButtonWidth = 268f;
    private const float ExitButtonHeight = 46f;

    private const float PlayOffsetX = -4f;
    private const float LoadedOffsetX = 0f;
    private const float CreateOffsetX = 14f;
    private const float LoadOffsetX = -14f;
    private const float FolderOffsetX = 10f;
    private const float TutorialOffsetX = -12f;
    private const float UtilityRowOffsetX = 6f;
    private const float ExitOffsetX = -8f;

    private const int ButtonFontSize = 20;
    private const int ExitFontSize = 18;
    private const int StatusFontSize = 15;

    private static readonly Color PlayNormalFallback = new Color(0.76f, 0.22f, 0.20f, 1f);
    private static readonly Color PlayHoverFallback = new Color(0.88f, 0.28f, 0.26f, 1f);
    private static readonly Color PlayPressedFallback = new Color(0.58f, 0.15f, 0.14f, 1f);

    private static readonly Color StdNormalFallback = new Color(0.18f, 0.22f, 0.29f, 1f);
    private static readonly Color StdHoverFallback = new Color(0.25f, 0.30f, 0.39f, 1f);
    private static readonly Color StdPressedFallback = new Color(0.13f, 0.16f, 0.22f, 1f);

    private static readonly Color ExitNormalFallback = new Color(0.14f, 0.16f, 0.21f, 1f);
    private static readonly Color ExitHoverFallback = new Color(0.22f, 0.25f, 0.32f, 1f);
    private static readonly Color ExitPressedFallback = new Color(0.10f, 0.12f, 0.16f, 1f);

    public static MainMenuViewRefs Build(Transform parent, ProceduralUiFactory ui)
    {
        MainMenuViewRefs refs = new MainMenuViewRefs();
        UiSkinBank skinBank = UiSkinService.GetBank();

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

        RectTransform cardRect = CreateMenuCard(backdropRect);
        refs.MenuCardObject = cardRect.gameObject;

        CreateTitleBlock(cardRect, ui, skinBank);
        ui.CreateVerticalSpacer(cardRect, 14f);

        refs.PlayButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "PlayButton", "Play", cardRect,
            PlayButtonWidth, PlayButtonHeight, PlayOffsetX, -2f, PlayFontSize,
            GetSkin(skinBank, 0), PlayNormalFallback, PlayHoverFallback, PlayPressedFallback);

        BuildLoadedRulesetIndicator(cardRect, ui, skinBank, refs);
        ui.CreateVerticalSpacer(cardRect, 10f);

        refs.CreateButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "CreateButton", "Create", cardRect,
            CreateButtonWidth, CreateButtonHeight, CreateOffsetX, 2f, ButtonFontSize,
            GetSkin(skinBank, 1), StdNormalFallback, StdHoverFallback, StdPressedFallback);

        refs.LoadButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "LoadButton", "Load", cardRect,
            LoadButtonWidth, LoadButtonHeight, LoadOffsetX, -6f, ButtonFontSize,
            GetSkin(skinBank, 2), StdNormalFallback, StdHoverFallback, StdPressedFallback);

        refs.OpenFolderButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "OpenFolderButton", "Open Ruleset Folder", cardRect,
            FolderButtonWidth, FolderButtonHeight, FolderOffsetX, 0f, ButtonFontSize,
            GetSkin(skinBank, 3), StdNormalFallback, StdHoverFallback, StdPressedFallback);

        refs.TutorialButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "TutorialButton", "Tutorial", cardRect,
            TutorialButtonWidth, TutorialButtonHeight, TutorialOffsetX, 2f, ButtonFontSize,
            GetSkin(skinBank, 4), StdNormalFallback, StdHoverFallback, StdPressedFallback);

        CreateUtilitySplitPair(cardRect, ui, skinBank, refs);
        ui.CreateVerticalSpacer(cardRect, 4f);

        refs.ExitButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "ExitButton", "Exit", cardRect,
            ExitButtonWidth, ExitButtonHeight, ExitOffsetX, 0f, ExitFontSize,
            GetSkin(skinBank, 7), ExitNormalFallback, ExitHoverFallback, ExitPressedFallback);

        ui.CreateVerticalSpacer(cardRect, 4f);
        refs.StatusText = ui.CreateHeightLabel(
            "StatusText", "", cardRect, StatusFontSize, FontStyle.Normal,
            UiSkinService.WarmBoneText, 34f, TextAnchor.MiddleCenter);
        refs.StatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiSkinService.EnsureTextShadow(refs.StatusText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.5f, -1.5f));

        return refs;
    }

    private static RectTransform CreateMenuCard(Transform parent)
    {
        GameObject cardObject = new GameObject("MenuCard");
        cardObject.transform.SetParent(parent, false);
        RectTransform cardRect = cardObject.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, 8f);
        cardRect.sizeDelta = new Vector2(CardWidth, 0f);

        UnityEngine.UI.VerticalLayoutGroup layout = cardObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 8, 8);
        layout.spacing = 9f;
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

    private static void CreateTitleBlock(Transform parent, ProceduralUiFactory ui, UiSkinBank skinBank)
    {
        UnityEngine.UI.Text titleText = ui.CreateHeightLabel(
            "TitleText", "BOSSRUSH", parent, TitleFontSize, FontStyle.Bold,
            UiSkinService.WarmBoneText, TitleHeight, TextAnchor.MiddleCenter);
        UiSkinService.ApplyTitleStyle(titleText, true);
        UiSkinService.EnsureTextOutline(titleText.gameObject, new Color(0.03f, 0.012f, 0.014f, 0.98f), 3.2f);
        UiSkinService.EnsureTextShadow(titleText.gameObject, new Color(0f, 0f, 0f, 0.96f), new Vector2(4f, -4f));

        RectTransform slashSlot = MainMenuShardButtonBuilder.CreateRowSlot("TitleSlashSlot", parent, TitleSlashHeight);
        GameObject slashObject = new GameObject("TitleCrimsonSlash");
        slashObject.transform.SetParent(slashSlot, false);
        RectTransform slashRect = slashObject.AddComponent<RectTransform>();
        MainMenuShardButtonBuilder.CenterRect(slashRect, TitleSlashWidth, TitleSlashHeight, 0f);

        UnityEngine.UI.Image slashImage = slashObject.AddComponent<UnityEngine.UI.Image>();
        slashImage.raycastTarget = false;
        if (skinBank != null && skinBank.MenuTitleSlashSprite != null)
        {
            slashImage.sprite = skinBank.MenuTitleSlashSprite;
            slashImage.type = UnityEngine.UI.Image.Type.Simple;
            slashImage.color = Color.white;
        }
        else
        {
            slashImage.sprite = ui.WhiteSprite;
            slashImage.color = UiSkinService.CrimsonAccent;
            slashRect.sizeDelta = new Vector2(420f, 3f);
        }
    }

    private static void BuildLoadedRulesetIndicator(
        Transform parent,
        ProceduralUiFactory ui,
        UiSkinBank skinBank,
        MainMenuViewRefs refs)
    {
        RectTransform slotRect = MainMenuShardButtonBuilder.CreateRowSlot("LoadedRulesetSlot", parent, LoadedRibbonHeight);
        GameObject indicatorObject = new GameObject("LoadedRulesetIndicator");
        indicatorObject.transform.SetParent(slotRect, false);
        RectTransform indicatorRect = indicatorObject.AddComponent<RectTransform>();
        MainMenuShardButtonBuilder.CenterRect(indicatorRect, LoadedRibbonWidth, LoadedRibbonHeight, LoadedOffsetX);

        refs.LoadedRulesetBackground = indicatorObject.AddComponent<UnityEngine.UI.Image>();
        if (skinBank != null && skinBank.MenuLoadedRibbonSprite != null)
        {
            refs.LoadedRulesetBackground.sprite = skinBank.MenuLoadedRibbonSprite;
            refs.LoadedRulesetBackground.type = UnityEngine.UI.Image.Type.Simple;
        }
        else
        {
            refs.LoadedRulesetBackground.sprite = ui.WhiteSprite;
        }
        refs.LoadedRulesetBackground.color = new Color(0.04f, 0.025f, 0.025f, 0.44f);
        refs.LoadedRulesetBackground.raycastTarget = false;

        GameObject textObject = new GameObject("LoadedRulesetText");
        textObject.transform.SetParent(indicatorObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 0f);
        textRect.offsetMax = new Vector2(-14f, 0f);

        refs.LoadedRulesetText = textObject.AddComponent<UnityEngine.UI.Text>();
        refs.LoadedRulesetText.text = "Loaded: Default (Corrupted Tree)";
        refs.LoadedRulesetText.fontSize = 17;
        UiSkinService.ApplyBodyFontForStyle(refs.LoadedRulesetText, FontStyle.Normal);
        refs.LoadedRulesetText.alignment = TextAnchor.MiddleCenter;
        refs.LoadedRulesetText.color = UiSkinService.MutedAshText;
        refs.LoadedRulesetText.raycastTarget = false;
        UiSkinService.EnsureTextOutline(textObject, new Color(0.02f, 0.01f, 0.01f, 0.94f), 1.4f);
        UiSkinService.EnsureTextShadow(textObject, new Color(0f, 0f, 0f, 0.98f), new Vector2(1.8f, -1.8f));
    }

    private static void CreateUtilitySplitPair(
        Transform parent,
        ProceduralUiFactory ui,
        UiSkinBank skinBank,
        MainMenuViewRefs refs)
    {
        RectTransform rowSlot = MainMenuShardButtonBuilder.CreateRowSlot("UtilityButtonsRow", parent, UtilityButtonHeight);

        float totalWidth = SettingsButtonWidth + UtilityPairGap + CreditsButtonWidth;
        float leftCenterX = UtilityRowOffsetX - (totalWidth * 0.5f) + (SettingsButtonWidth * 0.5f);
        float rightCenterX = UtilityRowOffsetX + (totalWidth * 0.5f) - (CreditsButtonWidth * 0.5f);

        refs.SettingsButton = MainMenuShardButtonBuilder.CreateButtonInSlot(
            ui, "SettingsButton", "Settings", rowSlot,
            SettingsButtonWidth, UtilityButtonHeight, leftCenterX, -5f, ButtonFontSize,
            GetSkin(skinBank, 5), StdNormalFallback, StdHoverFallback, StdPressedFallback);

        refs.CreditsButton = MainMenuShardButtonBuilder.CreateButtonInSlot(
            ui, "CreditsButton", "Credits", rowSlot,
            CreditsButtonWidth, UtilityButtonHeight, rightCenterX, 5f, ButtonFontSize,
            GetSkin(skinBank, 6), StdNormalFallback, StdHoverFallback, StdPressedFallback);
    }

    private static MenuIrregularButtonSkin GetSkin(UiSkinBank bank, int slotIndex)
    {
        if (bank == null)
        {
            return null;
        }

        if (slotIndex == 0) { return bank.MenuPlayButtonSkin; }
        if (slotIndex == 1) { return bank.MenuCreateButtonSkin; }
        if (slotIndex == 2) { return bank.MenuLoadButtonSkin; }
        if (slotIndex == 3) { return bank.MenuFolderButtonSkin; }
        if (slotIndex == 4) { return bank.MenuTutorialButtonSkin; }
        if (slotIndex == 5) { return bank.MenuSettingsButtonSkin; }
        if (slotIndex == 6) { return bank.MenuCreditsButtonSkin; }
        if (slotIndex == 7) { return bank.MenuExitButtonSkin; }
        return null;
    }
}
