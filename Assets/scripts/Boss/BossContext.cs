using System.Collections.Generic;
using UnityEngine;

public class BossContext
{
    private readonly Transform _bossTransform;
    private readonly Transform _bossRootTransform;
    private readonly Resources _bossResources;
    private readonly Transform _playerTransform;
    private readonly PlayerStateMachine _playerStateMachine;
    private readonly Resources _playerResources;
    private readonly PlayerMotor _playerMotor;
    private readonly PlayerLockOn _playerLockOn;
    private readonly Collider _playerMainCollider;
    private readonly Collider[] _overlapBuffer;
    private readonly List<IDamageable> _hitTargetsBuffer;
    private readonly LayerMask _damageableLayers;
    private readonly Renderer[] _telegraphRenderers;
    private readonly MeshRenderer _shockwaveRingRenderer;
    private readonly BossAttackVisuals _attackVisuals;
    private readonly BossTreeVisualController _treeVisuals;
    private readonly BossCombatAttackRigs _attackRigs;
    private readonly BossBloomFlowerPool _bloomFlowers;
    private readonly BossVolatilePool _volatilePool;
    private readonly BossBloomVariantHazards _bloomVariantHazards;
    private readonly Transform[] _bloomSpawnPoints;
    private readonly CombatAudioController _audioController;
    private readonly BossArenaAtmosphereController _atmosphereController;
    private readonly WardenCombatController _wardenCombat;
    private bool _isPhase2;
    private bool _isInInterruptibleRecovery;
    private float _activeCooldownMultiplier = 1f;
    private float _activeWindupMultiplier = 1f;

    public Transform BossTransform { get { return _bossTransform; } }
    public Transform BossRootTransform { get { return _bossRootTransform; } }
    public Resources BossResources { get { return _bossResources; } }
    public Transform PlayerTransform { get { return _playerTransform; } }
    public PlayerStateMachine PlayerStateMachine { get { return _playerStateMachine; } }
    public Resources PlayerResources { get { return _playerResources; } }
    public PlayerMotor PlayerMotor { get { return _playerMotor; } }
    public PlayerLockOn PlayerLockOn { get { return _playerLockOn; } }
    public Collider PlayerMainCollider { get { return _playerMainCollider; } }
    public Collider[] OverlapBuffer { get { return _overlapBuffer; } }
    public List<IDamageable> HitTargetsBuffer { get { return _hitTargetsBuffer; } }
    public LayerMask DamageableLayers { get { return _damageableLayers; } }
    public Renderer[] TelegraphRenderers { get { return _telegraphRenderers; } }
    public MeshRenderer ShockwaveRingRenderer { get { return _shockwaveRingRenderer; } }
    public BossTreeVisualController TreeVisuals { get { return _treeVisuals; } }
    public BossCombatAttackRigs AttackRigs { get { return _attackRigs; } }
    public BossBloomFlowerPool BloomFlowers { get { return _bloomFlowers; } }
    public BossVolatilePool VolatilePool { get { return _volatilePool; } }
    public BossBloomVariantHazards BloomVariantHazards { get { return _bloomVariantHazards; } }
    public Transform[] BloomSpawnPoints { get { return _bloomSpawnPoints; } }
    public CombatAudioController AudioController { get { return _audioController; } }
    public BossArenaAtmosphereController AtmosphereController { get { return _atmosphereController; } }
    public WardenCombatController WardenCombat { get { return _wardenCombat; } }
    public WardenVisualController WardenVisuals { get { if (_wardenCombat != null) { return _wardenCombat.Visuals; } return null; } }
    public WardenMirrorManager WardenMirrors { get { if (_wardenCombat != null) { return _wardenCombat.MirrorManager; } return null; } }
    public WardenAttackVfxPool WardenVfx { get { if (_wardenCombat != null) { return _wardenCombat.VfxPool; } return null; } }
    public bool IsPhase2 { get { return _isPhase2; } }
    public bool IsInInterruptibleRecovery { get { return _isInInterruptibleRecovery; } }
    public float ActiveCooldownMultiplier { get { return _activeCooldownMultiplier; } }
    public float ActiveWindupMultiplier { get { return _activeWindupMultiplier; } }

    public float ArenaFloorY
    {
        get
        {
            if (_treeVisuals != null)
            {
                return _treeVisuals.FloorY;
            }

            if (_wardenCombat != null)
            {
                return _wardenCombat.ArenaFloorY;
            }

            if (_bossRootTransform != null)
            {
                return _bossRootTransform.position.y;
            }

            return 0f;
        }
    }

    public Vector3 TrunkCenterXZ
    {
        get
        {
            if (_treeVisuals != null && _treeVisuals.TrunkAnchor != null)
            {
                Vector3 pos = _treeVisuals.TrunkAnchor.position;
                return new Vector3(pos.x, 0f, pos.z);
            }

            if (_bossTransform != null)
            {
                Vector3 pos = _bossTransform.position;
                return new Vector3(pos.x, 0f, pos.z);
            }

            return Vector3.zero;
        }
    }

