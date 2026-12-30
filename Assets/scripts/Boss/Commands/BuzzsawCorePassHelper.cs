using System.Collections;
using UnityEngine;

public class BuzzsawMotionState
{
    public float SpinYaw;
    public float TotalElapsed;
    public Vector3 CurrentSawPos;
    public Vector3 EmergePos;
}

public static class BuzzsawCorePassHelper
{
    public const float OutboundDashDuration = 0.45f;
    public const float ApexStallDuration = 0.12f;
    public const float CurvedReturnDuration = 0.78f;
    public const float OrbitOutboundDuration = 0.42f;
    public const float OrbitSweepDuration = 0.96f;
    public const float OrbitReturnDuration = 0.64f;
    public const float DoublePassRetargetDuration = 0.30f;
    public const float DoublePassDashDuration = 0.40f;
    public const float DoublePassStallDuration = 0.10f;
    public const float DoublePassReturnDuration = 0.68f;

    private const float OrbitRadiusTrackSpeed = 5.5f;

    public static float AdvanceAngle(float angle, float delta)
    {
        float next = angle + delta;
        while (next >= 360f)
        {
            next = next - 360f;
        }
        return next;
    }

    public static IEnumerator ExecuteOrbitSweepSequence(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BuzzsawMotionState state,
        Vector3 trunkCenterXZ,
        Vector3 launchDirXZ,
        float launchDistance,
        float sawY,
        float floorY,
        float bladeRadius,
        float activeSpinSpeed,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        float orbitRadius = Mathf.Clamp(launchDistance - 2.2f, 7.5f, 14.5f);
        Vector3 orbitEntry = new Vector3(
            trunkCenterXZ.x + (launchDirXZ.x * orbitRadius),
            sawY,
            trunkCenterXZ.z + (launchDirXZ.z * orbitRadius)
        );

        IEnumerator dashOut = RunLinearSawPass(
            context, treeVisuals, state, state.EmergePos, orbitEntry, floorY, bladeRadius,
            OrbitOutboundDuration, activeSpinSpeed, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (dashOut.MoveNext() == true)
        {
            yield return dashOut.Current;
        }

        IEnumerator orbit = RunOrbitArc(
            context, treeVisuals, state, trunkCenterXZ, launchDirXZ, orbitRadius, sawY, floorY,
            bladeRadius, activeSpinSpeed, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (orbit.MoveNext() == true)
        {
            yield return orbit.Current;
        }

        Vector3 returnDir = state.CurrentSawPos - trunkCenterXZ;
        returnDir.y = 0f;
        if (returnDir.sqrMagnitude > 0.001f)
        {
            returnDir.Normalize();
        }
        else
        {
            returnDir = launchDirXZ;
        }

        state.EmergePos = new Vector3(
            trunkCenterXZ.x + (returnDir.x * BuzzsawCoreVisualHelper.SawEmergeOffset),
            sawY,
            trunkCenterXZ.z + (returnDir.z * BuzzsawCoreVisualHelper.SawEmergeOffset)
        );

        IEnumerator curvedReturn = BuzzsawCoreCurveHelper.RunCurvedHomingReturn(
            context, treeVisuals, state, trunkCenterXZ, state.CurrentSawPos, state.EmergePos, sawY, floorY,
            bladeRadius, OrbitReturnDuration, activeSpinSpeed * 1.12f, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (curvedReturn.MoveNext() == true)
        {
            yield return curvedReturn.Current;
        }
    }

    public static IEnumerator ExecuteBoomerangSequence(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BossCombatAttackRigs rigs,
        BuzzsawMotionState state,
        Vector3 trunkCenterXZ,
        Vector3 launchDirXZ,
        float launchDistance,
        float sawY,
        float floorY,
        float bladeRadius,
        float activeSpinSpeed,
        bool isDoublePass,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Vector3 apexPos = new Vector3(
            trunkCenterXZ.x + (launchDirXZ.x * launchDistance),
            sawY,
            trunkCenterXZ.z + (launchDirXZ.z * launchDistance)
        );

        IEnumerator pass1Out = RunLinearSawPass(
            context, treeVisuals, state, state.EmergePos, apexPos, floorY, bladeRadius,
            OutboundDashDuration, activeSpinSpeed, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (pass1Out.MoveNext() == true)
        {
            yield return pass1Out.Current;
        }

        IEnumerator stall1 = RunApexStall(
            context, treeVisuals, rigs, state, apexPos, floorY, bladeRadius, ApexStallDuration, activeSpinSpeed
        );
        while (stall1.MoveNext() == true)
        {
            yield return stall1.Current;
        }

        IEnumerator pass1Back = BuzzsawCoreCurveHelper.RunCurvedHomingReturn(
            context, treeVisuals, state, trunkCenterXZ, apexPos, state.EmergePos, sawY, floorY,
            bladeRadius, CurvedReturnDuration, activeSpinSpeed * 1.15f, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (pass1Back.MoveNext() == true)
        {
            yield return pass1Back.Current;
        }

        if (isDoublePass == false)
        {
            yield break;
        }

        Vector3 pass2Dir = BuzzsawCoreVisualHelper.ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform, launchDirXZ);
        float pass2Dist = BuzzsawCoreVisualHelper.ComputeLaunchDistance(trunkCenterXZ, context.PlayerTransform);
        Vector3 pass2Start = new Vector3(
            trunkCenterXZ.x + (pass2Dir.x * BuzzsawCoreVisualHelper.SawEmergeOffset),
            sawY,
            trunkCenterXZ.z + (pass2Dir.z * BuzzsawCoreVisualHelper.SawEmergeOffset)
        );
        Vector3 pass2Apex = new Vector3(
            trunkCenterXZ.x + (pass2Dir.x * pass2Dist),
            sawY,
            trunkCenterXZ.z + (pass2Dir.z * pass2Dist)
        );

        IEnumerator retarget = RunDoublePassRetarget(
            context, treeVisuals, rigs, state, state.EmergePos, pass2Start, pass2Apex, floorY, bladeRadius, activeSpinSpeed
        );
        while (retarget.MoveNext() == true)
        {
            yield return retarget.Current;
        }

        state.EmergePos = pass2Start;

        IEnumerator pass2Out = RunLinearSawPass(
            context, treeVisuals, state, pass2Start, pass2Apex, floorY, bladeRadius,
            DoublePassDashDuration, activeSpinSpeed * 1.12f, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (pass2Out.MoveNext() == true)
        {
            yield return pass2Out.Current;
        }

        IEnumerator stall2 = RunApexStall(
            context, treeVisuals, rigs, state, pass2Apex, floorY, bladeRadius, DoublePassStallDuration, activeSpinSpeed
        );
        while (stall2.MoveNext() == true)
        {
            yield return stall2.Current;
        }

        IEnumerator pass2Back = BuzzsawCoreCurveHelper.RunCurvedHomingReturn(
            context, treeVisuals, state, trunkCenterXZ, pass2Apex, pass2Start, sawY, floorY,
            bladeRadius, DoublePassReturnDuration, activeSpinSpeed * 1.18f, damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );
        while (pass2Back.MoveNext() == true)
        {
            yield return pass2Back.Current;
        }
    }

    private static IEnumerator RunLinearSawPass(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BuzzsawMotionState state,
        Vector3 startPos,
        Vector3 endPos,
        float floorY,
        float bladeRadius,
        float duration,
        float spinSpeed,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, startPos);

        float elapsed = 0f;
        float safeDur = Mathf.Max(0.10f, duration);

        while (elapsed < safeDur)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            state.TotalElapsed = state.TotalElapsed + dt;
            float u = Mathf.Clamp01(elapsed / safeDur);
            // Explosive launch curve: bursts out fast instead of drifting slowly off the line
            float eased = 1f - ((1f - u) * (1f - u));
            state.CurrentSawPos = Vector3.Lerp(startPos, endPos, eased);

            state.SpinYaw = AdvanceAngle(state.SpinYaw, spinSpeed * dt);
            BuzzsawCoreVisualHelper.UpdateSawAssembly(treeVisuals, state.CurrentSawPos, state.SpinYaw, 1f, bladeRadius, 0f, 0.03f, state.TotalElapsed);
            context.UpdateBossAudioLoopPosition(state.CurrentSawPos);

            BuzzsawCoreVisualHelper.CheckJumpableSawHit(
                context, state.CurrentSawPos, floorY, bladeRadius, state.SpinYaw,
                damage, poiseDamage, knockbackForce, knockbackUpwardForce
            );

            yield return null;
        }
    }

    private static IEnumerator RunApexStall(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BossCombatAttackRigs rigs,
        BuzzsawMotionState state,
        Vector3 apexPos,
        float floorY,
        float bladeRadius,
        float duration,
        float spinSpeed)
    {
        context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, apexPos);
        float elapsed = 0f;
        float safeDur = Mathf.Max(0.05f, duration);

        while (elapsed < safeDur)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            state.TotalElapsed = state.TotalElapsed + dt;
            float u = Mathf.Clamp01(elapsed / safeDur);

            state.CurrentSawPos = apexPos;
            state.SpinYaw = AdvanceAngle(state.SpinYaw, spinSpeed * 1.20f * dt);
            BuzzsawCoreVisualHelper.UpdateSawAssembly(treeVisuals, apexPos, state.SpinYaw, 1f, bladeRadius, 0f, 0.10f, state.TotalElapsed);

            Vector3 aimTarget = state.EmergePos;
            if (context.PlayerTransform != null)
            {
                aimTarget = context.PlayerTransform.position;
            }
            BuzzsawCoreVisualHelper.UpdateFloorLaneTelegraph(rigs, apexPos, aimTarget, floorY, bladeRadius, u, true, state.TotalElapsed);
            context.UpdateBossAudioLoopPosition(apexPos);

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(false);
        }
    }

    private static IEnumerator RunDoublePassRetarget(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BossCombatAttackRigs rigs,
        BuzzsawMotionState state,
        Vector3 fromPos,
        Vector3 toStartPos,
        Vector3 apexPos,
        float floorY,
        float bladeRadius,
        float spinSpeed)
    {
        context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, fromPos);
        float elapsed = 0f;

        while (elapsed < DoublePassRetargetDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            state.TotalElapsed = state.TotalElapsed + dt;
            float u = Mathf.Clamp01(elapsed / DoublePassRetargetDuration);

            state.SpinYaw = AdvanceAngle(state.SpinYaw, spinSpeed * dt);
            state.CurrentSawPos = Vector3.Lerp(fromPos, toStartPos, u);
            BuzzsawCoreVisualHelper.UpdateSawAssembly(treeVisuals, state.CurrentSawPos, state.SpinYaw, 1f, bladeRadius, 0f, 0.06f, state.TotalElapsed);
            BuzzsawCoreVisualHelper.UpdateFloorLaneTelegraph(rigs, state.CurrentSawPos, apexPos, floorY, bladeRadius, u, true, state.TotalElapsed);
            context.UpdateBossAudioLoopPosition(state.CurrentSawPos);
            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(false);
        }
    }

