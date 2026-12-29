using System;
using UnityEngine;

public class BossGraphContextMenu
{
    private const float MenuWidth = 236f;

    private readonly ProceduralUiFactory _ui;
    private RectTransform _canvasRect;
    private GameObject _backdropObject;
    private RectTransform _menuPanelRect;
    private UnityEngine.UI.Text _headerText;

    private GameObject _workspaceSectionObject;
    private GameObject _enrageTriggerButtonObject;
    private GameObject _blockSectionObject;

    private BossRulePhase _targetPhase;
    private Vector2 _targetWorkspacePos;
    private string _targetBlockId = "";

    public bool IsOpen
    {
        get
        {
            if (_backdropObject == null)
            {
                return false;
            }
            return _backdropObject.activeSelf;
        }
    }

    public event Action<BossRulePhase, BossGraphBlockType, Vector2> OnInsertBlockRequested;
    public event Action<Vector2> OnInsertEnrageTriggerRequested;
    public event Action<BossRulePhase> OnTidyLayoutRequested;
    public event Action<string> OnDuplicateBlockRequested;
    public event Action<string> OnDisconnectBlockRequested;
    public event Action<string> OnDeleteBlockRequested;

    public BossGraphContextMenu(ProceduralUiFactory ui)
    {
        _ui = ui;
    }

    public void Build(RectTransform canvasRect)
    {
        _canvasRect = canvasRect;

        RectTransform backdropRect = _ui.CreatePanel(
            "GraphContextMenuBackdrop",
            canvasRect,
            new Color(0f, 0f, 0f, 0.01f),
            true
        );
        ProceduralUiFactory.StretchFull(backdropRect);
        _backdropObject = backdropRect.gameObject;

        UnityEngine.UI.Button backdropButton = _backdropObject.AddComponent<UnityEngine.UI.Button>();
        backdropButton.transition = UnityEngine.UI.Selectable.Transition.None;
        backdropButton.onClick.AddListener(Close);

        _menuPanelRect = _ui.CreatePanel(
            "GraphContextMenuPanel",
            backdropRect,
            new Color(0.08f, 0.11f, 0.18f, 0.98f),
            true
        );
        _menuPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        _menuPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        _menuPanelRect.pivot = new Vector2(0f, 1f);
        _menuPanelRect.sizeDelta = new Vector2(MenuWidth, 0f);

        UnityEngine.UI.Outline outline = _menuPanelRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0.36f, 0.62f, 0.92f, 0.85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup rootLayout = _menuPanelRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(8, 8, 8, 8);
        rootLayout.spacing = 6f;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = _menuPanelRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        _headerText = _ui.CreateHeightLabel(
            "MenuHeader",
            "INSERT BLOCK",
            _menuPanelRect,
            12,
            FontStyle.Bold,
            new Color(0.62f, 0.82f, 0.98f, 1f),
            20f,
            TextAnchor.MiddleLeft
        );

        BuildWorkspaceSection(_menuPanelRect);
        BuildBlockSection(_menuPanelRect);
        Close();
    }

    public void OpenForWorkspace(BossRulePhase phase, Vector2 workspaceLocalPos, Vector2 screenPos, Camera eventCamera)
    {
        if (_backdropObject == null)
        {
            return;
        }

        _targetPhase = phase;
        _targetWorkspacePos = workspaceLocalPos;
        _targetBlockId = "";

        if (_headerText != null)
        {
            if (phase == BossRulePhase.EnragedOnly)
            {
                _headerText.text = "PHASE 2  -  INSERT BLOCK";
                _headerText.color = new Color(1.0f, 0.58f, 0.66f, 1f);
            }
            else
            {
                _headerText.text = "PHASE 1  -  INSERT BLOCK";
                _headerText.color = new Color(0.62f, 0.84f, 1.0f, 1f);
            }
        }

        if (_workspaceSectionObject != null)
        {
            _workspaceSectionObject.SetActive(true);
        }
        if (_enrageTriggerButtonObject != null)
        {
            _enrageTriggerButtonObject.SetActive(phase == BossRulePhase.EnragedOnly);
        }
        if (_blockSectionObject != null)
        {
            _blockSectionObject.SetActive(false);
        }

        ShowAtScreenPoint(screenPos, eventCamera);
    }

