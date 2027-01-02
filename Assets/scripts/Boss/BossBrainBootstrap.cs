using System.Collections.Generic;
using UnityEngine;

public class BossBrainBootstrap
{
    private const int MinOverlapBufferSize = 64;

    private BossContext _context;
    private BossAttackVisuals _attackVisuals;
    private BossCombatAttackRigs _combatAttackRigs;
    private BossBloomFlowerPool _bloomFlowerPool;
    private BossVolatilePool _volatilePool;
    private BossBloomVariantHazards _bloomVariantHazards;
    private PlayerHealing _playerHealing;
    private WardenCombatController _wardenCombat;

    public BossContext Context
    {
        get { return _context; }
    }

    public BossCombatAttackRigs CombatAttackRigs
    {
        get { return _combatAttackRigs; }
    }

    public PlayerHealing PlayerHealing
    {
        get { return _playerHealing; }
    }

    public void Initialize(
        Transform ownerTransform,
        string ownerName,
        ref Transform bossOrigin,
        ref Resources bossResources,
        ref Transform playerTransform,
        ref PlayerStateMachine playerStateMachine,
        GameObject telegraphVisualRoot,
        Material shockwaveMaterial,
        ref BossTreeVisualController treeVisuals,
        ref WardenCombatController wardenCombat,
        ref CombatAudioController audioController,
        ref BossArenaAtmosphereController atmosphereController,
        LayerMask damageableLayers,
        int overlapBufferSize,
        float shockwaveGroundOffsetY)
    {
        ResolveFallbackReferences(
            ownerTransform,
            ref bossOrigin,
            ref bossResources,
            ref playerTransform,
            ref playerStateMachine,
            ref treeVisuals,
            ref wardenCombat,
            ref audioController,
            ref atmosphereController
        );

        _wardenCombat = wardenCombat;
        if (_wardenCombat != null)
        {
            _wardenCombat.EnsureInitialized();
        }

        Renderer[] telegraphRenderers = CollectTelegraphRenderers(telegraphVisualRoot);

        _attackVisuals = new BossAttackVisuals();
        _attackVisuals.InitializeShockwaveVisual(
            ownerTransform,
            ownerName,
            shockwaveMaterial,
            telegraphRenderers
        );

        _combatAttackRigs = new BossCombatAttackRigs();
        _combatAttackRigs.Initialize(ownerTransform, ownerName, _attackVisuals.SharedRuneTexture);

        Transform[] bloomSpawnPoints = CollectBloomSpawnPoints(ownerTransform);
        InitializeHazardPools(ownerTransform, ownerName, bossOrigin, treeVisuals, bloomSpawnPoints);

        int safeBufferSize = overlapBufferSize;
        if (safeBufferSize < MinOverlapBufferSize)
        {
            safeBufferSize = MinOverlapBufferSize;
        }

        Collider[] overlapBuffer = new Collider[safeBufferSize];
        List<IDamageable> hitTargetsBuffer = new List<IDamageable>(safeBufferSize);
        float groundY = ownerTransform.position.y + shockwaveGroundOffsetY;

        _context = new BossContext(
            bossOrigin,
            ownerTransform,
            bossResources,
            playerTransform,
            playerStateMachine,
            overlapBuffer,
            hitTargetsBuffer,
            damageableLayers,
            telegraphRenderers,
            _attackVisuals.ShockwaveRingTransform,
            _attackVisuals.ShockwaveRingRenderer,
            _attackVisuals,
            groundY,
            treeVisuals,
            _combatAttackRigs,
            _bloomFlowerPool,
            _volatilePool,
            _bloomVariantHazards,
            bloomSpawnPoints,
            audioController,
            atmosphereController,
            _wardenCombat
        );

        _context.SetTelegraphVisualEnabled(false);
        _context.SetShockwaveVisualEnabled(false);
        _context.SetOuterRingVisualEnabled(false);
    }

    public BossBlueprintData ResolveInitialBlueprint(BossBlueprintData defaultBlueprint)
    {
        BossSession activeSession = BossSession.Instance;
        if (activeSession != null && activeSession.HasCustomBlueprint == true)
        {
            return activeSession.ActiveBlueprint;
        }

        if (_wardenCombat != null)
        {
            if (defaultBlueprint != null
                && defaultBlueprint.bossArchetype == BossArchetypeId.CrystallineWarden
                && defaultBlueprint.rules != null
                && defaultBlueprint.rules.Count > 0)
            {
                return defaultBlueprint;
            }

            return BossDefaultBlueprintFactory.CreateDefaultForArchetype(BossArchetypeId.CrystallineWarden);
        }

        if (defaultBlueprint != null && defaultBlueprint.rules != null && defaultBlueprint.rules.Count > 0)
        {
            return defaultBlueprint;
        }

        return BossBlueprintData.CreateDefaultVerticalSlice();
    }

