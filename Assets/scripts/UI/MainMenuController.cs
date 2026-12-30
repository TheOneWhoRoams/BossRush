using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene Navigation")]
    [SerializeField] private string playSceneName = "SampleScene";
    [SerializeField] private string createSceneName = "BossBuilder";

    private BossBlueprintStorage _storage;
    private BlueprintTextures _textures;
    private ProceduralUiFactory _ui;
    private MainMenuViewRefs _viewRefs;
    private MainMenuLoadModal _loadModal;
    private GameSettingsModalView _settingsModal;
    private MainMenuCreditsModal _creditsModal;
    private MainMenuDioramaController _dioramaController;

    public GameSettingsModalView SettingsModal { get { return _settingsModal; } }
    public MainMenuCreditsModal CreditsModal { get { return _creditsModal; } }
    public MainMenuDioramaController DioramaController { get { return _dioramaController; } }

    private void Awake()
    {
        _storage = new BossBlueprintStorage();
        Font uiFont = UiSkinService.GetBodyFont();

        _textures = new BlueprintTextures();
        _textures.InitializeWhiteSpriteOnly();

        _ui = new ProceduralUiFactory(uiFont, _textures.WhiteSprite);
        ProceduralUiFactory.EnsureEventSystem();

        BuildMenuCanvas();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettingsService.ApplyAllSavedSettings(null);
        RefreshLoadedRulesetDisplay();
    }

    private void Update()
    {
        bool anyModalOpen = (_creditsModal != null && _creditsModal.IsOpen == true) || (_settingsModal != null && _settingsModal.IsOpen == true) || (_loadModal != null && _loadModal.IsOpen == true);
        if (_viewRefs != null) { _viewRefs.SetMenuCardVisible(anyModalOpen == false); }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
        {
            if (_creditsModal != null && _creditsModal.IsOpen == true) { _creditsModal.Close(); return; }
            if (_settingsModal != null && _settingsModal.IsOpen == true) { _settingsModal.Close(); return; }
            if (_loadModal != null && _loadModal.IsOpen == true) { _loadModal.Close(); }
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

        if (_settingsModal != null) { _settingsModal.Dispose(); _settingsModal = null; }
        if (_creditsModal != null) { _creditsModal.Dispose(); _creditsModal = null; }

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
            UiAudioService.PlayError();
            SetStatusMessage("Play scene name is not configured.");
            return;
        }

        UiAudioService.PlayConfirm();
        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.SetMenuShowcaseMode(false);
            existingSession.SetTutorialMode(false);
        }

        SceneManager.LoadScene(playSceneName);
    }

    public void HandleTutorialClicked()
    {
        if (string.IsNullOrEmpty(playSceneName) == true)
        {
            UiAudioService.PlayError();
            SetStatusMessage("Play scene name is not configured.");
            return;
        }

        UiAudioService.PlayConfirm();
        BossSession session = BossSession.GetOrCreate();
        session.SetMenuShowcaseMode(false);
        session.SetTutorialMode(true);
        SceneManager.LoadScene(playSceneName);
    }

    public void HandleCreateClicked()
    {
        if (string.IsNullOrEmpty(createSceneName) == true)
        {
            UiAudioService.PlayError();
            SetStatusMessage("Create scene name is not configured.");
            return;
        }

        UiAudioService.PlayClick();
        BossSession existingSession = BossSession.Instance;
        if (existingSession != null)
        {
            existingSession.SetMenuShowcaseMode(false);
            existingSession.ConsumePendingEditBlueprint();
        }

        SceneManager.LoadScene(createSceneName);
    }

    public void HandleLoadClicked()
    {
        UiAudioService.PlayClick();
        if (_loadModal != null)
        {
            _loadModal.Open();
        }
    }

    public void HandleSettingsClicked()
    {
        UiAudioService.PlayClick();
        if (_settingsModal != null) { _settingsModal.Open(); }
    }

    public void HandleCreditsClicked()
    {
        UiAudioService.PlayClick();
        if (_creditsModal != null) { _creditsModal.Open(); }
    }

    public void HandleExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildMenuCanvas()
    {
        _viewRefs = MainMenuViewBuilder.Build(transform, _ui);
        _viewRefs.PlayButton.onClick.AddListener(HandlePlayClicked);
        _viewRefs.CreateButton.onClick.AddListener(HandleCreateClicked);
        _viewRefs.LoadButton.onClick.AddListener(HandleLoadClicked);
        _viewRefs.OpenFolderButton.onClick.AddListener(HandleOpenFolderClicked);
        _viewRefs.TutorialButton.onClick.AddListener(HandleTutorialClicked);
        _viewRefs.SettingsButton.onClick.AddListener(HandleSettingsClicked);
        if (_viewRefs.CreditsButton != null) { _viewRefs.CreditsButton.onClick.AddListener(HandleCreditsClicked); }
        _viewRefs.ExitButton.onClick.AddListener(HandleExitClicked);

        _loadModal = new MainMenuLoadModal(_ui, _storage);
        _loadModal.Build(_viewRefs.CanvasTransform);
        _loadModal.OnFileLoadSelected += HandleFileLoadSelected;
        _loadModal.OnFileEditSelected += HandleFileEditSelected;
        _loadModal.OnOpenFolderClicked += HandleOpenFolderClicked;
        _loadModal.OnRefreshClicked += HandleRefreshListClicked;
        _loadModal.OnPasteJsonClicked += HandlePasteJsonClicked;
        _loadModal.OnUseDefaultClicked += HandleUseDefaultClicked;

        _settingsModal = new GameSettingsModalView(_ui, null);
        _settingsModal.Build(_viewRefs.CanvasTransform);

        _creditsModal = new MainMenuCreditsModal(_ui);
        _creditsModal.Build(_viewRefs.CanvasTransform);

        _dioramaController = GetComponent<MainMenuDioramaController>();
        if (_dioramaController == null) { _dioramaController = gameObject.AddComponent<MainMenuDioramaController>(); }
        _dioramaController.Initialize(_viewRefs.DioramaFadeVeil, _viewRefs.DioramaDissolveOverlay);
    }

    private void HandleRefreshListClicked()
    {
        UiAudioService.PlayClick();
        if (_loadModal != null)
        {
            _loadModal.PopulateSavedFilesList();
            _loadModal.SetStatus("Refreshed the saved boss list.");
        }
    }

    private void HandleOpenFolderClicked()
    {
        UiAudioService.PlayClick();
        string folderPath = _storage.GetBlueprintsDirectory();
        if (Directory.Exists(folderPath) == false)
        {
            Directory.CreateDirectory(folderPath);
        }

        string normalizedPath = folderPath.Replace('\\', '/');
        Application.OpenURL("file:///" + normalizedPath);

        string message = "Opened ruleset folder: " + folderPath;
        SetStatusMessage(message);

        if (_loadModal != null && _loadModal.IsOpen == true)
        {
            _loadModal.SetStatus(message);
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
            UiAudioService.PlayError();
            if (_loadModal != null)
            {
                _loadModal.SetStatus("Clipboard error: " + errorMessage);
            }
            return;
        }

        UiAudioService.PlaySave();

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
        UiAudioService.PlayClick();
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
            UiAudioService.PlayError();
            if (_loadModal != null)
            {
                _loadModal.SetStatus(errorMessage);
            }
            return;
        }

        UiAudioService.PlaySave();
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
            UiAudioService.PlayError();
            if (_loadModal != null)
            {
                _loadModal.SetStatus(errorMessage);
            }
            return;
        }

        UiAudioService.PlayConfirm();

        BossSession session = BossSession.GetOrCreate();
        session.SetMenuShowcaseMode(false);
        session.SetActiveBlueprint(loadedBlueprint, fileName);
        session.RequestEditActiveInBuilder();

        if (string.IsNullOrEmpty(createSceneName) == false)
        {
            SceneManager.LoadScene(createSceneName);
        }
    }

    private void RefreshLoadedRulesetDisplay()
    {
        if (_viewRefs == null || _viewRefs.LoadedRulesetText == null)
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

            _viewRefs.LoadedRulesetText.text = "Loaded: " + displayFile;
            _viewRefs.LoadedRulesetText.color = UiSkinService.EmberHighlight;

            if (_viewRefs.LoadedRulesetBackground != null)
            {
                _viewRefs.LoadedRulesetBackground.color = new Color(0.10f, 0.04f, 0.045f, 0.56f);
            }
        }
        else
        {
            _viewRefs.LoadedRulesetText.text = "Loaded: Default (Corrupted Tree)";
            _viewRefs.LoadedRulesetText.color = UiSkinService.MutedAshText;

            if (_viewRefs.LoadedRulesetBackground != null)
            {
                _viewRefs.LoadedRulesetBackground.color = new Color(0.04f, 0.025f, 0.025f, 0.44f);
            }
        }
    }

    private void SetStatusMessage(string message)
    {
        if (_viewRefs != null && _viewRefs.StatusText != null && _viewRefs.StatusText.text != message)
        {
            _viewRefs.StatusText.text = message;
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
}
