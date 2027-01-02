using System.Collections;
using UnityEngine;

public class WardenShardAssaultCommand : IBossCommand
{
    private const float MinChargeDuration = 1.15f;
    private const float MaxChargeDuration = 4.60f;
    private const float BaseReactionDuration = 0.95f;
    private const float CoverTravelSpeed = 7.20f;
    private const float ReferenceWindupSeconds = 1.20f;
    private const float OrbCenterHeight = 3.10f;
    private const int MinChargeSpikes = 4;
    private const int MaxChargeSpikes = 24;
    private const float MinSpinSpeedDeg = 60f;
    private const float MaxSpinSpeedDeg = 360f;
    private const float BarrageSpinSpeedDeg = 420f;

    private const int WaveCount = 4;
    private const float WaveIntervalDuration = 0.38f;
    private const float WaveExpandDuration = 0.28f;
    private const float WaveStartRadius = 1.80f;
    private const float WaveMinBlastRadius = 28.0f;
    private const float WaveHitLeadMargin = 0.85f;
    private const float MirrorImpactProgressThreshold = 0.38f;

    private const float WaveDamageScale = 0.55f;
    private const float WavePoiseScale = 0.45f;
    private const float MinRecoveryDuration = 0.95f;
    private const float InterruptibleRecoveryRatio = 0.55f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;

