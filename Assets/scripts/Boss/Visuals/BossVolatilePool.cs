using UnityEngine;

public class BossVolatilePool
{
    private enum VolatileState
    {
        Inactive = 0,
        Launching = 1,
        Pursuing = 2,
        Arming = 3,
        BlastFlash = 4
    }

    private const int PoolCapacity = 12;
    private const int MaxActiveCap = 8;
    private const float LaunchDuration = 0.34f;
    private const float ClosePursuitSpeed = 6.8f;
    private const float FarPursuitSpeed = 19.5f;
    private const float SlowdownStartDistance = 6.0f;
    private const float MaxSpeedDistance = 20.0f;
    private const float ClosePursuitAccel = 5.5f;
    private const float FarPursuitAccel = 8.5f;
    private const float HoverTargetHeight = 1.15f;
    private const float ProximityArmRadius = 1.65f;
    private const float ArmingFuseDuration = 0.26f;
    private const float DetonationBlastRadius = 2.55f;
    private const float BlastFlashDuration = 0.20f;
    private const float BaseOrbScale = 0.56f;
    private const float MildSiblingSpacing = 0.72f;

    private readonly BossVolatilePoolVisuals _visuals = new BossVolatilePoolVisuals();

    private readonly VolatileState[] _states = new VolatileState[PoolCapacity];
    private readonly Vector3[] _positions = new Vector3[PoolCapacity];
    private readonly Vector3[] _velocities = new Vector3[PoolCapacity];
    private readonly float[] _timers = new float[PoolCapacity];
    private readonly float[] _damages = new float[PoolCapacity];
    private readonly float[] _poiseDamages = new float[PoolCapacity];
    private readonly float[] _knockbackForces = new float[PoolCapacity];
    private readonly float[] _knockbackUpForces = new float[PoolCapacity];
    private readonly float[] _spinAngles = new float[PoolCapacity];

    private int _nonInactiveCount;

