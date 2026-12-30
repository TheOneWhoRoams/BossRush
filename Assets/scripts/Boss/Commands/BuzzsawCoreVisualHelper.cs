using UnityEngine;

public static class BuzzsawCoreVisualHelper
{
    public const float SawBladeHeightAboveFloor = 0.58f;
    public const float SawHitMaxFeetHeight = 0.74f;
    public const float SawHitboxCenterHeight = 0.42f;
    public const float SawHitboxHalfHeight = 0.30f;
    public const float SawEmergeOffset = 2.85f;
    public const float MinLaunchDistance = 13.5f;
    public const float MaxLaunchDistance = 21.5f;
    public const float PlayerOvershootDistance = 3.6f;

    private const float TwoPi = Mathf.PI * 2f;
    private const float IdleShieldPitch = -14f;
    private const float FlatBladePitch = 90f;
    private const float BladeRakeYaw = 34f;
    private const float PunishFlarePitch = 52f;
    private const float BladeOuterTipReach = 0.68f;
    private const float UpperCollapseDropDur = 0.14f;
    private const float UpperCollapseTipDur = 0.40f;
    private const float UpperCollapseReboundDur = 0.14f;

    public static float ResolveSawBladeRadius(float radiusPreset)
    {
        if (radiusPreset <= 8f)
        {
            return 1.45f;
        }

        if (radiusPreset >= 12f)
        {
            return 2.30f;
        }

        return 1.85f;
    }

    public static Vector3 ComputeHorizontalDirectionToPlayer(Vector3 originXZ, Transform playerTransform, Vector3 fallbackDir)
    {
        if (playerTransform != null)
        {
            Vector3 delta = playerTransform.position - originXZ;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.001f)
            {
                return delta.normalized;
            }
        }

        Vector3 safeFallback = fallbackDir;
        safeFallback.y = 0f;
        if (safeFallback.sqrMagnitude > 0.001f)
        {
            return safeFallback.normalized;
        }

