using System;
using UnityEngine;

public class CombatHudResourceSync
{
    private readonly CombatHudLayout _layout;
    private readonly Resources _playerResources;
    private readonly PlayerHealing _playerHealing;
    private readonly PlayerCombat _playerCombat;
    private readonly PlayerStateMachine _playerStateMachine;
    private readonly BossBrain _bossBrain;
    private readonly Resources _bossResources;
    private readonly bool _showBossPoiseBar;
    private readonly float _damageTrailHoldSeconds;
    private readonly float _damageTrailDrainSpeed;

    private Action _onPlayerDiedCallback;
    private Action _onBossDiedCallback;
    private bool _isSubscribed;

    private bool _isPreviewOverrideActive;
    private bool _lastBossPhase2;
    private bool _lastAimingVisible;

    private float _playerHealthTargetRatio = 1f;
    private float _playerHealthTrailRatio = 1f;
    private float _playerTrailHoldTimer;
    private int _lastDisplayedPlayerHealth = -1;
    private int _lastDisplayedPlayerMaxHealth = -1;

    private float _bossHealthTargetRatio = 1f;
    private float _bossHealthTrailRatio = 1f;
    private float _bossTrailHoldTimer;

    public bool IsPreviewOverrideActive
    {
        get { return _isPreviewOverrideActive; }
        set { _isPreviewOverrideActive = value; }
    }

    public CombatHudResourceSync(
        CombatHudLayout layout,
        Resources playerResources,
        PlayerHealing playerHealing,
        PlayerCombat playerCombat,
        PlayerStateMachine playerStateMachine,
        BossBrain bossBrain,
        Resources bossResources,
        bool showBossPoiseBar,
        float damageTrailHoldSeconds,
        float damageTrailDrainSpeed)
    {
        _layout = layout;
        _playerResources = playerResources;
        _playerHealing = playerHealing;
        _playerCombat = playerCombat;
        _playerStateMachine = playerStateMachine;
        _bossBrain = bossBrain;
        _bossResources = bossResources;
        _showBossPoiseBar = showBossPoiseBar;
        _damageTrailHoldSeconds = damageTrailHoldSeconds;
        _damageTrailDrainSpeed = damageTrailDrainSpeed;
    }

    public void Subscribe(Action onPlayerDied, Action onBossDied)
    {
        if (_isSubscribed == true) { return; }
        _onPlayerDiedCallback = onPlayerDied;
        _onBossDiedCallback = onBossDied;
        _isSubscribed = true;

        if (_playerResources != null)
        {
            _playerResources.OnHealthChanged += HandlePlayerHealthChanged;
            _playerResources.OnStaminaChanged += HandlePlayerStaminaChanged;
            _playerResources.OnDied += HandlePlayerDied;
        }
        if (_playerHealing != null) { _playerHealing.OnFlasksChanged += HandlePlayerFlasksChanged; }
        if (_bossResources != null)
        {
            _bossResources.OnHealthChanged += HandleBossHealthChanged;
            _bossResources.OnPoiseChanged += HandleBossPoiseChanged;
            _bossResources.OnDied += HandleBossDied;
        }
    }

    public void Unsubscribe()
    {
        if (_isSubscribed == false) { return; }
        _isSubscribed = false;

        if (_playerResources != null)
        {
            _playerResources.OnHealthChanged -= HandlePlayerHealthChanged;
            _playerResources.OnStaminaChanged -= HandlePlayerStaminaChanged;
            _playerResources.OnDied -= HandlePlayerDied;
        }
        if (_playerHealing != null) { _playerHealing.OnFlasksChanged -= HandlePlayerFlasksChanged; }
        if (_bossResources != null)
        {
            _bossResources.OnHealthChanged -= HandleBossHealthChanged;
            _bossResources.OnPoiseChanged -= HandleBossPoiseChanged;
            _bossResources.OnDied -= HandleBossDied;
        }
    }

