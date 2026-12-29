using UnityEngine;

public class BossBloomMinePool
{
    private const int MaxMines = BossBloomVariantHazardBuilder.MaxMines;
    private const float MineLifetime = 10.0f;
    private const float MineTriggerRadius = BossBloomVariantHazardBuilder.MineTriggerRadius;
    private const float MineArmingFuseDuration = 0.24f;
    private const float MineBlastRadius = 3.00f;
    private const float MineBlastFlashDuration = 0.26f;

    private Transform[] _mineRoots;
    private Transform[] _mineBuds;
    private Transform[] _mineBlastSpheres;
    private Renderer[] _mineBlastRenderers;
    private int[] _mineStates;
    private Vector3[] _minePositions;
    private float[] _mineTimers;
    private float[] _mineDamages;
    private float[] _minePoises;
    private float[] _mineKnockbacks;
    private float[] _mineKnockbackUps;
    private int _activeMineCount;

    public int ActiveMineCount
    {
        get { return _activeMineCount; }
    }

    public int RemainingMineCapacity
    {
        get
        {
            int remaining = MaxMines - _activeMineCount;
            if (remaining < 0)
            {
                return 0;
            }
            return remaining;
        }
    }

    public void Initialize(Transform rootParent, BossBloomVariantHazardBuilder builder)
    {
        _mineRoots = new Transform[MaxMines];
        _mineBuds = new Transform[MaxMines];
        _mineBlastSpheres = new Transform[MaxMines];
        _mineBlastRenderers = new Renderer[MaxMines];
        _mineStates = new int[MaxMines];
        _minePositions = new Vector3[MaxMines];
        _mineTimers = new float[MaxMines];
        _mineDamages = new float[MaxMines];
        _minePoises = new float[MaxMines];
        _mineKnockbacks = new float[MaxMines];
        _mineKnockbackUps = new float[MaxMines];
        _activeMineCount = 0;

        builder.BuildMinePool(rootParent, _mineRoots, _mineBuds, _mineBlastSpheres, _mineBlastRenderers);
    }

    public bool TrySpawnMine(
        Vector3 groundPos,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (_mineStates == null || _activeMineCount >= MaxMines)
        {
            return false;
        }

        int freeSlot = -1;
        for (int i = 0; i < _mineStates.Length; i++)
        {
            if (_mineStates[i] == 0)
            {
                freeSlot = i;
                break;
            }
        }

        if (freeSlot < 0)
        {
            return false;
        }

        _mineStates[freeSlot] = 1;
        _activeMineCount = _activeMineCount + 1;
        _minePositions[freeSlot] = groundPos;
        _mineTimers[freeSlot] = 0f;
        _mineDamages[freeSlot] = damage;
        _minePoises[freeSlot] = poiseDamage;
        _mineKnockbacks[freeSlot] = knockbackForce;
        _mineKnockbackUps[freeSlot] = knockbackUpwardForce;

        Transform root = _mineRoots[freeSlot];
        if (root != null)
        {
            root.position = groundPos;
            root.localScale = Vector3.one;
            root.gameObject.SetActive(true);
        }

        if (_mineBlastRenderers[freeSlot] != null)
        {
            _mineBlastRenderers[freeSlot].enabled = false;
        }

        return true;
    }

    public void Tick(float dt, BossContext context)
    {
        if (_mineStates == null || _activeMineCount <= 0)
        {
            return;
        }

        Vector3 playerPos = Vector3.zero;
        bool hasPlayer = context.PlayerTransform != null;
        if (hasPlayer == true)
        {
            playerPos = context.PlayerTransform.position;
        }

        float triggerSq = MineTriggerRadius * MineTriggerRadius;

        for (int i = 0; i < _mineStates.Length; i++)
        {
            int state = _mineStates[i];
            if (state == 0)
            {
                continue;
            }

            _mineTimers[i] = _mineTimers[i] + dt;

            if (state == 1)
            {
                StepArmedMine(i, hasPlayer, playerPos, triggerSq, context);
            }
            else if (state == 2)
            {
                StepFusingMine(i, context);
            }
            else if (state == 3)
            {
                StepBlastFlashMine(i);
            }
        }
    }

