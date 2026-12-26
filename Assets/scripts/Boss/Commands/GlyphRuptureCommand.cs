using System.Collections;
using UnityEngine;

public class GlyphRuptureCommand : IBossCommand
{
    private const float PlayerSprintSpeed = 9.5f;
    private const float MeleeStartOffset = 2.0f;
    private const float FairWindupReactionMargin = 0.55f;
    private const float SmallInnerBlastRadius = 15.0f;
    private const float MediumInnerBlastRadius = 20.0f;
    private const float LargeInnerBlastRadius = 22.5f;
    private const float OuterRingMinMaxRadius = 34.0f;
    private const float OuterRingExtraBandWidth = 12.0f;
    private const float InnerBorderFlowerOffset = 1.5f;

    private const float InnerDamageShare = 0.35f;
    private const float OuterDamageShare = 0.65f;
    private const float MinInnerKnockbackForce = 26.0f;
    private const float MinInnerKnockbackUpward = 7.0f;
    private const float OuterPoiseMultiplier = 0.60f;
    private const float OuterKnockbackMultiplier = 0.45f;
    private const float OuterKnockbackUpMultiplier = 0.40f;

    private const float InnerBlastFlashDuration = 0.28f;
    private const float InitialRuneReveal = 0.08f;
    private const float BaseOuterTelegraphDuration = 0.78f;
    private const float MinOuterTelegraphDuration = 0.55f;
    private const float OuterDetonationFlashDuration = 0.30f;
    private const float MinCorePunishRecovery = 1.75f;
    private const float BarkRecallLeadTime = 0.45f;
    private const float FlowerStowDuration = 0.38f;
    private const int MaxFollowUpFlowers = 12;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _followUpFlowerSockets = new Vector3[MaxFollowUpFlowers];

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

        float outerRadius = innerRadius + OuterRingExtraBandWidth;
        if (outerRadius < OuterRingMinMaxRadius)
        {
            outerRadius = OuterRingMinMaxRadius;
        }

        int flowerCount = PopulateFollowUpFlowerSockets(context.BloomFlowers, origin, innerRadius);

        // 1. Windup: lower-trunk danger runes ignite & inner blast edge previews on floor
        yield return ExecuteInnerWindup(context, origin, innerRadius);

        // 2. Inner shockwave detonation: heavy outward knockback + Core opens immediately
        yield return ExecuteInnerShockwaveDetonation(context, origin, blastCenter, innerRadius, flowerCount);

        // 3. Default Follow-Up: Outer Bloom Ring blooms in amber and detonates outside innerRadius
        yield return ExecuteOuterBloomRingFollowUp(context, origin, blastCenter, innerRadius, outerRadius, flowerCount);

