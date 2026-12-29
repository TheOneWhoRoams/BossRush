using UnityEngine;

public class CombatHudLayout
{
    private const int MaxFlaskPips = 8;

    private GameObject _canvasObject;
    private GameObject _gameplayHudRoot;

    // Player top-left elements
    private RectTransform _playerClusterRect;
    private RectTransform _playerHealthFillRect;
    private RectTransform _playerHealthTrailRect;
    private UnityEngine.UI.Text _playerHealthText;
    private RectTransform _playerStaminaFillRect;
    private UnityEngine.UI.Image _playerStaminaFillImage;

    // Flask cluster under stamina
    private RectTransform _flaskContainerRect;
    private UnityEngine.UI.Image[] _flaskBodyImages;
    private UnityEngine.UI.Image[] _flaskCorkImages;
    private GameObject[] _flaskPipObjects;
    private UnityEngine.UI.Text _flaskCountText;

    // Boss bottom 3/4-width elements
    private RectTransform _bossClusterRect;
    private UnityEngine.UI.Text _bossNameText;
    private GameObject _enragedBadgeObject;
    private RectTransform _bossHealthFillRect;
    private UnityEngine.UI.Image _bossHealthFillImage;
    private RectTransform _bossHealthTrailRect;
    private GameObject _bossPoiseFrameObject;
    private RectTransform _bossPoiseFillRect;

    // Center aiming reticle & charge bar
    private GameObject _reticleRootObject;
    private RectTransform _chargeFillRect;
    private UnityEngine.UI.Image _chargeFillImage;
    private UnityEngine.UI.Image[] _reticleTickImages;

    // Subtle corner hotkey hint
    private GameObject _hintRootObject;

    // Outcome / Pause overlay
    private GameObject _overlayRootObject;
    private CanvasGroup _overlayCanvasGroup;
    private UnityEngine.UI.Outline _overlayCardOutline;
    private UnityEngine.UI.Image _overlayTopRule;
    private UnityEngine.UI.Image _overlayBottomRule;
    private UnityEngine.UI.Text _overlayTitleText;
    private UnityEngine.UI.Text _overlaySubtitleText;
    private UnityEngine.UI.Text _overlayStatsText;
    private UnityEngine.UI.Button _resumeButton;
    private UnityEngine.UI.Button _retryButton;
    private UnityEngine.UI.Button _editBossButton;
    private UnityEngine.UI.Button _mainMenuButton;

    public GameObject GameplayHudRoot { get { return _gameplayHudRoot; } }
    public RectTransform PlayerClusterRect { get { return _playerClusterRect; } }
    public RectTransform BossClusterRect { get { return _bossClusterRect; } }
    public RectTransform FlaskContainerRect { get { return _flaskContainerRect; } }
    public GameObject ReticleRootObject { get { return _reticleRootObject; } }
    public GameObject OverlayRootObject { get { return _overlayRootObject; } }
    public CanvasGroup OverlayCanvasGroup { get { return _overlayCanvasGroup; } }
    public UnityEngine.UI.Button ResumeButton { get { return _resumeButton; } }
    public UnityEngine.UI.Button RetryButton { get { return _retryButton; } }
    public UnityEngine.UI.Button EditBossButton { get { return _editBossButton; } }
    public UnityEngine.UI.Button MainMenuButton { get { return _mainMenuButton; } }

    public void Build(Transform parent, ProceduralUiFactory ui, int maxFlaskCount, bool showBossPoise)
    {
        _canvasObject = ui.CreateOverlayCanvas(
            "CombatHudCanvas",
            parent,
            CombatHudTheme.ReferenceWidth,
            CombatHudTheme.ReferenceHeight
        );

        Canvas canvasComp = _canvasObject.GetComponent<Canvas>();
        if (canvasComp != null)
        {
            canvasComp.sortingOrder = 10;
        }

        _gameplayHudRoot = new GameObject("GameplayHudRoot");
        _gameplayHudRoot.transform.SetParent(_canvasObject.transform, false);
        RectTransform hudRootRect = _gameplayHudRoot.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(hudRootRect);

        BuildPlayerTopLeftCluster(_gameplayHudRoot.transform, ui, maxFlaskCount);
        BuildBossBottomCluster(_gameplayHudRoot.transform, ui, showBossPoise);
        BuildCenterReticle(_gameplayHudRoot.transform, ui);
        BuildCornerHint(_gameplayHudRoot.transform, ui);
        BuildOutcomeOverlay(_canvasObject.transform, ui);

        SetReticleVisible(false);
        SetOverlayVisible(false);
    }

