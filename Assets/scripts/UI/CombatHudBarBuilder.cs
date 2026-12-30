using UnityEngine;

public class CombatHudBarRefs
{
    public RectTransform PlayerClusterRect;
    public RectTransform PlayerHealthFillRect;
    public RectTransform PlayerHealthTrailRect;
    public UnityEngine.UI.Text PlayerHealthText;
    public RectTransform PlayerStaminaFillRect;
    public UnityEngine.UI.Image PlayerStaminaFillImage;

    public RectTransform FlaskContainerRect;
    public UnityEngine.UI.Image[] FlaskBodyImages;
    public UnityEngine.UI.Image[] FlaskCorkImages;
    public GameObject[] FlaskPipObjects;
    public UnityEngine.UI.Text FlaskCountText;

    public RectTransform BossClusterRect;
    public UnityEngine.UI.Text BossNameText;
    public GameObject EnragedBadgeObject;
    public RectTransform BossHealthFillRect;
    public UnityEngine.UI.Image BossHealthFillImage;
    public RectTransform BossHealthTrailRect;
    public GameObject BossPoiseFrameObject;
    public RectTransform BossPoiseFillRect;

    public GameObject ReticleRootObject;
    public RectTransform ChargeFillRect;
    public UnityEngine.UI.Image ChargeFillImage;
    public UnityEngine.UI.Image[] ReticleTickImages;
}

public static class CombatHudBarBuilder
{
    public const int MaxFlaskPips = 8;

    public static CombatHudBarRefs BuildAll(Transform hudRoot, ProceduralUiFactory ui, int maxFlaskCount, bool showBossPoise)
    {
        CombatHudBarRefs refs = new CombatHudBarRefs();
        BuildPlayerTopLeftCluster(hudRoot, ui, maxFlaskCount, refs);
        BuildBossBottomCluster(hudRoot, ui, showBossPoise, refs);
        CombatHudOverlayBuilder.BuildCenterReticle(hudRoot, ui, refs);
        CombatHudOverlayBuilder.BuildCornerHint(hudRoot, ui);
        return refs;
    }

    public static UnityEngine.UI.Text CreateShadowedLabel(
        string objectName,
        Transform parent,
        Font font,
        string content,
        int fontSize,
        FontStyle style,
        Color color,
        TextAnchor alignment)
    {
        GameObject textObj = new GameObject(objectName);
        textObj.transform.SetParent(parent, false);
        textObj.AddComponent<RectTransform>();

        UnityEngine.UI.Text text = textObj.AddComponent<UnityEngine.UI.Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        UiSkinService.ApplyBodyFontForStyle(text, style);
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;

        AddTextShadow(textObj);
        return text;
    }

    public static void AddTextShadow(GameObject target)
    {
        UnityEngine.UI.Shadow shadow = target.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor = CombatHudTheme.TextShadow;
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
    }

    public static void AddOutlineBorder(GameObject target, Color color, float distance)
    {
        UnityEngine.UI.Outline outline = target.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
    }

