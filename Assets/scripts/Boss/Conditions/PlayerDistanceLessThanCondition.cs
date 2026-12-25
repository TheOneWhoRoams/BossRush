using UnityEngine;

public class PlayerDistanceLessThanCondition : ICondition
{
    private readonly float _maxDistance;
    private readonly float _maxDistanceSquared;

    public float MaxDistance
    {
        get { return _maxDistance; }
    }

    public PlayerDistanceLessThanCondition(float maxDistance)
    {
        if (maxDistance < 0f)
        {
            _maxDistance = 0f;
        }
        else
        {
            _maxDistance = maxDistance;
        }

        _maxDistanceSquared = _maxDistance * _maxDistance;
    }

    public bool Evaluate(BossContext context)
    {
        if (context == null)
        {
            return false;
        }

        if (context.BossTransform == null)
        {
            return false;
        }

        if (context.PlayerTransform == null)
        {
            return false;
        }

        Vector3 bossPosition = context.BossTransform.position;
        Vector3 playerPosition = context.PlayerTransform.position;

        float deltaX = playerPosition.x - bossPosition.x;
        float deltaZ = playerPosition.z - bossPosition.z;
        float horizontalDistanceSquared = (deltaX * deltaX) + (deltaZ * deltaZ);

        if (horizontalDistanceSquared < _maxDistanceSquared)
        {
            return true;
        }

        return false;
    }
}
