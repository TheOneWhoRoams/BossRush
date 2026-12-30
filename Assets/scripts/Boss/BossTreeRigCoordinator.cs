using System;
using UnityEngine;

public class BossTreeRigCoordinator
{
    private BossTreeBarkOrbitRig _barkOrbitRig;
    private BossTreeRootGrowthRig _rootGrowthRig;
    private BossTreeStaggerRig _staggerRig;
    private BossTreeGlowController _glowController;
    private BossBarkBlastController _barkBlastController;
    private Renderer[] _coreHaloRenderers;
    private Renderer[] _allCorruptionVeinRenderers;

    private Action<Vector3> _onTrunkImpactHandler;
    private Action<int, float, Vector3> _onCoreBounceHandler;

    private float _elapsedIdleTime;
    private float _phase2Blend;
    private float _phase2PulseTimer;

    public bool IsStaggered
    {
        get { if (_staggerRig == null) { return false; } return _staggerRig.IsStaggered; }
    }

    public bool IsBarkBlasted
    {
        get { if (_barkBlastController == null) { return false; } return _barkBlastController.IsBlastedOut; }
    }

    public string VisualStateName
    {
        get { if (_staggerRig == null) { return "Idle"; } return FormatVisualStateName(_staggerRig.State); }
    }

    public void Initialize(
        BossTreeRigConfig cfg,
        Action<Vector3> onTrunkImpact,
        Action<int, float, Vector3> onCoreBounce)
    {
        _onTrunkImpactHandler = onTrunkImpact;
        _onCoreBounceHandler = onCoreBounce;

        _barkOrbitRig = new BossTreeBarkOrbitRig();
        _barkOrbitRig.Initialize(cfg.OrbitingBarkRing, cfg.OrbitingBarkSlabs, cfg.BarkShieldedRadius);

        _rootGrowthRig = new BossTreeRootGrowthRig();
        _rootGrowthRig.Initialize(
            cfg.RootsRoot,
            cfg.Phase2CascadeSpreadDuration,
            cfg.Phase2Gen2WaveOffset,
            cfg.Phase2Gen3WaveOffset,
            cfg.MinTendrilGrowDuration,
            cfg.MaxTendrilGrowDuration,
            cfg.MaxTendrilStartJitter,
            cfg.MinRootSpeedBias,
            cfg.MaxRootSpeedBias
        );

        _staggerRig = new BossTreeStaggerRig();
        if (_onTrunkImpactHandler != null)
        {
            _staggerRig.OnTrunkCollapseImpact += _onTrunkImpactHandler;
        }

        if (_onCoreBounceHandler != null)
        {
            _staggerRig.OnCoreBounceImpact += _onCoreBounceHandler;
        }

        _glowController = new BossTreeGlowController();
        _glowController.Initialize();

        _barkBlastController = new BossBarkBlastController();
        int slabCount = 0;
        if (cfg.OrbitingBarkSlabs != null)
        {
            slabCount = cfg.OrbitingBarkSlabs.Length;
        }

        _barkBlastController.Initialize(slabCount);

        _coreHaloRenderers = BossTreeRendererCollector.CollectCoreHaloRenderers(cfg.CorePivot);
        _allCorruptionVeinRenderers = BossTreeRendererCollector.CollectAllCorruptionVeinRenderers(
            _rootGrowthRig,
            cfg.TrunkAnchor,
            cfg.UpperTrunkPivot
        );

        _glowController.InitializeCoreMaterial(cfg.CoreEnergyRenderers);
        _glowController.InitializeCoreHaloMaterial(_coreHaloRenderers);
        _glowController.InitializeBarkGlowMaterial(_barkOrbitRig.BarkGlowRenderers);
        _glowController.InitializeVeinMaterial(_allCorruptionVeinRenderers);
        _glowController.InitializeCoreAuraLight(cfg.CorePivot, cfg.CoreLightDayIntensity, cfg.CoreLightRange);
        _glowController.InitializeCoreAuraSpheres(cfg.CorePivot);
    }

    public void Dispose()
    {
        if (_staggerRig != null)
        {
            if (_onTrunkImpactHandler != null)
            {
                _staggerRig.OnTrunkCollapseImpact -= _onTrunkImpactHandler;
            }

            if (_onCoreBounceHandler != null)
            {
                _staggerRig.OnCoreBounceImpact -= _onCoreBounceHandler;
            }
        }

        if (_glowController != null)
        {
            _glowController.Dispose();
            _glowController = null;
        }
    }

    public void CancelBarkBlastImmediate()
    {
        if (_barkBlastController != null)
        {
            _barkBlastController.CancelImmediate();
        }
    }

    public void ResetBarkRingToRest(BossTreeRigConfig cfg)
    {
        CancelBarkBlastImmediate();
        if (_barkOrbitRig != null && cfg != null)
        {
            _barkOrbitRig.ResetToRestImmediate(cfg.BarkShieldedRadius);
        }
    }

    public void RecallBlastedBark(Transform[] orbitingBarkSlabs)
    {
        if (_barkBlastController != null)
        {
            _barkBlastController.BeginRecall(orbitingBarkSlabs);
        }
    }

    public void RecallBlastedBarkIfOut(Transform[] orbitingBarkSlabs)
    {
        if (_barkBlastController != null && _barkBlastController.IsBlastedOut == true)
        {
            _barkBlastController.BeginRecall(orbitingBarkSlabs);
        }
    }

