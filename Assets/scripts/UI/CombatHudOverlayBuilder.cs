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
    public GameObject ControlsPanelObject;
}

public static class CombatHudOverlayBuilder
{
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
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(584f, 0f);
        refs.OverlayCardOutline = null;

        UnityEngine.UI.VerticalLayoutGroup verticalLayout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        verticalLayout.padding = new RectOffset(36, 36, 28, 30);
        verticalLayout.spacing = 12f;
        verticalLayout.childAlignment = TextAnchor.UpperCenter;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        refs.OverlayTopRule = CreateDividerLine("TopRule", cardRect, ui, CombatHudTheme.VictoryAccent, 3f);

        refs.OverlayTitleText = ui.CreateHeightLabel(
            "OverlayTitle",
            "VICTORY",
            cardRect,
            CombatHudTheme.OutcomeTitleFontSize,
            FontStyle.Bold,
            CombatHudTheme.VictoryAccent,
            64f,
            TextAnchor.MiddleCenter
        );
        UiSkinService.ApplyTitleStyle(refs.OverlayTitleText, true);

        refs.OverlaySubtitleText = ui.CreateHeightLabel(
            "OverlaySubtitle",
            "Corrupted Tree Felled",
            cardRect,
            CombatHudTheme.OutcomeSubtitleFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            28f,
            TextAnchor.MiddleCenter
        );
        CombatHudBarBuilder.AddTextShadow(refs.OverlaySubtitleText.gameObject);

        refs.OverlayStatsText = ui.CreateHeightLabel(
            "OverlayStats",
            "Time: 00:00   |   Flasks Used: 0 / 5",
            cardRect,
            CombatHudTheme.BodyFontSize,
            FontStyle.Normal,
            CombatHudTheme.SecondaryText,
            24f,
            TextAnchor.MiddleCenter
        );
        CombatHudBarBuilder.AddTextShadow(refs.OverlayStatsText.gameObject);

        ui.CreateVerticalSpacer(cardRect, 8f);

        refs.ResumeButton = CreateOverlayButton(ui, "ResumeButton", "Resume Fight", cardRect, 48f, CombatHudTheme.SecondaryButtonNormal, CombatHudTheme.SecondaryButtonHover);
        refs.RetryButton = CreateOverlayButton(ui, "RetryButton", "Retry Fight", cardRect, 48f, CombatHudTheme.PrimaryButtonNormal, CombatHudTheme.PrimaryButtonHover);
        refs.EditBossButton = CreateOverlayButton(ui, "EditBossButton", "Edit Boss in Builder", cardRect, 46f, CombatHudTheme.SecondaryButtonNormal, CombatHudTheme.SecondaryButtonHover);
        refs.SettingsButton = CreateOverlayButton(ui, "SettingsButton", "Settings", cardRect, 46f, CombatHudTheme.SecondaryButtonNormal, CombatHudTheme.SecondaryButtonHover);
        refs.MainMenuButton = CreateOverlayButton(ui, "MainMenuButton", "Main Menu", cardRect, 44f, CombatHudTheme.NeutralButtonNormal, CombatHudTheme.NeutralButtonHover);

        refs.ControlsPanelObject = BuildControlsReferencePanel(cardRect, ui);

        ui.CreateVerticalSpacer(cardRect, 4f);
        refs.OverlayBottomRule = CreateDividerLine("BottomRule", cardRect, ui, CombatHudTheme.VictoryAccent, 2f);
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
        if (refs.OverlayTopRule != null && refs.OverlayTopRule.color != accentColor) { refs.OverlayTopRule.color = accentColor; }
        if (refs.OverlayBottomRule != null && refs.OverlayBottomRule.color != accentColor) { refs.OverlayBottomRule.color = accentColor; }

