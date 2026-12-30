using UnityEngine;

public static class BossTreeStateMotionHelper
{
    private const float TwoPi = Mathf.PI * 2f;

    public static bool UpdateVisualState(
        float dt,
        float elapsedIdleTime,
        float phase2Blend,
        float pulseArc,
        bool isCoreExposed,
        bool isUpperExternallyControlled,
        bool isCoreAndBarkExternallyControlled,
        BossTreeRigConfig cfg,
        BossTreeStaggerRig staggerRig,
        BossTreeBarkOrbitRig barkOrbitRig,
        BossBarkBlastController barkBlastController)
    {
        BossTreeVisualState state = BossTreeVisualState.Idle;
        if (staggerRig != null)
        {
            state = staggerRig.State;
        }

        if (state == BossTreeVisualState.Idle)
        {
            UpdateIdleMotion(
                dt,
                elapsedIdleTime,
                phase2Blend,
                pulseArc,
                isUpperExternallyControlled,
                isCoreAndBarkExternallyControlled,
                cfg,
                barkBlastController
            );
            if (isCoreAndBarkExternallyControlled == false)
            {
                UpdateIdleBark(dt, elapsedIdleTime, phase2Blend, pulseArc, isCoreExposed, cfg, barkOrbitRig, barkBlastController);
            }
            return false;
        }

        if (state == BossTreeVisualState.StaggerFalling)
        {
            UpdateStaggerFalling(dt, cfg, staggerRig, barkOrbitRig);
            return false;
        }

        if (state == BossTreeVisualState.StaggerGrounded)
        {
            bool shouldRecover = staggerRig.UpdateGrounded(dt, elapsedIdleTime, cfg.CorePivot, cfg.CoreRestScale, cfg.StaggerHoldDuration);
            if (barkOrbitRig != null)
            {
                barkOrbitRig.KeepGrounded();
            }

            if (shouldRecover == true)
            {
                staggerRig.BeginRecovery(cfg.UpperTrunkPivot, cfg.CorePivot, cfg.CoreRestScale, barkOrbitRig);
            }

            return false;
        }

        if (state == BossTreeVisualState.StaggerRecovering)
        {
            bool finishedRecovery = staggerRig.UpdateRecovering(
                dt, cfg.UpperTrunkPivot, cfg.CorePivot,
                cfg.UpperRestWorldPos, cfg.UpperRestWorldRot,
                cfg.CoreRestWorldPos, cfg.CoreRestScale, cfg.StaggerRecoveryDuration
            );

            if (barkOrbitRig != null)
            {
                barkOrbitRig.UpdateStaggerRecovery(
                    dt, staggerRig.RecoveryElapsed, cfg.StaggerRecoveryDuration, phase2Blend,
                    cfg.BarkOrbitSpeedPhase1, cfg.BarkOrbitSpeedPhase2, cfg.Phase2MinOrbitSpeed,
                    cfg.BarkShieldedRadius, cfg.Phase2BarkRadiusBonus
                );
            }

            return finishedRecovery;
        }

        return false;
    }

    public static void UpdateGlows(
        float dt,
        float elapsedIdleTime,
        float phase2Blend,
        float pulseArc,
        bool isCoreExposed,
        BossTreeRigConfig cfg,
        BossTreeGlowController glowController,
        BossTreeStaggerRig staggerRig,
        BossTreeBarkOrbitRig barkOrbitRig,
        BossTreeRootGrowthRig rootGrowthRig,
        Renderer[] coreHaloRenderers,
        Renderer[] allCorruptionVeinRenderers)
    {
        if (glowController == null)
        {
            return;
        }

        bool isSquashing = false;
        if (staggerRig != null)
        {
            isSquashing = staggerRig.IsSquashing;
        }

        Renderer[] barkGlowRenderers = null;
        if (barkOrbitRig != null)
        {
            barkGlowRenderers = barkOrbitRig.BarkGlowRenderers;
        }

        Renderer[] veinRenderers = allCorruptionVeinRenderers;
        if (veinRenderers == null && rootGrowthRig != null)
        {
            veinRenderers = rootGrowthRig.RootVeinRenderers;
        }

        glowController.UpdateGlows(
            dt, elapsedIdleTime, isCoreExposed, phase2Blend, pulseArc, isSquashing,
            cfg.CorePivot, cfg.CoreRestScale, cfg.CoreEnergyRenderers, coreHaloRenderers,
            barkGlowRenderers, veinRenderers,
            cfg.CoreShieldedColor, cfg.CoreExposedColor, cfg.Phase2CoreAccentColor,
            cfg.CoreShieldedEmission, cfg.CoreExposedEmission, cfg.Phase2CoreEmissionMultiplier,
            cfg.Phase1BarkGlowColor, cfg.Phase2BarkGlowColor,
            cfg.Phase1RootVeinColor, cfg.Phase2RootVeinColor,
            cfg.CoreLightDayIntensity, cfg.CoreLightEclipseIntensity, cfg.CoreLightRange
        );
    }