    public int ActiveCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < PoolCapacity; i++)
            {
                if (_states[i] == VolatileState.Launching
                    || _states[i] == VolatileState.Pursuing
                    || _states[i] == VolatileState.Arming)
                {
                    count = count + 1;
                }
            }

            return count;
        }
    }

    public int RemainingCapacity
    {
        get
        {
            int remaining = MaxActiveCap - ActiveCount;
            if (remaining < 0)
            {
                return 0;
            }

            return remaining;
        }
    }

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _visuals.Build(parentTransform, ownerName, PoolCapacity);
        for (int i = 0; i < PoolCapacity; i++)
        {
            _states[i] = VolatileState.Inactive;
        }

        ClearAll();
    }

    public bool TrySpawnVolatile(
        Vector3 spawnPosition,
        Vector3 launchVelocity,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (ActiveCount >= MaxActiveCap)
        {
            return false;
        }

        int slot = FindInactiveSlot();
        if (slot < 0)
        {
            return false;
        }

        _states[slot] = VolatileState.Launching;
        _nonInactiveCount = _nonInactiveCount + 1;
        _positions[slot] = spawnPosition;
        _velocities[slot] = launchVelocity;
        _timers[slot] = 0f;
        _damages[slot] = damage;
        _poiseDamages[slot] = poiseDamage;
        _knockbackForces[slot] = knockbackForce;
        _knockbackUpForces[slot] = knockbackUpwardForce;
        _spinAngles[slot] = slot * 45f;

        _visuals.ShowOrbForSpawn(slot, spawnPosition, BaseOrbScale);
        return true;
    }

    public void Tick(float dt, BossContext context)
    {
        if (context == null || dt <= 0f || _nonInactiveCount <= 0)
        {
            return;
        }

        Transform player = context.PlayerTransform;
        float floorY = context.ArenaFloorY;

        for (int i = 0; i < PoolCapacity; i++)
        {
            VolatileState state = _states[i];
            if (state == VolatileState.Inactive)
            {
                continue;
            }

            if (state == VolatileState.Launching)
            {
                StepLaunching(i, dt, floorY);
            }
            else if (state == VolatileState.Pursuing)
            {
                StepPursuing(i, dt, player, floorY, context);
            }
            else if (state == VolatileState.Arming)
            {
                StepArming(i, dt, context);
            }
            else if (state == VolatileState.BlastFlash)
            {
                StepBlastFlash(i, dt);
            }
        }
    }

    public void ClearAll()
    {
        for (int i = 0; i < PoolCapacity; i++)
        {
            _states[i] = VolatileState.Inactive;
            _timers[i] = 0f;
        }

        _nonInactiveCount = 0;
        _visuals.HideAll();
    }

    public void Dispose()
    {
        _nonInactiveCount = 0;
        _visuals.Dispose();
    }

    private void StepLaunching(int i, float dt, float floorY)
    {
        _timers[i] = _timers[i] + dt;
        _positions[i] = _positions[i] + (_velocities[i] * dt);
        _velocities[i] = Vector3.Lerp(_velocities[i], Vector3.zero, Mathf.Clamp01(dt * 3.5f));

        if (_positions[i].y < floorY + 0.65f)
        {
            _positions[i].y = floorY + 0.65f;
        }

        AdvanceOrbTransform(i, dt, 140f, BaseOrbScale);

        if (_timers[i] >= LaunchDuration)
        {
            _timers[i] = 0f;
            _states[i] = VolatileState.Pursuing;
        }
    }

    private void StepPursuing(int i, float dt, Transform player, float floorY, BossContext context)
    {
        if (player == null)
        {
            AdvanceOrbTransform(i, dt, 160f, BaseOrbScale);
            return;
        }

        Vector3 targetPos = new Vector3(player.position.x, floorY + HoverTargetHeight, player.position.z);
        Vector3 toPlayer = targetPos - _positions[i];
        float dist = toPlayer.magnitude;

        if (dist <= ProximityArmRadius)
        {
            _states[i] = VolatileState.Arming;
            _timers[i] = 0f;
            if (context != null)
            {
                context.PlayAudioAt(CombatAudioCueId.BossVolatileArmBeep, _positions[i]);
            }
            return;
        }

        float speedBandT = 0f;
        if (MaxSpeedDistance > SlowdownStartDistance)
        {
            speedBandT = Mathf.Clamp01((dist - SlowdownStartDistance) / (MaxSpeedDistance - SlowdownStartDistance));
        }

        float currentSpeed = Mathf.Lerp(ClosePursuitSpeed, FarPursuitSpeed, speedBandT);
        float currentAccel = Mathf.Lerp(ClosePursuitAccel, FarPursuitAccel, speedBandT);

        Vector3 desiredVel = Vector3.zero;
        if (dist > 0.01f)
        {
            desiredVel = (toPlayer / dist) * currentSpeed;
        }

        desiredVel = desiredVel + ComputeMildSeparation(i);

        _velocities[i] = Vector3.Lerp(_velocities[i], desiredVel, Mathf.Clamp01(dt * currentAccel));
        _positions[i] = _positions[i] + (_velocities[i] * dt);
        _positions[i].y = Mathf.Lerp(_positions[i].y, floorY + HoverTargetHeight, Mathf.Clamp01(dt * 4f));

        float pulse = 1f + (Mathf.Sin((Time.time * 8f) + i) * 0.06f);
        float spinSpeed = Mathf.Lerp(190f, 380f, speedBandT);
        AdvanceOrbTransform(i, dt, spinSpeed, BaseOrbScale * pulse);
        _visuals.ApplyOrbColor(i, new Color(0.88f, 0.04f, 0.06f, 1f), Mathf.Lerp(1.85f, 2.45f, speedBandT));
    }

    private void StepArming(int i, float dt, BossContext context)
    {
        _timers[i] = _timers[i] + dt;
        float progress = Mathf.Clamp01(_timers[i] / ArmingFuseDuration);

        _velocities[i] = Vector3.Lerp(_velocities[i], Vector3.zero, Mathf.Clamp01(dt * 12f));
        _positions[i] = _positions[i] + (_velocities[i] * dt);

        float swellScale = BaseOrbScale * Mathf.Lerp(1.05f, 1.62f, progress);
        AdvanceOrbTransform(i, dt, 780f, swellScale);

        float flash = 0.5f + (0.5f * Mathf.Sin(_timers[i] * 70f));
        Color armColor = Color.Lerp(new Color(1.0f, 0.22f, 0.06f, 1f), Color.white, flash * progress);
        _visuals.ApplyOrbColor(i, armColor, Mathf.Lerp(2.2f, 4.2f, progress));

        if (_timers[i] >= ArmingFuseDuration)
        {
            DetonateVolatile(i, context);
        }
    }

    private void DetonateVolatile(int i, BossContext context)
    {
        Vector3 blastCenter = _positions[i];

        if (context != null)
        {
            context.PlayAudioAt(CombatAudioCueId.BossVolatileExplode, blastCenter);
        }

        _visuals.ShowDetonationFlash(i, blastCenter);
        _visuals.ApplyBlastSphereDamage(
            context,
            blastCenter,
            DetonationBlastRadius,
            _damages[i],
            _poiseDamages[i],
            _knockbackForces[i],
            _knockbackUpForces[i]
        );

        _states[i] = VolatileState.BlastFlash;
        _timers[i] = 0f;
    }

    private void StepBlastFlash(int i, float dt)
    {
        _timers[i] = _timers[i] + dt;
        float progress = Mathf.Clamp01(_timers[i] / BlastFlashDuration);

        float diameter = DetonationBlastRadius * 2f;
        float scale = Mathf.Lerp(0.9f, diameter * 0.85f, progress);
        if (progress > 0.65f)
        {
            float shrinkU = Mathf.Clamp01((progress - 0.65f) / 0.35f);
            scale = Mathf.Lerp(diameter * 0.85f, 0.1f, shrinkU);
        }
        _visuals.UpdateBlastFlashScale(i, scale);

        if (_timers[i] >= BlastFlashDuration)
        {
            _states[i] = VolatileState.Inactive;
            _nonInactiveCount = _nonInactiveCount - 1;
            if (_nonInactiveCount < 0)
            {
                _nonInactiveCount = 0;
            }
            _visuals.HideBlastFlash(i);
        }
    }

    private Vector3 ComputeMildSeparation(int index)
    {
        Vector3 push = Vector3.zero;
        Vector3 myPos = _positions[index];
        float spacingSq = MildSiblingSpacing * MildSiblingSpacing;

        for (int j = 0; j < PoolCapacity; j++)
        {
            if (j == index || _states[j] != VolatileState.Pursuing)
            {
                continue;
            }

            Vector3 diff = myPos - _positions[j];
            diff.y = 0f;
            float distSq = diff.sqrMagnitude;
            if (distSq > 0.0001f && distSq < spacingSq)
            {
                float dist = Mathf.Sqrt(distSq);
                push = push + ((diff / dist) * ((MildSiblingSpacing - dist) * 2.2f));
            }
        }

        return push;
    }

    private void AdvanceOrbTransform(int i, float dt, float spinSpeed, float scale)
    {
        _spinAngles[i] = _spinAngles[i] + (spinSpeed * dt);
        if (_spinAngles[i] > 360f)
        {
            _spinAngles[i] = _spinAngles[i] - 360f;
        }

        _visuals.UpdateOrbTransform(i, _positions[i], scale, _spinAngles[i]);
    }

    private int FindInactiveSlot()
    {
        for (int i = 0; i < PoolCapacity; i++)
        {
            if (_states[i] == VolatileState.Inactive)
            {
                return i;
            }
        }

        return -1;
    }
}
