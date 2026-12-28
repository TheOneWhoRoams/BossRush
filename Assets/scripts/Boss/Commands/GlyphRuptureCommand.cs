using System.Collections;
using UnityEngine;

public class GlyphRuptureCommand : IBossCommand
{
    private const float PlayerSprintSpeed = 9.5f;
    private const float MeleeStartOffset = 2.0f;
    private const float FairWindupReactionMargin = 0.55f;
    private const float CompactWindupMargin = 0.45f;

    private const float SmallInnerBlastRadius = 15.0f;
    private const float MediumInnerBlastRadius = 20.0f;
    private const float LargeInnerBlastRadius = 22.5f;
    private const float CompactMinRadius = 8.5f;
    private const float OuterRingMinMaxRadius = 34.0f;
    private const float OuterRingExtraBandWidth = 12.0f;

    private const float BaseInnerDamageShare = 0.35f;
    private const float BaseOuterDamageShare = 0.65f;
    private const float AftershockPulse1Share = 0.25f;
    private const float AftershockPulse2Share = 0.20f;
    private const float AftershockOuterShare = 0.55f;
    private const float InvertedOuterShare = 0.60f;
    private const float InvertedInnerShare = 0.40f;
    private const float CompactRepelDamageShare = 0.70f;

    private const float MinInnerKnockbackForce = 26.0f;
    private const float MinInnerKnockbackUpward = 7.0f;
    private const float OuterPoiseMultiplier = 0.60f;
    private const float OuterKnockbackMultiplier = 0.45f;
    private const float OuterKnockbackUpMultiplier = 0.40f;

    private const float BaseOuterTelegraphDuration = 0.78f;
    private const float MinOuterTelegraphDuration = 0.55f;
    private const float InvertedOuterTelegraphDuration = 1.05f;
    private const float MinInvertedOuterTelegraph = 0.75f;
    private const float MinCorePunishRecovery = 1.75f;
    private const float CompactCorePunishRecovery = 1.05f;
    private const float BarkRecallLeadTime = 0.45f;
    private const float PostDetonationOverhead = 0.68f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _followUpFlowerSockets = new Vector3[GlyphRuptureHelpers.MaxFollowUpFlowers];