    private static void BuildPlayerTopLeftCluster(Transform parent, ProceduralUiFactory ui, int maxFlaskCount, CombatHudBarRefs refs)
    {
        GameObject clusterObj = new GameObject("PlayerHudCluster");
        clusterObj.transform.SetParent(parent, false);

        refs.PlayerClusterRect = clusterObj.AddComponent<RectTransform>();
        refs.PlayerClusterRect.anchorMin = new Vector2(0f, 1f);
        refs.PlayerClusterRect.anchorMax = new Vector2(0f, 1f);
        refs.PlayerClusterRect.pivot = new Vector2(0f, 1f);
        refs.PlayerClusterRect.anchoredPosition = new Vector2(CombatHudTheme.EdgeMarginX, -CombatHudTheme.TopMarginY);
        refs.PlayerClusterRect.sizeDelta = new Vector2(CombatHudTheme.PlayerHealthWidth + 16f, 120f);

        UnityEngine.UI.Image unusedHealthImage;
        BuildResourceBar(
            "PlayerHealthBar",
            refs.PlayerClusterRect,
            ui,
            Vector2.zero,
            CombatHudTheme.PlayerHealthWidth,
            CombatHudTheme.PlayerHealthHeight,
            CombatHudTheme.PlayerHealthFill,
            true,
            out refs.PlayerHealthFillRect,
            out unusedHealthImage,
            out refs.PlayerHealthTrailRect
        );

        refs.PlayerHealthText = CreateShadowedLabel(
            "PlayerHealthText",
            refs.PlayerHealthFillRect.parent,
            ui.UiFont,
            "100 / 100",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleRight
        );
        RectTransform healthTextRect = refs.PlayerHealthText.rectTransform;
        ProceduralUiFactory.StretchFull(healthTextRect);
        healthTextRect.offsetMin = new Vector2(8f, 0f);
        healthTextRect.offsetMax = new Vector2(-8f, 0f);

        float staminaY = -(CombatHudTheme.PlayerHealthHeight + CombatHudTheme.PlayerBarGap);
        RectTransform unusedStaminaTrail;
        BuildResourceBar(
            "PlayerStaminaBar",
            refs.PlayerClusterRect,
            ui,
            new Vector2(0f, staminaY),
            CombatHudTheme.PlayerStaminaWidth,
            CombatHudTheme.PlayerStaminaHeight,
            CombatHudTheme.StaminaFill,
            false,
            out refs.PlayerStaminaFillRect,
            out refs.PlayerStaminaFillImage,
            out unusedStaminaTrail
        );

        float flaskY = staminaY - CombatHudTheme.PlayerStaminaHeight - CombatHudTheme.FlaskTopGap;
        BuildFlaskCluster(refs.PlayerClusterRect, ui, flaskY, maxFlaskCount, refs);
    }

    private static void BuildFlaskCluster(Transform parent, ProceduralUiFactory ui, float topOffsetY, int maxFlaskCount, CombatHudBarRefs refs)
    {
        int clampedMax = Mathf.Clamp(maxFlaskCount, 1, MaxFlaskPips);
        float pipsTotalWidth = (clampedMax * CombatHudTheme.FlaskPipWidth) + ((clampedMax - 1) * CombatHudTheme.FlaskPipSpacing);
        float panelWidth = 12f + pipsTotalWidth + 14f + 58f + 46f + 10f;

        GameObject flaskClusterObj = new GameObject("FlaskCluster");
        flaskClusterObj.transform.SetParent(parent, false);
        refs.FlaskContainerRect = flaskClusterObj.AddComponent<RectTransform>();
        refs.FlaskContainerRect.anchorMin = new Vector2(0f, 1f);
        refs.FlaskContainerRect.anchorMax = new Vector2(0f, 1f);
        refs.FlaskContainerRect.pivot = new Vector2(0f, 1f);
        refs.FlaskContainerRect.anchoredPosition = new Vector2(0f, topOffsetY);
        refs.FlaskContainerRect.sizeDelta = new Vector2(panelWidth, CombatHudTheme.FlaskPanelHeight);

        refs.FlaskPipObjects = new GameObject[MaxFlaskPips];
        refs.FlaskBodyImages = new UnityEngine.UI.Image[MaxFlaskPips];
        refs.FlaskCorkImages = new UnityEngine.UI.Image[MaxFlaskPips];

        float cursorX = 2f;
        for (int i = 0; i < MaxFlaskPips; i++)
        {
            RectTransform pipRoot = ui.CreatePanel("FlaskPip_" + i.ToString(), refs.FlaskContainerRect, CombatHudTheme.FrameOuter, false);
            pipRoot.anchorMin = new Vector2(0f, 0.5f);
            pipRoot.anchorMax = new Vector2(0f, 0.5f);
            pipRoot.pivot = new Vector2(0f, 0.5f);
            pipRoot.anchoredPosition = new Vector2(cursorX, -1f);
            pipRoot.sizeDelta = new Vector2(CombatHudTheme.FlaskPipWidth, CombatHudTheme.FlaskPipHeight);
            AddOutlineBorder(pipRoot.gameObject, CombatHudTheme.FrameBorder, 1f);

            RectTransform corkRect = ui.CreatePanel("Cork", pipRoot, CombatHudTheme.FlaskCorkFull, false);
            corkRect.anchorMin = new Vector2(0.5f, 1f);
            corkRect.anchorMax = new Vector2(0.5f, 1f);
            corkRect.pivot = new Vector2(0.5f, 1f);
            corkRect.anchoredPosition = new Vector2(0f, 2f);
            corkRect.sizeDelta = new Vector2(8f, 5f);

            RectTransform bodyRect = ui.CreatePanel("Liquid", pipRoot, CombatHudTheme.FlaskFullFill, false);
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(2f, 2f);
            bodyRect.offsetMax = new Vector2(-2f, -4f);

            refs.FlaskPipObjects[i] = pipRoot.gameObject;
            refs.FlaskBodyImages[i] = bodyRect.GetComponent<UnityEngine.UI.Image>();
            refs.FlaskCorkImages[i] = corkRect.GetComponent<UnityEngine.UI.Image>();

            pipRoot.gameObject.SetActive(i < clampedMax);
            cursorX = cursorX + CombatHudTheme.FlaskPipWidth + CombatHudTheme.FlaskPipSpacing;
        }

        float countX = 2f + pipsTotalWidth + 12f;
        refs.FlaskCountText = CreateShadowedLabel(
            "FlaskCountText",
            refs.FlaskContainerRect,
            ui.UiFont,
            clampedMax.ToString() + " / " + clampedMax.ToString(),
            CombatHudTheme.FlaskCountFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleLeft
        );
        AddOutlineBorder(refs.FlaskCountText.gameObject, CombatHudTheme.TextOutline, 1f);
        RectTransform countRect = refs.FlaskCountText.rectTransform;
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(0f, 1f);
        countRect.pivot = new Vector2(0f, 0.5f);
        countRect.anchoredPosition = new Vector2(countX, 0f);
        countRect.sizeDelta = new Vector2(62f, 0f);

        UnityEngine.UI.Text tabHint = CreateShadowedLabel(
            "FlaskKeyHint",
            refs.FlaskContainerRect,
            ui.UiFont,
            "[Tab]",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.SecondaryText,
            TextAnchor.MiddleLeft
        );
        AddOutlineBorder(tabHint.gameObject, CombatHudTheme.TextOutline, 1f);
        RectTransform tabRect = tabHint.rectTransform;
        tabRect.anchorMin = new Vector2(0f, 0f);
        tabRect.anchorMax = new Vector2(0f, 1f);
        tabRect.pivot = new Vector2(0f, 0.5f);
        tabRect.anchoredPosition = new Vector2(countX + 58f, 0f);
        tabRect.sizeDelta = new Vector2(56f, 0f);
    }

