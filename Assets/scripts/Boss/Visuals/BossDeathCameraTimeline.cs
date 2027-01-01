using UnityEngine;

public static class BossDeathCameraTimeline
{
    public const float SkipInputDelay = 0.35f;
    public const float ShatterTime = 2.40f;
    public const float CollapseStartTime = 2.68f;
    public const float CollapseShudderEnd = 2.86f;
    public const float WidePullEndTime = 3.20f;
    public const float LetterboxOutStart = 4.70f;
    public const float TotalDuration = 5.30f;

    public static void ComputeSceneAnchors(
        Transform ownerTransform,
        BossTreeVisualController treeVisuals,
        Transform playerTransform,
        out float floorY,
        out Vector3 trunkAnchorPos,
        out Vector3 coreAnchorPos,
        out Vector3 upperStartPos,
        out Quaternion upperStartRot,
        out Vector3 upperRestPos,
        out Quaternion upperRestRot,
        out Vector3 cameraApproachDir,
        out Vector3 fallDirXZ)
    {
        floorY = 0f;
        trunkAnchorPos = ownerTransform.position;
        coreAnchorPos = ownerTransform.position + new Vector3(0f, 5.2f, 0f);
        upperStartPos = ownerTransform.position + new Vector3(0f, 6.0f, 0f);
        upperStartRot = Quaternion.identity;
        upperRestPos = upperStartPos;
        upperRestRot = Quaternion.identity;

        if (treeVisuals != null)
        {
            floorY = treeVisuals.FloorY;
            if (treeVisuals.TrunkAnchor != null) { trunkAnchorPos = treeVisuals.TrunkAnchor.position; }
            if (treeVisuals.CorePivot != null) { coreAnchorPos = treeVisuals.CorePivot.position; }
            else { coreAnchorPos = treeVisuals.CoreRestWorldPos; }

            if (treeVisuals.UpperTrunkPivot != null)
            {
                upperStartPos = treeVisuals.UpperTrunkPivot.position;
                upperStartRot = treeVisuals.UpperTrunkPivot.rotation;
            }
            upperRestPos = treeVisuals.UpperRestWorldPos;
            upperRestRot = treeVisuals.UpperRestWorldRot;
        }

        cameraApproachDir = Vector3.forward;
        if (playerTransform != null)
        {
            Vector3 toPlayer = playerTransform.position - trunkAnchorPos;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f) { cameraApproachDir = toPlayer.normalized; }
        }

        // Collapse sideways-left across the wide shot so the falling upper tree reads cleanly in silhouette
        Vector3 sideRight = Vector3.Cross(Vector3.up, cameraApproachDir).normalized;
        fallDirXZ = ((-sideRight * 0.85f) + (-cameraApproachDir * 0.52f)).normalized;
    }

    public static void EvaluateCameraPose(
        float elapsed,
        float shakeTimer,
        float shakeDuration,
        float shakeAmplitude,
        Vector3 coreAnchorPos,
        Vector3 trunkAnchorPos,
        Vector3 cameraApproachDir,
        Vector3 fallDirXZ,
        out Vector3 camPos,
        out Vector3 lookTarget)
    {
        Vector3 closeStart = coreAnchorPos + (cameraApproachDir * 4.05f) + new Vector3(0f, -0.25f, 0f);
        Vector3 closeEnd = coreAnchorPos + (cameraApproachDir * 3.10f) + new Vector3(0f, -0.10f, 0f);
        Vector3 sideAxis = Vector3.Cross(Vector3.up, cameraApproachDir).normalized;
        Vector3 widePos = trunkAnchorPos + (cameraApproachDir * 12.2f) + (sideAxis * 4.4f) + new Vector3(0f, 4.8f, 0f);
        Vector3 settlePos = trunkAnchorPos + (cameraApproachDir * 14.2f) + (sideAxis * 5.4f) + new Vector3(0f, 5.4f, 0f);
        Vector3 fallenLook = trunkAnchorPos + (fallDirXZ * 2.8f) + new Vector3(0f, 2.2f, 0f);

        if (elapsed < ShatterTime)
        {
            float u = SmoothCubic(elapsed / ShatterTime);
            camPos = Vector3.Lerp(closeStart, closeEnd, u);
            lookTarget = coreAnchorPos;
        }
        else if (elapsed < WidePullEndTime)
        {
            float u = SmoothCubic((elapsed - ShatterTime) / (WidePullEndTime - ShatterTime));
            camPos = Vector3.Lerp(closeEnd, widePos, u);
            lookTarget = Vector3.Lerp(coreAnchorPos, fallenLook + new Vector3(0f, 1.4f, 0f), u);
        }
        else
        {
            float u = SmoothCubic((elapsed - WidePullEndTime) / (TotalDuration - WidePullEndTime));
            camPos = Vector3.Lerp(widePos, settlePos, u);
            lookTarget = Vector3.Lerp(fallenLook + new Vector3(0f, 1.4f, 0f), fallenLook, u);
        }

        if (shakeTimer > 0f)
        {
            float norm = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
            float amp = shakeAmplitude * norm * norm;
            float phase = elapsed * 54f;
            camPos = camPos + new Vector3(
                Mathf.Sin(phase) * amp,
                Mathf.Cos(phase * 1.31f) * amp * 0.75f,
                Mathf.Sin(phase * 0.87f) * amp * 0.50f
            );
        }
    }

    public static float EvaluateLetterboxProgress(float elapsed)
    {
        if (elapsed < 0.35f)
        {
            return SmoothCubic(elapsed / 0.35f);
        }
        if (elapsed > LetterboxOutStart)
        {
            return 1f - SmoothCubic((elapsed - LetterboxOutStart) / (TotalDuration - LetterboxOutStart));
        }
        return 1f;
    }

    public static float EvaluateSkipPromptAlpha(float elapsed)
    {
        if (elapsed > SkipInputDelay && elapsed < LetterboxOutStart)
        {
            return Mathf.Clamp01((elapsed - SkipInputDelay) / 0.30f);
        }
        return 0f;
    }

    public static Mesh BuildDiamondShardMesh()
    {
        Mesh m = new Mesh();
        m.name = "CoreCrystalDiamondShard";
        Vector3[] v = new Vector3[]
        {
            new Vector3(0f, 0.55f, 0f), new Vector3(0f, -0.55f, 0f),
            new Vector3(0.50f, 0.08f, 0f), new Vector3(0f, 0.08f, 0.50f),
            new Vector3(-0.50f, 0.08f, 0f), new Vector3(0f, 0.08f, -0.50f)
        };
        int[] tris = new int[] { 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2, 1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5 };
        m.vertices = v;
        m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static float SmoothCubic(float t)
    {
        float clamped = Mathf.Clamp01(t);
        return clamped * clamped * (3f - (2f * clamped));
    }
}