    public void SetCoreChargeShake(float intensity)
    {
        if (_barkBlastController != null)
        {
            _barkBlastController.SetChargeShakeIntensity(intensity);
        }
    }

    public void TriggerBarkBlastOutward(BossTreeRigConfig cfg, float blastRadius)
    {
        if (_barkBlastController == null)
        {
            return;
        }

        Vector3 blastCenter = cfg.CoreRestWorldPos;
        if (cfg.CorePivot != null)
        {
            blastCenter = cfg.CorePivot.position;
        }

        _barkBlastController.TriggerBlastOutward(cfg.OrbitingBarkSlabs, blastCenter, blastRadius, cfg.FloorY);
    }

    public void OnPhase2Entered(BossTreeRigConfig cfg)
    {
        _phase2PulseTimer = cfg.Phase2PulseDuration;
        if (_rootGrowthRig != null && _rootGrowthRig.RootGrowthProgress <= 0.01f)
        {
            _rootGrowthRig.RandomizeCreepingRootTimings(
                cfg.Phase2CascadeSpreadDuration,
                cfg.Phase2Gen2WaveOffset,
                cfg.Phase2Gen3WaveOffset,
                cfg.MinTendrilGrowDuration,
                cfg.MaxTendrilGrowDuration,
                cfg.MaxTendrilStartJitter,
                cfg.MinRootSpeedBias,
                cfg.MaxRootSpeedBias
            );
        }
    }

    public void PlayCoreCritFlash()
    {
        if (_glowController != null)
        {
            _glowController.TriggerCoreCritFlash();
        }
    }

    public void PlayTrunkHitFlash()
    {
        if (_glowController != null)
        {
            _glowController.TriggerTrunkHitFlash();
        }
    }

    public void BeginStagger(Transform ownerTransform, Transform instigator, BossTreeRigConfig cfg)
    {
        if (_staggerRig == null)
        {
            return;
        }

        CancelBarkBlastImmediate();

        _staggerRig.BeginStagger(
            ownerTransform,
            cfg.TrunkAnchor,
            cfg.UpperTrunkPivot,
            cfg.CorePivot,
            cfg.CoreRestWorldPos,
            cfg.CoreRestScale,
            instigator,
            cfg.CoreBounceAngleOffset,
            cfg.CoreDropRadius,
            cfg.FloorY,
            _barkOrbitRig
        );
    }

    public void BeginRecovery(BossTreeRigConfig cfg)
    {
        if (_staggerRig != null)
        {
            _staggerRig.BeginRecovery(cfg.UpperTrunkPivot, cfg.CorePivot, cfg.CoreRestScale, _barkOrbitRig);
        }
    }

    public bool UpdateFrame(
        float dt,
        bool isPhase2,
        bool isCoreExposed,
        bool isUpperExternallyControlled,
        bool isCoreAndBarkExternallyControlled,
        BossTreeRigConfig cfg)
    {
        _elapsedIdleTime = _elapsedIdleTime + dt;
        UpdatePhase2Blend(dt, isPhase2);
        float pulseArc = GetPhase2PulseArc(cfg.Phase2PulseDuration);

        if (_rootGrowthRig != null)
        {
            _rootGrowthRig.UpdateGrowth(
                dt,
                isPhase2,
                pulseArc,
                cfg.Phase2CascadeSpreadDuration,
                cfg.Phase2RootWidthMultiplier,
                cfg.Phase2RootHeightMultiplier,
                cfg.Phase2ForkLengthMultiplier
            );
        }

        bool staggerJustRecovered = BossTreeStateMotionHelper.UpdateVisualState(
            dt, _elapsedIdleTime, _phase2Blend, pulseArc, isCoreExposed, isUpperExternallyControlled, isCoreAndBarkExternallyControlled,
            cfg, _staggerRig, _barkOrbitRig, _barkBlastController
        );

        BossTreeStateMotionHelper.UpdateGlows(
            dt, _elapsedIdleTime, _phase2Blend, pulseArc, isCoreExposed,
            cfg, _glowController, _staggerRig, _barkOrbitRig, _rootGrowthRig,
            _coreHaloRenderers, _allCorruptionVeinRenderers
        );

        return staggerJustRecovered;
    }

    private void UpdatePhase2Blend(float dt, bool isPhase2)
    {
        float targetPhase2 = 0f;
        if (isPhase2 == true)
        {
            targetPhase2 = 1f;
        }

        _phase2Blend = Mathf.MoveTowards(_phase2Blend, targetPhase2, dt * 3.5f);

        if (_phase2PulseTimer > 0f)
        {
            _phase2PulseTimer = _phase2PulseTimer - dt;
            if (_phase2PulseTimer < 0f)
            {
                _phase2PulseTimer = 0f;
            }
        }
    }

    private float GetPhase2PulseArc(float pulseDuration)
    {
        if (_phase2PulseTimer <= 0f || pulseDuration <= 0.01f)
        {
            return 0f;
        }

        float progress = 1f - Mathf.Clamp01(_phase2PulseTimer / pulseDuration);
        return Mathf.Sin(progress * Mathf.PI);
    }

    private string FormatVisualStateName(BossTreeVisualState state)
    {
        if (state == BossTreeVisualState.StaggerFalling)
        {
            return "StaggerFalling";
        }

        if (state == BossTreeVisualState.StaggerGrounded)
        {
            return "StaggerGrounded";
        }

        if (state == BossTreeVisualState.StaggerRecovering)
        {
            return "StaggerRecovering";
        }

        return "Idle";
    }
}
