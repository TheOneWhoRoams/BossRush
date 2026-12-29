using UnityEngine;

public struct PlayerMeleeVfxSlot
{
    public Transform Transform;
    public Renderer Renderer;
}

public class PlayerMeleeGroundImpactVfx
{
    private const int ImpactRingCount = 12;
    private const int ImpactShardCount = 8;
    private const float ImpactDuration = 0.36f;

    private GameObject _impactRoot;
    private readonly PlayerMeleeVfxSlot[] _ring = new PlayerMeleeVfxSlot[ImpactRingCount];
    private readonly PlayerMeleeVfxSlot[] _shards = new PlayerMeleeVfxSlot[ImpactShardCount];
    private readonly Vector3[] _shardVel = new Vector3[ImpactShardCount];

    private bool _impactActive;
    private float _impactTimer;
    private float _impactScale;
    private float _impactCharge;

    public void Initialize(PlayerMeleeVfxPool pool, Material unlitMat, Material stoneMat)
    {
        _impactRoot = pool.CreatePool(null, "GroundImpactPool", "ShockRing_", _ring, unlitMat, null);
        pool.CreatePool(_impactRoot.transform, null, "ImpactShard_", _shards, stoneMat, unlitMat);
        Hide();
    }

    public void Hide()
    {
        _impactActive = false;
        _impactTimer = 0f;
        if (_impactRoot != null)
        {
            _impactRoot.SetActive(false);
        }
    }

    public void ClearReferences()
    {
        _impactRoot = null;
        _impactActive = false;
        _impactTimer = 0f;
    }

    public void SpawnGroundImpact(PlayerMeleeVfxPool pool, Vector3 worldImpactPos, float chargeRatio)
    {
        if (_impactRoot == null)
        {
            return;
        }

        _impactCharge = Mathf.Clamp01(chargeRatio);
        _impactScale = Mathf.Lerp(1.0f, 1.85f, _impactCharge);
        _impactTimer = 0f;
        _impactActive = true;
        _impactRoot.transform.position = worldImpactPos;
        _impactRoot.transform.rotation = Quaternion.identity;
        _impactRoot.SetActive(true);

        for (int i = 0; i < ImpactShardCount; i++)
        {
            if (_shards[i].Transform == null)
            {
                continue;
            }

            float rad = ((i * 45f) + ((i % 2) * 14f)) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            _shards[i].Transform.localPosition = (dir * (0.22f * _impactScale)) + new Vector3(0f, 0.08f, 0f);
            _shards[i].Transform.localRotation = Quaternion.Euler(i * 42f, i * 68f, i * 29f);
            _shardVel[i] = (dir * (Mathf.Lerp(2.4f, 4.1f, (i % 3) * 0.5f) * _impactScale))
                + (Vector3.up * (Mathf.Lerp(2.0f, 3.6f, (i + 1) % 2) * _impactScale));
        }

        Tick(pool, 0.001f);
    }

    public void Tick(PlayerMeleeVfxPool pool, float dt)
    {
        if (_impactActive == false)
        {
            return;
        }

        _impactTimer = _impactTimer + dt;
        if (_impactTimer >= ImpactDuration)
        {
            _impactActive = false;
            if (_impactRoot != null)
            {
                _impactRoot.SetActive(false);
            }

            return;
        }

        float u = Mathf.Clamp01(_impactTimer / ImpactDuration);
        float expand = 1f - ((1f - u) * (1f - u));
        float fade = 1f - (u * u);
        float outerR = Mathf.Lerp(0.32f, 1.72f * _impactScale, expand);
        float segW = Mathf.Lerp(0.24f, 0.03f, u) * _impactScale;
        Color ringCol = Color.Lerp(
            new Color(0.54f, 0.94f, 1.0f, 0.92f * fade),
            new Color(1.0f, 0.84f, 0.24f, 0.96f * fade),
            _impactCharge
        );
        Color innerCol = Color.Lerp(
            new Color(0.82f, 0.98f, 1.0f, 0.82f * fade),
            new Color(1.0f, 0.95f, 0.60f, 0.88f * fade),
            _impactCharge
        );

        UpdateShockRing(pool, outerR, segW, ringCol, innerCol);
        UpdateImpactShards(pool, dt, u, fade, ringCol);
    }

    private void UpdateShockRing(
        PlayerMeleeVfxPool pool,
        float outerR,
        float segW,
        Color ringCol,
        Color innerCol)
    {
        for (int i = 0; i < ImpactRingCount; i++)
        {
            if (_ring[i].Transform == null)
            {
                continue;
            }

            float deg = i * 45f;
            float r = outerR;
            float len = r * 0.84f;
            float w = segW;
            Color col = ringCol;

            if (i >= 8)
            {
                deg = ((i - 8) * 90f) + 45f;
                r = outerR * 0.54f;
                len = r * 1.48f;
                w = segW * 0.72f;
                col = innerCol;
            }

            float rad = deg * Mathf.Deg2Rad;
            pool.SetSlot(
                _ring[i],
                new Vector3(Mathf.Sin(rad) * r, 0.04f, Mathf.Cos(rad) * r),
                Quaternion.Euler(0f, deg, 0f),
                new Vector3(len, 0.035f, w),
                col
            );
        }
    }

    private void UpdateImpactShards(
        PlayerMeleeVfxPool pool,
        float dt,
        float u,
        float fade,
        Color ringCol)
    {
        for (int i = 0; i < ImpactShardCount; i++)
        {
            if (_shards[i].Transform == null)
            {
                continue;
            }

            _shardVel[i] = _shardVel[i] + (Vector3.down * (10.5f * dt));
            Vector3 pos = _shards[i].Transform.localPosition + (_shardVel[i] * dt);
            if (pos.y < 0.04f)
            {
                pos.y = 0.04f;
            }

            _shards[i].Transform.localPosition = pos;
            _shards[i].Transform.Rotate(new Vector3(240f, 320f, 190f) * dt, Space.Self);

            float sz = Mathf.Lerp(0.19f, 0.01f, Mathf.Clamp01((u - 0.18f) / 0.82f)) * _impactScale;
            if (u < 0.18f)
            {
                sz = Mathf.Lerp(0.08f, 0.19f, u / 0.18f) * _impactScale;
            }

            if ((i % 2) == 1)
            {
                _shards[i].Transform.localScale = new Vector3(sz * 0.55f, sz * 0.55f, sz * 1.65f);
                pool.ApplyColor(_shards[i].Renderer, Color.Lerp(ringCol, new Color(0.76f, 1.0f, 0.96f, fade), 0.35f));
            }
            else
            {
                _shards[i].Transform.localScale = new Vector3(sz, sz * 0.78f, sz);
            }
        }
    }
}
