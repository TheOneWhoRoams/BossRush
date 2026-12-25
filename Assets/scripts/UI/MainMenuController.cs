using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float CardWidth = 420f;
    private const float ButtonHeight = 56f;
    private const int TitleFontSize = 44;
    private const int SubtitleFontSize = 18;
    private const int ButtonFontSize = 22;
    private const int StatusFontSize = 16;

    [Header("Scene Navigation")]
    [SerializeField] private string playSceneName = "SampleScene";
    [SerializeField] private string createSceneName = "BossBuilder";

    private UnityEngine.UI.Text _statusText;
    private Font _uiFont;

    private void Awake()
    {
        _uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureEventSystem();
        BuildMenuCanvas();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void HandlePlayClicked()
    {
        if (string.IsNullOrEmpty(playSceneName) == true)
        {
            SetStatusMessage("Play scene name is not configured.");
            return;
        }

        SceneManager.LoadScene(playSceneName);
    }

    public void HandleCreateClicked()
    {
        if (string.IsNullOrEmpty(createSceneName) == true)
        {
            SetStatusMessage("Create scene name is not configured.");
            return;
        }

        SceneManager.LoadScene(createSceneName);
    }

    public void HandleLoadClicked()
    {
        SetStatusMessage("Load — coming soon.");
    }

    public void HandleExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetStatusMessage(string message)
    {
        if (_statusText != null)
        {
            _statusText.text = message;
        }
    }

    private void EnsureEventSystem()
    {
        EventSystem existingSystem = FindAnyObjectByType<EventSystem>();
        if (existingSystem != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildMenuCanvas()
    {
        GameObject canvasObject = new GameObject("MainMenuCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        UnityEngine.UI.CanvasScaler scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        RectTransform backdropRect = CreatePanel(
            "Backdrop",
            canvasObject.transform,
            new Color(0.07f, 0.08f, 0.11f, 1f)
        );
        StretchFull(backdropRect);

        RectTransform cardRect = CreateMenuCard(backdropRect);
        CreateTitleBlock(cardRect);
        CreateSpacer(cardRect, 12f);

        UnityEngine.UI.Button playButton = CreateMenuButton(
            "PlayButton",
            "Play",
            cardRect,
            new Color(0.76f, 0.22f, 0.20f, 1f),
            new Color(0.88f, 0.28f, 0.26f, 1f),
            new Color(0.58f, 0.15f, 0.14f, 1f)
        );
        playButton.onClick.AddListener(HandlePlayClicked);

        UnityEngine.UI.Button createButton = CreateMenuButton(
            "CreateButton",
            "Create",
            cardRect,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );
        createButton.onClick.AddListener(HandleCreateClicked);

        UnityEngine.UI.Button loadButton = CreateMenuButton(
            "LoadButton",
            "Load",
            cardRect,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );
        loadButton.onClick.AddListener(HandleLoadClicked);

        UnityEngine.UI.Button exitButton = CreateMenuButton(
            "ExitButton",
            "Exit",
            cardRect,
            new Color(0.14f, 0.16f, 0.21f, 1f),
            new Color(0.22f, 0.25f, 0.32f, 1f),
            new Color(0.10f, 0.12f, 0.16f, 1f)
        );
        exitButton.onClick.AddListener(HandleExitClicked);

        CreateSpacer(cardRect, 6f);
        _statusText = CreateLabel(
            "StatusText",
            "",
            cardRect,
            StatusFontSize,
            FontStyle.Normal,
            new Color(0.75f, 0.80f, 0.88f, 1f),
            26f
        );
    }

    private RectTransform CreateMenuCard(Transform parent)
    {
        RectTransform cardRect = CreatePanel(
            "MenuCard",
            parent,
            new Color(0.11f, 0.13f, 0.18f, 0.96f)
        );

        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(CardWidth, 0f);

        UnityEngine.UI.VerticalLayoutGroup layout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(32, 32, 36, 32);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        return cardRect;
    }

    private void CreateTitleBlock(Transform parent)
    {
        CreateLabel(
            "TitleText",
            "BOSSRUSH",
            parent,
            TitleFontSize,
            FontStyle.Bold,
            new Color(0.95f, 0.96f, 0.98f, 1f),
            56f
        );

        CreateLabel(
            "SubtitleText",
            "Boss Encounter Builder",
            parent,
            SubtitleFontSize,
            FontStyle.Normal,
            new Color(0.62f, 0.68f, 0.78f, 1f),
            26f
        );
    }

    private RectTransform CreatePanel(string objectName, Transform parent, Color backgroundColor)
    {
        GameObject panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        RectTransform rect = panelObject.AddComponent<RectTransform>();
        UnityEngine.UI.Image image = panelObject.AddComponent<UnityEngine.UI.Image>();
        image.color = backgroundColor;
        image.raycastTarget = false;

        return rect;
    }

    private UnityEngine.UI.Button CreateMenuButton(
        string objectName,
        string labelText,
        Transform parent,
        Color normalColor,
        Color highlightedColor,
        Color pressedColor)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);

        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement layoutElement = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        layoutElement.preferredHeight = ButtonHeight;
        layoutElement.minHeight = ButtonHeight;

        UnityEngine.UI.Image buttonImage = buttonObject.AddComponent<UnityEngine.UI.Image>();
        buttonImage.color = Color.white;
        buttonImage.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = buttonImage;

        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = pressedColor;
        colors.selectedColor = highlightedColor;
        colors.disabledColor = new Color(0.25f, 0.25f, 0.25f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        StretchFull(labelRect);

        UnityEngine.UI.Text textComponent = labelObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = labelText;
        textComponent.fontSize = ButtonFontSize;
        textComponent.fontStyle = FontStyle.Bold;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = new Color(0.95f, 0.96f, 0.98f, 1f);
        textComponent.raycastTarget = false;

        return button;
    }

    private UnityEngine.UI.Text CreateLabel(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        FontStyle fontStyle,
        Color textColor,
        float height)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        textObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement layoutElement = textObject.AddComponent<UnityEngine.UI.LayoutElement>();
        layoutElement.preferredHeight = height;
        layoutElement.minHeight = height;

        UnityEngine.UI.Text textComponent = textObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = content;
        textComponent.fontSize = fontSize;
        textComponent.fontStyle = fontStyle;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = textColor;
        textComponent.raycastTarget = false;

        return textComponent;
    }

    private void CreateSpacer(Transform parent, float height)
    {
        GameObject spacerObject = new GameObject("Spacer");
        spacerObject.transform.SetParent(parent, false);
        spacerObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement layoutElement = spacerObject.AddComponent<UnityEngine.UI.LayoutElement>();
        layoutElement.preferredHeight = height;
        layoutElement.minHeight = height;
    }

    private void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