    public void SetGameplayHudVisible(bool visible)
    {
        if (_gameplayHudRoot != null)
        {
            _gameplayHudRoot.SetActive(visible);
        }
    }

    public void SetBossClusterVisible(bool visible)
    {
        if (_bossClusterRect != null)
        {
            _bossClusterRect.gameObject.SetActive(visible);
        }
    }

    public void SetPlayerHealth(float fillRatio, float trailRatio, int currentHp, int maxHp)
    {
        SetHorizontalBarRatio(_playerHealthFillRect, fillRatio);
        SetHorizontalBarRatio(_playerHealthTrailRect, trailRatio);

        if (_playerHealthText != null)
        {
            _playerHealthText.text = currentHp.ToString() + " / " + maxHp.ToString();
        }
    }

    public void SetPlayerHealthRatiosOnly(float fillRatio, float trailRatio)
    {
        SetHorizontalBarRatio(_playerHealthFillRect, fillRatio);
        SetHorizontalBarRatio(_playerHealthTrailRect, trailRatio);
    }

    public void SetPlayerStamina(float fillRatio, bool isDepletedOrLow)
    {
        SetHorizontalBarRatio(_playerStaminaFillRect, fillRatio);

        if (_playerStaminaFillImage != null)
        {
            if (isDepletedOrLow == true)
            {
                _playerStaminaFillImage.color = CombatHudTheme.StaminaLowFill;
            }
            else
            {
                _playerStaminaFillImage.color = CombatHudTheme.StaminaFill;
            }
        }
    }

    public void SetFlasks(int currentFlasks, int maxFlasks)
    {
        if (_flaskPipObjects != null)
        {
            int clampedMax = Mathf.Clamp(maxFlasks, 0, _flaskPipObjects.Length);
            for (int i = 0; i < _flaskPipObjects.Length; i++)
            {
                bool showPip = i < clampedMax;
                if (_flaskPipObjects[i] != null)
                {
                    _flaskPipObjects[i].SetActive(showPip);
                }

                if (showPip == false)
                {
                    continue;
                }

                bool isFull = i < currentFlasks;
                if (_flaskBodyImages[i] != null)
                {
                    if (isFull == true)
                    {
                        _flaskBodyImages[i].color = CombatHudTheme.FlaskFullFill;
                    }
                    else
                    {
                        _flaskBodyImages[i].color = CombatHudTheme.FlaskEmptyFill;
                    }
                }

                if (_flaskCorkImages[i] != null)
                {
                    if (isFull == true)
                    {
                        _flaskCorkImages[i].color = CombatHudTheme.FlaskCorkFull;
                    }
                    else
                    {
                        _flaskCorkImages[i].color = CombatHudTheme.FlaskCorkEmpty;
                    }
                }
            }
        }

        if (_flaskCountText != null)
        {
            _flaskCountText.text = currentFlasks.ToString() + " / " + maxFlasks.ToString();
            if (currentFlasks <= 0)
            {
                _flaskCountText.color = CombatHudTheme.SecondaryText;
            }
            else
            {
                _flaskCountText.color = CombatHudTheme.PrimaryText;
            }
        }
    }

    public void SetBossName(string displayName)
    {
        if (_bossNameText != null)
        {
            _bossNameText.text = displayName;
        }
    }

    public void SetBossPhase2(bool isPhase2)
    {
        if (_enragedBadgeObject != null)
        {
            _enragedBadgeObject.SetActive(isPhase2);
        }

        if (_bossHealthFillImage != null)
        {
            if (isPhase2 == true)
            {
                _bossHealthFillImage.color = CombatHudTheme.BossHealthPhase2;
            }
            else
            {
                _bossHealthFillImage.color = CombatHudTheme.BossHealthPhase1;
            }
        }
    }

    public void SetBossHealth(float fillRatio, float trailRatio)
    {
        SetHorizontalBarRatio(_bossHealthFillRect, fillRatio);
        SetHorizontalBarRatio(_bossHealthTrailRect, trailRatio);
    }

    public void SetBossPoise(float fillRatio)
    {
        SetHorizontalBarRatio(_bossPoiseFillRect, fillRatio);
    }

    public void SetBossPoiseVisible(bool visible)
    {
        if (_bossPoiseFrameObject != null)
        {
            _bossPoiseFrameObject.SetActive(visible);
        }
    }

