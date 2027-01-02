using System.Collections;
using UnityEngine;

public class WardenAscensionCommand : IBossCommand
{
    private const float MaxWalkToCenterDuration = 1.80f;
    private const float CenterArriveThreshold = 0.35f;
    private const float MinSummonDuration = 0.85f;
    private const float MaxSummonDuration = 1.45f;
    private const float AscendDuration = 16.0f;
    private const float AscendStartOffsetY = 0.35f;
    private const float AscendPeakHeightY = 5.80f;
    private const float InterruptSlamDuration = 0.45f;
    private const float InterruptStaggerDuration = 4.50f;
    private const float HealBurstDuration = 0.55f;
    private const float HealDescentDuration = 0.85f;
    private const float BarrierRadius = 3.25f;
    private const float BarrierCenterHeightOffset = 2.85f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _radius;
    private readonly bool _placesMirror;

    private WardenAscensionSetpieceRig _activeRig;
    private WardenAscensionOrbTarget _boundOrbTarget;
    private BossContext _activeContext;
    private bool _orbDestroyed;

    public WardenAscensionCommand(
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
        _radius = ClampNonNegative(radius);
        _placesMirror = placesMirror;
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.WardenCombat == null || context.BossTransform == null) { yield break; }

        WardenCombatController warden = context.WardenCombat;
        WardenVisualController visuals = context.WardenVisuals;
        WardenAttackVfxPool vfx = context.WardenVfx;
        Transform bossTransform = context.BossTransform;
        Vector3 arenaCenter = warden.ArenaCenterWorld;
        float floorY = warden.ArenaFloorY;

        _activeContext = context;
        _orbDestroyed = false;

