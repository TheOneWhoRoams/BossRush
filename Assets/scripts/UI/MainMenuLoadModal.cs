using System;
using System.Collections.Generic;
using UnityEngine;

public class MainMenuLoadModal
{
    private const float LoadPanelWidth = 640f;
    private const float LoadPanelHeight = 560f;

    private readonly ProceduralUiFactory _ui;
    private readonly BossBlueprintStorage _storage;
    private readonly List<BlueprintFileRowView> _activeFileRows = new List<BlueprintFileRowView>();

    private GameObject _overlayObject;
    private RectTransform _fileListContentRect;
    private UnityEngine.UI.Text _statusText;
    private GameObject _emptyListMessageObject;

    public bool IsOpen
    {
        get
        {
            if (_overlayObject == null)
            {
                return false;
            }

            return _overlayObject.activeSelf;
        }
    }

    public event Action<string> OnFileLoadSelected;
    public event Action<string> OnFileEditSelected;
    public event Action OnOpenFolderClicked;
    public event Action OnRefreshClicked;
    public event Action OnPasteJsonClicked;
    public event Action OnUseDefaultClicked;

    public MainMenuLoadModal(ProceduralUiFactory uiFactory, BossBlueprintStorage storage)
    {
        _ui = uiFactory;
        _storage = storage;
    }