    public WardenShardAssaultCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool placesMirror,
        BossAttackModifier modifier = BossAttackModifier.None)
    {
        _windupDuration = Mathf.Max(0f, windupDuration);
        _recoveryDuration = Mathf.Max(0f, recoveryDuration);
        _damage = Mathf.Max(0f, damage);
        _radius = Mathf.Max(0f, radius);
        _poiseDamage = Mathf.Max(0f, poiseDamage);
        _knockbackForce = Mathf.Max(0f, knockbackForce);
        _knockbackUpwardForce = Mathf.Max(0f, knockbackUpwardForce);
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null) { yield break; }

        WardenCombatController combat = context.WardenCombat;
        WardenVisualController visuals = context.WardenVisuals;
        WardenMirrorManager mirrors = context.WardenMirrors;
        WardenAttackVfxPool vfx = context.WardenVfx;

        Vector3 bossPos = context.BossTransform.position;
        float floorY = ResolveFloorY(context, combat);
        Vector3 orbCenter = new Vector3(bossPos.x, floorY + OrbCenterHeight, bossPos.z);

        EnsureCoverMirrorsExist(context, mirrors, bossPos);
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.ShardAssault); }
        if (mirrors != null) { mirrors.SetCoverShadowHighlight(orbCenter, true); }

        float spinDeg = 0f;
        float chargeDuration = ComputeVariableChargeDuration(context, mirrors, orbCenter);

        context.StartBossAudioLoop(CombatAudioCueId.BossRuneChargeLoop, orbCenter);

        float chargeElapsed = 0f;
        while (chargeElapsed < chargeDuration)
        {
            float dt = Time.deltaTime;
            chargeElapsed = chargeElapsed + dt;
            float charge01 = Mathf.Clamp01(chargeElapsed / chargeDuration);
            float spinSpeed = Mathf.Lerp(MinSpinSpeedDeg, MaxSpinSpeedDeg, charge01 * charge01);
            spinDeg = spinDeg + (spinSpeed * dt);

            int activeSpikes = Mathf.RoundToInt(Mathf.Lerp(MinChargeSpikes, MaxChargeSpikes, charge01));
            if (vfx != null) { vfx.SetShardChargeSpikes(orbCenter, activeSpikes, charge01, spinDeg); }

            context.UpdateBossAudioLoopPosition(orbCenter);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.85f, 1.45f, charge01));
            yield return null;
        }

        context.StopBossAudioLoop();

        float blastRadius = Mathf.Max(WaveMinBlastRadius, _radius);
        for (int waveIndex = 0; waveIndex < WaveCount; waveIndex++)
        {
            bool isFinalWave = waveIndex == (WaveCount - 1);
            float crackTarget = (waveIndex + 1) / (float)WaveCount;
            int remainingSpikes = Mathf.Max(MinChargeSpikes, MaxChargeSpikes - ((waveIndex + 1) * 5));

            context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, orbCenter);

            bool waveHitResolved = false;
            bool mirrorImpactApplied = false;
            float waveElapsed = 0f;

            while (waveElapsed < WaveIntervalDuration)
            {
                float dt = Time.deltaTime;
                waveElapsed = waveElapsed + dt;
                spinDeg = spinDeg + (BarrageSpinSpeedDeg * dt);

                float expand01 = Mathf.Clamp01(waveElapsed / WaveExpandDuration);
                float currentRadius = Mathf.Lerp(WaveStartRadius, blastRadius, expand01);
                float waveAlpha = 1.0f - (expand01 * 0.90f);
                bool showRing = waveElapsed <= WaveExpandDuration;

                if (vfx != null)
                {
                    vfx.SetShardChargeSpikes(orbCenter, remainingSpikes, 1.0f, spinDeg);
                    vfx.SetShardWaveBurst(orbCenter, floorY, currentRadius, waveAlpha, showRing);
                }

                if (waveHitResolved == false)
                {
                    waveHitResolved = TryResolveWavePlayerCheck(context, mirrors, orbCenter, currentRadius, blastRadius);
                }

                if (mirrorImpactApplied == false && expand01 >= MirrorImpactProgressThreshold)
                {
                    if (isFinalWave == true && waveHitResolved == false)
                    {
                        waveHitResolved = TryResolveWavePlayerCheck(context, mirrors, orbCenter, blastRadius, blastRadius);
                    }

                    ApplyWaveMirrorImpact(context, mirrors, orbCenter, crackTarget, isFinalWave);
                    mirrorImpactApplied = true;
                }

                yield return null;
            }

            if (waveHitResolved == false)
            {
                TryResolveWavePlayerCheck(context, mirrors, orbCenter, blastRadius, blastRadius);
            }

            if (mirrorImpactApplied == false)
            {
                ApplyWaveMirrorImpact(context, mirrors, orbCenter, crackTarget, isFinalWave);
            }
        }

        if (mirrors != null) { mirrors.SetCoverShadowHighlight(orbCenter, false); }
        if (vfx != null) { vfx.HideShardAssault(); }
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        float totalRecovery = Mathf.Max(MinRecoveryDuration, _recoveryDuration);
        float interruptThreshold = totalRecovery * InterruptibleRecoveryRatio;
        float recoveryElapsed = 0f;

        while (recoveryElapsed < totalRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            if (recoveryElapsed >= interruptThreshold) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }

        context.SetInterruptibleRecovery(false);
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }

        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.WardenCombat != null) { context.WardenCombat.ResetCombatStateModifiers(); }
        if (context.WardenMirrors != null) { context.WardenMirrors.SetCoverShadowHighlight(Vector3.zero, false); }
        if (context.WardenVfx != null) { context.WardenVfx.HideShardAssault(); }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private void EnsureCoverMirrorsExist(BossContext context, WardenMirrorManager mirrors, Vector3 bossPos)
    {
        if (mirrors == null || mirrors.HasActiveCombatMirror == true) { return; }

        Vector3 referencePos = bossPos + (context.BossTransform.forward * 8.0f);
        if (context.PlayerTransform != null) { referencePos = context.PlayerTransform.position; }

        mirrors.SpawnMirrorNearFlank(bossPos, referencePos, -1f);
        mirrors.SpawnMirrorNearFlank(bossPos, referencePos, 1f);
    }

    private bool TryResolveWavePlayerCheck(
        BossContext context,
        WardenMirrorManager mirrors,
        Vector3 orbCenter,
        float currentWaveRadius,
        float maxWaveRadius)
    {
        if (context.PlayerTransform == null || context.PlayerResources == null) { return true; }

        Resources playerResources = context.PlayerResources;
        if (playerResources.IsDead() == true) { return true; }

        Vector3 playerPos = context.PlayerTransform.position;
        float horizontalDist = GetHorizontalDistance(orbCenter, playerPos);
        if (horizontalDist > maxWaveRadius || currentWaveRadius + WaveHitLeadMargin < horizontalDist)
        {
            return false;
        }

        bool isShielded = false;
        if (mirrors != null) { isShielded = mirrors.IsPointShieldedByMirror(orbCenter, playerPos); }
        if (isShielded == true) { return true; }

        if (playerResources.CanTakeDamage() == true)
        {
            ApplyDirectWaveHit(context, playerResources, orbCenter, playerPos);
        }

        return true;
    }

    private void ApplyDirectWaveHit(BossContext context, Resources playerResources, Vector3 orbCenter, Vector3 playerPos)
    {
        float waveDamage = _damage * WaveDamageScale;
        float wavePoise = _poiseDamage * WavePoiseScale;

        playerResources.TakeDamage(waveDamage);
        if (playerResources.IsDead() == true) { return; }

        if (wavePoise > 0f) { playerResources.TakePoiseDamage(wavePoise); }

        if ((_knockbackForce > 0f || _knockbackUpwardForce > 0f) && context.PlayerMotor != null)
        {
            Vector3 knockDir = playerPos - orbCenter;
            knockDir.y = 0f;
            context.PlayerMotor.ApplyKnockback(knockDir, _knockbackForce, _knockbackUpwardForce);
        }
    }

    private void ApplyWaveMirrorImpact(
        BossContext context,
        WardenMirrorManager mirrors,
        Vector3 orbCenter,
        float crackProgress01,
        bool isFinalWave)
    {
        if (mirrors == null) { return; }

        if (isFinalWave == true)
        {
            mirrors.ShatterAllCombatMirrors();
            context.PlayAudioAt(CombatAudioCueId.BossCoreShockwaveBoom, orbCenter);
            return;
        }

        mirrors.DamageAllCombatMirrors(crackProgress01);
    }

    private float ComputeVariableChargeDuration(BossContext context, WardenMirrorManager mirrors, Vector3 orbCenter)
    {
        float effectiveWindup = _windupDuration * context.ActiveWindupMultiplier;
        float speedFactor = 1.0f;
        if (effectiveWindup > 0.01f)
        {
            speedFactor = Mathf.Clamp(effectiveWindup / ReferenceWindupSeconds, 0.78f, 1.25f);
        }

        float coverDistance = 0f;
        if (mirrors != null && context.PlayerTransform != null)
        {
            coverDistance = mirrors.GetNearestCoverDistanceXZ(orbCenter, context.PlayerTransform.position);
        }

        float travelSeconds = coverDistance / CoverTravelSpeed;
        float totalSeconds = (BaseReactionDuration * speedFactor) + travelSeconds;
        return Mathf.Clamp(totalSeconds, MinChargeDuration, MaxChargeDuration);
    }

    private float ResolveFloorY(BossContext context, WardenCombatController combat)
    {
        if (combat != null) { return combat.ArenaFloorY; }
        return context.ArenaFloorY;
    }

    private float GetHorizontalDistance(Vector3 pointA, Vector3 pointB)
    {
        float dx = pointB.x - pointA.x;
        float dz = pointB.z - pointA.z;
        return Mathf.Sqrt((dx * dx) + (dz * dz));
    }
}
