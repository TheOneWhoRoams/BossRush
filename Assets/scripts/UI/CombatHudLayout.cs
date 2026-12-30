using UnityEngine;

public class CombatHudLayout
{
    private const float RatioEpsilon = 0.0005f;

    private GameObject _canvasObject;
    private GameObject _gameplayHudRoot;
    private CombatHudBarRefs _bars;
    private CombatHudOverlayRefs _overlay;
    private CombatHudLockOnIndicator _lockOnIndicator;

    private float _cachedPlayerHealthRatio = -1f;
    private float _cachedPlayerTrailRatio = -1f;
    private int _cachedPlayerHealthCurrent = -1;
    private int _cachedPlayerHealthMax = -1;
    private float _cachedPlayerStaminaRatio = -1f;
    private bool _hasStaminaLowCache;
    private bool _cachedPlayerStaminaLow;
    private int _cachedFlaskCurrent = -1;
    private int _cachedFlaskMax = -1;

    private string _cachedBossName = "";
    private bool _hasBossPhase2Cache;
    private bool _cachedBossPhase2;
    private float _cachedBossHealthRatio = -1f;
    private float _cachedBossTrailRatio = -1f;
    private float _cachedBossPoiseRatio = -1f;

    private float _cachedChargeRatio = -1f;
    private bool _hasChargeColorCache;
    private Color _cachedChargeBarColor;
    private Color _cachedReticleTickColor;
    private float _cachedOverlayAlpha = -1f;

    public GameObject GameplayHudRoot { get { return _gameplayHudRoot; } }
    public Transform CanvasTransform { get { if (_canvasObject == null) { return null; } return _canvasObject.transform; } }
    public RectTransform PlayerClusterRect { get { if (_bars == null) { return null; } return _bars.PlayerClusterRect; } }
    public RectTransform BossClusterRect { get { if (_bars == null) { return null; } return _bars.BossClusterRect; } }
    public RectTransform FlaskContainerRect { get { if (_bars == null) { return null; } return _bars.FlaskContainerRect; } }
    public GameObject ReticleRootObject { get { if (_bars == null) { return null; } return _bars.ReticleRootObject; } }
    public GameObject LockOnIndicatorRootObject { get { if (_lockOnIndicator == null) { return null; } return _lockOnIndicator.RootObject; } }
    public GameObject OverlayRootObject { get { if (_overlay == null) { return null; } return _overlay.OverlayRootObject; } }
    public CanvasGroup OverlayCanvasGroup { get { if (_overlay == null) { return null; } return _overlay.OverlayCanvasGroup; } }
    public UnityEngine.UI.Button ResumeButton { get { if (_overlay == null) { return null; } return _overlay.ResumeButton; } }
    public UnityEngine.UI.Button RetryButton { get { if (_overlay == null) { return null; } return _overlay.RetryButton; } }
    public UnityEngine.UI.Button EditBossButton { get { if (_overlay == null) { return null; } return _overlay.EditBossButton; } }
    public UnityEngine.UI.Button SettingsButton { get { if (_overlay == null) { return null; } return _overlay.SettingsButton; } }
    public UnityEngine.UI.Button MainMenuButton { get { if (_overlay == null) { return null; } return _overlay.MainMenuButton; } }

    public void Build(Transform parent, ProceduralUiFactory ui, int maxFlaskCount, bool showBossPoise)
    {
        _canvasObject = ui.CreateOverlayCanvas(
            "CombatHudCanvas",
            parent,
            CombatHudTheme.ReferenceWidth,
            CombatHudTheme.ReferenceHeight
        );

        Canvas canvasComponent = _canvasObject.GetComponent<Canvas>();
        if (canvasComponent != null)
        {
            canvasComponent.sortingOrder = 10;
        }

        _gameplayHudRoot = new GameObject("GameplayHudRoot");
        _gameplayHudRoot.transform.SetParent(_canvasObject.transform, false);
        RectTransform hudRootRect = _gameplayHudRoot.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(hudRootRect);

        _bars = CombatHudBarBuilder.BuildAll(_gameplayHudRoot.transform, ui, maxFlaskCount, showBossPoise);
        _lockOnIndicator = new CombatHudLockOnIndicator();
        _lockOnIndicator.Build(_gameplayHudRoot.transform, _canvasObject.GetComponent<RectTransform>(), ui);
        _overlay = CombatHudOverlayBuilder.BuildOutcomeOverlay(_canvasObject.transform, ui);

        SetReticleVisible(false);
        SetOverlayVisible(false);
    }

