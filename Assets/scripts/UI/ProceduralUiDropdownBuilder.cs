using System.Collections.Generic;
using UnityEngine;

public class ProceduralDropdownStyle
{
    public Color NormalColor = new Color(0.15f, 0.22f, 0.34f, 1f);
    public Color HighlightedColor = new Color(0.21f, 0.31f, 0.47f, 1f);
    public Color PressedColor = new Color(0.12f, 0.18f, 0.28f, 1f);
    public Color SelectedColor = new Color(0.19f, 0.28f, 0.43f, 1f);
    public Color DisabledColor = new Color(0.14f, 0.16f, 0.22f, 0.65f);
    public bool OverrideDisabledColor = false;

    public Color CaptionColor = new Color(0.95f, 0.97f, 1f, 1f);
    public int CaptionFontSize = 13;
    public FontStyle CaptionFontStyle = FontStyle.Normal;
    public float CaptionLeftPadding = 8f;
    public float CaptionRightPadding = 22f;

    public Color ArrowColor = new Color(0.66f, 0.78f, 0.95f, 1f);
    public Color TemplateColor = new Color(0.10f, 0.16f, 0.26f, 0.98f);
    public Color ItemBackgroundColor = new Color(0.14f, 0.21f, 0.33f, 1f);
    public Color CheckmarkColor = new Color(0.35f, 0.78f, 1f, 1f);

    public float TemplateHeight = 110f;
    public float ItemHeight = 28f;

    public static ProceduralDropdownStyle CreateNodeStyle()
    {
        return new ProceduralDropdownStyle();
    }

    public static ProceduralDropdownStyle CreateToolbarEnrageStyle()
    {
        ProceduralDropdownStyle style = new ProceduralDropdownStyle();
        style.NormalColor = new Color(0.20f, 0.14f, 0.28f, 1f);
        style.HighlightedColor = new Color(0.29f, 0.20f, 0.40f, 1f);
        style.PressedColor = new Color(0.15f, 0.10f, 0.22f, 1f);
        style.SelectedColor = new Color(0.26f, 0.18f, 0.36f, 1f);
        style.DisabledColor = new Color(0.14f, 0.16f, 0.22f, 0.65f);
        style.OverrideDisabledColor = true;
        style.CaptionColor = new Color(0.96f, 0.94f, 1f, 1f);
        style.CaptionFontSize = 14;
        style.CaptionFontStyle = FontStyle.Bold;
        style.CaptionLeftPadding = 10f;
        style.CaptionRightPadding = 24f;
        style.ArrowColor = new Color(0.92f, 0.62f, 0.88f, 1f);
        style.TemplateColor = new Color(0.11f, 0.12f, 0.21f, 0.98f);
        style.ItemBackgroundColor = new Color(0.18f, 0.14f, 0.26f, 1f);
        style.CheckmarkColor = new Color(0.92f, 0.35f, 0.72f, 1f);
        style.TemplateHeight = 130f;
        style.ItemHeight = 30f;
        return style;
    }
}

public class ProceduralUiDropdownBuilder
{
    private readonly Font _uiFont;
    private readonly Sprite _whiteSprite;

    public ProceduralUiDropdownBuilder(Font uiFont, Sprite whiteSprite)
    {
        _uiFont = uiFont;
        _whiteSprite = whiteSprite;
    }

    public UnityEngine.UI.Dropdown CreateDropdown(
        string objectName,
        Transform parent,
        List<string> options,
        int initialIndex,
        float fixedWidth,
        float fixedHeight,
        ProceduralDropdownStyle style)
    {
        ProceduralDropdownStyle resolvedStyle = style;
        if (resolvedStyle == null)
        {
            resolvedStyle = ProceduralDropdownStyle.CreateNodeStyle();
        }

        GameObject dropdownObject = new GameObject(objectName);
        dropdownObject.transform.SetParent(parent, false);
        dropdownObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = dropdownObject.AddComponent<UnityEngine.UI.LayoutElement>();
        if (fixedWidth > 0f)
        {
            element.preferredWidth = fixedWidth;
            element.minWidth = fixedWidth;
        }

        if (fixedHeight > 0f)
        {
            element.preferredHeight = fixedHeight;
            element.minHeight = fixedHeight;
        }

        UnityEngine.UI.Image backgroundImage = dropdownObject.AddComponent<UnityEngine.UI.Image>();
        backgroundImage.sprite = _whiteSprite;
        backgroundImage.color = Color.white;
        backgroundImage.raycastTarget = true;

        UnityEngine.UI.Dropdown dropdown = dropdownObject.AddComponent<UnityEngine.UI.Dropdown>();
        dropdown.targetGraphic = backgroundImage;
        ApplyDropdownColors(dropdown, resolvedStyle);

        UnityEngine.UI.Text captionText = BuildCaptionLabel(dropdownObject.transform, resolvedStyle);
        BuildArrowLabel(dropdownObject.transform, resolvedStyle);

        UnityEngine.UI.Text itemLabelText;
        float resolvedTemplateHeight = ComputeTemplateHeight(options, resolvedStyle);
        RectTransform templateRect = BuildPopupTemplate(
            dropdownObject.transform,
            resolvedStyle,
            resolvedTemplateHeight,
            out itemLabelText
        );

        dropdown.template = templateRect;
        dropdown.captionText = captionText;
        dropdown.itemText = itemLabelText;

        templateRect.gameObject.SetActive(false);

        PopulateOptions(dropdown, options, initialIndex);
        return dropdown;
    }