    public void SyncAllInitialValues()
    {
        if (_layout == null) { return; }

        if (_playerResources != null)
        {
            float healthRatio = SafeRatio(_playerResources.CurrentHealth, _playerResources.MaxHealth);
            _playerHealthTargetRatio = healthRatio;
            _playerHealthTrailRatio = healthRatio;
            int currentHealth = Mathf.CeilToInt(_playerResources.CurrentHealth);
            int maxHealth = Mathf.RoundToInt(_playerResources.MaxHealth);
            _lastDisplayedPlayerHealth = currentHealth;
            _lastDisplayedPlayerMaxHealth = maxHealth;
            _layout.SetPlayerHealth(healthRatio, healthRatio, currentHealth, maxHealth);
            _layout.SetPlayerStamina(SafeRatio(_playerResources.CurrentStamina, _playerResources.MaxStamina), _playerResources.CurrentStamina <= 0f);
        }

        if (_playerHealing != null) { _layout.SetFlasks(_playerHealing.CurrentFlasks, _playerHealing.MaxFlasks); }

        if (_bossResources != null)
        {
            float bossRatio = SafeRatio(_bossResources.CurrentHealth, _bossResources.MaxHealth);
            _bossHealthTargetRatio = bossRatio;
            _bossHealthTrailRatio = bossRatio;
            _layout.SetBossHealth(bossRatio, bossRatio);
            _layout.SetBossPoise(SafeRatio(_bossResources.CurrentPoise, _bossResources.MaxPoise));
        }

        _layout.SetBossPoiseVisible(_showBossPoiseBar);
        _lastBossPhase2 = _bossBrain != null && _bossBrain.IsPhase2 == true;
        _layout.SetBossPhase2(_lastBossPhase2);
    }

    public void UpdateFrame(float unscaledDt, bool isPaused, bool isEncounterEnded, bool isCutsceneHudHidden)
    {
        if (_isPreviewOverrideActive == true) { return; }
        UpdateDamageTrails(unscaledDt);
        UpdateBossPhaseDisplay();
        UpdateRangedReticleDisplay(isPaused, isEncounterEnded, isCutsceneHudHidden);
    }

    public void ForceVisualPreviewState(
        float playerHpRatio,
        float playerTrailRatio,
        float playerStaminaRatio,
        int currentFlasks,
        int maxFlasks,
        float bossHpRatio,
        float bossTrailRatio,
        float bossPoiseRatio,
        bool isPhase2,
        bool isAiming,
        float aimChargeProgress)
    {
        if (_layout == null) { return; }

        _isPreviewOverrideActive = true;
        _playerHealthTargetRatio = Mathf.Clamp01(playerHpRatio);
        _playerHealthTrailRatio = Mathf.Clamp01(playerTrailRatio);
        _playerTrailHoldTimer = 99f;

        int maxHealth = 100;
        if (_playerResources != null && _playerResources.MaxHealth > 0f) { maxHealth = Mathf.RoundToInt(_playerResources.MaxHealth); }
        int currentHealth = Mathf.RoundToInt(maxHealth * _playerHealthTargetRatio);

        _layout.SetPlayerHealth(_playerHealthTargetRatio, _playerHealthTrailRatio, currentHealth, maxHealth);
        _layout.SetPlayerStamina(playerStaminaRatio, playerStaminaRatio <= 0.18f);
        _layout.SetFlasks(currentFlasks, maxFlasks);

        _bossHealthTargetRatio = Mathf.Clamp01(bossHpRatio);
        _bossHealthTrailRatio = Mathf.Clamp01(bossTrailRatio);
        _bossTrailHoldTimer = 99f;
        _layout.SetBossHealth(_bossHealthTargetRatio, _bossHealthTrailRatio);
        _layout.SetBossPoise(bossPoiseRatio);
        _layout.SetBossPhase2(isPhase2);
        _lastBossPhase2 = isPhase2;

        _layout.SetReticleVisible(isAiming);
        _lastAimingVisible = isAiming;
        if (isAiming == true) { _layout.SetRangedCharge(aimChargeProgress, aimChargeProgress >= 0.99f); }
    }