    public void ClearAll()
    {
        _activeMineCount = 0;
        if (_mineStates == null)
        {
            return;
        }

        for (int i = 0; i < _mineStates.Length; i++)
        {
            _mineStates[i] = 0;
            if (_mineRoots[i] != null)
            {
                _mineRoots[i].gameObject.SetActive(false);
            }
            if (_mineBlastRenderers[i] != null)
            {
                _mineBlastRenderers[i].enabled = false;
            }
        }
    }

    public void Dispose()
    {
        _activeMineCount = 0;
        _mineRoots = null;
        _mineBuds = null;
        _mineBlastSpheres = null;
        _mineBlastRenderers = null;
        _mineStates = null;
    }

    private void StepArmedMine(int index, bool hasPlayer, Vector3 playerPos, float triggerSq, BossContext context)
    {
        float pulse = 0.55f + (0.08f * Mathf.Sin(_mineTimers[index] * 7f));
        if (_mineBuds[index] != null)
        {
            _mineBuds[index].localScale = new Vector3(pulse, pulse, pulse);
        }

        if (_mineTimers[index] >= MineLifetime)
        {
            DeactivateMine(index);
            return;
        }

        if (hasPlayer == true)
        {
            float dx = playerPos.x - _minePositions[index].x;
            float dz = playerPos.z - _minePositions[index].z;
            if (((dx * dx) + (dz * dz)) <= triggerSq)
            {
                _mineStates[index] = 2;
                _mineTimers[index] = 0f;
                context.PlayAudioAt(CombatAudioCueId.BossVolatileArmBeep, _minePositions[index]);
            }
        }
    }

    private void StepFusingMine(int index, BossContext context)
    {
        float fuseU = Mathf.Clamp01(_mineTimers[index] / MineArmingFuseDuration);
        float swell = Mathf.Lerp(0.65f, 1.15f, fuseU);
        if (_mineBuds[index] != null)
        {
            _mineBuds[index].localScale = new Vector3(swell, swell, swell);
        }

        if (_mineTimers[index] >= MineArmingFuseDuration)
        {
            DetonateMine(index, context);
        }
    }

    private void StepBlastFlashMine(int index)
    {
        float flashU = Mathf.Clamp01(_mineTimers[index] / MineBlastFlashDuration);
        float blastScale = Mathf.Lerp(0.8f, MineBlastRadius * 2f, flashU);
        if (_mineBlastSpheres[index] != null)
        {
            _mineBlastSpheres[index].localScale = new Vector3(blastScale, blastScale * 0.55f, blastScale);
        }

        if (_mineTimers[index] >= MineBlastFlashDuration)
        {
            DeactivateMine(index);
        }
    }

    private void DetonateMine(int index, BossContext context)
    {
        Vector3 blastCenter = _minePositions[index] + (Vector3.up * 0.75f);
        context.PlayAudioAt(CombatAudioCueId.BossVolatileExplode, blastCenter);
        BossCombatHitHelper.ClearHitTargets(context);
        BossCombatHitHelper.ApplyOverlapSphereHit(
            context,
            blastCenter,
            MineBlastRadius,
            _minePositions[index],
            _mineDamages[index],
            _minePoises[index],
            _mineKnockbacks[index],
            _mineKnockbackUps[index],
            true
        );

        _mineStates[index] = 3;
        _mineTimers[index] = 0f;

        if (_mineBlastRenderers[index] != null)
        {
            _mineBlastRenderers[index].enabled = true;
        }
    }

    private void DeactivateMine(int index)
    {
        if (_mineStates[index] != 0)
        {
            _mineStates[index] = 0;
            _activeMineCount = _activeMineCount - 1;
            if (_activeMineCount < 0)
            {
                _activeMineCount = 0;
            }
        }

        if (_mineRoots[index] != null)
        {
            _mineRoots[index].gameObject.SetActive(false);
        }
        if (_mineBlastRenderers[index] != null)
        {
            _mineBlastRenderers[index].enabled = false;
        }
    }
}
