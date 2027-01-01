using UnityEngine;

public class CombatAudioEventBridge : MonoBehaviour
{
    [Header("Audio Controller")]
    [SerializeField] private CombatAudioController audioController;

    [Header("Player References")]
    [SerializeField] private PlayerStateMachine playerStateMachine;
    [SerializeField] private PlayerMotor playerMotor;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerHealing playerHealing;
    [SerializeField] private Resources playerResources;

    [Header("Boss References")]
    [SerializeField] private BossBrain bossBrain;
    [SerializeField] private BossTreeVisualController bossTreeVisuals;
    [SerializeField] private Resources bossResources;

    private float _lastPlayerHealth = -1f;

    private void Awake()
    {
        ResolveFallbackReferences();
    }

    private void OnEnable()
    {
        ResolveFallbackReferences();
        SubscribePlayerEvents();
        SubscribeBossEvents();
        SyncInitialHealth();
    }

    private void OnDisable()
    {
        UnsubscribePlayerEvents();
        UnsubscribeBossEvents();
    }

    private void SubscribePlayerEvents()
    {
        if (playerStateMachine != null)
        {
            playerStateMachine.OnStateChanged += HandlePlayerStateChanged;
        }
        if (playerMotor != null)
        {
            playerMotor.OnRollSkidStarted += HandlePlayerRollSkidStarted;
        }
        if (playerCombat != null)
        {
            playerCombat.OnMeleeSwingStarted += HandlePlayerMeleeSwingStarted;
            playerCombat.OnMeleeHitLanded += HandlePlayerMeleeHitLanded;
            playerCombat.OnHeavyChargeStarted += HandlePlayerChargeStarted;
            playerCombat.OnHeavyChargeReady += HandlePlayerChargeReady;
            playerCombat.OnHeavyChargeStopped += HandlePlayerChargeStopped;
            playerCombat.OnRangedChargeStarted += HandlePlayerChargeStarted;
            playerCombat.OnRangedChargeReady += HandlePlayerChargeReady;
            playerCombat.OnRangedChargeStopped += HandlePlayerChargeStopped;
            playerCombat.OnRangedShotFired += HandlePlayerRangedShotFired;
        }
        if (playerHealing != null)
        {
            playerHealing.OnHealStarted += HandlePlayerHealStarted;
            playerHealing.OnHealInterrupted += HandlePlayerHealInterrupted;
        }
        if (playerResources != null)
        {
            playerResources.OnHealthChanged += HandlePlayerHealthChanged;
            playerResources.OnDied += HandlePlayerDied;
        }
    }

    private void SubscribeBossEvents()
    {
        if (bossBrain != null)
        {
            bossBrain.OnPhase2Triggered += HandleBossPhase2Triggered;
        }
        if (bossTreeVisuals != null)
        {
            bossTreeVisuals.OnCoreCritTriggered += HandleBossCoreCritTriggered;
            bossTreeVisuals.OnBarkRetractedByRanged += HandleBossBarkRetracted;
            bossTreeVisuals.OnTrunkCollapseImpact += HandleBossTrunkCollapseImpact;
            bossTreeVisuals.OnCoreBounceImpact += HandleBossCoreBounceImpact;
        }
        if (bossResources != null)
        {
            bossResources.OnDied += HandleBossDied;
        }
    }

    private void UnsubscribePlayerEvents()
    {
        if (playerStateMachine != null)
        {
            playerStateMachine.OnStateChanged -= HandlePlayerStateChanged;
        }
        if (playerMotor != null)
        {
            playerMotor.OnRollSkidStarted -= HandlePlayerRollSkidStarted;
        }
        if (playerCombat != null)
        {
            playerCombat.OnMeleeSwingStarted -= HandlePlayerMeleeSwingStarted;
            playerCombat.OnMeleeHitLanded -= HandlePlayerMeleeHitLanded;
            playerCombat.OnHeavyChargeStarted -= HandlePlayerChargeStarted;
            playerCombat.OnHeavyChargeReady -= HandlePlayerChargeReady;
            playerCombat.OnHeavyChargeStopped -= HandlePlayerChargeStopped;
            playerCombat.OnRangedChargeStarted -= HandlePlayerChargeStarted;
            playerCombat.OnRangedChargeReady -= HandlePlayerChargeReady;
            playerCombat.OnRangedChargeStopped -= HandlePlayerChargeStopped;
            playerCombat.OnRangedShotFired -= HandlePlayerRangedShotFired;
        }
        if (playerHealing != null)
        {
            playerHealing.OnHealStarted -= HandlePlayerHealStarted;
            playerHealing.OnHealInterrupted -= HandlePlayerHealInterrupted;
        }
        if (playerResources != null)
        {
            playerResources.OnHealthChanged -= HandlePlayerHealthChanged;
            playerResources.OnDied -= HandlePlayerDied;
        }
    }

    private void UnsubscribeBossEvents()
    {
        if (bossBrain != null)
        {
            bossBrain.OnPhase2Triggered -= HandleBossPhase2Triggered;
        }
        if (bossTreeVisuals != null)
        {
            bossTreeVisuals.OnCoreCritTriggered -= HandleBossCoreCritTriggered;
            bossTreeVisuals.OnBarkRetractedByRanged -= HandleBossBarkRetracted;
            bossTreeVisuals.OnTrunkCollapseImpact -= HandleBossTrunkCollapseImpact;
            bossTreeVisuals.OnCoreBounceImpact -= HandleBossCoreBounceImpact;
        }
        if (bossResources != null)
        {
            bossResources.OnDied -= HandleBossDied;
        }
    }

    private void SyncInitialHealth()
    {
        if (playerResources != null)
        {
            _lastPlayerHealth = playerResources.CurrentHealth;
        }
    }

