using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStateMachine))]
[RequireComponent(typeof(Resources))]
public class PlayerDeath : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visualModel;
    [SerializeField] private Transform respawnPoint;

    [Header("Respawn Timing")]
    [SerializeField] private float respawnDelay = 2f;
    [SerializeField] private bool respawnSelf = false;

    [Header("Shatter Animation")]
    [SerializeField] private int shatterPieceCount = 16;
    [SerializeField] private float pieceSize = 0.28f;
    [SerializeField] private float minHorizontalSpeed = 2.5f;
    [SerializeField] private float maxHorizontalSpeed = 6.5f;
    [SerializeField] private float minUpwardSpeed = 3.5f;
    [SerializeField] private float maxUpwardSpeed = 7.5f;
    [SerializeField] private float shatterGravity = -20f;
    [SerializeField] private float bounceDamping = 0.4f;
    [SerializeField] private float groundFriction = 0.75f;
    [SerializeField] private float maxSpinSpeed = 360f;
    [SerializeField] private float shrinkDuration = 0.4f;

    private const float SpawnHorizontalSpread = 0.35f;
    private const float SpawnVerticalSpread = 0.75f;
    private const float MinScaleMultiplier = 0.75f;
    private const float MaxScaleMultiplier = 1.25f;
    private const float GroundProbeHeight = 0.5f;
    private const float GroundProbeDistance = 10f;

    private CharacterController _controller;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;
    private PlayerHealing _healing;

    private Vector3 _initialSpawnPosition;
    private Quaternion _initialSpawnRotation;
    private bool _isHandlingDeath;

    private GameObject _shardPoolRoot;
    private Transform[] _shards;
    private Vector3[] _shardVelocities;
    private Vector3[] _shardAngularVelocities;
    private float[] _shardBaseScales;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _resources = GetComponent<Resources>();
        _healing = GetComponent<PlayerHealing>();

        _initialSpawnPosition = transform.position;
        _initialSpawnRotation = transform.rotation;

        BuildShardPool();
    }

    private void OnEnable()
    {
        _resources.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        _resources.OnDied -= HandleDied;
        _isHandlingDeath = false;
        HideAllShards();
    }

    private void OnDestroy()
    {
        if (_shardPoolRoot != null)
        {
            Destroy(_shardPoolRoot);
            _shardPoolRoot = null;
        }
    }

    private void HandleDied()
    {
        if (_isHandlingDeath == true)
        {
            return;
        }

        _isHandlingDeath = true;
        StartCoroutine(DeathAndRespawnRoutine());
    }

    private IEnumerator DeathAndRespawnRoutine()
    {
        _stateMachine.SetState(PlayerState.Dead);
        _controller.enabled = false;

        if (visualModel != null)
        {
            visualModel.gameObject.SetActive(false);
        }

        float floorY = FindFloorHeight();
        LaunchShards();

        float elapsed = 0f;
        float totalDuration = respawnDelay;
        if (totalDuration < 0.1f)
        {
            totalDuration = 0.1f;
        }

        float effectiveShrinkDuration = Mathf.Min(shrinkDuration, totalDuration);
        float shrinkStartTime = totalDuration - effectiveShrinkDuration;

        while (elapsed < totalDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;

            float scaleFactor = CalculateShrinkFactor(elapsed, shrinkStartTime, effectiveShrinkDuration);
            StepShards(dt, floorY, scaleFactor);

            yield return null;
        }

        HideAllShards();

        if (respawnSelf == true)
        {
            RespawnPlayer();
            _isHandlingDeath = false;
        }
    }

    private void RespawnPlayer()
    {
        Vector3 targetPosition = _initialSpawnPosition;
        Quaternion targetRotation = _initialSpawnRotation;

        if (respawnPoint != null)
        {
            targetPosition = respawnPoint.position;
            targetRotation = respawnPoint.rotation;
        }

        transform.position = targetPosition;
        transform.rotation = targetRotation;

        if (visualModel != null)
        {
            visualModel.localRotation = Quaternion.identity;
            visualModel.gameObject.SetActive(true);
        }

        _controller.enabled = true;
        _resources.ResetResources();

        if (_healing != null)
        {
            _healing.ResetFlasks();
        }

        _stateMachine.Revive();
    }

    private void BuildShardPool()
    {
        int count = shatterPieceCount;
        if (count < 1)
        {
            count = 1;
        }

        _shardPoolRoot = new GameObject(gameObject.name + "_DeathShards");
        _shards = new Transform[count];
        _shardVelocities = new Vector3[count];
        _shardAngularVelocities = new Vector3[count];
        _shardBaseScales = new float[count];

        Material shardMaterial = GetVisualMaterial();

        for (int i = 0; i < count; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Shard_" + i.ToString();
            shard.transform.SetParent(_shardPoolRoot.transform, false);

            Collider shardCollider = shard.GetComponent<Collider>();
            if (shardCollider != null)
            {
                Destroy(shardCollider);
            }

            Renderer shardRenderer = shard.GetComponent<Renderer>();
            if (shardRenderer != null)
            {
                if (shardMaterial != null)
                {
                    shardRenderer.sharedMaterial = shardMaterial;
                }

                shardRenderer.shadowCastingMode = ShadowCastingMode.Off;
                shardRenderer.receiveShadows = false;
            }

            shard.SetActive(false);
            _shards[i] = shard.transform;
        }
    }

    private Material GetVisualMaterial()
    {
        if (visualModel == null)
        {
            return null;
        }

        Renderer visualRenderer = visualModel.GetComponentInChildren<Renderer>();
        if (visualRenderer == null)
        {
            return null;
        }

        return visualRenderer.sharedMaterial;
    }

    private void LaunchShards()
    {
        if (_shards == null)
        {
            return;
        }

        Vector3 origin = transform.position;

        for (int i = 0; i < _shards.Length; i++)
        {
            Transform shard = _shards[i];
            if (shard == null)
            {
                continue;
            }

            float offsetX = Random.Range(-SpawnHorizontalSpread, SpawnHorizontalSpread);
            float offsetY = Random.Range(-SpawnVerticalSpread, SpawnVerticalSpread);
            float offsetZ = Random.Range(-SpawnHorizontalSpread, SpawnHorizontalSpread);
            shard.position = origin + new Vector3(offsetX, offsetY, offsetZ);
            shard.rotation = Random.rotation;

            float scaleMultiplier = Random.Range(MinScaleMultiplier, MaxScaleMultiplier);
            float baseScale = pieceSize * scaleMultiplier;
            _shardBaseScales[i] = baseScale;
            shard.localScale = new Vector3(baseScale, baseScale, baseScale);

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float horizontalSpeed = Random.Range(minHorizontalSpeed, maxHorizontalSpeed);
            float upwardSpeed = Random.Range(minUpwardSpeed, maxUpwardSpeed);

            Vector3 velocity = new Vector3(
                Mathf.Cos(angle) * horizontalSpeed,
                upwardSpeed,
                Mathf.Sin(angle) * horizontalSpeed
            );
            _shardVelocities[i] = velocity;

            Vector3 angularVelocity = new Vector3(
                Random.Range(-maxSpinSpeed, maxSpinSpeed),
                Random.Range(-maxSpinSpeed, maxSpinSpeed),
                Random.Range(-maxSpinSpeed, maxSpinSpeed)
            );
            _shardAngularVelocities[i] = angularVelocity;

            shard.gameObject.SetActive(true);
        }
    }

    private void StepShards(float dt, float floorY, float scaleFactor)
    {
        if (_shards == null)
        {
            return;
        }

        for (int i = 0; i < _shards.Length; i++)
        {
            Transform shard = _shards[i];
            if (shard == null)
            {
                continue;
            }

            Vector3 velocity = _shardVelocities[i];
            velocity.y = velocity.y + (shatterGravity * dt);

            Vector3 position = shard.position + (velocity * dt);
            float currentScale = _shardBaseScales[i] * scaleFactor;
            float halfScale = currentScale * 0.5f;
            float minY = floorY + halfScale;

            if (position.y < minY)
            {
                position.y = minY;

                if (velocity.y < 0f)
                {
                    velocity.y = -velocity.y * bounceDamping;
                }

                velocity.x = velocity.x * groundFriction;
                velocity.z = velocity.z * groundFriction;
                _shardAngularVelocities[i] = _shardAngularVelocities[i] * groundFriction;
            }

            _shardVelocities[i] = velocity;
            shard.position = position;
            shard.Rotate(_shardAngularVelocities[i] * dt, Space.Self);
            shard.localScale = new Vector3(currentScale, currentScale, currentScale);
        }
    }

    private float CalculateShrinkFactor(float elapsed, float shrinkStartTime, float effectiveShrinkDuration)
    {
        if (effectiveShrinkDuration <= 0f)
        {
            return 1f;
        }

        if (elapsed <= shrinkStartTime)
        {
            return 1f;
        }

        float shrinkElapsed = elapsed - shrinkStartTime;
        float progress = Mathf.Clamp01(shrinkElapsed / effectiveShrinkDuration);
        return 1f - progress;
    }

    private float FindFloorHeight()
    {
        Vector3 rayOrigin = transform.position + (Vector3.up * GroundProbeHeight);
        RaycastHit hit;
        bool hitGround = Physics.Raycast(rayOrigin, Vector3.down, out hit, GroundProbeDistance, ~0, QueryTriggerInteraction.Ignore);

        if (hitGround == true)
        {
            return hit.point.y;
        }

        return transform.position.y - (_controller.height * 0.5f);
    }

    private void HideAllShards()
    {
        if (_shards == null)
        {
            return;
        }

        for (int i = 0; i < _shards.Length; i++)
        {
            if (_shards[i] != null)
            {
                _shards[i].gameObject.SetActive(false);
            }
        }
    }
}
