using UnityEngine;
using UnityEngine.InputSystem;

public class BossBuilderTooltipOverlay
{
    private const float TooltipWidth = 286f;
    private const float HoverDelaySeconds = 0.16f;
    private const float CursorOffsetX = 16f;
    private const float CursorOffsetY = -18f;
    private const float ScreenEdgePadding = 10f;

    private RectTransform _canvasRect;
    private GameObject _panelObject;
    private RectTransform _panelRect;
    private UnityEngine.UI.Text _titleText;
    private UnityEngine.UI.Text _bodyText;

    private BossBuilderTooltipTarget _hoveredTarget;
    private float _hoverElapsed;
    private bool _isVisible;
    private string _displayedTitle = "";
    private string _displayedBody = "";

    public bool IsVisible
    {
        get { return _isVisible; }
    }

    public string CurrentTitle
    {
        get { return _displayedTitle; }
    }

    public string CurrentBody
    {
        get { return _displayedBody; }
    }

    public void Build(RectTransform canvasRect, ProceduralUiFactory ui)
    {
        _canvasRect = canvasRect;

        _panelRect = ui.CreatePanel("BossBuilderTooltipPanel", canvasRect, new Color(0.06f, 0.09f, 0.15f, 0.97f), false);
        _panelObject = _panelRect.gameObject;
        _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        _panelRect.pivot = new Vector2(0f, 1f);
        _panelRect.sizeDelta = new Vector2(TooltipWidth, 0f);

        UnityEngine.UI.Outline outline = _panelObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0.38f, 0.72f, 0.98f, 0.90f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        CanvasGroup group = _panelObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        UnityEngine.UI.VerticalLayoutGroup layout = _panelObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 8, 8);
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = _panelObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        _titleText = CreateWrappingText("TooltipTitle", _panelRect, ui.UiFont, 13, FontStyle.Bold, new Color(0.62f, 0.86f, 1.0f, 1f));
        _bodyText = CreateWrappingText("TooltipBody", _panelRect, ui.UiFont, 12, FontStyle.Normal, new Color(0.90f, 0.93f, 0.98f, 1f));

        Hide();
    }

    public void NotifyPointerEnter(BossBuilderTooltipTarget target)
    {
        if (target == null || string.IsNullOrEmpty(target.Body) == true)
        {
            return;
        }

        _hoveredTarget = target;
        _hoverElapsed = 0f;

        if (_isVisible == true)
        {
            ShowForTarget(target);
        }
    }

    public void NotifyPointerExit(BossBuilderTooltipTarget target)
    {
        if (_hoveredTarget == target)
        {
            Hide();
        }
    }

    public void NotifyTargetContentChanged(BossBuilderTooltipTarget target)
    {
        if (_isVisible == true && _hoveredTarget == target && target != null)
        {
            ShowForTarget(target);
        }
    }

    public void Tick(float deltaTime, bool suppressTooltip)
    {
        if (_panelObject == null)
        {
            return;
        }

        if (suppressTooltip == true || _hoveredTarget == null || _hoveredTarget.isActiveAndEnabled == false)
        {
            if (_isVisible == true || _hoveredTarget != null)
            {
                Hide();
            }
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.isPressed == true || mouse.rightButton.isPressed == true))
        {
            if (_isVisible == true)
            {
                Hide();
            }
            return;
        }

        if (_isVisible == false)
        {
            _hoverElapsed = _hoverElapsed + deltaTime;
            if (_hoverElapsed >= HoverDelaySeconds)
            {
                ShowForTarget(_hoveredTarget);
            }
            return;
        }

        PositionNearPointer();
    }

    public void ForceShowForTarget(BossBuilderTooltipTarget target)
    {
        if (target == null || _panelObject == null)
        {
            return;
        }

        _hoveredTarget = target;
        ShowForTarget(target);
    }

    public void Hide()
    {
        _hoveredTarget = null;
        _hoverElapsed = 0f;
        _isVisible = false;
        if (_panelObject != null && _panelObject.activeSelf == true)
        {
            _panelObject.SetActive(false);
        }
    }

    private void ShowForTarget(BossBuilderTooltipTarget target)
    {
        if (_panelObject == null || target == null)
        {
            return;
        }

        string title = target.Title;
        string body = target.Body;
        if (string.IsNullOrEmpty(body) == true)
        {
            Hide();
            return;
        }

        if (_titleText != null)
        {
            bool hasTitle = string.IsNullOrEmpty(title) == false;
            if (_titleText.gameObject.activeSelf != hasTitle)
            {
                _titleText.gameObject.SetActive(hasTitle);
            }
            if (_displayedTitle != title)
            {
                _displayedTitle = title;
                _titleText.text = title;
            }
        }

        if (_bodyText != null && _displayedBody != body)
        {
            _displayedBody = body;
            _bodyText.text = body;
        }

        if (_panelObject.activeSelf == false)
        {
            _panelObject.SetActive(true);
        }
        _panelObject.transform.SetAsLastSibling();
        _isVisible = true;

        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_panelRect);
        PositionNearPointer();
    }

    private void PositionNearPointer()
    {
        if (_canvasRect == null || _panelRect == null)
        {
            return;
        }

        Vector2 screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            screenPos = mouse.position.ReadValue();
        }

        Vector2 localPointer;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out localPointer) == false)
        {
            return;
        }

        Rect bounds = _canvasRect.rect;
        float panelW = TooltipWidth;
        float panelH = _panelRect.rect.height;
        if (panelH < 40f)
        {
            panelH = 72f;
        }

        float posX = localPointer.x + CursorOffsetX;
        float posY = localPointer.y + CursorOffsetY;

        if ((posX + panelW + ScreenEdgePadding) > bounds.xMax)
        {
            posX = localPointer.x - panelW - CursorOffsetX;
        }

        if ((posY - panelH - ScreenEdgePadding) < bounds.yMin)
        {
            posY = localPointer.y + panelH + 14f;
        }

        float minX = bounds.xMin + ScreenEdgePadding;
        float maxX = bounds.xMax - panelW - ScreenEdgePadding;
        float minY = bounds.yMin + panelH + ScreenEdgePadding;
        float maxY = bounds.yMax - ScreenEdgePadding;

        posX = Mathf.Clamp(posX, minX, maxX);
        posY = Mathf.Clamp(posY, minY, maxY);
        _panelRect.anchoredPosition = new Vector2(posX, posY);
    }

    private UnityEngine.UI.Text CreateWrappingText(
        string objectName,
        Transform parent,
        Font font,
        int fontSize,
        FontStyle fontStyle,
        Color color)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();

        UnityEngine.UI.Text text = obj.AddComponent<UnityEngine.UI.Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
