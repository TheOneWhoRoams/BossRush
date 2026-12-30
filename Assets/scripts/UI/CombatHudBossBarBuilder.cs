using UnityEngine;

public static class CombatHudBossBarBuilder
{
    private const float OrganicSideInsetX = 72f;

    public static void Build(Transform parent, ProceduralUiFactory ui, bool showBossPoise, CombatHudBarRefs refs)
    {
        BossHealthBarSkin bossSkin = UiSkinService.GetBossHealthBarSkin();
        bool useOrganicBar = bossSkin != null && bossSkin.IsValid == true;

        float barHeight = CombatHudTheme.BossHealthHeight;
        float nameInsetX = 2f;
        float badgeInsetX = 0f;
        float poiseWidth = CombatHudTheme.BossBarWidth;

        if (useOrganicBar == true)
        {
            barHeight = CombatHudTheme.BossOrganicBarHeight;
            nameInsetX = OrganicSideInsetX;
            badgeInsetX = OrganicSideInsetX;
            poiseWidth = CombatHudTheme.BossPoiseWidth;
        }

        float clusterHeight = 32f + CombatHudTheme.BossNameGap + barHeight + 4f + CombatHudTheme.BossPoiseHeight;

        GameObject clusterObj = new GameObject("BossHudCluster");
        clusterObj.transform.SetParent(parent, false);

        refs.BossClusterRect = clusterObj.AddComponent<RectTransform>();
        refs.BossClusterRect.anchorMin = new Vector2(0.5f, 0f);
        refs.BossClusterRect.anchorMax = new Vector2(0.5f, 0f);
        refs.BossClusterRect.pivot = new Vector2(0.5f, 0f);
        refs.BossClusterRect.anchoredPosition = new Vector2(0f, CombatHudTheme.BottomMarginY - 6f);
        refs.BossClusterRect.sizeDelta = new Vector2(CombatHudTheme.BossBarWidth, clusterHeight);

        refs.BossNameText = CombatHudBarBuilder.CreateShadowedLabel(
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
        nameRect.anchoredPosition = new Vector2(nameInsetX, 0f);
        nameRect.sizeDelta = new Vector2(-(nameInsetX + 180f), 32f);

        RectTransform badgeRect = ui.CreatePanel("EnragedBadge", refs.BossClusterRect, CombatHudTheme.EnragedBadgeBg, false);
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-badgeInsetX, -4f);
        badgeRect.sizeDelta = new Vector2(118f, 24f);
        CombatHudBarBuilder.AddOutlineBorder(badgeRect.gameObject, CombatHudTheme.BossHealthPhase2, 1f);

        UnityEngine.UI.Text badgeText = CombatHudBarBuilder.CreateShadowedLabel(
            "EnragedBadgeText",
            badgeRect,
            ui.UiFont,
            "ENRAGED",
            12,
            FontStyle.Bold,
            CombatHudTheme.EnragedBadgeText,
            TextAnchor.MiddleCenter
        );
        UiSkinService.ApplyTitleStyle(badgeText, false);
        ProceduralUiFactory.StretchFull(badgeText.rectTransform);
        refs.EnragedBadgeObject = badgeRect.gameObject;
        refs.EnragedBadgeObject.SetActive(false);

        float barTopY = -(32f + CombatHudTheme.BossNameGap);
        if (useOrganicBar == true)
        {
            BuildOrganicRootHealthBar(refs.BossClusterRect, barTopY, bossSkin, refs);
        }
        else
        {
            refs.BossUsesFilledOrganicBar = false;
            CombatHudBarBuilder.BuildResourceBar(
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
        }

        float poiseTopY = barTopY - barHeight + 6f;
        if (useOrganicBar == false)
        {
            poiseTopY = barTopY - barHeight - 3f;
        }
        float poiseOffsetX = (CombatHudTheme.BossBarWidth - poiseWidth) * 0.5f;
        UnityEngine.UI.Image unusedPoiseImage;
        RectTransform unusedPoiseTrail;
        RectTransform poiseFrameRect = CombatHudBarBuilder.BuildResourceBar(
            "BossPoiseBar",
            refs.BossClusterRect,
            ui,
            new Vector2(poiseOffsetX, poiseTopY),
            poiseWidth,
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

    private static void BuildOrganicRootHealthBar(
        Transform parent,
        float topOffsetY,
        BossHealthBarSkin skin,
        CombatHudBarRefs refs)
    {
        GameObject barRoot = new GameObject("BossHealthBar");
        barRoot.transform.SetParent(parent, false);
        RectTransform rootRect = barRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = new Vector2(0f, topOffsetY);
        rootRect.sizeDelta = new Vector2(CombatHudTheme.BossBarWidth, CombatHudTheme.BossOrganicBarHeight);

        CreateSimpleLayer("CavityLayer", rootRect, skin.CavitySprite, Color.white);

        UnityEngine.UI.Image trailImage = CreateFilledLayer("DamageTrail", rootRect, skin.FillSprite, CombatHudTheme.DamageTrailFill);
        refs.BossHealthTrailRect = trailImage.rectTransform;
        refs.BossHealthTrailImage = trailImage;

        UnityEngine.UI.Image fillImage = CreateFilledLayer("Fill", rootRect, skin.FillSprite, skin.Phase1FillColor);
        refs.BossHealthFillRect = fillImage.rectTransform;
        refs.BossHealthFillImage = fillImage;

        UnityEngine.UI.Image overlayImage = CreateSimpleLayer("RootOverlay", rootRect, skin.OverlayPhase1Sprite, Color.white);
        refs.BossHealthOverlayImage = overlayImage;

        refs.BossUsesFilledOrganicBar = true;
        refs.BossFillMinNormalized = skin.FillMinNormalized;
        refs.BossFillMaxNormalized = skin.FillMaxNormalized;
    }

    private static UnityEngine.UI.Image CreateSimpleLayer(string objectName, Transform parent, Sprite sprite, Color tint)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(rect);

        UnityEngine.UI.Image img = obj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Simple;
        img.color = tint;
        img.raycastTarget = false;
        return img;
    }

    private static UnityEngine.UI.Image CreateFilledLayer(string objectName, Transform parent, Sprite sprite, Color tint)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(rect);

        UnityEngine.UI.Image img = obj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Filled;
        img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        img.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        img.fillAmount = 1f;
        img.color = tint;
        img.raycastTarget = false;
        return img;
    }

    public static void ApplyPhase2Visuals(CombatHudBarRefs bars, bool isPhase2)
    {
        if (bars == null) { return; }

        if (bars.EnragedBadgeObject != null && bars.EnragedBadgeObject.activeSelf != isPhase2)
        {
            bars.EnragedBadgeObject.SetActive(isPhase2);
        }

        BossHealthBarSkin bossSkin = UiSkinService.GetBossHealthBarSkin();
        if (bars.BossHealthFillImage != null)
        {
            Color p1Color = CombatHudTheme.BossHealthPhase1;
            Color p2Color = CombatHudTheme.BossHealthPhase2;
            if (bossSkin != null && bossSkin.IsValid == true)
            {
                p1Color = bossSkin.Phase1FillColor;
                p2Color = bossSkin.Phase2FillColor;
            }

            if (isPhase2 == true) { bars.BossHealthFillImage.color = p2Color; }
            else { bars.BossHealthFillImage.color = p1Color; }
        }

        if (bars.BossHealthOverlayImage != null && bossSkin != null)
        {
            if (isPhase2 == true && bossSkin.OverlayPhase2Sprite != null)
            {
                bars.BossHealthOverlayImage.sprite = bossSkin.OverlayPhase2Sprite;
            }
            else if (bossSkin.OverlayPhase1Sprite != null)
            {
                bars.BossHealthOverlayImage.sprite = bossSkin.OverlayPhase1Sprite;
            }
        }
    }

    public static void SetFilledRatio(
        UnityEngine.UI.Image image,
        float ratio,
        float minNormalized,
        float maxNormalized,
        float epsilon,
        ref float cachedRatio)
    {
        if (image == null) { return; }

        float clamped = Mathf.Clamp01(ratio);
        if (Mathf.Abs(clamped - cachedRatio) <= epsilon)
        {
            return;
        }

        cachedRatio = clamped;
        if (clamped <= epsilon)
        {
            image.fillAmount = 0f;
            return;
        }

        image.fillAmount = Mathf.Lerp(minNormalized, maxNormalized, clamped);
    }
}
