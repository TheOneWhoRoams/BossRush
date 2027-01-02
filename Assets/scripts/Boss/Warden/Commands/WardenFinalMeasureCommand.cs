using System.Collections;
using UnityEngine;

public class WardenFinalMeasureCommand : IBossCommand
{
    private const float MaxCenterApproachDuration = 1.10f;
    private const float CenterArrivalTolerance = 0.45f;
    private const float FacePlayerPreCastMaxDuration = 0.22f;
    private const float FinalRingRadius = 15.8f;
    private const float FinalMeasureDamageMultiplier = 0.15f;
    private const float FinalMeasurePoiseMultiplier = 2.65f;
    private const float ChargeDuration = 6.20f;
    private const float MinOrbRadius = 0.65f;
    private const float MaxOrbRadius = 1.95f;
    private const float MinChargePitch = 0.85f;
    private const float MaxChargePitch = 1.65f;
    private const int DetonationWaveCount = 3;
    private const float DetonationWaveInterval = 0.36f;
    private const float DefaultDetonationRadius = 26.0f;
    private const float DetonationDamageFactor = 0.70f;
    private const float DetonationFadeDuration = 0.22f;
    private const float MinRecoveryDuration = 0.70f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly bool _placesMirror;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _mirrorPositionsBuffer = new Vector3[WardenMirrorManager.FinalMeasureRingCount];

    public float WindupDuration { get { return _windupDuration; } }
    public bool PlacesMirror { get { return _placesMirror; } }
    public BossAttackModifier Modifier { get { return _modifier; } }

    public WardenFinalMeasureCommand(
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
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
        _placesMirror = placesMirror;
        _modifier = modifier;
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null || context.WardenCombat == null) { yield break; }

        WardenCombatController wardenCombat = context.WardenCombat;
        WardenVisualController visuals = context.WardenVisuals;
        WardenMirrorManager mirrors = context.WardenMirrors;
        WardenAttackVfxPool vfx = context.WardenVfx;
        Transform bossTransform = context.BossTransform;
        Vector3 arenaCenter = wardenCombat.ArenaCenterWorld;

        // 1. Walk briskly toward ArenaCenterWorld (up to 1.1s), then face the player
        IEnumerator approachRoutine = MoveToArenaCenterAndFacePlayer(context, wardenCombat, visuals, bossTransform, arenaCenter);
        while (approachRoutine.MoveNext() == true) { yield return approachRoutine.Current; }