    private static void BuildBossBottomCluster(Transform parent, ProceduralUiFactory ui, bool showBossPoise, CombatHudBarRefs refs)
    {
        float clusterHeight = 32f + CombatHudTheme.BossNameGap + CombatHudTheme.BossHealthHeight + 4f + CombatHudTheme.BossPoiseHeight;

        GameObject clusterObj = new GameObject("BossHudCluster");
        clusterObj.transform.SetParent(parent, false);

        refs.BossClusterRect = clusterObj.AddComponent<RectTransform>();
        refs.BossClusterRect.anchorMin = new Vector2(0.5f, 0f);
        refs.BossClusterRect.anchorMax = new Vector2(0.5f, 0f);
        refs.BossClusterRect.pivot = new Vector2(0.5f, 0f);
        refs.BossClusterRect.anchoredPosition = new Vector2(0f, CombatHudTheme.BottomMarginY);
        refs.BossClusterRect.sizeDelta = new Vector2(CombatHudTheme.BossBarWidth, clusterHeight);

        refs.BossNameText = CreateShadowedLabel(
            "BossNameText",
            refs.BossClusterRect,
            ui.UiFont,
            "Corrupted Tree",
            CombatHudTheme.BossNameFontSize,
            FontStyle.Bold,
            CombatHudTheme.BossNameText,
            TextAnchor.LowerLeft
        );
        UiSkinService.ApplyTitleStyle(refs.BossNameText, true);
        RectTransform nameRect = refs.BossNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0f, 1f);
        nameRect.anchoredPosition = new Vector2(2f, 0f);
        nameRect.sizeDelta = new Vector2(-150f, 32f);