        return Vector3.forward;
    }

    public static float ComputeLaunchDistance(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return 16.5f;
        }

        Vector3 delta = playerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        float targetDist = delta.magnitude + PlayerOvershootDistance;
        return Mathf.Clamp(targetDist, MinLaunchDistance, MaxLaunchDistance);
    }

    public static void UpdateSawAssembly(
        BossTreeVisualController treeVisuals,
        Vector3 sawWorldPos,
        float spinYawDegrees,
        float bladeFlatness,
        float targetBladeRadius,
        float punishFlareBlend,
        float jitterAmplitude,
        float elapsedTime)
    {
        if (treeVisuals == null)
        {
            return;
        }

        Vector3 jitterOffset = Vector3.zero;
        if (jitterAmplitude > 0.001f)
        {
            float jx = Mathf.Sin(elapsedTime * 54f) * jitterAmplitude;
            float jy = Mathf.Cos(elapsedTime * 47f) * (jitterAmplitude * 0.55f);
            float jz = Mathf.Sin((elapsedTime * 61f) + 1.3f) * jitterAmplitude;
            jitterOffset = new Vector3(jx, jy, jz);
        }

        Vector3 finalPos = sawWorldPos + jitterOffset;
        Transform corePivot = treeVisuals.CorePivot;
        if (corePivot != null)
        {
            corePivot.position = finalPos;
            corePivot.rotation = Quaternion.Euler(0f, spinYawDegrees * 1.25f, 0f);
            corePivot.localScale = treeVisuals.CoreRestScale * (1f + (bladeFlatness * 0.08f));
        }

        Transform barkRing = treeVisuals.OrbitingBarkRing;
        Transform[] slabs = treeVisuals.OrbitingBarkSlabs;
        if (barkRing == null || slabs == null || slabs.Length == 0)
        {
            return;
        }

        barkRing.position = finalPos;
        barkRing.rotation = Quaternion.Euler(0f, spinYawDegrees, 0f);

        float shieldedRadius = treeVisuals.BarkShieldedRadius;
        float radiusFromFlat = Mathf.Lerp(shieldedRadius, targetBladeRadius, bladeFlatness);
        float finalRadius = Mathf.Lerp(radiusFromFlat, targetBladeRadius + 0.65f, punishFlareBlend);

        float pitchFromFlat = Mathf.Lerp(IdleShieldPitch, FlatBladePitch, bladeFlatness);
        float finalPitch = Mathf.Lerp(pitchFromFlat, PunishFlarePitch, punishFlareBlend);
        float finalRakeYaw = Mathf.Lerp(0f, BladeRakeYaw, bladeFlatness) * (1f - punishFlareBlend);

        int count = slabs.Length;
        for (int i = 0; i < count; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            float angle = (TwoPi / count) * i;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            // Pull slabs into one flat horizontal saw plane when active, then let them breathe during punish flare
            float verticalOffset = Mathf.Sin((elapsedTime * 6f) + (i * 1.1f)) * (0.10f * punishFlareBlend);
            slab.localPosition = new Vector3(
                dir.x * finalRadius,
                verticalOffset,
                dir.z * finalRadius
            );

            Quaternion outwardFacing = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion bladeAttitude = Quaternion.Euler(finalPitch, finalRakeYaw, 0f);
            slab.localRotation = outwardFacing * bladeAttitude;
        }
    }

    public static bool UpdateUpperTrunkCollapse(
        BossTreeVisualController treeVisuals,
        float collapseElapsed,
        Vector3 fallDirXZ,
        Vector3 upperFallStartPos,
        Quaternion upperFallStartRot,
        out Vector3 impactPos)
    {
        impactPos = Vector3.zero;
        if (treeVisuals == null || treeVisuals.UpperTrunkPivot == null)
        {
            return false;
        }

        return BossTreeStaggerMotion.EvaluateUpperTrunkCollapse(
            collapseElapsed,
            treeVisuals.UpperTrunkPivot,
            fallDirXZ,
            upperFallStartPos,
            upperFallStartRot,
            treeVisuals.UpperRestWorldPos,
            treeVisuals.UpperRestWorldRot,
            treeVisuals.FloorY,
            treeVisuals.UpperFallOutwardOffset,
            treeVisuals.UpperFallGroundedY,
            UpperCollapseDropDur,
            UpperCollapseTipDur,
            UpperCollapseReboundDur,
            out impactPos
        );
    }

    public static void UpdateUpperTrunkRelift(
        BossTreeVisualController treeVisuals,
        Vector3 groundedPos,
        Quaternion groundedRot,
        float progress)
    {
        if (treeVisuals == null || treeVisuals.UpperTrunkPivot == null)
        {
            return;
        }

        float smooth = progress * progress * (3f - (2f * progress));
        Vector3 liftedPos = Vector3.Lerp(groundedPos, treeVisuals.UpperRestWorldPos, smooth);
        liftedPos.y = liftedPos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.24f);

        treeVisuals.UpperTrunkPivot.position = liftedPos;
        treeVisuals.UpperTrunkPivot.rotation = Quaternion.Slerp(groundedRot, treeVisuals.UpperRestWorldRot, smooth);
    }

    public static void UpdateFloorLaneTelegraph(
        BossCombatAttackRigs rigs,
        Vector3 startXZ,
        Vector3 endXZ,
        float floorY,
        float sawRadius,
        float progress,
        bool isLockedFlash,
        float elapsed)
    {
        if (rigs == null)
        {
            return;
        }

        Vector3 startPos = new Vector3(startXZ.x, floorY + 0.16f, startXZ.z);
        Vector3 endPos = new Vector3(endXZ.x, floorY + 0.16f, endXZ.z);

        Color lineColor = Color.Lerp(new Color(0.24f, 0.90f, 1.0f, 1f), new Color(1.0f, 0.28f, 0.12f, 1f), progress);
        float lineWidth = Mathf.Lerp(0.26f, 0.56f, progress);

        if (isLockedFlash == true)
        {
            float flash = 0.5f + (0.5f * Mathf.Sin(elapsed * 60f));
            lineColor = Color.Lerp(new Color(1.0f, 0.14f, 0.24f, 1f), new Color(1.0f, 0.72f, 0.45f, 1f), flash * 0.75f);
            lineWidth = Mathf.Lerp(0.50f, 0.74f, flash);
        }

        rigs.SetFocusTelegraphVisible(true);
        rigs.UpdateFocusTelegraph(startPos, endPos, lineWidth, lineColor);
    }

    public static bool CheckJumpableSawHit(
        BossContext context,
        Vector3 sawWorldPos,
        float floorY,
        float sawBladeRadius,
        float spinYawDegrees,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (context == null || context.PlayerTransform == null)
        {
            return false;
        }

        float hitRadius = sawBladeRadius + BladeOuterTipReach;
        Vector3 playerPos = context.PlayerTransform.position;
        float dx = playerPos.x - sawWorldPos.x;
        float dz = playerPos.z - sawWorldPos.z;
        float horizontalDistSq = (dx * dx) + (dz * dz);
        float paddedRadius = hitRadius + 0.40f;
        if (horizontalDistSq > (paddedRadius * paddedRadius))
        {
            return false;
        }

        float playerFeetY = playerPos.y;
        if (context.PlayerMainCollider != null)
        {
            playerFeetY = context.PlayerMainCollider.bounds.min.y;
        }

        // Clean Space-bar jump lifts player feet well above shin-height saw blade
        if (playerFeetY > (floorY + SawHitMaxFeetHeight))
        {
            return false;
        }

        Vector3 boxCenter = new Vector3(sawWorldPos.x, floorY + SawHitboxCenterHeight, sawWorldPos.z);
        Vector3 halfExtents = new Vector3(hitRadius, SawHitboxHalfHeight, hitRadius);
        Quaternion orientation = Quaternion.Euler(0f, spinYawDegrees, 0f);

        return BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            orientation,
            sawWorldPos,
            damage,
            poiseDamage * 0.75f,
            knockbackForce * 0.85f,
            knockbackUpwardForce * 0.65f,
            true
        );
    }

    public static void EnsureUpperTrunkSettled(
        BossContext context,
        BossTreeVisualController treeVisuals,
        float startElapsed,
        Vector3 trunkFallDirXZ,
        Vector3 upperFallStartPos,
        Quaternion upperFallStartRot,
        ref bool playedTrunkThud)
    {
        float settleElapsed = startElapsed;
        while (settleElapsed < 0.72f)
        {
            settleElapsed = settleElapsed + 0.08f;
            Vector3 settleImpact;
            bool inRebound = UpdateUpperTrunkCollapse(
                treeVisuals, settleElapsed, trunkFallDirXZ, upperFallStartPos, upperFallStartRot, out settleImpact
            );
            if (inRebound == true && playedTrunkThud == false)
            {
                playedTrunkThud = true;
                context.PlayAudioAt(CombatAudioCueId.BossStaggerCollapse, settleImpact);
            }
        }
    }

    public static System.Collections.IEnumerator ExecuteBladeMorphAndRev(
        BossContext context,
        BossTreeVisualController treeVisuals,
        BuzzsawMotionState motionState,
        Vector3 coreRestPos,
        Vector3 upperFallStartPos,
        float bladeRadius,
        float revDuration,
        float phase2SpeedBoost)
    {
        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, coreRestPos);
        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, coreRestPos);
        context.UpdateBossAudioLoopPitch(0.75f);

        float revElapsed = 0f;
        while (revElapsed < revDuration)
        {
            float dt = Time.deltaTime;
            revElapsed = revElapsed + dt;
            motionState.TotalElapsed = motionState.TotalElapsed + dt;
            float progress = Mathf.Clamp01(revElapsed / revDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            float spinSpeed = Mathf.Lerp(110f, 840f, progress * progress) * phase2SpeedBoost;
            motionState.SpinYaw = BuzzsawCorePassHelper.AdvanceAngle(motionState.SpinYaw, spinSpeed * dt);

            UpdateSawAssembly(
                treeVisuals, coreRestPos, motionState.SpinYaw, smooth, bladeRadius, 0f,
                Mathf.Lerp(0.02f, 0.14f, progress), motionState.TotalElapsed
            );

            if (treeVisuals != null && treeVisuals.UpperTrunkPivot != null)
            {
                float shudder = Mathf.Sin(motionState.TotalElapsed * 42f) * (0.08f * progress);
                treeVisuals.UpperTrunkPivot.position = upperFallStartPos + new Vector3(shudder, 0f, -shudder * 0.6f);
            }

            context.UpdateBossAudioLoopPosition(coreRestPos);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.75f, 1.55f, progress));
            yield return null;
        }
    }
}
