using System.Collections.Generic;
using UnityEngine;

public class BossContext
{
    private readonly Transform _bossTransform;
    private readonly Transform _bossRootTransform;
    private readonly Resources _bossResources;
    private readonly Transform _playerTransform;
    private readonly PlayerStateMachine _playerStateMachine;
    private readonly Collider[] _overlapBuffer;
    private readonly List<IDamageable> _hitTargetsBuffer;
    private readonly LayerMask _damageableLayers;
    private readonly Renderer[] _telegraphRenderers;
    private readonly Transform _shockwaveRingTransform;
    private readonly MeshRenderer _shockwaveRingRenderer;
    private readonly float _shockwaveGroundY;
    private readonly BossTreeVisualController _treeVisuals;
    private bool _isPhase2;
    private float _activeCooldownMultiplier = 1f;
    private float _activeWindupMultiplier = 1f;

    public Transform BossTransform
    {
        get { return _bossTransform; }
    }

    public Transform BossRootTransform
    {
        get { return _bossRootTransform; }
    }

    public Resources BossResources
    {
        get { return _bossResources; }
    }

    public Transform PlayerTransform
    {
        get { return _playerTransform; }
    }

    public PlayerStateMachine PlayerStateMachine
    {
        get { return _playerStateMachine; }
    }

    public Collider[] OverlapBuffer
    {
        get { return _overlapBuffer; }
    }

    public List<IDamageable> HitTargetsBuffer
    {
        get { return _hitTargetsBuffer; }
    }

    public LayerMask DamageableLayers
    {
        get { return _damageableLayers; }
    }

    public Renderer[] TelegraphRenderers
    {
        get { return _telegraphRenderers; }
    }

    public MeshRenderer ShockwaveRingRenderer
    {
        get { return _shockwaveRingRenderer; }
    }

    public BossTreeVisualController TreeVisuals
    {
        get { return _treeVisuals; }
    }

    public bool IsPhase2
    {
        get { return _isPhase2; }
    }

    public float ActiveCooldownMultiplier
    {
        get { return _activeCooldownMultiplier; }
    }

    public float ActiveWindupMultiplier
    {
        get { return _activeWindupMultiplier; }
    }

    public void SetPhase2(bool isPhase2)
    {
        _isPhase2 = isPhase2;
    }

    public void SetEnrageMultipliers(float cooldownMultiplier, float windupMultiplier)
    {
        _activeCooldownMultiplier = cooldownMultiplier;
        _activeWindupMultiplier = windupMultiplier;
    }

    public BossContext(
        Transform bossTransform,
        Transform bossRootTransform,
        Resources bossResources,
        Transform playerTransform,
        PlayerStateMachine playerStateMachine,
        Collider[] overlapBuffer,
        List<IDamageable> hitTargetsBuffer,
        LayerMask damageableLayers,
        Renderer[] telegraphRenderers,
        Transform shockwaveRingTransform,
        MeshRenderer shockwaveRingRenderer,
        float shockwaveGroundY,
        BossTreeVisualController treeVisuals)
    {
        _bossTransform = bossTransform;
        _bossRootTransform = bossRootTransform;
        _bossResources = bossResources;
        _playerTransform = playerTransform;
        _playerStateMachine = playerStateMachine;
        _overlapBuffer = overlapBuffer;
        _hitTargetsBuffer = hitTargetsBuffer;
        _damageableLayers = damageableLayers;
        _telegraphRenderers = telegraphRenderers;
        _shockwaveRingTransform = shockwaveRingTransform;
        _shockwaveRingRenderer = shockwaveRingRenderer;
        _shockwaveGroundY = shockwaveGroundY;
        _treeVisuals = treeVisuals;
    }

    public void SetTelegraphVisualEnabled(bool isEnabled)
    {
        if (_telegraphRenderers == null)
        {
            return;
        }

        for (int i = 0; i < _telegraphRenderers.Length; i++)
        {
            Renderer currentRenderer = _telegraphRenderers[i];
            if (currentRenderer != null)
            {
                currentRenderer.enabled = isEnabled;
            }
        }
    }

    public void SetShockwaveVisualEnabled(bool isEnabled)
    {
        if (_shockwaveRingRenderer == null)
        {
            return;
        }

        _shockwaveRingRenderer.enabled = isEnabled;
    }

    public void UpdateShockwaveVisual(Vector3 origin, float currentRadius, float currentHeightScale)
    {
        if (_shockwaveRingTransform == null)
        {
            return;
        }

        Vector3 ringPosition = new Vector3(origin.x, _shockwaveGroundY, origin.z);
        _shockwaveRingTransform.position = ringPosition;

        float safeRadius = currentRadius;
        if (safeRadius < 0.01f)
        {
            safeRadius = 0.01f;
        }

        float safeHeight = currentHeightScale;
        if (safeHeight < 0.01f)
        {
            safeHeight = 0.01f;
        }

        _shockwaveRingTransform.localScale = new Vector3(safeRadius, safeHeight, safeRadius);
    }

    public bool IsBossCollider(Collider candidateCollider, IDamageable candidateDamageable)
    {
        if (_bossResources != null)
        {
            IDamageable bossDamageable = _bossResources;
            if (candidateDamageable == bossDamageable)
            {
                return true;
            }
        }

        if (candidateCollider != null && _bossRootTransform != null)
        {
            if (candidateCollider.transform.IsChildOf(_bossRootTransform) == true)
            {
                return true;
            }
        }

        return false;
    }
}
