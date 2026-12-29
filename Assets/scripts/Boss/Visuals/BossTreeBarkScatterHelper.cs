using UnityEngine;

public class BossTreeBarkScatterHelper
{
    private const float BarkClatterDuration = 0.22f;
    private const float BarkCoreClearance = 1.45f;

    private static readonly float[] BarkDropRadii = new float[] { 2.25f, 3.65f, 2.75f, 3.90f, 2.15f, 3.40f, 2.95f };
    private static readonly float[] BarkAngleJitters = new float[] { -19f, 22f, -13f, 17f, -24f, 15f, -9f };
    private static readonly float[] BarkDropDelays = new float[] { 0.00f, 0.09f, 0.03f, 0.13f, 0.05f, 0.11f, 0.02f };
    private static readonly float[] BarkFallDurations = new float[] { 0.38f, 0.52f, 0.43f, 0.56f, 0.40f, 0.49f, 0.45f };
    private static readonly float[] BarkClatterHeights = new float[] { 0.28f, 0.16f, 0.34f, 0.20f, 0.25f, 0.14f, 0.30f };
    private static readonly float[] BarkRestPitches = new float[] { 88f, -86f, 75f, -82f, 85f, -89f, 72f };
    private static readonly float[] BarkRestRolls = new float[] { 14f, -22f, 31f, -15f, 27f, -11f, 19f };
    private static readonly float[] BarkRestYawOffsets = new float[] { 24f, -38f, 52f, -19f, 41f, -55f, 12f };
    private static readonly float[] BarkRestGroundOffsets = new float[] { 0.14f, 0.13f, 0.21f, 0.15f, 0.14f, 0.12f, 0.23f };

    private Vector3[] _barkStartWorldPos;
    private Quaternion[] _barkStartWorldRot;
    private Vector3[] _barkTargetWorldPos;
    private Quaternion[] _barkTargetWorldRot;
    private Vector3[] _barkSettledWorldPos;
    private Quaternion[] _barkSettledWorldRot;
    private float[] _barkSlabDelays;
    private float[] _barkSlabFallDurations;
    private float[] _barkSlabClatterHeights;
    private bool _isGroundedApplied;

    public void Allocate(int count)
    {
        _barkStartWorldPos = new Vector3[count];
        _barkStartWorldRot = new Quaternion[count];
        _barkTargetWorldPos = new Vector3[count];
        _barkTargetWorldRot = new Quaternion[count];
        _barkSettledWorldPos = new Vector3[count];
        _barkSettledWorldRot = new Quaternion[count];
        _barkSlabDelays = new float[count];
        _barkSlabFallDurations = new float[count];
        _barkSlabClatterHeights = new float[count];
        _isGroundedApplied = false;
    }

    public void InvalidateGroundedCache()
    {
        _isGroundedApplied = false;
    }

    public void ComputeScatterTargets(
        Transform[] slabs,
        Vector3[] baseDirs,
        Vector3 coreRestWorldPos,
        Vector3 bounceDirXZ,
        float coreDropRadius,
        float floorY)
    {
        if (slabs == null)
        {
            return;
        }

        _isGroundedApplied = false;
        Vector3 centerXZ = new Vector3(coreRestWorldPos.x, 0f, coreRestWorldPos.z);
        Vector3 coreLandingXZ = centerXZ + (bounceDirXZ * coreDropRadius);

        for (int i = 0; i < slabs.Length; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            _barkStartWorldPos[i] = slab.position;
            _barkStartWorldRot[i] = slab.rotation;

            int idx = i % BarkDropRadii.Length;
            float targetRadius = BarkDropRadii[idx];
            float angleJitter = BarkAngleJitters[idx];

            Vector3 currentOutward = new Vector3(slab.position.x - centerXZ.x, 0f, slab.position.z - centerXZ.z);
            if (currentOutward.sqrMagnitude < 0.001f)
            {
                currentOutward = baseDirs[i];
            }
            currentOutward.Normalize();

            Vector3 scatterDir = (Quaternion.AngleAxis(angleJitter, Vector3.up) * currentOutward).normalized;
            Vector3 candidateXZ = centerXZ + (scatterDir * targetRadius);

            float distToCore = Vector3.Distance(candidateXZ, coreLandingXZ);
            if (distToCore < BarkCoreClearance)
            {
                scatterDir = (Quaternion.AngleAxis(42f, Vector3.up) * scatterDir).normalized;
                candidateXZ = centerXZ + (scatterDir * targetRadius);
            }

            _barkTargetWorldPos[i] = new Vector3(candidateXZ.x, floorY + BarkRestGroundOffsets[idx], candidateXZ.z);

            Quaternion facing = Quaternion.LookRotation(scatterDir, Vector3.up);
            Quaternion yawJitter = Quaternion.Euler(0f, BarkRestYawOffsets[idx], 0f);
            Quaternion restTilt = Quaternion.Euler(BarkRestPitches[idx], 0f, BarkRestRolls[idx]);
            _barkTargetWorldRot[i] = facing * yawJitter * restTilt;

            _barkSlabDelays[i] = BarkDropDelays[idx];
            _barkSlabFallDurations[i] = BarkFallDurations[idx];
            _barkSlabClatterHeights[i] = BarkClatterHeights[idx];
        }
    }

