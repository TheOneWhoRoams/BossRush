using UnityEngine;

public enum BossBarkBlastState
{
    Inactive = 0,
    LaunchingOut = 1,
    HoldingAtRim = 2,
    Recalling = 3
}

public class BossBarkBlastController
{
    private const float LaunchDuration = 0.44f;
    private const float RecallDuration = 0.46f;
    private const float MaxCoreShakeAmplitude = 0.24f;
    private const float MaxCoreShakeScaleAmp = 0.20f;
    private const float MaxChargeInwardPull = 0.34f;
    private const float TwoPi = Mathf.PI * 2f;

    private static readonly float[] SlabDistanceMults = new float[] { 0.96f, 1.04f, 0.98f, 1.07f, 0.94f, 1.03f, 1.00f };
    private static readonly float[] SlabAngleJitters = new float[] { -8f, 10f, -6f, 12f, -11f, 7f, -4f };
    private static readonly float[] SlabRimHeights = new float[] { 2.05f, 3.10f, 1.80f, 2.85f, 2.35f, 3.35f, 1.95f };
    private static readonly float[] SlabArcPeaks = new float[] { 1.10f, 1.55f, 0.95f, 1.40f, 1.25f, 1.65f, 1.05f };
    private static readonly float[] SlabTumbleSpeeds = new float[] { 640f, -720f, 580f, -810f, 690f, -610f, 760f };

    private BossBarkBlastState _state = BossBarkBlastState.Inactive;
    private float _chargeShakeIntensity;
    private float _stateElapsed;

    private Vector3 _blastCenterXZ;
    private Vector3[] _launchStartPos;
    private Quaternion[] _launchStartRot;
    private Vector3[] _rimDirXZ;
    private float[] _rimRadii;
    private float[] _rimBaseHeights;
    private Quaternion[] _rimSettledRot;

    private Vector3[] _recallStartPos;
    private Quaternion[] _recallStartRot;

    public float ChargeShakeIntensity
    {
        get { return _chargeShakeIntensity; }
    }

    public bool IsControllingBark
    {
        get { return _state != BossBarkBlastState.Inactive; }
    }

    public bool IsBlastedOut
    {
        get
        {
            if (_state == BossBarkBlastState.LaunchingOut || _state == BossBarkBlastState.HoldingAtRim)
            {
                return true;
            }

            return false;
        }
    }

    public void Initialize(int slabCount)
    {
        int count = slabCount;
        if (count < 0)
        {
            count = 0;
        }

        _launchStartPos = new Vector3[count];
        _launchStartRot = new Quaternion[count];
        _rimDirXZ = new Vector3[count];
        _rimRadii = new float[count];
        _rimBaseHeights = new float[count];
        _rimSettledRot = new Quaternion[count];
        _recallStartPos = new Vector3[count];
        _recallStartRot = new Quaternion[count];

        _state = BossBarkBlastState.Inactive;
        _chargeShakeIntensity = 0f;
        _stateElapsed = 0f;
    }

    public void SetChargeShakeIntensity(float intensity)
    {
        _chargeShakeIntensity = Mathf.Clamp01(intensity);
    }

    public Vector3 GetCoreShakeOffset(float elapsedTime)
    {
        if (_chargeShakeIntensity <= 0.001f)
        {
            return Vector3.zero;
        }

        // Quadratic escalation: gentle hum at start, violent tremor near 100%
        float violence = _chargeShakeIntensity * _chargeShakeIntensity;
        float amp = Mathf.Lerp(0.025f, MaxCoreShakeAmplitude, violence);

        float ox = Mathf.Sin(elapsedTime * 53f) + (0.5f * Mathf.Cos(elapsedTime * 89f));
        float oy = Mathf.Cos(elapsedTime * 61f) + (0.4f * Mathf.Sin(elapsedTime * 107f));
        float oz = Mathf.Sin(elapsedTime * 47f) + (0.5f * Mathf.Cos(elapsedTime * 97f));

        return new Vector3(ox, oy * 0.72f, oz) * (amp * 0.67f);
    }

    public float GetCoreShakeScaleMultiplier(float elapsedTime)
    {
        if (_chargeShakeIntensity <= 0.001f)
        {
            return 1f;
        }

        float violence = _chargeShakeIntensity * _chargeShakeIntensity;
        float pulse = Mathf.Sin(elapsedTime * 44f) * MaxCoreShakeScaleAmp * violence;
        float swell = violence * 0.14f;
        return 1f + swell + pulse;
    }

