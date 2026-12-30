using UnityEngine;

public class CombatHudOverlayRefs
{
    public GameObject OverlayRootObject;
    public CanvasGroup OverlayCanvasGroup;
    public UnityEngine.UI.Outline OverlayCardOutline;
    public UnityEngine.UI.Image OverlayTopRule;
    public UnityEngine.UI.Image OverlayBottomRule;
    public UnityEngine.UI.Text OverlayTitleText;
    public UnityEngine.UI.Text OverlaySubtitleText;
    public UnityEngine.UI.Text OverlayStatsText;
    public UnityEngine.UI.Button ResumeButton;
    public UnityEngine.UI.Button RetryButton;
    public UnityEngine.UI.Button EditBossButton;
    public UnityEngine.UI.Button SettingsButton;
    public UnityEngine.UI.Button MainMenuButton;
    public GameObject ResumeRowSlot;
    public GameObject EditBossRowSlot;
    public GameObject SettingsRowSlot;
    public GameObject ControlsPanelObject;
    public bool OverlayTopRuleUsesSlashSprite;
}

public static class CombatHudOverlayBuilder
{
    private const float OverlayCardWidth = 680f;
    private const float TitleHeight = 86f;
    private const float TitleSlashWidth = 560f;
    private const float TitleSlashHeight = 26f;

    private const float ResumeWidth = 440f;
    private const float ResumeHeight = 58f;
    private const int ResumeFontSize = 23;

    private const float RetryPauseWidth = 384f;
    private const float RetryPauseHeight = 50f;
    private const float RetryOutcomeWidth = 440f;
    private const float RetryOutcomeHeight = 58f;

    private const float EditBossWidth = 424f;
    private const float EditBossHeight = 50f;
    private const float SettingsWidth = 352f;
    private const float SettingsHeight = 48f;
    private const float MainMenuWidth = 286f;
    private const float MainMenuHeight = 44f;

    private const float ResumeOffsetX = -4f;
    private const float RetryPauseOffsetX = 14f;
    private const float RetryOutcomeOffsetX = -4f;
    private const float EditBossOffsetX = -12f;
    private const float SettingsOffsetX = 10f;
    private const float MainMenuOffsetX = -8f;

    private const int OverlayButtonFontSize = 19;
    private const int MainMenuButtonFontSize = 18;

    public static void BuildCenterReticle(Transform parent, ProceduralUiFactory ui, CombatHudBarRefs refs)
    {
        refs.ReticleRootObject = new GameObject("RangedReticleRoot");
        refs.ReticleRootObject.transform.SetParent(parent, false);

        RectTransform rootRect = refs.ReticleRootObject.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(96f, 76f);

        refs.ReticleTickImages = new UnityEngine.UI.Image[5];
        float gap = CombatHudTheme.ReticleCenterGap;
        float len = CombatHudTheme.ReticleTickLength;
        float thick = CombatHudTheme.ReticleTickThickness;

        refs.ReticleTickImages[0] = CreateReticleTick("Dot", rootRect, ui, Vector2.zero, new Vector2(3f, 3f));
        refs.ReticleTickImages[1] = CreateReticleTick("TickTop", rootRect, ui, new Vector2(0f, gap + (len * 0.5f)), new Vector2(thick, len));
        refs.ReticleTickImages[2] = CreateReticleTick("TickBottom", rootRect, ui, new Vector2(0f, -(gap + (len * 0.5f))), new Vector2(thick, len));
        refs.ReticleTickImages[3] = CreateReticleTick("TickLeft", rootRect, ui, new Vector2(-(gap + (len * 0.5f)), 0f), new Vector2(len, thick));
        refs.ReticleTickImages[4] = CreateReticleTick("TickRight", rootRect, ui, new Vector2(gap + (len * 0.5f), 0f), new Vector2(len, thick));

        RectTransform chargeFrame = ui.CreatePanel("ChargeBarFrame", rootRect, CombatHudTheme.FrameOuter, false);
        chargeFrame.anchorMin = new Vector2(0.5f, 0.5f);
        chargeFrame.anchorMax = new Vector2(0.5f, 0.5f);
        chargeFrame.pivot = new Vector2(0.5f, 0.5f);
        chargeFrame.anchoredPosition = new Vector2(0f, -26f);
        chargeFrame.sizeDelta = new Vector2(CombatHudTheme.ChargeBarWidth + 2f, CombatHudTheme.ChargeBarHeight + 2f);

        RectTransform chargeTrack = ui.CreatePanel("Track", chargeFrame, CombatHudTheme.BarTrack, false);
        chargeTrack.anchorMin = Vector2.zero;
        chargeTrack.anchorMax = Vector2.one;
        chargeTrack.offsetMin = new Vector2(1f, 1f);
        chargeTrack.offsetMax = new Vector2(-1f, -1f);

        refs.ChargeFillRect = ui.CreatePanel("Fill", chargeTrack, CombatHudTheme.ChargeStartColor, false);
        refs.ChargeFillRect.anchorMin = new Vector2(0f, 0f);
        refs.ChargeFillRect.anchorMax = new Vector2(0f, 1f);
        refs.ChargeFillRect.offsetMin = Vector2.zero;
        refs.ChargeFillRect.offsetMax = Vector2.zero;
        refs.ChargeFillImage = refs.ChargeFillRect.GetComponent<UnityEngine.UI.Image>();
    }

