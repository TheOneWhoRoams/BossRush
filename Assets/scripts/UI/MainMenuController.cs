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
    private MainMenuBossBannerSprites _bossBannerSprites;
    private MainMenuBossPreviewCamera _bossPreviewCamera;
    private MainMenuBossSelectScreen _bossSelectScreen;
    private MainMenuBossPresetModal _bossPresetModal;
    private GameSettingsModalView _settingsModal;
    private MainMenuCreditsModal _creditsModal;
    private MainMenuDioramaController _dioramaController;

    public GameSettingsModalView SettingsModal { get { return _settingsModal; } }
    public MainMenuCreditsModal CreditsModal { get { return _creditsModal; } }
    public MainMenuDioramaController DioramaController { get { return _dioramaController; } }
    public MainMenuBossSelectScreen BossSelectScreen { get { return _bossSelectScreen; } }
    public MainMenuBossPresetModal BossPresetModal { get { return _bossPresetModal; } }
    public MainMenuBossPreviewCamera BossPreviewCamera { get { return _bossPreviewCamera; } }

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
    }

    private void Update()
    {
        if (_bossPreviewCamera != null) { _bossPreviewCamera.Tick(Time.unscaledDeltaTime); }

        bool presetOpen = _bossPresetModal != null && _bossPresetModal.IsOpen == true;
        bool anySubscreenOpen = (_creditsModal != null && _creditsModal.IsOpen == true)
            || (_settingsModal != null && _settingsModal.IsOpen == true)
            || (_loadModal != null && _loadModal.IsOpen == true)
            || presetOpen == true
            || (_bossSelectScreen != null && _bossSelectScreen.IsOpen == true);
        if (_viewRefs != null) { _viewRefs.SetMenuCardVisible(anySubscreenOpen == false); }
        if (_bossSelectScreen != null && _bossSelectScreen.IsOpen == true) { _bossSelectScreen.SetContentVisible(presetOpen == false); }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame == true)
        {
            if (_creditsModal != null && _creditsModal.IsOpen == true) { _creditsModal.Close(); return; }
            if (_settingsModal != null && _settingsModal.IsOpen == true) { _settingsModal.Close(); return; }
            if (_loadModal != null && _loadModal.IsOpen == true) { _loadModal.Close(); return; }
            if (_bossPresetModal != null && _bossPresetModal.IsOpen == true) { _bossPresetModal.Close(); return; }
            if (_bossSelectScreen != null && _bossSelectScreen.IsOpen == true) { _bossSelectScreen.Close(); }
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
        if (_bossPresetModal != null)
        {
            _bossPresetModal.OnDefaultPresetSelected -= HandleBossPresetDefaultSelected;
            _bossPresetModal.OnFilePresetSelected -= HandleBossPresetFileSelected;
            _bossPresetModal.OnFilePresetEditRequested -= HandleBossPresetFileEdit;
            _bossPresetModal.OnPasteCodeRequested -= HandleBossPresetPasteCode;
            _bossPresetModal.OnOpenFolderRequested -= HandleOpenFolderClicked;
            _bossPresetModal.Dispose();
            _bossPresetModal = null;
        }
        if (_bossSelectScreen != null)
        {
            _bossSelectScreen.OnBossSelected -= HandleBossBannerSelected;
            _bossSelectScreen.OnLoadPresetRequested -= HandleBossLoadPresetRequested;
            _bossSelectScreen.OnBackClicked -= HandleBossSelectBackClicked;
            _bossSelectScreen.Dispose();
            _bossSelectScreen = null;
        }
        if (_bossPreviewCamera != null) { _bossPreviewCamera.Dispose(); _bossPreviewCamera = null; }
        if (_bossBannerSprites != null) { _bossBannerSprites.Dispose(); _bossBannerSprites = null; }
        if (_settingsModal != null) { _settingsModal.Dispose(); _settingsModal = null; }
        if (_creditsModal != null) { _creditsModal.Dispose(); _creditsModal = null; }
        if (_textures != null) { _textures.Dispose(); _textures = null; }
    }

    public void HandlePlayClicked()
    {
        UiAudioService.PlayClick();
        if (_bossSelectScreen != null) { _bossSelectScreen.Open(BossSelectMode.Play); }
    }

    public void HandleTutorialClicked()
    {
        if (string.IsNullOrEmpty(playSceneName) == true) { UiAudioService.PlayError(); SetStatusMessage("Play scene name is not configured."); return; }
        UiAudioService.PlayConfirm();
        BossSession session = BossSession.GetOrCreate();
        session.SetMenuShowcaseMode(false);
        session.SetTutorialMode(true);
        SceneManager.LoadScene(playSceneName);
    }

    public void HandleCreateClicked()
    {
        UiAudioService.PlayClick();
        if (_bossSelectScreen != null) { _bossSelectScreen.Open(BossSelectMode.Create); }
    }

    public void HandleLoadClicked() { UiAudioService.PlayClick(); if (_loadModal != null) { _loadModal.Open(); } }
    public void HandleSettingsClicked() { UiAudioService.PlayClick(); if (_settingsModal != null) { _settingsModal.Open(); } }
    public void HandleCreditsClicked() { UiAudioService.PlayClick(); if (_creditsModal != null) { _creditsModal.Open(); } }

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

        _dioramaController = GetComponent<MainMenuDioramaController>();
        if (_dioramaController == null) { _dioramaController = gameObject.AddComponent<MainMenuDioramaController>(); }
        _dioramaController.Initialize(_viewRefs.DioramaFadeVeil, _viewRefs.DioramaDissolveOverlay);

        _bossBannerSprites = new MainMenuBossBannerSprites();
        _bossBannerSprites.Initialize();
        _bossPreviewCamera = new MainMenuBossPreviewCamera();
        _bossPreviewCamera.Initialize(transform, _dioramaController, _bossBannerSprites);

        _bossSelectScreen = new MainMenuBossSelectScreen(_ui, _bossBannerSprites, _bossPreviewCamera);
        _bossSelectScreen.Build(_viewRefs.CanvasTransform);
        _bossSelectScreen.OnBossSelected += HandleBossBannerSelected;
        _bossSelectScreen.OnLoadPresetRequested += HandleBossLoadPresetRequested;
        _bossSelectScreen.OnBackClicked += HandleBossSelectBackClicked;

        _bossPresetModal = new MainMenuBossPresetModal(_ui, _storage);
        _bossPresetModal.Build(_viewRefs.CanvasTransform);
        _bossPresetModal.OnDefaultPresetSelected += HandleBossPresetDefaultSelected;
        _bossPresetModal.OnFilePresetSelected += HandleBossPresetFileSelected;
        _bossPresetModal.OnFilePresetEditRequested += HandleBossPresetFileEdit;
        _bossPresetModal.OnPasteCodeRequested += HandleBossPresetPasteCode;
        _bossPresetModal.OnOpenFolderRequested += HandleOpenFolderClicked;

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
    }

    private void HandleBossBannerSelected(BossArchetypeId archetype, BossSelectMode mode)
    {
        BossSession session = BossSession.GetOrCreate();
        session.SetMenuShowcaseMode(false);
        session.SetTutorialMode(false);

        if (mode == BossSelectMode.Create)
        {
            if (string.IsNullOrEmpty(createSceneName) == true) { UiAudioService.PlayError(); return; }
            UiAudioService.PlayConfirm();
            session.SelectArchetypeForCreate(archetype);
            SceneManager.LoadScene(createSceneName);
            return;
        }

        session.SelectArchetypeForPlay(archetype);
        string targetScene = session.ResolveActiveCombatSceneName();
        if (string.IsNullOrEmpty(targetScene) == true) { targetScene = playSceneName; }
        if (string.IsNullOrEmpty(targetScene) == true) { UiAudioService.PlayError(); return; }

        UiAudioService.PlayConfirm();
        SceneManager.LoadScene(targetScene);
    }

    private void HandleBossLoadPresetRequested(BossArchetypeId archetype)
    {
        UiAudioService.PlayClick();
        if (_bossPreviewCamera != null) { _bossPreviewCamera.ClearHover(); }
        if (_bossPresetModal != null) { _bossPresetModal.Open(archetype); }
    }

    private void HandleBossSelectBackClicked()
    {
        UiAudioService.PlayClick();
        if (_bossSelectScreen != null) { _bossSelectScreen.Close(); }
    }

    private void HandleBossPresetDefaultSelected(BossArchetypeId archetype)
    {
        UiAudioService.PlayClick();
        BossSession session = BossSession.GetOrCreate();
        session.ArmPresetForArchetype(archetype, null, "");
        if (_bossPresetModal != null) { _bossPresetModal.Close(); }
        if (_bossSelectScreen != null)
        {
            _bossSelectScreen.RefreshAllCardsState();
            _bossSelectScreen.SetStatus("Armed default moveset for " + BossArchetypeCatalog.Get(archetype).DisplayName + ".");
        }
    }

    private void HandleBossPresetFileSelected(BossArchetypeId archetype, string fileName)
    {
        BossBlueprintData loaded;
        string err;
        if (_storage.TryLoadFromFile(fileName, out loaded, out err) == false)
        {
            UiAudioService.PlayError();
            if (_bossPresetModal != null) { _bossPresetModal.SetStatus(err); }
            return;
        }
        UiAudioService.PlaySave();
        BossSession.GetOrCreate().ArmPresetForArchetype(archetype, loaded, fileName);
        if (_bossPresetModal != null) { _bossPresetModal.Close(); }
        if (_bossSelectScreen != null)
        {
            _bossSelectScreen.RefreshAllCardsState();
            _bossSelectScreen.SetStatus("Armed " + fileName + " (" + FormatRuleCount(loaded.rules.Count) + ").");
        }
    }

    private void HandleBossPresetFileEdit(BossArchetypeId archetype, string fileName)
    {
        HandleFileEditSelected(fileName);
    }

    private void HandleBossPresetPasteCode(BossArchetypeId expectedArchetype)
    {
        BossBlueprintData parsed;
        string err;
        if (_storage.TryFromJson(GUIUtility.systemCopyBuffer, out parsed, out err) == false)
        {
            UiAudioService.PlayError();
            if (_bossPresetModal != null) { _bossPresetModal.SetStatus("Clipboard error: " + err); }
            return;
        }
        if (parsed.bossArchetype != expectedArchetype)
        {
            UiAudioService.PlayError();
            string actualName = BossArchetypeCatalog.Get(parsed.bossArchetype).DisplayName;
            if (_bossPresetModal != null) { _bossPresetModal.SetStatus("That code is for " + actualName + ", not " + BossArchetypeCatalog.Get(expectedArchetype).DisplayName + "."); }
            return;
        }
        UiAudioService.PlaySave();
        string label = parsed.blueprintName;
        if (string.IsNullOrWhiteSpace(label) == true) { label = "Shared Boss"; }
        label = label + " (Clipboard)";
        BossSession.GetOrCreate().ArmPresetForArchetype(expectedArchetype, parsed, label);
        if (_bossPresetModal != null) { _bossPresetModal.Close(); }
        if (_bossSelectScreen != null)
        {
            _bossSelectScreen.RefreshAllCardsState();
            _bossSelectScreen.SetStatus("Armed " + label + " (" + FormatRuleCount(parsed.rules.Count) + ").");
        }
    }

    private void HandleRefreshListClicked()
    {
        UiAudioService.PlayClick();
        if (_loadModal != null) { _loadModal.PopulateSavedFilesList(); _loadModal.SetStatus("Refreshed the saved boss list."); }
    }

    private void HandleOpenFolderClicked()
    {
        UiAudioService.PlayClick();
        string folderPath = _storage.GetBlueprintsDirectory();
        if (Directory.Exists(folderPath) == false) { Directory.CreateDirectory(folderPath); }
        Application.OpenURL("file:///" + folderPath.Replace('\\', '/'));
        string msg = "Opened ruleset folder: " + folderPath;
        SetStatusMessage(msg);
        if (_loadModal != null && _loadModal.IsOpen == true) { _loadModal.SetStatus(msg); }
        if (_bossPresetModal != null && _bossPresetModal.IsOpen == true) { _bossPresetModal.SetStatus(msg); }
    }

    private void HandlePasteJsonClicked()
    {
        BossBlueprintData parsed;
        string err;
        if (_storage.TryFromJson(GUIUtility.systemCopyBuffer, out parsed, out err) == false)
        {
            UiAudioService.PlayError();
            if (_loadModal != null) { _loadModal.SetStatus("Clipboard error: " + err); }
            return;
        }
        UiAudioService.PlaySave();
        string name = parsed.blueprintName;
        if (string.IsNullOrWhiteSpace(name) == true) { name = "Shared Boss"; }
        name = name + " (From Clipboard)";
        BossSession.GetOrCreate().SetActiveBlueprint(parsed, name);
        if (_bossSelectScreen != null) { _bossSelectScreen.RefreshAllCardsState(); }
        if (_loadModal != null) { _loadModal.Close(); }
        SetStatusMessage("Armed " + name + " (" + FormatRuleCount(parsed.rules.Count) + ").");
    }

    private void HandleUseDefaultClicked()
    {
        UiAudioService.PlayClick();
        if (BossSession.Instance != null) { BossSession.Instance.ClearActiveBlueprint(); }
        if (_bossSelectScreen != null) { _bossSelectScreen.RefreshAllCardsState(); }
        if (_loadModal != null) { _loadModal.Close(); }
        SetStatusMessage("Switched back to the default boss.");
    }

    private void HandleFileLoadSelected(string fileName)
    {
        BossBlueprintData loaded;
        string err;
        if (_storage.TryLoadFromFile(fileName, out loaded, out err) == false)
        {
            UiAudioService.PlayError();
            if (_loadModal != null) { _loadModal.SetStatus(err); }
            return;
        }
        UiAudioService.PlaySave();
        BossSession.GetOrCreate().SetActiveBlueprint(loaded, fileName);
        if (_bossSelectScreen != null) { _bossSelectScreen.RefreshAllCardsState(); }
        if (_loadModal != null) { _loadModal.Close(); }
        SetStatusMessage("Armed " + fileName + " for " + BossArchetypeCatalog.Get(loaded.bossArchetype).DisplayName + ".");
    }

    private void HandleFileEditSelected(string fileName)
    {
        BossBlueprintData loaded;
        string err;
        if (_storage.TryLoadFromFile(fileName, out loaded, out err) == false)
        {
            UiAudioService.PlayError();
            if (_loadModal != null && _loadModal.IsOpen == true) { _loadModal.SetStatus(err); }
            if (_bossPresetModal != null && _bossPresetModal.IsOpen == true) { _bossPresetModal.SetStatus(err); }
            return;
        }
        UiAudioService.PlayConfirm();
        BossSession session = BossSession.GetOrCreate();
        session.SetMenuShowcaseMode(false);
        session.SetActiveBlueprint(loaded, fileName);
        session.RequestEditActiveInBuilder();
        if (string.IsNullOrEmpty(createSceneName) == false) { SceneManager.LoadScene(createSceneName); }
    }

    private void SetStatusMessage(string message)
    {
        if (_viewRefs != null && _viewRefs.StatusText != null && _viewRefs.StatusText.text != message) { _viewRefs.StatusText.text = message; }
    }

    private string FormatRuleCount(int count)
    {
        if (count == 1) { return "1 rule"; }
        return count.ToString() + " rules";
    }
}
