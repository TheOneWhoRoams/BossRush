using UnityEngine;
using UnityEngine.InputSystem;

public static class BossEntranceCameraTimeline
{
    public const float NominalDuration = 6.2f;
    public const float Beat1End = 1.8f;
    public const float Beat2End = 3.6f;
    public const float Beat3End = 5.1f;
    public const float AwakeningTime = 2.0f;
    public const float BarkRetractTime = 3.70f;
    public const float RoarShakeAmplitude = 0.18f;
    public const float RoarShakeDecayDuration = 1.15f;
    private const float CombatHandoffPitchDeg = 7.5f;

    public static bool IsSkipInputPressed()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            bool pressed = kb.spaceKey.wasPressedThisFrame == true
                || kb.enterKey.wasPressedThisFrame == true
                || kb.numpadEnterKey.wasPressedThisFrame == true
                || kb.escapeKey.wasPressedThisFrame == true;
            if (pressed == true)
            {
                return true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame == true)
        {
            return true;
        }

        return false;
    }

    public static void ResolveAnchors(
        Transform ownerTransform,
        Transform playerTransform,
        BossTreeVisualController bossTreeVisuals,
        out Vector3 cachedPlayerPos,
        out Vector3 cachedTrunkPos,
        out Vector3 cachedTrunkXZ,
        out Vector3 cachedCorePos)
    {
        cachedPlayerPos = new Vector3(0.11f, 1.33f, 0.29f);
        if (playerTransform != null)
        {
            cachedPlayerPos = playerTransform.position;
        }

        float floorY = 0f;
        cachedTrunkPos = ownerTransform.position;
        if (bossTreeVisuals != null)
        {
            floorY = bossTreeVisuals.FloorY;
            if (bossTreeVisuals.TrunkAnchor != null)
            {
                cachedTrunkPos = bossTreeVisuals.TrunkAnchor.position;
            }
        }

        cachedTrunkXZ = new Vector3(cachedTrunkPos.x, floorY, cachedTrunkPos.z);
        cachedCorePos = cachedTrunkPos + new Vector3(0f, 5.5f, 0f);
        if (bossTreeVisuals != null)
        {
            if (bossTreeVisuals.CorePivot != null)
            {
                cachedCorePos = bossTreeVisuals.CorePivot.position;
            }
            else
            {
                cachedCorePos = bossTreeVisuals.CoreRestWorldPos;
            }
        }
    }

    public static void EvaluateCameraPose(
        float timelineTime,
        float elapsed,
        float roarShakeTimer,
        Vector3 cachedPlayerPos,
        Vector3 cachedTrunkPos,
        Vector3 cachedTrunkXZ,
        Vector3 cachedCorePos,
        Transform playerTransform,
        CameraHandler cameraHandler,
        out Vector3 camPos,
        out Vector3 lookTarget)
    {
        Vector3 b1End = cachedTrunkXZ + new Vector3(-7.5f, 3.6f, 13.5f);
        Vector3 b2End = cachedTrunkXZ + new Vector3(4.8f, 3.2f, 8.8f);
        Vector3 b3End = cachedTrunkXZ + new Vector3(7.2f, 4.4f, 11.2f);
        Vector3 look1End = cachedTrunkPos + new Vector3(0f, 4.2f, 0f);
        Vector3 look2End = cachedCorePos + new Vector3(0f, 0.8f, 0f);
        Vector3 look3End = cachedCorePos + new Vector3(0f, 0.35f, 0f);

        if (timelineTime < Beat1End)
        {
            float u = SmoothCubic(timelineTime / Beat1End);
            camPos = Vector3.Lerp(cachedPlayerPos + new Vector3(-2.4f, 1.35f, 3.2f), b1End, u);
            lookTarget = Vector3.Lerp(cachedTrunkPos + new Vector3(0f, 3.5f, 0f), look1End, u);
        }
        else if (timelineTime < Beat2End)
        {
            float u = SmoothCubic((timelineTime - Beat1End) / (Beat2End - Beat1End));
            float inv = 1f - u;
            Vector3 b2Mid = cachedTrunkXZ + new Vector3(-6.0f, 1.9f, 9.5f);
            camPos = (b1End * (inv * inv)) + (b2Mid * (2f * inv * u)) + (b2End * (u * u));
            lookTarget = Vector3.Lerp(look1End, look2End, u);
        }
        else if (timelineTime < Beat3End)
        {
            float u = SmoothCubic((timelineTime - Beat2End) / (Beat3End - Beat2End));
            camPos = Vector3.Lerp(b2End, b3End, u);
            lookTarget = Vector3.Lerp(look2End, look3End, u);
        }
        else
        {
            float u = SmoothCubic((timelineTime - Beat3End) / (NominalDuration - Beat3End));
            Vector3 handoffPos;
            Vector3 handoffFocus;
            ComputeCombatHandoffPose(
                cachedPlayerPos,
                cachedTrunkPos,
                playerTransform,
                cameraHandler,
                out handoffPos,
                out handoffFocus
            );
            camPos = Vector3.Lerp(b3End, handoffPos, u);
            lookTarget = Vector3.Lerp(look3End, handoffFocus, u);
        }

        if (roarShakeTimer > 0f)
        {
            float norm = Mathf.Clamp01(roarShakeTimer / RoarShakeDecayDuration);
            float amp = RoarShakeAmplitude * norm * norm;
            float phase = elapsed * 47.0f;
            camPos = camPos + new Vector3(
                Mathf.Sin(phase) * amp,
                Mathf.Cos(phase * 1.29f) * amp * 0.72f,
                Mathf.Sin(phase * 0.83f) * amp * 0.45f
            );
        }
    }

    public static void ComputeCombatHandoffPose(
        Vector3 cachedPlayerPos,
        Vector3 cachedTrunkPos,
        Transform playerTransform,
        CameraHandler cameraHandler,
        out Vector3 camPos,
        out Vector3 focusPoint)
    {
        Vector3 playerPos = cachedPlayerPos;
        if (playerTransform != null)
        {
            playerPos = playerTransform.position;
        }

        Vector3 offset = new Vector3(0f, 1.5f, 0f);
        float dist = 5.0f;
        if (cameraHandler != null)
        {
            offset = cameraHandler.DefaultOffset;
            dist = cameraHandler.DefaultDistance;
        }

        Vector3 flatToTree = new Vector3(cachedTrunkPos.x - playerPos.x, 0f, cachedTrunkPos.z - playerPos.z);
        if (flatToTree.sqrMagnitude < 0.0001f)
        {
            if (playerTransform != null)
            {
                flatToTree = new Vector3(playerTransform.forward.x, 0f, playerTransform.forward.z);
            }
            else
            {
                flatToTree = Vector3.back;
            }
        }
        flatToTree.Normalize();

        float yawDeg = Mathf.Atan2(flatToTree.x, flatToTree.z) * Mathf.Rad2Deg;
        focusPoint = playerPos + (Quaternion.Euler(0f, yawDeg, 0f) * offset);
        Vector3 lookDir = Quaternion.Euler(CombatHandoffPitchDeg, yawDeg, 0f) * Vector3.forward;
        camPos = focusPoint - (lookDir * dist);
    }

    public static float ComputeCoreChargeShake(float timelineTime)
    {
        if (timelineTime < Beat1End)
        {
            return 0f;
        }
        if (timelineTime < AwakeningTime)
        {
            return Mathf.Lerp(0f, 0.35f, (timelineTime - Beat1End) / (AwakeningTime - Beat1End));
        }
        if (timelineTime < 3.25f)
        {
            return Mathf.Lerp(0.35f, 1.0f, (timelineTime - AwakeningTime) / (3.25f - AwakeningTime));
        }
        return Mathf.Lerp(1.0f, 0f, Mathf.Clamp01((timelineTime - 3.25f) / (BarkRetractTime - 3.25f)));
    }

    public static float EvaluateLetterboxProgress(float timelineTime)
    {
        if (timelineTime < 0.55f)
        {
            return SmoothCubic(timelineTime / 0.55f);
        }
        if (timelineTime > 5.30f)
        {
            return 1f - SmoothCubic((timelineTime - 5.30f) / (NominalDuration - 5.30f));
        }
        return 1f;
    }

    public static float EvaluateTitleCardAlpha(float timelineTime)
    {
        if (timelineTime < 3.65f || timelineTime > 5.45f)
        {
            return 0f;
        }
        if (timelineTime < 4.10f)
        {
            return SmoothCubic((timelineTime - 3.65f) / 0.45f);
        }
        if (timelineTime > 5.00f)
        {
            return 1f - SmoothCubic((timelineTime - 5.00f) / 0.45f);
        }
        return 1f;
    }

    public static float EvaluateSkipPromptAlpha(float elapsed, float timelineTime)
    {
        if (elapsed > 0.35f && timelineTime < 5.00f)
        {
            return Mathf.Clamp01((elapsed - 0.35f) / 0.30f);
        }
        if (timelineTime >= 5.00f && timelineTime < 5.30f)
        {
            return 1f - Mathf.Clamp01((timelineTime - 5.00f) / 0.30f);
        }
        return 0f;
    }

    private static float SmoothCubic(float t)
    {
        float clamped = Mathf.Clamp01(t);
        return clamped * clamped * (3f - (2f * clamped));
    }
}