    public void SetGameplayHudVisible(bool visible)
    {
        if (_gameplayHudRoot != null && _gameplayHudRoot.activeSelf != visible)
        {
            _gameplayHudRoot.SetActive(visible);
        }
    }

    public void SetBossClusterVisible(bool visible)
    {
        if (_bars != null && _bars.BossClusterRect != null && _bars.BossClusterRect.gameObject.activeSelf != visible)
        {
            _bars.BossClusterRect.gameObject.SetActive(visible);
        }
    }

    public void SetPlayerHealth(float fillRatio, float trailRatio, int currentHp, int maxHp)
    {
        SetPlayerHealthRatiosOnly(fillRatio, trailRatio);

        if (_bars != null && _bars.PlayerHealthText != null)
        {
            if (currentHp != _cachedPlayerHealthCurrent || maxHp != _cachedPlayerHealthMax)
            {
                _cachedPlayerHealthCurrent = currentHp;
                _cachedPlayerHealthMax = maxHp;
                _bars.PlayerHealthText.text = currentHp.ToString() + " / " + maxHp.ToString();
            }
        }
    }

    public void SetPlayerHealthRatiosOnly(float fillRatio, float trailRatio)
    {
        if (_bars == null) { return; }

        if (_bars.PlayerUsesLifeFlask == true)
        {
            CombatHudBossBarBuilder.SetFilledRatio(_bars.PlayerHealthFillImage, fillRatio, _bars.PlayerFillMinNormalized, _bars.PlayerFillMaxNormalized, RatioEpsilon, ref _cachedPlayerHealthRatio);
            CombatHudBossBarBuilder.SetFilledRatio(_bars.PlayerHealthTrailImage, trailRatio, _bars.PlayerFillMinNormalized, _bars.PlayerFillMaxNormalized, RatioEpsilon, ref _cachedPlayerTrailRatio);
        }
        else
        {
            SetHorizontalBarRatio(_bars.PlayerHealthFillRect, fillRatio, ref _cachedPlayerHealthRatio);
            SetHorizontalBarRatio(_bars.PlayerHealthTrailRect, trailRatio, ref _cachedPlayerTrailRatio);
        }
    }

    public void SetPlayerStamina(float fillRatio, bool isDepletedOrLow)
    {
        if (_bars == null) { return; }

        if (_bars.PlayerUsesStaminaTube == true)
        {
            CombatHudBossBarBuilder.SetFilledRatio(_bars.PlayerStaminaFillImage, fillRatio, _bars.PlayerStaminaFillMinNormalized, _bars.PlayerStaminaFillMaxNormalized, RatioEpsilon, ref _cachedPlayerStaminaRatio);
        }
        else
        {
            SetHorizontalBarRatio(_bars.PlayerStaminaFillRect, fillRatio, ref _cachedPlayerStaminaRatio);
        }

        if (_bars.PlayerStaminaFillImage != null)
        {
            if (_hasStaminaLowCache == false || _cachedPlayerStaminaLow != isDepletedOrLow)
            {
                _hasStaminaLowCache = true;
                _cachedPlayerStaminaLow = isDepletedOrLow;
                if (isDepletedOrLow == true) { _bars.PlayerStaminaFillImage.color = CombatHudTheme.StaminaLowFill; }
                else { _bars.PlayerStaminaFillImage.color = CombatHudTheme.StaminaFill; }
            }
        }
    }

