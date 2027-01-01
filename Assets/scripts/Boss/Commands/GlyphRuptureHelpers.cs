using System.Collections;
using UnityEngine;

public static class GlyphRuptureHelpers
{
    public const int MaxFollowUpFlowers = 12;
    private const float InnerBorderFlowerOffset = 1.5f;
    private const float InitialRuneReveal = 0.08f;
    private const float InnerBlastFlashDuration = 0.48f;
    private const int InnerBlastPulseCount = 3;
    private const float InnerBlastPulseInterval = 0.17f;
    private const float AftershockTelegraphDuration = 0.55f;
    private const float OuterDetonationFlashDuration = 0.30f;
    private const float FlowerStowDuration = 0.38f;

    public static int PopulateFollowUpFlowerSockets(
        BossBloomFlowerPool flowerPool,
        Vector3[] socketBuffer,
        Vector3 origin,
        float innerRadius)
    {
        if (flowerPool == null || socketBuffer == null)
        {
            return 0;
        }

        int capacity = flowerPool.TotalFlowerCapacity;
        if (capacity <= 0)
        {
            return 0;
        }

        if (capacity > socketBuffer.Length)
        {
            capacity = socketBuffer.Length;
        }

        int placed = 0;
        int outerCount = flowerPool.OuterSocketCount;
        for (int i = 0; i < outerCount; i++)
        {
            if (placed >= capacity)
            {
                break;
            }

            socketBuffer[placed] = flowerPool.GetOuterSocketPosition(i);
            placed = placed + 1;
        }

        int borderSlots = capacity - placed;
        if (borderSlots > 0)
        {
            float borderRadius = innerRadius + InnerBorderFlowerOffset;
            float angleStep = (Mathf.PI * 2f) / borderSlots;
            float angleOffset = angleStep * 0.5f;

            for (int i = 0; i < borderSlots; i++)
            {
                float angle = angleOffset + (i * angleStep);
                socketBuffer[placed] = new Vector3(
                    origin.x + (Mathf.Cos(angle) * borderRadius),
                    origin.y,
                    origin.z + (Mathf.Sin(angle) * borderRadius)
                );
                placed = placed + 1;
            }
        }

        return placed;
    }

    public static void UpdateFollowUpFlowers(
        BossBloomFlowerPool flowerPool,
        Vector3[] sockets,
        int flowerCount,
        float emerge,
        float open,
        float glowIntensity)
    {
        if (flowerPool == null || sockets == null || flowerCount <= 0)
        {
            return;
        }

        for (int i = 0; i < flowerCount; i++)
        {
            flowerPool.UpdateFlowerPose(i, sockets[i], emerge, open, true, glowIntensity);
        }
    }

    public static IEnumerator ExecuteInnerWindup(
        BossContext context,
        Vector3 origin,
        float innerRadius,
        float effectiveWindup)
    {
        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreExposed(false);
            context.TreeVisuals.SetCoreChargeShake(0f);
        }

        context.SetTelegraphVisualEnabled(true);
        context.SetOuterRingVisualEnabled(false);
        context.UpdateShockwaveRuneVisual(origin, innerRadius, InitialRuneReveal, 1.0f, 0.0f);
        context.SetShockwaveVisualEnabled(true);
        context.StartBossAudioLoop(CombatAudioCueId.BossRuneChargeLoop, origin);