    public GlyphRuptureCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        BossAttackModifier modifier = BossAttackModifier.None)
    {
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
        _modifier = modifier;
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null)
        {
            yield break;
        }

        Vector3 trunkXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;
        Vector3 origin = new Vector3(trunkXZ.x, floorY, trunkXZ.z);
        Vector3 blastCenter = new Vector3(trunkXZ.x, floorY + 1.0f, trunkXZ.z);

        float innerRadius = ResolveArenaInnerBlastRadius(_radius);
        if (_modifier == BossAttackModifier.GlyphRupture_CompactRepel)
        {
            innerRadius = Mathf.Max(CompactMinRadius, innerRadius * 0.50f);
        }

        float outerRadius = Mathf.Max(OuterRingMinMaxRadius, innerRadius + OuterRingExtraBandWidth);
        int flowerCount = GlyphRuptureHelpers.PopulateFollowUpFlowerSockets(
            context.BloomFlowers,
            _followUpFlowerSockets,
            origin,
            innerRadius
        );

        float innerKnockback = Mathf.Max(MinInnerKnockbackForce, _knockbackForce);
        float innerKnockbackUp = Mathf.Max(MinInnerKnockbackUpward, _knockbackUpwardForce);
        float outerPoise = _poiseDamage * OuterPoiseMultiplier;
        float outerKnockback = _knockbackForce * OuterKnockbackMultiplier;
        float outerKnockbackUp = _knockbackUpwardForce * OuterKnockbackUpMultiplier;

        if (_modifier == BossAttackModifier.GlyphRupture_CompactRepel)
        {
            IEnumerator compact = ExecuteCompactRepel(context, origin, blastCenter, innerRadius, innerKnockback, innerKnockbackUp);
            while (compact.MoveNext() == true)
            {
                yield return compact.Current;
            }
            yield break;
        }

        if (_modifier == BossAttackModifier.GlyphRupture_InvertedSequence)
        {
            IEnumerator inverted = ExecuteInvertedSequence(
                context,
                origin,
                blastCenter,
                innerRadius,
                outerRadius,
                innerKnockback,
                innerKnockbackUp,
                outerPoise,
                outerKnockback,
                outerKnockbackUp,
                flowerCount
            );
            while (inverted.MoveNext() == true)
            {
                yield return inverted.Current;
            }
            yield break;
        }

        // Base & Aftershock: Inner Windup -> Inner Blast (+ optional Aftershock 2nd pulse) -> Outer Bloom Ring -> Core Punish
        float windupTime = ComputeFairInnerWindup(innerRadius, context.ActiveWindupMultiplier, FairWindupReactionMargin);
        IEnumerator windup = GlyphRuptureHelpers.ExecuteInnerWindup(context, origin, innerRadius, windupTime);
        while (windup.MoveNext() == true)
        {
            yield return windup.Current;
        }

        bool isAftershock = _modifier == BossAttackModifier.GlyphRupture_Aftershock;
        float pulse1Dmg = _damage * BaseInnerDamageShare;
        float outerDmg = _damage * BaseOuterDamageShare;

        if (isAftershock == true)
        {
            pulse1Dmg = _damage * AftershockPulse1Share;
            outerDmg = _damage * AftershockOuterShare;
        }

        IEnumerator innerBlast1 = GlyphRuptureHelpers.ExecuteInnerDetonation(
            context,
            origin,
            blastCenter,
            innerRadius,
            pulse1Dmg,
            _poiseDamage,
            innerKnockback,
            innerKnockbackUp,
            true,
            isAftershock == false,
            _followUpFlowerSockets,
            flowerCount
        );
        while (innerBlast1.MoveNext() == true)
        {
            yield return innerBlast1.Current;
        }

        if (isAftershock == true)
        {
            IEnumerator pulse2 = GlyphRuptureHelpers.ExecuteAftershockInnerPulse(
                context,
                origin,
                blastCenter,
                innerRadius,
                _damage * AftershockPulse2Share,
                _poiseDamage * 0.70f,
                innerKnockback * 0.85f,
                innerKnockbackUp * 0.80f,
                _followUpFlowerSockets,
                flowerCount
            );
            while (pulse2.MoveNext() == true)
            {
                yield return pulse2.Current;
            }
        }

        float outerTelegraph = Mathf.Max(MinOuterTelegraphDuration, BaseOuterTelegraphDuration * context.ActiveWindupMultiplier);
        IEnumerator outerRing = GlyphRuptureHelpers.ExecuteOuterBloomRing(
            context,
            origin,
            blastCenter,
            innerRadius,
            outerRadius,
            outerTelegraph,
            outerDmg,
            outerPoise,
            outerKnockback,
            outerKnockbackUp,
            true,
            true,
            _followUpFlowerSockets,
            flowerCount
        );
        while (outerRing.MoveNext() == true)
        {
            yield return outerRing.Current;
        }

        IEnumerator stow = GlyphRuptureHelpers.StowFlowersSmoothly(context.BloomFlowers, _followUpFlowerSockets, flowerCount);
        while (stow.MoveNext() == true)
        {
            yield return stow.Current;
        }

        float targetPunish = Mathf.Max(MinCorePunishRecovery, _recoveryDuration);
        IEnumerator recovery = ExecuteCorePunishWait(context, targetPunish - PostDetonationOverhead, false, origin, innerRadius);
        while (recovery.MoveNext() == true)
        {
            yield return recovery.Current;
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null)
        {
            return;
        }

        context.StopBossAudioLoop();
        context.SetTelegraphVisualEnabled(false);
        context.SetShockwaveVisualEnabled(false);
        context.SetOuterRingVisualEnabled(false);

        if (context.BloomFlowers != null)
        {
            context.BloomFlowers.StowAllFlowers();
        }

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCorePunishWindow(false);
            context.TreeVisuals.SetCoreChargeShake(0f);
            context.TreeVisuals.SetCoreExposed(false);
        }
    }

    private IEnumerator ExecuteCompactRepel(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float compactRadius,
        float innerKnockback,
        float innerKnockbackUp)
    {
        float compactWindup = ComputeFairInnerWindup(compactRadius, context.ActiveWindupMultiplier, CompactWindupMargin);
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
            _damage * CompactRepelDamageShare,
            _poiseDamage,
            innerKnockback,
            innerKnockbackUp,
            true,
            false,
            _followUpFlowerSockets,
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

    private IEnumerator ExecuteInvertedSequence(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        float outerRadius,
        float innerKnockback,
        float innerKnockbackUp,
        float outerPoise,
        float outerKnockback,
        float outerKnockbackUp,
        int flowerCount)
    {
        // 1. Outer Bloom Ring triggers FIRST (flushes ranged players inward toward the trunk)
        float outerTelegraph = Mathf.Max(MinInvertedOuterTelegraph, InvertedOuterTelegraphDuration * context.ActiveWindupMultiplier);
        IEnumerator outerFirst = GlyphRuptureHelpers.ExecuteOuterBloomRing(
            context,
            origin,
            blastCenter,
            innerRadius,
            outerRadius,
            outerTelegraph,
            _damage * InvertedOuterShare,
            outerPoise,
            outerKnockback,
            outerKnockbackUp,
            false,
            false,
            _followUpFlowerSockets,
            flowerCount
        );
        while (outerFirst.MoveNext() == true)
        {
            yield return outerFirst.Current;
        }

        IEnumerator stow = GlyphRuptureHelpers.StowFlowersSmoothly(context.BloomFlowers, _followUpFlowerSockets, flowerCount);
        while (stow.MoveNext() == true)
        {
            yield return stow.Current;
        }

        // 2. Inner Glyph Rupture immediately follows!
        float innerWindup = ComputeFairInnerWindup(innerRadius, context.ActiveWindupMultiplier, FairWindupReactionMargin);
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
            _damage * InvertedInnerShare,
            _poiseDamage,
            innerKnockback,
            innerKnockbackUp,
            true,
            false,
            _followUpFlowerSockets,
            0
        );
        while (innerBlast.MoveNext() == true)
        {
            yield return innerBlast.Current;
        }

        float targetPunish = Mathf.Max(MinCorePunishRecovery, _recoveryDuration);
        IEnumerator recovery = ExecuteCorePunishWait(context, targetPunish - 0.28f, true, origin, innerRadius);
        while (recovery.MoveNext() == true)
        {
            yield return recovery.Current;
        }

        context.SetShockwaveVisualEnabled(false);
    }

    private IEnumerator ExecuteCorePunishWait(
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
                    float fadeProgress = Mathf.Clamp01(elapsed / Mathf.Min(0.85f, waitDuration));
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

    private float ComputeFairInnerWindup(float innerRadius, float activeWindupMultiplier, float reactionMargin)
    {
        float sprintDistance = innerRadius - MeleeStartOffset;
        if (sprintDistance < 1.0f)
        {
            sprintDistance = 1.0f;
        }

        float fairMin = (sprintDistance / PlayerSprintSpeed) + reactionMargin;
        float scaled = _windupDuration * activeWindupMultiplier;
        if (scaled < fairMin)
        {
            return fairMin;
        }

        return scaled;
    }

    private float ResolveArenaInnerBlastRadius(float ruleSizeRadius)
    {
        if (ruleSizeRadius < 8f)
        {
            return SmallInnerBlastRadius;
        }

        if (ruleSizeRadius <= 12f)
        {
            return MediumInnerBlastRadius;
        }

        return LargeInnerBlastRadius;
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        return value;
    }
}
