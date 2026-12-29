using UnityEngine;

public class PlayerMeleeTelemetry
{
    private PlayerMeleePhase _activeMeleePhase = PlayerMeleePhase.None;
    private PlayerAttackKind _activeAttackKind = PlayerAttackKind.Light;
    private float _activePhaseProgress;
    private bool _activeSwingRightToLeft = true;
    private float _activeSwingBlend;

    public PlayerMeleePhase ActiveMeleePhase
    {
        get { return _activeMeleePhase; }
        set { _activeMeleePhase = value; }
    }

    public PlayerAttackKind ActiveAttackKind
    {
        get { return _activeAttackKind; }
        set { _activeAttackKind = value; }
    }

    public float ActivePhaseProgress
    {
        get { return _activePhaseProgress; }
        set { _activePhaseProgress = value; }
    }

    public bool IsActiveSwingRightToLeft
    {
        get { return _activeSwingRightToLeft; }
        set { _activeSwingRightToLeft = value; }
    }

    public float ActiveSwingBlend
    {
        get { return _activeSwingBlend; }
        set { _activeSwingBlend = value; }
    }

    public void Reset()
    {
        _activeMeleePhase = PlayerMeleePhase.None;
        _activePhaseProgress = 0f;
        _activeSwingBlend = 0f;
    }
}

public struct PlayerLightAttackConfig
{
    public float Damage;
    public float PoiseDamage;
    public float StaminaCost;
    public float WindupTime;
    public float ActiveTime;
    public float RecoveryTime;
    public float HitStopDuration;

    public PlayerLightAttackConfig(
        float damage,
        float poiseDamage,
        float staminaCost,
        float windupTime,
        float activeTime,
        float recoveryTime,
        float hitStopDuration)
    {
        Damage = damage;
        PoiseDamage = poiseDamage;
        StaminaCost = staminaCost;
        WindupTime = windupTime;
        ActiveTime = activeTime;
        RecoveryTime = recoveryTime;
        HitStopDuration = hitStopDuration;
    }
}