    public static void BuildCornerHint(Transform parent, ProceduralUiFactory ui)
    {
        GameObject hintObj = new GameObject("ControlsHintPill");
        hintObj.transform.SetParent(parent, false);
        RectTransform pillRect = hintObj.AddComponent<RectTransform>();
        pillRect.anchorMin = new Vector2(1f, 0f);
        pillRect.anchorMax = new Vector2(1f, 0f);
        pillRect.pivot = new Vector2(1f, 0f);
        pillRect.anchoredPosition = new Vector2(-26f, 12f);
        pillRect.sizeDelta = new Vector2(180f, 24f);

        UnityEngine.UI.Text hintText = CombatHudBarBuilder.CreateShadowedLabel(
            "ControlsHintText",
            pillRect,
            ui.UiFont,
            "[Escape] Pause",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.SubtleHintText,
            TextAnchor.MiddleRight
        );
        CombatHudBarBuilder.AddOutlineBorder(hintText.gameObject, CombatHudTheme.TextOutline, 1f);
        ProceduralUiFactory.StretchFull(hintText.rectTransform);
    }

    public static CombatHudOverlayRefs BuildOutcomeOverlay(Transform canvasTransform, ProceduralUiFactory ui)
    {
        CombatHudOverlayRefs refs = new CombatHudOverlayRefs();
        UiSkinBank skinBank = UiSkinService.GetBank();

        RectTransform backdrop = ui.CreatePanel("OutcomeOverlay", canvasTransform, CombatHudTheme.OverlayBackdrop, true);
        ProceduralUiFactory.StretchFull(backdrop);
        refs.OverlayRootObject = backdrop.gameObject;
        refs.OverlayCanvasGroup = refs.OverlayRootObject.AddComponent<CanvasGroup>();
        refs.OverlayCanvasGroup.alpha = 1f;

        GameObject cardObj = new GameObject("OutcomeCard");
        cardObj.transform.SetParent(backdrop, false);
        RectTransform cardRect = cardObj.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, 32f);
        cardRect.sizeDelta = new Vector2(OverlayCardWidth, 0f);
        refs.OverlayCardOutline = null;

        UnityEngine.UI.VerticalLayoutGroup verticalLayout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        verticalLayout.padding = new RectOffset(0, 0, 6, 6);
        verticalLayout.spacing = 6f;
        verticalLayout.childAlignment = TextAnchor.UpperCenter;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        refs.OverlayTitleText = ui.CreateHeightLabel(
            "OverlayTitle",
            "VICTORY",
            cardRect,
            CombatHudTheme.OutcomeTitleFontSize,
            FontStyle.Bold,
            CombatHudTheme.VictoryAccent,
            TitleHeight,
            TextAnchor.MiddleCenter
        );
        UiSkinService.ApplyTitleStyle(refs.OverlayTitleText, true);
        UiSkinService.EnsureTextOutline(refs.OverlayTitleText.gameObject, new Color(0.03f, 0.012f, 0.014f, 0.98f), 3.0f);
        UiSkinService.EnsureTextShadow(refs.OverlayTitleText.gameObject, new Color(0f, 0f, 0f, 0.96f), new Vector2(3.5f, -3.5f));

        refs.OverlayTopRule = BuildTitleSlash(cardRect, ui, skinBank, refs);
        refs.OverlayBottomRule = null;

        refs.OverlaySubtitleText = ui.CreateHeightLabel(
            "OverlaySubtitle",
            "Corrupted Tree Felled",
            cardRect,
            CombatHudTheme.OutcomeSubtitleFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            26f,
            TextAnchor.MiddleCenter
        );
        UiSkinService.EnsureTextOutline(refs.OverlaySubtitleText.gameObject, new Color(0.02f, 0.01f, 0.01f, 0.92f), 1.3f);
        CombatHudBarBuilder.AddTextShadow(refs.OverlaySubtitleText.gameObject);