    public void SetFlasks(int currentFlasks, int maxFlasks)
    {
        if (_bars == null || (currentFlasks == _cachedFlaskCurrent && maxFlasks == _cachedFlaskMax))
        {
            return;
        }

        _cachedFlaskCurrent = currentFlasks;
        _cachedFlaskMax = maxFlasks;

        if (_bars.FlaskPipObjects != null)
        {
            int clampedMax = Mathf.Clamp(maxFlasks, 0, _bars.FlaskPipObjects.Length);
            for (int i = 0; i < _bars.FlaskPipObjects.Length; i++)
            {
                bool showPip = i < clampedMax;
                if (_bars.FlaskPipObjects[i] != null && _bars.FlaskPipObjects[i].activeSelf != showPip)
                {
                    _bars.FlaskPipObjects[i].SetActive(showPip);
                }
                if (showPip == true)
                {
                    ApplyFlaskPipColors(i, i < currentFlasks);
                }
            }
        }

        if (_bars.FlaskCountText != null)
        {
            _bars.FlaskCountText.text = currentFlasks.ToString() + " / " + maxFlasks.ToString();
            if (currentFlasks <= 0) { _bars.FlaskCountText.color = CombatHudTheme.SecondaryText; }
            else { _bars.FlaskCountText.color = CombatHudTheme.PrimaryText; }
        }
    }

    public void SetBossName(string displayName)
    {
        if (_bars != null && _bars.BossNameText != null && _cachedBossName != displayName)
        {
            _cachedBossName = displayName;
            _bars.BossNameText.text = displayName;
        }
    }

    public void SetBossPhase2(bool isPhase2)
    {
        if (_bars == null || (_hasBossPhase2Cache == true && _cachedBossPhase2 == isPhase2))
        {
            return;
        }

        _hasBossPhase2Cache = true;
        _cachedBossPhase2 = isPhase2;
        CombatHudBossBarBuilder.ApplyPhase2Visuals(_bars, isPhase2);
    }

    public void SetBossHealth(float fillRatio, float trailRatio)
    {
        if (_bars == null) { return; }

        if (_bars.BossUsesFilledOrganicBar == true)
        {
            CombatHudBossBarBuilder.SetFilledRatio(_bars.BossHealthFillImage, fillRatio, _bars.BossFillMinNormalized, _bars.BossFillMaxNormalized, RatioEpsilon, ref _cachedBossHealthRatio);
            CombatHudBossBarBuilder.SetFilledRatio(_bars.BossHealthTrailImage, trailRatio, _bars.BossFillMinNormalized, _bars.BossFillMaxNormalized, RatioEpsilon, ref _cachedBossTrailRatio);
        }
        else
        {
            SetHorizontalBarRatio(_bars.BossHealthFillRect, fillRatio, ref _cachedBossHealthRatio);
            SetHorizontalBarRatio(_bars.BossHealthTrailRect, trailRatio, ref _cachedBossTrailRatio);
        }
    }

    public void SetBossPoise(float fillRatio)
    {
        if (_bars == null) { return; }
        SetHorizontalBarRatio(_bars.BossPoiseFillRect, fillRatio, ref _cachedBossPoiseRatio);
    }

    public void SetBossPoiseVisible(bool visible)
    {
        if (_bars != null && _bars.BossPoiseFrameObject != null && _bars.BossPoiseFrameObject.activeSelf != visible)
        {
            _bars.BossPoiseFrameObject.SetActive(visible);
        }
    }

    public void SetReticleVisible(bool visible)
    {
        if (_bars != null && _bars.ReticleRootObject != null && _bars.ReticleRootObject.activeSelf != visible)
        {
            _bars.ReticleRootObject.SetActive(visible);
        }
    }

    public void SetRangedCharge(float progress, bool isReady)
    {
        if (_bars == null) { return; }
        SetHorizontalBarRatio(_bars.ChargeFillRect, progress, ref _cachedChargeRatio);

        Color barColor = Color.Lerp(CombatHudTheme.ChargeStartColor, CombatHudTheme.ChargeReadyColor, progress * 0.65f);
        Color tickColor = CombatHudTheme.ReticleColor;
        if (isReady == true)
        {
            barColor = CombatHudTheme.ChargeReadyColor;
            tickColor = CombatHudTheme.ChargeReadyColor;
        }

        if (_bars.ChargeFillImage != null && (_hasChargeColorCache == false || ColorsApproximatelyEqual(_cachedChargeBarColor, barColor) == false))
        {
            _cachedChargeBarColor = barColor;
            _bars.ChargeFillImage.color = barColor;
        }

        if (_bars.ReticleTickImages != null && (_hasChargeColorCache == false || ColorsApproximatelyEqual(_cachedReticleTickColor, tickColor) == false))
        {
            _cachedReticleTickColor = tickColor;
            for (int i = 0; i < _bars.ReticleTickImages.Length; i++)
            {
                if (_bars.ReticleTickImages[i] != null) { _bars.ReticleTickImages[i].color = tickColor; }
            }
        }

        _hasChargeColorCache = true;
    }