    public void OpenForBlock(string blockId, BossRulePhase phase, Vector2 screenPos, Camera eventCamera)
    {
        if (_backdropObject == null)
        {
            return;
        }

        _targetPhase = phase;
        _targetBlockId = blockId;

        if (_headerText != null)
        {
            _headerText.text = "BLOCK ACTIONS";
            _headerText.color = new Color(0.95f, 0.82f, 0.44f, 1f);
        }

        if (_workspaceSectionObject != null)
        {
            _workspaceSectionObject.SetActive(false);
        }
        if (_blockSectionObject != null)
        {
            _blockSectionObject.SetActive(true);
        }

        ShowAtScreenPoint(screenPos, eventCamera);
    }

    public void Close()
    {
        if (_backdropObject != null)
        {
            _backdropObject.SetActive(false);
        }
    }

    private void ShowAtScreenPoint(Vector2 screenPos, Camera eventCamera)
    {
        _backdropObject.SetActive(true);
        _backdropObject.transform.SetAsLastSibling();

        Canvas.ForceUpdateCanvases();

        Vector2 localPoint = Vector2.zero;
        if (_canvasRect != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, eventCamera, out localPoint);
            Rect bounds = _canvasRect.rect;
            float menuHeight = _menuPanelRect.rect.height;
            if (menuHeight < 120f)
            {
                menuHeight = 190f;
            }

            float maxX = bounds.xMax - MenuWidth - 10f;
            float minX = bounds.xMin + 10f;
            float minY = bounds.yMin + menuHeight + 10f;
            float maxY = bounds.yMax - 10f;

            localPoint.x = Mathf.Clamp(localPoint.x, minX, maxX);
            localPoint.y = Mathf.Clamp(localPoint.y, minY, maxY);
        }