    private void HandlePlayerStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (audioController == null)
        {
            return;
        }

        if (newState == PlayerState.Rolling)
        {
            audioController.PlayCue(CombatAudioCueId.PlayerRollLeap);
        }
        else if (newState == PlayerState.Airborne && previousState != PlayerState.Attacking && previousState != PlayerState.Staggered)
        {
            audioController.PlayCue(CombatAudioCueId.PlayerJump);
        }

        if (newState == PlayerState.Staggered || newState == PlayerState.Dead)
        {
            audioController.StopPlayerLoop();
        }
    }

    private void HandlePlayerRollSkidStarted()
    {
        PlayCue(CombatAudioCueId.PlayerRollSkid);
    }

    private void HandlePlayerMeleeSwingStarted(PlayerAttackKind attackKind)
    {
        if (attackKind == PlayerAttackKind.OverheadHeavy)
        {
            PlayCue(CombatAudioCueId.PlayerHeavySwing);
        }
        else
        {
            PlayCue(CombatAudioCueId.PlayerLightSwing);
        }
    }

    private void HandlePlayerMeleeHitLanded(Vector3 hitPosition)
    {
        PlayCueAt(CombatAudioCueId.PlayerMeleeHit, hitPosition);
    }

    private void HandlePlayerChargeStarted()
    {
        if (audioController != null)
        {
            audioController.StartPlayerLoop(CombatAudioCueId.PlayerRangedChargeLoop);
        }
    }

    private void HandlePlayerChargeReady()
    {
        PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
    }

    private void HandlePlayerChargeStopped()
    {
        if (audioController != null)
        {
            audioController.StopPlayerLoop();
        }
    }

    private void HandlePlayerRangedShotFired(Vector3 shotStart, Vector3 shotEnd)
    {
        if (audioController != null)
        {
            audioController.StopPlayerLoop();
            audioController.PlayCue(CombatAudioCueId.PlayerRangedShot);
        }
    }

    private void HandlePlayerHealStarted()
    {
        if (audioController != null)
        {
            audioController.PlayPlayerInterruptibleCue(CombatAudioCueId.PlayerFlaskDrink);
        }
    }

    private void HandlePlayerHealInterrupted()
    {
        if (audioController != null)
        {
            audioController.StopPlayerLoop();
        }
    }

    private void HandlePlayerHealthChanged(float current, float max)
    {
        if (_lastPlayerHealth >= 0f && current < (_lastPlayerHealth - 0.01f) && current > 0f)
        {
            PlayCue(CombatAudioCueId.PlayerHurt);
        }

        _lastPlayerHealth = current;
    }

    private void HandlePlayerDied()
    {
        if (audioController != null)
        {
            audioController.StopPlayerLoop();
            audioController.PlayCue(CombatAudioCueId.PlayerDeath);
        }
    }

    private void HandleBossPhase2Triggered()
    {
        PlayCue(CombatAudioCueId.BossPhase2Roar);
    }

    private void HandleBossCoreCritTriggered(Vector3 corePosition)
    {
        PlayCueAt(CombatAudioCueId.BossCoreCrit, corePosition);
    }

    private void HandleBossBarkRetracted(Vector3 corePosition)
    {
        PlayCueAt(CombatAudioCueId.BossBarkRetract, corePosition);
    }

    private void HandleBossTrunkCollapseImpact(Vector3 impactPosition)
    {
        PlayCueAt(CombatAudioCueId.BossStaggerCollapse, impactPosition);
    }

    private void HandleBossCoreBounceImpact(int bounceIndex, float strength, Vector3 bouncePosition)
    {
        if (audioController == null)
        {
            return;
        }

        float volumeScale = Mathf.Clamp(0.45f + (strength * 0.55f), 0.35f, 1.0f);
        audioController.PlayCueAtScaled(CombatAudioCueId.BossCoreBounce, bouncePosition, volumeScale);
    }

    private void HandleBossDied()
    {
        if (audioController != null)
        {
            audioController.StopBossLoop();
            if (bossTreeVisuals == null)
            {
                audioController.PlayCue(CombatAudioCueId.BossDeath);
            }
        }
    }

    private void PlayCue(CombatAudioCueId cueId)
    {
        if (audioController != null)
        {
            audioController.PlayCue(cueId);
        }
    }

    private void PlayCueAt(CombatAudioCueId cueId, Vector3 worldPosition)
    {
        if (audioController != null)
        {
            audioController.PlayCueAt(cueId, worldPosition);
        }
    }

    private void ResolveFallbackReferences()
    {
        if (audioController == null)
        {
            audioController = GetComponent<CombatAudioController>();
        }
        if (audioController == null)
        {
            audioController = FindAnyObjectByType<CombatAudioController>();
        }

        if (playerStateMachine == null)
        {
            playerStateMachine = FindAnyObjectByType<PlayerStateMachine>();
        }
        if (playerStateMachine != null)
        {
            if (playerMotor == null) { playerMotor = playerStateMachine.GetComponent<PlayerMotor>(); }
            if (playerCombat == null) { playerCombat = playerStateMachine.GetComponent<PlayerCombat>(); }
            if (playerHealing == null) { playerHealing = playerStateMachine.GetComponent<PlayerHealing>(); }
            if (playerResources == null) { playerResources = playerStateMachine.GetComponent<Resources>(); }
        }

        if (bossBrain == null)
        {
            bossBrain = FindAnyObjectByType<BossBrain>();
        }
        if (bossBrain != null)
        {
            if (bossTreeVisuals == null) { bossTreeVisuals = bossBrain.GetComponent<BossTreeVisualController>(); }
            if (bossResources == null) { bossResources = bossBrain.GetComponentInChildren<Resources>(); }
        }
    }
}
