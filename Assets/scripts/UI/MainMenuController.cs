using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float CardWidth = 440f;
    private const float ButtonHeight = 56f;
    private const int TitleFontSize = 44;
    private const int SubtitleFontSize = 18;
    private const int ButtonFontSize = 22;
    private const int StatusFontSize = 15;

    [Header("Scene Navigation")]
    [SerializeField] private string playSceneName = "SampleScene";
    [SerializeField] private string createSceneName = "BossBuilder";

    private BossBlueprintStorage _storage;
    private BlueprintTextures _textures;
    private ProceduralUiFactory _ui;
    private MainMenuLoadModal _loadModal;

    private UnityEngine.UI.Text _loadedRulesetText;
    private UnityEngine.UI.Image _loadedRulesetBackground;
    private UnityEngine.UI.Text _statusText;

    private void Awake()
    {
        _storage = new BossBlueprintStorage();
        Font uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        _textures = new BlueprintTextures();
        _textures.InitializeWhiteSpriteOnly();

        _ui = new ProceduralUiFactory(uiFont, _textures.WhiteSprite);
        ProceduralUiFactory.EnsureEventSystem();

        BuildMenuCanvas();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshLoadedRulesetDisplay();
    }

    private void Update()
    {
        if (_loadModal != null && _loadModal.IsOpen == true)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
            {
                _loadModal.Close();
            }
        }
    }

    private void OnDestroy()
    {
        if (_loadModal != null)
        {
            _loadModal.OnFileLoadSelected -= HandleFileLoadSelected;
            _loadModal.OnFileEditSelected -= HandleFileEditSelected;
            _loadModal.OnOpenFolderClicked -= HandleOpenFolderClicked;
            _loadModal.OnRefreshClicked -= HandleRefreshListClicked;
            _loadModal.OnPasteJsonClicked -= HandlePasteJsonClicked;
            _loadModal.OnUseDefaultClicked -= HandleUseDefaultClicked;
            _loadModal.Dispose();
            _loadModal = null;
        }

        if (_textures != null)
        {
            _textures.Dispose();
            _textures = null;
        }
    }

    public void HandlePlayClicked()
    {
        if (string.IsNullOrEmpty(playSceneName) == true)
        {
            SetStatusMessage("Play scene name is not configured.");
            return;
        }

        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.SetTutorialMode(false);
        }

        SceneManager.LoadScene(playSceneName);
    }

    public void HandleTutorialClicked()
    {
        if (string.IsNullOrEmpty(playSceneName) == true)
        {
            SetStatusMessage("Play scene name is not configured.");
            return;
        }

        BossSession session = BossSession.GetOrCreate();
        session.SetTutorialMode(true);
        SceneManager.LoadScene(playSceneName);
    }

    public void HandleCreateClicked()
    {
        if (string.IsNullOrEmpty(createSceneName) == true)
        {
            SetStatusMessage("Create scene name is not configured.");
            return;
        }

        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.ConsumePendingEditBlueprint();
        }

        SceneManager.LoadScene(createSceneName);
    }

    public void HandleLoadClicked()
    {
        if (_loadModal != null)
        {
            _loadModal.Open();
        }
    }

    public void HandleExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void HandleRefreshListClicked()
    {
        if (_loadModal != null)
        {
            _loadModal.PopulateSavedFilesList();
            _loadModal.SetStatus("Refreshed the saved boss list.");
        }
    }

    private void HandleOpenFolderClicked()
    {
        string folderPath = _storage.GetBlueprintsDirectory();
        if (Directory.Exists(folderPath) == false)
        {
            Directory.CreateDirectory(folderPath);
        }

        string normalizedPath = folderPath.Replace('\\', '/');
        Application.OpenURL("file:///" + normalizedPath);

        if (_loadModal != null)
        {
            _loadModal.SetStatus("Opened folder: " + folderPath);
        }
    }

    private void HandlePasteJsonClicked()
    {
        string clipboardText = GUIUtility.systemCopyBuffer;
        BossBlueprintData parsedBlueprint;
        string errorMessage;

        bool parsed = _storage.TryFromJson(clipboardText, out parsedBlueprint, out errorMessage);
        if (parsed == false)
        {
            if (_loadModal != null)
            {
                _loadModal.SetStatus("Clipboard error: " + errorMessage);
            }
            return;
        }

        string displayName = parsedBlueprint.blueprintName;
        if (string.IsNullOrWhiteSpace(displayName) == true)
        {
            displayName = "Shared Boss";
        }
        displayName = displayName + " (From Clipboard)";

        BossSession session = BossSession.GetOrCreate();
        session.SetActiveBlueprint(parsedBlueprint, displayName);

        RefreshLoadedRulesetDisplay();
        if (_loadModal != null)
        {
            _loadModal.Close();
        }
        SetStatusMessage("Loaded " + displayName + " (" + FormatRuleCount(parsedBlueprint.rules.Count) + ").");
    }

    private void HandleUseDefaultClicked()
    {
        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.ClearActiveBlueprint();
        }

        RefreshLoadedRulesetDisplay();
        if (_loadModal != null)
        {
            _loadModal.Close();
        }
        SetStatusMessage("Switched back to the default boss.");
    }

    private void HandleFileLoadSelected(string fileName)
    {
        BossBlueprintData loadedBlueprint;
        string errorMessage;

        bool loaded = _storage.TryLoadFromFile(fileName, out loadedBlueprint, out errorMessage);
        if (loaded == false)
        {
            if (_loadModal != null)
            {
                _loadModal.SetStatus(errorMessage);
            }
            return;
        }

        BossSession session = BossSession.GetOrCreate();
        session.SetActiveBlueprint(loadedBlueprint, fileName);

        RefreshLoadedRulesetDisplay();
        if (_loadModal != null)
        {
            _loadModal.Close();
        }
        SetStatusMessage("Loaded " + fileName + " (" + FormatRuleCount(loadedBlueprint.rules.Count) + ").");
    }

    private void HandleFileEditSelected(string fileName)
    {
        BossBlueprintData loadedBlueprint;
        string errorMessage;

        bool loaded = _storage.TryLoadFromFile(fileName, out loadedBlueprint, out errorMessage);
        if (loaded == false)
        {
            if (_loadModal != null)
            {
                _loadModal.SetStatus(errorMessage);
            }
            return;
        }

        BossSession session = BossSession.GetOrCreate();
        session.SetActiveBlueprint(loadedBlueprint, fileName);
        session.RequestEditActiveInBuilder();

        if (string.IsNullOrEmpty(createSceneName) == false)
        {
            SceneManager.LoadScene(createSceneName);
        }
    }

    private void RefreshLoadedRulesetDisplay()
    {
        if (_loadedRulesetText == null)
        {
            return;
        }

        BossSession session = BossSession.Instance;
        if (session != null && session.HasCustomBlueprint == true)
        {
            string displayFile = session.ActiveFileName;
            if (string.IsNullOrWhiteSpace(displayFile) == true)
            {
                displayFile = "Custom Blueprint";
            }

            _loadedRulesetText.text = "Loaded: " + displayFile;
            _loadedRulesetText.color = new Color(0.55f, 0.90f, 0.72f, 1f);

            if (_loadedRulesetBackground != null)
            {
                _loadedRulesetBackground.color = new Color(0.10f, 0.21f, 0.19f, 0.95f);
            }
        }
        else
        {
            _loadedRulesetText.text = "Loaded: Default (Corrupted Tree)";
            _loadedRulesetText.color = new Color(0.68f, 0.74f, 0.84f, 1f);

            if (_loadedRulesetBackground != null)
            {
                _loadedRulesetBackground.color = new Color(0.14f, 0.17f, 0.23f, 0.90f);
            }
        }
    }

    private void SetStatusMessage(string message)
    {
        if (_statusText != null)
        {
            _statusText.text = message;
        }
    }

    private string FormatRuleCount(int count)
    {
        if (count == 1)
        {
            return "1 rule";
        }

        return count.ToString() + " rules";
    }

    private void BuildMenuCanvas()
    {
        GameObject canvasObject = _ui.CreateOverlayCanvas("MainMenuCanvas", transform, ReferenceWidth, ReferenceHeight);

        RectTransform backdropRect = _ui.CreatePanel("Backdrop", canvasObject.transform, new Color(0.07f, 0.08f, 0.11f, 1f), false);
        ProceduralUiFactory.StretchFull(backdropRect);

        RectTransform cardRect = CreateMenuCard(backdropRect);
        CreateTitleBlock(cardRect);
        _ui.CreateVerticalSpacer(cardRect, 12f);

        UnityEngine.UI.Button playButton = CreateMenuButton(
            "PlayButton",
            "Play",
            cardRect,
            new Color(0.76f, 0.22f, 0.20f, 1f),
            new Color(0.88f, 0.28f, 0.26f, 1f),
            new Color(0.58f, 0.15f, 0.14f, 1f)
        );
        playButton.onClick.AddListener(HandlePlayClicked);

        BuildLoadedRulesetIndicator(cardRect);
        _ui.CreateVerticalSpacer(cardRect, 14f);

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

        UnityEngine.UI.Button tutorialButton = CreateMenuButton(
            "TutorialButton",
            "Tutorial",
            cardRect,
            new Color(0.14f, 0.34f, 0.44f, 1f),
            new Color(0.20f, 0.46f, 0.58f, 1f),
            new Color(0.10f, 0.25f, 0.33f, 1f)
        );
        tutorialButton.onClick.AddListener(HandleTutorialClicked);

        UnityEngine.UI.Button exitButton = CreateMenuButton(
            "ExitButton",
            "Exit",
            cardRect,
            new Color(0.14f, 0.16f, 0.21f, 1f),
            new Color(0.22f, 0.25f, 0.32f, 1f),
            new Color(0.10f, 0.12f, 0.16f, 1f)
        );
        exitButton.onClick.AddListener(HandleExitClicked);

        _ui.CreateVerticalSpacer(cardRect, 6f);
        _statusText = _ui.CreateHeightLabel(
            "StatusText",
            "",
            cardRect,
            StatusFontSize,
            FontStyle.Normal,
            new Color(0.75f, 0.80f, 0.88f, 1f),
            26f,
            TextAnchor.MiddleCenter
        );

        _loadModal = new MainMenuLoadModal(_ui, _storage);
        _loadModal.Build(canvasObject.transform);
        _loadModal.OnFileLoadSelected += HandleFileLoadSelected;
        _loadModal.OnFileEditSelected += HandleFileEditSelected;
        _loadModal.OnOpenFolderClicked += HandleOpenFolderClicked;
        _loadModal.OnRefreshClicked += HandleRefreshListClicked;
        _loadModal.OnPasteJsonClicked += HandlePasteJsonClicked;
        _loadModal.OnUseDefaultClicked += HandleUseDefaultClicked;
    }

    private RectTransform CreateMenuCard(Transform parent)
    {
        RectTransform cardRect = _ui.CreatePanel("MenuCard", parent, new Color(0.11f, 0.13f, 0.18f, 0.96f), false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(CardWidth, 0f);

        UnityEngine.UI.VerticalLayoutGroup layout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(32, 32, 36, 32);
        layout.spacing = 12f;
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
        _ui.CreateHeightLabel(
            "TitleText",
            "BOSSRUSH",
            parent,
            TitleFontSize,
            FontStyle.Bold,
            new Color(0.95f, 0.96f, 0.98f, 1f),
            56f,
            TextAnchor.MiddleCenter
        );

        _ui.CreateHeightLabel(
            "SubtitleText",
            "Boss Encounter Builder",
            parent,
            SubtitleFontSize,
            FontStyle.Normal,
            new Color(0.62f, 0.68f, 0.78f, 1f),
            26f,
            TextAnchor.MiddleCenter
        );
    }

    private void BuildLoadedRulesetIndicator(Transform parent)
    {
        GameObject indicatorObject = new GameObject("LoadedRulesetIndicator");
        indicatorObject.transform.SetParent(parent, false);
        indicatorObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = indicatorObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = 36f;
        element.minHeight = 36f;

        _loadedRulesetBackground = indicatorObject.AddComponent<UnityEngine.UI.Image>();
        _loadedRulesetBackground.sprite = _textures.WhiteSprite;
        _loadedRulesetBackground.color = new Color(0.14f, 0.17f, 0.23f, 0.90f);
        _loadedRulesetBackground.raycastTarget = false;

        GameObject textObject = new GameObject("LoadedRulesetText");
        textObject.transform.SetParent(indicatorObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 0f);
        textRect.offsetMax = new Vector2(-12f, 0f);

        _loadedRulesetText = textObject.AddComponent<UnityEngine.UI.Text>();
        _loadedRulesetText.font = _ui.UiFont;
        _loadedRulesetText.text = "Loaded: Default (Corrupted Tree)";
        _loadedRulesetText.fontSize = 15;
        _loadedRulesetText.fontStyle = FontStyle.Bold;
        _loadedRulesetText.alignment = TextAnchor.MiddleCenter;
        _loadedRulesetText.color = new Color(0.68f, 0.74f, 0.84f, 1f);
        _loadedRulesetText.raycastTarget = false;
    }

    private UnityEngine.UI.Button CreateMenuButton(
        string objectName,
        string labelText,
        Transform parent,
        Color normalColor,
        Color highlightedColor,
        Color pressedColor)
    {
        return _ui.CreateButton(
            objectName,
            labelText,
            parent,
            0f,
            ButtonHeight,
            ButtonFontSize,
            new Color(0.95f, 0.96f, 0.98f, 1f),
            normalColor,
            highlightedColor,
            pressedColor,
            true
        );
    }
}
