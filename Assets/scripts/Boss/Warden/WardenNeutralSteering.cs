using UnityEngine;

public class WardenNeutralSteering
{
    private const float FarPursuitDistance = 9.5f;
    private const float PreferredCombatDistance = 6.2f;
    private const float CloseRetreatDistance = 3.6f;

    private const float PursuitSpeedMultiplier = 1.32f;
    private const float OrbitSpeedMultiplier = 0.78f;
    private const float RetreatSpeedMultiplier = 0.62f;
    private const float Phase2SpeedMultiplier = 1.24f;

    private const float AccelerationRate = 12.0f;
    private const float DecelerationRate = 14.0f;
    private const float FaceTurnSpeedP1 = 220.0f;
    private const float FaceTurnSpeedP2 = 290.0f;

    private const float MirrorClearanceRadius = 2.95f;
    private const float MirrorRepulsionWeight = 1.65f;
    private const float RimSoftMargin = 2.40f;
    private const float RimRepulsionWeight = 1.85f;
    private const float PlazaClampMargin = 1.25f;

    private const float MinOrbitFlipInterval = 2.8f;
    private const float MaxOrbitFlipInterval = 4.6f;

    private Vector3 _currentVelocity;
    private float _orbitSign = 1.0f;
    private float _orbitFlipTimer = 3.4f;
    private int _flipCounter;

    public Vector3 CurrentVelocity { get { return _currentVelocity; } }

    public void Reset()
    {
        _currentVelocity = Vector3.zero;
    }

    public void Tick(
        Transform bossTransform,
        Transform playerTransform,
        WardenCombatController combat,
        WardenMirrorManager mirrors,
        bool isPhase2,
        float deltaTime)
    {
        if (bossTransform == null || playerTransform == null || combat == null)
        {
            return;
        }

        float safeDt = Mathf.Min(deltaTime, 0.05f);
        if (safeDt <= 0.0001f)
        {
            return;
        }

        float turnSpeed = FaceTurnSpeedP1;
        if (isPhase2 == true)
        {
            turnSpeed = FaceTurnSpeedP2;
        }

        combat.FaceTargetOnPlaza(playerTransform.position, turnSpeed, safeDt);

        float floorY = combat.ArenaFloorY;
        Vector3 bossPos = new Vector3(bossTransform.position.x, floorY, bossTransform.position.z);
        Vector3 playerPos = new Vector3(playerTransform.position.x, floorY, playerTransform.position.z);

        Vector3 toPlayer = playerPos - bossPos;
        toPlayer.y = 0f;
        float distToPlayer = toPlayer.magnitude;

        Vector3 forwardToPlayer = bossTransform.forward;
        forwardToPlayer.y = 0f;
        if (distToPlayer > 0.01f)
        {
            forwardToPlayer = toPlayer / distToPlayer;
        }
        else if (forwardToPlayer.sqrMagnitude > 0.001f)
        {
            forwardToPlayer = forwardToPlayer.normalized;
        }
        else
        {
            forwardToPlayer = Vector3.forward;
        }

        TickOrbitDirection(bossPos, combat, safeDt);

        Vector3 orbitTangent = new Vector3(-forwardToPlayer.z * _orbitSign, 0f, forwardToPlayer.x * _orbitSign);
        float baseSpeed = Mathf.Max(2.4f, combat.WalkMoveSpeed);
        if (isPhase2 == true)
        {
            baseSpeed = baseSpeed * Phase2SpeedMultiplier;
        }

        Vector3 desiredVelocity = ComputeDesiredBandVelocity(
            forwardToPlayer,
            orbitTangent,
            distToPlayer,
            baseSpeed
        );

        Vector3 avoidance = ComputeAvoidanceVector(bossPos, combat, mirrors, baseSpeed);
        desiredVelocity = desiredVelocity + avoidance;

        float maxAllowedSpeed = baseSpeed * PursuitSpeedMultiplier;
        float desiredMag = desiredVelocity.magnitude;
        if (desiredMag > maxAllowedSpeed && desiredMag > 0.001f)
        {
            desiredVelocity = (desiredVelocity / desiredMag) * maxAllowedSpeed;
        }

        float accel = AccelerationRate;
        if (desiredVelocity.sqrMagnitude < _currentVelocity.sqrMagnitude)
        {
            accel = DecelerationRate;
        }

        _currentVelocity = Vector3.MoveTowards(_currentVelocity, desiredVelocity, accel * safeDt);
        _currentVelocity.y = 0f;

        Vector3 nextPos = bossPos + (_currentVelocity * safeDt);
        bossTransform.position = combat.ClampToPlaza(nextPos, PlazaClampMargin);
    }