        refs.OverlayStatsText = ui.CreateHeightLabel(
            "OverlayStats",
            "Time: 00:00   |   Flasks Used: 0 / 5",
            cardRect,
            CombatHudTheme.BodyFontSize,
            FontStyle.Normal,
            CombatHudTheme.SecondaryText,
            22f,
            TextAnchor.MiddleCenter
        );
        UiSkinService.EnsureTextOutline(refs.OverlayStatsText.gameObject, new Color(0.02f, 0.01f, 0.01f, 0.90f), 1.2f);
        CombatHudBarBuilder.AddTextShadow(refs.OverlayStatsText.gameObject);

        ui.CreateVerticalSpacer(cardRect, 6f);

        refs.ResumeButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "ResumeButton", "Resume Fight", cardRect,
            ResumeWidth, ResumeHeight, ResumeOffsetX, -2f, ResumeFontSize,
            GetOverlaySkin(skinBank, 0),
            CombatHudTheme.PrimaryButtonNormal, CombatHudTheme.PrimaryButtonHover, CombatHudTheme.PrimaryButtonNormal * 0.8f);
        refs.ResumeRowSlot = refs.ResumeButton.transform.parent.gameObject;

        refs.RetryButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "RetryButton", "Retry Fight", cardRect,
            RetryPauseWidth, RetryPauseHeight, RetryPauseOffsetX, 2f, OverlayButtonFontSize,
            GetOverlaySkin(skinBank, 1),
            CombatHudTheme.PrimaryButtonNormal, CombatHudTheme.PrimaryButtonHover, CombatHudTheme.PrimaryButtonNormal * 0.8f);

        refs.EditBossButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "EditBossButton", "Edit Boss in Builder", cardRect,
            EditBossWidth, EditBossHeight, EditBossOffsetX, 0f, OverlayButtonFontSize,
            GetOverlaySkin(skinBank, 2),
            CombatHudTheme.SecondaryButtonNormal, CombatHudTheme.SecondaryButtonHover, CombatHudTheme.SecondaryButtonNormal * 0.8f);
        refs.EditBossRowSlot = refs.EditBossButton.transform.parent.gameObject;

        refs.SettingsButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "SettingsButton", "Settings", cardRect,
            SettingsWidth, SettingsHeight, SettingsOffsetX, 2f, OverlayButtonFontSize,
            GetOverlaySkin(skinBank, 3),
            CombatHudTheme.SecondaryButtonNormal, CombatHudTheme.SecondaryButtonHover, CombatHudTheme.SecondaryButtonNormal * 0.8f);
        refs.SettingsRowSlot = refs.SettingsButton.transform.parent.gameObject;

        refs.MainMenuButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            ui, "MainMenuButton", "Main Menu", cardRect,
            MainMenuWidth, MainMenuHeight, MainMenuOffsetX, 0f, MainMenuButtonFontSize,
            GetOverlaySkin(skinBank, 4),
            CombatHudTheme.NeutralButtonNormal, CombatHudTheme.NeutralButtonHover, CombatHudTheme.NeutralButtonNormal * 0.8f);

        ui.CreateVerticalSpacer(cardRect, 4f);
        refs.ControlsPanelObject = CombatHudControlsPanelBuilder.BuildControlsReferenceSlot(cardRect, ui);
        return refs;
    }

    public static void ConfigureOverlay(
        CombatHudOverlayRefs refs,
        string title,
        string subtitle,
        string statsLine,
        Color accentColor,
        bool showResumeButton)
    {
        if (refs == null) { return; }

        if (refs.OverlayTitleText != null)
        {
            if (refs.OverlayTitleText.text != title) { refs.OverlayTitleText.text = title; }
            if (refs.OverlayTitleText.color != accentColor) { refs.OverlayTitleText.color = accentColor; }
        }

        if (refs.OverlaySubtitleText != null && refs.OverlaySubtitleText.text != subtitle) { refs.OverlaySubtitleText.text = subtitle; }
        if (refs.OverlayStatsText != null && refs.OverlayStatsText.text != statsLine) { refs.OverlayStatsText.text = statsLine; }

        if (refs.OverlayTopRule != null)
        {
            Color ruleColor = accentColor;
            if (refs.OverlayTopRuleUsesSlashSprite == true)
            {
                ruleColor = Color.white;
            }
            if (refs.OverlayTopRule.color != ruleColor) { refs.OverlayTopRule.color = ruleColor; }
        }

        if (refs.ResumeRowSlot != null && refs.ResumeRowSlot.activeSelf != showResumeButton)
        {
            refs.ResumeRowSlot.SetActive(showResumeButton);
        }

        if (refs.EditBossRowSlot != null && refs.EditBossButton != null)
        {
            bool editVisible = refs.EditBossButton.gameObject.activeSelf;
            if (refs.EditBossRowSlot.activeSelf != editVisible)
            {
                refs.EditBossRowSlot.SetActive(editVisible);
            }
        }

        if (refs.SettingsRowSlot != null && refs.SettingsRowSlot.activeSelf != showResumeButton)
        {
            refs.SettingsRowSlot.SetActive(showResumeButton);
        }

        if (refs.ControlsPanelObject != null && refs.ControlsPanelObject.activeSelf != showResumeButton)
        {
            refs.ControlsPanelObject.SetActive(showResumeButton);
        }

        UpdateRetryButtonProminence(refs.RetryButton, showResumeButton == false);
    }

    private static void UpdateRetryButtonProminence(UnityEngine.UI.Button retryButton, bool isPrimaryHero)
    {
        if (retryButton == null) { return; }

        UiSkinBank skinBank = UiSkinService.GetBank();
        if (isPrimaryHero == true)
        {
            MainMenuShardButtonBuilder.UpdateShardButtonStyle(
                retryButton, RetryOutcomeWidth, RetryOutcomeHeight, RetryOutcomeOffsetX,
                ResumeFontSize, GetOverlaySkin(skinBank, 0));
        }
        else
        {
            MainMenuShardButtonBuilder.UpdateShardButtonStyle(
                retryButton, RetryPauseWidth, RetryPauseHeight, RetryPauseOffsetX,
                OverlayButtonFontSize, GetOverlaySkin(skinBank, 1));
        }
    }

    private static UnityEngine.UI.Image BuildTitleSlash(
        Transform parent,
        ProceduralUiFactory ui,
        UiSkinBank skinBank,
        CombatHudOverlayRefs refs)
    {
        RectTransform slashSlot = MainMenuShardButtonBuilder.CreateRowSlot("OverlayTitleSlashSlot", parent, TitleSlashHeight);
        GameObject slashObj = new GameObject("OverlayTitleSlash");
        slashObj.transform.SetParent(slashSlot, false);
        RectTransform slashRect = slashObj.AddComponent<RectTransform>();
        MainMenuShardButtonBuilder.CenterRect(slashRect, TitleSlashWidth, TitleSlashHeight, 0f);

        UnityEngine.UI.Image slashImg = slashObj.AddComponent<UnityEngine.UI.Image>();
        slashImg.raycastTarget = false;
        if (skinBank != null && skinBank.MenuTitleSlashSprite != null)
        {
            slashImg.sprite = skinBank.MenuTitleSlashSprite;
            slashImg.type = UnityEngine.UI.Image.Type.Simple;
            slashImg.color = Color.white;
            refs.OverlayTopRuleUsesSlashSprite = true;
        }
        else
        {
            slashImg.sprite = ui.WhiteSprite;
            slashImg.color = CombatHudTheme.VictoryAccent;
            slashRect.sizeDelta = new Vector2(420f, 3f);
            refs.OverlayTopRuleUsesSlashSprite = false;
        }

        return slashImg;
    }

    private static MenuIrregularButtonSkin GetOverlaySkin(UiSkinBank bank, int slotIndex)
    {
        if (bank == null) { return null; }
        if (slotIndex == 0) { return bank.MenuPlayButtonSkin; }
        if (slotIndex == 1) { return bank.MenuCreateButtonSkin; }
        if (slotIndex == 2) { return bank.MenuFolderButtonSkin; }
        if (slotIndex == 3) { return bank.MenuTutorialButtonSkin; }
        if (slotIndex == 4) { return bank.MenuExitButtonSkin; }
        return null;
    }

    private static UnityEngine.UI.Image CreateReticleTick(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Vector2 anchoredPos,
        Vector2 size)
    {
        RectTransform tickRect = ui.CreatePanel(objectName, parent, CombatHudTheme.ReticleColor, false);
        tickRect.anchorMin = new Vector2(0.5f, 0.5f);
        tickRect.anchorMax = new Vector2(0.5f, 0.5f);
        tickRect.pivot = new Vector2(0.5f, 0.5f);
        tickRect.anchoredPosition = anchoredPos;
        tickRect.sizeDelta = size;
        CombatHudBarBuilder.AddTextShadow(tickRect.gameObject);
        return tickRect.GetComponent<UnityEngine.UI.Image>();
    }
}
