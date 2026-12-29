using UnityEngine;

public class BossTreeRigConfig
{
    public Transform TrunkAnchor;
    public Transform UpperTrunkPivot;
    public Transform CorePivot;
    public Transform OrbitingBarkRing;
    public Transform[] OrbitingBarkSlabs;
    public Transform RootsRoot;
    public Renderer[] CoreEnergyRenderers;

    public float UpperHoverAmplitude;
    public float UpperHoverFrequency;
    public float UpperSwayDegrees;
    public float CoreHoverAmplitude;
    public float CoreSpinSpeed;
    public float BarkOrbitSpeedPhase1;
    public float BarkOrbitSpeedPhase2;
    public float BarkShieldedRadius;
    public float BarkExposedRadius;
    public float BarkTransitionSpeed;

    public float Phase2MinOrbitSpeed;
    public float Phase2PulseDuration;
    public float Phase2BarkBurstRadius;
    public float Phase2UpperHeaveHeight;
    public float Phase2BarkWaveAmplitude;
    public float Phase2BarkRadiusBonus;
    public Color Phase2CoreAccentColor;
    public Color Phase2BarkGlowColor;
    public Color Phase1BarkGlowColor;

    public float Phase2RootWidthMultiplier;
    public float Phase2RootHeightMultiplier;
    public float Phase2ForkLengthMultiplier;
    public float Phase2Gen2WaveOffset;
    public float Phase2Gen3WaveOffset;
    public float Phase2CascadeSpreadDuration;
    public float MinTendrilGrowDuration;
    public float MaxTendrilGrowDuration;
    public float MaxTendrilStartJitter;
    public float MinRootSpeedBias;
    public float MaxRootSpeedBias;
    public Color Phase1RootVeinColor;
    public Color Phase2RootVeinColor;

    public Color CoreShieldedColor;
    public Color CoreExposedColor;
    public float CoreShieldedEmission;
    public float CoreExposedEmission;

    public float Phase2CoreEmissionMultiplier;
    public float CoreLightDayIntensity;
    public float CoreLightEclipseIntensity;
    public float CoreLightRange;

    public float FloorY;
    public float UpperFallOutwardOffset;
    public float UpperFallGroundedY;
    public float UpperDropDuration;
    public float UpperTipDuration;
    public float UpperReboundDuration;
    public float CoreDropRadius;
    public float CoreBounceAngleOffset;
    public float CoreVisualRadius;
    public float Bounce1Height;
    public float Bounce2Height;
    public float Bounce3Height;
    public float StaggerHoldDuration;
    public float StaggerRecoveryDuration;

    public bool HasCachedRestTransforms;
    public Vector3 UpperRestWorldPos;
    public Quaternion UpperRestWorldRot;
    public Vector3 CoreRestWorldPos;
    public Vector3 CoreRestScale;

    public void SetReferences(
        Transform trunkAnchor,
        Transform upperTrunkPivot,
        Transform corePivot,
        Transform orbitingBarkRing,
        Transform[] orbitingBarkSlabs,
        Transform rootsRoot,
        Renderer[] coreEnergyRenderers)
    {
        TrunkAnchor = trunkAnchor;
        UpperTrunkPivot = upperTrunkPivot;
        CorePivot = corePivot;
        OrbitingBarkRing = orbitingBarkRing;
        OrbitingBarkSlabs = orbitingBarkSlabs;
        RootsRoot = rootsRoot;
        CoreEnergyRenderers = coreEnergyRenderers;
    }

    public void SetOrbitAndHover(
        float upperHoverAmplitude,
        float upperHoverFrequency,
        float upperSwayDegrees,
        float coreHoverAmplitude,
        float coreSpinSpeed,
        float barkOrbitSpeedPhase1,
        float barkOrbitSpeedPhase2,
        float barkShieldedRadius,
        float barkExposedRadius,
        float barkTransitionSpeed)
    {
        UpperHoverAmplitude = upperHoverAmplitude;
        UpperHoverFrequency = upperHoverFrequency;
        UpperSwayDegrees = upperSwayDegrees;
        CoreHoverAmplitude = coreHoverAmplitude;
        CoreSpinSpeed = coreSpinSpeed;
        BarkOrbitSpeedPhase1 = barkOrbitSpeedPhase1;
        BarkOrbitSpeedPhase2 = barkOrbitSpeedPhase2;
        BarkShieldedRadius = barkShieldedRadius;
        BarkExposedRadius = barkExposedRadius;
        BarkTransitionSpeed = barkTransitionSpeed;
    }

