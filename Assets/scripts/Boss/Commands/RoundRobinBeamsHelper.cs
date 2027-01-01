using UnityEngine;

public struct RoundRobinSpokeEntry
{
    public float YawDegrees;
    public float TelegraphStartTime;
    public float FireTime;
    public bool IsReverseBeat;
    public bool PlayedLockCue;
    public bool PlayedFireCue;
    public bool HasHitPlayer;
}

public static class RoundRobinBeamsHelper
{
    public const int MaxScheduledSpokes = 48;
    public const float InnerEmitterRadius = 2.15f;
    public const float OuterBeamRange = 33.0f;
    public const float BeamHeightAboveFloor = 1.55f;
    public const float TelegraphLeadSeconds = 0.68f;
    public const float PreFireLockLeadSeconds = 0.55f;
    public const float LockFlashSeconds = 0.16f;
    public const float BeamVisualDuration = 0.44f;
    public const float BeamDamageDuration = 0.34f;
    public const float BeamOuterWidth = 3.00f;
    public const float BeamHitHalfWidth = 1.25f;
    public const float BeamHitHalfHeight = 1.40f;
    public const float ReversePauseSeconds = 0.34f;
    private const float TargetWaveAngularSpeed = 135.0f;

    private static readonly Color TelegraphEarlyColor = new Color(0.24f, 0.92f, 1.0f, 1f);
    private static readonly Color TelegraphMidColor = new Color(1.0f, 0.44f, 0.14f, 1f);
    private static readonly Color TelegraphHotColor = new Color(1.0f, 0.12f, 0.34f, 1f);
    private static readonly Color ReverseShiftColor = new Color(1.0f, 0.82f, 0.22f, 1f);
    private static readonly Color ActiveOuterColorP1 = new Color(0.95f, 0.18f, 0.82f, 1f);
    private static readonly Color ActiveOuterColorP2 = new Color(1.0f, 0.10f, 0.24f, 1f);
    private static readonly Color ActiveCoreColor = new Color(0.94f, 0.99f, 1.0f, 1f);

    public static int BuildSchedule(
        RoundRobinSpokeEntry[] buffer,
        int beamCount,
        float startYaw,
        float initialWindup,
        bool isTwinSpokes,
        bool isReverseSweep,
        out float totalDuration)
    {
        totalDuration = initialWindup + BeamVisualDuration;
        if (buffer == null || buffer.Length == 0)
        {
            return 0;
        }

        int safeBeamCount = Mathf.Clamp(beamCount, 6, 10);
        int halfSteps = safeBeamCount / 2;
        float angleStep = 360f / safeBeamCount;
        // Tight cadence so spoke 0 is still hot when +/-step ignite, preventing lazy single-step dodges
        float stepInterval = Mathf.Clamp(angleStep / TargetWaveAngularSpeed, 0.27f, 0.40f);

        int count = 0;
        float currentFireTime = initialWindup;

        // Full bidirectional sweep: starts at playerYaw (0 deg), fires BOTH CW (+step) and CCW (-step) simultaneously,
        // crossing at 180 deg and wrapping all the way back to 0 deg (or reversing outward from 180 deg on Reverse Sweep)
        for (int step = 0; step <= safeBeamCount; step++)
        {
            bool isReverseBeat = false;
            if (isReverseSweep == true && step == (halfSteps + 1))
            {
                currentFireTime = currentFireTime + ReversePauseSeconds;
                isReverseBeat = true;
            }

            float telegraphStart = ComputeTelegraphStart(step, currentFireTime, initialWindup);

            int angularIndex = step;
            if (isReverseSweep == true && step > halfSteps)
            {
                angularIndex = safeBeamCount - step;
            }

            float offsetDeg = angularIndex * angleStep;
            bool isSingleCenterSpoke = angularIndex == 0 || (angularIndex == halfSteps && (safeBeamCount % 2) == 0);

            if (isSingleCenterSpoke == true)
            {
                count = AppendSpoke(buffer, count, startYaw + offsetDeg, telegraphStart, currentFireTime, isReverseBeat);
                if (isTwinSpokes == true)
                {
                    count = AppendSpoke(buffer, count, startYaw + offsetDeg + 180f, telegraphStart, currentFireTime, isReverseBeat);
                }
            }
            else
            {
                float cwYaw = startYaw + offsetDeg;
                float ccwYaw = startYaw - offsetDeg;
                count = AppendSpoke(buffer, count, cwYaw, telegraphStart, currentFireTime, isReverseBeat);
                count = AppendSpoke(buffer, count, ccwYaw, telegraphStart, currentFireTime, isReverseBeat);

                if (isTwinSpokes == true)
                {
                    count = AppendSpoke(buffer, count, cwYaw + 180f, telegraphStart, currentFireTime, isReverseBeat);
                    count = AppendSpoke(buffer, count, ccwYaw + 180f, telegraphStart, currentFireTime, isReverseBeat);
                }
            }

            float finishTime = currentFireTime + BeamVisualDuration;
            if (finishTime > totalDuration)
            {
                totalDuration = finishTime;
            }

            currentFireTime = currentFireTime + stepInterval;
        }

        return count;
    }