    public Vector3 CoreWorldPosition
    {
        get
        {
            if (_treeVisuals != null && _treeVisuals.CorePivot != null)
            {
                return _treeVisuals.CorePivot.position;
            }

            if (_wardenCombat != null)
            {
                return _wardenCombat.GetLockWorldPosition();
            }

            if (_bossTransform != null)
            {
                return _bossTransform.position + (Vector3.up * 2.5f);
            }

            return Vector3.up * 2.5f;
        }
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
        BossAttackVisuals attackVisuals,
        float shockwaveGroundY,
        BossTreeVisualController treeVisuals,
        BossCombatAttackRigs attackRigs,
        BossBloomFlowerPool bloomFlowers,
        BossVolatilePool volatilePool,
        BossBloomVariantHazards bloomVariantHazards,
        Transform[] bloomSpawnPoints,
        CombatAudioController audioController = null,
        BossArenaAtmosphereController atmosphereController = null,
        WardenCombatController wardenCombat = null)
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
        _shockwaveRingRenderer = shockwaveRingRenderer;
        _attackVisuals = attackVisuals;
        _treeVisuals = treeVisuals;
        _attackRigs = attackRigs;
        _bloomFlowers = bloomFlowers;
        _volatilePool = volatilePool;
        _bloomVariantHazards = bloomVariantHazards;
        _bloomSpawnPoints = bloomSpawnPoints;
        _audioController = audioController;
        _atmosphereController = atmosphereController;
        _wardenCombat = wardenCombat;

        if (_playerTransform != null)
        {
            _playerResources = _playerTransform.GetComponentInParent<Resources>();
            if (_playerResources == null)
            {
                _playerResources = _playerTransform.GetComponentInChildren<Resources>();
            }

            _playerMotor = _playerTransform.GetComponentInParent<PlayerMotor>();
            if (_playerMotor == null)
            {
                _playerMotor = _playerTransform.GetComponentInChildren<PlayerMotor>();
            }

            _playerLockOn = _playerTransform.GetComponentInParent<PlayerLockOn>();
            if (_playerLockOn == null)
            {
                _playerLockOn = _playerTransform.GetComponentInChildren<PlayerLockOn>();
            }

            _playerMainCollider = _playerTransform.GetComponentInChildren<Collider>();
        }
    }

    public void SetPhase2(bool isPhase2)
    {
        _isPhase2 = isPhase2;
    }

    public void SetInterruptibleRecovery(bool isInterruptible)
    {
        _isInInterruptibleRecovery = isInterruptible;
    }

    public void SetEnrageMultipliers(float cooldownMultiplier, float windupMultiplier)
    {
        _activeCooldownMultiplier = cooldownMultiplier;
        _activeWindupMultiplier = windupMultiplier;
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
        if (_attackVisuals != null)
        {
            _attackVisuals.SetShockwaveRuneEnabled(isEnabled);
            return;
        }

        if (_shockwaveRingRenderer != null)
        {
            _shockwaveRingRenderer.enabled = isEnabled;
        }
    }

    public void UpdateShockwaveVisual(Vector3 origin, float currentRadius, float currentHeightScale)
    {
        UpdateShockwaveRuneVisual(origin, currentRadius, 1.0f, 1.0f, 0.0f);
    }

    public void UpdateShockwaveRuneVisual(
        Vector3 origin,
        float targetRadius,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.UpdateShockwaveRuneVisual(origin, ArenaFloorY, targetRadius, revealProgress, fadeAlpha, flashAmount);
        }
    }

    public void SetOuterRingVisualEnabled(bool isEnabled)
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.SetOuterRingEnabled(isEnabled);
        }
    }

    public void UpdateOuterRingVisual(
        Vector3 origin,
        float innerRadius,
        float outerRadius,
        float heightScale,
        Color ringColor)
    {
        if (_attackVisuals != null)
        {
            float outerGroundY = ArenaFloorY + 0.04f;
            _attackVisuals.UpdateOuterRingVisual(origin, outerGroundY, innerRadius, outerRadius, heightScale, ringColor);
        }
    }

    public void TriggerCoreShockwaveBurst(Vector3 coreWorldPosition, float blastRadius)
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.TriggerCoreShockwaveBurst(coreWorldPosition, blastRadius, ArenaFloorY);
        }
    }

    public void TriggerArenaBloomFlare(float duration)
    {
        if (_atmosphereController != null)
        {
            _atmosphereController.TriggerBloomWallFlare(duration);
        }
    }

    public void PlayAudio(CombatAudioCueId cueId)
    {
        if (_audioController != null)
        {
            _audioController.PlayCue(cueId);
        }
    }

    public void PlayAudioAt(CombatAudioCueId cueId, Vector3 worldPosition)
    {
        if (_audioController != null)
        {
            _audioController.PlayCueAt(cueId, worldPosition);
        }
    }

    public void StartBossAudioLoop(CombatAudioCueId cueId, Vector3 worldPosition)
    {
        if (_audioController != null)
        {
            _audioController.StartBossLoop(cueId, worldPosition);
        }
    }

    public void UpdateBossAudioLoopPosition(Vector3 worldPosition)
    {
        if (_audioController != null)
        {
            _audioController.UpdateBossLoopPosition(worldPosition);
        }
    }

    public void UpdateBossAudioLoopPitch(float pitch)
    {
        if (_audioController != null)
        {
            _audioController.UpdateBossLoopPitch(pitch);
        }
    }

    public void StopBossAudioLoop()
    {
        if (_audioController != null)
        {
            _audioController.StopBossLoop();
        }
    }

    public bool IsBossTransform(Transform candidateTransform)
    {
        if (candidateTransform != null && _bossRootTransform != null)
        {
            if (candidateTransform.IsChildOf(_bossRootTransform) == true)
            {
                return true;
            }
        }

        return false;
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

        if (candidateCollider != null && IsBossTransform(candidateCollider.transform) == true)
        {
            return true;
        }

        return false;
    }
}