    public void SetReticleVisible(bool visible)
    {
        if (_reticleRootObject != null)
        {
            _reticleRootObject.SetActive(visible);
        }
    }

    public void SetRangedCharge(float progress, bool isReady)
    {
        SetHorizontalBarRatio(_chargeFillRect, progress);

        Color barColor;
        Color tickColor;
        if (isReady == true)
        {
            barColor = CombatHudTheme.ChargeReadyColor;
            tickColor = CombatHudTheme.ChargeReadyColor;
        }
        else
        {
            barColor = Color.Lerp(CombatHudTheme.ChargeStartColor, CombatHudTheme.ChargeReadyColor, progress * 0.65f);
            tickColor = CombatHudTheme.ReticleColor;
        }

        if (_chargeFillImage != null)
        {
            _chargeFillImage.color = barColor;
        }

        if (_reticleTickImages != null)
        {
            for (int i = 0; i < _reticleTickImages.Length; i++)
            {
                if (_reticleTickImages[i] != null)
                {
                    _reticleTickImages[i].color = tickColor;
                }
            }
        }
    }

    public void SetOverlayVisible(bool visible)
    {
        if (_overlayRootObject != null)
        {
            _overlayRootObject.SetActive(visible);
        }
    }

    public void SetOverlayAlpha(float alpha)
    {
        if (_overlayCanvasGroup != null)
        {
            _overlayCanvasGroup.alpha = Mathf.Clamp01(alpha);
        }
    }

    public void ConfigureOverlay(
        string title,
        string subtitle,
        string statsLine,
        Color accentColor,
        bool showResumeButton)
    {
        if (_overlayTitleText != null)
        {
            _overlayTitleText.text = title;
            _overlayTitleText.color = accentColor;
        }

        if (_overlaySubtitleText != null)
        {
            _overlaySubtitleText.text = subtitle;
        }

        if (_overlayStatsText != null)
        {
            _overlayStatsText.text = statsLine;
        }

        if (_overlayTopRule != null)
        {
            _overlayTopRule.color = accentColor;
        }

        if (_overlayBottomRule != null)
        {
            _overlayBottomRule.color = accentColor;
        }

        if (_overlayCardOutline != null)
        {
            _overlayCardOutline.effectColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.55f);
        }

