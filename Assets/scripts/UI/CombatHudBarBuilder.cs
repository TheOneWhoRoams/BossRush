using UnityEngine;

public class CombatHudBarRefs
{
    public RectTransform PlayerClusterRect;
    public RectTransform PlayerHealthFillRect;
    public UnityEngine.UI.Image PlayerHealthFillImage;
    public RectTransform PlayerHealthTrailRect;
    public UnityEngine.UI.Image PlayerHealthTrailImage;
    public bool PlayerUsesLifeFlask;
    public float PlayerFillMinNormalized;
    public float PlayerFillMaxNormalized;
    public UnityEngine.UI.Text PlayerHealthText;
    public RectTransform PlayerStaminaFillRect;
    public UnityEngine.UI.Image PlayerStaminaFillImage;
    public bool PlayerUsesStaminaTube;
    public float PlayerStaminaFillMinNormalized;
    public float PlayerStaminaFillMaxNormalized;
    public RectTransform PlayerAxeDividerRect;

    public RectTransform FlaskContainerRect;
    public UnityEngine.UI.Image[] FlaskIconImages;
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
    public UnityEngine.UI.Image BossHealthTrailImage;
    public UnityEngine.UI.Image BossHealthOverlayImage;
    public bool BossUsesFilledOrganicBar;
    public float BossFillMinNormalized;
    public float BossFillMaxNormalized;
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
        CombatHudPlayerClusterBuilder.Build(hudRoot, ui, maxFlaskCount, refs);
        CombatHudBossBarBuilder.Build(hudRoot, ui, showBossPoise, refs);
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
        text.supportRichText = false;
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

    public static RectTransform BuildResourceBar(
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
