using UnityEngine;

public class CombatHudLockOnIndicator
{
    private const float AcquirePopDuration = 0.16f;
    private const float AcquirePopStartScale = 1.65f;
    private const float PulseSpeed = 5.2f;
    private const float PulseAmplitude = 0.06f;
    private const float RingRotateSpeedDeg = 42f;
    private const float BracketOffset = 20f;
    private const float BracketLength = 14f;
    private const float BracketThickness = 3.5f;

    private static readonly Color DefaultRingColor = new Color(0.97f, 0.90f, 0.68f, 0.94f);
    private static readonly Color Phase2RingColor = new Color(0.98f, 0.34f, 0.32f, 0.96f);
    private static readonly Color StaggerCoreRingColor = new Color(0.32f, 0.94f, 1.00f, 0.98f);
    private static readonly Color CenterPipColor = new Color(1.00f, 0.98f, 0.92f, 0.98f);
    private static readonly Color MarkerOutlineColor = new Color(0.05f, 0.03f, 0.03f, 0.95f);

    private RectTransform _canvasRect;
    private GameObject _rootObject;
    private RectTransform _rootRect;
    private RectTransform _outerRingRect;
    private UnityEngine.UI.Image[] _ringPartImages;
    private UnityEngine.UI.Image _centerPipImage;

    private float _spinAngle;
    private float _pulsePhase;
    private bool _hasColorCache;
    private Color _cachedRingColor;

    public GameObject RootObject
    {
        get { return _rootObject; }
    }

    public RectTransform RootRect
    {
        get { return _rootRect; }
    }

    public void Build(Transform hudRoot, RectTransform canvasRect, ProceduralUiFactory ui)
    {
        _canvasRect = canvasRect;

        _rootObject = new GameObject("LockOnIndicatorRoot");
        _rootObject.transform.SetParent(hudRoot, false);
        _rootRect = _rootObject.AddComponent<RectTransform>();
        _rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        _rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        _rootRect.pivot = new Vector2(0.5f, 0.5f);
        _rootRect.anchoredPosition = Vector2.zero;
        _rootRect.sizeDelta = new Vector2(56f, 56f);

        // Outer diamond bracket ring that rotates smoothly around the locked target
        GameObject ringObj = new GameObject("OuterDiamondRing");
        ringObj.transform.SetParent(_rootRect, false);
        _outerRingRect = ringObj.AddComponent<RectTransform>();
        _outerRingRect.anchorMin = new Vector2(0.5f, 0.5f);
        _outerRingRect.anchorMax = new Vector2(0.5f, 0.5f);
        _outerRingRect.pivot = new Vector2(0.5f, 0.5f);
        _outerRingRect.anchoredPosition = Vector2.zero;
        _outerRingRect.sizeDelta = new Vector2(52f, 52f);

        _ringPartImages = new UnityEngine.UI.Image[4];
        _ringPartImages[0] = CreateBracket("BracketTop", _outerRingRect, ui, new Vector2(0f, BracketOffset), new Vector2(BracketLength, BracketThickness));
        _ringPartImages[1] = CreateBracket("BracketBottom", _outerRingRect, ui, new Vector2(0f, -BracketOffset), new Vector2(BracketLength, BracketThickness));
        _ringPartImages[2] = CreateBracket("BracketLeft", _outerRingRect, ui, new Vector2(-BracketOffset, 0f), new Vector2(BracketThickness, BracketLength));
        _ringPartImages[3] = CreateBracket("BracketRight", _outerRingRect, ui, new Vector2(BracketOffset, 0f), new Vector2(BracketThickness, BracketLength));

        // Inner rotated diamond pip so the exact lock anchor reads sharply on bright and dark backdrops
        RectTransform pipRect = ui.CreatePanel("CenterDiamondPip", _rootRect, CenterPipColor, false);
        pipRect.anchorMin = new Vector2(0.5f, 0.5f);
        pipRect.anchorMax = new Vector2(0.5f, 0.5f);
        pipRect.pivot = new Vector2(0.5f, 0.5f);
        pipRect.anchoredPosition = Vector2.zero;
        pipRect.sizeDelta = new Vector2(9f, 9f);
        pipRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        CombatHudBarBuilder.AddOutlineBorder(pipRect.gameObject, MarkerOutlineColor, 2f);
        _centerPipImage = pipRect.GetComponent<UnityEngine.UI.Image>();

        SetVisible(false);
    }