    public void TickPersistentHazards(
        bool isEncounterActive,
        Resources bossResources,
        PlayerStateMachine playerStateMachine,
        float deltaTime)
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.TickVfx(deltaTime);
        }

        if (isEncounterActive == false || _volatilePool == null || _context == null)
        {
            return;
        }

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return;
        }

        if (playerStateMachine != null && playerStateMachine.IsDead == true)
        {
            return;
        }

        _volatilePool.Tick(deltaTime, _context);

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.Tick(deltaTime, _context);
        }
    }

    public void ClearHazards()
    {
        if (_bloomFlowerPool != null)
        {
            _bloomFlowerPool.StowAllFlowers();
        }

        if (_volatilePool != null)
        {
            _volatilePool.ClearAll();
        }

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.ClearAll();
        }

        if (_wardenCombat != null)
        {
            _wardenCombat.ClearAllEffects();
        }
    }

    public void ResetStateForStop(BossTreeVisualController treeVisuals)
    {
        if (_context != null)
        {
            _context.SetPhase2(false);
            _context.SetEnrageMultipliers(1f, 1f);
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetPhase2(false);
            treeVisuals.SetCoreExposed(false);
            treeVisuals.ResetUpperTrunkToRest();
            treeVisuals.ResetCoreAndBarkToRest();
        }

        if (_wardenCombat != null)
        {
            _wardenCombat.ResetForStop();
        }

        ClearHazards();

        if (_attackVisuals != null)
        {
            _attackVisuals.ResetVfxImmediate();
        }
    }

    public void Dispose()
    {
        if (_attackVisuals != null)
        {
            _attackVisuals.Dispose();
            _attackVisuals = null;
        }

        if (_combatAttackRigs != null)
        {
            _combatAttackRigs.Dispose();
            _combatAttackRigs = null;
        }

        if (_bloomFlowerPool != null)
        {
            _bloomFlowerPool.Dispose();
            _bloomFlowerPool = null;
        }

        if (_volatilePool != null)
        {
            _volatilePool.Dispose();
            _volatilePool = null;
        }

        if (_bloomVariantHazards != null)
        {
            _bloomVariantHazards.Dispose();
            _bloomVariantHazards = null;
        }

        _context = null;
        _playerHealing = null;
        _wardenCombat = null;
    }

    private void ResolveFallbackReferences(
        Transform ownerTransform,
        ref Transform bossOrigin,
        ref Resources bossResources,
        ref Transform playerTransform,
        ref PlayerStateMachine playerStateMachine,
        ref BossTreeVisualController treeVisuals,
        ref WardenCombatController wardenCombat,
        ref CombatAudioController audioController,
        ref BossArenaAtmosphereController atmosphereController)
    {
        if (bossOrigin == null)
        {
            bossOrigin = ownerTransform;
        }

        if (bossResources == null)
        {
            bossResources = ownerTransform.GetComponentInChildren<Resources>();
        }

        if (treeVisuals == null)
        {
            treeVisuals = ownerTransform.GetComponent<BossTreeVisualController>();
        }

        if (wardenCombat == null)
        {
            wardenCombat = ownerTransform.GetComponent<WardenCombatController>();
        }

        if (playerTransform == null && playerStateMachine != null)
        {
            playerTransform = playerStateMachine.transform;
        }

        if (playerStateMachine == null && playerTransform != null)
        {
            playerStateMachine = playerTransform.GetComponent<PlayerStateMachine>();
        }

        if (_playerHealing == null && playerTransform != null)
        {
            _playerHealing = playerTransform.GetComponent<PlayerHealing>();
        }

        if (audioController == null)
        {
            audioController = Object.FindAnyObjectByType<CombatAudioController>();
        }

        if (atmosphereController == null)
        {
            atmosphereController = Object.FindAnyObjectByType<BossArenaAtmosphereController>();
        }
    }

    private void InitializeHazardPools(
        Transform ownerTransform,
        string ownerName,
        Transform bossOrigin,
        BossTreeVisualController treeVisuals,
        Transform[] bloomSpawnPoints)
    {
        if (_wardenCombat != null)
        {
            return;
        }

        Vector3 trunkCenterXZ = new Vector3(bossOrigin.position.x, 0f, bossOrigin.position.z);
        float arenaFloorY = ownerTransform.position.y;

        if (treeVisuals != null)
        {
            if (treeVisuals.TrunkAnchor != null)
            {
                Vector3 anchorPos = treeVisuals.TrunkAnchor.position;
                trunkCenterXZ = new Vector3(anchorPos.x, 0f, anchorPos.z);
            }

            arenaFloorY = treeVisuals.FloorY;
        }

        _bloomFlowerPool = new BossBloomFlowerPool();
        _bloomFlowerPool.Initialize(ownerTransform, ownerName, bloomSpawnPoints, trunkCenterXZ, arenaFloorY);

        _volatilePool = new BossVolatilePool();
        _volatilePool.Initialize(ownerTransform, ownerName);

        _bloomVariantHazards = new BossBloomVariantHazards();
        _bloomVariantHazards.Initialize(ownerTransform, ownerName);
    }

    private Renderer[] CollectTelegraphRenderers(GameObject telegraphVisualRoot)
    {
        if (telegraphVisualRoot == null)
        {
            return new Renderer[0];
        }

        return telegraphVisualRoot.GetComponentsInChildren<Renderer>(true);
    }

    private Transform[] CollectBloomSpawnPoints(Transform ownerTransform)
    {
        Transform spawnRoot = ownerTransform.Find("attacks/Bloom/SpawnPoints");
        if (spawnRoot == null)
        {
            return new Transform[0];
        }

        int childCount = spawnRoot.childCount;
        Transform[] points = new Transform[childCount];
        for (int i = 0; i < childCount; i++)
        {
            points[i] = spawnRoot.GetChild(i);
        }

        return points;
    }
}