        // 4. Core stays exposed during post-detonation punish window, then stows flowers & shields Core
        yield return ExecuteCorePunishRecovery(context, flowerCount);
    }

    public void Cleanup(BossContext context)
    {
        if (context == null)
        {
            return;
        }

        context.SetTelegraphVisualEnabled(false);
        context.SetShockwaveVisualEnabled(false);
        context.SetOuterRingVisualEnabled(false);

        if (context.BloomFlowers != null)
        {
            context.BloomFlowers.StowAllFlowers();
        }

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreChargeShake(0f);
            context.TreeVisuals.SetCoreExposed(false);
        }
    }

    private IEnumerator ExecuteInnerWindup(BossContext context, Vector3 origin, float innerRadius)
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

        float sprintDistance = innerRadius - MeleeStartOffset;
        if (sprintDistance < 1.0f)
        {
            sprintDistance = 1.0f;
        }

        float fairMinWindup = (sprintDistance / PlayerSprintSpeed) + FairWindupReactionMargin;
        float scaledWindup = _windupDuration * context.ActiveWindupMultiplier;
        float effectiveWindup = scaledWindup;
        if (effectiveWindup < fairMinWindup)
        {
            effectiveWindup = fairMinWindup;
        }

        float elapsed = 0f;
        while (elapsed < effectiveWindup)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / effectiveWindup);
            float reveal = Mathf.Lerp(InitialRuneReveal, 1.02f, progress);
            context.UpdateShockwaveRuneVisual(origin, innerRadius, reveal, 1.0f, 0.0f);

            if (context.TreeVisuals != null)
            {
                context.TreeVisuals.SetCoreChargeShake(progress);
            }

            yield return null;
        }
    }

    private IEnumerator ExecuteInnerShockwaveDetonation(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        int flowerCount)
    {
        context.SetTelegraphVisualEnabled(false);

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreChargeShake(0f);
            context.TreeVisuals.SetCoreExposed(true);
            context.TreeVisuals.TriggerBarkBlastOutward(innerRadius);
        }

        context.TriggerCoreShockwaveBurst(context.CoreWorldPosition, innerRadius);

        float innerDamage = _damage * InnerDamageShare;
        float innerKnockback = _knockbackForce;
        if (innerKnockback < MinInnerKnockbackForce)
        {
            innerKnockback = MinInnerKnockbackForce;
        }

        float innerKnockbackUp = _knockbackUpwardForce;
        if (innerKnockbackUp < MinInnerKnockbackUpward)
        {
            innerKnockbackUp = MinInnerKnockbackUpward;
        }

        BossCombatHitHelper.ClearHitTargets(context);
        BossCombatHitHelper.ApplyOverlapSphereHit(
            context,
            blastCenter,
            innerRadius,
            origin,
            innerDamage,
            _poiseDamage,
            innerKnockback,
            innerKnockbackUp,
            true
        );

        BossBloomFlowerPool flowerPool = context.BloomFlowers;

        float elapsed = 0f;
        while (elapsed < InnerBlastFlashDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float linearProgress = Mathf.Clamp01(elapsed / InnerBlastFlashDuration);
            float flashAmount = 1.0f - linearProgress;
            float fadeAlpha = Mathf.Lerp(1.0f, 0.85f, linearProgress);
            context.UpdateShockwaveRuneVisual(origin, innerRadius, 1.08f, fadeAlpha, flashAmount);

            if (flowerPool != null && flowerCount > 0)
            {
                float earlyEmerge = linearProgress * 0.45f;
                UpdateFollowUpFlowers(flowerPool, flowerCount, earlyEmerge, 0f, 1.4f);
            }

            yield return null;
        }
    }

    private IEnumerator ExecuteOuterBloomRingFollowUp(
        BossContext context,
        Vector3 origin,
        Vector3 blastCenter,
        float innerRadius,
        float outerRadius,
        int flowerCount)
    {
        BossBloomFlowerPool flowerPool = context.BloomFlowers;

        float effectiveTelegraph = BaseOuterTelegraphDuration * context.ActiveWindupMultiplier;
        if (effectiveTelegraph < MinOuterTelegraphDuration)
        {
            effectiveTelegraph = MinOuterTelegraphDuration;
        }

        context.SetOuterRingVisualEnabled(true);

        float telegraphElapsed = 0f;
        while (telegraphElapsed < effectiveTelegraph)
        {
            telegraphElapsed = telegraphElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(telegraphElapsed / effectiveTelegraph);

            // Slowly fade the inner floor rune sigil out as the outer amber ring takes over
            float innerRuneFade = Mathf.Lerp(0.85f, 0.0f, progress);
            context.UpdateShockwaveRuneVisual(origin, innerRadius, 1.08f, innerRuneFade, 0.0f);

            float emerge = Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01(progress * 1.8f));
            float open = Mathf.Clamp01((progress - 0.15f) / 0.85f);
            float flowerGlow = Mathf.Lerp(1.5f, 3.0f, progress);
            UpdateFollowUpFlowers(flowerPool, flowerCount, emerge, open, flowerGlow);

            float pulse = 0.5f + (0.5f * Mathf.Sin(telegraphElapsed * 22f));
            float ringHeight = Mathf.Lerp(0.38f, 0.78f, progress) + (pulse * 0.12f);
            float brightness = Mathf.Lerp(1.0f, 1.45f, progress);
            float alpha = Mathf.Lerp(0.22f, 0.54f, progress);
            Color telegraphColor = new Color(1.0f * brightness, 0.36f * brightness, 0.05f * brightness, alpha);

            context.UpdateOuterRingVisual(origin, innerRadius, outerRadius, ringHeight, telegraphColor);

            yield return null;
        }

        context.SetShockwaveVisualEnabled(false);

        // Detonate outer annular ring (everything outside innerRadius up to outerRadius)
        float outerDamage = _damage * OuterDamageShare;
        float outerPoise = _poiseDamage * OuterPoiseMultiplier;
        float outerKnockback = _knockbackForce * OuterKnockbackMultiplier;
        float outerKnockbackUp = _knockbackUpwardForce * OuterKnockbackUpMultiplier;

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

            float flowerGlow = Mathf.Lerp(3.6f, 1.5f, progress);
            UpdateFollowUpFlowers(flowerPool, flowerCount, 1f, 1f, flowerGlow);

            yield return null;
        }

        context.SetOuterRingVisualEnabled(false);
    }

    private IEnumerator ExecuteCorePunishRecovery(BossContext context, int flowerCount)
    {
        BossBloomFlowerPool flowerPool = context.BloomFlowers;

        float stowElapsed = 0f;
        while (stowElapsed < FlowerStowDuration)
        {
            stowElapsed = stowElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(stowElapsed / FlowerStowDuration);
            float open = 1f - Mathf.Clamp01(progress * 1.5f);
            float emerge = 1f - Mathf.Clamp01((progress - 0.25f) / 0.75f);
            float glow = Mathf.Lerp(1.4f, 0.3f, progress);

            UpdateFollowUpFlowers(flowerPool, flowerCount, emerge, open, glow);
            yield return null;
        }

        if (flowerPool != null)
        {
            flowerPool.StowAllFlowers();
        }

        float totalPunishTarget = _recoveryDuration;
        if (totalPunishTarget < MinCorePunishRecovery)
        {
            totalPunishTarget = MinCorePunishRecovery;
        }

        float elapsedSinceOuterBlast = OuterDetonationFlashDuration + FlowerStowDuration;
        float remainingPunishWindow = totalPunishTarget - elapsedSinceOuterBlast;
        bool barkRecallStarted = false;

        if (remainingPunishWindow > 0f)
        {
            float recoveryElapsed = 0f;
            while (recoveryElapsed < remainingPunishWindow)
            {
                recoveryElapsed = recoveryElapsed + Time.deltaTime;
                float timeLeft = remainingPunishWindow - recoveryElapsed;

                if (recoveryElapsed >= (remainingPunishWindow * 0.50f))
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

        if (context.TreeVisuals != null)
        {
            if (barkRecallStarted == false)
            {
                context.TreeVisuals.RecallBlastedBark();
            }
            context.TreeVisuals.SetCoreExposed(false);
        }
    }

    private int PopulateFollowUpFlowerSockets(BossBloomFlowerPool flowerPool, Vector3 origin, float innerRadius)
    {
        if (flowerPool == null)
        {
            return 0;
        }

        int capacity = flowerPool.TotalFlowerCapacity;
        if (capacity <= 0)
        {
            return 0;
        }

        if (capacity > MaxFollowUpFlowers)
        {
            capacity = MaxFollowUpFlowers;
        }

        int placed = 0;

        // First populate the actual outer FlowerbedCradle sockets
        int outerCount = flowerPool.OuterSocketCount;
        for (int i = 0; i < outerCount; i++)
        {
            if (placed >= capacity)
            {
                break;
            }

            _followUpFlowerSockets[placed] = flowerPool.GetOuterSocketPosition(i);
            placed = placed + 1;
        }

        // Fill remaining pooled flowers around the inner danger border so the safe circle edge is unmistakable
        int borderSlots = capacity - placed;
        if (borderSlots > 0)
        {
            float borderRadius = innerRadius + InnerBorderFlowerOffset;
            float angleStep = (Mathf.PI * 2f) / borderSlots;
            float angleOffset = angleStep * 0.5f;

            for (int i = 0; i < borderSlots; i++)
            {
                float angle = angleOffset + (i * angleStep);
                _followUpFlowerSockets[placed] = new Vector3(
                    origin.x + (Mathf.Cos(angle) * borderRadius),
                    origin.y,
                    origin.z + (Mathf.Sin(angle) * borderRadius)
                );
                placed = placed + 1;
            }
        }

        return placed;
    }

    private void UpdateFollowUpFlowers(
        BossBloomFlowerPool flowerPool,
        int flowerCount,
        float emerge,
        float open,
        float glowIntensity)
    {
        if (flowerPool == null || flowerCount <= 0)
        {
            return;
        }

        for (int i = 0; i < flowerCount; i++)
        {
            flowerPool.UpdateFlowerPose(i, _followUpFlowerSockets[i], emerge, open, true, glowIntensity);
        }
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