    public void Build(Transform canvasTransform)
    {
        RectTransform overlayRect = _ui.CreatePanel(
            "LoadModalOverlay",
            canvasTransform,
            new Color(0.02f, 0.03f, 0.06f, 0.78f),
            true
        );
        ProceduralUiFactory.StretchFull(overlayRect);
        _overlayObject = overlayRect.gameObject;

        RectTransform modalRect = _ui.CreatePanel(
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

        BuildHeaderRow(modalRect);
        BuildFolderRow(modalRect);
        BuildFileScrollView(modalRect);

        _statusText = _ui.CreateHeightLabel(
            "LoadModalStatus",
            "",
            modalRect,
            14,
            FontStyle.Normal,
            new Color(0.75f, 0.83f, 0.94f, 1f),
            24f,
            TextAnchor.MiddleCenter
        );

        BuildFooterRow(modalRect);
        _overlayObject.SetActive(false);
    }

    public void Open()
    {
        if (_overlayObject == null)
        {
            return;
        }

        _overlayObject.SetActive(true);
        PopulateSavedFilesList();
        SetStatus("Choose a saved boss file to load, or click Edit to open it in the Boss Builder.");
    }

    public void Close()
    {
        if (_overlayObject != null)
        {
            _overlayObject.SetActive(false);
        }
    }

    public void SetStatus(string message)
    {
        if (_statusText != null)
        {
            _statusText.text = message;
        }
    }

    public void PopulateSavedFilesList()
    {
        ClearFileListRows();

        if (_fileListContentRect == null)
        {
            return;
        }

        List<string> fileNames = _storage.GetSavedBlueprintFileNames();
        if (fileNames.Count == 0)
        {
            _emptyListMessageObject = _ui.CreateHeightLabel(
                "EmptyListLabel",
                "No saved boss files found yet.\nCreate one in the Boss Builder or copy files into Documents/BossRush.",
                _fileListContentRect,
                15,
                FontStyle.Italic,
                new Color(0.62f, 0.70f, 0.82f, 1f),
                60f,
                TextAnchor.MiddleCenter
            ).gameObject;
            return;
        }

        for (int i = 0; i < fileNames.Count; i++)
        {
            string currentFileName = fileNames[i];
            GameObject rowObject = new GameObject("FileRow_" + i.ToString());
            rowObject.transform.SetParent(_fileListContentRect, false);

            BlueprintFileRowView rowView = rowObject.AddComponent<BlueprintFileRowView>();
            rowView.Initialize(currentFileName, _ui.UiFont, _ui.WhiteSprite);
            rowView.OnLoadClicked += HandleRowLoadClicked;
            rowView.OnEditClicked += HandleRowEditClicked;

            _activeFileRows.Add(rowView);
        }
    }

    public void Dispose()
    {
        ClearFileListRows();
    }

    private void ClearFileListRows()
    {
        for (int i = 0; i < _activeFileRows.Count; i++)
        {
            BlueprintFileRowView row = _activeFileRows[i];
            if (row != null)
            {
                row.OnLoadClicked -= HandleRowLoadClicked;
                row.OnEditClicked -= HandleRowEditClicked;
                UnityEngine.Object.Destroy(row.gameObject);
            }
        }

        _activeFileRows.Clear();

        if (_emptyListMessageObject != null)
        {
            UnityEngine.Object.Destroy(_emptyListMessageObject);
            _emptyListMessageObject = null;
        }
    }

    private void BuildHeaderRow(Transform parent)
    {
        GameObject headerRow = _ui.CreateHorizontalRow("ModalHeader", parent, 36f, 10f, Color.clear);
        _ui.CreateFlexibleLabel(
            "ModalTitle",
            "Load Boss Blueprint",
            headerRow.transform,
            24,
            FontStyle.Bold,
            new Color(0.95f, 0.97f, 1f, 1f),
            TextAnchor.MiddleLeft
        );

        UnityEngine.UI.Button closeXButton = CreateCompactButton(
            "CloseModalXButton",
            "X",
            headerRow.transform,
            36f,
            new Color(0.45f, 0.17f, 0.17f, 1f),
            new Color(0.65f, 0.22f, 0.22f, 1f)
        );
        closeXButton.onClick.AddListener(Close);
    }

    private void BuildFolderRow(Transform parent)
    {
        GameObject folderRow = _ui.CreateHorizontalRow("FolderRow", parent, 34f, 8f, Color.clear);
        string folderPath = _storage.GetBlueprintsDirectory();
        _ui.CreateFlexibleLabel(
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
        openFolderButton.onClick.AddListener(HandleOpenFolderPressed);

        UnityEngine.UI.Button refreshButton = CreateCompactButton(
            "RefreshButton",
            "Refresh",
            folderRow.transform,
            82f,
            new Color(0.18f, 0.25f, 0.36f, 1f),
            new Color(0.25f, 0.35f, 0.49f, 1f)
        );
        refreshButton.onClick.AddListener(HandleRefreshPressed);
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
        scrollBg.sprite = _ui.WhiteSprite;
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
        ProceduralUiFactory.StretchFull(viewportRect);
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

    private void BuildFooterRow(Transform parent)
    {
        GameObject footerRow = _ui.CreateHorizontalRow("ModalFooter", parent, 40f, 10f, Color.clear);

        UnityEngine.UI.Button pasteJsonButton = CreateCompactButton(
            "PasteJsonButton",
            "Paste Boss Code",
            footerRow.transform,
            142f,
            new Color(0.18f, 0.34f, 0.52f, 1f),
            new Color(0.24f, 0.46f, 0.68f, 1f)
        );
        pasteJsonButton.onClick.AddListener(HandlePasteJsonPressed);

        UnityEngine.UI.Button useDefaultButton = CreateCompactButton(
            "UseDefaultButton",
            "Use Default Boss",
            footerRow.transform,
            142f,
            new Color(0.22f, 0.24f, 0.30f, 1f),
            new Color(0.32f, 0.35f, 0.43f, 1f)
        );
        useDefaultButton.onClick.AddListener(HandleUseDefaultPressed);

        _ui.CreateFlexibleHorizontalSpacer("FooterSpacer", footerRow.transform);

        UnityEngine.UI.Button closeButton = CreateCompactButton(
            "CloseModalButton",
            "Close",
            footerRow.transform,
            100f,
            new Color(0.18f, 0.21f, 0.27f, 1f),
            new Color(0.26f, 0.30f, 0.39f, 1f)
        );
        closeButton.onClick.AddListener(Close);
    }

    private UnityEngine.UI.Button CreateCompactButton(
        string objectName,
        string labelText,
        Transform parent,
        float width,
        Color normalColor,
        Color highlightedColor)
    {
        return _ui.CreateButton(
            objectName,
            labelText,
            parent,
            width,
            0f,
            14,
            new Color(0.95f, 0.97f, 1f, 1f),
            normalColor,
            highlightedColor,
            normalColor * 0.8f,
            false
        );
    }

    private void HandleRowLoadClicked(string fileName)
    {
        if (OnFileLoadSelected != null)
        {
            OnFileLoadSelected.Invoke(fileName);
        }
    }

    private void HandleRowEditClicked(string fileName)
    {
        if (OnFileEditSelected != null)
        {
            OnFileEditSelected.Invoke(fileName);
        }
    }

    private void HandleOpenFolderPressed()
    {
        if (OnOpenFolderClicked != null)
        {
            OnOpenFolderClicked.Invoke();
        }
    }

    private void HandleRefreshPressed()
    {
        if (OnRefreshClicked != null)
        {
            OnRefreshClicked.Invoke();
        }
    }

    private void HandlePasteJsonPressed()
    {
        if (OnPasteJsonClicked != null)
        {
            OnPasteJsonClicked.Invoke();
        }
    }

    private void HandleUseDefaultPressed()
    {
        if (OnUseDefaultClicked != null)
        {
            OnUseDefaultClicked.Invoke();
        }
    }
}
