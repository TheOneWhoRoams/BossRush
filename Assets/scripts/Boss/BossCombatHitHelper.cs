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
        if (context == null)
        {
            return false;
        }

        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return false;
        }

        int hitCount = Physics.OverlapBoxNonAlloc(
            boxCenter,
            halfExtents,
            overlapBuffer,
            orientation,
            context.DamageableLayers
        );

        return ProcessOverlapResults(
            context,
            hitCount,
            knockbackOrigin,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce,
            useContextHitDeduplication,
            false,
            Vector3.zero,
            0f,
            float.MaxValue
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
        if (context == null)
        {
            return false;
        }

        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return false;
        }

        int hitCount = Physics.OverlapCapsuleNonAlloc(
            point0,
            point1,
            radius,
            overlapBuffer,
            context.DamageableLayers
        );

        return ProcessOverlapResults(
            context,
            hitCount,
            knockbackOrigin,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce,
            useContextHitDeduplication,
            false,
            Vector3.zero,
            0f,
            float.MaxValue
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
        if (context == null || radius <= 0f)
        {
            return false;
        }

        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return false;
        }

        int hitCount = Physics.OverlapSphereNonAlloc(
            center,
            radius,
            overlapBuffer,
            context.DamageableLayers
        );

        return ProcessOverlapResults(
            context,
            hitCount,
            knockbackOrigin,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce,
            useContextHitDeduplication,
            false,
            Vector3.zero,
            0f,
            float.MaxValue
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
        if (context == null || outerRadius <= 0f || outerRadius <= innerRadius)
        {
            return false;
        }

        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return false;
        }

        int hitCount = Physics.OverlapSphereNonAlloc(
            center,
            outerRadius,
            overlapBuffer,
            context.DamageableLayers
        );

        float safeInner = innerRadius;
        if (safeInner < 0f)
        {
            safeInner = 0f;
        }

        float minDistSq = safeInner * safeInner;
        float maxDistSq = outerRadius * outerRadius;

        bool hitApplied = ProcessOverlapResults(
            context,
            hitCount,
            knockbackOrigin,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce,
            useContextHitDeduplication,
            true,
            center,
            minDistSq,
            maxDistSq
        );

        // Safety fallback if a crowded arena saturated OverlapSphereNonAlloc buffer
        if (hitCount >= overlapBuffer.Length && context.PlayerTransform != null)
        {
            Collider playerCollider = context.PlayerTransform.GetComponentInChildren<Collider>();
            if (playerCollider != null)
            {
                Vector3 playerPos = context.PlayerTransform.position;
                float dx = playerPos.x - center.x;
                float dz = playerPos.z - center.z;
                float horizontalDistSq = (dx * dx) + (dz * dz);

                if (horizontalDistSq >= minDistSq && horizontalDistSq <= maxDistSq)
                {
                    IDamageable playerDamageable = playerCollider.GetComponentInParent<IDamageable>();
                    List<IDamageable> hitTargets = context.HitTargetsBuffer;
                    bool alreadyHit = false;
                    if (useContextHitDeduplication == true && hitTargets != null && playerDamageable != null)
                    {
                        alreadyHit = hitTargets.Contains(playerDamageable);
                    }

                    if (playerDamageable != null && alreadyHit == false)
                    {
                        bool fallbackApplied = ApplyHitEffects(
                            playerCollider,
                            playerDamageable,
                            knockbackOrigin,
                            damage,
                            poiseDamage,
                            knockbackForce,
                            knockbackUpwardForce
                        );

                        if (fallbackApplied == true)
                        {
                            hitApplied = true;
                            if (useContextHitDeduplication == true && hitTargets != null)
                            {
                                hitTargets.Add(playerDamageable);
                            }
                        }
                    }
                }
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

    private static bool ProcessOverlapResults(
        BossContext context,
        int hitCount,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool useContextHitDeduplication,
        bool filterHorizontalBand,
        Vector3 ringCenter,
        float minHorizontalDistSq,
        float maxHorizontalDistSq)
    {
        Collider[] overlapBuffer = context.OverlapBuffer;
        List<IDamageable> hitTargets = context.HitTargetsBuffer;
        bool appliedAnyHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            Collider candidateCollider = overlapBuffer[i];
            if (candidateCollider == null)
            {
                continue;
            }

            IDamageable damageable = candidateCollider.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                continue;
            }

            if (context.IsBossCollider(candidateCollider, damageable) == true)
            {
                continue;
            }

            if (filterHorizontalBand == true)
            {
                Vector3 targetPosition = ResolveTargetWorldPosition(candidateCollider);
                float dx = targetPosition.x - ringCenter.x;
                float dz = targetPosition.z - ringCenter.z;
                float horizontalDistSq = (dx * dx) + (dz * dz);

                if (horizontalDistSq < minHorizontalDistSq || horizontalDistSq > maxHorizontalDistSq)
                {
                    continue;
                }
            }

            if (useContextHitDeduplication == true && hitTargets != null)
            {
                if (hitTargets.Contains(damageable) == true)
                {
                    continue;
                }
            }

            bool applied = ApplyHitEffects(
                candidateCollider,
                damageable,
                knockbackOrigin,
                damage,
                poiseDamage,
                knockbackForce,
                knockbackUpwardForce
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

    private static Vector3 ResolveTargetWorldPosition(Collider candidateCollider)
    {
        Resources targetResources = candidateCollider.GetComponentInParent<Resources>();
        if (targetResources != null)
        {
            return targetResources.transform.position;
        }

        return candidateCollider.transform.position;
    }

    private static bool ApplyHitEffects(
        Collider candidateCollider,
        IDamageable damageable,
        Vector3 knockbackOrigin,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Resources targetResources = candidateCollider.GetComponentInParent<Resources>();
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
            PlayerMotor playerMotor = candidateCollider.GetComponentInParent<PlayerMotor>();
            if (playerMotor != null)
            {
                Vector3 knockbackDirection = playerMotor.transform.position - knockbackOrigin;
                knockbackDirection.y = 0f;
                playerMotor.ApplyKnockback(knockbackDirection, knockbackForce, knockbackUpwardForce);
            }
        }

        return true;
    }
}
