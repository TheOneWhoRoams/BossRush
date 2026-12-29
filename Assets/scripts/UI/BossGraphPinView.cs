using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class BossGraphPinView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private string _blockId = "";
    private BossGraphLinkKind _linkKind;
    private bool _isOutput;
    private BossRulePhase _rulePhase;

    private RectTransform _rectTransform;
    private UnityEngine.UI.Image _backgroundImage;
    private UnityEngine.UI.Image _dotImage;
    private Color _baseColor;
    private Color _connectedColor;
    private Color _highlightColor;

    private bool _hasVisualStateCache;
    private Color _cachedBgColor;
    private Color _cachedDotColor;

    public string BlockId { get { return _blockId; } }
    public BossGraphLinkKind LinkKind { get { return _linkKind; } }
    public bool IsOutput { get { return _isOutput; } }
    public BossRulePhase RulePhase { get { return _rulePhase; } }
    public RectTransform PinRect { get { return _rectTransform; } }

    public event Action<BossGraphPinView, PointerEventData> OnPinPointerDown;
    public event Action<BossGraphPinView, PointerEventData> OnPinDrag;
    public event Action<BossGraphPinView, PointerEventData> OnPinPointerUp;
    public event Action<BossGraphPinView> OnPinRightClicked;

    public void Initialize(
        string blockId,
        BossGraphLinkKind linkKind,
        bool isOutput,
        BossRulePhase rulePhase,
        string labelText,
        Color baseColor,
        Color connectedColor,
        Color highlightColor,
        ProceduralUiFactory ui,
        float preferredWidth)
    {
        _blockId = blockId;
        _linkKind = linkKind;
        _isOutput = isOutput;
        _rulePhase = rulePhase;
        _baseColor = baseColor;
        _connectedColor = connectedColor;
        _highlightColor = highlightColor;

        _rectTransform = GetComponent<RectTransform>();
        if (_rectTransform == null)
        {
            _rectTransform = gameObject.AddComponent<RectTransform>();
        }

        UnityEngine.UI.LayoutElement elem = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        elem.preferredWidth = preferredWidth;
        elem.minWidth = preferredWidth;
        elem.preferredHeight = 24f;
        elem.minHeight = 24f;

        _backgroundImage = gameObject.AddComponent<UnityEngine.UI.Image>();
        _backgroundImage.sprite = ui.WhiteSprite;
        _backgroundImage.color = _baseColor;
        _backgroundImage.raycastTarget = true;

        UnityEngine.UI.HorizontalLayoutGroup layout = gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        layout.padding = new RectOffset(6, 6, 2, 2);
        layout.spacing = 5f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        if (_isOutput == false)
        {
            BuildSocketDot(ui);
            BuildPinLabel(ui, labelText);
        }
        else
        {
            BuildPinLabel(ui, labelText);
            BuildSocketDot(ui);
        }

        SetVisualState(false, false, false);
    }

    public void SetVisualState(bool isConnected, bool isValidTarget, bool isActiveSource)
    {
        if (_backgroundImage == null || _dotImage == null)
        {
            return;
        }

        Color targetBg;
        Color targetDot;
        if (isActiveSource == true)
        {
            targetBg = _highlightColor;
            targetDot = Color.white;
        }
        else if (isValidTarget == true)
        {
            targetBg = Color.Lerp(_baseColor, _highlightColor, 0.72f);
            targetDot = new Color(1f, 0.96f, 0.72f, 1f);
        }
        else if (isConnected == true)
        {
            targetBg = _connectedColor;
            targetDot = Color.white;
        }
        else
        {
            targetBg = _baseColor;
            targetDot = new Color(0.84f, 0.90f, 0.98f, 0.85f);
        }

        if (_hasVisualStateCache == false || _cachedBgColor != targetBg)
        {
            _cachedBgColor = targetBg;
            _backgroundImage.color = targetBg;
        }

        if (_hasVisualStateCache == false || _cachedDotColor != targetDot)
        {
            _cachedDotColor = targetDot;
            _dotImage.color = targetDot;
        }

        _hasVisualStateCache = true;
    }

    public Vector2 GetCenterInRect(RectTransform targetRect)
    {
        if (_rectTransform == null || targetRect == null)
        {
            return Vector2.zero;
        }

        Vector3 worldPoint = _rectTransform.TransformPoint(_rectTransform.rect.center);
        Vector3 localPoint = targetRect.InverseTransformPoint(worldPoint);
        return new Vector2(localPoint.x, localPoint.y);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData == null)
        {
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (OnPinRightClicked != null)
            {
                OnPinRightClicked.Invoke(this);
            }
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (OnPinPointerDown != null)
            {
                OnPinPointerDown.Invoke(this, eventData);
            }
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (OnPinDrag != null)
        {
            OnPinDrag.Invoke(this, eventData);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (OnPinPointerUp != null)
        {
            OnPinPointerUp.Invoke(this, eventData);
        }
    }

    private void BuildSocketDot(ProceduralUiFactory ui)
    {
        GameObject dotObj = new GameObject("SocketDot");
        dotObj.transform.SetParent(transform, false);
        dotObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement elem = dotObj.AddComponent<UnityEngine.UI.LayoutElement>();
        elem.preferredWidth = 10f;
        elem.minWidth = 10f;
        elem.preferredHeight = 10f;
        elem.minHeight = 10f;

        _dotImage = dotObj.AddComponent<UnityEngine.UI.Image>();
        _dotImage.sprite = ui.WhiteSprite;
        _dotImage.color = Color.white;
        _dotImage.raycastTarget = false;
    }

    private void BuildPinLabel(ProceduralUiFactory ui, string labelText)
    {
        GameObject textObj = new GameObject("PinLabel");
        textObj.transform.SetParent(transform, false);
        textObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement elem = textObj.AddComponent<UnityEngine.UI.LayoutElement>();
        elem.flexibleWidth = 1f;
        elem.preferredHeight = 18f;

        UnityEngine.UI.Text text = textObj.AddComponent<UnityEngine.UI.Text>();
        text.font = ui.UiFont;
        text.text = labelText;
        text.fontSize = 11;
        text.fontStyle = FontStyle.Bold;
        text.color = new Color(0.96f, 0.98f, 1f, 1f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }
}
