using UnityEngine;

public class BossPacingController
{
    private const float DefaultOpenerGraceSeconds = 1.40f;
    private const float MinOpenerGraceSeconds = 0.80f;
    private const float PostStaggerBreatherSeconds = 0.85f;
    private const float MinNeutralLockoutSeconds = 0.40f;

    private const float DeliberatePaceMultiplier = 1.45f;
    private const float NormalPaceMultiplier = 1.00f;
    private const float AggressivePaceMultiplier = 0.65f;

    private BossPaceMode _paceMode = BossPaceMode.Normal;
    private float _neutralLockoutUntilTime;

    public BossPaceMode PaceMode
    {
        get { return _paceMode; }
    }

    public void SetPaceMode(BossPaceMode paceMode)
    {
        _paceMode = paceMode;
    }

    public void Reset()
    {
        _neutralLockoutUntilTime = 0f;
    }

    public void StartEncounterGrace(float currentTime)
    {
        float graceDuration = DefaultOpenerGraceSeconds * GetPaceMultiplier(_paceMode);
        if (graceDuration < MinOpenerGraceSeconds)
        {
            graceDuration = MinOpenerGraceSeconds;
        }

        SetLockoutUntil(currentTime + graceDuration);
    }

    public void ApplyPostStaggerBreather(float currentTime)
    {
        float breatherDuration = PostStaggerBreatherSeconds * GetPaceMultiplier(_paceMode);
        if (breatherDuration < MinNeutralLockoutSeconds)
        {
            breatherDuration = MinNeutralLockoutSeconds;
        }

        SetLockoutUntil(currentTime + breatherDuration);
    }

    public float ApplyPostAttackLockout(
        BossCommandType commandType,
        BossAttackModifier attackModifier,
        float currentTime,
        float activeCooldownMultiplier)
    {
        float baseLockout = GetBaseLockoutSeconds(commandType, attackModifier);
        float paceMultiplier = GetPaceMultiplier(_paceMode);

        float safeCooldownMultiplier = activeCooldownMultiplier;
        if (safeCooldownMultiplier < 0.1f)
        {
            safeCooldownMultiplier = 0.1f;
        }

        float finalLockout = baseLockout * paceMultiplier * safeCooldownMultiplier;
        if (finalLockout < MinNeutralLockoutSeconds)
        {
            finalLockout = MinNeutralLockoutSeconds;
        }

        SetLockoutUntil(currentTime + finalLockout);
        return finalLockout;
    }

    public bool IsInNeutralLockout(float currentTime)
    {
        if (currentTime < _neutralLockoutUntilTime)
        {
            return true;
        }

        return false;
    }

    public float GetRemainingLockout(float currentTime)
    {
        float remaining = _neutralLockoutUntilTime - currentTime;
        if (remaining <= 0f)
        {
            return 0f;
        }

        return remaining;
    }

    public static float GetPaceMultiplier(BossPaceMode paceMode)
    {
        if (paceMode == BossPaceMode.Deliberate)
        {
            return DeliberatePaceMultiplier;
        }

        if (paceMode == BossPaceMode.Aggressive)
        {
            return AggressivePaceMultiplier;
        }

        return NormalPaceMultiplier;
    }

    public static float GetBaseLockoutSeconds(BossCommandType commandType, BossAttackModifier attackModifier)
    {
        if (commandType == BossCommandType.VineLashCombo)
        {
            if (attackModifier == BossAttackModifier.VineLash_TruncatedMixUp)
            {
                return 0.60f;
            }

            if (attackModifier == BossAttackModifier.VineLash_TrunkSpin90)
            {
                return 1.55f;
            }

            if (attackModifier == BossAttackModifier.VineLash_StandaloneSlam)
            {
                return 1.35f;
            }

            return 1.45f;
        }

        if (commandType == BossCommandType.RootSweep)
        {
            if (attackModifier == BossAttackModifier.RootSweep_EchoingStrike)
            {
                return 1.25f;
            }

            return 0.95f;
        }

        if (commandType == BossCommandType.FocusLens)
        {
            if (attackModifier == BossAttackModifier.FocusLens_ChasingBeam)
            {
                return 1.65f;
            }

            if (attackModifier == BossAttackModifier.FocusLens_BurstFire)
            {
                return 1.35f;
            }

            return 1.15f;
        }

        if (commandType == BossCommandType.Bloom)
        {
            if (attackModifier == BossAttackModifier.Bloom_Minefield)
            {
                return 0.70f;
            }

            if (attackModifier == BossAttackModifier.Bloom_PursuitOrb)
            {
                return 1.70f;
            }

            return 1.85f;
        }

        if (commandType == BossCommandType.GlyphRupture)
        {
            if (attackModifier == BossAttackModifier.GlyphRupture_CompactRepel)
            {
                return 1.05f;
            }

            if (attackModifier == BossAttackModifier.GlyphRupture_Aftershock)
            {
                return 2.15f;
            }

            return 2.00f;
        }

        if (commandType == BossCommandType.RoundRobinBeams)
        {
            if (attackModifier == BossAttackModifier.RoundRobin_TwinSpokes)
            {
                return 1.70f;
            }

            if (attackModifier == BossAttackModifier.RoundRobin_ReverseSweep)
            {
                return 1.65f;
            }

            return 1.55f;
        }

        if (commandType == BossCommandType.BuzzsawCore)
        {
            if (attackModifier == BossAttackModifier.BuzzsawCore_DoublePass)
            {
                return 1.75f;
            }

            if (attackModifier == BossAttackModifier.BuzzsawCore_OrbitSweep)
            {
                return 1.60f;
            }

            return 1.45f;
        }

        if (commandType == BossCommandType.WardenSpearRush)
        {
            return 1.05f;
        }

        if (commandType == BossCommandType.WardenTwinSwordCross)
        {
            return 0.85f;
        }

        if (commandType == BossCommandType.WardenJavelinThrow)
        {
            return 1.10f;
        }

        if (commandType == BossCommandType.WardenReflectedLaser)
        {
            return 1.35f;
        }

        if (commandType == BossCommandType.WardenShardAssault)
        {
            return 1.65f;
        }

        if (commandType == BossCommandType.WardenCavalryCharge)
        {
            return 1.50f;
        }

        if (commandType == BossCommandType.WardenAscension)
        {
            return 1.80f;
        }

        if (commandType == BossCommandType.WardenFinalMeasure)
        {
            return 1.90f;
        }

        return 1.35f;
    }

    private void SetLockoutUntil(float targetTime)
    {
        if (targetTime > _neutralLockoutUntilTime)
        {
            _neutralLockoutUntilTime = targetTime;
        }
    }
}
