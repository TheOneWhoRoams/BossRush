using UnityEngine;

public class BossCutsceneOverlay
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float LetterboxHeight = 115f;
    private const int CanvasSortingOrder = 50;
    private const float FloatEpsilon = 0.0005f;

    private const float TitleCardBottomY = 148f;
    private const float TitleCardWidth = 1280f;
    private const float TitleCardHeight = 152f;

    private BlueprintTextures _textures;
    private GameObject _canvasObject;
    private RectTransform _topBarRect;
    private RectTransform _bottomBarRect;
    private RectTransform _titleCardRect;
    private CanvasGroup _titleCardGroup;
    private RectTransform _dividerRootRect;
    private UnityEngine.UI.Text _mainTitleText;
    private UnityEngine.UI.Text _subtitleText;
    private UnityEngine.UI.Text _skipPromptText;
    private Color _skipPromptBaseColor;

    private float _cachedLetterboxProgress = -1f;
    private float _cachedTitleCardAlpha = -1f;
    private float _cachedSkipPromptAlpha = -1f;

    public bool IsInitialized
    {
        get { return _canvasObject != null; }
    }

    public void Build(Transform parent)
    {
        if (_canvasObject != null)
        {
            return;
        }

        Font uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _textures = new BlueprintTextures();
        _textures.InitializeWhiteSpriteOnly();

        ProceduralUiFactory ui = new ProceduralUiFactory(uiFont, _textures.WhiteSprite);
        _canvasObject = ui.CreateOverlayCanvas(
            "BossCutsceneOverlayCanvas",
            parent,
            ReferenceWidth,
            ReferenceHeight
        );

        Canvas canvas = _canvasObject.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.sortingOrder = CanvasSortingOrder;
        }

        UnityEngine.UI.GraphicRaycaster raycaster = _canvasObject.GetComponent<UnityEngine.UI.GraphicRaycaster>();
        if (raycaster != null)
        {
            raycaster.enabled = false;
        }

        Color barColor = new Color(0.014f, 0.014f, 0.018f, 0.99f);
        Color trimColor = new Color(0.32f, 0.22f, 0.20f, 0.42f);
        _topBarRect = BuildLetterboxBar("LetterboxTop", _canvasObject.transform, ui, true, barColor, trimColor);
        _bottomBarRect = BuildLetterboxBar("LetterboxBottom", _canvasObject.transform, ui, false, barColor, trimColor);

        BuildTitleCard(_canvasObject.transform, ui);
        BuildSkipPrompt(_bottomBarRect, ui);

        SetLetterboxProgress(0f);
        SetTitleCardAlpha(0f);
        SetSkipPromptAlpha(0f);
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        if (_canvasObject != null && _canvasObject.activeSelf != visible)
        {
            _canvasObject.SetActive(visible);
        }
    }

    public void SetLetterboxProgress(float progress)
    {
        float clamped = Mathf.Clamp01(progress);
        if (Mathf.Abs(clamped - _cachedLetterboxProgress) <= FloatEpsilon)
        {
            return;
        }

        _cachedLetterboxProgress = clamped;
        float hiddenOffset = (1f - clamped) * LetterboxHeight;

        if (_topBarRect != null)
        {
            _topBarRect.anchoredPosition = new Vector2(0f, hiddenOffset);
        }
        if (_bottomBarRect != null)
        {
            _bottomBarRect.anchoredPosition = new Vector2(0f, -hiddenOffset);
        }
    }

    public void SetTitleCardAlpha(float alpha)
    {
        float clamped = Mathf.Clamp01(alpha);
        if (Mathf.Abs(clamped - _cachedTitleCardAlpha) <= FloatEpsilon)
        {
            return;
        }

        _cachedTitleCardAlpha = clamped;
        if (_titleCardGroup != null)
        {
            _titleCardGroup.alpha = clamped;
        }

        float revealEase = 1f - ((1f - clamped) * (1f - clamped));
        if (_dividerRootRect != null)
        {
            float scaleX = 0.30f + (0.70f * revealEase);
            _dividerRootRect.localScale = new Vector3(scaleX, 1f, 1f);
        }
        if (_titleCardRect != null)
        {
            float cardScale = 0.965f + (0.035f * revealEase);
            _titleCardRect.localScale = new Vector3(cardScale, cardScale, 1f);
        }
    }

    public void SetSkipPromptAlpha(float alpha)
    {
        if (_skipPromptText == null)
        {
            return;
        }

        float clamped = Mathf.Clamp01(alpha);
        if (Mathf.Abs(clamped - _cachedSkipPromptAlpha) <= FloatEpsilon)
        {
            return;
        }

        _cachedSkipPromptAlpha = clamped;
        Color color = _skipPromptBaseColor;
        color.a = _skipPromptBaseColor.a * clamped;
        _skipPromptText.color = color;
    }

    public void Dispose()
    {
        if (_canvasObject != null)
        {
            Object.Destroy(_canvasObject);
            _canvasObject = null;
        }
        if (_textures != null)
        {
            _textures.Dispose();
            _textures = null;
        }

        _topBarRect = null;
        _bottomBarRect = null;
        _titleCardRect = null;
        _titleCardGroup = null;
        _dividerRootRect = null;
        _mainTitleText = null;
        _subtitleText = null;
        _skipPromptText = null;
        _cachedLetterboxProgress = -1f;
        _cachedTitleCardAlpha = -1f;
        _cachedSkipPromptAlpha = -1f;
    }

    private RectTransform BuildLetterboxBar(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        bool isTop,
        Color barColor,
        Color trimColor)
    {
        float anchorY = 0f;
        float trimAnchorY = 1f;
        float hiddenY = -LetterboxHeight;
        if (isTop == true)
        {
            anchorY = 1f;
            trimAnchorY = 0f;
            hiddenY = LetterboxHeight;
        }

        RectTransform barRect = ui.CreatePanel(objectName, parent, barColor, false);
        barRect.anchorMin = new Vector2(0f, anchorY);
        barRect.anchorMax = new Vector2(1f, anchorY);
        barRect.pivot = new Vector2(0.5f, anchorY);
        barRect.sizeDelta = new Vector2(0f, LetterboxHeight);
        barRect.anchoredPosition = new Vector2(0f, hiddenY);

        RectTransform trimRect = ui.CreatePanel(objectName + "Trim", barRect, trimColor, false);
        trimRect.anchorMin = new Vector2(0f, trimAnchorY);
        trimRect.anchorMax = new Vector2(1f, trimAnchorY);
        trimRect.pivot = new Vector2(0.5f, trimAnchorY);
        trimRect.sizeDelta = new Vector2(0f, 1.5f);
        trimRect.anchoredPosition = Vector2.zero;
        return barRect;
    }

    private void BuildTitleCard(Transform canvasRoot, ProceduralUiFactory ui)
    {
        GameObject cardObj = new GameObject("BossTitleCard");
        cardObj.transform.SetParent(canvasRoot, false);

        _titleCardRect = cardObj.AddComponent<RectTransform>();
        _titleCardRect.anchorMin = new Vector2(0.5f, 0f);
        _titleCardRect.anchorMax = new Vector2(0.5f, 0f);
        _titleCardRect.pivot = new Vector2(0.5f, 0f);
        _titleCardRect.anchoredPosition = new Vector2(0f, TitleCardBottomY);
        _titleCardRect.sizeDelta = new Vector2(TitleCardWidth, TitleCardHeight);

        _titleCardGroup = cardObj.AddComponent<CanvasGroup>();
        _titleCardGroup.alpha = 0f;
        _titleCardGroup.blocksRaycasts = false;
        _titleCardGroup.interactable = false;

        CreateCenteredPanel("TitleScrimOuter", _titleCardRect, ui, new Color(0.02f, 0.02f, 0.03f, 0.22f), new Vector2(1040f, 134f), Vector2.zero);
        CreateCenteredPanel("TitleScrimInner", _titleCardRect, ui, new Color(0.02f, 0.015f, 0.025f, 0.34f), new Vector2(820f, 114f), Vector2.zero);

        _mainTitleText = CreateStyledLabel(
            "MainBossTitle",
            _titleCardRect,
            ui.UiFont,
            "C O R R U P T E D   T R E E",
            54,
            FontStyle.Bold,
            new Color(0.95f, 0.92f, 0.85f, 1f),
            TextAnchor.MiddleCenter
        );
        RectTransform titleRect = _mainTitleText.rectTransform;
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -12f);
        titleRect.sizeDelta = new Vector2(TitleCardWidth, 68f);

        UnityEngine.UI.Outline titleOutline = _mainTitleText.gameObject.AddComponent<UnityEngine.UI.Outline>();
        titleOutline.effectColor = new Color(0.03f, 0.02f, 0.02f, 0.88f);
        titleOutline.effectDistance = new Vector2(1.2f, -1.2f);
        AddDropShadow(_mainTitleText.gameObject, new Vector2(2.6f, -2.6f), 0.95f);

        GameObject dividerObj = new GameObject("TitleDividerRoot");
        dividerObj.transform.SetParent(_titleCardRect, false);
        _dividerRootRect = dividerObj.AddComponent<RectTransform>();
        _dividerRootRect.anchorMin = new Vector2(0.5f, 0.5f);
        _dividerRootRect.anchorMax = new Vector2(0.5f, 0.5f);
        _dividerRootRect.pivot = new Vector2(0.5f, 0.5f);
        _dividerRootRect.anchoredPosition = new Vector2(0f, -10f);
        _dividerRootRect.sizeDelta = new Vector2(720f, 8f);

        CreateCenteredPanel("DividerGlow", _dividerRootRect, ui, new Color(0.86f, 0.22f, 0.16f, 0.30f), new Vector2(720f, 6f), Vector2.zero);
        CreateCenteredPanel("DividerCore", _dividerRootRect, ui, new Color(0.92f, 0.36f, 0.22f, 0.95f), new Vector2(660f, 2.2f), Vector2.zero);
        CreateCenteredPanel("DividerCenterGold", _dividerRootRect, ui, new Color(0.98f, 0.78f, 0.40f, 0.98f), new Vector2(140f, 3.0f), Vector2.zero);

        _subtitleText = CreateStyledLabel(
            "BossSubtitle",
            _titleCardRect,
            ui.UiFont,
            "HEART OF THE SHATTERED SANCTUM",
            21,
            FontStyle.Bold,
            new Color(0.80f, 0.76f, 0.71f, 0.95f),
            TextAnchor.MiddleCenter
        );
        RectTransform subRect = _subtitleText.rectTransform;
        subRect.anchorMin = new Vector2(0.5f, 0f);
        subRect.anchorMax = new Vector2(0.5f, 0f);
        subRect.pivot = new Vector2(0.5f, 0f);
        subRect.anchoredPosition = new Vector2(0f, 16f);
        subRect.sizeDelta = new Vector2(TitleCardWidth, 34f);
        AddDropShadow(_subtitleText.gameObject, new Vector2(1.5f, -1.5f), 0.92f);
    }

    private void BuildSkipPrompt(Transform bottomBarRoot, ProceduralUiFactory ui)
    {
        if (bottomBarRoot == null)
        {
            return;
        }

        _skipPromptBaseColor = new Color(0.75f, 0.76f, 0.80f, 0.76f);
        _skipPromptText = CreateStyledLabel(
            "SkipPrompt",
            bottomBarRoot,
            ui.UiFont,
            "[SPACE / CLICK] SKIP",
            16,
            FontStyle.Bold,
            _skipPromptBaseColor,
            TextAnchor.MiddleRight
        );
        RectTransform promptRect = _skipPromptText.rectTransform;
        promptRect.anchorMin = new Vector2(1f, 0.5f);
        promptRect.anchorMax = new Vector2(1f, 0.5f);
        promptRect.pivot = new Vector2(1f, 0.5f);
        promptRect.anchoredPosition = new Vector2(-42f, 0f);
        promptRect.sizeDelta = new Vector2(320f, 36f);
    }

    private RectTransform CreateCenteredPanel(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Color color,
        Vector2 size,
        Vector2 pos)
    {
        RectTransform rect = ui.CreatePanel(objectName, parent, color, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = pos;
        return rect;
    }

    private UnityEngine.UI.Text CreateStyledLabel(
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

        UnityEngine.UI.Text label = textObj.AddComponent<UnityEngine.UI.Text>();
        label.font = font;
        label.text = content;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private void AddDropShadow(GameObject targetObj, Vector2 offset, float alpha)
    {
        UnityEngine.UI.Shadow shadow = targetObj.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, alpha);
        shadow.effectDistance = offset;
    }
}