    public void UpdateLockOnIndicator(float unscaledDt, Camera worldCamera, PlayerLockOn playerLockOn, bool isSuppressed)
    {
        if (_lockOnIndicator != null)
        {
            _lockOnIndicator.UpdateIndicator(unscaledDt, worldCamera, playerLockOn, isSuppressed);
        }
    }

    public void SetOverlayVisible(bool visible)
    {
        if (_overlay != null && _overlay.OverlayRootObject != null && _overlay.OverlayRootObject.activeSelf != visible)
        {
            _overlay.OverlayRootObject.SetActive(visible);
        }
    }

    public void SetOverlayAlpha(float alpha)
    {
        if (_overlay == null || _overlay.OverlayCanvasGroup == null) { return; }

        float clamped = Mathf.Clamp01(alpha);
        if (Mathf.Abs(clamped - _cachedOverlayAlpha) > RatioEpsilon)
        {
            _cachedOverlayAlpha = clamped;
            _overlay.OverlayCanvasGroup.alpha = clamped;
        }
    }

    public void ConfigureOverlay(string title, string subtitle, string statsLine, Color accentColor, bool showResumeButton)
    {
        CombatHudOverlayBuilder.ConfigureOverlay(_overlay, title, subtitle, statsLine, accentColor, showResumeButton);
    }

    private void ApplyFlaskPipColors(int index, bool isFull)
    {
        if (_bars.FlaskIconImages != null && index < _bars.FlaskIconImages.Length && _bars.FlaskIconImages[index] != null)
        {
            Sprite targetSprite = null;
            if (isFull == true)
            {
                targetSprite = UiSkinService.GetFlaskFullSprite();
                _bars.FlaskIconImages[index].color = Color.white;
            }
            else
            {
                targetSprite = UiSkinService.GetFlaskEmptySprite();
                if (targetSprite == null)
                {
                    targetSprite = UiSkinService.GetFlaskFullSprite();
                    _bars.FlaskIconImages[index].color = new Color(0.35f, 0.35f, 0.38f, 0.70f);
                }
                else
                {
                    _bars.FlaskIconImages[index].color = Color.white;
                }
            }

            if (targetSprite != null)
            {
                _bars.FlaskIconImages[index].sprite = targetSprite;
            }
            return;
        }

        if (_bars.FlaskBodyImages[index] != null)
        {
            if (isFull == true) { _bars.FlaskBodyImages[index].color = CombatHudTheme.FlaskFullFill; }
            else { _bars.FlaskBodyImages[index].color = CombatHudTheme.FlaskEmptyFill; }
        }

        if (_bars.FlaskCorkImages[index] != null)
        {
            if (isFull == true) { _bars.FlaskCorkImages[index].color = CombatHudTheme.FlaskCorkFull; }
            else { _bars.FlaskCorkImages[index].color = CombatHudTheme.FlaskCorkEmpty; }
        }
    }

    private void SetHorizontalBarRatio(RectTransform barRect, float ratio, ref float cachedRatio)
    {
        if (barRect == null) { return; }

        float clamped = Mathf.Clamp01(ratio);
        if (Mathf.Abs(clamped - cachedRatio) <= RatioEpsilon)
        {
            return;
        }

        cachedRatio = clamped;
        barRect.anchorMax = new Vector2(clamped, 1f);
    }

    private bool ColorsApproximatelyEqual(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.002f
            && Mathf.Abs(a.g - b.g) < 0.002f
            && Mathf.Abs(a.b - b.b) < 0.002f
            && Mathf.Abs(a.a - b.a) < 0.002f;
    }
}
