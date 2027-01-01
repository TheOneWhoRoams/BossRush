using System;
using System.Collections.Generic;
using UnityEngine;

public class MainMenuBossPresetModal
{
    private const float PanelWidth = 680f;
    private const float PanelHeight = 580f;

    private readonly ProceduralUiFactory _ui;
    private readonly BossBlueprintStorage _storage;
    private readonly List<GameObject> _spawnedRows = new List<GameObject>();

    private GameObject _overlayObject;
    private UnityEngine.UI.Text _titleText;
    private UnityEngine.UI.Text _statusText;
    private RectTransform _listContentRect;
    private BossArchetypeId _activeArchetype = BossArchetypeId.CorruptedTree;

    public bool IsOpen
    {
        get
        {
            if (_overlayObject == null) { return false; }
            return _overlayObject.activeSelf;
        }
    }

    public BossArchetypeId ActiveArchetype { get { return _activeArchetype; } }

    public event Action<BossArchetypeId> OnDefaultPresetSelected;
    public event Action<BossArchetypeId, string> OnFilePresetSelected;
    public event Action<BossArchetypeId, string> OnFilePresetEditRequested;
    public event Action<BossArchetypeId> OnPasteCodeRequested;
    public event Action OnOpenFolderRequested;

    public MainMenuBossPresetModal(ProceduralUiFactory ui, BossBlueprintStorage storage)
    {
        _ui = ui;
        _storage = storage;
    }

    public void Build(Transform canvasTransform)
    {
        RectTransform overlayRect = _ui.CreatePanel("BossPresetModalOverlay", canvasTransform, new Color(0.02f, 0.014f, 0.016f, 0.78f), true);
        ProceduralUiFactory.StretchFull(overlayRect);
        _overlayObject = overlayRect.gameObject;

        RectTransform modalRect = _ui.CreatePanel("BossPresetModalPanel", overlayRect, new Color(0.06f, 0.045f, 0.042f, 0.96f), false);
        modalRect.anchorMin = new Vector2(0.5f, 0.5f);
        modalRect.anchorMax = new Vector2(0.5f, 0.5f);
        modalRect.pivot = new Vector2(0.5f, 0.5f);
        modalRect.anchoredPosition = Vector2.zero;
        modalRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        bool appliedPanel = UiSkinService.ApplySmokedBarkPanel(modalRect.GetComponent<UnityEngine.UI.Image>(), 1.0f);
        if (appliedPanel == false)
        {
            UnityEngine.UI.Outline outline = modalRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.45f, 0.25f, 0.20f, 0.72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        UnityEngine.UI.VerticalLayoutGroup layout = modalRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 22, 22);
        layout.spacing = 12f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        BuildHeaderRow(modalRect);
        BuildFolderRow(modalRect);
        BuildScrollView(modalRect);

        _statusText = _ui.CreateHeightLabel(
            "PresetModalStatus", "", modalRect, 14, FontStyle.Normal,
            UiSkinService.MutedAshText, 24f, TextAnchor.MiddleCenter);

        BuildFooterRow(modalRect);
        _overlayObject.SetActive(false);
    }

    public void Open(BossArchetypeId archetype)
    {
        if (_overlayObject == null) { return; }

        _activeArchetype = archetype;
        BossArchetypeDefinition def = BossArchetypeCatalog.Get(archetype);
        if (_titleText != null && def != null)
        {
            _titleText.text = def.DisplayName.ToUpper() + " - PRESETS";
        }

        _overlayObject.SetActive(true);
        PopulatePresetRows();
        SetStatus("Choose Default or any valid saved preset for " + def.DisplayName + ".");
    }

    public void Close()
    {
        if (_overlayObject != null && _overlayObject.activeSelf == true)
        {
            _overlayObject.SetActive(false);
        }
    }

    public void SetStatus(string message)
    {
        if (_statusText != null && _statusText.text != message)
        {
            _statusText.text = message;
        }
    }

    public void PopulatePresetRows()
    {
        ClearSpawnedRows();
        if (_listContentRect == null) { return; }

        BossArchetypeDefinition def = BossArchetypeCatalog.Get(_activeArchetype);
        BossSession session = BossSession.Instance;
        bool hasCustomArmed = session != null && session.HasArmedCustomPreset(_activeArchetype);
        string armedName = "";
        if (session != null && hasCustomArmed == true)
        {
            armedName = session.GetArmedPresetDisplayName(_activeArchetype);
        }

        AddDefaultRow(def, hasCustomArmed == false);

        List<BossBlueprintSummary> validFiles = BossBlueprintMetadataReader.ReadValidSummariesForArchetype(_storage, _activeArchetype);
        if (validFiles.Count == 0)
        {
            GameObject emptyObj = _ui.CreateHeightLabel(
                "NoCustomPresetsLabel",
                "No custom .bossrush files found for " + def.DisplayName + " yet.\nCreate one in Boss Builder or copy files into Documents/BossRush.",
                _listContentRect, 14, FontStyle.Italic,
                UiSkinService.MutedAshText, 52f, TextAnchor.MiddleCenter).gameObject;
            _spawnedRows.Add(emptyObj);
            return;
        }

        for (int i = 0; i < validFiles.Count; i++)
        {
            BossBlueprintSummary summary = validFiles[i];
            bool isActive = hasCustomArmed == true && string.Equals(armedName, summary.FileName, StringComparison.OrdinalIgnoreCase);
            AddCustomPresetRow(summary, isActive);
        }
    }

