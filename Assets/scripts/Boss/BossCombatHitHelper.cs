using System.Collections.Generic;
using UnityEngine;

public static class BossCombatHitHelper
{
    public static bool ApplyOverlapBoxHit(
        BossContext context,
        Vector3 boxCenter,
        Vector3 halfExtents,
        Quaternion orientation,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool useContextHitDeduplication)
    {
        if (HasValidOverlapBuffer(context) == false)
        {
            return false;
        }

        int hitCount = Physics.OverlapBoxNonAlloc(
            boxCenter, halfExtents, context.OverlapBuffer, orientation, context.DamageableLayers
        );

        return ProcessStandardOverlapResults(
            context, hitCount, knockbackOrigin, damage, poiseDamage, knockbackForce, knockbackUpwardForce, useContextHitDeduplication
        );
    }

    public static bool ApplyOverlapCapsuleHit(
        BossContext context,
        Vector3 point0,
        Vector3 point1,
        float radius,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool useContextHitDeduplication)
    {
        if (HasValidOverlapBuffer(context) == false)
        {
            return false;
        }

        int hitCount = Physics.OverlapCapsuleNonAlloc(
            point0, point1, radius, context.OverlapBuffer, context.DamageableLayers
        );

        return ProcessStandardOverlapResults(
            context, hitCount, knockbackOrigin, damage, poiseDamage, knockbackForce, knockbackUpwardForce, useContextHitDeduplication
        );
    }

    public static bool ApplyOverlapSphereHit(
        BossContext context,
        Vector3 center,
        float radius,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool useContextHitDeduplication)
    {
        if (radius <= 0f || HasValidOverlapBuffer(context) == false)
        {
            return false;
        }

        int hitCount = Physics.OverlapSphereNonAlloc(
            center, radius, context.OverlapBuffer, context.DamageableLayers
        );

        return ProcessStandardOverlapResults(
            context, hitCount, knockbackOrigin, damage, poiseDamage, knockbackForce, knockbackUpwardForce, useContextHitDeduplication
        );
    }

    public static bool ApplyAnnularRingHit(
        BossContext context,
        Vector3 center,
        float innerRadius,
        float outerRadius,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool useContextHitDeduplication)
    {
        if (outerRadius <= 0f || outerRadius <= innerRadius || HasValidOverlapBuffer(context) == false)
        {
            return false;
        }

        Collider[] overlapBuffer = context.OverlapBuffer;
        int hitCount = Physics.OverlapSphereNonAlloc(center, outerRadius, overlapBuffer, context.DamageableLayers);

        float safeInner = innerRadius;
        if (safeInner < 0f)
        {
            safeInner = 0f;
        }

        float minDistSq = safeInner * safeInner;
        float maxDistSq = outerRadius * outerRadius;

        bool hitApplied = ProcessOverlapResults(
            context, hitCount, knockbackOrigin, damage, poiseDamage, knockbackForce, knockbackUpwardForce,
            useContextHitDeduplication, true, center, minDistSq, maxDistSq
        );

        // Safety fallback if a crowded arena saturated OverlapSphereNonAlloc buffer
        if (hitCount >= overlapBuffer.Length && context.PlayerTransform != null)
        {
            bool fallbackApplied = TryApplyAnnularPlayerFallback(
                context, center, minDistSq, maxDistSq, knockbackOrigin, damage, poiseDamage,
                knockbackForce, knockbackUpwardForce, useContextHitDeduplication
            );

            if (fallbackApplied == true)
            {
                hitApplied = true;
            }
        }

        return hitApplied;
    }

    public static void ClearHitTargets(BossContext context)
    {
        if (context != null && context.HitTargetsBuffer != null)
        {
            context.HitTargetsBuffer.Clear();
        }
    }

    private static bool ProcessStandardOverlapResults(
        BossContext context,
        int hitCount,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool useContextHitDeduplication)
    {
        return ProcessOverlapResults(
            context, hitCount, knockbackOrigin, damage, poiseDamage, knockbackForce, knockbackUpwardForce,
            useContextHitDeduplication, false, Vector3.zero, 0f, float.MaxValue
        );
    }

    private static bool HasValidOverlapBuffer(BossContext context)
    {
        if (context == null)
        {
            return false;
        }

        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return false;
        }