    public void UpdateIndicator(
        float unscaledDt,
        Camera worldCamera,
        PlayerLockOn playerLockOn,
        bool isSuppressed)
    {
        if (_rootObject == null || _rootRect == null || _canvasRect == null)
        {
            return;
        }

        if (isSuppressed == true || worldCamera == null || playerLockOn == null || playerLockOn.IsLockedOn == false)
        {
            SetVisible(false);
            return;
        }

        Vector3 targetWorldPos;
        if (playerLockOn.TryGetLockWorldPosition(out targetWorldPos) == false)
        {
            SetVisible(false);
            return;
        }

        Vector3 screenPoint = worldCamera.WorldToScreenPoint(targetWorldPos);
        if (screenPoint.z <= 0.1f)
        {
            SetVisible(false);
            return;
        }

        Vector2 localPoint;
        bool projected = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            new Vector2(screenPoint.x, screenPoint.y),
            null,
            out localPoint
        );

        if (projected == false)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        _rootRect.anchoredPosition = localPoint;

        _pulsePhase = _pulsePhase + (unscaledDt * PulseSpeed);
        _spinAngle = _spinAngle + (unscaledDt * RingRotateSpeedDeg);
        if (_spinAngle >= 360f)
        {
            _spinAngle = _spinAngle - 360f;
        }

        float timeSinceAcquire = Time.unscaledTime - playerLockOn.LockAcquireTime;
        float popScale = 1f;
        if (timeSinceAcquire >= 0f && timeSinceAcquire < AcquirePopDuration)
        {
            float t = Mathf.Clamp01(timeSinceAcquire / AcquirePopDuration);
            float inv = 1f - t;
            popScale = Mathf.Lerp(1f, AcquirePopStartScale, inv * inv);
        }

        float pulseScale = 1f + (Mathf.Sin(_pulsePhase) * PulseAmplitude);
        float finalScale = popScale * pulseScale;
        _rootRect.localScale = new Vector3(finalScale, finalScale, 1f);

        if (_outerRingRect != null)
        {
            _outerRingRect.localRotation = Quaternion.Euler(0f, 0f, 45f + _spinAngle);
        }

        Color targetRingColor = ResolveRingColor(playerLockOn.CurrentTarget);
        ApplyRingColor(targetRingColor);
    }

    public void SetVisible(bool visible)
    {
        if (_rootObject != null && _rootObject.activeSelf != visible)
        {
            _rootObject.SetActive(visible);
        }
    }

    private Color ResolveRingColor(LockOnTarget target)
    {
        if (target != null)
        {
            if (target.IsStaggeredWeakpoint == true)
            {
                return StaggerCoreRingColor;
            }

            if (target.IsBossPhase2 == true)
            {
                return Phase2RingColor;
            }
        }

        return DefaultRingColor;
    }

    private void ApplyRingColor(Color color)
    {
        if (_ringPartImages == null)
        {
            return;
        }

        if (_hasColorCache == true
            && Mathf.Abs(_cachedRingColor.r - color.r) < 0.002f
            && Mathf.Abs(_cachedRingColor.g - color.g) < 0.002f
            && Mathf.Abs(_cachedRingColor.b - color.b) < 0.002f)
        {
            return;
        }

        _cachedRingColor = color;
        _hasColorCache = true;

        for (int i = 0; i < _ringPartImages.Length; i++)
        {
            if (_ringPartImages[i] != null)
            {
                _ringPartImages[i].color = color;
            }
        }
    }

    private UnityEngine.UI.Image CreateBracket(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Vector2 anchoredPos,
        Vector2 size)
    {
        RectTransform rect = ui.CreatePanel(objectName, parent, DefaultRingColor, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        CombatHudBarBuilder.AddOutlineBorder(rect.gameObject, MarkerOutlineColor, 1.5f);
        return rect.GetComponent<UnityEngine.UI.Image>();
    }
}