    private static void UpdateIdleBark(
        float dt,
        float elapsedIdleTime,
        float phase2Blend,
        float pulseArc,
        bool isCoreExposed,
        BossTreeRigConfig cfg,
        BossTreeBarkOrbitRig barkOrbitRig,
        BossBarkBlastController barkBlastController)
    {
        bool barkBlasted = barkBlastController != null && barkBlastController.IsControllingBark == true;
        if (barkBlasted == true)
        {
            barkBlastController.Update(
                dt, elapsedIdleTime, cfg.OrbitingBarkSlabs, cfg.OrbitingBarkRing,
                cfg.BarkShieldedRadius, phase2Blend, cfg.Phase2BarkRadiusBonus
            );
            return;
        }

        if (barkOrbitRig == null)
        {
            return;
        }

        float inwardPull = 0f;
        if (barkBlastController != null)
        {
            inwardPull = barkBlastController.GetChargeInwardPull();
        }

        float effectiveShieldedRadius = cfg.BarkShieldedRadius - inwardPull;
        if (effectiveShieldedRadius < 0.72f)
        {
            effectiveShieldedRadius = 0.72f;
        }

        barkOrbitRig.UpdateIdleOrbit(
            dt, elapsedIdleTime, phase2Blend, pulseArc, isCoreExposed,
            cfg.BarkOrbitSpeedPhase1, cfg.BarkOrbitSpeedPhase2, cfg.Phase2MinOrbitSpeed,
            effectiveShieldedRadius, cfg.BarkExposedRadius, cfg.Phase2BarkRadiusBonus,
            cfg.Phase2BarkBurstRadius, cfg.Phase2BarkWaveAmplitude, cfg.BarkTransitionSpeed
        );
    }

    private static void UpdateStaggerFalling(
        float dt,
        BossTreeRigConfig cfg,
        BossTreeStaggerRig staggerRig,
        BossTreeBarkOrbitRig barkOrbitRig)
    {
        staggerRig.UpdateFalling(
            dt, cfg.UpperTrunkPivot, cfg.CorePivot,
            cfg.UpperRestWorldPos, cfg.UpperRestWorldRot,
            cfg.CoreRestWorldPos, cfg.CoreRestScale, cfg.FloorY,
            cfg.UpperFallOutwardOffset, cfg.UpperFallGroundedY,
            cfg.UpperDropDuration, cfg.UpperTipDuration, cfg.UpperReboundDuration,
            cfg.CoreDropRadius, cfg.CoreVisualRadius,
            cfg.Bounce1Height, cfg.Bounce2Height, cfg.Bounce3Height
        );

        if (barkOrbitRig != null)
        {
            if (staggerRig.State == BossTreeVisualState.StaggerGrounded)
            {
                barkOrbitRig.KeepGrounded();
            }
            else
            {
                barkOrbitRig.UpdateStaggerFall(staggerRig.StaggerElapsed);
            }
        }
    }

    private static void UpdateIdleMotion(
        float dt,
        float elapsedIdleTime,
        float phase2Blend,
        float pulseArc,
        bool isUpperExternallyControlled,
        bool isCoreAndBarkExternallyControlled,
        BossTreeRigConfig cfg,
        BossBarkBlastController barkBlastController)
    {
        float freqMult = Mathf.Lerp(1f, 1.85f, phase2Blend);
        float swayMult = Mathf.Lerp(1f, 2.2f, phase2Blend);

        if (cfg.UpperTrunkPivot != null && isUpperExternallyControlled == false)
        {
            float hoverY = Mathf.Sin(elapsedIdleTime * cfg.UpperHoverFrequency * freqMult * TwoPi) * cfg.UpperHoverAmplitude;
            float heaveY = pulseArc * cfg.Phase2UpperHeaveHeight;
            float swayX = Mathf.Sin(elapsedIdleTime * 0.42f * freqMult * TwoPi) * (cfg.UpperSwayDegrees * swayMult);
            float swayZ = Mathf.Cos(elapsedIdleTime * 0.35f * freqMult * TwoPi) * (cfg.UpperSwayDegrees * swayMult);

            cfg.UpperTrunkPivot.position = cfg.UpperRestWorldPos + new Vector3(0f, hoverY + heaveY, 0f);
            cfg.UpperTrunkPivot.rotation = cfg.UpperRestWorldRot * Quaternion.Euler(swayX, 0f, swayZ);
        }

        if (cfg.CorePivot != null && isCoreAndBarkExternallyControlled == false)
        {
            float coreHoverY = Mathf.Sin((elapsedIdleTime * cfg.UpperHoverFrequency * freqMult * TwoPi) + 1.1f) * cfg.CoreHoverAmplitude;
            float spinMult = Mathf.Lerp(1f, 3.2f, phase2Blend);
            Vector3 shakeOffset = Vector3.zero;
            float shakeScale = 1f;

            if (barkBlastController != null)
            {
                shakeOffset = barkBlastController.GetCoreShakeOffset(elapsedIdleTime);
                shakeScale = barkBlastController.GetCoreShakeScaleMultiplier(elapsedIdleTime);
                spinMult = spinMult * barkBlastController.GetCoreSpinBoostMultiplier();
            }

            cfg.CorePivot.position = cfg.CoreRestWorldPos + new Vector3(0f, coreHoverY, 0f) + shakeOffset;
            cfg.CorePivot.Rotate(Vector3.up * (cfg.CoreSpinSpeed * spinMult * dt), Space.World);

            float scalePulse = (1f + (pulseArc * 0.22f)) * shakeScale;
            cfg.CorePivot.localScale = cfg.CoreRestScale * scalePulse;
        }
    }
}