    public void Dispose()
    {
        ClearSpawnedRows();
    }

    private void ClearSpawnedRows()
    {
        for (int i = 0; i < _spawnedRows.Count; i++)
        {
            if (_spawnedRows[i] != null) { UnityEngine.Object.Destroy(_spawnedRows[i]); }
        }
        _spawnedRows.Clear();
    }

    private void BuildHeaderRow(Transform parent)
    {
        GameObject row = _ui.CreateHorizontalRow("PresetHeaderRow", parent, 38f, 10f, Color.clear);
        _titleText = _ui.CreateFlexibleLabel("PresetModalTitle", "LOAD PRESET", row.transform, 22, FontStyle.Bold, UiSkinService.WarmBoneText, TextAnchor.MiddleLeft);
        UiSkinService.ApplyTitleStyle(_titleText, false);

        UnityEngine.UI.Button closeX = CreateCompactButton("PresetCloseXBtn", "X", row.transform, 42f, new Color(0.68f, 0.16f, 0.17f, 1f), new Color(0.84f, 0.22f, 0.22f, 1f));
        closeX.onClick.AddListener(Close);
    }

    private void BuildFolderRow(Transform parent)
    {
        GameObject row = _ui.CreateHorizontalRow("PresetFolderRow", parent, 36f, 8f, Color.clear);
        _ui.CreateFlexibleLabel("PresetFolderPath", "Folder: " + _storage.GetBlueprintsDirectory(), row.transform, 13, FontStyle.Normal, UiSkinService.MutedAshText, TextAnchor.MiddleLeft);

        Color normalCol = new Color(0.22f, 0.17f, 0.15f, 1f);
        Color hoverCol = new Color(0.32f, 0.24f, 0.20f, 1f);

        UnityEngine.UI.Button openBtn = CreateCompactButton("PresetOpenFolderBtn", "Open Folder", row.transform, 118f, normalCol, hoverCol);
        openBtn.onClick.AddListener(HandleOpenFolderClicked);

        UnityEngine.UI.Button refreshBtn = CreateCompactButton("PresetRefreshBtn", "Refresh", row.transform, 88f, normalCol, hoverCol);
        refreshBtn.onClick.AddListener(HandleRefreshClicked);
    }

    private void BuildScrollView(Transform parent)
    {
        GameObject scrollObj = new GameObject("PresetScrollView");
        scrollObj.transform.SetParent(parent, false);
        scrollObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement elem = scrollObj.AddComponent<UnityEngine.UI.LayoutElement>();
        elem.flexibleHeight = 1f;
        elem.minHeight = 280f;

        UnityEngine.UI.Image bg = scrollObj.AddComponent<UnityEngine.UI.Image>();
        bg.sprite = _ui.WhiteSprite;
        bg.color = new Color(0.045f, 0.032f, 0.030f, 0.68f);
        bg.raycastTarget = true;

        UnityEngine.UI.ScrollRect scrollRect = scrollObj.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 28f;

        GameObject vpObj = new GameObject("Viewport");
        vpObj.transform.SetParent(scrollObj.transform, false);
        RectTransform vpRect = vpObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(vpRect);
        UnityEngine.UI.Image vpImg = vpObj.AddComponent<UnityEngine.UI.Image>();
        vpImg.sprite = _ui.WhiteSprite;
        vpImg.color = new Color(0f, 0f, 0f, 0.001f);
        vpImg.raycastTarget = true;
        vpObj.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(vpRect, false);
        _listContentRect = contentObj.AddComponent<RectTransform>();
        _listContentRect.anchorMin = new Vector2(0f, 1f);
        _listContentRect.anchorMax = new Vector2(1f, 1f);
        _listContentRect.pivot = new Vector2(0.5f, 1f);
        _listContentRect.anchoredPosition = Vector2.zero;
        _listContentRect.sizeDelta = Vector2.zero;

        UnityEngine.UI.VerticalLayoutGroup contentLayout = contentObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(10, 10, 10, 10);
        contentLayout.spacing = 8f;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = contentObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = vpRect;
        scrollRect.content = _listContentRect;
    }

    private void BuildFooterRow(Transform parent)
    {
        GameObject row = _ui.CreateHorizontalRow("PresetFooterRow", parent, 40f, 10f, Color.clear);

        UnityEngine.UI.Button pasteBtn = CreateCompactButton("PresetPasteCodeBtn", "Paste Boss Code", row.transform, 158f, new Color(0.24f, 0.19f, 0.17f, 1f), new Color(0.34f, 0.26f, 0.22f, 1f));
        pasteBtn.onClick.AddListener(HandlePasteCodeClicked);

        _ui.CreateFlexibleHorizontalSpacer("PresetFooterSpacer", row.transform);

        UnityEngine.UI.Button closeBtn = CreateCompactButton("PresetCloseBtn", "Close", row.transform, 106f, new Color(0.68f, 0.16f, 0.17f, 1f), new Color(0.84f, 0.22f, 0.22f, 1f));
        closeBtn.onClick.AddListener(Close);
    }

