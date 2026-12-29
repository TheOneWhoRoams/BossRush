using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ShatterEffect : MonoBehaviour
{
    [Header("Material Source")]
    [SerializeField] private Transform materialSource;

    [Header("Shatter Settings")]
    [SerializeField] private int shatterPieceCount = 28;
    [SerializeField] private float pieceSize = 0.55f;
    [SerializeField] private float minHorizontalSpeed = 3.5f;
    [SerializeField] private float maxHorizontalSpeed = 9f;
    [SerializeField] private float minUpwardSpeed = 4.5f;
    [SerializeField] private float maxUpwardSpeed = 10f;
    [SerializeField] private float shatterGravity = -20f;
    [SerializeField] private float bounceDamping = 0.4f;
    [SerializeField] private float groundFriction = 0.75f;
    [SerializeField] private float maxSpinSpeed = 360f;
    [SerializeField] private float shrinkDuration = 0.5f;

    private const float MinScaleMultiplier = 0.7f;
    private const float MaxScaleMultiplier = 1.3f;
    private const float GroundProbeHeight = 2f;
    private const float GroundProbeDistance = 20f;

    private GameObject _shardPoolRoot;
    private Transform[] _shards;
    private Vector3[] _shardVelocities;
    private Vector3[] _shardAngularVelocities;
    private float[] _shardBaseScales;
    private Coroutine _activeRoutine;

    private void Awake()
    {
        BuildShardPool();
    }

    private void OnDisable()
    {
        StopActiveRoutine();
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

    public void PlayShatter(Bounds volume, float duration)
    {
        if (_shards == null)
        {
            BuildShardPool();
        }

        StopActiveRoutine();
        _activeRoutine = StartCoroutine(ShatterRoutine(volume, duration));
    }

    public void HideAllShards()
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

    private void StopActiveRoutine()
    {
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }
    }

    private IEnumerator ShatterRoutine(Bounds volume, float duration)
    {
        float floorY = FindFloorHeight(volume);
        LaunchShards(volume);

        float elapsed = 0f;
        float totalDuration = duration;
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
        _activeRoutine = null;
    }

    private void BuildShardPool()
    {
        int count = shatterPieceCount;
        if (count < 1)
        {
            count = 1;
        }

        _shardPoolRoot = new GameObject(gameObject.name + "_ShatterShards");
        _shards = new Transform[count];
        _shardVelocities = new Vector3[count];
        _shardAngularVelocities = new Vector3[count];
        _shardBaseScales = new float[count];

        List<Material> materials = CollectSourceMaterials();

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
                if (materials.Count > 0)
                {
                    int materialIndex = i % materials.Count;
                    shardRenderer.sharedMaterial = materials[materialIndex];
                }

                shardRenderer.shadowCastingMode = ShadowCastingMode.Off;
                shardRenderer.receiveShadows = false;
            }

            shard.SetActive(false);
            _shards[i] = shard.transform;
        }
    }

    private List<Material> CollectSourceMaterials()
    {
        List<Material> results = new List<Material>();
        Transform source = materialSource;

        if (source == null)
        {
            source = transform;
        }

        Renderer[] renderers = source.GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer currentRenderer = renderers[i];
            if (currentRenderer == null)
            {
                continue;
            }

            Material mat = currentRenderer.sharedMaterial;
            if (mat == null)
            {
                continue;
            }

            if (results.Contains(mat) == false)
            {
                results.Add(mat);
            }
        }

        return results;
    }

    private void LaunchShards(Bounds volume)
    {
        if (_shards == null)
        {
            return;
        }

        Vector3 min = volume.min;
        Vector3 max = volume.max;
        Vector3 center = volume.center;

        for (int i = 0; i < _shards.Length; i++)
        {
            Transform shard = _shards[i];
            if (shard == null)
            {
                continue;
            }

            float posX = Random.Range(min.x, max.x);
            float posY = Random.Range(min.y, max.y);
            float posZ = Random.Range(min.z, max.z);
            Vector3 spawnPos = new Vector3(posX, posY, posZ);

            shard.position = spawnPos;
            shard.rotation = Random.rotation;

            float scaleMultiplier = Random.Range(MinScaleMultiplier, MaxScaleMultiplier);
            float baseScale = pieceSize * scaleMultiplier;
            _shardBaseScales[i] = baseScale;
            shard.localScale = new Vector3(baseScale, baseScale, baseScale);

            Vector3 radialDir = spawnPos - center;
            radialDir.y = 0f;

            if (radialDir.sqrMagnitude < 0.001f)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                radialDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }
            else
            {
                radialDir.Normalize();
            }

            float horizontalSpeed = Random.Range(minHorizontalSpeed, maxHorizontalSpeed);
            float upwardSpeed = Random.Range(minUpwardSpeed, maxUpwardSpeed);

            Vector3 velocity = new Vector3(
                radialDir.x * horizontalSpeed,
                upwardSpeed,
                radialDir.z * horizontalSpeed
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

    private float FindFloorHeight(Bounds volume)
    {
        Vector3 rayOrigin = new Vector3(volume.center.x, volume.min.y + GroundProbeHeight, volume.center.z);
        RaycastHit hit;
        bool hitGround = Physics.Raycast(rayOrigin, Vector3.down, out hit, GroundProbeDistance, ~0, QueryTriggerInteraction.Ignore);

        if (hitGround == true)
        {
            return hit.point.y;
        }

        return volume.min.y;
    }
}
