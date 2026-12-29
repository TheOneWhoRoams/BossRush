using System.Collections;
using UnityEngine;

public static class VineLashSwipeHelper
{
    private const float LashSwingDuration = 0.20f;
    private const float VineRetractDuration = 0.12f;

    private static readonly Color TelegraphColor = new Color(0.82f, 0.04f, 0.04f, 1f);
    private static readonly Color ActiveColor = new Color(0.88f, 0.03f, 0.04f, 1f);
    private static readonly Color FadeColor = new Color(0.50f, 0.03f, 0.04f, 1f);

    public static IEnumerator ExecuteSingleLash(
        BossContext context,
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float startYaw,
        float endYaw,
        float windupDuration,
        float vineReach,
        float vineInnerOffset,
        bool flashTrunkRunes,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        if (rigs != null)
        {
            rigs.SetVineLashVisible(true);
        }

        if (flashTrunkRunes == true)
        {
            context.SetTelegraphVisualEnabled(true);
        }

        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.CoreWorldPosition);

        float swingDirectionSign = 1f;
        if (endYaw < startYaw)
        {
            swingDirectionSign = -1f;
        }

        float windupElapsed = 0f;
        float safeWindupDuration = Mathf.Max(0.05f, windupDuration);
        while (windupElapsed < windupDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / safeWindupDuration);
            float extension = Mathf.Lerp(0.35f, 1.0f, progress);
            float coilBend = -swingDirectionSign * Mathf.Lerp(0.40f, 1.05f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    startYaw,
                    vineReach,
                    extension,
                    coilBend,
                    TelegraphColor,
                    Mathf.Lerp(1.1f, 2.2f, progress)
                );
            }

            yield return null;
        }

        if (flashTrunkRunes == true)
        {
            context.SetTelegraphVisualEnabled(false);
        }

        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossVineWhip, context.CoreWorldPosition);
        float swingElapsed = 0f;
        while (swingElapsed < LashSwingDuration)
        {
            swingElapsed = swingElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(swingElapsed / LashSwingDuration);
            float currentYaw = Mathf.Lerp(startYaw, endYaw, progress);
            float whipBend = Mathf.Lerp(-swingDirectionSign * 0.95f, swingDirectionSign * 0.55f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    currentYaw,
                    vineReach,
                    1.0f,
                    whipBend,
                    ActiveColor,
                    1.8f
                );
            }

            ApplyVineHitCheck(
                context,
                trunkCenterXZ,
                floorY,
                currentYaw,
                vineReach,
                vineInnerOffset,
                damage,
                poiseDamage,
                knockbackForce,
                knockbackUpwardForce
            );
            yield return null;
        }
    }

    public static IEnumerator RetractVine(
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float endYaw,
        float vineReach)
    {
        float elapsed = 0f;

        while (elapsed < VineRetractDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / VineRetractDuration);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    endYaw,
                    vineReach,
                    1.0f - progress,
                    Mathf.Lerp(-0.45f, 0.0f, progress),
                    FadeColor,
                    Mathf.Lerp(1.2f, 0.15f, progress)
                );
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetVineLashVisible(false);
        }
    }

    private static void ApplyVineHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float vineReach,
        float vineInnerOffset,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Quaternion rot = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;
        float midZ = vineInnerOffset + (vineReach * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (forward.x * midZ),
            floorY + 1.0f,
            trunkCenterXZ.z + (forward.z * midZ)
        );
        Vector3 halfExtents = new Vector3(0.45f, 0.75f, vineReach * 0.5f);

        BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            rot,
            trunkCenterXZ,
            damage * 0.65f,
            poiseDamage * 0.35f,
            knockbackForce * 0.35f,
            knockbackUpwardForce * 0.25f,
            true
        );
    }
}
