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
            useContextHitDeduplication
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
            useContextHitDeduplication
        );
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
        bool useContextHitDeduplication)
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