        return true;
    }

    private static bool TryApplyAnnularPlayerFallback(
        BossContext context, Vector3 center, float minDistSq, float maxDistSq,
        Vector3 knockbackOrigin, float damage, float poiseDamage,
        float knockbackForce, float knockbackUpwardForce, bool useContextHitDeduplication)
    {
        Collider playerCollider = context.PlayerMainCollider;
        if (playerCollider == null)
        {
            playerCollider = context.PlayerTransform.GetComponentInChildren<Collider>();
        }

        if (playerCollider == null)
        {
            return false;
        }

        Vector3 playerPos = context.PlayerTransform.position;
        float dx = playerPos.x - center.x;
        float dz = playerPos.z - center.z;
        float horizontalDistSq = (dx * dx) + (dz * dz);
        if (horizontalDistSq < minDistSq || horizontalDistSq > maxDistSq)
        {
            return false;
        }

        Resources playerResources = context.PlayerResources;
        IDamageable playerDamageable = playerResources;
        if (playerDamageable == null)
        {
            playerDamageable = playerCollider.GetComponentInParent<IDamageable>();
        }

        List<IDamageable> hitTargets = context.HitTargetsBuffer;
        if (playerDamageable == null || (useContextHitDeduplication == true && hitTargets != null && hitTargets.Contains(playerDamageable) == true))
        {
            return false;
        }

        bool fallbackApplied = ApplyHitEffects(
            context, playerCollider, playerDamageable, playerResources, knockbackOrigin,
            damage, poiseDamage, knockbackForce, knockbackUpwardForce
        );

        if (fallbackApplied == true && useContextHitDeduplication == true && hitTargets != null)
        {
            hitTargets.Add(playerDamageable);
        }

        return fallbackApplied;
    }

    private static bool ProcessOverlapResults(
        BossContext context, int hitCount, Vector3 knockbackOrigin,
        float damage, float poiseDamage, float knockbackForce, float knockbackUpwardForce,
        bool useContextHitDeduplication, bool filterHorizontalBand,
        Vector3 ringCenter, float minHorizontalDistSq, float maxHorizontalDistSq)
    {
        Collider[] overlapBuffer = context.OverlapBuffer;
        List<IDamageable> hitTargets = context.HitTargetsBuffer;
        bool appliedAnyHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            Collider candidateCollider = overlapBuffer[i];
            if (candidateCollider == null || context.IsBossTransform(candidateCollider.transform) == true)
            {
                continue;
            }

            IDamageable damageable = candidateCollider.GetComponentInParent<IDamageable>();
            if (damageable == null || context.IsBossCollider(candidateCollider, damageable) == true)
            {
                continue;
            }

            Resources targetResources = ResolveTargetResources(context, candidateCollider, damageable);

            if (filterHorizontalBand == true)
            {
                Vector3 targetPosition = ResolveTargetWorldPosition(candidateCollider, targetResources);
                float dx = targetPosition.x - ringCenter.x;
                float dz = targetPosition.z - ringCenter.z;
                float horizontalDistSq = (dx * dx) + (dz * dz);

                if (horizontalDistSq < minHorizontalDistSq || horizontalDistSq > maxHorizontalDistSq)
                {
                    continue;
                }
            }

            if (useContextHitDeduplication == true && hitTargets != null && hitTargets.Contains(damageable) == true)
            {
                continue;
            }

            bool applied = ApplyHitEffects(
                context, candidateCollider, damageable, targetResources, knockbackOrigin,
                damage, poiseDamage, knockbackForce, knockbackUpwardForce
            );

            if (applied == true)
            {
                appliedAnyHit = true;
                if (useContextHitDeduplication == true && hitTargets != null)
                {
                    hitTargets.Add(damageable);
                }
            }
        }

        return appliedAnyHit;
    }

    private static Resources ResolveTargetResources(BossContext context, Collider candidateCollider, IDamageable damageable)
    {
        if (context != null && context.PlayerResources != null)
        {
            IDamageable playerDamageable = context.PlayerResources;
            if (damageable == playerDamageable)
            {
                return context.PlayerResources;
            }
        }

        return candidateCollider.GetComponentInParent<Resources>();
    }

    private static Vector3 ResolveTargetWorldPosition(Collider candidateCollider, Resources targetResources)
    {
        if (targetResources != null)
        {
            return targetResources.transform.position;
        }

        return candidateCollider.transform.position;
    }

    private static bool ApplyHitEffects(
        BossContext context,
        Collider candidateCollider,
        IDamageable damageable,
        Resources targetResources,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (targetResources != null && targetResources.CanTakeDamage() == false)
        {
            return false;
        }

        damageable.TakeDamage(damage);

        if (targetResources == null || targetResources.IsDead() == true)
        {
            return true;
        }

        if (poiseDamage > 0f)
        {
            targetResources.TakePoiseDamage(poiseDamage);
        }

        if (knockbackForce > 0f || knockbackUpwardForce > 0f)
        {
            PlayerMotor playerMotor = ResolvePlayerMotor(context, candidateCollider, targetResources);
            if (playerMotor != null)
            {
                Vector3 knockbackDirection = playerMotor.transform.position - knockbackOrigin;
                knockbackDirection.y = 0f;
                playerMotor.ApplyKnockback(knockbackDirection, knockbackForce, knockbackUpwardForce);
            }
        }

        return true;
    }

    private static PlayerMotor ResolvePlayerMotor(BossContext context, Collider candidateCollider, Resources targetResources)
    {
        if (context != null && context.PlayerMotor != null && targetResources == context.PlayerResources)
        {
            return context.PlayerMotor;
        }

        return candidateCollider.GetComponentInParent<PlayerMotor>();
    }
}