        RectTransform badgeRect = ui.CreatePanel("EnragedBadge", refs.BossClusterRect, CombatHudTheme.EnragedBadgeBg, false);
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(0f, -4f);
        badgeRect.sizeDelta = new Vector2(118f, 24f);
        AddOutlineBorder(badgeRect.gameObject, CombatHudTheme.BossHealthPhase2, 1f);

        UnityEngine.UI.Text badgeText = CreateShadowedLabel(
            "EnragedBadgeText",
            badgeRect,
            ui.UiFont,
            "ENRAGED",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.EnragedBadgeText,
            TextAnchor.MiddleCenter
        );
        ProceduralUiFactory.StretchFull(badgeText.rectTransform);
        refs.EnragedBadgeObject = badgeRect.gameObject;
        refs.EnragedBadgeObject.SetActive(false);

        float barTopY = -(32f + CombatHudTheme.BossNameGap);
        BuildResourceBar(
            "BossHealthBar",
            refs.BossClusterRect,
            ui,
            new Vector2(0f, barTopY),
            CombatHudTheme.BossBarWidth,
            CombatHudTheme.BossHealthHeight,
            CombatHudTheme.BossHealthPhase1,
            true,
            out refs.BossHealthFillRect,
            out refs.BossHealthFillImage,
            out refs.BossHealthTrailRect
        );

        float poiseTopY = barTopY - CombatHudTheme.BossHealthHeight - 3f;
        UnityEngine.UI.Image unusedPoiseImage;
        RectTransform unusedPoiseTrail;
        RectTransform poiseFrameRect = BuildResourceBar(
            "BossPoiseBar",
            refs.BossClusterRect,
            ui,
            new Vector2(0f, poiseTopY),
            CombatHudTheme.BossBarWidth,
            CombatHudTheme.BossPoiseHeight + 2f,
            CombatHudTheme.BossPoiseFill,
            false,
            out refs.BossPoiseFillRect,
            out unusedPoiseImage,
            out unusedPoiseTrail
        );
        refs.BossPoiseFrameObject = poiseFrameRect.gameObject;
        refs.BossPoiseFrameObject.SetActive(showBossPoise);
    }

    private static RectTransform BuildResourceBar(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Vector2 anchoredPos,
        float width,
        float height,
        Color fillColor,
        bool includeDamageTrail,
        out RectTransform fillRect,
        out UnityEngine.UI.Image fillImage,
        out RectTransform trailRect)
    {
        RectTransform frameRect = ui.CreatePanel(objectName, parent, CombatHudTheme.FrameOuter, false);
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = anchoredPos;
        frameRect.sizeDelta = new Vector2(width, height);
        bool appliedBarkFrame = UiSkinService.ApplyBarkBarFrame(frameRect.GetComponent<UnityEngine.UI.Image>());
        if (appliedBarkFrame == false)
        {
            AddOutlineBorder(frameRect.gameObject, CombatHudTheme.FrameBorder, 1f);
        }

        float pad = CombatHudTheme.BarBorderThickness;
        RectTransform trackRect = ui.CreatePanel("Track", frameRect, CombatHudTheme.BarTrack, false);
        trackRect.anchorMin = Vector2.zero;
        trackRect.anchorMax = Vector2.one;
        trackRect.offsetMin = new Vector2(pad, pad);
        trackRect.offsetMax = new Vector2(-pad, -pad);

        trailRect = null;
        if (includeDamageTrail == true)
        {
            trailRect = ui.CreatePanel("DamageTrail", trackRect, CombatHudTheme.DamageTrailFill, false);
            ProceduralUiFactory.StretchFull(trailRect);
        }

        fillRect = ui.CreatePanel("Fill", trackRect, fillColor, false);
        ProceduralUiFactory.StretchFull(fillRect);
        fillImage = fillRect.GetComponent<UnityEngine.UI.Image>();

        if (height >= 12f)
        {
            RectTransform sheenRect = ui.CreatePanel("TopHighlight", fillRect, CombatHudTheme.BarTopHighlight, false);
            sheenRect.anchorMin = new Vector2(0f, 1f);
            sheenRect.anchorMax = new Vector2(1f, 1f);
            sheenRect.pivot = new Vector2(0.5f, 1f);
            sheenRect.anchoredPosition = Vector2.zero;
            sheenRect.sizeDelta = new Vector2(0f, 3f);
        }

        return frameRect;
    }
}