    private void AddDefaultRow(BossArchetypeDefinition def, bool isActive)
    {
        string label = "Default (" + def.DisplayName + ")";
        if (isActive == true) { label = label + "  [ARMED]"; }

        GameObject row = _ui.CreateHorizontalRow("DefaultPresetRow", _listContentRect, 46f, 8f, Color.clear);
        _spawnedRows.Add(row);

        Color normalCol = new Color(0.24f, 0.16f, 0.14f, 1f);
        Color hoverCol = new Color(0.36f, 0.23f, 0.20f, 1f);
        if (isActive == true)
        {
            normalCol = new Color(0.34f, 0.20f, 0.14f, 1f);
            hoverCol = new Color(0.46f, 0.28f, 0.18f, 1f);
        }

        UnityEngine.UI.Button selectBtn = CreateRowSelectButton("SelectDefaultBtn", label, row.transform, normalCol, hoverCol);
        selectBtn.onClick.AddListener(HandleDefaultSelected);
    }

    private void AddCustomPresetRow(BossBlueprintSummary summary, bool isActive)
    {
        string ruleWord = " rules";
        if (summary.RuleCount == 1) { ruleWord = " rule"; }

        string label = summary.FileName + "  (" + summary.RuleCount.ToString() + ruleWord + ")";
        if (isActive == true) { label = label + "  [ARMED]"; }

        GameObject row = _ui.CreateHorizontalRow("PresetRow_" + summary.FileName, _listContentRect, 44f, 8f, Color.clear);
        _spawnedRows.Add(row);

        string capturedFileName = summary.FileName;

        UnityEngine.UI.Button selectBtn = CreateRowSelectButton(
            "SelectFileBtn", label, row.transform,
            new Color(0.16f, 0.20f, 0.28f, 1f), new Color(0.24f, 0.30f, 0.42f, 1f));
        selectBtn.onClick.AddListener(delegate { HandleFileSelected(capturedFileName); });

        UnityEngine.UI.Button editBtn = CreateCompactButton(
            "EditFileBtn", "Edit", row.transform, 78f,
            new Color(0.18f, 0.34f, 0.50f, 1f), new Color(0.26f, 0.46f, 0.66f, 1f));
        editBtn.onClick.AddListener(delegate { HandleFileEditClicked(capturedFileName); });
    }

    private UnityEngine.UI.Button CreateRowSelectButton(
        string objectName, string label, Transform parent, Color normalColor, Color hoverColor)
    {
        UnityEngine.UI.Button btn = _ui.CreateButton(
            objectName, label, parent, 0f, 0f, 15,
            UiSkinService.WarmBoneText, normalColor, hoverColor, normalColor * 0.8f, false);

        UnityEngine.UI.LayoutElement elem = btn.GetComponent<UnityEngine.UI.LayoutElement>();
        if (elem == null) { elem = btn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); }
        elem.flexibleWidth = 1f;
        elem.preferredWidth = -1f;
        elem.minWidth = 120f;

        UnityEngine.UI.Text text = btn.GetComponentInChildren<UnityEngine.UI.Text>();
        if (text != null) { text.alignment = TextAnchor.MiddleLeft; }
        return btn;
    }

    private UnityEngine.UI.Button CreateCompactButton(
        string objectName, string labelText, Transform parent, float width, Color normalColor, Color hoverColor)
    {
        return _ui.CreateButton(
            objectName, labelText, parent, width, 0f, 14,
            UiSkinService.WarmBoneText, normalColor, hoverColor, normalColor * 0.8f, false);
    }

    private void HandleDefaultSelected()
    {
        if (OnDefaultPresetSelected != null) { OnDefaultPresetSelected.Invoke(_activeArchetype); }
    }

    private void HandleFileSelected(string fileName)
    {
        if (OnFilePresetSelected != null) { OnFilePresetSelected.Invoke(_activeArchetype, fileName); }
    }

    private void HandleFileEditClicked(string fileName)
    {
        if (OnFilePresetEditRequested != null) { OnFilePresetEditRequested.Invoke(_activeArchetype, fileName); }
    }

    private void HandlePasteCodeClicked()
    {
        if (OnPasteCodeRequested != null) { OnPasteCodeRequested.Invoke(_activeArchetype); }
    }

    private void HandleOpenFolderClicked()
    {
        if (OnOpenFolderRequested != null) { OnOpenFolderRequested.Invoke(); }
    }

    private void HandleRefreshClicked()
    {
        UiAudioService.PlayClick();
        PopulatePresetRows();
        SetStatus("Refreshed preset list.");
    }
}