        float elapsed = 0f;
        float safeWindup = Mathf.Max(0.05f, effectiveWindup);
        while (elapsed < effectiveWindup)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / safeWindup);
            float reveal = Mathf.Lerp(InitialRuneReveal, 1.02f, progress);
            context.UpdateShockwaveRuneVisual(origin, innerRadius, reveal, 1.0f, 0.0f);

            if (context.TreeVisuals != null)
            {
                context.TreeVisuals.SetCoreChargeShake(progress);
            }

            yield return null;
        }
    }

    public static IEnumerator ExecuteInnerDetonation(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool blastBarkOutward,
        bool startEarlyFlowerEmerge,
        Vector3[] flowerSockets,
        int flowerCount)
    {
        context.SetTelegraphVisualEnabled(false);

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreChargeShake(0f);
            context.TreeVisuals.SetCoreExposed(true);
            context.TreeVisuals.SetCorePunishWindow(true);
            if (blastBarkOutward == true)
            {
                context.TreeVisuals.TriggerBarkBlastOutward(innerRadius);
            }
        }

        context.StopBossAudioLoop();
        BossCombatHitHelper.ClearHitTargets(context);
        TriggerInnerDetonationPulse(context, origin, blastCenter, innerRadius, damage, poiseDamage, knockbackForce, knockbackUpwardForce);

        BossBloomFlowerPool flowerPool = context.BloomFlowers;
        int nextPulseIndex = 1;
        float lastPulseElapsed = 0f;
        float elapsed = 0f;
        while (elapsed < InnerBlastFlashDuration)
        {
            elapsed = elapsed + Time.deltaTime;

            while (nextPulseIndex < InnerBlastPulseCount && elapsed >= (nextPulseIndex * InnerBlastPulseInterval))
            {
                TriggerInnerDetonationPulse(context, origin, blastCenter, innerRadius, damage, poiseDamage, knockbackForce, knockbackUpwardForce);
                lastPulseElapsed = elapsed;
                nextPulseIndex = nextPulseIndex + 1;
            }

            float linearProgress = Mathf.Clamp01(elapsed / InnerBlastFlashDuration);
            float pulseFlash = 1.0f - Mathf.Clamp01((elapsed - lastPulseElapsed) / InnerBlastPulseInterval);
            float fadeAlpha = Mathf.Lerp(1.0f, 0.85f, linearProgress);
            context.UpdateShockwaveRuneVisual(origin, innerRadius, 1.08f, fadeAlpha, pulseFlash);

            if (startEarlyFlowerEmerge == true && flowerPool != null && flowerCount > 0)
            {
                UpdateFollowUpFlowers(flowerPool, flowerSockets, flowerCount, linearProgress * 0.45f, 0f, 1.4f);
            }

            yield return null;
        }
    }

    private static void TriggerInnerDetonationPulse(
        BossContext context, Vector3 origin, Vector3 blastCenter, float innerRadius,
        float damage, float poiseDamage, float knockbackForce, float knockbackUpwardForce)
    {
        context.PlayAudioAt(CombatAudioCueId.BossCoreShockwaveBoom, context.CoreWorldPosition);
        context.TriggerCoreShockwaveBurst(context.CoreWorldPosition, innerRadius);
        BossCombatHitHelper.ApplyOverlapSphereHit(
            context, blastCenter, innerRadius, origin, damage, poiseDamage, knockbackForce, knockbackUpwardForce, true
        );
    }

    public static IEnumerator ExecuteAftershockInnerPulse(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        Vector3[] flowerSockets,
        int flowerCount)
    {
        // Re-charge floor runes & Core shake briefly before rapid 2nd inner shockwave
        float telegraphDuration = AftershockTelegraphDuration * context.ActiveWindupMultiplier;
        if (telegraphDuration < 0.42f)
        {
            telegraphDuration = 0.42f;
        }

        context.StartBossAudioLoop(CombatAudioCueId.BossRuneChargeLoop, origin);

        float elapsed = 0f;
        while (elapsed < telegraphDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / telegraphDuration);
            float pulse = 0.5f + (0.5f * Mathf.Sin(elapsed * 30f));

            context.UpdateShockwaveRuneVisual(origin, innerRadius, 1.08f, 0.92f, progress * (0.45f + (pulse * 0.35f)));
            if (context.TreeVisuals != null)
            {
                context.TreeVisuals.SetCoreChargeShake(Mathf.Lerp(0.45f, 1.0f, progress));
            }
            yield return null;
        }

        IEnumerator secondBlast = ExecuteInnerDetonation(
            context,
            origin,
            blastCenter,
            innerRadius,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce,
            false,
            true,
            flowerSockets,
            flowerCount
        );
        while (secondBlast.MoveNext() == true)
        {
            yield return secondBlast.Current;
        }
    }

    public static IEnumerator ExecuteOuterBloomRing(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        float outerRadius,
        float telegraphDuration,
        float outerDamage,
        float outerPoise,
        float outerKnockback,
        float outerKnockbackUp,
        bool fadeInnerRuneDuringTelegraph,
        bool flowersAlreadyEmerging,
        Vector3[] flowerSockets,
        int flowerCount)
    {
        BossBloomFlowerPool flowerPool = context.BloomFlowers;
        context.SetOuterRingVisualEnabled(true);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, origin);

        float startEmerge = 0f;
        if (flowersAlreadyEmerging == true)
        {
            startEmerge = 0.45f;
        }

        float telegraphElapsed = 0f;
        float safeTelegraph = Mathf.Max(0.1f, telegraphDuration);
        while (telegraphElapsed < telegraphDuration)
        {
            telegraphElapsed = telegraphElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(telegraphElapsed / safeTelegraph);

            if (fadeInnerRuneDuringTelegraph == true)
            {
                float innerRuneFade = Mathf.Lerp(0.85f, 0.0f, progress);
                context.UpdateShockwaveRuneVisual(origin, innerRadius, 1.08f, innerRuneFade, 0.0f);
            }

            float emerge = Mathf.Lerp(startEmerge, 1.0f, Mathf.Clamp01(progress * 1.8f));
            float open = Mathf.Clamp01((progress - 0.15f) / 0.85f);
            float flowerGlow = Mathf.Lerp(1.5f, 3.0f, progress);
            UpdateFollowUpFlowers(flowerPool, flowerSockets, flowerCount, emerge, open, flowerGlow);

            float pulse = 0.5f + (0.5f * Mathf.Sin(telegraphElapsed * 22f));
            float ringHeight = Mathf.Lerp(0.38f, 0.78f, progress) + (pulse * 0.12f);
            float brightness = Mathf.Lerp(1.0f, 1.45f, progress);
            float alpha = Mathf.Lerp(0.22f, 0.54f, progress);
            Color telegraphColor = new Color(1.0f * brightness, 0.36f * brightness, 0.05f * brightness, alpha);

            context.UpdateOuterRingVisual(origin, innerRadius, outerRadius, ringHeight, telegraphColor);
            yield return null;
        }

        if (fadeInnerRuneDuringTelegraph == true)
        {
            context.SetShockwaveVisualEnabled(false);
        }

        context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, origin);
        BossCombatHitHelper.ClearHitTargets(context);
        BossCombatHitHelper.ApplyAnnularRingHit(
            context,
            blastCenter,
            innerRadius,
            outerRadius,
            origin,
            outerDamage,
            outerPoise,
            outerKnockback,
            outerKnockbackUp,
            true
        );

        float flashElapsed = 0f;
        while (flashElapsed < OuterDetonationFlashDuration)
        {
            flashElapsed = flashElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(flashElapsed / OuterDetonationFlashDuration);

            float ringHeight = Mathf.Lerp(1.9f, 0.25f, progress);
            float brightness = Mathf.Lerp(2.1f, 0.9f, progress);
            float alpha = Mathf.Lerp(0.82f, 0.0f, progress);
            Color flashColor = new Color(1.0f * brightness, 0.44f * brightness, 0.07f * brightness, alpha);

            context.UpdateOuterRingVisual(origin, innerRadius, outerRadius, ringHeight, flashColor);
            UpdateFollowUpFlowers(flowerPool, flowerSockets, flowerCount, 1f, 1f, Mathf.Lerp(3.6f, 1.5f, progress));
            yield return null;
        }

        context.SetOuterRingVisualEnabled(false);
    }

    public static IEnumerator StowFlowersSmoothly(
        BossBloomFlowerPool flowerPool,
        Vector3[] flowerSockets,
        int flowerCount)
    {
        if (flowerPool == null || flowerCount <= 0)
        {
            yield break;
        }

        float stowElapsed = 0f;
        while (stowElapsed < FlowerStowDuration)
        {
            stowElapsed = stowElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(stowElapsed / FlowerStowDuration);
            float open = 1f - Mathf.Clamp01(progress * 1.5f);
            float emerge = 1f - Mathf.Clamp01((progress - 0.25f) / 0.75f);
            float glow = Mathf.Lerp(1.4f, 0.3f, progress);

            UpdateFollowUpFlowers(flowerPool, flowerSockets, flowerCount, emerge, open, glow);
            yield return null;
        }

        flowerPool.StowAllFlowers();
    }
}