    public void SetPhase2AndRootGrowth(
        float phase2MinOrbitSpeed,
        float phase2PulseDuration,
        float phase2BarkBurstRadius,
        float phase2UpperHeaveHeight,
        float phase2BarkWaveAmplitude,
        float phase2BarkRadiusBonus,
        Color phase2CoreAccentColor,
        Color phase2BarkGlowColor,
        Color phase1BarkGlowColor,
        float phase2RootWidthMultiplier,
        float phase2RootHeightMultiplier,
        float phase2ForkLengthMultiplier,
        float phase2Gen2WaveOffset,
        float phase2Gen3WaveOffset,
        float phase2CascadeSpreadDuration,
        float minTendrilGrowDuration,
        float maxTendrilGrowDuration,
        float maxTendrilStartJitter,
        float minRootSpeedBias,
        float maxRootSpeedBias,
        Color phase1RootVeinColor,
        Color phase2RootVeinColor)
    {
        Phase2MinOrbitSpeed = phase2MinOrbitSpeed;
        Phase2PulseDuration = phase2PulseDuration;
        Phase2BarkBurstRadius = phase2BarkBurstRadius;
        Phase2UpperHeaveHeight = phase2UpperHeaveHeight;
        Phase2BarkWaveAmplitude = phase2BarkWaveAmplitude;
        Phase2BarkRadiusBonus = phase2BarkRadiusBonus;
        Phase2CoreAccentColor = phase2CoreAccentColor;
        Phase2BarkGlowColor = phase2BarkGlowColor;
        Phase1BarkGlowColor = phase1BarkGlowColor;
        Phase2RootWidthMultiplier = phase2RootWidthMultiplier;
        Phase2RootHeightMultiplier = phase2RootHeightMultiplier;
        Phase2ForkLengthMultiplier = phase2ForkLengthMultiplier;
        Phase2Gen2WaveOffset = phase2Gen2WaveOffset;
        Phase2Gen3WaveOffset = phase2Gen3WaveOffset;
        Phase2CascadeSpreadDuration = phase2CascadeSpreadDuration;
        MinTendrilGrowDuration = minTendrilGrowDuration;
        MaxTendrilGrowDuration = maxTendrilGrowDuration;
        MaxTendrilStartJitter = maxTendrilStartJitter;
        MinRootSpeedBias = minRootSpeedBias;
        MaxRootSpeedBias = maxRootSpeedBias;
        Phase1RootVeinColor = phase1RootVeinColor;
        Phase2RootVeinColor = phase2RootVeinColor;
    }

    public void SetCoreAndLight(
        Color coreShieldedColor,
        Color coreExposedColor,
        float coreShieldedEmission,
        float coreExposedEmission,
        float phase2CoreEmissionMultiplier,
        float coreLightDayIntensity,
        float coreLightEclipseIntensity,
        float coreLightRange)
    {
        CoreShieldedColor = coreShieldedColor;
        CoreExposedColor = coreExposedColor;
        CoreShieldedEmission = coreShieldedEmission;
        CoreExposedEmission = coreExposedEmission;
        Phase2CoreEmissionMultiplier = phase2CoreEmissionMultiplier;
        CoreLightDayIntensity = coreLightDayIntensity;
        CoreLightEclipseIntensity = coreLightEclipseIntensity;
        CoreLightRange = coreLightRange;
    }

    public void SetStagger(
        float floorY,
        float upperFallOutwardOffset,
        float upperFallGroundedY,
        float upperDropDuration,
        float upperTipDuration,
        float upperReboundDuration,
        float coreDropRadius,
        float coreBounceAngleOffset,
        float coreVisualRadius,
        float bounce1Height,
        float bounce2Height,
        float bounce3Height,
        float staggerHoldDuration,
        float staggerRecoveryDuration)
    {
        FloorY = floorY;
        UpperFallOutwardOffset = upperFallOutwardOffset;
        UpperFallGroundedY = upperFallGroundedY;
        UpperDropDuration = upperDropDuration;
        UpperTipDuration = upperTipDuration;
        UpperReboundDuration = upperReboundDuration;
        CoreDropRadius = coreDropRadius;
        CoreBounceAngleOffset = coreBounceAngleOffset;
        CoreVisualRadius = coreVisualRadius;
        Bounce1Height = bounce1Height;
        Bounce2Height = bounce2Height;
        Bounce3Height = bounce3Height;
        StaggerHoldDuration = staggerHoldDuration;
        StaggerRecoveryDuration = staggerRecoveryDuration;
    }

    public void CacheRestTransforms(Transform upperTrunkPivot, Transform corePivot)
    {
        if (HasCachedRestTransforms == true)
        {
            return;
        }

        if (upperTrunkPivot != null)
        {
            UpperRestWorldPos = upperTrunkPivot.position;
            UpperRestWorldRot = upperTrunkPivot.rotation;
        }

        if (corePivot != null)
        {
            CoreRestWorldPos = corePivot.position;
            CoreRestScale = corePivot.localScale;
        }

        HasCachedRestTransforms = true;
    }
}
