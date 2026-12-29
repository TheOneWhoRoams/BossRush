using System.Collections;
using UnityEngine;

public class BloomCommand : IBossCommand
{
    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _selectedSockets = new Vector3[BloomSocketSelector.MaxSelectedSockets];
    private readonly bool[] _staggeredEmergedFlags = new bool[BloomSocketSelector.MaxSelectedSockets];
    private readonly bool[] _staggeredSpawnedFlags = new bool[BloomSocketSelector.MaxSelectedSockets];
    private readonly int[] _candidateSocketIndices = new int[BloomSocketSelector.MaxCandidateSockets];
    private readonly float[] _candidateSocketDistSq = new float[BloomSocketSelector.MaxCandidateSockets];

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

        if (_modifier == BossAttackModifier.Bloom_PursuitOrb)
        {
            IEnumerator pursuit = BloomVariantHelper.ExecutePursuitOrb(
                context,
                flowerPool,
                _selectedSockets,
                _candidateSocketIndices,
                _candidateSocketDistSq,
                _windupDuration,
                _recoveryDuration,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (pursuit.MoveNext() == true)
            {
                yield return pursuit.Current;
            }
            yield break;
        }

        if (_modifier == BossAttackModifier.Bloom_Minefield)
        {
            IEnumerator mines = BloomVariantHelper.ExecuteMinefield(
                context,
                flowerPool,
                _selectedSockets,
                _windupDuration,
                _recoveryDuration,
                _radius,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (mines.MoveNext() == true)
            {
                yield return mines.Current;
            }
            yield break;
        }

        int desiredCount = BloomSocketSelector.ResolveFlowerCountForSize(_radius);
        int availableCapacity = volatilePool.RemainingCapacity;
        int activeFlowerCount = Mathf.Min(desiredCount, availableCapacity);
        if (activeFlowerCount > BloomSocketSelector.MaxSelectedSockets)
        {
            activeFlowerCount = BloomSocketSelector.MaxSelectedSockets;
        }

        if (activeFlowerCount <= 0)
        {
            IEnumerator skip = BloomFlowerCycleHelper.WaitShortSkipRecovery();
            while (skip.MoveNext() == true)
            {
                yield return skip.Current;
            }
            yield break;
        }

        int resolvedCount = BloomSocketSelector.SelectOuterFlowerSockets(
            flowerPool,
            activeFlowerCount,
            context.PlayerTransform,
            _selectedSockets,
            _candidateSocketIndices,
            _candidateSocketDistSq
        );
        if (resolvedCount <= 0)
        {
            yield break;
        }

        if (_modifier == BossAttackModifier.Bloom_Staggered)
        {
            IEnumerator staggered = BloomVariantHelper.ExecuteStaggeredBloom(
                context,
                flowerPool,
                volatilePool,
                _selectedSockets,
                _staggeredEmergedFlags,
                _staggeredSpawnedFlags,
                resolvedCount,
                _recoveryDuration,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (staggered.MoveNext() == true)
            {
                yield return staggered.Current;
            }
            yield break;
        }

        // Base Bloom: simultaneous emergence -> volatile spawn -> stow -> recovery
        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, _selectedSockets[0]);

        float effectiveWindup = Mathf.Max(
            BloomFlowerCycleHelper.MinWindupDuration,
            _windupDuration * context.ActiveWindupMultiplier
        );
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

        for (int i = 0; i < resolvedCount; i++)
        {
            BloomFlowerCycleHelper.SpawnVolatileFromBud(
                context,
                flowerPool,
                volatilePool,
                i,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
        }

        IEnumerator holdAndStow = BloomFlowerCycleHelper.HoldAndStowFlowers(flowerPool, _selectedSockets, resolvedCount, false);
        while (holdAndStow.MoveNext() == true)
        {
            yield return holdAndStow.Current;
        }

        IEnumerator tailRec = BloomFlowerCycleHelper.WaitRemainingRecovery(
            context,
            _recoveryDuration,
            BloomFlowerCycleHelper.PostSpawnHoldDuration + BloomFlowerCycleHelper.StowDuration
        );
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null)
        {
            return;
        }

        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();

        if (context.BloomFlowers != null)
        {
            context.BloomFlowers.StowAllFlowers();
        }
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
