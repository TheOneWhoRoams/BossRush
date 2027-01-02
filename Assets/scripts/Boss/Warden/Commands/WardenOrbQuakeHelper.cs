using System.Collections;
using UnityEngine;

public static class WardenOrbQuakeHelper
{
    public const float QuakeRiseDuration = 0.68f;
    public const float QuakeCrashDuration = 0.14f;
    public const float QuakeWaveDuration = 0.30f;
    public const float QuakeRadius = 7.80f;
    public const float QuakeJumpSafeHeight = 0.48f;
    public const float QuakeRiseHeight = 2.35f;
    public const float QuakeSlamDepth = -2.25f;
    public const float PunishRecoveryDuration = 1.65f;
    public const float CrushingPunishWindowDuration = 1.35f;

    public static IEnumerator ExecuteOrbEarthquakeSlam(
        BossContext context,
        WardenCombatController combat,
        WardenVisualController visuals,
        WardenAttackVfxPool vfx,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        float floorY = ResolveFloorY(context, combat);
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWindup, context.BossTransform.position);

        // 1. Lift the glowing core orb high overhead with Hoarah Loux stomp tension
        bool playedSnap = false;
        float riseElapsed = 0f;
        while (riseElapsed < QuakeRiseDuration)
        {
            float dt = Time.deltaTime;
            riseElapsed = riseElapsed + dt;
            if (combat != null && context.PlayerTransform != null)
            {
                combat.FaceTargetOnPlaza(context.PlayerTransform.position, 220f, dt);
            }

            float t = Mathf.Clamp01(riseElapsed / QuakeRiseDuration);
            float liftEase = 1.0f - ((1.0f - t) * (1.0f - t));
            float quiver = 0f;
            if (t > 0.65f) { quiver = Mathf.Sin(Time.time * 72f) * 0.09f * ((t - 0.65f) / 0.35f); }
            if (playedSnap == false && (QuakeRiseDuration - riseElapsed) <= 0.18f)
            {
                playedSnap = true;
                context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, context.BossTransform.position);
            }