    private void ApplyDropdownColors(UnityEngine.UI.Dropdown dropdown, ProceduralDropdownStyle style)
    {
        UnityEngine.UI.ColorBlock colors = dropdown.colors;
        colors.normalColor = style.NormalColor;
        colors.highlightedColor = style.HighlightedColor;
        colors.pressedColor = style.PressedColor;
        colors.selectedColor = style.SelectedColor;
        if (style.OverrideDisabledColor == true)
        {
            colors.disabledColor = style.DisabledColor;
        }
        dropdown.colors = colors;
    }

    private UnityEngine.UI.Text BuildCaptionLabel(Transform parent, ProceduralDropdownStyle style)
    {
        GameObject captionObject = new GameObject("Label");
        captionObject.transform.SetParent(parent, false);

        RectTransform captionRect = captionObject.AddComponent<RectTransform>();
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = new Vector2(style.CaptionLeftPadding, 2f);
        captionRect.offsetMax = new Vector2(-style.CaptionRightPadding, -2f);

        UnityEngine.UI.Text captionText = captionObject.AddComponent<UnityEngine.UI.Text>();
        captionText.font = _uiFont;
        captionText.fontSize = style.CaptionFontSize;
        UiSkinService.ApplyBodyFontForStyle(captionText, style.CaptionFontStyle);
        captionText.color = style.CaptionColor;
        captionText.alignment = TextAnchor.MiddleLeft;
        captionText.raycastTarget = false;

        return captionText;
    }

    private void BuildArrowLabel(Transform parent, ProceduralDropdownStyle style)
    {
        GameObject arrowObject = new GameObject("Arrow");
        arrowObject.transform.SetParent(parent, false);

        RectTransform arrowRect = arrowObject.AddComponent<RectTransform>();
        arrowRect.anchorMin = new Vector2(1f, 0f);
        arrowRect.anchorMax = new Vector2(1f, 1f);
        arrowRect.pivot = new Vector2(1f, 0.5f);
        arrowRect.sizeDelta = new Vector2(20f, 0f);
        arrowRect.anchoredPosition = new Vector2(-4f, 0f);

        UnityEngine.UI.Text arrowText = arrowObject.AddComponent<UnityEngine.UI.Text>();
        arrowText.font = _uiFont;
        arrowText.text = "v";
        arrowText.fontSize = 12;
        arrowText.color = style.ArrowColor;
        arrowText.alignment = TextAnchor.MiddleCenter;
        arrowText.raycastTarget = false;
    }

    private float ComputeTemplateHeight(List<string> options, ProceduralDropdownStyle style)
    {
        int count = 1;
        if (options != null && options.Count > 0)
        {
            count = options.Count;
        }

        float desiredHeight = (count * style.ItemHeight) + 6f;
        float maxHeight = 240f;
        if (desiredHeight > maxHeight)
        {
            desiredHeight = maxHeight;
        }

        float minHeight = style.ItemHeight + 4f;
        if (desiredHeight < minHeight)
        {
            desiredHeight = minHeight;
        }

        return desiredHeight;
    }

