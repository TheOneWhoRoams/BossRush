using UnityEngine;

public static class MainMenuShardButtonBuilder
{
    public static RectTransform CreateRowSlot(string slotName, Transform parent, float height)
    {
        GameObject slotObject = new GameObject(slotName);
        slotObject.transform.SetParent(parent, false);
        RectTransform slotRect = slotObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = slotObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;

        return slotRect;
    }

    public static void CenterRect(RectTransform rect, float width, float height, float offsetX)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(offsetX, 0f);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static UnityEngine.UI.Button CreateStandaloneShardButton(
        ProceduralUiFactory ui,
        string objectName,
        string labelText,
        Transform cardParent,
        float width,
        float height,
        float offsetX,
        float labelOffsetX,
        int fontSize,
        MenuIrregularButtonSkin irregularSkin,
        Color fallbackNormal,
        Color fallbackHover,
        Color fallbackPressed)
    {
        RectTransform rowSlot = CreateRowSlot(objectName + "Slot", cardParent, height);
        return CreateButtonInSlot(
            ui,
            objectName,
            labelText,
            rowSlot,
            width,
            height,
            offsetX,
            labelOffsetX,
            fontSize,
            irregularSkin,
            fallbackNormal,
            fallbackHover,
            fallbackPressed
        );
    }

    public static UnityEngine.UI.Button CreateButtonInSlot(
        ProceduralUiFactory ui,
        string objectName,
        string labelText,
        Transform slotParent,
        float width,
        float height,
        float offsetX,
        float labelOffsetX,
        int fontSize,
        MenuIrregularButtonSkin irregularSkin,
        Color fallbackNormal,
        Color fallbackHover,
        Color fallbackPressed)
    {
        if (irregularSkin == null || irregularSkin.IsValid == false)
        {
            UnityEngine.UI.Button fallbackButton = ui.CreateButton(
                objectName,
                labelText,
                slotParent,
                width,
                height,
                fontSize,
                UiSkinService.WarmBoneText,
                fallbackNormal,
                fallbackHover,
                fallbackPressed,
                true
            );
            RectTransform fallbackRect = fallbackButton.GetComponent<RectTransform>();
            CenterRect(fallbackRect, width, height, offsetX);
            return fallbackButton;
        }

        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(slotParent, false);
        RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
        CenterRect(buttonRect, width, height, offsetX);

        UnityEngine.UI.Image image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = irregularSkin.NormalSprite;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = false;
        image.color = Color.white;
        image.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;

        UnityEngine.UI.SpriteState spriteState = new UnityEngine.UI.SpriteState();
        if (irregularSkin.HoverSprite != null)
        {
            spriteState.highlightedSprite = irregularSkin.HoverSprite;
            spriteState.selectedSprite = irregularSkin.HoverSprite;
        }
        if (irregularSkin.PressedSprite != null)
        {
            spriteState.pressedSprite = irregularSkin.PressedSprite;
        }
        spriteState.disabledSprite = irregularSkin.NormalSprite;
        button.spriteState = spriteState;

        buttonObject.AddComponent<UiButtonHoverSound>();

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(18f + labelOffsetX, 2f);
        labelRect.offsetMax = new Vector2(-18f + labelOffsetX, -2f);

        UnityEngine.UI.Text textComponent = labelObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.text = labelText;
        textComponent.fontSize = fontSize;
        textComponent.font = UiSkinService.GetBodyBoldFont();
        textComponent.fontStyle = FontStyle.Normal;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = UiSkinService.WarmBoneText;
        textComponent.raycastTarget = false;
        UiSkinService.EnsureTextOutline(labelObject, new Color(0.03f, 0.015f, 0.015f, 0.85f), 1.2f);
        UiSkinService.EnsureTextShadow(labelObject, new Color(0.01f, 0.005f, 0.005f, 0.96f), new Vector2(1.8f, -1.8f));

        return button;
    }

    public static void UpdateShardButtonStyle(
        UnityEngine.UI.Button button,
        float width,
        float height,
        float offsetX,
        int fontSize,
        MenuIrregularButtonSkin skin)
    {
        if (button == null)
        {
            return;
        }

        RectTransform buttonRect = button.GetComponent<RectTransform>();
        CenterRect(buttonRect, width, height, offsetX);

        if (button.transform.parent != null)
        {
            UnityEngine.UI.LayoutElement slotElement = button.transform.parent.GetComponent<UnityEngine.UI.LayoutElement>();
            if (slotElement != null)
            {
                slotElement.preferredHeight = height;
                slotElement.minHeight = height;
            }
        }

        UnityEngine.UI.Text labelText = button.GetComponentInChildren<UnityEngine.UI.Text>();
        if (labelText != null && labelText.fontSize != fontSize)
        {
            labelText.fontSize = fontSize;
        }

        if (skin == null || skin.IsValid == false)
        {
            return;
        }

        UnityEngine.UI.Image img = button.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            img.sprite = skin.NormalSprite;
        }

        UnityEngine.UI.SpriteState state = button.spriteState;
        if (skin.HoverSprite != null)
        {
            state.highlightedSprite = skin.HoverSprite;
            state.selectedSprite = skin.HoverSprite;
        }
        if (skin.PressedSprite != null)
        {
            state.pressedSprite = skin.PressedSprite;
        }
        state.disabledSprite = skin.NormalSprite;
        button.spriteState = state;
    }
}