            if (combat != null) { combat.SetCommandRigOffset(new Vector3(quiver, (QuakeRiseHeight * liftEase) + quiver, 0f), Quaternion.identity); }
            if (vfx != null) { vfx.SetSweepKickTelegraph(context.BossTransform.position, floorY, QuakeRadius, t, true); }
            yield return null;
        }

        // 2. Violent orb slam straight down into the stone plaza!
        float crashElapsed = 0f;
        while (crashElapsed < QuakeCrashDuration)
        {
            crashElapsed = crashElapsed + Time.deltaTime;
            float t = Mathf.Clamp01(crashElapsed / QuakeCrashDuration);
            float slamY = Mathf.Lerp(QuakeRiseHeight, QuakeSlamDepth, t * t);
            if (combat != null) { combat.SetCommandRigOffset(new Vector3(0f, slamY, 0f), Quaternion.identity); }
            yield return null;
        }

        if (vfx != null) { vfx.SetSweepKickTelegraph(Vector3.zero, floorY, QuakeRadius, 0f, false); }
        Vector3 slamCenter = context.BossTransform.position;
        context.PlayAudioAt(CombatAudioCueId.BossCoreShockwaveBoom, slamCenter);
        context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, slamCenter);

        // 3. Expanding jumpable ground earthquake wave + erupting crystal-stone rupture ring!
        CharacterController playerController = null;
        if (context.PlayerTransform != null) { playerController = context.PlayerTransform.GetComponent<CharacterController>(); }
        bool quakeHitApplied = false;
        float waveElapsed = 0f;
        while (waveElapsed < QuakeWaveDuration)
        {
            waveElapsed = waveElapsed + Time.deltaTime;
            float t = Mathf.Clamp01(waveElapsed / QuakeWaveDuration);
            float waveRadius = Mathf.Lerp(1.40f, QuakeRadius, t);
            float shakeX = Mathf.Sin(Time.time * 84f) * 0.11f * (1.0f - t);
            if (combat != null) { combat.SetCommandRigOffset(new Vector3(shakeX, QuakeSlamDepth + (0.25f * t), 0f), Quaternion.identity); }

            if (vfx != null)
            {
                vfx.SetSweepKickWave(slamCenter, floorY, waveRadius, 1.0f - (t * 0.80f), true);
                vfx.SetQuakeRuptureRing(slamCenter, floorY, waveRadius * 0.92f, t, true);
            }
            if (quakeHitApplied == false)
            {
                quakeHitApplied = TryApplyJumpableQuakeHit(context, playerController, slamCenter, floorY, waveRadius, damage, poiseDamage, knockbackForce, knockbackUpwardForce);
            }
            yield return null;
        }

        if (vfx != null) { vfx.HideSpearEffects(); }
    }

    public static IEnumerator ExecuteCrushingPunishRecovery(BossContext context, WardenCombatController combat, float recoveryDuration)
    {
        if (combat != null) { combat.SetCombatStateModifiers(false, 1.35f, 1.30f); }
        float totalRecovery = Mathf.Max(PunishRecoveryDuration, recoveryDuration);
        float interruptThreshold = totalRecovery * 0.65f;
        bool modifiersReset = false;
        float elapsed = 0f;
        while (elapsed < totalRecovery)
        {
            elapsed = elapsed + Time.deltaTime;
            if (combat != null)
            {
                if (elapsed < 0.35f) { combat.SetCommandRigOffset(new Vector3(0f, QuakeSlamDepth + 0.25f, 0f), Quaternion.identity); }
                else if (elapsed < 0.85f)
                {
                    float riseU = Mathf.Clamp01((elapsed - 0.35f) / 0.50f);
                    float smooth = riseU * riseU * (3.0f - (2.0f * riseU));
                    combat.SetCommandRigOffset(new Vector3(0f, Mathf.Lerp(QuakeSlamDepth + 0.25f, 0f, smooth), 0f), Quaternion.identity);
                }
                else { combat.ClearCommandRigOffset(); }
            }
            if (modifiersReset == false && elapsed >= CrushingPunishWindowDuration)
            {
                if (combat != null) { combat.ResetCombatStateModifiers(); }
                modifiersReset = true;
            }
            if (elapsed >= interruptThreshold) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }

        if (combat != null) { combat.ClearCommandRigOffset(); }
        if (modifiersReset == false && combat != null) { combat.ResetCombatStateModifiers(); }
        context.SetInterruptibleRecovery(false);
    }

    private static bool TryApplyJumpableQuakeHit(
        BossContext context, CharacterController playerController, Vector3 quakeCenter, float floorY, float currentWaveRadius,
        float damage, float poiseDamage, float knockbackForce, float knockbackUpwardForce)
    {
        if (context.PlayerTransform == null || context.PlayerResources == null) { return false; }
        Resources playerResources = context.PlayerResources;
        if (playerResources.IsDead() == true || playerResources.CanTakeDamage() == false) { return false; }

        Vector3 playerPos = context.PlayerTransform.position;
        float playerFootY = playerPos.y - 1.0f;
        if (playerController != null) { playerFootY = playerController.bounds.min.y; }
        if (playerFootY > floorY + QuakeJumpSafeHeight) { return false; }
        float dx = playerPos.x - quakeCenter.x;
        float dz = playerPos.z - quakeCenter.z;
        float horizDist = Mathf.Sqrt((dx * dx) + (dz * dz));
        if (horizDist > currentWaveRadius + 0.55f || horizDist > QuakeRadius + 0.55f) { return false; }

        playerResources.TakeDamage(damage);
        if (playerResources.IsDead() == false)
        {
            if (poiseDamage > 0f) { playerResources.TakePoiseDamage(poiseDamage); }
            if ((knockbackForce > 0f || knockbackUpwardForce > 0f) && context.PlayerMotor != null)
            {
                Vector3 knockDir = playerPos - quakeCenter;
                knockDir.y = 0f;
                context.PlayerMotor.ApplyKnockback(knockDir, knockbackForce, knockbackUpwardForce);
            }
        }

        return true;
    }

    private static float ResolveFloorY(BossContext context, WardenCombatController combat)
    {
        if (combat != null) { return combat.ArenaFloorY; }
        return context.ArenaFloorY;
    }
}