        if (_resumeButton != null)
        {
            _resumeButton.gameObject.SetActive(showResumeButton);
        }
    }

    private void BuildPlayerTopLeftCluster(Transform parent, ProceduralUiFactory ui, int maxFlaskCount)
    {
        GameObject clusterObj = new GameObject("PlayerHudCluster");
        clusterObj.transform.SetParent(parent, false);

        _playerClusterRect = clusterObj.AddComponent<RectTransform>();
        _playerClusterRect.anchorMin = new Vector2(0f, 1f);
        _playerClusterRect.anchorMax = new Vector2(0f, 1f);
        _playerClusterRect.pivot = new Vector2(0f, 1f);
        _playerClusterRect.anchoredPosition = new Vector2(CombatHudTheme.EdgeMarginX, -CombatHudTheme.TopMarginY);
        _playerClusterRect.sizeDelta = new Vector2(CombatHudTheme.PlayerHealthWidth + 16f, 120f);

        // 1. Health bar
        UnityEngine.UI.Image unusedHealthImage;
        BuildResourceBar(
            "PlayerHealthBar",
            _playerClusterRect,
            ui,
            new Vector2(0f, 0f),
            CombatHudTheme.PlayerHealthWidth,
            CombatHudTheme.PlayerHealthHeight,
            CombatHudTheme.PlayerHealthFill,
            true,
            out _playerHealthFillRect,
            out unusedHealthImage,
            out _playerHealthTrailRect
        );

        _playerHealthText = CreateShadowedLabel(
            "PlayerHealthText",
            _playerHealthFillRect.parent,
            ui.UiFont,
            "100 / 100",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleRight
        );
        RectTransform hpTextRect = _playerHealthText.rectTransform;
        ProceduralUiFactory.StretchFull(hpTextRect);
        hpTextRect.offsetMin = new Vector2(8f, 0f);
        hpTextRect.offsetMax = new Vector2(-8f, 0f);

        // 2. Stamina bar directly beneath Health
        float staminaY = -(CombatHudTheme.PlayerHealthHeight + CombatHudTheme.PlayerBarGap);
        RectTransform unusedStaminaTrail;
        BuildResourceBar(
            "PlayerStaminaBar",
            _playerClusterRect,
            ui,
            new Vector2(0f, staminaY),
            CombatHudTheme.PlayerStaminaWidth,
            CombatHudTheme.PlayerStaminaHeight,
            CombatHudTheme.StaminaFill,
            false,
            out _playerStaminaFillRect,
            out _playerStaminaFillImage,
            out unusedStaminaTrail
        );

        // 3. Flask pips + count tucked directly underneath Stamina
        float flaskY = staminaY - CombatHudTheme.PlayerStaminaHeight - CombatHudTheme.FlaskTopGap;
        BuildFlaskCluster(_playerClusterRect, ui, flaskY, maxFlaskCount);
    }

    private void BuildFlaskCluster(Transform parent, ProceduralUiFactory ui, float topOffsetY, int maxFlaskCount)
    {
        int clampedMax = Mathf.Clamp(maxFlaskCount, 1, MaxFlaskPips);
        float pipsTotalWidth = (clampedMax * CombatHudTheme.FlaskPipWidth) + ((clampedMax - 1) * CombatHudTheme.FlaskPipSpacing);
        float panelWidth = 12f + pipsTotalWidth + 14f + 58f + 46f + 10f;

        _flaskContainerRect = ui.CreatePanel("FlaskCluster", parent, CombatHudTheme.FlaskBacking, false);
        _flaskContainerRect.anchorMin = new Vector2(0f, 1f);
        _flaskContainerRect.anchorMax = new Vector2(0f, 1f);
        _flaskContainerRect.pivot = new Vector2(0f, 1f);
        _flaskContainerRect.anchoredPosition = new Vector2(0f, topOffsetY);
        _flaskContainerRect.sizeDelta = new Vector2(panelWidth, CombatHudTheme.FlaskPanelHeight);

        AddOutlineBorder(_flaskContainerRect.gameObject, CombatHudTheme.FrameBorder, 1f);

        _flaskPipObjects = new GameObject[MaxFlaskPips];
        _flaskBodyImages = new UnityEngine.UI.Image[MaxFlaskPips];
        _flaskCorkImages = new UnityEngine.UI.Image[MaxFlaskPips];

        float cursorX = 12f;
        for (int i = 0; i < MaxFlaskPips; i++)
        {
            RectTransform pipRoot = ui.CreatePanel("FlaskPip_" + i.ToString(), _flaskContainerRect, CombatHudTheme.FrameOuter, false);
            pipRoot.anchorMin = new Vector2(0f, 0.5f);
            pipRoot.anchorMax = new Vector2(0f, 0.5f);
            pipRoot.pivot = new Vector2(0f, 0.5f);
            pipRoot.anchoredPosition = new Vector2(cursorX, -1f);
            pipRoot.sizeDelta = new Vector2(CombatHudTheme.FlaskPipWidth, CombatHudTheme.FlaskPipHeight);

            // Tiny cork/neck cap on top of each flask pip
            RectTransform corkRect = ui.CreatePanel("Cork", pipRoot, CombatHudTheme.FlaskCorkFull, false);
            corkRect.anchorMin = new Vector2(0.5f, 1f);
            corkRect.anchorMax = new Vector2(0.5f, 1f);
            corkRect.pivot = new Vector2(0.5f, 1f);
            corkRect.anchoredPosition = new Vector2(0f, 2f);
            corkRect.sizeDelta = new Vector2(8f, 5f);

            // Inner glowing potion fill
            RectTransform bodyRect = ui.CreatePanel("Liquid", pipRoot, CombatHudTheme.FlaskFullFill, false);
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(2f, 2f);
            bodyRect.offsetMax = new Vector2(-2f, -4f);

            _flaskPipObjects[i] = pipRoot.gameObject;
            _flaskBodyImages[i] = bodyRect.GetComponent<UnityEngine.UI.Image>();
            _flaskCorkImages[i] = corkRect.GetComponent<UnityEngine.UI.Image>();

            pipRoot.gameObject.SetActive(i < clampedMax);
            cursorX = cursorX + CombatHudTheme.FlaskPipWidth + CombatHudTheme.FlaskPipSpacing;
        }

        float countX = 12f + pipsTotalWidth + 14f;
        _flaskCountText = CreateShadowedLabel(
            "FlaskCountText",
            _flaskContainerRect,
            ui.UiFont,
            clampedMax.ToString() + " / " + clampedMax.ToString(),
            CombatHudTheme.FlaskCountFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleLeft
        );
        RectTransform countRect = _flaskCountText.rectTransform;
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(0f, 1f);
        countRect.pivot = new Vector2(0f, 0.5f);
        countRect.anchoredPosition = new Vector2(countX, 0f);
        countRect.sizeDelta = new Vector2(58f, 0f);

        UnityEngine.UI.Text tabHint = CreateShadowedLabel(
            "FlaskKeyHint",
            _flaskContainerRect,
            ui.UiFont,
            "[Tab]",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.SecondaryText,
            TextAnchor.MiddleRight
        );
        RectTransform tabRect = tabHint.rectTransform;
        tabRect.anchorMin = new Vector2(1f, 0f);
        tabRect.anchorMax = new Vector2(1f, 1f);
        tabRect.pivot = new Vector2(1f, 0.5f);
        tabRect.anchoredPosition = new Vector2(-10f, 0f);
        tabRect.sizeDelta = new Vector2(46f, 0f);
    }

    private void BuildBossBottomCluster(Transform parent, ProceduralUiFactory ui, bool showBossPoise)
    {
        float clusterHeight = 32f + CombatHudTheme.BossNameGap + CombatHudTheme.BossHealthHeight + 4f + CombatHudTheme.BossPoiseHeight;

        GameObject clusterObj = new GameObject("BossHudCluster");
        clusterObj.transform.SetParent(parent, false);

        _bossClusterRect = clusterObj.AddComponent<RectTransform>();
        _bossClusterRect.anchorMin = new Vector2(0.5f, 0f);
        _bossClusterRect.anchorMax = new Vector2(0.5f, 0f);
        _bossClusterRect.pivot = new Vector2(0.5f, 0f);
        _bossClusterRect.anchoredPosition = new Vector2(0f, CombatHudTheme.BottomMarginY);
        _bossClusterRect.sizeDelta = new Vector2(CombatHudTheme.BossBarWidth, clusterHeight);

        // Boss name slightly above the left edge of the bar
        _bossNameText = CreateShadowedLabel(
            "BossNameText",
            _bossClusterRect,
            ui.UiFont,
            "Corrupted Tree",
            CombatHudTheme.BossNameFontSize,
            FontStyle.Bold,
            CombatHudTheme.BossNameText,
            TextAnchor.LowerLeft
        );
        AddOutlineBorder(_bossNameText.gameObject, CombatHudTheme.TextOutline, 1.2f);
        RectTransform nameRect = _bossNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0f, 1f);
        nameRect.anchoredPosition = new Vector2(2f, 0f);
        nameRect.sizeDelta = new Vector2(-150f, 32f);

        // Phase 2 Enraged badge above the right edge of the bar
        RectTransform badgeRect = ui.CreatePanel("EnragedBadge", _bossClusterRect, CombatHudTheme.EnragedBadgeBg, false);
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(0f, -4f);
        badgeRect.sizeDelta = new Vector2(118f, 24f);
        AddOutlineBorder(badgeRect.gameObject, CombatHudTheme.BossHealthPhase2, 1f);

        UnityEngine.UI.Text badgeText = CreateShadowedLabel(
            "EnragedBadgeText",
            badgeRect,
            ui.UiFont,
            "ENRAGED",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.EnragedBadgeText,
            TextAnchor.MiddleCenter
        );
        ProceduralUiFactory.StretchFull(badgeText.rectTransform);
        _enragedBadgeObject = badgeRect.gameObject;
        _enragedBadgeObject.SetActive(false);

        // Main Boss HP bar (3/4 of screen width)
        float barTopY = -(32f + CombatHudTheme.BossNameGap);
        BuildResourceBar(
            "BossHealthBar",
            _bossClusterRect,
            ui,
            new Vector2(0f, barTopY),
            CombatHudTheme.BossBarWidth,
            CombatHudTheme.BossHealthHeight,
            CombatHudTheme.BossHealthPhase1,
            true,
            out _bossHealthFillRect,
            out _bossHealthFillImage,
            out _bossHealthTrailRect
        );

        // Slim Boss Poise strip directly underneath Boss HP bar
        float poiseTopY = barTopY - CombatHudTheme.BossHealthHeight - 3f;
        UnityEngine.UI.Image unusedPoiseImage;
        RectTransform unusedPoiseTrail;
        RectTransform poiseFrameRect = BuildResourceBar(
            "BossPoiseBar",
            _bossClusterRect,
            ui,
            new Vector2(0f, poiseTopY),
            CombatHudTheme.BossBarWidth,
            CombatHudTheme.BossPoiseHeight + 2f,
            CombatHudTheme.BossPoiseFill,
            false,
            out _bossPoiseFillRect,
            out unusedPoiseImage,
            out unusedPoiseTrail
        );
        _bossPoiseFrameObject = poiseFrameRect.gameObject;
        _bossPoiseFrameObject.SetActive(showBossPoise);
    }

    private void BuildCenterReticle(Transform parent, ProceduralUiFactory ui)
    {
        _reticleRootObject = new GameObject("RangedReticleRoot");
        _reticleRootObject.transform.SetParent(parent, false);

        RectTransform rootRect = _reticleRootObject.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(96f, 76f);

        _reticleTickImages = new UnityEngine.UI.Image[5];
        float gap = CombatHudTheme.ReticleCenterGap;
        float len = CombatHudTheme.ReticleTickLength;
        float thick = CombatHudTheme.ReticleTickThickness;

        _reticleTickImages[0] = CreateReticleTick("Dot", rootRect, ui, Vector2.zero, new Vector2(3f, 3f));
        _reticleTickImages[1] = CreateReticleTick("TickTop", rootRect, ui, new Vector2(0f, gap + (len * 0.5f)), new Vector2(thick, len));
        _reticleTickImages[2] = CreateReticleTick("TickBottom", rootRect, ui, new Vector2(0f, -(gap + (len * 0.5f))), new Vector2(thick, len));
        _reticleTickImages[3] = CreateReticleTick("TickLeft", rootRect, ui, new Vector2(-(gap + (len * 0.5f)), 0f), new Vector2(len, thick));
        _reticleTickImages[4] = CreateReticleTick("TickRight", rootRect, ui, new Vector2(gap + (len * 0.5f), 0f), new Vector2(len, thick));

        // Slim charge bar directly below reticle
        RectTransform chargeFrame = ui.CreatePanel("ChargeBarFrame", rootRect, CombatHudTheme.FrameOuter, false);
        chargeFrame.anchorMin = new Vector2(0.5f, 0.5f);
        chargeFrame.anchorMax = new Vector2(0.5f, 0.5f);
        chargeFrame.pivot = new Vector2(0.5f, 0.5f);
        chargeFrame.anchoredPosition = new Vector2(0f, -26f);
        chargeFrame.sizeDelta = new Vector2(CombatHudTheme.ChargeBarWidth + 2f, CombatHudTheme.ChargeBarHeight + 2f);

        RectTransform chargeTrack = ui.CreatePanel("Track", chargeFrame, CombatHudTheme.BarTrack, false);
        chargeTrack.anchorMin = Vector2.zero;
        chargeTrack.anchorMax = Vector2.one;
        chargeTrack.offsetMin = new Vector2(1f, 1f);
        chargeTrack.offsetMax = new Vector2(-1f, -1f);

        _chargeFillRect = ui.CreatePanel("Fill", chargeTrack, CombatHudTheme.ChargeStartColor, false);
        _chargeFillRect.anchorMin = new Vector2(0f, 0f);
        _chargeFillRect.anchorMax = new Vector2(0f, 1f);
        _chargeFillRect.offsetMin = Vector2.zero;
        _chargeFillRect.offsetMax = Vector2.zero;
        _chargeFillImage = _chargeFillRect.GetComponent<UnityEngine.UI.Image>();
    }

    private void BuildCornerHint(Transform parent, ProceduralUiFactory ui)
    {
        RectTransform pillRect = ui.CreatePanel("ControlsHintPill", parent, CombatHudTheme.SubtleHintBg, false);
        pillRect.anchorMin = new Vector2(1f, 0f);
        pillRect.anchorMax = new Vector2(1f, 0f);
        pillRect.pivot = new Vector2(1f, 0f);
        pillRect.anchoredPosition = new Vector2(-20f, 8f);
        pillRect.sizeDelta = new Vector2(148f, 22f);
        AddOutlineBorder(pillRect.gameObject, CombatHudTheme.FrameBorder, 1f);

        UnityEngine.UI.Text hintText = CreateShadowedLabel(
            "ControlsHintText",
            pillRect,
            ui.UiFont,
            "[Escape] Pause",
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.SubtleHintText,
            TextAnchor.MiddleCenter
        );
        ProceduralUiFactory.StretchFull(hintText.rectTransform);
        _hintRootObject = pillRect.gameObject;
    }

    private void BuildOutcomeOverlay(Transform canvasTransform, ProceduralUiFactory ui)
    {
        RectTransform backdrop = ui.CreatePanel("OutcomeOverlay", canvasTransform, CombatHudTheme.OverlayBackdrop, true);
        ProceduralUiFactory.StretchFull(backdrop);
        _overlayRootObject = backdrop.gameObject;
        _overlayCanvasGroup = _overlayRootObject.AddComponent<CanvasGroup>();
        _overlayCanvasGroup.alpha = 1f;

        RectTransform cardRect = ui.CreatePanel("OutcomeCard", backdrop, CombatHudTheme.OverlayCardBg, false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(540f, 0f);
        _overlayCardOutline = cardRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
        _overlayCardOutline.effectColor = CombatHudTheme.FrameBorder;
        _overlayCardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.VerticalLayoutGroup vLayout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vLayout.padding = new RectOffset(36, 36, 28, 30);
        vLayout.spacing = 12f;
        vLayout.childAlignment = TextAnchor.UpperCenter;
        vLayout.childControlWidth = true;
        vLayout.childControlHeight = true;
        vLayout.childForceExpandWidth = true;
        vLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        _overlayTopRule = CreateDividerLine("TopRule", cardRect, ui, CombatHudTheme.VictoryAccent, 3f);

        _overlayTitleText = ui.CreateHeightLabel(
            "OverlayTitle",
            "VICTORY",
            cardRect,
            CombatHudTheme.OutcomeTitleFontSize,
            FontStyle.Bold,
            CombatHudTheme.VictoryAccent,
            64f,
            TextAnchor.MiddleCenter
        );
        AddTextShadow(_overlayTitleText.gameObject);

        _overlaySubtitleText = ui.CreateHeightLabel(
            "OverlaySubtitle",
            "Corrupted Tree Felled",
            cardRect,
            CombatHudTheme.OutcomeSubtitleFontSize,
            FontStyle.Normal,
            CombatHudTheme.PrimaryText,
            28f,
            TextAnchor.MiddleCenter
        );

        _overlayStatsText = ui.CreateHeightLabel(
            "OverlayStats",
            "Time: 00:00   |   Flasks Used: 0 / 5",
            cardRect,
            CombatHudTheme.BodyFontSize,
            FontStyle.Normal,
            CombatHudTheme.SecondaryText,
            24f,
            TextAnchor.MiddleCenter
        );

        ui.CreateVerticalSpacer(cardRect, 8f);

        _resumeButton = ui.CreateButton(
            "ResumeButton",
            "Resume Fight",
            cardRect,
            0f,
            48f,
            CombatHudTheme.ButtonFontSize,
            CombatHudTheme.PrimaryText,
            CombatHudTheme.SecondaryButtonNormal,
            CombatHudTheme.SecondaryButtonHover,
            CombatHudTheme.SecondaryButtonNormal * 0.8f,
            true
        );

        _retryButton = ui.CreateButton(
            "RetryButton",
            "Retry Fight",
            cardRect,
            0f,
            48f,
            CombatHudTheme.ButtonFontSize,
            CombatHudTheme.PrimaryText,
            CombatHudTheme.PrimaryButtonNormal,
            CombatHudTheme.PrimaryButtonHover,
            CombatHudTheme.PrimaryButtonNormal * 0.8f,
            true
        );

        _editBossButton = ui.CreateButton(
            "EditBossButton",
            "Edit Boss in Builder",
            cardRect,
            0f,
            46f,
            CombatHudTheme.ButtonFontSize,
            CombatHudTheme.PrimaryText,
            CombatHudTheme.SecondaryButtonNormal,
            CombatHudTheme.SecondaryButtonHover,
            CombatHudTheme.SecondaryButtonNormal * 0.8f,
            true
        );

        _mainMenuButton = ui.CreateButton(
            "MainMenuButton",
            "Main Menu",
            cardRect,
            0f,
            44f,
            CombatHudTheme.ButtonFontSize,
            CombatHudTheme.PrimaryText,
            CombatHudTheme.NeutralButtonNormal,
            CombatHudTheme.NeutralButtonHover,
            CombatHudTheme.NeutralButtonNormal * 0.8f,
            true
        );

        ui.CreateVerticalSpacer(cardRect, 4f);
        _overlayBottomRule = CreateDividerLine("BottomRule", cardRect, ui, CombatHudTheme.VictoryAccent, 2f);
    }

    private RectTransform BuildResourceBar(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Vector2 anchoredPos,
        float width,
        float height,
        Color fillColor,
        bool includeDamageTrail,
        out RectTransform fillRect,
        out UnityEngine.UI.Image fillImage,
        out RectTransform trailRect)
    {
        RectTransform frameRect = ui.CreatePanel(objectName, parent, CombatHudTheme.FrameOuter, false);
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = anchoredPos;
        frameRect.sizeDelta = new Vector2(width, height);
        AddOutlineBorder(frameRect.gameObject, CombatHudTheme.FrameBorder, 1f);

        float pad = CombatHudTheme.BarBorderThickness;
        RectTransform trackRect = ui.CreatePanel("Track", frameRect, CombatHudTheme.BarTrack, false);
        trackRect.anchorMin = Vector2.zero;
        trackRect.anchorMax = Vector2.one;
        trackRect.offsetMin = new Vector2(pad, pad);
        trackRect.offsetMax = new Vector2(-pad, -pad);

        trailRect = null;
        if (includeDamageTrail == true)
        {
            trailRect = ui.CreatePanel("DamageTrail", trackRect, CombatHudTheme.DamageTrailFill, false);
            trailRect.anchorMin = new Vector2(0f, 0f);
            trailRect.anchorMax = new Vector2(1f, 1f);
            trailRect.offsetMin = Vector2.zero;
            trailRect.offsetMax = Vector2.zero;
        }

        fillRect = ui.CreatePanel("Fill", trackRect, fillColor, false);
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillImage = fillRect.GetComponent<UnityEngine.UI.Image>();

        // Subtle top specular highlight strip along the upper edge of the fill for clean depth
        if (height >= 12f)
        {
            RectTransform sheenRect = ui.CreatePanel("TopHighlight", fillRect, CombatHudTheme.BarTopHighlight, false);
            sheenRect.anchorMin = new Vector2(0f, 1f);
            sheenRect.anchorMax = new Vector2(1f, 1f);
            sheenRect.pivot = new Vector2(0.5f, 1f);
            sheenRect.anchoredPosition = Vector2.zero;
            sheenRect.sizeDelta = new Vector2(0f, 3f);
        }

        return frameRect;
    }

    private UnityEngine.UI.Image CreateReticleTick(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Vector2 anchoredPos,
        Vector2 size)
    {
        RectTransform tickRect = ui.CreatePanel(objectName, parent, CombatHudTheme.ReticleColor, false);
        tickRect.anchorMin = new Vector2(0.5f, 0.5f);
        tickRect.anchorMax = new Vector2(0.5f, 0.5f);
        tickRect.pivot = new Vector2(0.5f, 0.5f);
        tickRect.anchoredPosition = anchoredPos;
        tickRect.sizeDelta = size;
        AddTextShadow(tickRect.gameObject);
        return tickRect.GetComponent<UnityEngine.UI.Image>();
    }

    private UnityEngine.UI.Image CreateDividerLine(
        string objectName,
        Transform parent,
        ProceduralUiFactory ui,
        Color color,
        float height)
    {
        RectTransform lineRect = ui.CreatePanel(objectName, parent, color, false);
        UnityEngine.UI.LayoutElement el = lineRect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        el.preferredHeight = height;
        el.minHeight = height;
        return lineRect.GetComponent<UnityEngine.UI.Image>();
    }

    private UnityEngine.UI.Text CreateShadowedLabel(
        string objectName,
        Transform parent,
        Font font,
        string content,
        int fontSize,
        FontStyle style,
        Color color,
        TextAnchor alignment)
    {
        GameObject textObj = new GameObject(objectName);
        textObj.transform.SetParent(parent, false);
        textObj.AddComponent<RectTransform>();

        UnityEngine.UI.Text text = textObj.AddComponent<UnityEngine.UI.Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;

        AddTextShadow(textObj);
        return text;
    }

    private void AddTextShadow(GameObject target)
    {
        UnityEngine.UI.Shadow shadow = target.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor = CombatHudTheme.TextShadow;
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private void AddOutlineBorder(GameObject target, Color color, float distance)
    {
        UnityEngine.UI.Outline outline = target.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
    }

    private void SetHorizontalBarRatio(RectTransform barRect, float ratio)
    {
        if (barRect == null)
        {
            return;
        }

        float clamped = Mathf.Clamp01(ratio);
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(clamped, 1f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;
    }
}
