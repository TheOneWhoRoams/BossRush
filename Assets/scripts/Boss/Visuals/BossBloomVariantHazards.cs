using UnityEngine;

public class BossBloomVariantHazards
{
    private const float PursuitOrbHoverHeight = 1.35f;
    private const float PursuitOrbSpeed = 6.80f;
    private const float PursuitOrbTurnAccel = 14.0f;
    private const float PursuitOrbLifetime = 7.50f;
    private const float PursuitOrbDissolveDuration = 0.45f;
    private const float PursuitOrbHitRadius = 1.05f;
    private const float PursuitOrbHitCooldown = 0.55f;

    private GameObject _rootObject;
    private readonly BossBloomVariantHazardBuilder _builder = new BossBloomVariantHazardBuilder();
    private readonly BossBloomMinePool _minePool = new BossBloomMinePool();

    private Transform _pursuitRoot;
    private Transform _pursuitRingA;
    private Transform _pursuitRingB;
    private bool _pursuitActive;
    private Vector3 _pursuitPos;
    private Vector3 _pursuitVel;
    private float _pursuitAge;
    private float _pursuitHitTimer;
    private float _pursuitDamage;
    private float _pursuitPoise;
    private float _pursuitKnockback;
    private float _pursuitKnockbackUp;

    public bool HasActivePursuitOrb
    {
        get { return _pursuitActive; }
    }

    public int ActiveMineCount
    {
        get { return _minePool.ActiveMineCount; }
    }

    public int RemainingMineCapacity
    {
        get { return _minePool.RemainingMineCapacity; }
    }

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _rootObject = new GameObject(ownerName + "_BloomVariantHazards");
        if (parentTransform != null)
        {
            _rootObject.transform.SetParent(parentTransform, true);
        }

        _builder.CreateMaterials();
        _builder.BuildPursuitOrb(_rootObject.transform, out _pursuitRoot, out _pursuitRingA, out _pursuitRingB);
        _minePool.Initialize(_rootObject.transform, _builder);

        ClearAll();
    }

    public bool TrySpawnPursuitOrb(
        Vector3 spawnPos,
        Vector3 launchVelocity,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (_pursuitRoot == null || _pursuitActive == true)
        {
            return false;
        }

        _pursuitActive = true;
        _pursuitPos = spawnPos;
        _pursuitVel = launchVelocity;
        _pursuitAge = 0f;
        _pursuitHitTimer = 0.25f;
        _pursuitDamage = damage;
        _pursuitPoise = poiseDamage;
        _pursuitKnockback = knockbackForce;
        _pursuitKnockbackUp = knockbackUpwardForce;

        _pursuitRoot.position = _pursuitPos;
        _pursuitRoot.localScale = Vector3.one;
        _pursuitRoot.gameObject.SetActive(true);
        return true;
    }

    public bool TrySpawnMine(
        Vector3 groundPos,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        return _minePool.TrySpawnMine(groundPos, damage, poiseDamage, knockbackForce, knockbackUpwardForce);
    }

    public void Tick(float dt, BossContext context)
    {
        if (context == null)
        {
            return;
        }

        if (_pursuitActive == true)
        {
            TickPursuitOrb(dt, context);
        }

        if (_minePool.ActiveMineCount > 0)
        {
            _minePool.Tick(dt, context);
        }
    }

    public void ClearAll()
    {
        _pursuitActive = false;
        if (_pursuitRoot != null)
        {
            _pursuitRoot.gameObject.SetActive(false);
        }

        _minePool.ClearAll();
    }

    public void Dispose()
    {
        if (_rootObject != null)
        {
            Object.Destroy(_rootObject);
            _rootObject = null;
        }

        _builder.DisposeMaterials();
        _minePool.Dispose();

        _pursuitActive = false;
        _pursuitRoot = null;
        _pursuitRingA = null;
        _pursuitRingB = null;
    }

    private void TickPursuitOrb(float dt, BossContext context)
    {
        if (_pursuitRoot == null)
        {
            _pursuitActive = false;
            return;
        }

        _pursuitAge = _pursuitAge + dt;
        if (_pursuitHitTimer > 0f)
        {
            _pursuitHitTimer = _pursuitHitTimer - dt;
        }

        if (_pursuitAge >= PursuitOrbLifetime)
        {
            _pursuitActive = false;
            _pursuitRoot.gameObject.SetActive(false);
            return;
        }

        float hoverY = context.ArenaFloorY + PursuitOrbHoverHeight;
        if (context.PlayerTransform != null)
        {
            Vector3 target = new Vector3(context.PlayerTransform.position.x, hoverY, context.PlayerTransform.position.z);
            Vector3 toTarget = target - _pursuitPos;
            Vector3 desiredVel = Vector3.zero;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                desiredVel = toTarget.normalized * PursuitOrbSpeed;
            }
            _pursuitVel = Vector3.MoveTowards(_pursuitVel, desiredVel, PursuitOrbTurnAccel * dt);
        }

        _pursuitPos = _pursuitPos + (_pursuitVel * dt);
        _pursuitPos.y = Mathf.Lerp(_pursuitPos.y, hoverY, Mathf.Clamp01(dt * 5f));

        float timeLeft = PursuitOrbLifetime - _pursuitAge;
        float scale = 1.0f + (0.09f * Mathf.Sin(_pursuitAge * 10f));
        if (timeLeft < PursuitOrbDissolveDuration)
        {
            scale = scale * Mathf.Clamp01(timeLeft / PursuitOrbDissolveDuration);
        }

        _pursuitRoot.position = _pursuitPos;
        _pursuitRoot.localScale = new Vector3(scale, scale, scale);

        if (_pursuitRingA != null)
        {
            _pursuitRingA.Rotate(new Vector3(115f, 180f, 55f) * dt, Space.Self);
        }
        if (_pursuitRingB != null)
        {
            _pursuitRingB.Rotate(new Vector3(-90f, -145f, 130f) * dt, Space.Self);
        }

        if (_pursuitHitTimer <= 0f && timeLeft > PursuitOrbDissolveDuration)
        {
            BossCombatHitHelper.ClearHitTargets(context);
            bool hit = BossCombatHitHelper.ApplyOverlapSphereHit(
                context,
                _pursuitPos,
                PursuitOrbHitRadius,
                _pursuitPos,
                _pursuitDamage,
                _pursuitPoise,
                _pursuitKnockback,
                _pursuitKnockbackUp,
                true
            );
            if (hit == true)
            {
                _pursuitHitTimer = PursuitOrbHitCooldown;
            }
        }
    }
}