        // 2. Morph into braced energy-containment stance and summon the 8-mirror perimeter ring
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.FinalMeasure); }
        if (mirrors != null) { mirrors.SpawnFinalMeasureRing(arenaCenter, FinalRingRadius); }
        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, bossTransform.position);

        // 3. Apply Final Measure combat modifiers: near-immune to HP (0.15x), very vulnerable to poise (2.65x)
        wardenCombat.SetCombatStateModifiers(false, FinalMeasureDamageMultiplier, FinalMeasurePoiseMultiplier);

        // 4. Violent 6.2s containment charge (poise break cancels command & drops Warden into 4s stagger)
        IEnumerator chargeRoutine = ExecuteContainmentCharge(context, wardenCombat, mirrors, vfx);
        while (chargeRoutine.MoveNext() == true) { yield return chargeRoutine.Current; }

        // 5. Uninterrupted devastation: 3 rapid overlapping arena-wide mirror-amplified blast waves
        wardenCombat.ResetCombatStateModifiers();
        context.StopBossAudioLoop();

        IEnumerator detonationRoutine = ExecuteUninterruptedDevastation(
            context, wardenCombat, mirrors, vfx, bossTransform, arenaCenter
        );
        while (detonationRoutine.MoveNext() == true) { yield return detonationRoutine.Current; }

        // 6. Morph back to Sentinel and run recovery (second half interruptible)
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        IEnumerator recoveryRoutine = ExecuteRecovery(context, wardenCombat);
        while (recoveryRoutine.MoveNext() == true) { yield return recoveryRoutine.Current; }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }

        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();

        if (context.WardenCombat != null) { context.WardenCombat.ResetCombatStateModifiers(); }
        if (context.WardenMirrors != null) { context.WardenMirrors.ShatterFinalMeasureRing(); }
        if (context.WardenVfx != null) { context.WardenVfx.HideFinalMeasure(); }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private IEnumerator MoveToArenaCenterAndFacePlayer(
        BossContext context, WardenCombatController wardenCombat, WardenVisualController visuals, Transform bossTransform, Vector3 arenaCenter)
    {
        if (visuals != null && visuals.CurrentForm != WardenFormId.Sentinel)
        {
            visuals.TransitionToForm(WardenFormId.Sentinel);
        }

        float briskSpeed = Mathf.Max(6.5f, wardenCombat.WalkMoveSpeed * 2.15f);
        float approachElapsed = 0f;
        while (approachElapsed < MaxCenterApproachDuration)
        {
            float dx = arenaCenter.x - bossTransform.position.x;
            float dz = arenaCenter.z - bossTransform.position.z;
            if ((dx * dx) + (dz * dz) <= CenterArrivalTolerance * CenterArrivalTolerance) { break; }

            float dt = Time.deltaTime;
            approachElapsed = approachElapsed + dt;
            wardenCombat.MoveTowardsOnPlaza(arenaCenter, briskSpeed, dt, true);
            yield return null;
        }

        if (context.PlayerTransform == null) { yield break; }

        float turnElapsed = 0f;
        while (turnElapsed < FacePlayerPreCastMaxDuration)
        {
            float dt = Time.deltaTime;
            turnElapsed = turnElapsed + dt;
            wardenCombat.FaceTargetOnPlaza(context.PlayerTransform.position, 480f, dt);

            Vector3 toPlayer = context.PlayerTransform.position - bossTransform.position;
            toPlayer.y = 0f;
            Vector3 flatForward = new Vector3(bossTransform.forward.x, 0f, bossTransform.forward.z);
            if (toPlayer.sqrMagnitude > 0.01f && flatForward.sqrMagnitude > 0.01f)
            {
                if (Vector3.Angle(flatForward.normalized, toPlayer.normalized) < 8.0f) { break; }
            }

            yield return null;
        }
    }

    private IEnumerator ExecuteContainmentCharge(
        BossContext context, WardenCombatController wardenCombat, WardenMirrorManager mirrors, WardenAttackVfxPool vfx)
    {
        Vector3 initialOrbPos = wardenCombat.GetEnergyOrbHandWorldPosition();
        context.StartBossAudioLoop(CombatAudioCueId.BossRuneChargeLoop, initialOrbPos);
        context.UpdateBossAudioLoopPitch(MinChargePitch);

        float chargeElapsed = 0f;
        while (chargeElapsed < ChargeDuration)
        {
            float dt = Time.deltaTime;
            chargeElapsed = chargeElapsed + dt;
            float charge01 = Mathf.Clamp01(chargeElapsed / ChargeDuration);

            if (context.PlayerTransform != null)
            {
                wardenCombat.FaceTargetOnPlaza(context.PlayerTransform.position, 24f, dt);
            }

            Vector3 orbPos = wardenCombat.GetEnergyOrbHandWorldPosition();
            float orbRadius = Mathf.Lerp(MinOrbRadius, MaxOrbRadius, charge01);

            if (vfx != null)
            {
                vfx.SetEnergyOrb(orbPos, orbRadius, charge01, Time.time, true);
                int mirrorCount = PopulateMirrorPositionsBuffer(mirrors);
                vfx.SetEnergyOrbTethers(orbPos, _mirrorPositionsBuffer, mirrorCount, charge01, mirrorCount > 0);
            }

            context.UpdateBossAudioLoopPosition(orbPos);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(MinChargePitch, MaxChargePitch, charge01));
            yield return null;
        }
    }

    private IEnumerator ExecuteUninterruptedDevastation(
        BossContext context, WardenCombatController wardenCombat, WardenMirrorManager mirrors,
        WardenAttackVfxPool vfx, Transform bossTransform, Vector3 arenaCenter)
    {
        Vector3 blastCenter = wardenCombat.GetEnergyOrbHandWorldPosition();
        float blastRadius = DefaultDetonationRadius;
        if (_radius > DefaultDetonationRadius) { blastRadius = _radius; }
        float waveDamage = _damage * DetonationDamageFactor;

        if (vfx != null)
        {
            vfx.SetEnergyOrb(blastCenter, MaxOrbRadius, 1.0f, Time.time, false);
            vfx.SetEnergyOrbTethers(blastCenter, _mirrorPositionsBuffer, 0, 1.0f, false);
        }

        context.PlayAudioAt(CombatAudioCueId.BossCoreShockwaveBoom, bossTransform.position);
        context.PlayAudioAt(CombatAudioCueId.BossPhase2Roar, bossTransform.position);

        for (int wave = 0; wave < DetonationWaveCount; wave++)
        {
            if (wave > 0)
            {
                context.PlayAudioAt(CombatAudioCueId.BossCoreShockwaveBoom, bossTransform.position);
                context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, arenaCenter);
            }

            BossCombatHitHelper.ClearHitTargets(context);

            float waveElapsed = 0f;
            while (waveElapsed < DetonationWaveInterval)
            {
                float dt = Time.deltaTime;
                waveElapsed = waveElapsed + dt;
                float waveT = Mathf.Clamp01(waveElapsed / DetonationWaveInterval);
                float expandedRadius = Mathf.Lerp(2.8f, blastRadius, Mathf.Sqrt(waveT));

                if (vfx != null)
                {
                    vfx.SetFinalMeasureDetonation(blastCenter, expandedRadius, 1.0f - (waveT * 0.72f), true);
                }

                if (waveT <= 0.78f)
                {
                    BossCombatHitHelper.ApplyOverlapSphereHit(
                        context, blastCenter, expandedRadius, blastCenter,
                        waveDamage, _poiseDamage, _knockbackForce, _knockbackUpwardForce, true
                    );
                }

                yield return null;
            }
        }

        float fadeElapsed = 0f;
        while (fadeElapsed < DetonationFadeDuration)
        {
            float dt = Time.deltaTime;
            fadeElapsed = fadeElapsed + dt;
            float fadeT = Mathf.Clamp01(fadeElapsed / DetonationFadeDuration);
            if (vfx != null)
            {
                vfx.SetFinalMeasureDetonation(blastCenter, blastRadius, (1.0f - fadeT) * 0.32f, true);
            }

            yield return null;
        }

        if (vfx != null) { vfx.HideFinalMeasure(); }
        if (mirrors != null) { mirrors.ShatterFinalMeasureRing(); }
    }

    private IEnumerator ExecuteRecovery(BossContext context, WardenCombatController wardenCombat)
    {
        float totalRecovery = Mathf.Max(MinRecoveryDuration, _recoveryDuration);
        float halfRecovery = totalRecovery * 0.50f;
        float recElapsed = 0f;

        while (recElapsed < totalRecovery)
        {
            float dt = Time.deltaTime;
            recElapsed = recElapsed + dt;

            if (recElapsed >= halfRecovery && context.IsInInterruptibleRecovery == false)
            {
                context.SetInterruptibleRecovery(true);
            }

            if (context.PlayerTransform != null)
            {
                wardenCombat.FaceTargetOnPlaza(context.PlayerTransform.position, 120f, dt);
            }

            yield return null;
        }

        context.SetInterruptibleRecovery(false);
    }

    private int PopulateMirrorPositionsBuffer(WardenMirrorManager mirrors)
    {
        if (mirrors == null) { return 0; }

        int activeCount = mirrors.FinalMeasureRingActiveCount;
        int limit = Mathf.Min(activeCount, _mirrorPositionsBuffer.Length);
        for (int i = 0; i < limit; i++)
        {
            _mirrorPositionsBuffer[i] = mirrors.GetFinalMeasureMirrorPosition(i);
        }

        return limit;
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f) { return 0f; }
        return value;
    }
}
