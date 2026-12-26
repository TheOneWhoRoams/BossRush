using System.Collections;
using UnityEngine;

public class BloomCommand : IBossCommand
{
    private const float MinWindupDuration = 0.55f;
    private const float PostSpawnHoldDuration = 0.25f;
    private const float StowDuration = 0.40f;
    private const int MaxSelectedSockets = 6;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _selectedSockets = new Vector3[MaxSelectedSockets];

    public BloomCommand(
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

        // Bloom keeps the Core shielded per Boss01 spec
        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreExposed(false);
        }

        BossBloomFlowerPool flowerPool = context.BloomFlowers;
        BossVolatilePool volatilePool = context.VolatilePool;
        if (flowerPool == null || volatilePool == null)
        {
            yield break;
        }

        int desiredCount = ResolveFlowerCountForSize(_radius);
        int availableCapacity = volatilePool.RemainingCapacity;
        int activeFlowerCount = Mathf.Min(desiredCount, availableCapacity);
        if (activeFlowerCount > MaxSelectedSockets)
        {
            activeFlowerCount = MaxSelectedSockets;
        }

        // Respect hard active-entity cap: if arena is already saturated, skip cleanly after short recovery
        if (activeFlowerCount <= 0)
        {
            float skipElapsed = 0f;
            while (skipElapsed < 0.35f)
            {
                skipElapsed = skipElapsed + Time.deltaTime;
                yield return null;
            }
            yield break;
        }

        int resolvedCount = SelectOuterFlowerSockets(flowerPool, activeFlowerCount, context.PlayerTransform);
        if (resolvedCount <= 0)
        {
            yield break;
        }

        // 1. Windup: flowers rise from root flowerbeds and unfold petals
        float effectiveWindup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float emerge = Mathf.Clamp01(progress * 1.6f);
            float open = Mathf.Clamp01((progress - 0.35f) / 0.65f);
            float glow = Mathf.Lerp(1.0f, 2.5f, progress);

            for (int i = 0; i < resolvedCount; i++)
            {
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, false, glow);
            }

            yield return null;
        }

        // 2. Spawn proximity-armed homing volatiles from each bloomed bud
        float orbDamage = _damage * 0.75f;
        float orbPoise = _poiseDamage * 0.45f;
        float orbKnockback = _knockbackForce * 0.45f;
        float orbKnockbackUp = _knockbackUpwardForce * 0.35f;
        Vector3 trunkXZ = context.TrunkCenterXZ;

        for (int i = 0; i < resolvedCount; i++)
        {
            Vector3 budPos = flowerPool.GetFlowerBudWorldPosition(i);
            Vector3 inwardDir = trunkXZ - budPos;
            inwardDir.y = 0f;
            if (inwardDir.sqrMagnitude > 0.001f)
            {
                inwardDir.Normalize();
            }
            else
            {
                inwardDir = Vector3.forward;
            }

            Vector3 launchVel = (inwardDir * 2.4f) + (Vector3.up * 2.6f);
            volatilePool.TrySpawnVolatile(budPos, launchVel, orbDamage, orbPoise, orbKnockback, orbKnockbackUp);
        }

        // 3. Brief open hold, then close petals and stow beneath flowerbeds
        float holdElapsed = 0f;
        while (holdElapsed < PostSpawnHoldDuration)
        {
            holdElapsed = holdElapsed + Time.deltaTime;
            for (int i = 0; i < resolvedCount; i++)
            {
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], 1f, 1f, false, 1.5f);
            }
            yield return null;
        }

        float stowElapsed = 0f;
        while (stowElapsed < StowDuration)
        {
            stowElapsed = stowElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(stowElapsed / StowDuration);
            float open = 1f - Mathf.Clamp01(progress * 1.5f);
            float emerge = 1f - Mathf.Clamp01((progress - 0.25f) / 0.75f);

            for (int i = 0; i < resolvedCount; i++)
            {
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, false, Mathf.Lerp(1.2f, 0.3f, progress));
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();

        float remainingRecovery = _recoveryDuration - (PostSpawnHoldDuration + StowDuration);
        if (remainingRecovery > 0f)
        {
            context.SetInterruptibleRecovery(true);
            float recoveryElapsed = 0f;
            while (recoveryElapsed < remainingRecovery)
            {
                recoveryElapsed = recoveryElapsed + Time.deltaTime;
                yield return null;
            }
            context.SetInterruptibleRecovery(false);
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context != null && context.BloomFlowers != null)
        {
            context.BloomFlowers.StowAllFlowers();
        }
    }

    private int ResolveFlowerCountForSize(float radius)
    {
        if (radius < 8f)
        {
            return 3;
        }

        if (radius <= 12f)
        {
            return 4;
        }

        return 6;
    }

    private int SelectOuterFlowerSockets(BossBloomFlowerPool flowerPool, int count, Transform playerTransform)
    {
        int outerTotal = flowerPool.OuterSocketCount;
        if (outerTotal <= 0)
        {
            return 0;
        }

        int finalCount = Mathf.Min(count, outerTotal);
        if (finalCount > MaxSelectedSockets)
        {
            finalCount = MaxSelectedSockets;
        }

        // Start from the outer socket closest to the player so volatiles always spawn visibly in front of them
        int startSocket = 0;
        if (playerTransform != null)
        {
            float bestDistSq = float.MaxValue;
            Vector3 playerPos = playerTransform.position;
            for (int i = 0; i < outerTotal; i++)
            {
                Vector3 sock = flowerPool.GetOuterSocketPosition(i);
                float dx = sock.x - playerPos.x;
                float dz = sock.z - playerPos.z;
                float dSq = (dx * dx) + (dz * dz);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    startSocket = i;
                }
            }
        }

        int stride = 1;
        if (finalCount <= 3 && outerTotal >= 6)
        {
            stride = 2;
        }

        for (int i = 0; i < finalCount; i++)
        {
            int socketIdx = (startSocket + (i * stride)) % outerTotal;
            _selectedSockets[i] = flowerPool.GetOuterSocketPosition(socketIdx);
        }

        return finalCount;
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
