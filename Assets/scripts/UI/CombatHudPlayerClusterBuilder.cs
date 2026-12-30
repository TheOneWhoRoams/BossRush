using UnityEngine;

public static class CombatHudPlayerClusterBuilder
{
    public static void Build(Transform parent, ProceduralUiFactory ui, int maxFlaskCount, CombatHudBarRefs refs)
    {
        GameObject clusterObj = new GameObject("PlayerHudCluster");
        clusterObj.transform.SetParent(parent, false);

        refs.PlayerClusterRect = clusterObj.AddComponent<RectTransform>();
        refs.PlayerClusterRect.anchorMin = new Vector2(0f, 1f);
        refs.PlayerClusterRect.anchorMax = new Vector2(0f, 1f);
        refs.PlayerClusterRect.pivot = new Vector2(0f, 1f);
        refs.PlayerClusterRect.anchoredPosition = new Vector2(CombatHudTheme.EdgeMarginX, -CombatHudTheme.TopMarginY);
        refs.PlayerClusterRect.sizeDelta = new Vector2(CombatHudTheme.AxeDividerWidth + 16f, 160f);

        Sprite lifeCavity = UiSkinService.GetLifeFlaskCavitySprite();
        Sprite lifeFill = UiSkinService.GetLifeFlaskFillSprite();
        Sprite lifeGlass = UiSkinService.GetLifeFlaskGlassSprite();
        bool useLifeFlask = lifeCavity != null && lifeFill != null && lifeGlass != null;

        float staminaX = 0f;
        float staminaY = -(CombatHudTheme.PlayerHealthHeight + CombatHudTheme.PlayerBarGap);
        float staminaWidth = 312f;

        if (useLifeFlask == true)
        {
            BuildLifeFlaskHealthBar(refs.PlayerClusterRect, ui, lifeCavity, lifeFill, lifeGlass, refs);
            staminaX = CombatHudTheme.PlayerStaminaOffsetX;
            staminaY = -CombatHudTheme.PlayerStaminaOffsetY;
            staminaWidth = CombatHudTheme.PlayerStaminaWidth;
        }
        else
        {
            refs.PlayerUsesLifeFlask = false;
            UnityEngine.UI.Image unusedHealthImage;
            CombatHudBarBuilder.BuildResourceBar(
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

            refs.PlayerHealthText = CombatHudBarBuilder.CreateShadowedLabel(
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
        }

        HudGlassTubeSkin staminaSkin = UiSkinService.GetStaminaTubeSkin();
        float actualStaminaHeight = CombatHudTheme.PlayerStaminaHeight;
        if (staminaSkin != null && staminaSkin.IsValid == true)
        {
            BuildStaminaTubeBar(refs.PlayerClusterRect, new Vector2(staminaX, staminaY), staminaWidth, staminaSkin, refs);
            actualStaminaHeight = CombatHudTheme.PlayerStaminaTubeHeight;
        }
        else
        {
            refs.PlayerUsesStaminaTube = false;
            RectTransform unusedStaminaTrail;
            CombatHudBarBuilder.BuildResourceBar(
                "PlayerStaminaBar",
                refs.PlayerClusterRect,
                ui,
                new Vector2(staminaX, staminaY),
                staminaWidth,
                CombatHudTheme.PlayerStaminaHeight,
                CombatHudTheme.StaminaFill,
                false,
                out refs.PlayerStaminaFillRect,
                out refs.PlayerStaminaFillImage,
                out unusedStaminaTrail
            );
        }

        float staminaBottomY = staminaY - actualStaminaHeight;
        float flaskY = staminaBottomY - CombatHudTheme.FlaskTopGap;
        BuildFlaskCluster(refs.PlayerClusterRect, ui, flaskY, maxFlaskCount, refs);

        Sprite axeSprite = UiSkinService.GetPlayerAxeDividerSprite();
        if (axeSprite != null)
        {
            BuildAxeDivider(refs.PlayerClusterRect, axeSprite, refs);
        }
    }

    private static void BuildLifeFlaskHealthBar(
        Transform parent,
        ProceduralUiFactory ui,
        Sprite cavitySprite,
        Sprite fillSprite,
        Sprite glassSprite,
        CombatHudBarRefs refs)
    {
        GameObject barRoot = new GameObject("PlayerHealthBar");
        barRoot.transform.SetParent(parent, false);

        RectTransform rootRect = barRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(CombatHudTheme.PlayerHealthWidth, CombatHudTheme.PlayerLifeFlaskHeight);

        CreateSimpleImage("CavityLayer", rootRect, cavitySprite, Color.white);

        UnityEngine.UI.Image trailImage = CreateFilledImage("DamageTrail", rootRect, fillSprite, CombatHudTheme.DamageTrailFill);
        refs.PlayerHealthTrailRect = trailImage.rectTransform;
        refs.PlayerHealthTrailImage = trailImage;

        UnityEngine.UI.Image fillImage = CreateFilledImage("Fill", rootRect, fillSprite, new Color(0.86f, 0.14f, 0.18f, 1f));
        refs.PlayerHealthFillRect = fillImage.rectTransform;
        refs.PlayerHealthFillImage = fillImage;

        CreateSimpleImage("GlassOverlay", rootRect, glassSprite, Color.white);

        refs.PlayerHealthText = CombatHudBarBuilder.CreateShadowedLabel(
            "PlayerHealthText",
            rootRect,
            ui.UiFont,
            "100 / 100",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleRight
        );
        CombatHudBarBuilder.AddOutlineBorder(refs.PlayerHealthText.gameObject, CombatHudTheme.TextOutline, 1f);

        RectTransform textRect = refs.PlayerHealthText.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = new Vector2(24f, -CombatHudTheme.PlayerLifeFlaskNozzleTopOffset);
        textRect.sizeDelta = new Vector2(-76f, CombatHudTheme.PlayerLifeFlaskNozzleHeight);

        refs.PlayerUsesLifeFlask = true;
        refs.PlayerFillMinNormalized = CombatHudTheme.PlayerLifeFlaskFillMin;
        refs.PlayerFillMaxNormalized = CombatHudTheme.PlayerLifeFlaskFillMax;
    }

    private static void BuildStaminaTubeBar(
        Transform parent,
        Vector2 anchoredPos,
        float width,
        HudGlassTubeSkin skin,
        CombatHudBarRefs refs)
    {
        GameObject barRoot = new GameObject("PlayerStaminaBar");
        barRoot.transform.SetParent(parent, false);

        RectTransform rootRect = barRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = anchoredPos;
        rootRect.sizeDelta = new Vector2(width, CombatHudTheme.PlayerStaminaTubeHeight);

        CreateSimpleImage("CavityLayer", rootRect, skin.CavitySprite, Color.white);

        UnityEngine.UI.Image fillImage = CreateFilledImage("Fill", rootRect, skin.FillSprite, CombatHudTheme.StaminaFill);
        refs.PlayerStaminaFillRect = fillImage.rectTransform;
        refs.PlayerStaminaFillImage = fillImage;

        CreateSimpleImage("GlassOverlay", rootRect, skin.GlassSprite, Color.white);

        refs.PlayerUsesStaminaTube = true;
        refs.PlayerStaminaFillMinNormalized = skin.FillMinNormalized;
        refs.PlayerStaminaFillMaxNormalized = skin.FillMaxNormalized;
    }

    private static void BuildAxeDivider(Transform parent, Sprite axeSprite, CombatHudBarRefs refs)
    {
        GameObject axeObj = new GameObject("PlayerAxeDivider");
        axeObj.transform.SetParent(parent, false);

        RectTransform axeRect = axeObj.AddComponent<RectTransform>();
        axeRect.anchorMin = new Vector2(0f, 1f);
        axeRect.anchorMax = new Vector2(0f, 1f);
        axeRect.pivot = new Vector2(0f, 1f);
        axeRect.anchoredPosition = new Vector2(CombatHudTheme.AxeDividerOffsetX, CombatHudTheme.AxeDividerOffsetY);
        axeRect.sizeDelta = new Vector2(CombatHudTheme.AxeDividerWidth, CombatHudTheme.AxeDividerHeight);

        UnityEngine.UI.Image axeImage = axeObj.AddComponent<UnityEngine.UI.Image>();
        axeImage.sprite = axeSprite;
        axeImage.type = UnityEngine.UI.Image.Type.Simple;
        axeImage.preserveAspect = true;
        axeImage.color = Color.white;
        axeImage.raycastTarget = false;

        refs.PlayerAxeDividerRect = axeRect;
    }

    private static void BuildFlaskCluster(Transform parent, ProceduralUiFactory ui, float topOffsetY, int maxFlaskCount, CombatHudBarRefs refs)
    {
        int clampedMax = Mathf.Clamp(maxFlaskCount, 1, CombatHudBarBuilder.MaxFlaskPips);
        float pipsTotalWidth = (clampedMax * CombatHudTheme.FlaskPipWidth) + ((clampedMax - 1) * CombatHudTheme.FlaskPipSpacing);
        float panelWidth = 10f + pipsTotalWidth + 18f + 64f + 60f + 12f;

        GameObject flaskClusterObj = new GameObject("FlaskCluster");
        flaskClusterObj.transform.SetParent(parent, false);
        refs.FlaskContainerRect = flaskClusterObj.AddComponent<RectTransform>();
        refs.FlaskContainerRect.anchorMin = new Vector2(0f, 1f);
        refs.FlaskContainerRect.anchorMax = new Vector2(0f, 1f);
        refs.FlaskContainerRect.pivot = new Vector2(0f, 1f);
        refs.FlaskContainerRect.anchoredPosition = new Vector2(4f, topOffsetY);
        refs.FlaskContainerRect.sizeDelta = new Vector2(panelWidth, CombatHudTheme.FlaskPanelHeight);

        refs.FlaskPipObjects = new GameObject[CombatHudBarBuilder.MaxFlaskPips];
        refs.FlaskIconImages = new UnityEngine.UI.Image[CombatHudBarBuilder.MaxFlaskPips];
        refs.FlaskBodyImages = new UnityEngine.UI.Image[CombatHudBarBuilder.MaxFlaskPips];
        refs.FlaskCorkImages = new UnityEngine.UI.Image[CombatHudBarBuilder.MaxFlaskPips];

        Sprite fullFlaskSprite = UiSkinService.GetFlaskFullSprite();
        float cursorX = 6f;

        for (int i = 0; i < CombatHudBarBuilder.MaxFlaskPips; i++)
        {
            if (fullFlaskSprite != null)
            {
                GameObject flaskObj = new GameObject("FlaskPip_" + i.ToString());
                flaskObj.transform.SetParent(refs.FlaskContainerRect, false);

                RectTransform flaskRect = flaskObj.AddComponent<RectTransform>();
                flaskRect.anchorMin = new Vector2(0f, 0.5f);
                flaskRect.anchorMax = new Vector2(0f, 0.5f);
                flaskRect.pivot = new Vector2(0.5f, 0.5f);
                flaskRect.anchoredPosition = new Vector2(cursorX + (CombatHudTheme.FlaskPipWidth * 0.5f), 0f);
                flaskRect.sizeDelta = new Vector2(CombatHudTheme.FlaskPipWidth, CombatHudTheme.FlaskPipHeight);
                flaskRect.localEulerAngles = new Vector3(0f, 0f, CombatHudTheme.FlaskTiltDegrees);

                UnityEngine.UI.Image flaskImg = flaskObj.AddComponent<UnityEngine.UI.Image>();
                flaskImg.sprite = fullFlaskSprite;
                flaskImg.type = UnityEngine.UI.Image.Type.Simple;
                flaskImg.preserveAspect = true;
                flaskImg.color = Color.white;
                flaskImg.raycastTarget = false;

                refs.FlaskPipObjects[i] = flaskObj;
                refs.FlaskIconImages[i] = flaskImg;
            }
            else
            {
                RectTransform pipRoot = ui.CreatePanel("FlaskPip_" + i.ToString(), refs.FlaskContainerRect, CombatHudTheme.FrameOuter, false);
                pipRoot.anchorMin = new Vector2(0f, 0.5f);
                pipRoot.anchorMax = new Vector2(0f, 0.5f);
                pipRoot.pivot = new Vector2(0.5f, 0.5f);
                pipRoot.anchoredPosition = new Vector2(cursorX + 9f, 0f);
                pipRoot.sizeDelta = new Vector2(18f, 24f);
                pipRoot.localEulerAngles = new Vector3(0f, 0f, CombatHudTheme.FlaskTiltDegrees);
                CombatHudBarBuilder.AddOutlineBorder(pipRoot.gameObject, CombatHudTheme.FrameBorder, 1f);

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
            }

            refs.FlaskPipObjects[i].SetActive(i < clampedMax);
            cursorX = cursorX + CombatHudTheme.FlaskPipWidth + CombatHudTheme.FlaskPipSpacing;
        }

        float countX = 6f + pipsTotalWidth + 16f;
        refs.FlaskCountText = CombatHudBarBuilder.CreateShadowedLabel(
            "FlaskCountText",
            refs.FlaskContainerRect,
            ui.UiFont,
            clampedMax.ToString() + " / " + clampedMax.ToString(),
            CombatHudTheme.FlaskCountFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleLeft
        );
        CombatHudBarBuilder.AddOutlineBorder(refs.FlaskCountText.gameObject, CombatHudTheme.TextOutline, 1f);
        RectTransform countRect = refs.FlaskCountText.rectTransform;
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(0f, 1f);
        countRect.pivot = new Vector2(0f, 0.5f);
        countRect.anchoredPosition = new Vector2(countX, 0f);
        countRect.sizeDelta = new Vector2(64f, 0f);

        UnityEngine.UI.Text tabHint = CombatHudBarBuilder.CreateShadowedLabel(
            "FlaskKeyHint",
            refs.FlaskContainerRect,
            ui.UiFont,
            "[Tab]",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.SecondaryText,
            TextAnchor.MiddleLeft
        );
        CombatHudBarBuilder.AddOutlineBorder(tabHint.gameObject, CombatHudTheme.TextOutline, 1f);
        RectTransform tabRect = tabHint.rectTransform;
        tabRect.anchorMin = new Vector2(0f, 0f);
        tabRect.anchorMax = new Vector2(0f, 1f);
        tabRect.pivot = new Vector2(0f, 0.5f);
        tabRect.anchoredPosition = new Vector2(countX + 58f, 0f);
        tabRect.sizeDelta = new Vector2(56f, 0f);
    }

    private static UnityEngine.UI.Image CreateSimpleImage(string objectName, Transform parent, Sprite sprite, Color tint)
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

    private static UnityEngine.UI.Image CreateFilledImage(string objectName, Transform parent, Sprite sprite, Color tint)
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
}