    public string BuildFightStatsLine(float encounterElapsedSeconds)
    {
        int totalSeconds = Mathf.FloorToInt(encounterElapsedSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        int maxFlasks = 5;
        int usedFlasks = 0;
        if (_playerHealing != null)
        {
            maxFlasks = _playerHealing.MaxFlasks;
            usedFlasks = maxFlasks - _playerHealing.CurrentFlasks;
            if (usedFlasks < 0) { usedFlasks = 0; }
        }

        return "Time: " + minutes.ToString("00") + ":" + seconds.ToString("00") + "   |   Flasks Used: " + usedFlasks.ToString() + " / " + maxFlasks.ToString();
    }

    private void HandlePlayerHealthChanged(float current, float max)
    {
        float ratio = SafeRatio(current, max);
        if (ratio < _playerHealthTargetRatio) { _playerTrailHoldTimer = _damageTrailHoldSeconds; }
        else if (ratio > _playerHealthTrailRatio) { _playerHealthTrailRatio = ratio; }
        _playerHealthTargetRatio = ratio;

        if (_layout == null) { return; }

        int currentInt = Mathf.CeilToInt(current);
        int maxInt = Mathf.RoundToInt(max);
        if (currentInt != _lastDisplayedPlayerHealth || maxInt != _lastDisplayedPlayerMaxHealth)
        {
            _lastDisplayedPlayerHealth = currentInt;
            _lastDisplayedPlayerMaxHealth = maxInt;
            _layout.SetPlayerHealth(_playerHealthTargetRatio, _playerHealthTrailRatio, currentInt, maxInt);
        }
        else
        {
            _layout.SetPlayerHealthRatiosOnly(_playerHealthTargetRatio, _playerHealthTrailRatio);
        }
    }

    private void HandlePlayerStaminaChanged(float current, float max)
    {
        if (_layout == null) { return; }
        float ratio = SafeRatio(current, max);
        _layout.SetPlayerStamina(ratio, current <= 0f || ratio <= 0.15f);
    }

    private void HandlePlayerFlasksChanged(int current, int max)
    {
        if (_layout != null) { _layout.SetFlasks(current, max); }
    }

    private void HandleBossHealthChanged(float current, float max)
    {
        float ratio = SafeRatio(current, max);
        if (ratio < _bossHealthTargetRatio) { _bossTrailHoldTimer = _damageTrailHoldSeconds; }
        else if (ratio > _bossHealthTrailRatio) { _bossHealthTrailRatio = ratio; }
        _bossHealthTargetRatio = ratio;

        if (_layout != null) { _layout.SetBossHealth(_bossHealthTargetRatio, _bossHealthTrailRatio); }
    }

    private void HandleBossPoiseChanged(float current, float max)
    {
        if (_layout != null) { _layout.SetBossPoise(SafeRatio(current, max)); }
    }

    private void HandlePlayerDied() { if (_onPlayerDiedCallback != null) { _onPlayerDiedCallback.Invoke(); } }
    private void HandleBossDied() { if (_onBossDiedCallback != null) { _onBossDiedCallback.Invoke(); } }

    private void UpdateDamageTrails(float dt)
    {
        if (_layout == null || dt <= 0f) { return; }

        if (_playerHealthTrailRatio > _playerHealthTargetRatio)
        {
            if (_playerTrailHoldTimer > 0f) { _playerTrailHoldTimer = _playerTrailHoldTimer - dt; }
            else
            {
                _playerHealthTrailRatio = Mathf.MoveTowards(_playerHealthTrailRatio, _playerHealthTargetRatio, _damageTrailDrainSpeed * dt);
                _layout.SetPlayerHealthRatiosOnly(_playerHealthTargetRatio, _playerHealthTrailRatio);
            }
        }

        if (_bossHealthTrailRatio > _bossHealthTargetRatio)
        {
            if (_bossTrailHoldTimer > 0f) { _bossTrailHoldTimer = _bossTrailHoldTimer - dt; }
            else
            {
                _bossHealthTrailRatio = Mathf.MoveTowards(_bossHealthTrailRatio, _bossHealthTargetRatio, _damageTrailDrainSpeed * dt);
                _layout.SetBossHealth(_bossHealthTargetRatio, _bossHealthTrailRatio);
            }
        }
    }

    private void UpdateBossPhaseDisplay()
    {
        if (_bossBrain == null || _layout == null) { return; }
        bool isPhase2Now = _bossBrain.IsPhase2;
        if (isPhase2Now != _lastBossPhase2)
        {
            _lastBossPhase2 = isPhase2Now;
            _layout.SetBossPhase2(isPhase2Now);
        }
    }

    private void UpdateRangedReticleDisplay(bool isPaused, bool isEncounterEnded, bool isCutsceneHudHidden)
    {
        if (_layout == null || _playerStateMachine == null) { return; }

        bool isAiming = _playerStateMachine.IsShooting == true
            && isPaused == false
            && isEncounterEnded == false
            && isCutsceneHudHidden == false;

        if (isAiming != _lastAimingVisible)
        {
            _lastAimingVisible = isAiming;
            _layout.SetReticleVisible(isAiming);
        }

        if (isAiming == true && _playerCombat != null)
        {
            _layout.SetRangedCharge(_playerCombat.RangedChargeProgress, _playerCombat.IsRangedCharged);
        }
    }

    private float SafeRatio(float current, float max)
    {
        if (max <= 0.0001f) { return 0f; }
        return Mathf.Clamp01(current / max);
    }
}