    public float GetCoreSpinBoostMultiplier()
    {
        if (_chargeShakeIntensity <= 0.001f)
        {
            return 1f;
        }

        return 1f + (_chargeShakeIntensity * _chargeShakeIntensity * 5.5f);
    }

    public float GetChargeInwardPull()
    {
        if (_chargeShakeIntensity <= 0.001f)
        {
            return 0f;
        }

        return _chargeShakeIntensity * MaxChargeInwardPull;
    }

    public void TriggerBlastOutward(Transform[] slabs, Vector3 coreWorldPos, float blastRadius, float floorY)
    {
        if (slabs == null || slabs.Length == 0 || _launchStartPos == null)
        {
            return;
        }

        float safeRadius = blastRadius;
        if (safeRadius < 4.5f)
        {
            safeRadius = 4.5f;
        }

        _blastCenterXZ = new Vector3(coreWorldPos.x, 0f, coreWorldPos.z);
        _chargeShakeIntensity = 0f;
        _stateElapsed = 0f;
        _state = BossBarkBlastState.LaunchingOut;

        int count = Mathf.Min(slabs.Length, _launchStartPos.Length);
        for (int i = 0; i < count; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            _launchStartPos[i] = slab.position;
            _launchStartRot[i] = slab.rotation;

            Vector3 outward = new Vector3(slab.position.x - _blastCenterXZ.x, 0f, slab.position.z - _blastCenterXZ.z);
            if (outward.sqrMagnitude < 0.001f)
            {
                float fallbackAngle = (TwoPi / Mathf.Max(1, count)) * i;
                outward = new Vector3(Mathf.Cos(fallbackAngle), 0f, Mathf.Sin(fallbackAngle));
            }
            outward.Normalize();

            int idx = i % SlabDistanceMults.Length;
            Vector3 finalDir = (Quaternion.AngleAxis(SlabAngleJitters[idx], Vector3.up) * outward).normalized;
            _rimDirXZ[i] = finalDir;
            _rimRadii[i] = safeRadius * SlabDistanceMults[idx];
            _rimBaseHeights[i] = floorY + SlabRimHeights[idx];

            Quaternion outwardFace = Quaternion.LookRotation(finalDir, Vector3.up);
            Quaternion tumbledPose = Quaternion.Euler(48f + (idx * 7f), idx * 19f, -24f + (idx * 9f));
            _rimSettledRot[i] = outwardFace * tumbledPose;
        }
    }

    public void BeginRecall(Transform[] slabs)
    {
        if (_state == BossBarkBlastState.Inactive || _state == BossBarkBlastState.Recalling)
        {
            return;
        }

        if (slabs == null || _recallStartPos == null)
        {
            _state = BossBarkBlastState.Inactive;
            return;
        }

        int count = Mathf.Min(slabs.Length, _recallStartPos.Length);
        for (int i = 0; i < count; i++)
        {
            Transform slab = slabs[i];
            if (slab != null)
            {
                _recallStartPos[i] = slab.position;
                _recallStartRot[i] = slab.rotation;
            }
        }

        _stateElapsed = 0f;
        _state = BossBarkBlastState.Recalling;
    }

    public void CancelImmediate()
    {
        _chargeShakeIntensity = 0f;
        _stateElapsed = 0f;
        _state = BossBarkBlastState.Inactive;
    }

    public void Update(
        float dt,
        float elapsedIdleTime,
        Transform[] slabs,
        Transform orbitingBarkRing,
        float shieldedRadius,
        float phase2Blend,
        float phase2RadiusBonus)
    {
        if (_state == BossBarkBlastState.Inactive || slabs == null || _launchStartPos == null)
        {
            return;
        }

        _stateElapsed = _stateElapsed + dt;

        if (_state == BossBarkBlastState.LaunchingOut)
        {
            UpdateLaunchingOut(slabs);
        }
        else if (_state == BossBarkBlastState.HoldingAtRim)
        {
            UpdateHoldingAtRim(elapsedIdleTime, slabs);
        }
        else if (_state == BossBarkBlastState.Recalling)
        {
            UpdateRecalling(slabs, orbitingBarkRing, shieldedRadius, phase2Blend, phase2RadiusBonus);
        }
    }