        IEnumerator walkRoutine = WalkToArenaCenter(context, warden, visuals, bossTransform, arenaCenter, floorY);
        while (walkRoutine.MoveNext() == true) { yield return walkRoutine.Current; }
        if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }

        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Ascension); }
        warden.SetCombatStateModifiers(true, 0f, 0f);
        if (context.PlayerLockOn != null) { context.PlayerLockOn.ClearLockOn(false); }
        if (context.PlayerMotor != null) { context.PlayerMotor.SetJumpStaminaDisabled(true); }

        _activeRig = WardenAscensionSetpieceRig.GetOrCreateFor(warden);
        Vector3 playerPos = ResolvePlayerPosition(context, arenaCenter);
        if (_activeRig != null)
        {
            _activeRig.BeginSetpiece(arenaCenter, floorY, playerPos, WardenAscensionSetpieceRig.DefaultOrbHealth);
            BindOrbEvents(_activeRig.OrbTarget);
        }

        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, arenaCenter + (Vector3.up * 3.0f));
        Vector3 loopPos = arenaCenter + (Vector3.up * WardenAscensionSetpieceRig.OrbHeightAboveFloor);
        context.StartBossAudioLoop(CombatAudioCueId.BossRuneChargeLoop, loopPos);

        float totalElapsed = 0f;
        float summonDuration = Mathf.Clamp(_windupDuration * context.ActiveWindupMultiplier, MinSummonDuration, MaxSummonDuration);
        float summonElapsed = 0f;
        while (summonElapsed < summonDuration && _orbDestroyed == false)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }

            float dt = Time.deltaTime;
            summonElapsed = summonElapsed + dt;
            totalElapsed = totalElapsed + dt;
            float reveal = Mathf.Clamp01(summonElapsed / summonDuration);

            bossTransform.position = new Vector3(arenaCenter.x, Mathf.Lerp(floorY, floorY + AscendStartOffsetY, reveal), arenaCenter.z);
            if (vfx != null) { vfx.SetAscensionBarrier(GetBarrierCenter(bossTransform), BarrierRadius, 0.25f + (0.25f * reveal), true); }
            if (_activeRig != null) { _activeRig.UpdateSetpieceVisuals(reveal, 0f, totalElapsed, true); }
            yield return null;
        }

        float raceElapsed = 0f;
        while (raceElapsed < AscendDuration && _orbDestroyed == false)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }

            float dt = Time.deltaTime;
            raceElapsed = raceElapsed + dt;
            totalElapsed = totalElapsed + dt;
            float progress = Mathf.Clamp01(raceElapsed / AscendDuration);

            float targetY = Mathf.Lerp(floorY + AscendStartOffsetY, floorY + AscendPeakHeightY, progress);
            float clampedY = Mathf.Max(floorY, targetY + (Mathf.Sin(totalElapsed * 2.2f) * 0.08f));
            bossTransform.position = new Vector3(arenaCenter.x, clampedY, arenaCenter.z);
            bossTransform.Rotate(0f, 16f * dt, 0f, Space.World);

            if (vfx != null)
            {
                float pulse = 0.25f + (0.45f * progress) + (0.22f * Mathf.Abs(Mathf.Sin(totalElapsed * 5.0f)));
                vfx.SetAscensionBarrier(GetBarrierCenter(bossTransform), BarrierRadius, pulse, true);
            }

            if (_activeRig != null) { _activeRig.UpdateSetpieceVisuals(1.0f, progress, totalElapsed, true); }
            context.UpdateBossAudioLoopPosition(bossTransform.position + (Vector3.up * 2.6f));
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.92f, 1.38f, progress));
            yield return null;
        }

        UnbindOrbEvents();
        context.StopBossAudioLoop();

        if (_orbDestroyed == true)
        {
            IEnumerator interruptRoutine = ExecuteInterruptWin(context, warden, visuals, vfx, bossTransform, arenaCenter, floorY);
            while (interruptRoutine.MoveNext() == true) { yield return interruptRoutine.Current; }
            yield break;
        }

        IEnumerator healRoutine = ExecuteHealFinish(context, warden, visuals, vfx, bossTransform, arenaCenter, floorY);
        while (healRoutine.MoveNext() == true) { yield return healRoutine.Current; }
    }

    public void Cleanup(BossContext context)
    {
        UnbindOrbEvents();
        _activeContext = null;
        _orbDestroyed = false;

        if (context == null)
        {
            if (_activeRig != null) { _activeRig.HideAll(); }
            return;
        }

        context.StopBossAudioLoop();
        context.SetInterruptibleRecovery(false);

        if (context.PlayerMotor != null) { context.PlayerMotor.SetJumpStaminaDisabled(false); }

        if (context.WardenCombat != null && context.BossTransform != null)
        {
            Vector3 pos = context.BossTransform.position;
            context.BossTransform.position = new Vector3(pos.x, context.WardenCombat.ArenaFloorY, pos.z);
        }

        if (context.WardenCombat != null) { context.WardenCombat.ResetCombatStateModifiers(); }

        if (context.WardenVfx != null)
        {
            Vector3 barrierCenter = Vector3.zero;
            if (context.BossTransform != null) { barrierCenter = GetBarrierCenter(context.BossTransform); }
            context.WardenVfx.SetAscensionBarrier(barrierCenter, BarrierRadius, 0f, false);
            context.WardenVfx.HideFinalMeasure();
        }

        if (_activeRig != null) { _activeRig.HideAll(); }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private IEnumerator WalkToArenaCenter(
        BossContext context, WardenCombatController warden, WardenVisualController visuals,
        Transform bossTransform, Vector3 arenaCenter, float floorY)
    {
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        float walkSpeed = Mathf.Max(warden.WalkMoveSpeed * 1.45f, 5.2f);
        float walkElapsed = 0f;
        while (walkElapsed < MaxWalkToCenterDuration)
        {
            if (ShouldAbortSetpiece(context) == true) { yield break; }

            Vector3 delta = arenaCenter - bossTransform.position;
            delta.y = 0f;
            if (delta.magnitude <= CenterArriveThreshold) { break; }

            float dt = Time.deltaTime;
            walkElapsed = walkElapsed + dt;
            warden.MoveTowardsOnPlaza(arenaCenter, walkSpeed, dt, true);
            yield return null;
        }

        bossTransform.position = new Vector3(arenaCenter.x, floorY, arenaCenter.z);
        warden.FaceTargetOnPlaza(ResolvePlayerPosition(context, arenaCenter + Vector3.forward), 720f, 0.25f);
    }

    private IEnumerator ExecuteInterruptWin(
        BossContext context, WardenCombatController warden, WardenVisualController visuals,
        WardenAttackVfxPool vfx, Transform bossTransform, Vector3 arenaCenter, float floorY)
    {
        Vector3 orbPos = arenaCenter + (Vector3.up * WardenAscensionSetpieceRig.OrbHeightAboveFloor);
        if (_activeRig != null)
        {
            orbPos = _activeRig.OrbWorldPosition;
            _activeRig.HideOrbImmediate();
        }

        context.PlayAudioAt(CombatAudioCueId.BossCoreCrit, orbPos);
        context.PlayAudioAt(CombatAudioCueId.BossStaggerCollapse, bossTransform.position);
        if (vfx != null) { vfx.SetAscensionBarrier(GetBarrierCenter(bossTransform), BarrierRadius, 0f, false); }
        if (context.PlayerMotor != null) { context.PlayerMotor.SetJumpStaminaDisabled(false); }

        float dropStartY = bossTransform.position.y;
        float slamElapsed = 0f;
        while (slamElapsed < InterruptSlamDuration)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }

            slamElapsed = slamElapsed + Time.deltaTime;
            float t = Mathf.Clamp01(slamElapsed / InterruptSlamDuration);
            bossTransform.position = new Vector3(arenaCenter.x, Mathf.Lerp(dropStartY, floorY, t * t), arenaCenter.z);
            if (_activeRig != null) { _activeRig.UpdateDissolveOut(t); }
            yield return null;
        }

        bossTransform.position = new Vector3(arenaCenter.x, floorY, arenaCenter.z);
        context.PlayAudioAt(CombatAudioCueId.BossTrunkSlamImpact, bossTransform.position);
        if (_activeRig != null) { _activeRig.HideAll(); }

        warden.ResetCombatStateModifiers();
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }
        warden.TriggerStagger(InterruptStaggerDuration);

        // Hold command active during stagger so BossBrain cannot overwrite the punish window
        float staggerElapsed = 0f;
        float maxWait = InterruptStaggerDuration + 0.15f;
        while (warden.IsStaggered == true && staggerElapsed < maxWait)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }
            staggerElapsed = staggerElapsed + Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator ExecuteHealFinish(
        BossContext context, WardenCombatController warden, WardenVisualController visuals,
        WardenAttackVfxPool vfx, Transform bossTransform, Vector3 arenaCenter, float floorY)
    {
        if (_activeRig != null && _activeRig.OrbTarget != null) { _activeRig.OrbTarget.SetInteractable(false); }
        if (context.BossResources != null && context.BossResources.IsDead() == false)
        {
            context.BossResources.Heal(context.BossResources.MaxHealth);
        }

        context.PlayAudioAt(CombatAudioCueId.BossPhase2Roar, bossTransform.position);
        context.PlayAudioAt(CombatAudioCueId.BossCoreShockwaveBoom, bossTransform.position);
        if (context.PlayerMotor != null) { context.PlayerMotor.SetJumpStaminaDisabled(false); }

        float burstElapsed = 0f;
        while (burstElapsed < HealBurstDuration)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }
            burstElapsed = burstElapsed + Time.deltaTime;
            float t = Mathf.Clamp01(burstElapsed / HealBurstDuration);
            if (vfx != null)
            {
                Vector3 center = GetBarrierCenter(bossTransform);
                vfx.SetAscensionBarrier(center, BarrierRadius, 1.0f, true);
                vfx.SetFinalMeasureDetonation(center, Mathf.Lerp(2.4f, Mathf.Max(7.5f, _radius), t), 1.0f - (t * t), true);
            }
            yield return null;
        }

        if (vfx != null) { vfx.HideFinalMeasure(); }

        float descendStartY = bossTransform.position.y;
        float descendElapsed = 0f;
        while (descendElapsed < HealDescentDuration)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }
            descendElapsed = descendElapsed + Time.deltaTime;
            float t = Mathf.Clamp01(descendElapsed / HealDescentDuration);
            float smooth = t * t * (3.0f - (2.0f * t));
            bossTransform.position = new Vector3(arenaCenter.x, Mathf.Lerp(descendStartY, floorY, smooth), arenaCenter.z);
            if (vfx != null) { vfx.SetAscensionBarrier(GetBarrierCenter(bossTransform), BarrierRadius, 1.0f - t, true); }
            if (_activeRig != null) { _activeRig.UpdateDissolveOut(t); }
            yield return null;
        }

        bossTransform.position = new Vector3(arenaCenter.x, floorY, arenaCenter.z);
        if (vfx != null) { vfx.SetAscensionBarrier(GetBarrierCenter(bossTransform), BarrierRadius, 0f, false); }
        if (_activeRig != null) { _activeRig.HideAll(); }
        warden.ResetCombatStateModifiers();
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        if (_placesMirror == true && context.WardenMirrors != null)
        {
            context.WardenMirrors.SpawnMirrorNearFlank(bossTransform.position, ResolvePlayerPosition(context, arenaCenter + Vector3.forward), 1f);
        }

        float recovery = Mathf.Max(0.55f, _recoveryDuration);
        context.SetInterruptibleRecovery(true);
        float recElapsed = 0f;
        while (recElapsed < recovery)
        {
            if (ShouldAbortSetpiece(context) == true) { Cleanup(context); yield break; }
            recElapsed = recElapsed + Time.deltaTime;
            yield return null;
        }
        context.SetInterruptibleRecovery(false);
    }

    private void BindOrbEvents(WardenAscensionOrbTarget orbTarget)
    {
        UnbindOrbEvents();
        if (orbTarget == null) { return; }
        _boundOrbTarget = orbTarget;
        _boundOrbTarget.OnOrbHit += HandleOrbHit;
        _boundOrbTarget.OnOrbDestroyed += HandleOrbDestroyed;
    }

    private void UnbindOrbEvents()
    {
        if (_boundOrbTarget == null) { return; }
        _boundOrbTarget.OnOrbHit -= HandleOrbHit;
        _boundOrbTarget.OnOrbDestroyed -= HandleOrbDestroyed;
        _boundOrbTarget = null;
    }

    private void HandleOrbHit(float currentHealth, float maxHealth)
    {
        if (_activeContext != null && _activeRig != null && currentHealth > 0f)
        {
            _activeContext.PlayAudioAt(CombatAudioCueId.BossCoreBounce, _activeRig.OrbWorldPosition);
        }
    }

    private void HandleOrbDestroyed() { _orbDestroyed = true; }

    private Vector3 GetBarrierCenter(Transform bossTransform)
    {
        return bossTransform.position + (Vector3.up * BarrierCenterHeightOffset);
    }

    private Vector3 ResolvePlayerPosition(BossContext context, Vector3 fallback)
    {
        if (context != null && context.PlayerTransform != null) { return context.PlayerTransform.position; }
        return fallback;
    }

    private bool ShouldAbortSetpiece(BossContext context)
    {
        if (context == null) { return true; }
        if (context.BossResources != null && context.BossResources.IsDead() == true) { return true; }
        if (context.PlayerStateMachine != null && context.PlayerStateMachine.IsDead == true) { return true; }
        return false;
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f) { return 0f; }
        return value;
    }
}
