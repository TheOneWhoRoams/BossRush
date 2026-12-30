using System.Collections;
using UnityEngine;

public static class BuzzsawCoreCurveHelper
{
    private const float ReturnTrackingSpeed = 14.5f;
    private const float MaxArenaTrackRadius = 21.5f;
    private const float MaxBezierControlOffset = 16.0f;
    private const float MinLateralCurveOffset = 2.4f;

    public static float ComputeReturnInterceptU(Vector3 startPos, Vector3 endPos, Vector3 targetPos)
    {
        float distFromStart = Vector3.Distance(
            new Vector3(startPos.x, 0f, startPos.z),
            new Vector3(targetPos.x, 0f, targetPos.z)
        );
        float distToEnd = Vector3.Distance(
            new Vector3(targetPos.x, 0f, targetPos.z),
            new Vector3(endPos.x, 0f, endPos.z)
        );
        float total = distFromStart + distToEnd;
        if (total < 0.1f)
        {
            return 0.5f;
        }

        return Mathf.Clamp(distFromStart / total, 0.30f, 0.70f);
    }

    public static Vector3 ComputeHomingBezierControlPoint(
        Vector3 startPos,
        Vector3 endPos,
        Vector3 targetPos,
        float interceptU,
        Vector3 fallbackSideDir)
    {
        float u = Mathf.Clamp(interceptU, 0.25f, 0.75f);
        float oneMinusU = 1f - u;
        float denom = 2f * u * oneMinusU;

        Vector3 throughPoint = targetPos;
        Vector3 chord = endPos - startPos;
        chord.y = 0f;
        if (chord.sqrMagnitude > 0.01f)
        {
            Vector3 chordDir = chord.normalized;
            Vector3 toTarget = throughPoint - startPos;
            toTarget.y = 0f;
            float along = Vector3.Dot(toTarget, chordDir);
            Vector3 perp = toTarget - (chordDir * along);

            // Guarantee a pronounced boomerang curve even if the player stands dead on the straight line
            if (perp.magnitude < MinLateralCurveOffset)
            {
                Vector3 side = new Vector3(-chordDir.z, 0f, chordDir.x);
                if (perp.sqrMagnitude > 0.001f)
                {
                    side = perp.normalized;
                }
                else if (fallbackSideDir.sqrMagnitude > 0.001f)
                {
                    side = fallbackSideDir.normalized;
                }

                throughPoint = throughPoint + (side * (MinLateralCurveOffset - perp.magnitude));
            }
        }

        Vector3 controlPoint = (throughPoint - ((oneMinusU * oneMinusU) * startPos) - ((u * u) * endPos)) / denom;
        controlPoint.y = startPos.y;

        Vector3 midpoint = (startPos + endPos) * 0.5f;
        Vector3 offset = controlPoint - midpoint;
        offset.y = 0f;
        if (offset.magnitude > MaxBezierControlOffset)
        {
            offset = offset.normalized * MaxBezierControlOffset;
            controlPoint = new Vector3(midpoint.x + offset.x, startPos.y, midpoint.z + offset.z);
        }

        return controlPoint;
    }

    public static Vector3 EvaluateQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float u)
    {
        float t = Mathf.Clamp01(u);
        float inv = 1f - t;
        return ((inv * inv) * p0) + ((2f * inv * t) * p1) + ((t * t) * p2);
    }

    public static IEnumerator RunCurvedHomingReturn(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BuzzsawMotionState state,
        Vector3 trunkCenterXZ,
        Vector3 startPos,
        Vector3 endPos,
        float sawY,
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

        Vector3 trackedPos = ResolveClampedPlayerPos(context, trunkCenterXZ, (startPos + endPos) * 0.5f, sawY);
        float interceptU = ComputeReturnInterceptU(startPos, endPos, trackedPos);
        Vector3 chord = endPos - startPos;
        Vector3 fallbackSide = new Vector3(-chord.z, 0f, chord.x);
        Vector3 controlPoint = ComputeHomingBezierControlPoint(startPos, endPos, trackedPos, interceptU, fallbackSide);

        bool trackingLocked = false;
        bool enteredPlayerZone = false;
        float minPlayerDist = float.MaxValue;
        float elapsed = 0f;
        float safeDur = Mathf.Max(0.18f, duration);

        while (elapsed < safeDur)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            state.TotalElapsed = state.TotalElapsed + dt;
            float u = Mathf.Clamp01(elapsed / safeDur);

            if (trackingLocked == false)
            {
                Vector3 livePlayerPos = ResolveClampedPlayerPos(context, trunkCenterXZ, trackedPos, sawY);
                trackedPos = Vector3.MoveTowards(trackedPos, livePlayerPos, ReturnTrackingSpeed * dt);
                controlPoint = ComputeHomingBezierControlPoint(startPos, endPos, trackedPos, interceptU, fallbackSide);
            }

            state.CurrentSawPos = EvaluateQuadraticBezier(startPos, controlPoint, endPos, u);
            state.SpinYaw = BuzzsawCorePassHelper.AdvanceAngle(state.SpinYaw, spinSpeed * dt);
            BuzzsawCoreVisualHelper.UpdateSawAssembly(treeVisuals, state.CurrentSawPos, state.SpinYaw, 1f, bladeRadius, 0f, 0.04f, state.TotalElapsed);
            context.UpdateBossAudioLoopPosition(state.CurrentSawPos);

            bool hitPlayer = BuzzsawCoreVisualHelper.CheckJumpableSawHit(
                context, state.CurrentSawPos, floorY, bladeRadius, state.SpinYaw,
                damage, poiseDamage, knockbackForce, knockbackUpwardForce
            );

            if (trackingLocked == false)
            {
                trackingLocked = ShouldLockTrackingAfterStep(
                    context,
                    state.CurrentSawPos,
                    bladeRadius,
                    hitPlayer,
                    u,
                    interceptU,
                    ref enteredPlayerZone,
                    ref minPlayerDist
                );
            }

            yield return null;
        }
    }

    private static bool ShouldLockTrackingAfterStep(
        BossContext context,
        Vector3 currentSawPos,
        float bladeRadius,
        bool hitPlayer,
        float u,
        float interceptU,
        ref bool enteredPlayerZone,
        ref float minPlayerDist)
    {
        if (hitPlayer == true || u >= (interceptU + 0.04f))
        {
            return true;
        }

        if (context.PlayerTransform == null)
        {
            return false;
        }

        Vector3 p = context.PlayerTransform.position;
        float dx = p.x - currentSawPos.x;
        float dz = p.z - currentSawPos.z;
        float dist = Mathf.Sqrt((dx * dx) + (dz * dz));

        if (dist < (bladeRadius + 2.6f))
        {
            enteredPlayerZone = true;
        }

        if (dist < minPlayerDist)
        {
            minPlayerDist = dist;
            return false;
        }

        if (enteredPlayerZone == true && dist > (minPlayerDist + 0.35f))
        {
            // Saw reached the player and passed them (dodged or jumped over); lock curve back to tree
            return true;
        }

        return false;
    }

    private static Vector3 ResolveClampedPlayerPos(BossContext context, Vector3 trunkCenterXZ, Vector3 fallbackPos, float sawY)
    {
        if (context == null || context.PlayerTransform == null)
        {
            return new Vector3(fallbackPos.x, sawY, fallbackPos.z);
        }

        Vector3 delta = context.PlayerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        if (delta.magnitude > MaxArenaTrackRadius)
        {
            delta = delta.normalized * MaxArenaTrackRadius;
        }

        return new Vector3(trunkCenterXZ.x + delta.x, sawY, trunkCenterXZ.z + delta.z);
    }
}
