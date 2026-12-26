using UnityEngine;

public class PlayerDistanceGreaterThanCondition : ICondition
{
    private readonly float _minDistance;
    private readonly float _minDistanceSquared;

    public float MinDistance
    {
        get { return _minDistance; }
    }

    public PlayerDistanceGreaterThanCondition(float minDistance)
    {
        if (minDistance < 0f)
        {
            _minDistance = 0f;
        }
        else
        {
            _minDistance = minDistance;
        }

        _minDistanceSquared = _minDistance * _minDistance;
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

        if (horizontalDistanceSquared >= _minDistanceSquared)
        {
            return true;
        }

        return false;
    }
}