        if (refs.OverlayCardOutline != null)
        {
            Color outlineColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.55f);
            if (refs.OverlayCardOutline.effectColor != outlineColor) { refs.OverlayCardOutline.effectColor = outlineColor; }
        }

        if (refs.ResumeButton != null && refs.ResumeButton.gameObject.activeSelf != showResumeButton)
        {
            refs.ResumeButton.gameObject.SetActive(showResumeButton);
        }

        if (refs.SettingsButton != null && refs.SettingsButton.gameObject.activeSelf != showResumeButton)
        {
            refs.SettingsButton.gameObject.SetActive(showResumeButton);
        }

        if (refs.ControlsPanelObject != null && refs.ControlsPanelObject.activeSelf != showResumeButton)
        {
            refs.ControlsPanelObject.SetActive(showResumeButton);
        }
    }

    private static GameObject BuildControlsReferencePanel(Transform parent, ProceduralUiFactory ui)
    {
        RectTransform boxRect = ui.CreatePanel("ControlsReferencePanel", parent, new Color(0.05f, 0.035f, 0.035f, 0.56f), false);
        bool appliedControlsFrame = UiSkinService.ApplySmokedBarkPanel(boxRect.GetComponent<UnityEngine.UI.Image>(), 0.72f);
        if (appliedControlsFrame == false)
        {
            CombatHudBarBuilder.AddOutlineBorder(boxRect.gameObject, new Color(0.36f, 0.25f, 0.20f, 0.48f), 1f);
        }

        UnityEngine.UI.VerticalLayoutGroup layout = boxRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 10, 10);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ui.CreateHeightLabel(
            "ControlsHeader",
            "CONTROLS",
            boxRect,
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PauseAccent,
            18f,
            TextAnchor.MiddleLeft
        );

        GameObject columnsObj = new GameObject("ControlsColumns");
        columnsObj.transform.SetParent(boxRect, false);
        columnsObj.AddComponent<RectTransform>();

        UnityEngine.UI.HorizontalLayoutGroup colsLayout = columnsObj.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        colsLayout.spacing = 14f;
        colsLayout.childAlignment = TextAnchor.UpperLeft;
        colsLayout.childControlWidth = true;
        colsLayout.childControlHeight = true;
        colsLayout.childForceExpandWidth = true;
        colsLayout.childForceExpandHeight = false;

        Transform leftColumn = CreateControlsColumn("LeftColumn", columnsObj.transform);
        Transform rightColumn = CreateControlsColumn("RightColumn", columnsObj.transform);

        BuildControlPair(leftColumn, ui, "WASD", "Move");
        BuildControlPair(leftColumn, ui, "LMB", "Light Attack");
        BuildControlPair(leftColumn, ui, "Hold R", "Ranged Shot");
        BuildControlPair(leftColumn, ui, "Shift", "Roll / Sprint");
        BuildControlPair(leftColumn, ui, "Q / MMB", "Lock On");

        BuildControlPair(rightColumn, ui, "Mouse", "Camera");
        BuildControlPair(rightColumn, ui, "Hold RMB", "Charged Heavy");
        BuildControlPair(rightColumn, ui, "Tab", "Heal Flask");
        BuildControlPair(rightColumn, ui, "Space", "Jump");
        BuildControlPair(rightColumn, ui, "Esc", "Pause");

        return boxRect.gameObject;
    }

    private static Transform CreateControlsColumn(string columnName, Transform parent)
    {
        GameObject colObj = new GameObject(columnName);
        colObj.transform.SetParent(parent, false);
        colObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement colElement = colObj.AddComponent<UnityEngine.UI.LayoutElement>();
        colElement.preferredWidth = 0f;
        colElement.flexibleWidth = 1f;

        UnityEngine.UI.VerticalLayoutGroup colLayout = colObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        colLayout.spacing = 6f;
        colLayout.childAlignment = TextAnchor.UpperLeft;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = true;
        colLayout.childForceExpandHeight = false;

        return colObj.transform;
    }

    private static void BuildControlPair(Transform parent, ProceduralUiFactory ui, string keyLabel, string actionLabel)
    {
        GameObject pair = ui.CreateHorizontalRow("Pair_" + keyLabel, parent, 22f, 8f, Color.clear);

        RectTransform keyBadge = ui.CreatePanel("KeyBadge", pair.transform, new Color(0.16f, 0.11f, 0.10f, 0.92f), false);
        CombatHudBarBuilder.AddOutlineBorder(keyBadge.gameObject, new Color(0.38f, 0.25f, 0.20f, 0.65f), 1f);
        UnityEngine.UI.LayoutElement badgeElement = keyBadge.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        badgeElement.preferredWidth = 92f;
        badgeElement.minWidth = 92f;
        badgeElement.preferredHeight = 22f;

        UnityEngine.UI.Text badgeText = CombatHudBarBuilder.CreateShadowedLabel(
            "KeyText",
            keyBadge,
            ui.UiFont,
            keyLabel,
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleCenter
        );
        ProceduralUiFactory.StretchFull(badgeText.rectTransform);

        ui.CreateFlexibleLabel(
            "ActionLabel",
            actionLabel,
            pair.transform,
            14,
            FontStyle.Normal,
            CombatHudTheme.SecondaryText,
            TextAnchor.MiddleLeft
        );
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

    private static UnityEngine.UI.Button CreateOverlayButton(
        ProceduralUiFactory ui,
        string objectName,
        string label,
        Transform parent,
        float height,
        Color normalColor,
        Color hoverColor)
    {
        return ui.CreateButton(
            objectName,
            label,
            parent,
            0f,
            height,
            CombatHudTheme.ButtonFontSize,
            CombatHudTheme.PrimaryText,
            normalColor,
            hoverColor,
            normalColor * 0.8f,
            true
        );
    }

    private static UnityEngine.UI.Image CreateDividerLine(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Color color,
        float height)
    {
        RectTransform lineRect = ui.CreatePanel(objectName, parent, color, false);
        UnityEngine.UI.LayoutElement element = lineRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
        return lineRect.GetComponent<UnityEngine.UI.Image>();
    }
}
