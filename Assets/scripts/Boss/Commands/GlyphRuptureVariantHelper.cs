using System.Collections;
using UnityEngine;

public static class GlyphRuptureVariantHelper
{
    private const float InvertedOuterShare = 0.60f;
    private const float InvertedInnerShare = 0.40f;
    private const float CompactRepelDamageShare = 0.70f;
    private const float InvertedOuterTelegraphDuration = 1.05f;
    private const float MinInvertedOuterTelegraph = 0.75f;
    private const float CompactCorePunishRecovery = 1.05f;
    private const float BarkRecallLeadTime = 0.45f;

    public static IEnumerator ExecuteCompactRepel(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float compactRadius,
        float compactWindup,
        float damage,
        float poiseDamage,
        float innerKnockback,
        float innerKnockbackUp,
        Vector3[] followUpFlowerSockets)
    {
        IEnumerator windup = GlyphRuptureHelpers.ExecuteInnerWindup(context, origin, compactRadius, compactWindup);
        while (windup.MoveNext() == true)
        {
            yield return windup.Current;
        }

        IEnumerator blast = GlyphRuptureHelpers.ExecuteInnerDetonation(
            context,
            origin,
            blastCenter,
            compactRadius,
            damage * CompactRepelDamageShare,
            poiseDamage,
            innerKnockback,
            innerKnockbackUp,
            true,
            false,
            followUpFlowerSockets,
            0
        );
        while (blast.MoveNext() == true)
        {
            yield return blast.Current;
        }

        IEnumerator recovery = ExecuteCorePunishWait(context, CompactCorePunishRecovery, true, origin, compactRadius);
        while (recovery.MoveNext() == true)
        {
            yield return recovery.Current;
        }

        context.SetShockwaveVisualEnabled(false);
    }

    public static IEnumerator ExecuteInvertedSequence(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        float outerRadius,
        float innerWindup,
        float targetPunishRecovery,
        float damage,
        float poiseDamage,
        float innerKnockback,
        float innerKnockbackUp,
        float outerPoise,
        float outerKnockback,
        float outerKnockbackUp,
        Vector3[] followUpFlowerSockets,
        int flowerCount)
    {
        // 1. Outer Bloom Ring triggers FIRST (flushes ranged players inward toward the trunk)
        float outerTelegraph = Mathf.Max(
            MinInvertedOuterTelegraph,
            InvertedOuterTelegraphDuration * context.ActiveWindupMultiplier
        );
        IEnumerator outerFirst = GlyphRuptureHelpers.ExecuteOuterBloomRing(
            context,
            origin,
            blastCenter,
            innerRadius,
            outerRadius,
            outerTelegraph,
            damage * InvertedOuterShare,
            outerPoise,
            outerKnockback,
            outerKnockbackUp,
            false,
            false,
            followUpFlowerSockets,
            flowerCount
        );
        while (outerFirst.MoveNext() == true)
        {
            yield return outerFirst.Current;
        }

        IEnumerator stow = GlyphRuptureHelpers.StowFlowersSmoothly(context.BloomFlowers, followUpFlowerSockets, flowerCount);
        while (stow.MoveNext() == true)
        {
            yield return stow.Current;
        }

        // 2. Inner Glyph Rupture immediately follows!
        IEnumerator windup = GlyphRuptureHelpers.ExecuteInnerWindup(context, origin, innerRadius, innerWindup);
        while (windup.MoveNext() == true)
        {
            yield return windup.Current;
        }

        IEnumerator innerBlast = GlyphRuptureHelpers.ExecuteInnerDetonation(
            context,
            origin,
            blastCenter,
            innerRadius,
            damage * InvertedInnerShare,
            poiseDamage,
            innerKnockback,
            innerKnockbackUp,
            true,
            false,
            followUpFlowerSockets,
            0
        );
        while (innerBlast.MoveNext() == true)
        {
            yield return innerBlast.Current;
        }

        IEnumerator recovery = ExecuteCorePunishWait(context, targetPunishRecovery - 0.28f, true, origin, innerRadius);
        while (recovery.MoveNext() == true)
        {
            yield return recovery.Current;
        }

        context.SetShockwaveVisualEnabled(false);
    }

    public static IEnumerator ExecuteCorePunishWait(
        BossContext context,
        float waitDuration,
        bool fadeInnerRuneDuringWait,
        Vector3 origin,
        float innerRadius)
    {
        bool barkRecallStarted = false;
        bool retractedEarly = false;

        if (context.TreeVisuals != null && context.TreeVisuals.IsCoreExposed == true)
        {
            context.TreeVisuals.SetCorePunishWindow(true);
        }

        if (waitDuration > 0f)
        {
            float effectiveWait = waitDuration;
            float fadeSpan = Mathf.Min(0.85f, waitDuration);
            float elapsed = 0f;
            while (elapsed < effectiveWait)
            {
                elapsed = elapsed + Time.deltaTime;

                if (retractedEarly == false && context.TreeVisuals != null && context.TreeVisuals.IsCoreExposed == false)
                {
                    retractedEarly = true;
                    barkRecallStarted = true;
                    float remaining = effectiveWait - elapsed;
                    if (remaining > BarkRecallLeadTime)
                    {
                        effectiveWait = elapsed + BarkRecallLeadTime;
                    }
                }

                float timeLeft = effectiveWait - elapsed;

                if (fadeInnerRuneDuringWait == true)
                {
                    float fadeProgress = Mathf.Clamp01(elapsed / fadeSpan);
                    context.UpdateShockwaveRuneVisual(origin, innerRadius, 1.08f, Mathf.Lerp(0.85f, 0f, fadeProgress), 0f);
                }

                if (elapsed >= (effectiveWait * 0.50f))
                {
                    context.SetInterruptibleRecovery(true);
                }

                if (barkRecallStarted == false && timeLeft <= BarkRecallLeadTime)
                {
                    barkRecallStarted = true;
                    if (context.TreeVisuals != null)
                    {
                        context.TreeVisuals.RecallBlastedBark();
                    }
                }

                yield return null;
            }
        }

        context.SetInterruptibleRecovery(false);

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCorePunishWindow(false);
            if (barkRecallStarted == false)
            {
                context.TreeVisuals.RecallBlastedBark();
            }
            context.TreeVisuals.SetCoreExposed(false);
        }
    }
}
