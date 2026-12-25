using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float CardWidth = 440f;
    private const float LoadPanelWidth = 640f;
    private const float LoadPanelHeight = 560f;
    private const float ButtonHeight = 56f;
    private const int TitleFontSize = 44;
    private const int SubtitleFontSize = 18;
    private const int ButtonFontSize = 22;
    private const int StatusFontSize = 15;

    [Header("Scene Navigation")]
    [SerializeField] private string playSceneName = "SampleScene";
    [SerializeField] private string createSceneName = "BossBuilder";

    private BossBlueprintStorage _storage;
    private Font _uiFont;
    private Texture2D _whiteTexture;
    private Sprite _whiteSprite;

    private UnityEngine.UI.Text _loadedRulesetText;
    private UnityEngine.UI.Image _loadedRulesetBackground;
    private UnityEngine.UI.Text _statusText;

    private GameObject _loadModalOverlay;
    private RectTransform _fileListContentRect;
    private UnityEngine.UI.Text _loadModalStatusText;
    private readonly List<BlueprintFileRowView> _activeFileRows = new List<BlueprintFileRowView>();
    private GameObject _emptyListMessageObject;

    private void Awake()
    {
        _storage = new BossBlueprintStorage();
        _uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateWhiteSprite();
        EnsureEventSystem();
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
        if (_loadModalOverlay != null && _loadModalOverlay.activeSelf == true)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
            {
                CloseLoadModal();
            }
        }
    }

    private void OnDestroy()
    {
        ClearFileListRows();

        if (_whiteSprite != null)
        {
            Destroy(_whiteSprite);
            _whiteSprite = null;
        }

        if (_whiteTexture != null)
        {
            Destroy(_whiteTexture);
            _whiteTexture = null;
        }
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

        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.ConsumePendingEditBlueprint();
        }

        SceneManager.LoadScene(createSceneName);
    }

    public void HandleLoadClicked()
    {
        OpenLoadModal();
    }

    public void HandleExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OpenLoadModal()
    {
        if (_loadModalOverlay == null)
        {
            return;
        }

        _loadModalOverlay.SetActive(true);
        PopulateSavedFilesList();
        SetLoadModalStatus("Select a .bossrush file to load, or click Edit to open it in the builder.");
    }

    private void CloseLoadModal()
    {
        if (_loadModalOverlay != null)
        {
            _loadModalOverlay.SetActive(false);
        }
    }

    private void HandleRefreshListClicked()
    {
        PopulateSavedFilesList();
        SetLoadModalStatus("Refreshed blueprint list.");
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
        SetLoadModalStatus("Opened folder: " + folderPath);
    }

    private void HandlePasteJsonClicked()
    {
        string clipboardText = GUIUtility.systemCopyBuffer;
        BossBlueprintData parsedBlueprint;
        string errorMessage;

        bool parsed = _storage.TryFromJson(clipboardText, out parsedBlueprint, out errorMessage);
        if (parsed == false)
        {
            SetLoadModalStatus("Clipboard error: " + errorMessage);
            return;
        }

        string displayName = parsedBlueprint.blueprintName;
        if (string.IsNullOrWhiteSpace(displayName) == true)
        {
            displayName = "Clipboard_JSON";
        }
        displayName = displayName + " (Clipboard)";

        BossSession session = BossSession.GetOrCreate();
        session.SetActiveBlueprint(parsedBlueprint, displayName);

        RefreshLoadedRulesetDisplay();
        CloseLoadModal();
        SetStatusMessage("Loaded " + displayName + " (" + parsedBlueprint.rules.Count.ToString() + " rule(s)).");
    }

    private void HandleUseDefaultClicked()
    {
        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.ClearActiveBlueprint();
        }

        RefreshLoadedRulesetDisplay();
        CloseLoadModal();
        SetStatusMessage("Reverted to default boss ruleset.");
    }

    private void HandleFileLoadSelected(string fileName)
    {
        BossBlueprintData loadedBlueprint;
        string errorMessage;

        bool loaded = _storage.TryLoadFromFile(fileName, out loadedBlueprint, out errorMessage);
        if (loaded == false)
        {
            SetLoadModalStatus(errorMessage);
            return;
        }

        BossSession session = BossSession.GetOrCreate();
        session.SetActiveBlueprint(loadedBlueprint, fileName);

        RefreshLoadedRulesetDisplay();
        CloseLoadModal();
        SetStatusMessage("Loaded " + fileName + " (" + loadedBlueprint.rules.Count.ToString() + " rule(s)).");
    }

    private void HandleFileEditSelected(string fileName)
    {
        BossBlueprintData loadedBlueprint;
        string errorMessage;

        bool loaded = _storage.TryLoadFromFile(fileName, out loadedBlueprint, out errorMessage);
        if (loaded == false)
        {
            SetLoadModalStatus(errorMessage);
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

    private void PopulateSavedFilesList()
    {
        ClearFileListRows();

        if (_fileListContentRect == null)
        {
            return;
        }

        List<string> fileNames = _storage.GetSavedBlueprintFileNames();

        if (fileNames.Count == 0)
        {
            _emptyListMessageObject = CreateLabel(
                "EmptyListLabel",
                "No .bossrush files found yet.\nCreate one in Boss Builder or copy files into Documents/BossRush.",
                _fileListContentRect,
                15,
                FontStyle.Italic,
                new Color(0.62f, 0.70f, 0.82f, 1f),
                60f
            ).gameObject;
            return;
        }

        for (int i = 0; i < fileNames.Count; i++)
        {
            string currentFileName = fileNames[i];
            GameObject rowObject = new GameObject("FileRow_" + i.ToString());
            rowObject.transform.SetParent(_fileListContentRect, false);

            BlueprintFileRowView rowView = rowObject.AddComponent<BlueprintFileRowView>();
            rowView.Initialize(currentFileName, _uiFont, _whiteSprite);
            rowView.OnLoadClicked += HandleFileLoadSelected;
            rowView.OnEditClicked += HandleFileEditSelected;

            _activeFileRows.Add(rowView);
        }
    }

    private void ClearFileListRows()
    {
        for (int i = 0; i < _activeFileRows.Count; i++)
        {
            BlueprintFileRowView row = _activeFileRows[i];
            if (row != null)
            {
                row.OnLoadClicked -= HandleFileLoadSelected;
                row.OnEditClicked -= HandleFileEditSelected;
                Destroy(row.gameObject);
            }
        }

        _activeFileRows.Clear();

        if (_emptyListMessageObject != null)
        {
            Destroy(_emptyListMessageObject);
            _emptyListMessageObject = null;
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
            _loadedRulesetText.text = "Loaded: Default (Tree_VerticalSlice)";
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

    private void SetLoadModalStatus(string message)
    {
        if (_loadModalStatusText != null)
        {
            _loadModalStatusText.text = message;
        }
    }

    private void CreateWhiteSprite()
    {
        _whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[] { Color.white, Color.white, Color.white, Color.white };
        _whiteTexture.SetPixels(pixels);
        _whiteTexture.Apply();

        _whiteSprite = Sprite.Create(
            _whiteTexture,
            new Rect(0f, 0f, 2f, 2f),
            new Vector2(0.5f, 0.5f)
        );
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
            new Color(0.07f, 0.08f, 0.11f, 1f),
            false
        );
        StretchFull(backdropRect);

        RectTransform cardRect = CreateMenuCard(backdropRect);
        CreateTitleBlock(cardRect);
        CreateSpacer(cardRect, 12f);

        UnityEngine.UI.Button playButton = CreateMenuButton(
            "PlayButton",
            "Play",
            cardRect,
            ButtonHeight,
            ButtonFontSize,
            new Color(0.76f, 0.22f, 0.20f, 1f),
            new Color(0.88f, 0.28f, 0.26f, 1f),
            new Color(0.58f, 0.15f, 0.14f, 1f)
        );
        playButton.onClick.AddListener(HandlePlayClicked);

        BuildLoadedRulesetIndicator(cardRect);
        CreateSpacer(cardRect, 14f);

        UnityEngine.UI.Button createButton = CreateMenuButton(
            "CreateButton",
            "Create",
            cardRect,
            ButtonHeight,
            ButtonFontSize,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );
        createButton.onClick.AddListener(HandleCreateClicked);

        UnityEngine.UI.Button loadButton = CreateMenuButton(
            "LoadButton",
            "Load",
            cardRect,
            ButtonHeight,
            ButtonFontSize,
            new Color(0.18f, 0.22f, 0.29f, 1f),
            new Color(0.25f, 0.30f, 0.39f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f)
        );
        loadButton.onClick.AddListener(HandleLoadClicked);

        UnityEngine.UI.Button exitButton = CreateMenuButton(
            "ExitButton",
            "Exit",
            cardRect,
            ButtonHeight,
            ButtonFontSize,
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

        BuildLoadModal(canvasObject.transform);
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
        _loadedRulesetBackground.sprite = _whiteSprite;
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
        _loadedRulesetText.font = _uiFont;
        _loadedRulesetText.text = "Loaded: Default (Tree_VerticalSlice)";
        _loadedRulesetText.fontSize = 15;
        _loadedRulesetText.fontStyle = FontStyle.Bold;
        _loadedRulesetText.alignment = TextAnchor.MiddleCenter;
        _loadedRulesetText.color = new Color(0.68f, 0.74f, 0.84f, 1f);
        _loadedRulesetText.raycastTarget = false;
    }

    private void BuildLoadModal(Transform canvasTransform)
    {
        RectTransform overlayRect = CreatePanel(
            "LoadModalOverlay",
            canvasTransform,
            new Color(0.02f, 0.03f, 0.06f, 0.78f),
            true
        );
        StretchFull(overlayRect);
        _loadModalOverlay = overlayRect.gameObject;

        RectTransform modalRect = CreatePanel(
            "LoadModalPanel",
            overlayRect,
            new Color(0.10f, 0.13f, 0.19f, 0.98f),
            true
        );
        modalRect.anchorMin = new Vector2(0.5f, 0.5f);
        modalRect.anchorMax = new Vector2(0.5f, 0.5f);
        modalRect.pivot = new Vector2(0.5f, 0.5f);
        modalRect.anchoredPosition = Vector2.zero;
        modalRect.sizeDelta = new Vector2(LoadPanelWidth, LoadPanelHeight);

        UnityEngine.UI.Outline modalOutline = modalRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
        modalOutline.effectColor = new Color(0.28f, 0.52f, 0.82f, 0.7f);
        modalOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup modalLayout = modalRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        modalLayout.padding = new RectOffset(22, 22, 20, 20);
        modalLayout.spacing = 12f;
        modalLayout.childControlWidth = true;
        modalLayout.childControlHeight = true;
        modalLayout.childForceExpandWidth = true;
        modalLayout.childForceExpandHeight = false;

        // Modal Header
        GameObject headerRow = CreateHorizontalRow("ModalHeader", modalRect, 36f, 10f);
        UnityEngine.UI.Text modalTitle = CreateFlexibleLabel(
            "ModalTitle",
            "Load Boss Blueprint",
            headerRow.transform,
            24,
            FontStyle.Bold,
            new Color(0.95f, 0.97f, 1f, 1f),
            TextAnchor.MiddleLeft
        );
        modalTitle.raycastTarget = false;

        UnityEngine.UI.Button closeXButton = CreateCompactButton(
            "CloseModalXButton",
            "X",
            headerRow.transform,
            36f,
            new Color(0.45f, 0.17f, 0.17f, 1f),
            new Color(0.65f, 0.22f, 0.22f, 1f)
        );
        closeXButton.onClick.AddListener(CloseLoadModal);

        // Folder Bar
        GameObject folderRow = CreateHorizontalRow("FolderRow", modalRect, 34f, 8f);
        string folderPath = _storage.GetBlueprintsDirectory();
        CreateFlexibleLabel(
            "FolderPathLabel",
            "Folder: " + folderPath,
            folderRow.transform,
            13,
            FontStyle.Normal,
            new Color(0.65f, 0.76f, 0.90f, 1f),
            TextAnchor.MiddleLeft
        );

        UnityEngine.UI.Button openFolderButton = CreateCompactButton(
            "OpenFolderButton",
            "Open Folder",
            folderRow.transform,
            106f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.35f, 0.49f, 1f)
        );
        openFolderButton.onClick.AddListener(HandleOpenFolderClicked);

        UnityEngine.UI.Button refreshButton = CreateCompactButton(
            "RefreshButton",
            "Refresh",
            folderRow.transform,
            82f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.35f, 0.49f, 1f)
        );
        refreshButton.onClick.AddListener(HandleRefreshListClicked);

        // Scrollable File List
        BuildFileScrollView(modalRect);

        // Modal Status
        _loadModalStatusText = CreateLabel(
            "LoadModalStatus",
            "",
            modalRect,
            14,
            FontStyle.Normal,
            new Color(0.75f, 0.83f, 0.94f, 1f),
            24f
        );

        // Modal Footer Actions
        GameObject footerRow = CreateHorizontalRow("ModalFooter", modalRect, 40f, 10f);

        UnityEngine.UI.Button pasteJsonButton = CreateCompactButton(
            "PasteJsonButton",
            "Paste JSON",
            footerRow.transform,
            125f,
            new Color(0.18f, 0.34f, 0.52f, 1f),
            new Color(0.24f, 0.46f, 0.68f, 1f)
        );
        pasteJsonButton.onClick.AddListener(HandlePasteJsonClicked);

        UnityEngine.UI.Button useDefaultButton = CreateCompactButton(
            "UseDefaultButton",
            "Use Default",
            footerRow.transform,
            125f,
            new Color(0.22f, 0.24f, 0.30f, 1f),
            new Color(0.32f, 0.35f, 0.43f, 1f)
        );
        useDefaultButton.onClick.AddListener(HandleUseDefaultClicked);

        GameObject footerSpacer = new GameObject("FooterSpacer");
        footerSpacer.transform.SetParent(footerRow.transform, false);
        footerSpacer.AddComponent<RectTransform>();
        UnityEngine.UI.LayoutElement spacerElement = footerSpacer.AddComponent<UnityEngine.UI.LayoutElement>();
        spacerElement.flexibleWidth = 1f;

        UnityEngine.UI.Button closeButton = CreateCompactButton(
            "CloseModalButton",
            "Close",
            footerRow.transform,
            100f,
            new Color(0.18f, 0.21f, 0.27f, 1f),
            new Color(0.26f, 0.30f, 0.39f, 1f)
        );
        closeButton.onClick.AddListener(CloseLoadModal);

        _loadModalOverlay.SetActive(false);
    }

    private void BuildFileScrollView(Transform parent)
    {
        GameObject scrollObject = new GameObject("FileListScrollView");
        scrollObject.transform.SetParent(parent, false);
        scrollObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement scrollElement = scrollObject.AddComponent<UnityEngine.UI.LayoutElement>();
        scrollElement.flexibleHeight = 1f;
        scrollElement.minHeight = 260f;

        UnityEngine.UI.Image scrollBg = scrollObject.AddComponent<UnityEngine.UI.Image>();
        scrollBg.sprite = _whiteSprite;
        scrollBg.color = new Color(0.06f, 0.08f, 0.13f, 1f);
        scrollBg.raycastTarget = true;

        UnityEngine.UI.ScrollRect scrollRect = scrollObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 28f;

        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(scrollObject.transform, false);
        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        StretchFull(viewportRect);
        viewportObject.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);
        _fileListContentRect = contentObject.AddComponent<RectTransform>();
        _fileListContentRect.anchorMin = new Vector2(0f, 1f);
        _fileListContentRect.anchorMax = new Vector2(1f, 1f);
        _fileListContentRect.pivot = new Vector2(0.5f, 1f);
        _fileListContentRect.anchoredPosition = Vector2.zero;
        _fileListContentRect.sizeDelta = Vector2.zero;

        UnityEngine.UI.VerticalLayoutGroup contentLayout = contentObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(10, 10, 10, 10);
        contentLayout.spacing = 8f;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter contentFitter = contentObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        contentFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewportRect;
        scrollRect.content = _fileListContentRect;
    }

    private RectTransform CreateMenuCard(Transform parent)
    {
        RectTransform cardRect = CreatePanel(
            "MenuCard",
            parent,
            new Color(0.11f, 0.13f, 0.18f, 0.96f),
            false
        );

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

    private RectTransform CreatePanel(string objectName, Transform parent, Color backgroundColor, bool raycastTarget)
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

    private GameObject CreateHorizontalRow(string objectName, Transform parent, float height, float spacing)
    {
        GameObject rowObject = new GameObject(objectName);
        rowObject.transform.SetParent(parent, false);
        rowObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = rowObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;

        UnityEngine.UI.HorizontalLayoutGroup layout = rowObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;

        return rowObject;
    }

    private UnityEngine.UI.Button CreateMenuButton(
        string objectName,
        string labelText,
        Transform parent,
        float height,
        int fontSize,
        Color normalColor,
        Color highlightedColor,
        Color pressedColor)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);

        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement layoutElement = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        layoutElement.preferredHeight = height;
        layoutElement.minHeight = height;

        UnityEngine.UI.Image buttonImage = buttonObject.AddComponent<UnityEngine.UI.Image>();
        buttonImage.sprite = _whiteSprite;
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
        textComponent.fontSize = fontSize;
        textComponent.fontStyle = FontStyle.Bold;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = new Color(0.95f, 0.96f, 0.98f, 1f);
        textComponent.raycastTarget = false;

        return button;
    }

    private UnityEngine.UI.Button CreateCompactButton(
        string objectName,
        string labelText,
        Transform parent,
        float width,
        Color normalColor,
        Color highlightedColor)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);
        buttonObject.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement element = buttonObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredWidth = width;
        element.minWidth = width;

        UnityEngine.UI.Image image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = _whiteSprite;
        image.color = Color.white;
        image.raycastTarget = true;

        UnityEngine.UI.Button button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;

        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = normalColor * 0.8f;
        colors.selectedColor = highlightedColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        StretchFull(labelRect);

        UnityEngine.UI.Text textComponent = labelObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = labelText;
        textComponent.fontSize = 14;
        textComponent.fontStyle = FontStyle.Bold;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = new Color(0.95f, 0.97f, 1f, 1f);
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

    private UnityEngine.UI.Text CreateFlexibleLabel(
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

        UnityEngine.UI.Text textComponent = textObject.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = _uiFont;
        textComponent.text = content;
        textComponent.fontSize = fontSize;
        textComponent.fontStyle = fontStyle;
        textComponent.alignment = alignment;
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