    public void UpdateStaggerFall(Transform[] slabs, float elapsed)
    {
        if (slabs == null)
        {
            return;
        }

        _isGroundedApplied = false;

        for (int i = 0; i < slabs.Length; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            float delay = _barkSlabDelays[i];
            float fallDur = _barkSlabFallDurations[i];
            float clatterHeight = _barkSlabClatterHeights[i];
            float localElapsed = elapsed - delay;

            Vector3 startPos = _barkStartWorldPos[i];
            Vector3 targetPos = _barkTargetWorldPos[i];
            Quaternion startRot = _barkStartWorldRot[i];
            Quaternion targetRot = _barkTargetWorldRot[i];

            if (localElapsed <= 0f)
            {
                slab.position = startPos;
                slab.rotation = startRot;
            }
            else if (localElapsed < fallDur)
            {
                float u = Mathf.Clamp01(localElapsed / Mathf.Max(0.01f, fallDur));
                float horizU = u * 0.80f;
                float posX = Mathf.Lerp(startPos.x, targetPos.x, horizU);
                float posZ = Mathf.Lerp(startPos.z, targetPos.z, horizU);
                float posY = Mathf.Lerp(startPos.y, targetPos.y, u * u);

                slab.position = new Vector3(posX, posY, posZ);
                slab.rotation = Quaternion.Slerp(startRot, targetRot, u * 0.85f);
            }
            else if (localElapsed < fallDur + BarkClatterDuration)
            {
                float u = Mathf.Clamp01((localElapsed - fallDur) / BarkClatterDuration);
                float horizU = Mathf.Lerp(0.80f, 1.0f, u);
                float posX = Mathf.Lerp(startPos.x, targetPos.x, horizU);
                float posZ = Mathf.Lerp(startPos.z, targetPos.z, horizU);
                float posY = targetPos.y + (4f * clatterHeight * u * (1f - u));

                slab.position = new Vector3(posX, posY, posZ);
                slab.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Lerp(0.85f, 1.0f, u));
            }
            else
            {
                slab.position = targetPos;
                slab.rotation = targetRot;
            }
        }
    }

    public void KeepGrounded(Transform[] slabs)
    {
        if (slabs == null || _isGroundedApplied == true)
        {
            return;
        }

        for (int i = 0; i < slabs.Length; i++)
        {
            Transform slab = slabs[i];
            if (slab != null)
            {
                slab.position = _barkTargetWorldPos[i];
                slab.rotation = _barkTargetWorldRot[i];
            }
        }

        _isGroundedApplied = true;
    }

    public void CaptureSettledTransforms(Transform[] slabs)
    {
        if (slabs == null)
        {
            return;
        }

        _isGroundedApplied = false;
        for (int i = 0; i < slabs.Length; i++)
        {
            Transform slab = slabs[i];
            if (slab != null)
            {
                _barkSettledWorldPos[i] = slab.position;
                _barkSettledWorldRot[i] = slab.rotation;
            }
        }
    }

    public void LerpSlabsToOrbit(
        Transform[] slabs,
        Transform orbitingBarkRing,
        Vector3[] baseDirs,
        float[] baseHeights,
        float[] orbitRadiusOffsets,
        float[] orbitPitchOffsets,
        float[] orbitYawOffsets,
        float[] orbitRollOffsets,
        float recoveryElapsed,
        float duration,
        float targetRadius,
        float targetTilt)
    {
        _isGroundedApplied = false;

        for (int i = 0; i < slabs.Length; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            float slabDelay = _barkSlabDelays[i] * 0.85f;
            float effectiveDur = Mathf.Max(0.15f, duration - slabDelay);
            float u = Mathf.Clamp01((recoveryElapsed - slabDelay) / effectiveDur);
            float smooth = u * u * (3f - (2f * u));

            int idx = i % orbitRadiusOffsets.Length;
            Vector3 dir = baseDirs[i];
            float slabRadius = targetRadius + orbitRadiusOffsets[idx];
            Vector3 orbitLocalPos = new Vector3(dir.x * slabRadius, baseHeights[i], dir.z * slabRadius);
            Vector3 orbitWorldPos = orbitingBarkRing.TransformPoint(orbitLocalPos);
            Quaternion organicAttitude = Quaternion.Euler(
                targetTilt + orbitPitchOffsets[idx],
                orbitYawOffsets[idx],
                orbitRollOffsets[idx]
            );
            Quaternion orbitWorldRot = orbitingBarkRing.rotation * Quaternion.LookRotation(dir, Vector3.up) * organicAttitude;

            Vector3 pos = Vector3.Lerp(_barkSettledWorldPos[i], orbitWorldPos, smooth);
            pos.y = pos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.55f);

            slab.position = pos;
            slab.rotation = Quaternion.Slerp(_barkSettledWorldRot[i], orbitWorldRot, smooth);
        }
    }
}