        _menuPanelRect.anchoredPosition = localPoint;
    }

    private void BuildWorkspaceSection(Transform parent)
    {
        _workspaceSectionObject = CreateVerticalGroup("WorkspaceSection", parent);

        UnityEngine.UI.Button insertCondition = CreateMenuItem(
            "InsertConditionBtn",
            "Insert Condition (\"If...\")",
            _workspaceSectionObject.transform,
            new Color(0.14f, 0.34f, 0.46f, 1f),
            new Color(0.20f, 0.48f, 0.64f, 1f)
        );
        insertCondition.onClick.AddListener(HandleInsertCondition);

        UnityEngine.UI.Button insertEnrageOpener = CreateMenuItem(
            "InsertEnrageOpenerBtn",
            "Insert Enrage Opener (Once)",
            _workspaceSectionObject.transform,
            new Color(0.56f, 0.14f, 0.30f, 1f),
            new Color(0.76f, 0.22f, 0.42f, 1f)
        );
        insertEnrageOpener.onClick.AddListener(HandleInsertEnrageTrigger);
        _enrageTriggerButtonObject = insertEnrageOpener.gameObject;

        UnityEngine.UI.Button insertAction = CreateMenuItem(
            "InsertActionBtn",
            "Insert Action (\"Then...\")",
            _workspaceSectionObject.transform,
            new Color(0.18f, 0.28f, 0.50f, 1f),
            new Color(0.25f, 0.39f, 0.68f, 1f)
        );
        insertAction.onClick.AddListener(HandleInsertAction);

        UnityEngine.UI.Button insertModifier = CreateMenuItem(
            "InsertModifierBtn",
            "Insert Modifier (\"With...\")",
            _workspaceSectionObject.transform,
            new Color(0.42f, 0.30f, 0.12f, 1f),
            new Color(0.58f, 0.42f, 0.16f, 1f)
        );
        insertModifier.onClick.AddListener(HandleInsertModifier);

        UnityEngine.UI.Button tidyButton = CreateMenuItem(
            "TidyLayoutBtn",
            "Tidy Layout",
            _workspaceSectionObject.transform,
            new Color(0.18f, 0.22f, 0.30f, 1f),
            new Color(0.28f, 0.34f, 0.45f, 1f)
        );
        tidyButton.onClick.AddListener(HandleTidyLayout);
    }

    private void BuildBlockSection(Transform parent)
    {
        _blockSectionObject = CreateVerticalGroup("BlockSection", parent);

        UnityEngine.UI.Button duplicateBtn = CreateMenuItem(
            "DuplicateBlockBtn",
            "Duplicate Block",
            _blockSectionObject.transform,
            new Color(0.18f, 0.32f, 0.48f, 1f),
            new Color(0.24f, 0.44f, 0.64f, 1f)
        );
        duplicateBtn.onClick.AddListener(HandleDuplicateBlock);

        UnityEngine.UI.Button disconnectBtn = CreateMenuItem(
            "DisconnectBlockBtn",
            "Disconnect Wires",
            _blockSectionObject.transform,
            new Color(0.38f, 0.28f, 0.14f, 1f),
            new Color(0.52f, 0.38f, 0.18f, 1f)
        );
        disconnectBtn.onClick.AddListener(HandleDisconnectBlock);

        UnityEngine.UI.Button deleteBtn = CreateMenuItem(
            "DeleteBlockBtn",
            "Delete Block",
            _blockSectionObject.transform,
            new Color(0.52f, 0.16f, 0.18f, 1f),
            new Color(0.70f, 0.22f, 0.24f, 1f)
        );
        deleteBtn.onClick.AddListener(HandleDeleteBlock);
    }

    private GameObject CreateVerticalGroup(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();

        UnityEngine.UI.VerticalLayoutGroup layout = obj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 5f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return obj;
    }

    private UnityEngine.UI.Button CreateMenuItem(string name, string label, Transform parent, Color normalColor, Color hoverColor)
    {
        return _ui.CreateButton(
            name,
            label,
            parent,
            0f,
            32f,
            13,
            new Color(0.96f, 0.98f, 1f, 1f),
            normalColor,
            hoverColor,
            normalColor * 0.8f,
            false
        );
    }

    private void HandleInsertCondition()
    {
        Close();
        if (OnInsertBlockRequested != null)
        {
            OnInsertBlockRequested.Invoke(_targetPhase, BossGraphBlockType.Condition, _targetWorkspacePos);
        }
    }

    private void HandleInsertEnrageTrigger()
    {
        Close();
        if (OnInsertEnrageTriggerRequested != null)
        {
            OnInsertEnrageTriggerRequested.Invoke(_targetWorkspacePos);
        }
    }

    private void HandleInsertAction()
    {
        Close();
        if (OnInsertBlockRequested != null)
        {
            OnInsertBlockRequested.Invoke(_targetPhase, BossGraphBlockType.Action, _targetWorkspacePos);
        }
    }

    private void HandleInsertModifier()
    {
        Close();
        if (OnInsertBlockRequested != null)
        {
            OnInsertBlockRequested.Invoke(_targetPhase, BossGraphBlockType.Modifier, _targetWorkspacePos);
        }
    }

    private void HandleTidyLayout()
    {
        Close();
        if (OnTidyLayoutRequested != null)
        {
            OnTidyLayoutRequested.Invoke(_targetPhase);
        }
    }

    private void HandleDuplicateBlock()
    {
        string id = _targetBlockId;
        Close();
        if (OnDuplicateBlockRequested != null)
        {
            OnDuplicateBlockRequested.Invoke(id);
        }
    }

    private void HandleDisconnectBlock()
    {
        string id = _targetBlockId;
        Close();
        if (OnDisconnectBlockRequested != null)
        {
            OnDisconnectBlockRequested.Invoke(id);
        }
    }

    private void HandleDeleteBlock()
    {
        string id = _targetBlockId;
        Close();
        if (OnDeleteBlockRequested != null)
        {
            OnDeleteBlockRequested.Invoke(id);
        }
    }
}