    public static void UpdateActiveWaveFrame(
        BossContext context,
        BossCombatAttackRigs rigs,
        RoundRobinSpokeEntry[] schedule,
        int spokeCount,
        float elapsed,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (rigs != null)
        {
            rigs.AdvanceRoundRobinSigilSpin(Time.deltaTime);
        }

        Vector3 corePos = context.CoreWorldPosition;
        Color outerBeamColor = ActiveOuterColorP1;
        if (context.IsPhase2 == true)
        {
            outerBeamColor = ActiveOuterColorP2;
        }

        int usedSlots = 0;

        for (int i = 0; i < spokeCount; i++)
        {
            RoundRobinSpokeEntry entry = schedule[i];
            float fireEnd = entry.FireTime + BeamVisualDuration;

            if (elapsed < entry.TelegraphStartTime || elapsed > fireEnd)
            {
                continue;
            }

            if (elapsed < entry.FireTime)
            {
                float timeLeft = entry.FireTime - elapsed;
                float leadDuration = Mathf.Max(0.10f, entry.FireTime - entry.TelegraphStartTime);
                float progress = Mathf.Clamp01((elapsed - entry.TelegraphStartTime) / leadDuration);

                if (timeLeft <= LockFlashSeconds && entry.PlayedLockCue == false)
                {
                    entry.PlayedLockCue = true;
                    schedule[i] = entry;
                    context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, corePos);
                }

                if (rigs != null && usedSlots < BossRoundRobinBeamRig.MaxSlots)
                {
                    Color teleColor = EvaluateTelegraphColor(progress, timeLeft, elapsed, entry.IsReverseBeat);
                    float teleWidth = EvaluateTelegraphWidth(progress, timeLeft, elapsed);
                    float sigilReveal = Mathf.Lerp(0.18f, 1.15f, progress);
                    float sigilAlpha = Mathf.Clamp01(progress * 2.4f);
                    float sigilFlash = progress * 0.28f;
                    if (timeLeft <= LockFlashSeconds)
                    {
                        sigilFlash = 0.92f;
                    }

                    rigs.SetRoundRobinSlotTelegraph(
                        usedSlots,
                        trunkCenterXZ,
                        beamWorldY,
                        entry.YawDegrees,
                        InnerEmitterRadius,
                        OuterBeamRange,
                        teleWidth,
                        sigilReveal,
                        sigilAlpha,
                        sigilFlash,
                        teleColor
                    );
                    usedSlots = usedSlots + 1;
                }
            }
            else
            {
                float activeElapsed = elapsed - entry.FireTime;
                float activeProgress = Mathf.Clamp01(activeElapsed / BeamVisualDuration);

                if (entry.PlayedFireCue == false)
                {
                    entry.PlayedFireCue = true;
                    schedule[i] = entry;
                    context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, corePos);
                }

                if (rigs != null && usedSlots < BossRoundRobinBeamRig.MaxSlots)
                {
                    float widthScale = 1f;
                    float sigilAlpha = 1f;
                    if (activeProgress < 0.14f)
                    {
                        // Explosive Kamehameha burst expand on ignition
                        float popU = activeProgress / 0.14f;
                        widthScale = Mathf.Lerp(0.65f, 1.12f, popU);
                    }
                    else if (activeProgress > 0.68f)
                    {
                        float fadeU = Mathf.Clamp01((activeProgress - 0.68f) / 0.32f);
                        widthScale = Mathf.Lerp(1.0f, 0.08f, fadeU);
                        sigilAlpha = 1f - fadeU;
                    }

                    float sigilFlash = Mathf.Lerp(1.0f, 0.18f, activeProgress);
                    rigs.SetRoundRobinSlotActiveBeam(
                        usedSlots,
                        trunkCenterXZ,
                        beamWorldY,
                        entry.YawDegrees,
                        InnerEmitterRadius,
                        OuterBeamRange,
                        BeamOuterWidth * widthScale,
                        sigilAlpha,
                        sigilFlash,
                        outerBeamColor,
                        ActiveCoreColor
                    );
                    usedSlots = usedSlots + 1;
                }

                if (activeElapsed <= BeamDamageDuration && entry.HasHitPlayer == false)
                {
                    bool hit = CheckSpokeHitbox(
                        context,
                        trunkCenterXZ,
                        beamWorldY,
                        entry.YawDegrees,
                        damage,
                        poiseDamage,
                        knockbackForce,
                        knockbackUpwardForce
                    );
                    if (hit == true)
                    {
                        entry.HasHitPlayer = true;
                        schedule[i] = entry;
                    }
                }
            }
        }

        if (rigs != null)
        {
            for (int slot = usedSlots; slot < BossRoundRobinBeamRig.MaxSlots; slot++)
            {
                rigs.HideRoundRobinSlot(slot);
            }
        }
    }

    private static float ComputeTelegraphStart(int step, float fireTime, float initialWindup)
    {
        if (step == 0)
        {
            return 0f;
        }

        float lockTime = initialWindup - PreFireLockLeadSeconds;
        if (lockTime < 0f)
        {
            lockTime = 0f;
        }

        float telegraphStart = fireTime - TelegraphLeadSeconds;
        if (step == 1 && telegraphStart > lockTime)
        {
            // Reveal both CW and CCW side sigils right when the wheel orientation locks
            telegraphStart = lockTime;
        }

        if (telegraphStart < lockTime)
        {
            return lockTime;
        }

        return telegraphStart;
    }

    private static int AppendSpoke(
        RoundRobinSpokeEntry[] buffer,
        int count,
        float yawDegrees,
        float telegraphStart,
        float fireTime,
        bool isReverseBeat)
    {
        if (count >= buffer.Length)
        {
            return count;
        }

        RoundRobinSpokeEntry entry = new RoundRobinSpokeEntry();
        entry.YawDegrees = yawDegrees;
        entry.TelegraphStartTime = telegraphStart;
        entry.FireTime = fireTime;
        entry.IsReverseBeat = isReverseBeat;
        entry.PlayedLockCue = false;
        entry.PlayedFireCue = false;
        entry.HasHitPlayer = false;
        buffer[count] = entry;
        return count + 1;
    }

    private static Color EvaluateTelegraphColor(float progress, float timeLeft, float elapsed, bool highlightReverse)
    {
        Color baseColor = Color.Lerp(TelegraphEarlyColor, TelegraphMidColor, progress);
        if (highlightReverse == true && timeLeft > LockFlashSeconds)
        {
            float shimmer = 0.5f + (0.5f * Mathf.Sin(elapsed * 28f));
            baseColor = Color.Lerp(baseColor, ReverseShiftColor, 0.60f * shimmer);
        }

        if (timeLeft <= LockFlashSeconds)
        {
            float flash = 0.5f + (0.5f * Mathf.Sin(elapsed * 68f));
            return Color.Lerp(TelegraphHotColor, Color.white, 0.45f + (flash * 0.52f));
        }

        return baseColor;
    }

    private static float EvaluateTelegraphWidth(float progress, float timeLeft, float elapsed)
    {
        if (timeLeft <= LockFlashSeconds)
        {
            float flash = 0.5f + (0.5f * Mathf.Sin(elapsed * 68f));
            return Mathf.Lerp(0.45f, 0.78f, flash);
        }

        return Mathf.Lerp(0.12f, 0.36f, progress);
    }

    private static bool CheckSpokeHitbox(
        BossContext context,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        float beamLength = OuterBeamRange - InnerEmitterRadius;
        if (beamLength <= 0.2f)
        {
            return false;
        }

        Quaternion rot = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;
        float midDistance = InnerEmitterRadius + (beamLength * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (forward.x * midDistance),
            beamWorldY,
            trunkCenterXZ.z + (forward.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(BeamHitHalfWidth, BeamHitHalfHeight, beamLength * 0.5f);

        return BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            rot,
            trunkCenterXZ,
            damage,
            poiseDamage * 0.65f,
            knockbackForce * 0.75f,
            knockbackUpwardForce * 0.42f,
            false
        );
    }
}