    private void UpdateLaunchingOut(Transform[] slabs)
    {
        float u = Mathf.Clamp01(_stateElapsed / LaunchDuration);
        float inv = 1f - u;
        float easedOut = 1f - (inv * inv * inv);

        int count = Mathf.Min(slabs.Length, _launchStartPos.Length);
        for (int i = 0; i < count; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            int idx = i % SlabArcPeaks.Length;
            Vector3 targetPos = new Vector3(
                _blastCenterXZ.x + (_rimDirXZ[i].x * _rimRadii[i]),
                _rimBaseHeights[i],
                _blastCenterXZ.z + (_rimDirXZ[i].z * _rimRadii[i])
            );

            Vector3 pos = Vector3.Lerp(_launchStartPos[i], targetPos, easedOut);
            pos.y = pos.y + (Mathf.Sin(u * Mathf.PI) * SlabArcPeaks[idx]);
            slab.position = pos;

            // Violent explosive tumble slowing cleanly into perimeter drift pose
            float spinDegrees = SlabTumbleSpeeds[idx] * _stateElapsed * (1f - (u * 0.45f));
            Vector3 tangentAxis = new Vector3(-_rimDirXZ[i].z, 0.35f, _rimDirXZ[i].x).normalized;
            Quaternion tumbleRot = Quaternion.AngleAxis(spinDegrees, tangentAxis) * _launchStartRot[i];
            slab.rotation = Quaternion.Slerp(tumbleRot, _rimSettledRot[i], u * u);
        }

        if (u >= 1f)
        {
            _stateElapsed = 0f;
            _state = BossBarkBlastState.HoldingAtRim;
        }
    }

    private void UpdateHoldingAtRim(float elapsedIdleTime, Transform[] slabs)
    {
        int count = Mathf.Min(slabs.Length, _rimDirXZ.Length);
        for (int i = 0; i < count; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            float driftDegrees = _stateElapsed * (4.5f + ((i % 3) * 1.4f));
            Vector3 driftedDir = Quaternion.AngleAxis(driftDegrees, Vector3.up) * _rimDirXZ[i];
            float bob = Mathf.Sin((elapsedIdleTime * 2.4f) + (i * 1.1f)) * 0.28f;

            slab.position = new Vector3(
                _blastCenterXZ.x + (driftedDir.x * _rimRadii[i]),
                _rimBaseHeights[i] + bob,
                _blastCenterXZ.z + (driftedDir.z * _rimRadii[i])
            );

            float rockPitch = Mathf.Sin((elapsedIdleTime * 1.9f) + (i * 0.9f)) * 11f;
            float rockRoll = Mathf.Cos((elapsedIdleTime * 1.5f) + (i * 1.3f)) * 13f;
            slab.rotation = Quaternion.AngleAxis(driftDegrees, Vector3.up) * _rimSettledRot[i] * Quaternion.Euler(rockPitch, 0f, rockRoll);
        }
    }

    private void UpdateRecalling(
        Transform[] slabs,
        Transform orbitingBarkRing,
        float shieldedRadius,
        float phase2Blend,
        float phase2RadiusBonus)
    {
        float u = Mathf.Clamp01(_stateElapsed / RecallDuration);
        // Snappy magnetic acceleration into tight orbit
        float pull = Mathf.Pow(u, 1.55f);

        float targetOrbitRadius = shieldedRadius + (phase2Blend * phase2RadiusBonus);
        int count = Mathf.Min(slabs.Length, _recallStartPos.Length);

        for (int i = 0; i < count; i++)
        {
            Transform slab = slabs[i];
            if (slab == null)
            {
                continue;
            }

            float angle = (TwoPi / Mathf.Max(1, count)) * i;
            Vector3 localDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            Vector3 orbitWorldPos = _blastCenterXZ + (localDir * targetOrbitRadius);
            Quaternion orbitWorldRot = Quaternion.LookRotation(localDir, Vector3.up);

            if (orbitingBarkRing != null)
            {
                Vector3 localPos = new Vector3(localDir.x * targetOrbitRadius, 0f, localDir.z * targetOrbitRadius);
                orbitWorldPos = orbitingBarkRing.TransformPoint(localPos);
                orbitWorldRot = orbitingBarkRing.rotation * Quaternion.LookRotation(localDir, Vector3.up) * Quaternion.Euler(-14f, 0f, 0f);
            }

            Vector3 pos = Vector3.Lerp(_recallStartPos[i], orbitWorldPos, pull);
            pos.y = pos.y + (Mathf.Sin(u * Mathf.PI) * 0.55f);
            slab.position = pos;
            slab.rotation = Quaternion.Slerp(_recallStartRot[i], orbitWorldRot, pull);
        }

        if (u >= 1f)
        {
            _stateElapsed = 0f;
            _state = BossBarkBlastState.Inactive;
        }
    }
}
