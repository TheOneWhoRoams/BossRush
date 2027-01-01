using System;
using UnityEngine;

public class BlueprintFileRowView : MonoBehaviour
{
    private string _fileName = "";

    public event Action<string> OnLoadClicked;
    public event Action<string> OnEditClicked;

    public void Initialize(
        string fileName,
        Font uiFont,
        Sprite whiteSprite)
    {
        _fileName = fileName;

        RectTransform rowRect = GetComponent<RectTransform>();
        if (rowRect == null)
        {
            rowRect = gameObject.AddComponent<RectTransform>();
        }

        UnityEngine.UI.LayoutElement rowElement = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        rowElement.preferredHeight = 42f;
        rowElement.minHeight = 42f;

        UnityEngine.UI.HorizontalLayoutGroup rowLayout = gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        rowLayout.spacing = 8f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = true;

        UnityEngine.UI.Button loadButton = CreateRowButton(
            "LoadFileButton",
            _fileName,
            transform,
            0f,
            1f,
            TextAnchor.MiddleLeft,
            new Color(0.16f, 0.21f, 0.30f, 1f),
            new Color(0.24f, 0.33f, 0.48f, 1f),
            uiFont,
            whiteSprite
        );
        loadButton.onClick.AddListener(HandleLoadButtonClicked);

        UnityEngine.UI.Button editButton = CreateRowButton(
            "EditFileButton",
            "Edit",
            transform,
            74f,
            0f,
            TextAnchor.MiddleCenter,
            new Color(0.18f, 0.36f, 0.56f, 1f),
            new Color(0.25f, 0.48f, 0.72f, 1f),
            uiFont,
            whiteSprite
        );
        editButton.onClick.AddListener(HandleEditButtonClicked);
    }

    private void HandleLoadButtonClicked()
    {
        if (OnLoadClicked != null)
        {
            OnLoadClicked.Invoke(_fileName);
        }
    }

    private void HandleEditButtonClicked()
    {
        if (OnEditClicked != null)
        {
            OnEditClicked.Invoke(_fileName);
        }
    }

    private UnityEngine.UI.Button CreateRowButton(
        string objectName,
        string label,
        Transform parent,
        float preferredWidth,
        float flexibleWidth,
        TextAnchor textAlignment,
        Color normalColor,
        Color hoverColor,
        Font uiFont,
        Sprite whiteSprite)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);
        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        if (preferredWidth > 0f)
        {
            element.preferredWidth = preferredWidth;
            element.minWidth = preferredWidth;
        }
        if (flexibleWidth > 0f)
        {
            element.flexibleWidth = flexibleWidth;
        }

        UnityEngine.UI.Image image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = whiteSprite;
        image.color = Color.white;
        image.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        buttonObject.AddComponent<UiButtonHoverSound>();

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 0f);
        labelRect.offsetMax = new Vector2(-12f, 0f);

        UnityEngine.UI.Text textComponent = labelObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = uiFont;
        textComponent.text = label;
        textComponent.fontSize = 16;
        textComponent.color = UiSkinService.WarmBoneText;
        textComponent.alignment = textAlignment;
        textComponent.supportRichText = false;
        textComponent.raycastTarget = false;

        bool appliedBark = UiSkinService.ApplyBarkButtonSkin(button, image, textComponent, UiButtonSkinVariant.StandardBark);
        if (appliedBark == false)
        {
            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = normalColor * 0.8f;
            colors.selectedColor = hoverColor;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            UiSkinService.ApplyBodyFontForStyle(textComponent, FontStyle.Bold);
        }

        return button;
    }
}