    private void TickOrbitDirection(Vector3 bossPos, WardenCombatController combat, float deltaTime)
    {
        _orbitFlipTimer = _orbitFlipTimer - deltaTime;

        Vector3 center = combat.ArenaCenterWorld;
        Vector3 fromCenter = bossPos - center;
        fromCenter.y = 0f;
        float rimThreshold = Mathf.Max(3.0f, combat.PlazaSafeRadius - RimSoftMargin);

        if (_orbitFlipTimer <= 0f)
        {
            _orbitSign = -_orbitSign;
            _flipCounter = _flipCounter + 1;
            float t = (_flipCounter % 3) * 0.5f;
            _orbitFlipTimer = Mathf.Lerp(MinOrbitFlipInterval, MaxOrbitFlipInterval, t);
            return;
        }

        // Gently flip orbit direction if hugging the rim while moving outward
        if (fromCenter.magnitude > rimThreshold && _orbitFlipTimer < 1.8f)
        {
            _orbitSign = -_orbitSign;
            _orbitFlipTimer = MinOrbitFlipInterval;
        }
    }

    private Vector3 ComputeDesiredBandVelocity(
        Vector3 toPlayerDir,
        Vector3 orbitTangent,
        float distToPlayer,
        float baseSpeed)
    {
        // Far: curved predatory pursuit glide
        if (distToPlayer > FarPursuitDistance)
        {
            Vector3 curvedDir = (toPlayerDir + (orbitTangent * 0.28f)).normalized;
            return curvedDir * (baseSpeed * PursuitSpeedMultiplier);
        }

        // Too close: subtle float-back + sidestep so swords do not clip into player camera
        if (distToPlayer < CloseRetreatDistance)
        {
            Vector3 retreatDir = ((-toPlayerDir * 0.72f) + (orbitTangent * 0.69f)).normalized;
            return retreatDir * (baseSpeed * RetreatSpeedMultiplier);
        }

        // Mid combat band: predatory strafe/orbit while easing toward preferred range
        float radialError = distToPlayer - PreferredCombatDistance;
        float radialWeight = Mathf.Clamp(radialError / 3.5f, -0.45f, 0.65f);
        Vector3 blended = (orbitTangent * 0.92f) + (toPlayerDir * radialWeight);
        if (blended.sqrMagnitude < 0.001f)
        {
            return Vector3.zero;
        }

        return blended.normalized * (baseSpeed * OrbitSpeedMultiplier);
    }

    private Vector3 ComputeAvoidanceVector(
        Vector3 bossPos,
        WardenCombatController combat,
        WardenMirrorManager mirrors,
        float baseSpeed)
    {
        Vector3 totalAvoid = Vector3.zero;

        if (mirrors != null)
        {
            Vector3 mirrorPush = mirrors.ComputeMirrorRepulsionXZ(bossPos, MirrorClearanceRadius);
            totalAvoid = totalAvoid + (mirrorPush * (baseSpeed * MirrorRepulsionWeight));
        }

        Vector3 center = combat.ArenaCenterWorld;
        Vector3 fromCenter = bossPos - center;
        fromCenter.y = 0f;
        float distFromCenter = fromCenter.magnitude;
        float softLimit = Mathf.Max(3.0f, combat.PlazaSafeRadius - RimSoftMargin);

        if (distFromCenter > softLimit && distFromCenter > 0.001f)
        {
            float rimPenetration = Mathf.Clamp01((distFromCenter - softLimit) / RimSoftMargin);
            Vector3 inwardDir = -(fromCenter / distFromCenter);
            totalAvoid = totalAvoid + (inwardDir * (baseSpeed * RimRepulsionWeight * rimPenetration));
        }

        totalAvoid.y = 0f;
        return totalAvoid;
    }
}
