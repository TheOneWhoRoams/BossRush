using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class ProceduralUiFactory
{
    private readonly Font _uiFont;
    private readonly Sprite _whiteSprite;

    public Font UiFont
    {
        get { return _uiFont; }
    }

    public Sprite WhiteSprite
    {
        get { return _whiteSprite; }
    }

    public ProceduralUiFactory(Font uiFont, Sprite whiteSprite)
    {
        _uiFont = uiFont;
        _whiteSprite = whiteSprite;
    }

    public static void EnsureEventSystem()
    {
        EventSystem existingSystem = Object.FindAnyObjectByType<EventSystem>();
        if (existingSystem != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    public static void StretchFull(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void ApplyButtonColors(
        UnityEngine.UI.Button button,
        Color normalColor,
        Color highlightedColor,
        Color pressedColor,
        bool setDisabledColor)
    {
        if (button == null)
        {
            return;
        }

        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = pressedColor;
        colors.selectedColor = highlightedColor;
        if (setDisabledColor == true)
        {
            colors.disabledColor = new Color(0.25f, 0.25f, 0.25f, 0.6f);
            colors.colorMultiplier = 1f;
        }
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    public GameObject CreateOverlayCanvas(string canvasName, Transform parent, float referenceWidth, float referenceHeight)
    {
        GameObject canvasObject = new GameObject(canvasName);
        canvasObject.transform.SetParent(parent, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        UnityEngine.UI.CanvasScaler scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(referenceWidth, referenceHeight);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        return canvasObject;
    }

    public RectTransform CreatePanel(string objectName, Transform parent, Color backgroundColor, bool raycastTarget)
    {
        GameObject panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        RectTransform rect = panelObject.AddComponent<RectTransform>();
        UnityEngine.UI.Image image = panelObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = _whiteSprite;
        image.color = backgroundColor;
        image.raycastTarget = raycastTarget;

        return rect;
    }

    public GameObject CreateHorizontalRow(
        string objectName,
        Transform parent,
        float height,
        float spacing,
        Color backgroundColor)
    {
        GameObject rowObject = new GameObject(objectName);
        rowObject.transform.SetParent(parent, false);
        rowObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = rowObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;

        if (backgroundColor.a > 0f)
        {
            UnityEngine.UI.Image bgImage = rowObject.AddComponent<UnityEngine.UI.Image>();
            bgImage.sprite = _whiteSprite;
            bgImage.color = backgroundColor;
            bgImage.raycastTarget = false;
        }

        UnityEngine.UI.HorizontalLayoutGroup layout = rowObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;

        return rowObject;
    }

    public UnityEngine.UI.Button CreateButton(
        string objectName,
        string labelText,
        Transform parent,
        float width,
        float height,
        int fontSize,
        Color textColor,
        Color normalColor,
        Color highlightedColor,
        Color pressedColor,
        bool setDisabledColor)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);
        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        if (width > 0f)
        {
            element.preferredWidth = width;
            element.minWidth = width;
        }

        if (height > 0f)
        {
            element.preferredHeight = height;
            element.minHeight = height;
        }

        UnityEngine.UI.Image image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = _whiteSprite;
        image.color = Color.white;
        image.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        buttonObject.AddComponent<UiButtonHoverSound>();

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        StretchFull(labelRect);

        UnityEngine.UI.Text textComponent = labelObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.text = labelText;
        textComponent.fontSize = fontSize;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = textColor;
        textComponent.supportRichText = false;
        textComponent.raycastTarget = false;

        UiButtonSkinVariant skinVariant = ResolveButtonSkinVariant(normalColor);
        bool appliedBarkSkin = UiSkinService.ApplyBarkButtonSkin(button, image, textComponent, skinVariant);
        if (appliedBarkSkin == false)
        {
            ApplyButtonColors(button, normalColor, highlightedColor, pressedColor, setDisabledColor);
            UiSkinService.ApplyBodyFontForStyle(textComponent, FontStyle.Bold);
        }

        return button;
    }

    public UnityEngine.UI.Text CreateHeightLabel(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        FontStyle fontStyle,
        Color textColor,
        float height,
        TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        textObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = textObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;

        return AttachText(textObject, content, fontSize, fontStyle, textColor, alignment);
    }

    public UnityEngine.UI.Text CreateWidthLabel(
        string objectName,
        string content,
        Transform parent,
        float width,
        int fontSize,
        FontStyle fontStyle,
        Color textColor,
        TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        textObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = textObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        return AttachText(textObject, content, fontSize, fontStyle, textColor, alignment);
    }

    public UnityEngine.UI.Text CreateFlexibleLabel(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        FontStyle fontStyle,
        Color textColor,
        TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        textObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = textObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.flexibleWidth = 1f;

        return AttachText(textObject, content, fontSize, fontStyle, textColor, alignment);
    }

    public void CreateVerticalSpacer(Transform parent, float height)
    {
        GameObject spacerObject = new GameObject("Spacer");
        spacerObject.transform.SetParent(parent, false);
        spacerObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement layoutElement = spacerObject.AddComponent<UnityEngine.UI.LayoutElement>();
        layoutElement.preferredHeight = height;
        layoutElement.minHeight = height;
    }

    public void CreateFlexibleHorizontalSpacer(string objectName, Transform parent)
    {
        GameObject spacerObject = new GameObject(objectName);
        spacerObject.transform.SetParent(parent, false);
        spacerObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement spacerElement = spacerObject.AddComponent<UnityEngine.UI.LayoutElement>();
        spacerElement.flexibleWidth = 1f;
    }

    public UnityEngine.UI.InputField CreateInputField(
        string objectName,
        Transform parent,
        string initialText,
        string placeholderTextValue,
        float width,
        int characterLimit)
    {
        GameObject inputObject = new GameObject(objectName);
        inputObject.transform.SetParent(parent, false);
        inputObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = inputObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Image bgImage = inputObject.AddComponent<UnityEngine.UI.Image>();
        bgImage.sprite = _whiteSprite;
        bgImage.color = new Color(0.11f, 0.08f, 0.075f, 0.96f);
        bgImage.raycastTarget = true;

        UnityEngine.UI.InputField inputField = inputObject.AddComponent<UnityEngine.UI.InputField>();
        inputField.targetGraphic = bgImage;

        GameObject placeholderObject = new GameObject("Placeholder");
        placeholderObject.transform.SetParent(inputObject.transform, false);
        RectTransform placeholderRect = placeholderObject.AddComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(10f, 4f);
        placeholderRect.offsetMax = new Vector2(-10f, -4f);

        UnityEngine.UI.Text placeholderText = AttachText(
            placeholderObject,
            placeholderTextValue,
            15,
            FontStyle.Italic,
            new Color(0.55f, 0.65f, 0.78f, 0.75f),
            TextAnchor.MiddleLeft
        );

        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(inputObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 4f);
        textRect.offsetMax = new Vector2(-10f, -4f);

        UnityEngine.UI.Text textComponent = AttachText(
            textObject,
            "",
            15,
            FontStyle.Normal,
            new Color(0.95f, 0.97f, 1f, 1f),
            TextAnchor.MiddleLeft
        );
        textComponent.supportRichText = false;

        inputField.textComponent = textComponent;
        inputField.placeholder = placeholderText;
        inputField.text = initialText;
        inputField.characterLimit = characterLimit;

        return inputField;
    }

    private UnityEngine.UI.Text AttachText(
        GameObject targetObject,
        string content,
        int fontSize,
        FontStyle fontStyle,
        Color textColor,
        TextAnchor alignment)
    {
        UnityEngine.UI.Text textComponent = targetObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = content;
        textComponent.fontSize = fontSize;
        UiSkinService.ApplyBodyFontForStyle(textComponent, fontStyle);
        textComponent.color = textColor;
        textComponent.alignment = alignment;
        textComponent.supportRichText = false;
        textComponent.raycastTarget = false;
        return textComponent;
    }

    private static UiButtonSkinVariant ResolveButtonSkinVariant(Color normalColor)
    {
        bool isCrimson = normalColor.r >= 0.55f && normalColor.r > (normalColor.g + 0.25f) && normalColor.r > (normalColor.b + 0.20f);
        if (isCrimson == true)
        {
            return UiButtonSkinVariant.PrimaryCrimsonBark;
        }

        bool isMuted = normalColor.r <= 0.16f && normalColor.g <= 0.19f && normalColor.b <= 0.24f;
        if (isMuted == true)
        {
            return UiButtonSkinVariant.MutedBark;
        }

        return UiButtonSkinVariant.StandardBark;
    }
}