    private static IEnumerator RunOrbitArc(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BuzzsawMotionState state,
        Vector3 trunkCenterXZ,
        Vector3 startDirXZ,
        float initialOrbitRadius,
        float sawY,
        float floorY,
        float bladeRadius,
        float spinSpeed,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, trunkCenterXZ + (startDirXZ * initialOrbitRadius));

        float startAngle = Mathf.Atan2(startDirXZ.x, startDirXZ.z) * Mathf.Rad2Deg;
        float sweepArcDegrees = 220f;
        float currentRadius = initialOrbitRadius;
        float elapsed = 0f;

        while (elapsed < OrbitSweepDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            state.TotalElapsed = state.TotalElapsed + dt;
            float u = Mathf.Clamp01(elapsed / OrbitSweepDuration);
            float currentAngleRad = (startAngle + (sweepArcDegrees * u)) * Mathf.Deg2Rad;

            if (context.PlayerTransform != null)
            {
                Vector3 toPlayer = context.PlayerTransform.position - trunkCenterXZ;
                toPlayer.y = 0f;
                float targetRadius = Mathf.Clamp(toPlayer.magnitude, 5.5f, 16.5f);
                currentRadius = Mathf.MoveTowards(currentRadius, targetRadius, OrbitRadiusTrackSpeed * dt);
            }

            state.CurrentSawPos = new Vector3(
                trunkCenterXZ.x + (Mathf.Sin(currentAngleRad) * currentRadius),
                sawY,
                trunkCenterXZ.z + (Mathf.Cos(currentAngleRad) * currentRadius)
            );

            state.SpinYaw = AdvanceAngle(state.SpinYaw, spinSpeed * dt);
            BuzzsawCoreVisualHelper.UpdateSawAssembly(treeVisuals, state.CurrentSawPos, state.SpinYaw, 1f, bladeRadius, 0f, 0.04f, state.TotalElapsed);
            context.UpdateBossAudioLoopPosition(state.CurrentSawPos);

            BuzzsawCoreVisualHelper.CheckJumpableSawHit(
                context, state.CurrentSawPos, floorY, bladeRadius, state.SpinYaw,
                damage, poiseDamage, knockbackForce, knockbackUpwardForce
            );

            yield return null;
        }
    }
}