    private RectTransform BuildPopupTemplate(
        Transform parent,
        ProceduralDropdownStyle style,
        float templateHeight,
        out UnityEngine.UI.Text itemLabelText)
    {
        GameObject templateObject = new GameObject("Template");
        templateObject.transform.SetParent(parent, false);
        RectTransform templateRect = templateObject.AddComponent<RectTransform>();
        templateRect.anchorMin = new Vector2(0f, 0f);
        templateRect.anchorMax = new Vector2(1f, 0f);
        templateRect.pivot = new Vector2(0.5f, 1f);
        templateRect.anchoredPosition = new Vector2(0f, -2f);
        templateRect.sizeDelta = new Vector2(0f, templateHeight);

        UnityEngine.UI.Image templateImage = templateObject.AddComponent<UnityEngine.UI.Image>();
        templateImage.sprite = _whiteSprite;
        templateImage.color = style.TemplateColor;
        templateImage.raycastTarget = true;

        UnityEngine.UI.ScrollRect scrollRect = templateObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;

        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(templateObject.transform, false);
        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(viewportRect);
        viewportObject.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);
        RectTransform contentRect = contentObject.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, style.ItemHeight);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;

        itemLabelText = BuildItemTemplate(contentObject.transform, style);
        return templateRect;
    }

    private UnityEngine.UI.Text BuildItemTemplate(Transform contentParent, ProceduralDropdownStyle style)
    {
        GameObject itemObject = new GameObject("Item");
        itemObject.transform.SetParent(contentParent, false);
        RectTransform itemRect = itemObject.AddComponent<RectTransform>();
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(1f, 0.5f);
        itemRect.pivot = new Vector2(0.5f, 0.5f);
        itemRect.sizeDelta = new Vector2(0f, style.ItemHeight);

        UnityEngine.UI.Toggle itemToggle = itemObject.AddComponent<UnityEngine.UI.Toggle>();

        GameObject itemBackgroundObject = new GameObject("Item Background");
        itemBackgroundObject.transform.SetParent(itemObject.transform, false);
        RectTransform itemBgRect = itemBackgroundObject.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(itemBgRect);
        UnityEngine.UI.Image itemBgImage = itemBackgroundObject.AddComponent<UnityEngine.UI.Image>();
        itemBgImage.sprite = _whiteSprite;
        itemBgImage.color = style.ItemBackgroundColor;
        itemBgImage.raycastTarget = true;

        GameObject itemCheckmarkObject = new GameObject("Item Checkmark");
        itemCheckmarkObject.transform.SetParent(itemObject.transform, false);
        RectTransform checkmarkRect = itemCheckmarkObject.AddComponent<RectTransform>();
        checkmarkRect.anchorMin = new Vector2(0f, 0f);
        checkmarkRect.anchorMax = new Vector2(0f, 1f);
        checkmarkRect.pivot = new Vector2(0f, 0.5f);
        checkmarkRect.sizeDelta = new Vector2(4f, 0f);
        checkmarkRect.anchoredPosition = Vector2.zero;
        UnityEngine.UI.Image checkmarkImage = itemCheckmarkObject.AddComponent<UnityEngine.UI.Image>();
        checkmarkImage.sprite = _whiteSprite;
        checkmarkImage.color = style.CheckmarkColor;
        checkmarkImage.raycastTarget = false;

        GameObject itemLabelObject = new GameObject("Item Label");
        itemLabelObject.transform.SetParent(itemObject.transform, false);
        RectTransform itemLabelRect = itemLabelObject.AddComponent<RectTransform>();
        itemLabelRect.anchorMin = Vector2.zero;
        itemLabelRect.anchorMax = Vector2.one;
        itemLabelRect.offsetMin = new Vector2(10f, 2f);
        itemLabelRect.offsetMax = new Vector2(-6f, -2f);

        UnityEngine.UI.Text itemLabelText = itemLabelObject.AddComponent<UnityEngine.UI.Text>();
        itemLabelText.font = _uiFont;
        itemLabelText.fontSize = 13;
        itemLabelText.color = new Color(0.95f, 0.97f, 1f, 1f);
        itemLabelText.alignment = TextAnchor.MiddleLeft;
        itemLabelText.raycastTarget = false;

        itemToggle.targetGraphic = itemBgImage;
        itemToggle.graphic = checkmarkImage;
        itemToggle.isOn = true;

        return itemLabelText;
    }

    private void PopulateOptions(UnityEngine.UI.Dropdown dropdown, List<string> options, int initialIndex)
    {
        dropdown.ClearOptions();
        if (options != null && options.Count > 0)
        {
            dropdown.AddOptions(options);
        }

        int clampedIndex = initialIndex;
        if (clampedIndex < 0)
        {
            clampedIndex = 0;
        }
        if (options != null && options.Count > 0 && clampedIndex >= options.Count)
        {
            clampedIndex = options.Count - 1;
        }

        dropdown.value = clampedIndex;
        dropdown.RefreshShownValue();
    }
}
